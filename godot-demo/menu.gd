extends Node3D
## Press X (left controller, or X key) to open the mod menu above your left hand.
## Press its buttons with your right hand (or click on desktop).

var is_open := false
var page = null  # null = home, else menu Dictionary
var _last_x := false

func _ready() -> void:
	visible = false
	GS.changed.connect(func(): if is_open: rebuild())

func _process(_dt: float) -> void:
	var pl = get_tree().current_scene.player
	if pl == null:
		return
	var x: bool = pl.btn(0, "ax_button") or (not pl.vr and Input.is_key_pressed(KEY_X))
	if x and not _last_x:
		toggle()
	_last_x = x
	if is_open:
		_place(pl)

func toggle() -> void:
	is_open = not is_open
	visible = is_open
	page = null
	if is_open:
		_place(get_tree().current_scene.player)
		rebuild()

func _place(pl) -> void:
	var h: Vector3 = pl.head()
	var pos: Vector3
	if pl.vr:
		pos = pl.hand(0).global_position + Vector3.UP * 0.22
	else:
		pos = pl.cam.global_transform * Vector3(0, -0.05, -0.55)
	global_position = pos
	var away := pos - h
	if away.length() > 0.01:
		global_basis = Basis.looking_at(away, Vector3.UP)  # front (+Z) faces you

func rebuild() -> void:
	for c in get_children():
		c.queue_free()
	Btn.block_until = Time.get_ticks_msec() / 1000.0 + 0.3
	U.box(self, Vector3(0, 0, -0.012), Vector3(0.34, 0.46, 0.01), Color(0.07, 0.08, 0.1), false)
	if page == null:
		_home()
	else:
		_menu(page)

func _row(i: int, text: String, c: Color, cb: Callable) -> void:
	Btn.make(self, Vector3(0, 0.13 - i * 0.055, 0), Vector3(0.3, 0.042, 0.014), c, text, 0.016, cb, true)

func _title(t: String, c: Color) -> void:
	U.label(self, t, Vector3(0, 0.195, 0.004), 0.022, c)

func _home() -> void:
	_title("GILLA UNLEASHED   LV %d" % GS.level, Color(1, 0.9, 0.7))
	var i := 0
	for m in GS.MENUS:
		var owned: bool = GS.owns(m)
		var tag := "OPEN" if owned else ("BEAT ERROR 404" if m.get("boss", false) else "LOCKED  LV %d" % m["level"])
		var col: Color = (m["col"] * 0.75) if owned else Color(0.22, 0.22, 0.25)
		col.a = 1.0
		var mm: Dictionary = m
		_row(i, "%s   %s" % [m["name"], tag], col, func():
			if GS.owns(mm):
				page = mm
				rebuild()
			else:
				GS.say("%s: %s" % [mm["name"], "beat Error 404" if mm.get("boss", false) else "reach level %d" % mm["level"]]))
		i += 1
	var pl = get_tree().current_scene.player
	U.label(self, "XP %d / %d" % [GS.xp, GS.need(GS.level)], Vector3(0, -0.16, 0.004), 0.016, Color(0.8, 0.8, 0.8))

func _menu(m: Dictionary) -> void:
	_title(m["name"].to_upper(), m["col"])
	var i := 0
	for d in m["mods"]:
		var id: String = d[0]
		var nm: String = d[1]
		var on: bool = GS.mod_on(id)
		_row(i, "%s   %s" % [nm, "ON" if on else "OFF"], Color(0.15, 0.7, 0.35) if on else Color(0.35, 0.12, 0.14), func():
			GS.set_mod(id, not GS.mod_on(id))
			GS.say("%s: %s" % [nm, "ON" if GS.mod_on(id) else "OFF"]))
		i += 1
	Btn.make(self, Vector3(0, -0.185, 0), Vector3(0.18, 0.04, 0.014), Color(0.3, 0.3, 0.35), "< BACK", 0.015,
		func(): page = null; rebuild(), true)
