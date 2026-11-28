extends Node3D
## Gilla Unleashed — Godot WebXR demo. Builds the whole world in code.
## Open in the Meta Quest Browser and press ENTER VR. On a PC browser it runs in desktop test mode.

var player
var menu
var area
var env: Environment
var webxr: XRInterface
var ui: CanvasLayer
var status: Label
var toast_label: Label3D
var toast_queue: Array[String] = []
var toast_hide := 0.0
var level_board: Label3D
var plats := [null, null]
var grip_was := [false, false]
var punch_cool := [0.0, 0.0]

const SKY := Color(0.03, 0.035, 0.05)
const GROUND := Color(0.09, 0.11, 0.08)
const BARK := Color(0.13, 0.1, 0.08)
const STONE := Color(0.2, 0.2, 0.22)
const WOOD := Color(0.3, 0.2, 0.12)

func _ready() -> void:
	seed(1337)
	_environment()
	_world()
	player = load("res://player.gd").new()
	add_child(player)
	player.global_position = player.spawn
	menu = load("res://menu.gd").new()
	add_child(menu)
	toast_label = U.label(player.cam, "", Vector3(0, -0.12, -0.9), 0.035, Color(1, 0.95, 0.8))
	toast_label.no_depth_test = true
	toast_label.render_priority = 20
	GS.toast.connect(func(t): toast_queue.append(t))
	GS.changed.connect(_refresh_board)
	_refresh_board()
	_ui()
	_webxr()
	GS.say("WELCOME TO GILLA UNLEASHED (DEMO)")
	GS.say("Press X for your mod menu")
	if "--autotest" in OS.get_cmdline_user_args():
		_autotest()

# ------------------------------------------------------------------ WebXR
func _webxr() -> void:
	webxr = XRServer.find_interface("WebXR")
	if webxr == null:
		status.text = "Desktop mode (no WebXR here). Click to look, WASD to move, X for mods."
		return
	webxr.session_supported.connect(func(mode, ok):
		if mode == "immersive-vr":
			status.text = "Put on your headset and press ENTER VR" if ok else "This browser can't do VR. Desktop mode: click to look, WASD, X for mods.")
	webxr.session_started.connect(func():
		get_viewport().use_xr = true
		player.vr = true
		ui.visible = false
		GS.say("Swing your arms to move!"))
	webxr.session_ended.connect(func():
		get_viewport().use_xr = false
		player.vr = false
		ui.visible = true)
	webxr.session_failed.connect(func(msg): status.text = "Couldn't start VR: " + str(msg))
	webxr.is_session_supported("immersive-vr")

func _enter_vr() -> void:
	if webxr == null:
		return
	webxr.session_mode = "immersive-vr"
	webxr.requested_reference_space_types = "local-floor, local"
	webxr.required_features = "local-floor"
	webxr.optional_features = "bounded-floor"
	if not webxr.initialize():
		status.text = "Couldn't start VR."

func _ui() -> void:
	ui = CanvasLayer.new()
	add_child(ui)
	var box := VBoxContainer.new()
	box.set_anchors_preset(Control.PRESET_CENTER)
	box.position = Vector2(-260, -110)
	box.custom_minimum_size = Vector2(520, 220)
	ui.add_child(box)
	var title := Label.new()
	title.text = "GILLA UNLEASHED  ·  DEMO"
	title.add_theme_font_size_override("font_size", 40)
	title.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	box.add_child(title)
	var b := Button.new()
	b.text = "ENTER VR"
	b.custom_minimum_size = Vector2(520, 90)
	b.add_theme_font_size_override("font_size", 42)
	b.pressed.connect(_enter_vr)
	box.add_child(b)
	status = Label.new()
	status.text = "Checking for VR..."
	status.autowrap_mode = TextServer.AUTOWRAP_WORD
	status.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	box.add_child(status)

func buzz(left: bool, amp: float) -> void:
	if player and player.vr:
		player.controller(0 if left else 1).trigger_haptic_pulse("haptic", 0.0, amp, 0.05, 0.0)

# ------------------------------------------------------------------ world
func _environment() -> void:
	env = Environment.new()
	env.background_mode = Environment.BG_COLOR
	env.background_color = SKY
	env.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	env.ambient_light_color = Color(0.25, 0.27, 0.34)
	env.ambient_light_energy = 1.0
	env.fog_enabled = true
	env.fog_light_color = SKY
	env.fog_density = 0.035
	var we := WorldEnvironment.new()
	we.environment = env
	add_child(we)
	var moon := DirectionalLight3D.new()
	moon.light_color = Color(0.55, 0.62, 0.85)
	moon.light_energy = 0.45
	moon.rotation_degrees = Vector3(-50, -30, 0)
	add_child(moon)

func _world() -> void:
	U.box(self, Vector3(0, -0.5, 0), Vector3(150, 1, 150), GROUND)
	# Lobby: campfire, logs, rocks, climbing wall, level board
	for i in 4:
		var log := U.cyl(self, Vector3(0, 0.12, 0), 0.22, 1.4, WOOD)
		log.rotation_degrees = Vector3(90, i * 45, 0)
	U.ball(self, Vector3(0, 0.35, 0), 0.5, Color(1, 0.45, 0.1), false, true)
	var fire := OmniLight3D.new()
	fire.light_color = Color(1, 0.55, 0.25)
	fire.omni_range = 14
	fire.light_energy = 2.2
	fire.position = Vector3(0, 1.2, 0)
	add_child(fire)
	for i in 6:
		var a := deg_to_rad(i * 60.0)
		U.cyl(self, Vector3(sin(a) * 3.2, 0.3, cos(a) * 3.2), 0.7, 0.6, BARK)
	_rock(Vector3(-7, 0, 7), 3.5)
	_rock(Vector3(8, 0, 6), 2.6)
	U.box(self, Vector3(0, 1.5, 11), Vector3(8, 3, 0.6), STONE)
	level_board = U.label(self, "", Vector3(0, 2.3, 10.6), 0.22, Color(1, 0.85, 0.5))
	level_board.rotation_degrees = Vector3(0, 180, 0)

	U.label(self, "MONSTER AREA  ^", Vector3(0, 1.8, -5), 0.14, Color(0.85, 0.8, 0.7), true)
	U.label(self, "MOD MENU HALL  <", Vector3(-5, 1.8, 0), 0.14, Color(0.85, 0.8, 0.7), true)

	_monster_zone()
	_mod_hall()
	_forest()

func _refresh_board() -> void:
	if level_board:
		level_board.text = "GILLA UNLEASHED  ·  LEVEL %d\nXP %d / %d   ·   press X for mods" % [GS.level, GS.xp, GS.need(GS.level)]

func _rock(p: Vector3, s: float) -> void:
	var r := U.box(self, p + Vector3(0, s * 0.4, 0), Vector3(s, s * 0.8, s * 0.9), STONE)
	r.rotation_degrees = Vector3(randf_range(-8, 8), randf_range(0, 90), randf_range(-8, 8))

func _monster_zone() -> void:
	var c := Vector3(0, 0, -40)
	var sx := 30.0
	var sz := 24.0
	area = load("res://monster_area.gd").new()
	add_child(area)
	area.position = c
	area.size = Vector2(sx, sz)
	var wall := Color(0.18, 0.1, 0.09)
	var zf := c.z + sz / 2.0
	var zb := c.z - sz / 2.0
	U.box(self, Vector3(0, 1.5, zb), Vector3(sx, 3, 0.4), wall)
	U.box(self, Vector3(-sx / 2, 1.5, c.z), Vector3(0.4, 3, sz), wall)
	U.box(self, Vector3(sx / 2, 1.5, c.z), Vector3(0.4, 3, sz), wall)
	var half := (sx - 6.0) / 2.0
	U.box(self, Vector3(-sx / 2 + half / 2, 1.5, zf), Vector3(half, 3, 0.4), wall)
	U.box(self, Vector3(sx / 2 - half / 2, 1.5, zf), Vector3(half, 3, 0.4), wall)
	U.label(self, "MONSTER AREA", Vector3(0, 4.2, zf + 0.3), 0.5, Color(1, 0.35, 0.3), true)
	for i in 8:
		_dead_tree(c + Vector3(randf_range(-13, 13), 0, randf_range(-10, 8)))
	for i in 7:
		var s := randf_range(0.8, 1.4)
		U.box(self, c + Vector3(randf_range(-12, 12), s / 2, randf_range(-9, 9)), Vector3(s, s, s), WOOD)
	var red := OmniLight3D.new()
	red.light_color = Color(1, 0.15, 0.1)
	red.omni_range = 22
	red.light_energy = 1.2
	red.position = c + Vector3(0, 5, 0)
	add_child(red)
	area.build_panel(Vector3(0, 1.2, zf + 3.2))

func _mod_hall() -> void:
	U.box(self, Vector3(-28, 0.02, 0), Vector3(8, 0.04, 20), Color(0.1, 0.1, 0.13), false)
	U.label(self, "MOD MENU HALL — level up to unlock", Vector3(-31, 3.5, 0), 0.3, Color(0.6, 0.8, 1), true)
	var i := 0
	for m in GS.MENUS:
		var z := (i - 1.5) * 4.0
		U.box(self, Vector3(-29, 0.5, z), Vector3(1.2, 1, 1.2), STONE)
		U.box(self, Vector3(-29, 1.75, z), Vector3(0.06, 0.9, 0.7), m["col"], false, true)
		var req := "beat Error 404" if m.get("boss", false) else "level %d" % m["level"]
		var mods := ", ".join(m["mods"].map(func(d): return d[1]))
		U.label(self, "%s\n%s\n%s" % [m["name"].to_upper(), req, mods], Vector3(-28.4, 2.7, z), 0.12, m["col"], true)
		i += 1

func _forest() -> void:
	var placed := 0
	var tries := 0
	while placed < 90 and tries < 1500:
		tries += 1
		var p := Vector3(randf_range(-70, 70), 0, randf_range(-70, 70))
		if abs(p.x) < 36 and abs(p.z) < 56:
			continue
		if randf() < 0.5: _pine(p)
		else: _dead_tree(p)
		placed += 1
	for k in 14:
		var a := deg_to_rad(k * 25.7 + 11)
		var p := Vector3(sin(a), 0, cos(a)) * 16.0
		if abs(p.x) < 3 or abs(p.z) < 3:
			continue
		_pine(p)

func _pine(p: Vector3) -> void:
	var h := randf_range(5, 9)
	U.cyl(self, p + Vector3(0, h / 2, 0), 0.45, h, BARK)
	for i in 3:
		var s := (3 - i) * 0.9
		var b := U.box(self, p + Vector3(0, h * 0.45 + i * 1.3, 0), Vector3(s, 0.9, s), Color(0.06, 0.12, 0.08), false)
		b.rotation_degrees.y = 45 * i

func _dead_tree(p: Vector3) -> void:
	var h := randf_range(4, 7)
	U.cyl(self, p + Vector3(0, h / 2, 0), 0.4, h, BARK)
	for i in 3:
		var br := U.box(self, p + Vector3(0, h * (0.45 + i * 0.17), 0), Vector3(0.15, 1.6, 0.15), BARK)
		br.rotation_degrees = Vector3(randf_range(30, 70), i * 120 + randf_range(0, 40), 0)
		br.position += br.global_basis.y * 0.7 if br.is_inside_tree() else Vector3.ZERO

# ------------------------------------------------------------------ mods + toasts
func _process(dt: float) -> void:
	_toasts()
	if player == null:
		return
	var speed := GS.active("speed")
	player.jump_mult = 1.5 if speed else 1.1
	player.max_speed = 9.5 if speed else 6.5
	player.arm_scale = 1.4 if GS.active("longarms") else 1.0
	player.grav_scale = 0.3 if GS.active("lowgrav") else 1.0

	# Fly: hold left trigger (desktop: F) to fly where your left hand points
	var flying: bool = GS.active("fly") and (player.axis(0, "trigger") > 0.6 or (not player.vr and Input.is_key_pressed(KEY_F)))
	if flying:
		var dir: Vector3 = -player.hand(0).global_basis.z if player.vr else -player.cam.global_basis.z
		player.thrust = dir * (11.0 if speed else 7.5)
	else:
		player.thrust = null

	var nv := GS.active("nightvision")
	env.fog_density = 0.006 if nv else 0.035
	env.ambient_light_color = Color(0.45, 0.65, 0.45) if nv else Color(0.25, 0.27, 0.34)

	# Platforms: hold grip (desktop: Q/E)
	for i in 2:
		var fist: bool = player.axis(i, "grip") > 0.6 and player.axis(i, "trigger") > 0.6
		var g: bool = GS.active("platforms") and not fist and (player.axis(i, "grip") > 0.6 or (not player.vr and Input.is_key_pressed(KEY_Q if i == 0 else KEY_E)))
		if g and not grip_was[i]:
			if plats[i] and is_instance_valid(plats[i]): plats[i].queue_free()
			plats[i] = U.box(self, player.hand(i).global_position - Vector3(0, 0.1, 0), Vector3(0.3, 0.025, 0.3), Color(0.25, 0.55, 1), true, true)
		if not g and grip_was[i] and plats[i] and is_instance_valid(plats[i]):
			var p = plats[i]
			get_tree().create_timer(1.5).timeout.connect(func(): if is_instance_valid(p): p.queue_free())
			plats[i] = null
		grip_was[i] = g
		_punch(i, fist, dt)

## Boss Menu: Strong Punch — make a fist (grip + trigger) and swing into a monster.
func _punch(i: int, fist: bool, _dt: float) -> void:
	if not GS.active("strongpunch") or not fist:
		return
	var now := Time.get_ticks_msec() / 1000.0
	if now < punch_cool[i] or player.hand_vel[i].length() < 2.2:
		return
	var fp: Vector3 = player.hand(i).global_position
	for m in area.live:
		if not is_instance_valid(m):
			continue
		var mp: Vector3 = m.global_position
		if Vector2(fp.x - mp.x, fp.z - mp.z).length() < m.def["w"] * 0.5 + 0.35 and fp.y > mp.y - 0.2 and fp.y < mp.y + m.def["h"] + 0.2:
			var push: Vector3 = player.hand_vel[i].normalized() * (7.0 + GS.boss_kills * 1.2)
			push.y = max(push.y, 3.5)
			m.knockback(push)
			GS.say("POW!")
			buzz(i == 0, 1.0)
			punch_cool[i] = now + 0.35

func _toasts() -> void:
	var now := Time.get_ticks_msec() / 1000.0
	if now > toast_hide:
		if toast_queue.size() > 0:
			toast_label.text = toast_queue.pop_front()
			toast_hide = now + 2.4
		else:
			toast_label.text = ""

func _unhandled_input(e: InputEvent) -> void:
	if player == null or player.vr:
		return
	if e is InputEventMouseButton and e.pressed and e.button_index == MOUSE_BUTTON_LEFT:
		if Input.mouse_mode != Input.MOUSE_MODE_CAPTURED:
			Input.mouse_mode = Input.MOUSE_MODE_CAPTURED
			ui.visible = false
			return
		_desktop_click()
	if e is InputEventKey and e.pressed and e.keycode == KEY_ESCAPE:
		Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
		ui.visible = true

## Desktop: click the button in the middle of the screen; click a boss core to break it.
func _desktop_click() -> void:
	var from: Vector3 = player.cam.global_position
	var to: Vector3 = from - player.cam.global_basis.z * 6.0
	var q := PhysicsRayQueryParameters3D.create(from, to, U.LAYER_BUTTON)
	q.collide_with_areas = true
	q.collide_with_bodies = false
	var hit := get_world_3d().direct_space_state.intersect_ray(q)
	if hit and hit.collider.has_method("press"):
		hit.collider.press()
		return
	if area.boss and is_instance_valid(area.boss):
		area.boss.desktop_hit(from)

# ------------------------------------------------------------------ self-test (godot --headless -- --autotest)
func _autotest() -> void:
	var t := get_tree()
	print("[TEST] start level=%d" % GS.level)
	menu.toggle()
	await t.process_frame
	GS.add_xp(5000)
	for m in GS.MENUS:
		for d in m["mods"]:
			GS.set_mod(d[0], true)
	print("[TEST] level=%d speed=%s fly=%s esp=%s" % [GS.level, GS.active("speed"), GS.active("fly"), GS.active("esp")])
	menu.page = GS.MENUS[0]
	menu.rebuild()
	await t.create_timer(0.3).timeout
	GS.set_mod("freeze", false)
	player.teleport(Vector3(0, 0, -38))
	for i in area.MONSTERS.size():
		area.selected = i
		area.summon()
	await t.create_timer(3.0).timeout
	print("[TEST] live=%d boss=%s player=%s" % [area.live.size(), area.boss != null, player.global_position])
	if area.boss:
		for k in 5:
			area.boss.desktop_hit(area.boss.cores[0].global_position if area.boss.cores.size() > 0 else Vector3.ZERO)
			await t.process_frame
	await t.create_timer(0.5).timeout
	print("[TEST] boss_kills=%d strongpunch=%s" % [GS.boss_kills, GS.active("strongpunch")])
	for m in area.live:
		if is_instance_valid(m):
			m.knockback(Vector3(3, 4, 0))
	await t.create_timer(2.0).timeout
	print("[TEST] done, live=%d" % area.live.size())
	t.quit()
