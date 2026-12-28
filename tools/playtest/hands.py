"""Draws the poses of the hands written by the session «manos», many in one sheet. Usage: python hands.py <manos.json> <out.png> [grip] [name ...]

Needs bpy, like view.py. Only the hands, with a plain light: the forest is drawn by view.py."""
import json, math, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "..", "art", "blender"))
import bpy
import numpy as np
from mathutils import Matrix, Quaternion, Vector
import build, hands, props

FIELD, WIDE, COLS, W = 68, 20 / 9, int(os.environ.get("COLS", 5)), int(os.environ.get("W", 380))
poses = [p for p in json.load(open(sys.argv[1])) if (len(sys.argv) < 4 or p["grip"] == sys.argv[3]) and (len(sys.argv) < 5 or any(p["name"].startswith(n) for n in sys.argv[4:]))]
H = int(W / WIDE)
material = build.reset()
FLIP = Matrix(((-1, 0, 0, 0), (0, 0, -1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))      # Unity to Blender


def place(part):
    x, y, z, qx, qy, qz, qw = part
    unity = Matrix.Translation((x, y, z)) @ Quaternion((qw, qx, qy, qz)).to_matrix().to_4x4()
    return FLIP @ unity @ FLIP.inverted()


kept = {}


def model(name):
    if name not in kept:
        item = props.make(name, hands.HANDS[name] if name in hands.HANDS else props.ITEMS[name[5:]], material)
        kept[name] = item.data
        bpy.data.objects.remove(item)
    return kept[name]


shown = []


def put(name, matrix):
    item = bpy.data.objects.new(name, model(name))
    bpy.context.scene.collection.objects.link(item)
    item.matrix_world = matrix
    shown.append(item)


scene, camera = build.setup_render(W, H, 12, False)
camera.data.sensor_fit = "VERTICAL"
camera.data.angle = math.radians(FIELD)
camera.data.clip_start = .03
camera.matrix_world = Matrix(((-1, 0, 0, 0), (0, 0, 1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))
build.light("SUN", (1.5, 2.5, 4), 3.0, (1, .97, .9))
build.light("SUN", (-2, 1, 1), .8, (.7, .78, 1))
sheet = np.zeros((-(-len(poses) // COLS) * (H + 4), COLS * (W + 4), 3), np.float32)
for i, p in enumerate(poses):
    for item in shown:
        bpy.data.objects.remove(item)
    shown.clear()
    item, right, left, sleeve_r, sleeve_l = (place(part) for part in p["parts"])
    put("Hands_%sR" % ("Open" if p["open"][0] else "Bare" if p["grip"] == "Fists" else "Fist"), right)
    put("Hands_%sL" % ("Open" if p["open"][1] else "Bare" if p["free"] and p["grip"] != "Bow" else "Fist"), left)
    put("Hands_SleeveR", sleeve_r)
    put("Hands_SleeveL", sleeve_l)
    if p["grip"] == "Bow":
        put("Hands_Bow", item)
        notch = right.translation if p["arrow"] == 2 else item @ Vector((0, .11, 0))
        for end in (.56, -.56):
            tip = item @ Vector((0, .11, end))
            way = tip - notch
            put("Hands_String", Matrix.Translation(notch) @ Vector((0, 0, 1)).rotation_difference(way).to_matrix().to_4x4() @ Matrix.Diagonal((1, 1, way.length, 1)))
        if p["arrow"]:
            rest = item @ Vector((.012, 0, .045))
            put("Hands_Arrow", Matrix.Translation(right.translation) @ Vector((0, -1, 0)).rotation_difference(rest - right.translation).to_matrix().to_4x4())
    elif p["grip"] != "Fists":
        put("Item_" + p["grip"], item)
    scene.render.filepath = os.path.abspath(sys.argv[2]) + ".one.png"
    bpy.ops.render.render(write_still=True)
    picture = bpy.data.images.load(scene.render.filepath, check_existing=False)
    pixels = np.array(picture.pixels[:], np.float32).reshape(H, W, -1)[::-1, :, :3]
    bpy.data.images.remove(picture)
    pixels = pixels.copy()
    pixels[H // 2 - 1:H // 2 + 1, W // 2 - 1:W // 2 + 1] = (1, 0, 0)      # the middle of the screen
    r, c = divmod(i, COLS)
    sheet[r * (H + 4):r * (H + 4) + H, c * (W + 4):c * (W + 4) + W] = pixels
    print(i, r, c, p["grip"], p["name"])
out = bpy.data.images.new("sheet", sheet.shape[1], sheet.shape[0])
out.pixels = np.dstack([sheet[::-1], np.ones(sheet.shape[:2], np.float32)]).ravel()
out.filepath_raw, out.file_format = sys.argv[2], "PNG"
out.save()
os.remove(scene.render.filepath)
