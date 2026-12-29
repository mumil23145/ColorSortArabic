extends Node3D

const CAPACITY := 4
const LEVELS := [
    [0, 1, 2, 0, 1, 2, 0, 1, 2, 0, 1, 2, -1, -1, -1, -1],
    [2, 0, 1, 0, 1, 0, 1, 2, 1, 2, 0, 2, -1, -1, -1, -1]
]
const PALETTE := [Color(0.42, 0.12, 0.92), Color(0.08, 0.48, 1.0), Color(1.0, 0.62, 0.06)]
const SPACING := 0.64
const MARBLE_RADIUS := 0.31

var tubes: Array = []
var stacks: Array = []
var history: Array = []
var level_index := 0
var selected := -1
var busy := false
var solved := false
var move_count := 0
var hud: CanvasLayer
var status_label: Label
var moves_label: Label
var undo_button: Button
var restart_button: Button
var next_button: Button
var camera: Camera3D
var highlights: Array = []

func _ready() -> void:
    _build_stage()
    _build_board()
    _build_hud()
    _apply_level(0)
    _refresh_hud()

func _build_stage() -> void:
    camera = Camera3D.new()
    add_child(camera)
    camera.position = Vector3(0, 0.0, 12.5)
    camera.rotation_degrees = Vector3(0, 0, 0)
    camera.projection = Camera3D.PROJECTION_ORTHOGONAL
    camera.size = 10.5
    camera.current = true

    var world := WorldEnvironment.new()
    var environment := Environment.new()
    environment.background_mode = Environment.BG_COLOR
    environment.background_color = Color(0.035, 0.045, 0.075)
    environment.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
    environment.ambient_light_color = Color(0.32, 0.37, 0.48)
    environment.ambient_light_energy = 0.7
    world.environment = environment
    add_child(world)

    var key := DirectionalLight3D.new()
    key.rotation_degrees = Vector3(-35, -25, 0)
    key.light_color = Color(1.0, 0.79, 0.55)
    key.light_energy = 1.5
    key.shadow_enabled = true
    add_child(key)

    var fill := OmniLight3D.new()
    fill.position = Vector3(0, 1.5, 3.0)
    fill.light_color = Color(0.35, 0.55, 1.0)
    fill.light_energy = 1.2
    fill.omni_range = 12.0
    add_child(fill)

    var floor := MeshInstance3D.new()
    var slab := BoxMesh.new()
    slab.size = Vector3(12, 0.3, 4)
    floor.mesh = slab
    floor.position = Vector3(0, -4.0, 0)
    var wood := StandardMaterial3D.new()
    wood.albedo_color = Color(0.105, 0.043, 0.027)
    wood.metallic = 0.12
    wood.roughness = 0.62
    floor.material_override = wood
    add_child(floor)

func _build_board() -> void:
    for i in range(4):
        var tube := Node3D.new()
        tube.name = "Tube_%d" % (i + 1)
        tube.position = Vector3(-1.35 if i % 2 == 0 else 1.35, 1.65 if i < 2 else -1.9, 0)
        add_child(tube)
        tubes.append(tube)
        _make_tube_visual(tube)
        highlights.append(_make_highlight(tube))

func _make_tube_visual(parent: Node3D) -> void:
    var glass := MeshInstance3D.new()
    var cylinder := CylinderMesh.new()
    cylinder.top_radius = 0.70
    cylinder.bottom_radius = 0.70
    cylinder.height = 3.3
    cylinder.radial_segments = 64
    glass.mesh = cylinder
    var material := StandardMaterial3D.new()
    material.albedo_color = Color(0.45, 0.72, 0.9, 0.16)
    material.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
    material.shading_mode = BaseMaterial3D.SHADING_MODE_PER_PIXEL
    material.metallic = 0.12
    material.roughness = 0.08
    material.cull_mode = BaseMaterial3D.CULL_DISABLED
    glass.material_override = material
    parent.add_child(glass)

    var rim := MeshInstance3D.new()
    var torus := TorusMesh.new()
    torus.inner_radius = 0.64
    torus.outer_radius = 0.72
    rim.mesh = torus
    rim.position.y = 1.65
    rim.material_override = _metal_material(Color(0.55, 0.72, 0.86), 0.68)
    parent.add_child(rim)

    var foot := MeshInstance3D.new()
    var foot_mesh := TorusMesh.new()
    foot_mesh.inner_radius = 0.65
    foot_mesh.outer_radius = 0.73
    foot.mesh = foot_mesh
    foot.position.y = -1.62
    foot.material_override = _metal_material(Color(0.48, 0.29, 0.12), 0.28)
    parent.add_child(foot)

func _make_highlight(parent: Node3D) -> MeshInstance3D:
    var halo := MeshInstance3D.new()
    var ring := TorusMesh.new()
    ring.inner_radius = 0.68
    ring.outer_radius = 0.76
    halo.mesh = ring
    halo.position.y = 1.78
    var material := StandardMaterial3D.new()
    material.albedo_color = Color(1.0, 0.62, 0.16)
    material.emission_enabled = true
    material.emission = Color(1.0, 0.32, 0.04)
    material.emission_energy_multiplier = 1.3
    material.metallic = 0.7
    material.roughness = 0.22
    halo.material_override = material
    halo.visible = false
    parent.add_child(halo)
    return halo

func _process(_delta: float) -> void:
    var pulse := 1.0 + sin(Time.get_ticks_msec() * 0.0032) * 0.035
    for i in range(highlights.size()):
        var active: bool = solved or i == selected
        highlights[i].visible = active
        if active:
            highlights[i].scale = Vector3.ONE * pulse

func _metal_material(color: Color, rough: float) -> StandardMaterial3D:
    var m := StandardMaterial3D.new()
    m.albedo_color = color
    m.metallic = 0.78
    m.roughness = rough
    return m

func _make_marble(color_index: int) -> MeshInstance3D:
    var marble := MeshInstance3D.new()
    var sphere := SphereMesh.new()
    sphere.radius = MARBLE_RADIUS
    sphere.height = MARBLE_RADIUS * 2.0
    sphere.radial_segments = 32
    sphere.rings = 20
    marble.mesh = sphere
    var m := StandardMaterial3D.new()
    m.albedo_color = PALETTE[color_index]
    m.metallic = 0.08
    m.roughness = 0.12
    m.clearcoat_enabled = true
    m.clearcoat = 1.0
    m.clearcoat_roughness = 0.08
    marble.material_override = m
    return marble

func _apply_level(index: int) -> void:
    level_index = index
    history.clear()
    move_count = 0
    selected = -1
    solved = false
    stacks.clear()
    for tube in tubes:
        for child in tube.get_children():
            if child is MeshInstance3D and child.name.begins_with("Marble_"):
                child.queue_free()
        stacks.append([])
    var layout: Array = LEVELS[index]
    for tube_index in range(4):
        for slot in range(CAPACITY):
            var color_index: int = layout[tube_index * CAPACITY + slot]
            if color_index >= 0:
                var marble := _make_marble(color_index)
                marble.name = "Marble_%d" % stacks[tube_index].size()
                tubes[tube_index].add_child(marble)
                stacks[tube_index].append(color_index)
                _place_marble(marble, stacks[tube_index].size() - 1)
    _refresh_hud()

func _place_marble(marble: MeshInstance3D, slot: int) -> void:
    marble.position = Vector3(0, -1.34 + slot * SPACING, -0.12)

func _unhandled_input(event: InputEvent) -> void:
    if busy:
        return
    if event is InputEventScreenTouch and event.pressed:
        _pick_tube(event.position)
    elif event is InputEventMouseButton and event.pressed and event.button_index == MOUSE_BUTTON_LEFT:
        _pick_tube(event.position)

func _pick_tube(screen_pos: Vector2) -> void:
    var from := camera.project_ray_origin(screen_pos)
    var direction := camera.project_ray_normal(screen_pos)
    var plane := Plane(Vector3(0, 0, 1), 0)
    var hit = plane.intersects_ray(from, direction)
    if hit == null:
        return
    var p: Vector3 = hit
    var index := -1
    for i in range(tubes.size()):
        if absf(p.x - tubes[i].position.x) < 0.85 and absf(p.y - tubes[i].position.y) < 1.9:
            index = i
            break
    if index >= 0:
        _select_tube(index)

func _select_tube(index: int) -> void:
    if solved:
        return
    if selected < 0:
        if not stacks[index].is_empty():
            selected = index
    elif selected == index:
        selected = -1
    else:
        if _valid_move(selected, index):
            _move_marble(selected, index)
        elif not stacks[index].is_empty():
            selected = index
        else:
            selected = -1
    _refresh_hud()

func _valid_move(source: int, target: int) -> bool:
    if stacks[source].is_empty() or stacks[target].size() >= CAPACITY:
        return false
    return stacks[target].is_empty() or stacks[target][-1] == stacks[source][-1]

func _move_marble(source: int, target: int, animate: bool = true) -> void:
    var marble: MeshInstance3D = _find_top_marble(source)
    if marble == null:
        return
    var color_index: int = stacks[source].pop_back()
    stacks[target].append(color_index)
    marble.reparent(tubes[target], true)
    var start := marble.position
    var finish := Vector3(0, -1.34 + (stacks[target].size() - 1) * SPACING, -0.12)
    if animate:
        var tween := create_tween()
        tween.set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_IN_OUT)
        tween.tween_property(marble, "position", Vector3(0, 0.9, 0.4), 0.28)
        tween.tween_property(marble, "position", finish, 0.34)
        busy = true
        await tween.finished
    else:
        marble.position = finish
    var record := {"source": source, "target": target, "color": color_index}
    history.append(record)
    move_count += 1
    busy = false
    selected = -1
    solved = _is_solved()
    _refresh_hud()

func _find_top_marble(tube_index: int) -> MeshInstance3D:
    var result: MeshInstance3D
    for child in tubes[tube_index].get_children():
        if child is MeshInstance3D and child.name.begins_with("Marble_"):
            if result == null or child.position.y > result.position.y:
                result = child
    return result

func _is_solved() -> bool:
    for stack in stacks:
        if stack.is_empty():
            continue
        if stack.size() != CAPACITY:
            return false
        for color_index in stack:
            if color_index != stack[0]:
                return false
    return true

func _undo(animate: bool = true) -> void:
    if busy or history.is_empty():
        return
    var record: Dictionary = history.pop_back()
    var marble := _find_top_marble(record.target)
    var color_index: int = stacks[record.target].pop_back()
    stacks[record.source].append(color_index)
    if marble:
        marble.reparent(tubes[record.source], true)
        var finish := Vector3(0, -1.34 + (stacks[record.source].size() - 1) * SPACING, -0.12)
        if animate:
            var tween := create_tween()
            tween.set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_IN_OUT)
            tween.tween_property(marble, "position", Vector3(0, 0.9, 0.4), 0.28)
            tween.tween_property(marble, "position", finish, 0.34)
            busy = true
            await tween.finished
        else:
            marble.position = finish
    move_count = maxi(0, move_count - 1)
    busy = false
    selected = -1
    solved = _is_solved()
    _refresh_hud()

func _restart() -> void:
    if not busy:
        _apply_level(level_index)

func _next() -> void:
    if solved and level_index + 1 < LEVELS.size():
        _apply_level(level_index + 1)

func _build_hud() -> void:
    hud = CanvasLayer.new()
    add_child(hud)
    var root := Control.new()
    root.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
    hud.add_child(root)
    var panel := PanelContainer.new()
    panel.position = Vector2(22, 22)
    panel.size = Vector2(676, 145)
    root.add_child(panel)
    var box := VBoxContainer.new()
    panel.add_child(box)
    status_label = Label.new()
    status_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
    status_label.add_theme_font_size_override("font_size", 22)
    box.add_child(status_label)
    moves_label = Label.new()
    moves_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
    moves_label.add_theme_color_override("font_color", Color(1, 0.76, 0.38))
    moves_label.add_theme_font_size_override("font_size", 18)
    box.add_child(moves_label)
    var row := HBoxContainer.new()
    row.add_theme_constant_override("separation", 10)
    box.add_child(row)
    undo_button = _make_button("UNDO", _undo)
    restart_button = _make_button("RESTART", _restart)
    next_button = _make_button("NEXT", _next)
    row.add_child(undo_button)
    row.add_child(restart_button)
    row.add_child(next_button)

func _make_button(caption: String, action: Callable) -> Button:
    var button := Button.new()
    button.text = caption
    button.size_flags_horizontal = Control.SIZE_EXPAND_FILL
    button.custom_minimum_size.y = 54
    button.pressed.connect(action)
    return button

func _refresh_hud() -> void:
    if not is_instance_valid(status_label):
        return
    status_label.text = "Level complete! Tap NEXT" if solved else "Tap a tube, then choose a matching or empty tube"
    moves_label.text = "LEVEL %d / %d     MOVES %d" % [level_index + 1, LEVELS.size(), move_count]
    undo_button.disabled = history.is_empty() or busy
    restart_button.disabled = busy
    next_button.disabled = not solved or level_index + 1 >= LEVELS.size()
    queue_redraw()

func _draw() -> void:
    pass
