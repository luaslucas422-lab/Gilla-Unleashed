extends Node
## Level, XP, mod toggles and boss kills. Saved in the browser (user://).

signal changed
signal toast(text: String)

const SAVE := "user://gilla_demo.json"

# Demo: levels come much faster than in the full game.
const MENUS := [
	{"id": "blue", "name": "Blue Menu", "level": 1, "col": Color(0.23, 0.55, 1.0),
		"mods": [["speed", "Speed Boost"], ["platforms", "Platforms"], ["longarms", "Long Arms"]]},
	{"id": "icarus", "name": "Icarus Menu", "level": 3, "col": Color(1.0, 0.7, 0.23),
		"mods": [["fly", "Fly"], ["lowgrav", "Low Gravity"], ["nightvision", "Night Vision"]]},
	{"id": "static", "name": "Static Menu", "level": 5, "col": Color(0.8, 0.82, 0.85),
		"mods": [["esp", "Monster ESP"], ["slowmon", "Slow Monsters"], ["freeze", "Freeze Monsters"]]},
	{"id": "boss", "name": "Boss Menu", "level": 0, "boss": true, "col": Color(1.0, 0.15, 0.6),
		"mods": [["strongpunch", "Strong Punch"]]},
]

var level := 1
var xp := 0
var boss_kills := 0
var mods := {}

func _ready() -> void:
	load_game()

func need(l: int) -> int:
	return 120 + 80 * l

func add_xp(n: int) -> void:
	xp += n
	var up := false
	while xp >= need(level):
		xp -= need(level)
		level += 1
		up = true
		say("LEVEL %d!" % level)
		for m in MENUS:
			if not m.get("boss", false) and m["level"] == level:
				say("%s UNLOCKED - press X" % m["name"].to_upper())
	save_game()
	changed.emit()

func owns(m: Dictionary) -> bool:
	if m.get("boss", false):
		return boss_kills >= 1
	return level >= m["level"]

func mod_on(id: String) -> bool:
	return mods.get(id, false)

func set_mod(id: String, on: bool) -> void:
	mods[id] = on
	save_game()
	changed.emit()

## A mod works only if it's switched on and its menu is unlocked.
func active(id: String) -> bool:
	if not mod_on(id):
		return false
	for m in MENUS:
		for d in m["mods"]:
			if d[0] == id:
				return owns(m)
	return false

func boss_won() -> void:
	boss_kills += 1
	add_xp(400)
	if boss_kills == 1:
		say("BOSS MENU UNLOCKED - Strong Punch (fist = grip + trigger)")
	save_game()
	changed.emit()

func say(t: String) -> void:
	toast.emit(t)

func save_game() -> void:
	var f := FileAccess.open(SAVE, FileAccess.WRITE)
	if f:
		f.store_string(JSON.stringify({"level": level, "xp": xp, "boss": boss_kills, "mods": mods}))

func load_game() -> void:
	if not FileAccess.file_exists(SAVE):
		return
	var f := FileAccess.open(SAVE, FileAccess.READ)
	if f == null:
		return
	var d = JSON.parse_string(f.get_as_text())
	if typeof(d) != TYPE_DICTIONARY:
		return
	level = int(d.get("level", 1))
	xp = int(d.get("xp", 0))
	boss_kills = int(d.get("boss", 0))
	mods = d.get("mods", {})
