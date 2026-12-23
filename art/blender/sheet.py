"""Contact sheets to review the art:  python art/blender/sheet.py <trees|plants|structures|people|animals|things> picture.png [name ...]"""
import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy  # noqa: E402
from mathutils import Vector  # noqa: E402
import build  # noqa: E402


def stage(width, height, eye, look, angle, samples=24):
    bpy.ops.mesh.primitive_plane_add(size=300)
    ground = bpy.data.materials.new("Ground")
    ground.use_nodes = True
    ground.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (.09, .13, .05, 1)
    ground.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 1
    bpy.context.object.data.materials.append(ground)
    scene, camera = build.setup_render(width, height, samples, False)
    scene.cycles.use_denoising = True
    scene.cycles.max_bounces = 1
    camera.location = eye
    camera.rotation_euler = (Vector(look) - Vector(eye)).to_track_quat("-Z", "Y").to_euler()
    camera.data.angle = math.radians(angle)
    background = scene.world.node_tree.nodes["Background"]
    background.inputs[0].default_value, background.inputs[1].default_value = (.5, .62, .85, 1), .75
    build.light("SUN", (-5, -7, 6), 3.4, (1, .86, .66))
    return scene


def row(names, table, atlas, gap, y=0, low=False):
    import props
    x = 0
    for name in names:
        item = props.make(name, table[name][0], atlas, low)
        item.location = (x, y, 0)
        x += gap[name] if isinstance(gap, dict) else gap
    return x


if __name__ == "__main__":
    kind, path, only = sys.argv[1], os.path.abspath(sys.argv[2]), sys.argv[3:]
    atlas = build.reset()
    if kind == "trees":
        import nature
        trees = [n for n in nature.PLANTS if n.startswith("Tree_") and n not in ("Tree_Stump", "Tree_Ancient")]
        row(trees[3:], nature.PLANTS, atlas, 4.1)
        row(trees, nature.PLANTS, atlas, 3.6, 12, True)
        scene = stage(1500, 640, (17, -20, 6.5), (17, 2, 3), 76, 10)
    elif kind == "plants":
        import nature
        small = [n for n in nature.PLANTS if not n.startswith("Tree_")] + ["Tree_Stump"]
        row(small[:10], nature.PLANTS, atlas, 2.4, 3)
        row(small[10:], nature.PLANTS, atlas, 1.35)
        scene = stage(1500, 640, (9, -7, 4.4), (9, 1.4, .3), 80, 10)
    elif kind == "structures":
        import hub
        import structures
        places = {**structures.PLACES, **hub.PLACES}
        names = only or list(places)
        table = {n: (lambda b, r, low, f=places[n]: f(b, r),) for n in names}
        gap = float(os.environ.get("GAP", 14))
        row(names, table, atlas, gap)
        for item in bpy.data.objects:
            item.rotation_euler.z = math.radians(float(os.environ.get("TURN", 24)))
        middle, back = gap * (len(names) - 1) / 2, float(os.environ.get("BACK", 17)) + gap * (len(names) - 1) * .28
        scene = stage(1500, 640, (middle, -back, back * .36), (middle, 0, back * .13), 78, 10)
    elif kind == "people":
        import characters
        clip_name, second, turn = os.environ.get("CLIP", "Idle"), float(os.environ.get("AT", 0)), float(os.environ.get("TURN", 18))
        import animals
        names, gap = only or list(characters.CHARACTERS), float(os.environ.get("GAP", 1.25))
        for i, name in enumerate(names):
            before = set(bpy.data.actions)
            rig, _mesh = animals.ANIMALS[name](atlas) if name in animals.ANIMALS else characters.make(name, atlas)
            rig.location, rig.rotation_euler.z = (i * gap, 0, 0), math.radians(turn)
            clips = {a.name.split(".")[0]: a for a in bpy.data.actions if a not in before}
            rig.animation_data.action = clips.get(clip_name, clips["Idle"])
            if hasattr(rig.animation_data, "action_slot") and rig.animation_data.action.slots:
                rig.animation_data.action_slot = rig.animation_data.action.slots[0]
        if os.environ.get("LEG"):       # the leg that a walker can lose
            bpy.context.scene.frame_set(1)
            for rig in [o for o in bpy.data.objects if o.type == "ARMATURE"]:
                rig.pose.bones["Shin" + os.environ["LEG"]].scale = (.001,) * 3
        middle = gap * (len(names) - 1) / 2
        back, tall = max(2.6, middle * 1.35 + 1.6), float(os.environ.get("TALL", 1))
        if tall < 1:
            back = middle * 1.25 + 1.2
        scene = stage(1500, 640, (middle, -back, 1.5 * tall), (middle, 0, .98 * tall), 68, 14)
        scene.frame_set(1 + round(second * characters.FPS))
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
