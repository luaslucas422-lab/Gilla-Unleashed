extends Node3D
## A custom monster: hunts you by sight (needs a clear view) and by noise (moving fast).
## Catch = back to the lobby.

var def: Dictionary
var area
var wander := Vector3.ZERO
var last_known := Vector3.ZERO
var memory := 0.0
var awake := true
var anim := 0.0
var stun_until := 0.0
var knock := Vector3.ZERO
var air := 0.0
var legs: Array[Node3D] = []
var arms: Array[Node3D] = []
var eyes: Array[Node3D] = []
var mats: Array[StandardMaterial3D] = []
var esp_on := false

func setup(d: Dictionary, a) -> void:
	def = d
	area = a
	wander = area.random_point()
	awake = d["kind"] != "mimic"
	_build()

func _part(pos: Vector3, size: Vector3, c: Color, glow := false, parent: Node = self) -> Node3D:
	var n := U.box(parent, pos, size, c, false, glow)
	var m: StandardMaterial3D = (n as MeshInstance3D).material_override.duplicate()
	(n as MeshInstance3D).material_override = m
	mats.append(m)
	return n

func _limb(top: Vector3, size: Vector3, c: Color) -> Node3D:
	var p := Node3D.new()
	add_child(p)
	p.position = top
	_part(Vector3(0, -size.y / 2.0, 0), size, c, false, p)
	return p

func _build() -> void:
	var H: float = def["h"]
	var W: float = def["w"]
	var body: Color = def["body"]
	var eye: Color = def["eye"]
	match def["kind"]:
		"mimic":
			_part(Vector3(0, H * 0.35, 0), Vector3(W, H * 0.7, W), body)
			_part(Vector3(0, H * 0.78, 0), Vector3(W * 1.04, H * 0.2, W * 1.04), body.darkened(0.2))
			for i in range(-3, 4):
				_part(Vector3(i * W * 0.13, H * 0.66, W * 0.5), Vector3(0.06, 0.1, 0.04), Color(0.95, 0.92, 0.85))
			eyes.append(_part(Vector3(-0.25, H * 0.55, W * 0.52), Vector3(0.1, 0.1, 0.02), eye, true))
			eyes.append(_part(Vector3(0.25, H * 0.55, W * 0.52), Vector3(0.1, 0.1, 0.02), eye, true))
			for e in eyes: e.visible = false
		_:
			var leg_h: float = 0.62 if def["kind"] == "tall" else 0.4
			legs.append(_limb(Vector3(-W * 0.25, H * leg_h, 0), Vector3(0.14, H * leg_h, 0.14), body))
			legs.append(_limb(Vector3(W * 0.25, H * leg_h, 0), Vector3(0.14, H * leg_h, 0.14), body))
			var ty := H * leg_h
			var th := H * (0.88 - leg_h)
			_part(Vector3(0, ty + th / 2.0, 0), Vector3(W, th, W * 0.55), body)
			arms.append(_limb(Vector3(-W * 0.6, ty + th, 0), Vector3(0.12, H * 0.55, 0.12), body))
			arms.append(_limb(Vector3(W * 0.6, ty + th, 0), Vector3(0.12, H * 0.55, 0.12), body))
			_part(Vector3(0, H * 0.94, 0.03), Vector3(W * 0.7, H * 0.14, W * 0.6), body)
			eyes.append(_part(Vector3(-W * 0.18, H * 0.95, W * 0.33), Vector3(0.08, 0.08, 0.02), eye, true))
			eyes.append(_part(Vector3(W * 0.18, H * 0.95, W * 0.33), Vector3(0.08, 0.08, 0.02), eye, true))

func stun(s: float) -> void:
	stun_until = max(stun_until, _now() + s)

func knockback(v: Vector3) -> void:
	knock = v
	knock.y = max(knock.y, 3.0)
	air = 0.05
	memory = 0.0

func _now() -> float:
	return Time.get_ticks_msec() / 1000.0

static func flat(v: Vector3) -> Vector3:
	return Vector3(v.x, 0, v.z)

func _process(dt: float) -> void:
	var main = get_tree().current_scene
	var pl = main.player
	_esp(GS.active("esp"))
	if GS.active("freeze"):
		return

	if air > 0.0:
		knock.y -= 15.0 * dt
		air += knock.y * dt
		var n: Vector3 = area.clamp_point(position + flat(knock) * dt)
		position = Vector3(n.x, air, n.z)
		rotation.x += dt * 8.0
		if air <= 0.0:
			air = 0.0
			position.y = 0.0
			rotation.x = 0.0
			stun(1.5)
		return
	if _now() < stun_until:
		return

	var player: Vector3 = pl.head()
	var me: Vector3 = position + area.global_position
	var in_zone: bool = area.contains(player)
	var dist := flat(player - me).length()

	if def["kind"] == "mimic" and not awake and in_zone and dist < 4.0:
		awake = true
		for e in eyes: e.visible = true
		GS.say("The crate moved...")

	if in_zone and awake:
		var eye_pos: Vector3 = me + Vector3.UP * min(def["h"], 2.5)
		var q := PhysicsRayQueryParameters3D.create(eye_pos, player, U.LAYER_WORLD)
		var sees: bool = dist < 24.0 and get_world_3d().direct_space_state.intersect_ray(q).is_empty()
		var hears: bool = dist < 12.0 and pl.move_speed > 1.6
		if sees or hears:
			last_known = player
			memory = 4.0
	if not in_zone:
		memory = min(memory, 0.5)
	memory -= dt

	var chasing := memory > 0.0
	var target: Vector3 = last_known if chasing else wander + area.global_position
	if not chasing and flat(target - me).length() < 1.0:
		wander = area.random_point()
	var speed: float = 0.0 if not awake else def["speed"] * (1.0 if chasing else 0.35)
	if GS.active("slowmon"):
		speed *= 0.5
	var dir := flat(target - me)
	if dir.length() > 0.15:
		var next: Vector3 = area.clamp_point(position + dir.normalized() * speed * dt)
		position = Vector3(next.x, 0.0, next.z)
		rotation.y = lerp_angle(rotation.y, atan2(dir.x, dir.z), 6.0 * dt)

	anim += dt * (2.0 + speed * 1.5)
	var sw: float = sin(anim) * clamp(speed, 0.0, 1.0) * 0.6
	if legs.size() == 2:
		legs[0].rotation.x = sw
		legs[1].rotation.x = -sw
	if arms.size() == 2:
		arms[0].rotation.x = -sw * 0.8 - 0.2
		arms[1].rotation.x = sw * 0.8 - 0.2
	if def["kind"] == "twins":
		visible = randf() > 0.12

	var reach: float = def["h"] + 0.6
	var above: float = player.y - me.y
	if in_zone and awake and dist < def["w"] * 0.5 + 0.45 and above < reach and above > -0.5:
		area.caught(def["name"])

func _esp(on: bool) -> void:
	if on == esp_on:
		return
	esp_on = on
	for m in mats:
		m.no_depth_test = on   # draws through walls
		m.render_priority = 10 if on else 0
