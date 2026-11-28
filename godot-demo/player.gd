extends CharacterBody3D
## The gorilla: VR head + two hands with arm movement.
## Push a hand into a surface and it sticks; the body moves the other way.
## Let go mid-swing to launch. Desktop test: click to look, WASD, Space, X menu, click buttons.

var origin: XROrigin3D
var cam: XRCamera3D
var lc: XRController3D
var rc: XRController3D
var hands: Array[Node3D] = []
var vr := false

# tuned by mods
var arm_scale := 1.0
var jump_mult := 1.1
var max_speed := 6.5
var grav_scale := 1.0
var thrust = null   # Vector3 or null (Fly)
var grip_dist := 0.04

const R := 0.07
var stuck := [false, false]
var contact := [Vector3.ZERO, Vector3.ZERO]
var normal := [Vector3.UP, Vector3.UP]
var last := [Vector3.ZERO, Vector3.ZERO]
var hand_vel := [Vector3.ZERO, Vector3.ZERO]
var _prev_hand := [Vector3.ZERO, Vector3.ZERO]
var hist: Array[Vector3] = []
var hi := 0
var last_pos := Vector3.ZERO
var touching := false
var move_speed := 0.0
var spawn := Vector3(0, 0, 6)

var yaw := 0.0
var pitch := 0.0
var sphere := SphereShape3D.new()
var capsule := CapsuleShape3D.new()
var col: CollisionShape3D
var space: PhysicsDirectSpaceState3D

func _ready() -> void:
	collision_layer = U.LAYER_PLAYER
	collision_mask = U.LAYER_WORLD
	sphere.radius = R
	capsule.radius = 0.2
	capsule.height = 1.4
	col = CollisionShape3D.new()
	col.shape = capsule
	add_child(col)

	origin = XROrigin3D.new()
	add_child(origin)
	cam = XRCamera3D.new()
	cam.near = 0.03
	cam.far = 300.0
	origin.add_child(cam)
	cam.position = Vector3(0, 1.4, 0)
	lc = XRController3D.new()
	lc.tracker = &"left_hand"
	origin.add_child(lc)
	rc = XRController3D.new()
	rc.tracker = &"right_hand"
	origin.add_child(rc)

	for i in 2:
		hands.append(_make_hand(i == 0))
	for i in 6:
		hist.append(Vector3.ZERO)

func _make_hand(left: bool) -> Node3D:
	var h := Node3D.new()
	h.top_level = true
	add_child(h)
	U.ball(h, Vector3.ZERO, 0.14, Color(0.22, 0.17, 0.13))
	var a := Area3D.new()
	a.collision_layer = U.LAYER_HAND
	a.collision_mask = U.LAYER_BUTTON
	var cs := CollisionShape3D.new()
	var s := SphereShape3D.new()
	s.radius = R
	cs.shape = s
	a.add_child(cs)
	a.set_meta("left", left)
	a.add_to_group("hand")
	h.add_child(a)
	h.global_position = global_position + Vector3(-0.25 if left else 0.25, 1.0, -0.3)
	return h

func head() -> Vector3:
	return cam.global_position

func hand(i: int) -> Node3D:
	return hands[i]

func controller(i: int) -> XRController3D:
	return lc if i == 0 else rc

func btn(i: int, name: String) -> bool:
	var c := controller(i)
	return vr and c.is_button_pressed(name)

func axis(i: int, name: String) -> float:
	return controller(i).get_float(name) if vr else 0.0

func _unhandled_input(e: InputEvent) -> void:
	if vr:
		return
	if e is InputEventMouseMotion and Input.mouse_mode == Input.MOUSE_MODE_CAPTURED:
		yaw -= e.relative.x * 0.004
		pitch = clamp(pitch - e.relative.y * 0.004, -1.4, 1.4)

func _physics_process(dt: float) -> void:
	space = get_world_3d().direct_space_state
	var tl: Vector3
	var tr: Vector3
	if vr:
		tl = lc.global_position
		tr = rc.global_position
		for i in 2:
			hand(i).global_basis = controller(i).global_basis
	else:
		cam.position = Vector3(0, 1.4, 0)
		cam.rotation = Vector3(pitch, yaw, 0)
		tl = cam.global_transform * Vector3(-0.25, -0.35, -0.45)
		tr = cam.global_transform * Vector3(0.25, -0.35, -0.45)

	# body capsule follows the head so walls stop you
	var hl := cam.position
	var hgt: float = max(0.6, hl.y)
	capsule.height = hgt
	col.position = Vector3(hl.x, hgt / 2.0, hl.z)

	if vr:
		_arm_step(tl, tr, dt)
	else:
		_desktop(tl, tr, dt)

	for i in 2:
		var p := hand(i).global_position
		hand_vel[i] = hand_vel[i].lerp((p - _prev_hand[i]) / max(dt, 0.0001), 0.5)
		_prev_hand[i] = p

	if global_position.y < -40.0:
		teleport(spawn)

func _arm_step(tl: Vector3, tr: Vector3, dt: float) -> void:
	var h := head()
	var targets := [h + (tl - h) * arm_scale, h + (tr - h) * arm_scale]
	var move := Vector3.ZERO
	var n := 0
	for i in 2:
		var r = _do_hand(i, targets[i])
		if r != null:
			move += r
			n += 1
	var was := touching
	touching = n > 0
	if touching:
		velocity = Vector3.ZERO
		var d := move / n
		var c := move_and_collide(d)
		var moved := d if c == null else c.get_travel()
		for i in 2:
			if not stuck[i]:
				last[i] += moved
				hand(i).global_position = last[i]
	else:
		if thrust != null:
			velocity = velocity.lerp(thrust, 4.0 * dt)
		else:
			velocity.y -= 9.8 * grav_scale * dt
		move_and_slide()

	var v: Vector3 = (global_position - last_pos) / max(dt, 0.0001)
	hist[hi] = v
	hi = (hi + 1) % hist.size()
	last_pos = global_position
	move_speed = v.length() if touching else velocity.length()

	if was and not touching:
		var avg := Vector3.ZERO
		for x in hist:
			avg += x
		avg = avg / hist.size() * jump_mult
		if avg.length() > max_speed:
			avg = avg.normalized() * max_speed
		velocity = avg

func _query(at: Vector3, motion := Vector3.ZERO) -> PhysicsShapeQueryParameters3D:
	var q := PhysicsShapeQueryParameters3D.new()
	q.shape = sphere
	q.transform = Transform3D(Basis(), at)
	q.motion = motion
	q.collision_mask = U.LAYER_WORLD
	return q

func _do_hand(i: int, target: Vector3):
	var vis := hand(i)
	if stuck[i]:
		var off: Vector3 = target - contact[i]
		if off.dot(normal[i]) > grip_dist or off.length() > 0.7 + grip_dist * 2.0:
			stuck[i] = false
			last[i] = target
			vis.global_position = target
			return null
		vis.global_position = contact[i]
		return contact[i] - target
	var motion: Vector3 = target - last[i]
	if motion.length() > 0.0001:
		var res := space.cast_motion(_query(last[i], motion))
		if res.size() == 2 and res[1] < 1.0:
			var c: Vector3 = last[i] + motion * res[0]
			var info := space.get_rest_info(_query(last[i] + motion * res[1]))
			var nrm: Vector3 = info.get("normal", Vector3.UP)
			return _stick(i, c, nrm, target)
	if space.intersect_shape(_query(target), 1).size() > 0:
		return _stick(i, last[i], Vector3.UP, target)
	last[i] = target
	vis.global_position = target
	return null

func _stick(i: int, c: Vector3, nrm: Vector3, target: Vector3) -> Vector3:
	stuck[i] = true
	contact[i] = c
	normal[i] = nrm
	hand(i).global_position = c
	get_tree().current_scene.buzz(i == 0, 0.25)
	return c - target

func _desktop(tl: Vector3, tr: Vector3, dt: float) -> void:
	hand(0).global_position = tl
	hand(1).global_position = tr
	var f := Vector3(-sin(yaw), 0, -cos(yaw))
	var r := Vector3(cos(yaw), 0, -sin(yaw))
	var wish := Vector3.ZERO
	if Input.is_key_pressed(KEY_W): wish += f
	if Input.is_key_pressed(KEY_S): wish -= f
	if Input.is_key_pressed(KEY_D): wish += r
	if Input.is_key_pressed(KEY_A): wish -= r
	var sp := 7.0 if GS.active("speed") else 4.5
	wish = wish.normalized() * sp
	velocity.x = wish.x
	velocity.z = wish.z
	if thrust != null:
		velocity = velocity.lerp(thrust, 4.0 * dt)
	else:
		velocity.y -= 9.8 * grav_scale * dt
	if is_on_floor() and Input.is_key_pressed(KEY_SPACE):
		velocity.y = 5.5
	move_and_slide()
	move_speed = Vector2(velocity.x, velocity.z).length()

func teleport(p: Vector3) -> void:
	var d := p - global_position
	global_position = p
	velocity = Vector3.ZERO
	stuck = [false, false]
	for i in 2:
		last[i] += d
		_prev_hand[i] += d
	last_pos = p
	for i in hist.size():
		hist[i] = Vector3.ZERO
