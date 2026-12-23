"""Animals of the forest. They stand on Z = 0 and look at -Y, like the characters, and share their clip helpers."""
import math
import bpy
from mathutils import Vector
from characters import action, merged
from shapes import Builder, seeded

TAU = 2 * math.pi


def armature(name, bones):
    """`bones` is a list of (name, head, tail, parent)."""
    data = bpy.data.armatures.new(name + "_Rig")
    rig = bpy.data.objects.new(name + "_Rig", data)
    bpy.context.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    for title, head, tail, parent in bones:
        item = data.edit_bones.new(title)
        item.head, item.tail = Vector(head), Vector(tail)
        if parent:
            item.parent = data.edit_bones[parent]
    bpy.ops.object.mode_set(mode="OBJECT")
    return rig


class Beast:
    """Proportions of a four-legged animal, in metres."""

    def __init__(self, height, length, chest, hips, neck, head, leg, tail, fur, dark, belly, snout=1.0, ears=(.06, .16), lean=.6):
        self.height, self.length, self.chest, self.hips, self.neck, self.head, self.leg, self.tail = height, length, chest, hips, neck, head, leg, tail
        self.fur, self.dark, self.belly, self.snout, self.ears, self.lean = fur, dark, belly, snout, ears, lean

    def joints(self):
        z, l = self.height, self.length
        front, back = Vector((0, -l / 2, z)), Vector((0, l / 2, z * .98))
        neck = front + Vector((0, -self.neck * (1 - self.lean) - self.chest * .3, self.neck * self.lean + self.chest * .25))
        nose = neck + Vector((0, -self.head * 1.5 * self.snout, -self.head * .35))
        return front, back, neck, nose


def quadruped(name, m, material, extra=None):
    front, back, neck, nose = m.joints()
    bones = [("Hips", back, back.lerp(front, .5), None), ("Spine", back.lerp(front, .5), front, "Hips"), ("Neck", front, neck, "Spine"), ("Head", neck, nose, "Neck"),
             ("Tail", back + Vector((0, m.hips * .7, m.hips * .3)), back + Vector((0, m.hips * .7 + abs(m.tail) * .8, m.hips * .3 + m.tail * .5)), "Hips")]
    legs = {}
    for side, x in (("L", 1), ("R", -1)):
        for part, at, wide, parent, bend in (("Front", front, m.chest, "Spine", .02), ("Back", back, m.hips, "Hips", -.05)):
            top = at + Vector((x * wide * .55, .02 if part == "Front" else 0, -wide * .35))
            knee = Vector((top.x, top.y + bend * m.leg * 1.6, top.z * .52))
            foot = Vector((top.x, top.y + (.0 if part == "Front" else .06 * m.leg), .0))
            legs[part + side] = (top, knee, foot)
            bones += [(part + "Leg" + side, top, knee, parent), (part + "Shin" + side, knee, foot, part + "Leg" + side)]
    rig = armature(name, bones)
    b, rng = Builder(), seeded(name)
    b.smooth = True
    middle = back.lerp(front, .5)
    b.loft([(back + Vector((0, m.hips * 1.1, m.hips * .1)), m.hips * .3, m.hips * .35, {"Hips": 1}), (back + Vector((0, m.hips * .55, .0)), m.hips * .86, m.hips * .95, {"Hips": 1}), (back + Vector((0, -m.hips * .3, 0)), m.hips, m.hips * 1.08, {"Hips": 1}),
            (middle, (m.hips + m.chest) * .46, (m.hips + m.chest) * .52, {"Hips": .5, "Spine": .5}), (front + Vector((0, m.chest * .3, -m.chest * .05)), m.chest, m.chest * 1.14, {"Spine": 1}),
            (front + Vector((0, -m.chest * .5, .0)), m.chest * .74, m.chest * .86, {"Spine": 1}), (front + Vector((0, -m.chest * .95, m.chest * .1)), m.chest * .3, m.chest * .4, {"Spine": 1})], m.fur, 10)
    b.blob(middle + Vector((0, 0, -m.chest * .42)), (m.chest * .72, m.length * .46, m.chest * .66), m.belly, rng, 0, 1, {"Hips": .5, "Spine": .5})
    b.loft([(front + Vector((0, m.chest * .1, m.chest * .1)), m.chest * .7, m.chest * .8, {"Spine": .8, "Neck": .2}), (front.lerp(neck, .5) + Vector((0, 0, .0)), m.chest * .46, m.chest * .54, {"Neck": 1}), (neck + Vector((0, .0, m.head * .1)), m.head * .56, m.head * .62, {"Neck": .4, "Head": .6})], m.fur, 9)
    b.blob(front.lerp(neck, .5) + Vector((0, -m.chest * .3, -m.chest * .1)), (m.chest * .3, m.chest * .3, m.chest * .5), m.belly, rng, 0, 1, {"Neck": 1})
    head = {"Head": 1}
    way = (nose - neck).normalized()
    b.loft([(neck - way * m.head * .5, m.head * .4, m.head * .44, head), (neck, m.head * .64, m.head * .66, head), (neck + way * m.head * .55, m.head * .54, m.head * .5, head), (neck.lerp(nose, .72), m.head * .3, m.head * .28, head), (nose, m.head * .19, m.head * .17, head)], m.fur, 9)
    b.blob(nose + Vector((0, 0, m.head * .04)), (m.head * .15, m.head * .12, m.head * .11), "rubber", rng, 0, 1, head)
    b.blob(neck.lerp(nose, .7) + Vector((0, 0, -m.head * .16)), (m.head * .24, m.head * .4 * m.snout, m.head * .16), m.belly, rng, 0, 1, head)
    for x in (-1, 1):
        eye = neck + way * m.head * .42 + Vector((x * m.head * .5, 0, m.head * .2))
        b.blob(eye, m.head * .15, "rubber", rng, 0, 1, head)
        b.blob(eye + Vector((x * m.head * .11, -m.head * .05, m.head * .06)), m.head * .045, "paper", rng, 0, 0, head)
        wide, tall = m.ears
        root = neck + Vector((x * m.head * .42, m.head * .1, m.head * .45))
        tip = root + Vector((x * tall * .35, tall * .15, tall))
        b.loft([(root, wide * .5, wide * .3, head), (root.lerp(tip, .5), wide * .6, wide * .26, head), (tip, wide * .08, wide * .06, head)], [m.fur, m.dark], 6)
    for key, (top, knee, foot) in legs.items():
        part, side = key[:-1], key[-1]
        body = "Spine" if part == "Front" else "Hips"
        upper, lower, w = part + "Leg" + side, part + "Shin" + side, min(m.leg * .13, .068)
        thick = 1.5 if part == "Back" else 1.15
        b.loft([(top + Vector((0, 0, m.chest * .62)), w * .3, w * .5, {body: .9, upper: .1}), (top + Vector((0, 0, m.chest * .3)), w * 1.0, w * thick * 1.4, {body: .6, upper: .4}), (top.lerp(knee, .4), w * .8, w * thick, {upper: 1}), (knee, w * .5, w * .56, {upper: .5, lower: .5}), (knee.lerp(foot, .6), w * .36, w * .4, {lower: 1}), (foot + Vector((0, 0, w * .5)), w * .42, w * .46, {lower: 1})], [m.fur, m.fur, m.fur, m.fur, m.dark], 7)
        b.loft([(foot + Vector((0, 0, w * .7)), w * .42, w * .48, {lower: 1}), (foot + Vector((0, -w * .2, 0)), w * .52, w * .74, {lower: 1})], m.dark, 6)
    if extra:
        extra(b, m, rng, front, back, neck, nose)
    b.smooth = False
    return finish(name, rig, b, m.height, material)


def finish(name, rig, b, height, material):
    b.shade(0, lambda p: .66 + .34 * min(1, max(0, p.z) / (height * .9)))
    mesh = b.build(name, material)
    mesh.parent = rig
    mesh.modifiers.new("Armature", "ARMATURE").object = rig
    return rig, mesh


def antlers(b, m, rng, front, back, neck, nose):
    head, r = {"Head": 1}, m.head
    for x in (-1, 1):
        points = [neck + Vector((x * r * .3, r * .1, r * .5)), neck + Vector((x * r * 1.0, r * .7, r * 1.6)), neck + Vector((x * r * 1.7, r * .4, r * 2.7)), neck + Vector((x * r * 1.5, -r * .4, r * 3.5))]
        b.loft([(p, t, t, head) for p, t in zip(points, (r * .13, r * .1, r * .08, r * .02))], "bone", 5)
        for at, to in ((1, (x * r * 1.1, -r * .3, r * 2.4)), (2, (x * r * 2.4, r * .7, r * 3.3)), (2, (x * r * 1.4, r * 1.1, r * 3.4))):
            b.loft([(points[at], r * .08, r * .08, head), (neck + Vector(to), r * .015, r * .015, head)], "bone", 5)
    b.blob(back + Vector((0, m.hips * 1.15, m.hips * .1)), (m.hips * .5, m.hips * .22, m.hips * .56), "fur_cream", rng, 0, 1, {"Hips": 1})
    b.loft([(back + Vector((0, m.hips * 1.1, m.hips * .5)), .03, .025, {"Tail": 1}), (back + Vector((0, m.hips * 1.5, m.hips * .3)), .035, .025, {"Tail": 1}), (back + Vector((0, m.hips * 1.6, 0)), .01, .01, {"Tail": 1})], "fur_deer_dark", 6)
    for i in range(9):      # pale spots on the back
        x = 1 if i % 2 else -1
        y = m.length * (.36 - i * .085)
        b.blob(Vector((x * m.hips * .62, y, m.height + m.hips * .78)), (.022, .026, .012), "fur_cream", rng, 0, 0, {"Hips": .5, "Spine": .5})


def brush(b, m, rng, front, back, neck, nose):
    """Fox tail and dark socks."""
    at = back + Vector((0, m.hips * .9, m.hips * .3))
    b.loft([(at, .025, .025, {"Tail": 1}), (at + Vector((0, .13, -.03)), .065, .06, {"Tail": 1}), (at + Vector((0, .28, -.02)), .075, .07, {"Tail": 1}), (at + Vector((0, .38, .02)), .05, .05, {"Tail": 1})], "fur_fox", 8)
    b.loft([(at + Vector((0, .36, .01)), .056, .054, {"Tail": 1}), (at + Vector((0, .47, .05)), .008, .008, {"Tail": 1})], "fur_cream", 8)


def cotton(b, m, rng, front, back, neck, nose):
    b.blob(back + Vector((0, m.hips * 1.2, m.hips * .3)), .042, "fur_cream", rng, .1, 1, {"Tail": 1})
    for x in (-1, 1):
        b.blob(back + Vector((x * m.hips * .7, .0, -m.hips * .4)), (m.hips * .5, m.hips * .8, m.hips * .75), "fur_grey", rng, 0, 1, {"BackLeg" + ("L" if x > 0 else "R"): 1})


def trot(rig, name, seconds, stride, knee, bob, pitch=0.0, gallop=False, steps=8, neck=0.0):
    frames = []
    phases = {"FrontL": 0, "BackR": .1, "FrontR": math.pi, "BackL": math.pi + .1} if not gallop else {"FrontL": 0, "FrontR": .6, "BackL": math.pi, "BackR": math.pi + .6}
    for i in range(steps + 1):
        t = TAU * i / steps
        turns = {"Neck": (neck + 5 * math.sin(t * (1 if gallop else 2)), 0, 0), "Head": (-4 * math.sin(t * (1 if gallop else 2)), 0, 0), "Tail": (6 * math.sin(t), 0, 8 * math.sin(t))}
        if gallop:
            turns["Hips"], turns["Spine"] = (pitch * math.sin(t), 0, 0), (-pitch * 1.7 * math.sin(t), 0, 0)
        for key, phase in phases.items():
            part, side = key[:-1], key[-1]
            s, c = math.sin(t + phase), math.cos(t + phase)
            turns[part + "Leg" + side] = (-stride * s, 0, 0)
            turns[part + "Shin" + side] = ((knee if part == "Back" else -knee) * -max(0, c) + (0 if part == "Back" else 0), 0, 0)
        frames.append((seconds * i / steps, turns, bob * abs(math.sin(t))))
    action(rig, name, frames)


def beast_clips(rig, kind):
    look = {"Neck": (6, 0, 26), "Head": (0, 0, 14)}
    other = {"Neck": (2, 0, -30), "Head": (0, 0, -12)}
    flick = {"Tail": (0, 0, 24)}
    action(rig, "Idle", [(0, {}, 0), (.5, look, 0), (1.5, merged(look, flick), 0), (1.7, look, 0), (2.2, {}, 0), (2.8, other, 0), (3.6, merged(other, {"Tail": (0, 0, -24)}), 0), (4.2, {}, 0)])
    drop = 74 if kind == "Deer" else 40
    low = {"Neck": (drop, 0, 0), "Head": (-drop * .3, 0, 0)}
    chew = merged(low, {"Head": (9, 0, 0)})
    action(rig, "Graze", [(0, low, 0), (.4, chew, 0), (.8, low, 0), (1.2, chew, 0), (1.6, merged(low, {"Neck": (0, 0, 9), "Tail": (0, 0, 20)}), 0), (2.2, low, 0)])
    if kind == "Rabbit":
        hop = []
        for i in range(9):
            t = i / 8
            air = math.sin(math.pi * min(1, max(0, (t - .15) / .7)))
            turns = {"Hips": (18 * math.cos(TAU * t), 0, 0), "Neck": (-8 * air, 0, 0)}
            for side in "LR":
                turns["BackLeg" + side] = (46 * air - 20 * (1 - air), 0, 0)
                turns["FrontLeg" + side] = (-44 * air + 16 * (1 - air), 0, 0)
            hop.append((.42 * t, turns, .09 * air))
        action(rig, "Walk", hop)
        action(rig, "Run", [(s * .66, merged(t, {"Hips": (6, 0, 0)}), z * 1.7) for s, t, z in hop])
        return
    trot(rig, "Walk", 1.1 if kind == "Deer" else .7, 20, 34, .012)
    trot(rig, "Run", .52 if kind == "Deer" else .42, 44, 58, .12 if kind == "Deer" else .06, 11, True, neck=14)


# ---- Birds -------------------------------------------------------------------------------------------
def bird_plumage(b, rng, s, tile, belly, beak, owl):
    head = Vector((0, -s * .3, s * 1.08))
    b.smooth = True
    on, up = {"Hips": 1}, {"Head": 1}
    b.loft([((0, s * .52, s * .4), s * .06, s * .06, on), ((0, s * .3, s * .5), s * .22, s * .24, on), ((0, .0, s * .64), s * .32, s * .34, on), ((0, -s * .2, s * .82), s * .25, s * .27, on), ((0, -s * .26, s * 1.0), s * .16, s * .16, {"Hips": .5, "Head": .5})], tile, 10)
    b.blob((0, -s * .13, s * .6), (s * .24, s * .24, s * .28), belly, rng, 0, 1, on)
    r = s * (.27 if owl else .19)
    b.blob(head, (r, r, r * .95), tile, rng, 0, 1, up)
    for x in (-1, 1):
        if owl:
            b.blob(head + Vector((x * r * .42, -r * .72, r * .06)), (r * .46, r * .2, r * .5), "fur_cream", rng, 0, 1, up)
            b.blob(head + Vector((x * r * .42, -r * .88, r * .08)), r * .23, "lantern", rng, 0, 1, up)
            b.blob(head + Vector((x * r * .42, -r * 1.08, r * .08)), r * .1, "rubber", rng, 0, 0, up)
            b.loft([(head + Vector((x * r * .6, -r * .1, r * .6)), r * .22, r * .16, up), (head + Vector((x * r * .95, 0, r * 1.3)), r * .02, r * .02, up)], tile, 5)
        else:
            b.blob(head + Vector((x * r * .72, -r * .5, r * .2)), r * .17, "lantern", rng, 0, 0, up)
    b.loft([(head + Vector((0, -r * .8, -r * .05)), r * .26, r * .22, up), (head + Vector((0, -r * (1.3 if owl else 2.1), -r * .25)), r * .03, r * .03, up)], beak, 6)
    b.smooth = False
    for side, x in (("L", 1), ("R", -1)):
        wing, tip = {"Wing" + side: 1}, {"Tip" + side: 1}
        a = Vector((x * s * .26, -s * .12, s * .84))
        rows = [[a, a + Vector((x * s * .08, s * .02, -s * .34))], [Vector((x * s * .34, s * .24, s * .62)), Vector((x * s * .34, s * .16, s * .3))], [Vector((x * s * .18, s * .72, s * .4)), Vector((x * s * .2, s * .6, s * .28))]]
        ids = [[b.vert(p, w) for p in row] for row, w in zip(rows, (wing, {"Wing" + side: .5, "Tip" + side: .5}, tip))]
        for i in range(2):
            q = (ids[i][0], ids[i][1], ids[i + 1][1], ids[i + 1][0])
            b.face(q, tile)
            b.face(q[::-1], tile)
    for x in (-.5, 0, .5):
        ids = [b.vert(p, {"Tail": 1}) for p in (Vector((x * s * .1 - s * .05, s * .4, s * .46)), Vector((x * s * .1 + s * .05, s * .4, s * .46)), Vector((x * s * .34 + s * .06, s * .95, s * .34)), Vector((x * s * .34 - s * .06, s * .95, s * .34)))]
        b.face(ids, tile)
        b.face(ids[::-1], tile)
    for x in (-1, 1):
        b.tube((x * s * .1, 0, s * .38), (x * s * .1, -s * .02, .01), s * .025, s * .02, beak, 4, on)
        for d in (-.4, 0, .4):
            b.tube((x * s * .1, -s * .02, .012), (x * s * .1 + math.sin(d) * s * .14, -s * .02 - math.cos(d) * s * .14, .006), s * .018, s * .008, beak, 3, on)


def owl_plumage(b, rng, s, tile, belly, beak, _owl):
    """The owl of the start screen, seen from very near: feathers one by one, glasses and a lot of reading behind it."""
    from hub import hoop, path
    dark, pale = "fur_brown", "fur_cream"
    on, up = {"Hips": 1}, {"Head": 1}
    head, r = Vector((0, -s * .2, s * 1.12)), s * .3
    b.smooth = True
    b.loft([((0, s * y, s * z), s * rx, s * ry, w) for y, z, rx, ry, w in (
        (.3, .3, .07, .07, on), (.2, .38, .2, .17, on), (.08, .52, .3, .27, on), (0, .68, .33, .3, on), (-.08, .84, .28, .26, on), (-.14, .96, .22, .2, {"Hips": .5, "Head": .5}), (-.17, 1.02, .19, .18, up))], tile, 16)
    b.blob((0, -s * .1, s * .62), (s * .25, s * .23, s * .32), pale, rng, 0, 2, on)
    b.blob(head, (r * 1.06, r * .94, r * .92), tile, rng, 0, 2, up)
    b.smooth = False
    # The breast, scale by scale, over the pale down.
    for row in range(6):
        for i in range(7 - row % 2):
            a, lift = (i - (6 - row % 2) / 2) * .3, .98 - row * .29
            if abs(a) > 1.05 - row * .06:
                continue
            c = Vector((0, -s * .1, s * .62))
            def on_breast(da, dl, out=1.03):
                x, z = a + da, lift + dl
                flat = math.cos(z * .82)
                return c + Vector((math.sin(x) * s * .25 * flat, -math.cos(x) * s * .23 * flat, math.sin(z * .82) * s * .32)) * out
            ids = [b.vert(p, on) for p in (on_breast(-.11, .06), on_breast(0, .1), on_breast(.11, .06), on_breast(.07, -.1, 1.06), on_breast(0, -.17, 1.07), on_breast(-.07, -.1, 1.06))]
            b.face(ids[::-1], tile if (row + i) % 3 else dark)
    # The face: two plates of feathers with a dark edge, big eyes and a small hooked beak.
    b.smooth = True
    for x in (-1, 1):
        eye = head + Vector((x * r * .44, -r * .78, r * .04))
        first = b.here()
        b.blob(eye + Vector((0, r * .1, 0)), (r * .56, r * .2, r * .58), dark, rng, 0, 1, up)
        b.blob(eye + Vector((0, r * .04, 0)), (r * .49, r * .2, r * .51), pale, rng, 0, 1, up)
        b.blob(eye + Vector((0, -r * .09, 0)), (r * .3, r * .13, r * .3), "rubber", rng, 0, 1, up)
        b.blob(eye + Vector((0, -r * .13, 0)), (r * .262, r * .13, r * .262), "lantern", rng, 0, 1, up)
        b.blob(eye + Vector((-x * r * .03, -r * .19, 0)), (r * .165, r * .1, r * .175), "rubber", rng, 0, 1, up)
        b.blob(eye + Vector((r * .06, -r * .285, r * .075)), (r * .045, r * .02, r * .045), "petal_white", rng, 0, 0, up)
        hoop(b, eye + Vector((0, -r * .17, 0)), r * .39, r * .034, "paint_yellow", 20, 5, True)
        path(b, [eye + Vector((x * r * .38, -r * .17, r * .05)), head + Vector((x * r * .98, -r * .3, r * .16)), head + Vector((x * r * 1.02, r * .1, r * .12))], r * .022, "paint_yellow", 5)
        for i in range(first, b.here()):
            b.weights[i] = up
        # Horns of feathers that say what it thinks.
        b.loft([(head + Vector((x * r * q, r * w, r * e)), r * u, r * v, up) for q, w, e, u, v in ((.52, -.12, .58, .27, .18), (.66, -.08, .84, .2, .13), (.82, 0, 1.06, .11, .08), (.98, .1, 1.2, .015, .015))], [tile, tile, dark], 9)
        b.loft([(head + Vector((x * r * q, r * w, r * e)), r * u, r * u * .6, up) for q, w, e, u in ((.54, -.27, .66, .12), (.68, -.2, .87, .08), (.82, -.08, 1.04, .01))], pale, 7)
    first = b.here()
    path(b, [head + Vector((-r * .08, -r * .97, r * .1)), head + Vector((0, -r * 1.0, r * .14)), head + Vector((r * .08, -r * .97, r * .1))], r * .03, "paint_yellow", 5)
    for i in range(first, b.here()):
        b.weights[i] = up
    b.loft([(head + Vector((0, -r * y, r * z)), r * u, r * v, up) for y, z, u, v in ((.82, -.1, .13, .1), (1.08, -.14, .12, .11), (1.2, -.27, .08, .085), (1.17, -.42, .012, .012))], beak, 8)
    b.smooth = False
    # Brows, raised: this owl is curious and not angry.
    b.smooth = True
    first = b.here()
    for x in (-1, 1):
        path(b, [head + Vector((x * r * q, -r * w, r * e)) for q, w, e in ((.14, .9, .62), (.36, .88, .74), (.62, .74, .68), (.84, .56, .46))], [r * .05, r * .085, r * .075, r * .02], dark, 7)
    for i in range(first, b.here()):
        b.weights[i] = up
    b.smooth = False

    def feather(root, end, side, width, tones, weigh, thick):
        """A blade with a ridge, that widens and ends round. Both faces are seen when the wings open."""
        along = end - root
        across = along.cross(side).normalized() * width
        spine = [root + along * t + side * h for t, h in ((0, 0), (.45, thick), (.8, thick), (1, 0))]
        for behind in (0, -s * .004):
            rows = []
            for (t, wide), middle in zip(((0, .5), (.45, .95), (.8, .8), (1, .16)), spine):
                rows.append([b.vert(p + side * behind, weigh(t)) for p in (root + along * t - across * wide, middle, root + along * t + across * wide)])
            for i in range(3):
                for k in range(2):
                    quad = (rows[i][k], rows[i][k + 1], rows[i + 1][k + 1], rows[i + 1][k])
                    b.face(quad[::-1] if behind else quad, tones[min(i, len(tones) - 1)])

    # The wings: three rows of feathers over the plane that the bones move.
    top = [Vector((.27, -.13, .9)), Vector((.36, .2, .66)), Vector((.2, .66, .36))]
    low = [Vector((.37, -.09, .52)), Vector((.35, .16, .3)), Vector((.2, .62, .2))]
    for side, x in (("L", 1), ("R", -1)):
        def wing_at(u, v):
            u = max(0, min(1.15, u))
            k = 0 if u < .5 else 1
            f = (u - .5 * k) * 2
            p = (top[k].lerp(top[k + 1], f)).lerp(low[k].lerp(low[k + 1], f), v)
            return Vector((x * p.x, p.y, p.z)) * s

        def bones_at(u):
            t = min(1, max(0, (u - .3) / .45))
            t = t * t * (3 - 2 * t)
            return {"Wing" + side: 1 - t, "Tip" + side: t} if 0 < t < 1 else {("Wing" if t == 0 else "Tip") + side: 1}
        out = Vector((x, -.12, .1)).normalized()
        for count, v0, v1, du, width, lift, tones in ((9, .3, 1.18, .24, .072, 0, (tile, dark, pale)), (7, .02, .72, .18, .07, .02, (dark, tile, tile)), (6, -.12, .36, .12, .062, .038, (tile, tile, dark))):
            for i in range(count):
                u = i / (count - 1) * .94
                shift = out * s * (lift + .004 * (i % 2))
                feather(wing_at(u, v0) + shift, wing_at(u + du, v1) + shift, out, s * width, tones, lambda t, u=u, du=du: bones_at(u + du * t), s * .014)
    for i in range(5):
        x = (i - 2) * .5
        feather(Vector((x * s * .1, s * .2, s * .42)), Vector((x * s * .3, s * .82, s * (.24 + .02 * abs(i - 2)))), Vector((0, .3, 1)).normalized(), s * .07, (tile, dark, pale), lambda t: {"Tail": 1}, s * .012)
    b.smooth = True
    for x in (-1, 1):
        b.loft([((x * s * .11, -s * y, s * z), s * q, s * q, on) for y, z, q in ((.02, .42, .12), (.04, .28, .1), (.05, .16, .06), (.05, .08, .036))], pale, 10)
        b.loft([((x * s * .11, -s * .05, s * z), s * q, s * q, on) for z, q in ((.1, .034), (.035, .036), (.012, .04))], beak, 8)
        for d in (-.5, 0, .5, math.pi):
            tip = .15 if abs(d) < 1 else .09
            foot = Vector((x * s * .11, -s * .05, s * .028))
            way = Vector((math.sin(d), -math.cos(d), 0)) * s
            b.loft([(foot, s * .03, s * .028, on), (foot + way * tip * .55, s * .029, s * .026, on), (foot + way * tip, s * .021, s * .02, on)], beak, 7)
            b.loft([(foot + way * tip, s * .015, s * .015, on), (foot + way * (tip + .05) + Vector((0, 0, -s * .018)), s * .002, s * .002, on)], "rubber", 5)
    b.smooth = False


def bird(name, size, tile, belly, beak, material, owl=False, fine=False):
    s = size
    bones = [("Hips", (0, s * .2, s * .5), (0, -s * .12, s * .75), None), ("Head", (0, -s * .16, s * .86), (0, -s * .5, s * 1.1), "Hips"), ("Tail", (0, s * .35, s * .45), (0, s * .9, s * .36), "Hips")]
    for side, x in (("L", 1), ("R", -1)):
        bones += [("Wing" + side, (x * s * .24, -s * .08, s * .78), (x * s * .3, s * .22, s * .5), "Hips"), ("Tip" + side, (x * s * .3, s * .22, s * .5), (x * s * .2, s * .7, s * .36), "Wing" + side)]
    rig = armature(name, bones)
    b, rng = Builder(), seeded(name)
    (owl_plumage if fine else bird_plumage)(b, rng, s, tile, belly, beak, owl)
    rig, mesh = finish(name, rig, b, s, material)
    peek = {"Head": (0, 0, 40)}
    action(rig, "Idle", [(0, {}, 0), (.2, peek, 0), (1.1, peek, 0), (1.25, {"Head": (0, 14, -34)}, 0), (2.2, {"Head": (0, 14, -34)}, 0), (2.4, {"Head": (0, 0, 0), "Tail": (12, 0, 0)}, 0), (3.0, {}, 0)])
    peck = {"Hips": (46, 0, 0), "Head": (30, 0, 0)}
    action(rig, "Graze", [(0, {}, 0), (.14, peck, 0), (.24, {"Hips": (30, 0, 0)}, 0), (.36, peck, 0), (.5, {}, 0), (1.3, {"Head": (0, 0, 30)}, 0), (1.6, {}, 0)])
    action(rig, "Walk", [(0, {}, 0), (.12, {"Head": (14, 0, 0), "Hips": (8, 0, 0)}, s * .16), (.24, {}, 0)])
    frames = []
    for i in range(9):
        t = TAU * i / 8
        beat = math.sin(t)
        turns = {"Hips": (24, 0, 0), "Head": (-20, 0, 0), "Tail": (6 * beat, 0, 0)}
        for side, x in (("L", 1), ("R", -1)):
            turns["Wing" + side] = (0, x * (-96 + 52 * beat), x * 62)
            turns["Tip" + side] = (0, x * (-6 + 34 * math.sin(t - .8)), x * 20)
        frames.append((.42 * i / 8, turns, -s * .1 * beat))
    action(rig, "Run", frames)       # for a bird, to run away is to fly
    if owl:
        # Straight at whoever looks at it: wide wings, still head, and the beak at the end.
        def flight(beat, lean=30, head=-26, wide=1.75):
            turns = {"Hips": (lean, 0, 0), "Head": (head, 0, 0), "Tail": (14, 0, 0)}
            for side, x in (("L", 1), ("R", -1)):
                turns["Wing" + side] = (46 + 44 * beat, 0, x * -72, wide)
                turns["Tip" + side] = (-20 - 26 * beat, 0, x * 8, 1.1)
            return turns
        folded = {f"{bone}{side}": (0, 0, 0, 1) for bone in ("Wing", "Tip") for side in "LR"}
        dive = [(0, folded, 0), (.1, {**flight(.9, 6, -4, 1.5)}, .02)]
        for k in range(6):
            dive.append((.2 + .11 * k, flight(-.8 if k % 2 == 0 else .9), 0))
        dive += [(.86, flight(1.1, 4, -22, 1.9), 0), (.95, flight(.7, 22, 24, 1.9), 0), (1.1, flight(.6, 22, 24, 1.9), 0)]
        action(rig, "Dive", dive)
    return rig, mesh


def deer(material):
    m = Beast(1.02, .82, .2, .19, .5, .13, 1.0, -.1, "fur_deer", "fur_deer_dark", "fur_cream", 1.35, (.075, .17), .82)
    made = quadruped("Animal_Deer", m, material, antlers)
    beast_clips(made[0], "Deer")
    return made


def fox(material):
    m = Beast(.36, .4, .105, .098, .16, .088, .42, .3, "fur_fox", "feather", "fur_cream", 1.25, (.07, .1), .6)
    made = quadruped("Animal_Fox", m, material, brush)
    beast_clips(made[0], "Fox")
    return made


def rabbit(material):
    m = Beast(.17, .15, .075, .092, .075, .062, .24, .1, "fur_grey", "fur_brown", "fur_cream", .8, (.04, .16), .7)
    made = quadruped("Animal_Rabbit", m, material, cotton)
    beast_clips(made[0], "Rabbit")
    return made


ANIMALS = {
    "Animal_Deer": deer, "Animal_Fox": fox, "Animal_Rabbit": rabbit,
    "Animal_Owl_Wise": lambda material: bird("Animal_Owl_Wise", .42, "feather_owl", "fur_cream", "paint_yellow", material, True, True),
    "Animal_Owl": lambda material: bird("Animal_Owl", .42, "feather_owl", "fur_cream", "paint_yellow", material, True),
    "Animal_Crow": lambda material: bird("Animal_Crow", .34, "feather", "feather", "metal_dark", material),
}
