extends Node3D
## ERROR 404: a flickering glitch blob. Slap its 5 glowing cores with a fast hand to delete it.

var area
var cubes: Array[Node3D] = []
var cores: Array[Node3D] = []
var ring: Node3D
var body: Node3D
var label: Label3D
var stun_until := 0.0
var flick := 0.0
var spin := 0.0
var tp_timer := 7.0
const CORES := 5
const CATCH := 1.9

func setup(a) -> void:
	area = a
	body = Node3D.new()
	add_child(body)
	body.position = Vector3(0, 2.4, 0)
	var pink := Color(1, 0.15, 0.6)
	var cyan := Color(0.1, 1, 1)
	for i in 60:
		var c := pink if i % 7 == 0 else (cyan if i % 11 == 0 else (Color(0.08, 0.02, 0.1) if i % 2 == 0 else Color(0.15, 0.05, 0.2)))
		var p := Vector3(randf_range(-1, 1), randf_range(-1, 1), randf_range(-1, 1)).limit_length(1.0) * 2.0
		var s := randf_range(0.35, 0.8)
		cubes.append(U.box(body, p, Vector3(s, s, s), c, false, i % 7 == 0 or i % 11 == 0))
	U.box(body, Vector3(-0.6, 0.5, 1.9), Vector3(0.5, 0.5, 0.2), pink, false, true)
	U.box(body, Vector3(0.6, 0.5, 1.9), Vector3(0.5, 0.5, 0.2), pink, false, true)
	ring = Node3D.new()
	add_child(ring)
	for i in CORES:
		var ang := float(i) / CORES * TAU
		cores.append(U.ball(ring, Vector3(cos(ang) * 2.6, 1.1 + (i % 3) * 0.45, sin(ang) * 2.6), 0.4, Color(1, 0.95, 0.95), false, true))
	label = U.label(self, "", Vector3(0, 5.6, 0), 0.35, pink, true)
	_label()

func _label() -> void:
	var bar := ""
	for i in CORES:
		bar += "#" if i < cores.size() else "-"
	label.text = "ERROR 404\n[%s]" % bar

## Desktop test: break the nearest core you're close to.
func desktop_hit(from: Vector3) -> void:
	var best = null
	var bd := 3.5
	for c in cores:
		var d := c.global_position.distance_to(from)
		if d < bd:
			bd = d
			best = c
	if best == null:
		GS.say("Get closer to a glowing core")
		return
	_break(cores.find(best), false)

func _break(i: int, left: bool) -> void:
	cores[i].queue_free()
	cores.remove_at(i)
	stun_until = _now() + 2.5
	_label()
	get_tree().current_scene.buzz(left, 1.0)
	GS.say("CORE DESTROYED (%d/%d)" % [CORES - cores.size(), CORES])

func _now() -> float:
	return Time.get_ticks_msec() / 1000.0

func _process(dt: float) -> void:
	var main = get_tree().current_scene
	var pl = main.player
	var stunned := _now() < stun_until
	flick -= dt
	if flick <= 0.0:
		flick = 0.02 if stunned else 0.06
		for i in 4:
			cubes[randi() % cubes.size()].position = Vector3(randf_range(-1, 1), randf_range(-1, 1), randf_range(-1, 1)).limit_length(1.0) * 2.0
	spin += dt * (0.0 if stunned else 0.3)
	ring.rotation.y = spin

	# slap a core
	for h in 2:
		if pl.hand_vel[h].length() < 2.0:
			continue
		var hp: Vector3 = pl.hand(h).global_position
		for i in range(cores.size() - 1, -1, -1):
			if cores[i].global_position.distance_to(hp) < 0.38:
				_break(i, h == 0)
				break
	if cores.is_empty():
		area.boss_defeated()
		queue_free()
		return

	if stunned or GS.active("freeze"):
		return
	var me := global_position
	var player: Vector3 = pl.head()
	var dir := Vector3(player.x - me.x, 0, player.z - me.z)
	var dist := dir.length()
	if area.contains(player):
		if dist > 1.0:
			var speed := 2.2 * (0.5 if GS.active("slowmon") else 1.0)
			position = area.clamp_point(position + dir.normalized() * speed * dt)
			rotation.y = lerp_angle(rotation.y, atan2(dir.x, dir.z), 2.0 * dt)
		tp_timer -= dt
		if tp_timer <= 0.0 and dist > 8.0:
			tp_timer = 7.0
			var away := -dir.normalized().rotated(Vector3.UP, randf_range(-1, 1)) * randf_range(5, 7)
			position = area.clamp_point(player - area.global_position + away)
			GS.say("ERROR 404: TELEPORT.EXE")
		if dist < CATCH and player.y - me.y < 5.0:
			area.caught("Error 404")
