"""
Builds every BERNEOX model and exports it to the Unity project.

    python art/blender/build.py            everything (needs the `bpy` module, Blender 5.x)
    python art/blender/build.py icons      only the item and piece icons
    python art/blender/build.py sheet X.png  contact sheet to review the result

With Blender itself:  blender -b -P art/blender/build.py
"""
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)

import bpy  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402
import atlas  # noqa: E402
import characters  # noqa: E402
import props  # noqa: E402

OUT = os.path.normpath(os.path.join(HERE, "../../BERNEOXGame/Assets/Resources/BERNEOX"))
ATLAS = os.path.join(OUT, "Materials", "Props_Atlas.png")
GLOW = os.path.join(OUT, "Materials", "Props_Glow.png")
FLOOR = os.path.join(OUT, "Materials", "ForestFloor.png")
FLOOR_NORMAL = os.path.join(OUT, "Materials", "ForestFloor_Normal.png")


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.render.fps = characters.FPS
    material = bpy.data.materials.new("Props")
    material.use_nodes = True
    nodes, links = material.node_tree.nodes, material.node_tree.links
    shader = nodes["Principled BSDF"]
    shader.inputs["Roughness"].default_value = .85
    color, glow = nodes.new("ShaderNodeTexImage"), nodes.new("ShaderNodeTexImage")
    color.image, glow.image = bpy.data.images.load(ATLAS), bpy.data.images.load(GLOW)
    links.new(color.outputs["Color"], shader.inputs["Base Color"])
    links.new(glow.outputs["Color"], shader.inputs["Emission Color"])
    shader.inputs["Emission Strength"].default_value = 2.5
    return material


def export(name, objects, animated=False):
    bpy.ops.object.select_all(action="DESELECT")
    for item in objects:
        item.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(OUT, "Models", name + ".fbx"), use_selection=True, object_types={"ARMATURE", "MESH"},
        apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
        # Armatures cannot bake the axis change; Unity then keeps it in the child objects.
        bake_space_transform=not animated, add_leaf_bones=False, primary_bone_axis="Y", secondary_bone_axis="X",
        bake_anim=animated, bake_anim_use_all_actions=animated, bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True,
        bake_anim_simplify_factor=.4, mesh_smooth_type="FACE", path_mode="STRIP", embed_textures=False)


def triangles(item):
    return sum(len(p.vertices) - 2 for p in item.data.polygons)


def build_models():
    report = []
    for key, function in props.ITEMS.items():
        item = props.make("Item_" + key, function, reset())
        export(item.name, [item])
        report.append((item.name, triangles(item)))
    for key, function in props.SHELTER.items():
        item = props.make("Shelter_" + key, function, reset())
        export(item.name, [item])
        report.append((item.name, triangles(item)))
    for name, (function, levels) in props.SCENERY.items():
        material = reset()
        if levels:
            # Unity turns the _LOD0/_LOD1 suffixes into a LODGroup on import.
            objects = [props.make(name, function, material, low) for low in (False, True)]
            for level, item in enumerate(objects):
                item.name = item.data.name = "%s_LOD%d" % (name, level)
        else:
            objects = [props.make(name, function, material, False)]
        export(name, objects)
        report.append((name, [triangles(o) for o in objects]))
    for name in characters.CHARACTERS:
        rig, mesh = characters.make(name, reset())
        export(name, [rig, mesh], animated=True)
        report.append((name, triangles(mesh), sorted(a.name for a in bpy.data.actions)))
    for line in report:
        print(*line)


def light(kind, location, energy, color, size=2.0, target=(0, 0, 0)):
    data = bpy.data.lights.new(kind, kind)
    data.energy, data.color = energy, color
    if kind == "AREA":
        data.size = size
    item = bpy.data.objects.new(kind, data)
    item.location = location
    item.rotation_euler = (Vector(target) - Vector(location)).to_track_quat("-Z", "Y").to_euler()
    bpy.context.collection.objects.link(item)
    return item


def setup_render(width, height, samples, transparent):
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.samples = samples
    scene.cycles.use_denoising = False
    scene.render.resolution_x, scene.render.resolution_y = width, height
    scene.render.film_transparent = transparent
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    scene.view_settings.view_transform = "Standard"
    scene.world = bpy.data.worlds.new("World")
    scene.world.use_nodes = True
    background = scene.world.node_tree.nodes["Background"]
    background.inputs[0].default_value = (.55, .5, .75, 1)
    background.inputs[1].default_value = .55
    camera = bpy.data.objects.new("Camera", bpy.data.cameras.new("Camera"))
    bpy.context.collection.objects.link(camera)
    scene.camera = camera
    return scene, camera


def frame(camera, item, direction, margin):
    """Orthographic camera that fits the object whatever its proportions."""
    camera.data.type = "ORTHO"
    camera.rotation_euler = Vector(direction).to_track_quat("Z", "Y").to_euler()
    bpy.context.view_layer.update()
    inverse = camera.matrix_world.to_3x3().inverted()
    points = [inverse @ (item.matrix_world @ v.co) for v in item.data.vertices]
    low = Vector((min(p[i] for p in points) for i in range(3)))
    high = Vector((max(p[i] for p in points) for i in range(3)))
    camera.location = camera.matrix_world.to_3x3() @ Vector(((low.x + high.x) / 2, (low.y + high.y) / 2, high.z + 3))
    camera.data.ortho_scale = max(high.x - low.x, high.y - low.y) * margin


def build_icons():
    for prefix, table in (("Item_", props.ITEMS), ("Shelter_", props.SHELTER)):
        for key, function in table.items():
            material = reset()
            item = props.make(prefix + key, function, material)
            weapon = key in ("Knife", "Bat", "Axe", "Hammer", "Bow")
            if weapon or key == "Arrow":
                # Weapons read best leaning, with the blade towards the light.
                turn = Matrix.Rotation(math.radians(-90 if key != "Arrow" else 0), 4, "Z")
                item.matrix_world = Matrix.Rotation(math.radians(38), 4, "Y") @ turn
            scene, camera = setup_render(128, 128, 48, True)
            bpy.context.view_layer.update()
            frame(camera, item, (0, -1, .28) if weapon or key == "Arrow" else (.5, -1, .62) if prefix == "Item_" else (.42, -1, .4 if key != "Roof" else .8), 1.08)
            light("SUN", (-2, -3, 4), 3.4, (1, .96, .88))
            light("SUN", (3, -1, 1), 1.2, (.7, .62, 1))
            scene.render.filepath = os.path.join(OUT, "Icons", prefix + key + ".png")
            bpy.ops.render.render(write_still=True)


def build_sheet(path):
    """Everything in one picture, only to review the art."""
    material = reset()
    x = 0
    for name in characters.CHARACTERS:
        rig, _mesh = characters.make(name, material)
        rig.location = (x, 0, 0)
        clip = [a for a in bpy.data.actions if a.name.startswith("Idle" if x == 0 else "Walk")][-1]
        rig.animation_data.action = clip
        x += 1.3
    row = 0
    for table, prefix, gap in ((props.SHELTER, "Shelter_", 3.6),):
        for i, (key, function) in enumerate(table.items()):
            props.make(prefix + key, function, material).location = (-4 + i * gap, 5, 0)
    for i, (key, function) in enumerate(props.ITEMS.items()):
        item = props.make("Item_" + key, function, material)
        item.location = (-3.2 + i * .85, -1.5, .16 if key in ("Knife", "Bat", "Axe", "Hammer") else .56 if key == "Bow" else 0)
    trees = [n for n in props.SCENERY if n.startswith("Tree_") and n != "Tree_Stump"]
    for i, name in enumerate(trees):
        props.make(name, props.SCENERY[name][0], material, False).location = (-10 + i * 4.2, 13, 0)
        props.make(name, props.SCENERY[name][0], material, True).location = (-10 + i * 4.2, 19, 0)
    for i, name in enumerate(("Tree_Stump", "Rock_A", "Rock_B", "Rock_C", "Bush_Dry_A", "Bush_Dry_B", "Workbench", "Wreck_Car")):
        props.make(name, props.SCENERY[name][0], material, False).location = (-7 + i * 2.2 + (1.2 if i > 6 else 0), 2.4, 0)
    bpy.ops.mesh.primitive_plane_add(size=80)
    ground = bpy.data.materials.new("Ground")
    ground.use_nodes = True
    ground.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (.16, .15, .2, 1)
    bpy.context.object.data.materials.append(ground)
    scene, camera = setup_render(1600, 900, 40, False)
    camera.location = (2.2, -9.5, 5.4)
    camera.rotation_euler = (Vector((1.7, 4, .7)) - camera.location).to_track_quat("-Z", "Y").to_euler()
    camera.data.angle = math.radians(68)
    light("SUN", (-4, -6, 7), 3.2, (1, .95, .88))
    scene.frame_set(9)
    scene.render.filepath = os.path.abspath(path)
    bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    arguments = sys.argv[1:] if "--" not in sys.argv else sys.argv[sys.argv.index("--") + 1:]
    for folder in ("Materials", "Models", "Icons"):
        os.makedirs(os.path.join(OUT, folder), exist_ok=True)
    atlas.build(ATLAS, GLOW)
    atlas.forest_floor(FLOOR, FLOOR_NORMAL)
    if arguments[:1] == ["sheet"]:
        build_sheet(arguments[1])
    else:
        if arguments[:1] != ["icons"]:
            build_models()
        build_icons()
