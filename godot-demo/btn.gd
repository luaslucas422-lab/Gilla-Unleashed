class_name Btn
extends Area3D
## A touch button: poke it with a hand in VR, or click it on desktop.

static var block_until := 0.0

var on_press: Callable
var right_only := false
var label: Label3D
var _cool := 0.0

static func make(parent: Node, pos: Vector3, size: Vector3, c: Color, text: String, text_h: float, cb: Callable, right_only_ := false) -> Btn:
	var b := Btn.new()
	b.on_press = cb
	b.right_only = right_only_
	b.collision_layer = U.LAYER_BUTTON
	b.collision_mask = U.LAYER_HAND
	var cs := CollisionShape3D.new()
	var s := BoxShape3D.new()
	s.size = size
	cs.shape = s
	b.add_child(cs)
	U.box(b, Vector3.ZERO, size, c, false)
	b.label = U.label(b, text, Vector3(0, 0, size.z / 2.0 + 0.003), text_h, Color.WHITE)
	parent.add_child(b)
	b.position = pos
	b.area_entered.connect(b._on_area)
	return b

func _on_area(a: Area3D) -> void:
	if not a.is_in_group("hand"):
		return
	if right_only and a.get_meta("left", false):
		return
	press(a.get_meta("left", false))

func press(left := false) -> void:
	var now := Time.get_ticks_msec() / 1000.0
	if now < _cool or now < block_until:
		return
	_cool = now + 0.35
	var main = get_tree().current_scene
	if main and main.has_method("buzz"):
		main.buzz(left, 0.4)
	if on_press.is_valid():
		on_press.call()
