extends Node3D
## The fenced Monster Area: a gate panel to pick + summon custom monsters,
## glowing loot to grab, and survival XP while you're hunted.

const MONSTERS := [
	{"name": "Gloomclaw", "kind": "normal", "speed": 3.2, "h": 2.6, "w": 0.7, "tier": 1, "body": Color(0.06, 0.06, 0.07), "eye": Color(1, 0.1, 0.1), "blurb": "Tall shadow with red eyes"},
	{"name": "Static Twins", "kind": "twins", "speed": 3.4, "h": 1.9, "w": 0.8, "tier": 2, "body": Color(0.55, 0.57, 0.6), "eye": Color.WHITE, "blurb": "Two flickering twins"},
	{"name": "Long Legs Larry", "kind": "tall", "speed": 3.8, "h": 4.6, "w": 0.55, "tier": 3, "body": Color(0.17, 0.11, 0.08), "eye": Color(1, 0.88, 0.3), "blurb": "Reaches climbers"},
	{"name": "Mimic Crate", "kind": "mimic", "speed": 5.0, "h": 1.3, "w": 1.3, "tier": 4, "body": Color(0.48, 0.32, 0.19), "eye": Color(1, 0.1, 0.1), "blurb": "Pretends to be a crate"},
	{"name": "Error 404", "kind": "boss", "speed": 2.2, "h": 5.0, "w": 3.8, "tier": 5, "level": 4, "body": Color(0.08, 0.02, 0.1), "eye": Color(1, 0.1, 0.6), "blurb": "BOSS (LV 4): slap its 5 glowing cores"},
]

var size := Vector2(30, 24)
var live: Array = []
var boss: Node3D = null
var loot: Array[Node3D] = []
var selected := 0
var name_label: Label3D
var info_label: Label3D
var loot_timer := 0.0
var xp_bank := 0.0

func contains(p: Vector3) -> bool:
	var c := global_position
	return abs(p.x - c.x) < size.x / 2.0 and abs(p.z - c.z) < size.y / 2.0

## local-space clamp (monsters are children of the area)
func clamp_point(p: Vector3) -> Vector3:
	return Vector3(clamp(p.x, -size.x / 2.0 + 0.6, size.x / 2.0 - 0.6), 0.0, clamp(p.z, -size.y / 2.0 + 0.6, size.y / 2.0 - 0.6))

func random_point() -> Vector3:
	return clamp_point(Vector3(randf_range(-0.45, 0.45) * size.x, 0, randf_range(-0.45, 0.45) * size.y))

func build_panel(at: Vector3) -> void:
	var p := Node3D.new()
	add_child(p)
	p.global_position = at
	U.box(p, Vector3(0, 0.15, -0.06), Vector3(1.7, 1.1, 0.08), Color(0.12, 0.05, 0.05))
	U.box(p, Vector3(0, -0.6, -0.06), Vector3(0.2, 0.9, 0.2), Color(0.2, 0.15, 0.12))
	U.label(p, "CUSTOM MONSTERS", Vector3(0, 0.58, 0), 0.09, Color(1, 0.3, 0.25))
	name_label = U.label(p, "", Vector3(0, 0.38, 0), 0.11, Color.WHITE)
	info_label = U.label(p, "", Vector3(0, 0.22, 0), 0.05, Color(0.85, 0.8, 0.75))
	var grey := Color(0.3, 0.3, 0.35)
	Btn.make(p, Vector3(-0.6, -0.08, 0), Vector3(0.36, 0.22, 0.12), grey, "< PREV", 0.06, func(): _pick(-1))
	Btn.make(p, Vector3(0.6, -0.08, 0), Vector3(0.36, 0.22, 0.12), grey, "NEXT >", 0.06, func(): _pick(1))
	Btn.make(p, Vector3(-0.15, -0.08, 0.02), Vector3(0.5, 0.26, 0.16), Color(0.8, 0.08, 0.08), "SUMMON", 0.08, summon)
	Btn.make(p, Vector3(0.3, -0.08, 0), Vector3(0.28, 0.22, 0.12), Color(0.2, 0.2, 0.2), "CLEAR", 0.05, func(): clear(); GS.say("Monsters cleared"))
	_pick(0)

func _pick(d: int) -> void:
	selected = (selected + d + MONSTERS.size()) % MONSTERS.size()
	var m: Dictionary = MONSTERS[selected]
	name_label.text = m["name"].to_upper()
	name_label.modulate = m["eye"]
	info_label.text = "%s  ·  danger %d/5  ·  %d XP/sec" % [m["blurb"], m["tier"], m["tier"] * 2]

func summon() -> void:
	var d: Dictionary = MONSTERS[selected]
	if GS.level < d.get("level", 0):
		GS.say("%s unlocks at level %d" % [d["name"], d["level"]])
		return
	if d["kind"] == "boss":
		if boss != null:
			GS.say("Error 404 is already here!")
			return
		boss = load("res://boss.gd").new()
		add_child(boss)
		boss.position = Vector3(0, 0, -size.y * 0.3)
		boss.setup(self)
		GS.say("ERROR 404 HAS LOADED. SLAP ITS GLOWING CORES!")
		return
	var count := 2 if d["kind"] == "twins" else 1
	if live.size() + count > 6:
		GS.say("Too many monsters! Press CLEAR first.")
		return
	for i in count:
		var m: Node3D = load("res://monster.gd").new()
		add_child(m)
		m.position = clamp_point(Vector3(randf_range(-4, 4) + i * 1.5, 0, -size.y * 0.4))
		m.setup(d, self)
		live.append(m)
	GS.say("%s IS HUNTING..." % d["name"].to_upper())

func clear() -> void:
	for m in live:
		if is_instance_valid(m):
			m.queue_free()
	live.clear()
	if boss != null and is_instance_valid(boss):
		boss.queue_free()
	boss = null

func caught(by: String) -> void:
	GS.say("CAUGHT BY %s - back to lobby" % by.to_upper())
	var main = get_tree().current_scene
	main.buzz(true, 1.0)
	main.buzz(false, 1.0)
	clear()
	main.player.teleport(main.player.spawn)

func boss_defeated() -> void:
	boss = null
	GS.say("ERROR 404 DELETED!  +400 XP")
	GS.boss_won()

func _process(dt: float) -> void:
	var pl = get_tree().current_scene.player
	if pl == null:
		return
	loot_timer -= dt
	if loot_timer <= 0.0 and loot.size() < 8:
		loot_timer = 4.0
		var l := U.box(self, Vector3.ZERO, Vector3(0.2, 0.3, 0.2), Color(0.3, 1, 0.9), false, true)
		var p := random_point()
		p.y = randf_range(1.5, 3.0) if randf() < 0.35 else 0.35
		l.position = p
		loot.append(l)
	for i in range(loot.size() - 1, -1, -1):
		var l := loot[i]
		l.rotate_y(2.0 * dt)
		var lp := l.global_position
		if lp.distance_to(pl.hand(0).global_position) < 0.3 or lp.distance_to(pl.hand(1).global_position) < 0.3 or lp.distance_to(pl.head()) < 0.5:
			l.queue_free()
			loot.remove_at(i)
			GS.add_xp(25)
			GS.say("+25 XP")

	live = live.filter(func(m): return is_instance_valid(m))
	var hunting := live.size() > 0 or boss != null
	if hunting and contains(pl.head()) and not GS.active("freeze"):
		var tier := 0
		for m in live:
			tier = max(tier, m.def["tier"])
		if boss != null:
			tier = 5
		xp_bank += dt * tier * 2.0
		if xp_bank >= 1.0:
			var give := int(xp_bank)
			xp_bank -= give
			GS.add_xp(give)
