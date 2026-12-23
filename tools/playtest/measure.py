"""Measures every exported model for the simulator: the box around it and its triangles, level by level.

Usage: python measure.py [name ...]   (needs bpy). Writes sizes.json next to this file."""
import json, os, sys
import bpy
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
MODELS = os.path.join(HERE, "..", "..", "BERNEOXGame", "Assets", "Resources", "BERNEOX", "Models")
OUT = os.path.join(HERE, "sizes.json")


def measure(name):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    # The clips do not matter here and are most of the reading.
    bpy.ops.import_scene.fbx(filepath=os.path.join(MODELS, name + ".fbx"), use_anim=False)
    low, high, triangles = [1e9] * 3, [-1e9] * 3, {}
    for item in bpy.context.scene.objects:
        if item.type != "MESH":
            continue
        for corner in item.bound_box:
            p = item.matrix_world @ Vector(corner)
            # Blender looks at -Y with Z up; Unity looks at +Z with Y up, and mirrors X on import.
            for axis, value in enumerate((-p.x, p.z, -p.y)):
                low[axis], high[axis] = min(low[axis], value), max(high[axis], value)
        level = "1" if item.name.endswith("_LOD1") else "0"
        triangles[level] = triangles.get(level, 0) + sum(len(p.vertices) - 2 for p in item.data.polygons)
    return {"low": [round(v, 3) for v in low], "high": [round(v, 3) for v in high], "triangles": [triangles[k] for k in sorted(triangles)]}


names = sys.argv[1:] or sorted(f[:-4] for f in os.listdir(MODELS) if f.endswith(".fbx"))
known = json.load(open(OUT)) if sys.argv[1:] and os.path.exists(OUT) else {}
for name in names:
    known[name] = measure(name)
with open(OUT, "w") as out:
    out.write("{\n" + ",\n".join('  "%s": %s' % (k, json.dumps(known[k])) for k in sorted(known)) + "\n}\n")
