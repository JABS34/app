"""
Builds every BERNEOX model and exports it to the Unity project.

    python art/blender/build.py            everything (needs the `bpy` module, Blender 5.x)
    python art/blender/build.py icons Item_Axe   only the item and piece icons, or those that start like that
    python art/blender/build.py models Tree_ Place_Barn   only the models whose name starts like that
    python art/blender/build.py part 1 4   a quarter of the models, to share the work between processes
    python art/blender/build.py sheet X.png  contact sheet to review the result

With Blender itself:  blender -b -P art/blender/build.py
"""
import json
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)

import bpy  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402
import animals  # noqa: E402
import atlas  # noqa: E402
import characters  # noqa: E402
import chess  # noqa: E402
import city  # noqa: E402
import hands  # noqa: E402
import hub  # noqa: E402
import props  # noqa: E402
import road  # noqa: E402
import settlement  # noqa: E402
import structures  # noqa: E402

OUT = os.path.normpath(os.path.join(HERE, "../../BERNEOXGame/Assets/Resources/BERNEOX"))
ATLAS = os.path.join(OUT, "Materials", "Props_Atlas.png")
GLOW = os.path.join(OUT, "Materials", "Props_Glow.png")
ROAD_ATLAS = os.path.join(OUT, "Materials", "Road_Atlas.png")
ROAD_GLOW = os.path.join(OUT, "Materials", "Road_Glow.png")
SURFACE = os.path.join(OUT, "Materials", "Props_Surface.png")
ROAD_SURFACE = os.path.join(OUT, "Materials", "Road_Surface.png")
FACTS = os.path.join(OUT, "World", "Places.json")
FLOOR = os.path.join(OUT, "Materials", "ForestFloor.png")
GRAIN = os.path.join(OUT, "Materials", "Ground_Grain.png")
FLOOR_NORMAL = os.path.join(OUT, "Materials", "ForestFloor_Normal.png")


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.render.fps = characters.FPS
    return paint("Props", ATLAS, GLOW, SURFACE)


def paint(name, atlas_path, glow_path, surface_path, relief=1.0):
    """The material of everything that is painted with a sheet. With no relief it is as the plainest phones draw it."""
    material = bpy.data.materials.new(name)
    material.use_nodes = True
    nodes, links = material.node_tree.nodes, material.node_tree.links
    shader = nodes["Principled BSDF"]
    shader.inputs["Roughness"].default_value = .85
    color, glow = nodes.new("ShaderNodeTexImage"), nodes.new("ShaderNodeTexImage")
    color.image, glow.image = bpy.data.images.load(atlas_path), bpy.data.images.load(glow_path)
    # The green channel of the vertices darkens what is close to the ground or inside a crown.
    data, split, shade = nodes.new("ShaderNodeVertexColor"), nodes.new("ShaderNodeSeparateColor"), nodes.new("ShaderNodeMix")
    data.layer_name, shade.data_type, shade.blend_type = "Data", "RGBA", "MULTIPLY"
    shade.inputs[0].default_value = 1
    links.new(data.outputs["Color"], split.inputs["Color"])
    links.new(color.outputs["Color"], shade.inputs[6])
    links.new(split.outputs["Green"], shade.inputs[7])
    where, painted = nodes.new("ShaderNodeNewGeometry"), shade.outputs[2]
    straight = where.outputs["Normal"]
    if relief:
        # Red and green are the slope, blue is the shine and alpha the bottom of the cracks: see atlas.surface.
        detail, parts, slope = nodes.new("ShaderNodeTexImage"), nodes.new("ShaderNodeSeparateColor"), nodes.new("ShaderNodeCombineColor")
        detail.image = bpy.data.images.load(surface_path)
        detail.image.colorspace_settings.name, detail.image.alpha_mode = "Non-Color", "CHANNEL_PACKED"
        links.new(detail.outputs["Color"], parts.inputs[0])
        links.new(parts.outputs[0], slope.inputs[0])
        links.new(parts.outputs[1], slope.inputs[1])
        slope.inputs[2].default_value = 1
        bend = nodes.new("ShaderNodeNormalMap")
        bend.inputs["Strength"].default_value = relief
        links.new(slope.outputs[0], bend.inputs["Color"])
        straight = bend.outputs[0]
        crack, plain = nodes.new("ShaderNodeMix"), nodes.new("ShaderNodeMapRange")
        crack.data_type, crack.blend_type = "RGBA", "MULTIPLY"
        crack.inputs[0].default_value = relief
        links.new(painted, crack.inputs[6])
        links.new(detail.outputs["Alpha"], crack.inputs[7])
        painted = crack.outputs[2]
        plain.name = "Shine"
        plain.inputs[3].default_value, plain.inputs[4].default_value = .9, .12
        links.new(parts.outputs[2], plain.inputs[0])
        links.new(plain.outputs[0], shader.inputs["Roughness"])
    links.new(painted, shader.inputs["Base Color"])
    # Leaves are lit the same from both sides, as in the game; Cycles would turn the normal around.
    flip, keep = nodes.new("ShaderNodeVectorMath"), nodes.new("ShaderNodeMix")
    flip.operation = "SCALE"
    flip.inputs["Scale"].default_value = -1
    keep.data_type = "VECTOR"
    links.new(straight, flip.inputs[0])
    links.new(where.outputs["Backfacing"], keep.inputs[0])
    links.new(straight, keep.inputs[4])
    links.new(flip.outputs[0], keep.inputs[5])
    links.new(keep.outputs[1], shader.inputs["Normal"])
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
        bake_anim_simplify_factor=.4, mesh_smooth_type="FACE", colors_type="LINEAR", path_mode="STRIP", embed_textures=False)


def triangles(item):
    return sum(len(p.vertices) - 2 for p in item.data.polygons)


def unity(p):
    """Blender looks at -Y with Z up; Unity looks at +Z with Y up, and mirrors X on import."""
    return [round(-p[0], 3), round(p[2], 3), round(-p[1], 3)]


def facts(name, item):
    """Colliders, lights and places to search of a model, for the code of the game."""
    return {
        "name": name,
        "solids": [{"center": unity(c), "size": [round(s[0], 3), round(s[2], 3), round(s[1], 3)], "turn": round(-turn, 1)} for c, s, turn in item.get("solids", [])],
        "lamps": [{"position": unity(p), "tone": tone, "radius": radius, "power": power} for p, tone, radius, power in item.get("lamps", [])],
        "marks": [{"name": mark, "position": unity(p), "turn": round(-turn, 1)} for mark, spots in item.get("marks", {}).items() for p, turn in spots],
    }


def jobs():
    """Every model as (name, function that exports it and returns its report)."""
    def simple(name, function):
        def run():
            item = props.make(name, function, reset())
            export(name, [item])
            return triangles(item), props.facts_of(item)
        return run

    def along_the_road(name):
        def run():
            reset()
            item = road.make(name, paint("Road", ROAD_ATLAS, ROAD_GLOW, ROAD_SURFACE))
            export(name, [item])
            return triangles(item), None
        return run

    def scenery(name, function, levels):
        def run():
            material = reset()
            objects = [props.make(name, function, material, low) for low in ((False, True) if levels else (False,))]
            if levels:      # Unity turns the _LOD0/_LOD1 suffixes into a LODGroup on import.
                for level, item in enumerate(objects):
                    item.name = item.data.name = "%s_LOD%d" % (name, level)
            export(name, objects)
            return [triangles(o) for o in objects], props.facts_of(objects[0])
        return run

    def rigged(name, function):
        def run():
            material = reset()
            rig, mesh = function(material)
            skins = [mesh]
            if name.startswith("Zombie_"):      # a crowd, so those that are far wear a simple skin over the same bones
                skins.append(characters.skin(name, material, rig, name + "_LOD1", low=True))
                mesh.name = mesh.data.name = name + "_LOD0"
            export(name, [rig] + skins, animated=True)
            return [triangles(s) for s in skins], None
        return run

    def pieces(name):
        def run():
            objects = characters.parts(name, reset())
            export("Parts_" + name, objects)
            return [triangles(o) for o in objects], None
        return run

    work = [("Item_" + k, simple("Item_" + k, f)) for k, f in props.ITEMS.items()] + [("Shelter_" + k, simple("Shelter_" + k, f)) for k, f in props.SHELTER.items()]
    work += [(k, scenery(k, f, levels)) for k, (f, levels) in props.SCENERY.items()]
    work += [(k, simple(k, f)) for k, f in {**structures.PLACES, **settlement.PLACES, **city.PLACES, **hub.PLACES, **chess.PLACES}.items()]
    work += [(k, rigged(k, lambda material, k=k: characters.make(k, material))) for k in characters.CHARACTERS]
    work += [(k, simple(k, f)) for k, f in hands.HANDS.items()]
    work += [("Parts_" + k, pieces(k)) for k in characters.COMES_APART]
    work += [(k, rigged(k, f)) for k, f in animals.ANIMALS.items()]
    work += [(k, along_the_road(k)) for k in road.PLACES]
    return work


def build_models(chosen):
    """Exports the chosen models. The facts of each go to a small file of their own, joined at the end."""
    folder = os.path.join(HERE, "__pycache__", "facts")
    os.makedirs(folder, exist_ok=True)
    for name, run in chosen:
        count, known = run()
        print(name, count)
        if known and (known["solids"] or known["lamps"] or known["marks"]):
            with open(os.path.join(folder, name + ".json"), "w") as out:
                json.dump(facts(name, known), out)


def join_facts():
    folder = os.path.join(HERE, "__pycache__", "facts")
    places = [json.load(open(os.path.join(folder, f))) for f in sorted(os.listdir(folder))]
    with open(FACTS, "w") as out:
        out.write('{"places":[\n' + ",\n".join(json.dumps(p, separators=(",", ":")) for p in places) + "\n]}\n")
    print(len(places), "places with facts")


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


def build_icons(wanted=()):
    """All of them, or only those whose name starts like that."""
    for prefix, table in (("Item_", props.ITEMS), ("Shelter_", props.SHELTER)):
        for key, function in table.items():
            if wanted and not (prefix + key).startswith(tuple(wanted)):
                continue
            material = reset()
            item = props.make(prefix + key, function, material)
            weapon = key in ("Knife", "Bat", "Axe", "Hammer", "Pickaxe", "Bow")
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
    for name in characters.CHARACTERS:
        portrait = "Portrait_" + (name[9:] or "Me")
        if not name.startswith("Survivor") or wanted and not portrait.startswith(tuple(wanted)):
            continue
        # Head and shoulders, for the dialogues.
        rig, mesh = characters.make(name, reset())
        rig.rotation_euler.z = math.radians(24)
        rig.animation_data.action = next(a for a in bpy.data.actions if a.name.split(".")[0] == "Idle")
        rig.animation_data.action_slot = rig.animation_data.action.slots[0]
        scene, camera = setup_render(256, 256, 48, True)
        scene.frame_set(20)
        body = characters.CHARACTERS[name][0]
        camera.location, camera.rotation_euler = (0, -4, body.neck + .1), (math.radians(90), 0, 0)
        camera.data.type, camera.data.ortho_scale = "ORTHO", .78
        light("SUN", (-2, -3, 3), 3.4, (1, .94, .84))
        light("SUN", (3, -.5, 1), 1.5, (.6, .66, 1))
        scene.render.filepath = os.path.join(OUT, "Icons", portrait + ".png")
        bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    arguments = sys.argv[1:] if "--" not in sys.argv else sys.argv[sys.argv.index("--") + 1:]
    task = arguments[0] if arguments else "all"
    for folder in ("Materials", "Models", "Icons", "World"):
        os.makedirs(os.path.join(OUT, folder), exist_ok=True)
    if task in ("all", "textures"):
        atlas.build(ATLAS, GLOW)
        atlas.build(ROAD_ATLAS, ROAD_GLOW, atlas.ROAD)
        atlas.surface(SURFACE)
        atlas.surface(ROAD_SURFACE, atlas.ROAD)
        atlas.forest_floor(FLOOR, FLOOR_NORMAL)
        atlas.ground_grain(GRAIN)
    everything = jobs()
    if task in ("all", "part", "models"):
        share = everything
        if task == "part":
            index, count = int(arguments[1]), int(arguments[2])
            share = everything[index - 1::count]
        elif task == "models":
            share = [job for job in everything if job[0].startswith(tuple(arguments[1:]))]
        build_models(share)
    if task in ("all", "facts"):
        join_facts()
    if task in ("all", "icons"):
        build_icons(arguments[1:] if task == "icons" else ())
