class_name U
## Low-poly building helpers: every model in the demo is made from simple shapes.

const LAYER_WORLD := 1
const LAYER_PLAYER := 2
const LAYER_HAND := 4
const LAYER_BUTTON := 8

static var _mats := {}

static func mat(c: Color, glow := false) -> StandardMaterial3D:
	var key := c.to_html() + ("g" if glow else "")
	if _mats.has(key):
		return _mats[key]
	var m := StandardMaterial3D.new()
	m.albedo_color = c
	m.roughness = 0.95
	if glow:
		m.emission_enabled = true
		m.emission = c
		m.emission_energy_multiplier = 1.6
	_mats[key] = m
	return m

static func _mesh_node(mesh: Mesh, c: Color, glow: bool) -> MeshInstance3D:
	var mi := MeshInstance3D.new()
	mi.mesh = mesh
	mi.material_override = mat(c, glow)
	return mi

## A box. collide = solid you can grab/climb.
static func box(parent: Node, pos: Vector3, size: Vector3, c: Color, collide := true, glow := false) -> Node3D:
	var m := BoxMesh.new()
	m.size = size
	return _place(parent, pos, m, c, collide, glow, _box_shape(size))

static func ball(parent: Node, pos: Vector3, d: float, c: Color, collide := false, glow := false) -> Node3D:
	var m := SphereMesh.new()
	m.radius = d / 2.0
	m.height = d
	m.radial_segments = 12
	m.rings = 6
	var s := SphereShape3D.new()
	s.radius = d / 2.0
	return _place(parent, pos, m, c, collide, glow, s)

static func cyl(parent: Node, pos: Vector3, d: float, h: float, c: Color, collide := true, glow := false) -> Node3D:
	var m := CylinderMesh.new()
	m.top_radius = d / 2.0
	m.bottom_radius = d / 2.0
	m.height = h
	m.radial_segments = 10
	var s := CylinderShape3D.new()
	s.radius = d / 2.0
	s.height = h
	return _place(parent, pos, m, c, collide, glow, s)

static func _box_shape(size: Vector3) -> BoxShape3D:
	var s := BoxShape3D.new()
	s.size = size
	return s

static func _place(parent: Node, pos: Vector3, mesh: Mesh, c: Color, collide: bool, glow: bool, shape: Shape3D) -> Node3D:
	var node: Node3D
	if collide:
		var body := StaticBody3D.new()
		body.collision_layer = LAYER_WORLD
		var cs := CollisionShape3D.new()
		cs.shape = shape
		body.add_child(cs)
		body.add_child(_mesh_node(mesh, c, glow))
		node = body
	else:
		node = _mesh_node(mesh, c, glow)
	parent.add_child(node)
	node.position = pos
	return node

## World text. billboard = always faces you.
static func label(parent: Node, text: String, pos: Vector3, height: float, c: Color, billboard := false) -> Label3D:
	var l := Label3D.new()
	l.text = text
	l.font_size = 64
	l.pixel_size = height / 64.0
	l.modulate = c
	l.outline_size = 8
	l.outline_modulate = Color(0, 0, 0, 0.8)
	if billboard:
		l.billboard = BaseMaterial3D.BILLBOARD_FIXED_Y
	parent.add_child(l)
	l.position = pos
	return l
