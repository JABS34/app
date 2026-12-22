"""Rigged characters. They stand on Z = 0 and look at -Y. One skeleton layout serves everybody."""
import math
import bpy
from mathutils import Matrix, Quaternion, Vector
from shapes import Builder, seeded

FPS = 30


class Body:
    """Proportions in metres. Everything else is derived from them."""

    def __init__(self, height=1.78, bulk=1.0, shoulders=.2, arm=.6, leg=.86, head=.135, arm_bulk=1.0, belly=0.0):
        self.bulk, self.shoulders, self.arm, self.leg, self.head, self.arm_bulk, self.belly = bulk, shoulders, arm, leg, head, arm_bulk, belly
        self.hip = leg + .06
        self.chest = height - 2 * head - .16
        self.neck = height - 2 * head - .03
        self.top = height


def skeleton(name, body):
    data = bpy.data.armatures.new(name)
    rig = bpy.data.objects.new(name, data)
    bpy.context.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")

    def bone(title, head, tail, parent=None, roll=None):
        item = data.edit_bones.new(title)
        item.head, item.tail = Vector(head), Vector(tail)
        if parent:
            item.parent = data.edit_bones[parent]
        if roll:
            item.align_roll(Vector(roll))
        return item

    h, c, n = body.hip, body.chest, body.neck
    spine = h + (c - h) * .38
    bone("Hips", (0, 0, h), (0, 0, spine))
    bone("Spine", (0, 0, spine), (0, 0, c), "Hips")
    bone("Neck", (0, 0, c), (0, -.01, n + .03), "Spine")
    bone("Head", (0, -.01, n + .03), (0, -.01, body.top), "Neck")
    for side, x in (("L", 1), ("R", -1)):
        s = body.shoulders
        shoulder = Vector((x * s, 0, c + .01))
        elbow = shoulder + Vector((x * .06, .01, -body.arm * .47))
        wrist = elbow + Vector((x * .025, -.03, -body.arm * .42))
        knuckle = wrist + Vector((x * .005, -.01, -.1))
        bone("UpperArm" + side, shoulder, elbow, "Spine", (0, -1, 0))
        bone("Forearm" + side, elbow, wrist, "UpperArm" + side, (0, -1, 0))
        bone("Hand" + side, wrist, knuckle, "Forearm" + side, (0, -1, 0))
        hip = Vector((x * .1 * body.bulk ** .5, 0, h - .02))
        knee = Vector((x * .11 * body.bulk ** .5, -.012, body.leg * .5))
        ankle = Vector((x * .115 * body.bulk ** .5, .02, .09))
        bone("Thigh" + side, hip, knee, "Hips", (0, -1, 0))
        bone("Shin" + side, knee, ankle, "Thigh" + side, (0, -1, 0))
        bone("Foot" + side, ankle, ankle + Vector((0, -.17, -.06)), "Shin" + side, (0, 0, 1))
    # Weapons are attached here: their long axis follows the bone and their edge its Z axis.
    grip = Vector(data.edit_bones["HandR"].head).lerp(data.edit_bones["HandR"].tail, .75)
    bone("Grip", grip, grip + Vector((0, -.12, .02)), "HandR", (0, 0, -1))
    bpy.ops.object.mode_set(mode="OBJECT")
    return rig


def flesh_out(b, body, look, rng):
    """Skin, clothes and hair over the skeleton. `look` names the tile of each part."""
    k, a = body.bulk, body.arm_bulk
    h, c, n, s = body.hip, body.chest, body.neck, body.shoulders
    mid = h + (c - h) * .38
    b.smooth = True
    # Trousers up to the waist, and over them the shirt or jacket, a little wider, with a hem of its own.
    b.loft([
        ((0, .005, h - .1), .1 * k, .09 * k, {"Hips": 1}),
        ((0, .005, h - .02), .16 * k, .125 * k, {"Hips": 1}),
        ((0, -body.belly * .3, h + .09), .162 * k + body.belly * .2, .125 * k + body.belly * .6, {"Hips": 1}),
    ], look["hips"], 12)
    b.loft([
        ((0, -body.belly * .3, h + .015 - look.get("hem", .02)), .178 * k + body.belly * .25, .14 * k + body.belly * .6, {"Hips": 1}),
        ((0, -body.belly * .5, mid), .168 * k + body.belly * .4, .128 * k + body.belly, {"Hips": .5, "Spine": .5}),
        ((0, -body.belly * .3 - .004, (mid + c) / 2), .19 * k, .142 * k + body.belly * .4, {"Spine": 1}),
        ((0, 0, c - .03), s * 1.04, .137 * k, {"Spine": 1}),
        ((0, .006, c + .055), s * .72, .108 * k, {"Spine": 1}),
        ((0, .004, n - .015), .078 * k ** .5, .076 * k ** .5, {"Spine": .5, "Neck": .5}),
    ], [look["torso_low"], look["torso"], look["torso"], look["torso"], look["collar"]], 12)
    b.loft([((0, 0, n - .06), .062 * k ** .5, .064 * k ** .5, {"Neck": 1}), ((0, -.012, n + .07), .06 * k ** .5, .064 * k ** .5, {"Neck": .5, "Head": .5})], look["skin"], 9, caps=False)
    if look.get("belt"):
        b.loft([((0, -body.belly * .3, h + .03), .182 * k + body.belly * .25, .144 * k + body.belly * .62, {"Hips": 1}), ((0, -body.belly * .3, h + .075), .18 * k + body.belly * .26, .142 * k + body.belly * .64, {"Hips": 1})], look["belt"], 12, caps=False)
        b.box((0, -.146 * k - body.belly * .9, h + .052), (.06, .02, .05), "metal_light", weight={"Hips": 1})

    head(b, body, look, rng)
    b.smooth = True
    for side, x in (("L", 1), ("R", -1)):
        shoulder = Vector((x * s, 0, c + .01))
        elbow = shoulder + Vector((x * .06, .01, -body.arm * .47))
        wrist = elbow + Vector((x * .025, -.03, -body.arm * .42))
        upper, fore, hand = "UpperArm" + side, "Forearm" + side, "Hand" + side
        sleeve, short = look["sleeve_" + side], look.get("short_" + side)
        b.loft([(shoulder + Vector((-x * .075 * a, 0, .052 * a)), .022 * a, .04 * a, {"Spine": .7, upper: .3}), (shoulder + Vector((-x * .034 * a, 0, .034 * a)), .066 * a, .078 * a, {"Spine": .4, upper: .6}), (shoulder + Vector((x * .008, 0, -.014 * a)), .084 * a, .088 * a, {upper: 1}),
                (shoulder.lerp(elbow, .5), .068 * a, .07 * a, {upper: 1}), (elbow, .058 * a, .06 * a, {upper: .5, fore: .5}),
                (elbow.lerp(wrist, .4), .06 * a, .061 * a, {fore: 1}), (wrist, .044 * a, .044 * a, {fore: .7, hand: .3})], [sleeve, sleeve, sleeve, sleeve if not short else look["skin"], sleeve if not short else look["skin"], sleeve if not short else look["skin"]], 9)
        if short:       # torn sleeve that ends over the elbow
            b.loft([(shoulder.lerp(elbow, .3), .078 * a, .08 * a, {upper: 1}), (shoulder.lerp(elbow, .72), .084 * a, .086 * a, {upper: 1})], short, 9)
        if look.get("cuff"):
            b.loft([(elbow.lerp(wrist, .78), .056 * a, .056 * a, {fore: 1}), (elbow.lerp(wrist, .97), .054 * a, .054 * a, {fore: 1})], look["cuff"], 9)
        palm = wrist + Vector((x * .004, -.008, -.058))
        glove = look["hand"]
        b.blob(palm, (.036 * a, .058 * a, .062), glove, rng, 0, 1, {hand: 1})
        for f in range(3):
            base = palm + Vector((-x * .004, (-.036 + .034 * f) * a, -.035))
            curl = look.get("curl", 14) / 14
            b.loft([(base, .019 * a, .018 * a, {hand: 1}), (base + Vector((-x * .008 * curl, -.004, -.045)), .018 * a, .017 * a, {hand: 1}), (base + Vector((-x * .026 * curl, -.012 * curl, -.082)), .011 * a, .011 * a, {hand: 1})], glove, 6)
        b.loft([(palm + Vector((-x * .006, -.045 * a, .012)), .019 * a, .019 * a, {hand: 1}), (palm + Vector((-x * .016, -.076 * a, -.034)), .013 * a, .013 * a, {hand: 1})], glove, 6)

        t = body.bulk ** .5
        hip = Vector((x * .1 * t, 0, h - .02))
        knee = Vector((x * .11 * t, -.012, body.leg * .5))
        ankle = Vector((x * .115 * t, .02, .09))
        thigh, shin, foot = "Thigh" + side, "Shin" + side, "Foot" + side
        trouser, torn_leg = look["leg_" + side], look.get("torn_" + side)
        b.loft([(hip + Vector((0, 0, .03)), .092 * k, .1 * k, {"Hips": .6, thigh: .4}), (hip.lerp(knee, .3), .092 * k, .1 * k, {thigh: 1}), (hip.lerp(knee, .85), .07 * k, .075 * k, {thigh: .85, shin: .15}),
                (knee, .066 * k, .071 * k, {thigh: .5, shin: .5}), (knee.lerp(ankle, .3), .069 * k, .075 * k, {shin: 1}), (ankle + Vector((0, 0, .07)), .056 * k, .06 * k, {shin: 1})],
               [trouser, trouser, trouser, look["skin"] if torn_leg else trouser, look["skin"] if torn_leg else trouser], 9)
        if torn_leg:
            b.loft([(knee + Vector((0, 0, .06)), .076 * k, .08 * k, {thigh: .7, shin: .3}), (knee + Vector((0, 0, -.07)), .083 * k, .088 * k, {shin: .9, thigh: .1})], trouser, 9)
        if look.get("knee"):
            b.blob(knee + Vector((0, -.052 * k, .0)), (.05 * k, .034 * k, .066), look["knee"], rng, 0, 1, {shin: .5, thigh: .5})
        shoe = look["shoe_" + side]
        if shoe:
            b.loft([(ankle + Vector((0, .004, .15)), .076 * k ** .7, .082 * k ** .7, {shin: 1}), (ankle + Vector((0, 0, .11)), .07 * k ** .7, .076 * k ** .7, {shin: 1}), (ankle + Vector((0, 0, .0)), .062 * k ** .7, .07 * k ** .7, {shin: .4, foot: .6})], shoe, 9)
            b.loft([(ankle + Vector((0, .09 * t, -.045)), .05 * t, .034, {foot: 1}), (ankle + Vector((0, .03 * t, -.03)), .062 * t, .05, {foot: 1}), (ankle + Vector((0, -.08 * t, -.036)), .064 * t, .045, {foot: 1}),
                    (ankle + Vector((0, -.165 * t, -.052)), .056 * t, .03, {foot: 1}), (ankle + Vector((0, -.2 * t, -.058)), .028 * t, .016, {foot: 1})], shoe, 8)
            b.smooth = False
            b.box(ankle + Vector((0, -.052 * t, -.079)), (.108 * t, .27 * t, .022), "rubber", weight={foot: 1})
            b.smooth = True
        else:
            b.loft([(ankle + Vector((0, 0, .1)), .054 * k, .058 * k, {shin: 1}), (ankle + Vector((0, 0, .03)), .042 * k ** .8, .046 * k ** .8, {shin: .6, foot: .4}), (ankle + Vector((0, 0, -.045)), .046 * k ** .8, .052 * k ** .8, {foot: 1})], look["skin"], 8)
            b.loft([(ankle + Vector((0, .06 * t, -.05)), .04 * t, .034, {foot: 1}), (ankle + Vector((0, -.06 * t, -.045)), .052 * t, .038, {foot: 1}), (ankle + Vector((0, -.17 * t, -.066)), .046 * t, .02, {foot: 1})], look["skin"], 7)
            for f in range(3):
                b.blob(ankle + Vector(((f - 1) * .03 * t, -.182 * t, -.07)), .018 * t, look["skin"], rng, 0, 0, {foot: 1})
    b.smooth = False


def head(b, body, look, rng):
    """Stylised face: large eyes under a heavy brow, a nose and a jaw that reads from far away."""
    r, n = body.head, body.neck
    z = n + .035 + r
    on = {"Head": 1}
    dead = look.get("glow")
    b.smooth = True
    gaunt = .86 if dead else 1
    b.loft([((0, -.014, z - r * .99), r * .4, r * .44, on), ((0, -.026, z - r * .72), r * .66 * gaunt, r * .76, on), ((0, -.018, z - r * .34), r * .84 * gaunt, r * .92, on),
            ((0, -.006, z + r * .12), r * .9, r * .97, on), ((0, .002, z + r * .5), r * .87, r * .94, on), ((0, .006, z + r * .82), r * .6, r * .66, on), ((0, .008, z + r), r * .16, r * .18, on)],
           look["skin"], 14)
    b.loft([((0, -r * .93, z + r * .1), r * .09, r * .07, on), ((0, -r * 1.12, z - r * .16), r * .15, r * .11, on), ((0, -r * 1.0, z - r * .26), r * .1, r * .06, on)], look["skin"], 7)
    for x in (-1, 1):
        b.blob((x * r * .9, .008, z - r * .06), (r * .1, r * .17, r * .24), look["skin"], rng, 0, 1, on)
        eye = Vector((x * r * .37, -r * .84, z + r * .06))
        if dead:
            b.blob(eye + Vector((0, r * .02, 0)), (r * .27, r * .14, r * .25), look.get("socket", "flesh_dark"), rng, 0, 1, on)
            b.blob(eye + Vector((0, -r * .1, 0)), r * .125 * (1.25 if (x > 0) == look.get("wink", True) else .95), look["eye"], rng, 0, 1, on)
        else:
            b.blob(eye, (r * .2, r * .13, r * .225), look["eye"], rng, 0, 1, on)
            b.blob(eye + Vector((-x * r * .02, -r * .085, -r * .005)), (r * .105, r * .06, r * .135), look.get("iris", "rubber"), rng, 0, 1, on)
            b.blob(eye + Vector((x * r * .03, -r * .145, r * .06)), r * .032, "paper", rng, 0, 0, on)
        b.smooth = False
        b.box((x * r * .37, -r * .97, z + r * .37), (r * .42, r * .13, r * .11), look["brow"], (0, -x * look.get("frown", 6), x * 14), .85, on)
        b.smooth = True
    if dead:
        # Open jaw with a few teeth.
        b.blob((0, -r * .84, z - r * .56), (r * .34, r * .13, r * .19), look.get("mouth", "wound"), rng, 0, 1, on)
        b.smooth = False
        for i in range(4):
            if i != look.get("gap", 1):
                b.box((r * (-.2 + i * .135), -r * .95, z - r * .45), (r * .085, r * .06, r * .11), "bone", (6, 0, 0), .8, on)
        for i in range(3):
            b.box((r * (-.13 + i * .13), -r * .94, z - r * .69), (r * .08, r * .06, r * .1), "bone", (-6, 0, 0), .8, on)
    else:
        b.loft([((-r * .2, -r * .885, z - r * .52), r * .02, r * .02, on), ((0, -r * .93, z - r * .565), r * .045, r * .045, on), ((r * .22, -r * .875, z - r * .5), r * .02, r * .02, on)], look.get("mouth", "skin_shade"), 5)
    b.smooth = False
    look["hair"](b, r, z, on, rng)


# ---- Hair and hats ------------------------------------------------------------------------------
def lock(b, base, tip, thick, w, tile):
    base, tip = Vector(base), Vector(tip)
    b.loft([(base, thick, thick * .8, w), (base.lerp(tip, .55) + Vector((0, 0, thick * .4)), thick * .8, thick * .6, w), (tip, thick * .12, thick * .1, w)], tile, 5)


def beanie(b, r, z, w, rng):
    b.smooth = True
    b.loft([((0, .0, z + r * .3), r * .99, r * 1.07, w), ((0, .002, z + r * .36), r * 1.06, r * 1.14, w), ((0, .004, z + r * .58), r * 1.05, r * 1.13, w), ((0, .006, z + r * .64), r * .96, r * 1.04, w)], "scarf", 14, caps=False)
    b.loft([((0, .004, z + r * .5), r * .97, r * 1.05, w), ((0, .016, z + r * .9), r * .84, r * .92, w), ((0, .03, z + r * 1.22), r * .45, r * .5, w), ((0, .034, z + r * 1.32), r * .12, r * .14, w)], "beanie", 14)
    b.blob((0, .036, z + r * 1.42), r * .24, "scarf", rng, .1, 1, w)
    b.loft([((0, .05, z + r * .4), r * .88, r * .8, w), ((0, .06, z - r * .2), r * .86, r * .74, w), ((0, .055, z - r * .66), r * .62, r * .56, w)], "hair", 12)
    b.smooth = False
    for x, y, d in ((-.62, -.78, .3), (-.3, -.93, .22), (.1, -.97, .26), (.5, -.86, .3), (.8, -.55, .5), (-.84, -.5, .55)):       # fringe
        lock(b, (x * r, y * r + .004, z + r * .42), (x * r * 1.05 + r * .06, y * r - r * .06, z + r * (.42 - d)), r * .15, w, "hair")


def tufts(count, tile="hair", long=.7):
    def grow(b, r, z, w, rng):
        for i in range(count):
            a = (i + rng.uniform(.1, .9)) / count * math.pi * 1.5 - math.pi * .25
            up = rng.uniform(.3, .82)
            base = Vector((math.cos(a) * r * .82, math.sin(a) * r * .74 + .01, z + r * up))
            lock(b, base, base + Vector((math.cos(a) * r * .46, abs(math.sin(a)) * r * .5, -r * rng.uniform(.1, long))), r * .2, w, tile)
    return grow


def ponytail(b, r, z, w, rng):
    b.smooth = True
    b.loft([((0, .03, z + r * .1), r * .96, r * .92, w), ((0, .02, z + r * .6), r * .95, r * 1.0, w), ((0, .02, z + r * .98), r * .5, r * .56, w), ((0, .02, z + r * 1.08), r * .1, r * .12, w)], "hair_red", 12)
    b.loft([((0, r * .9, z + r * .5), r * .2, r * .2, w), ((0, r * 1.5, z + r * .2), r * .3, r * .24, w), ((r * .1, r * 1.55, z - r * .7), r * .2, r * .16, w), ((r * .16, r * 1.4, z - r * 1.3), r * .04, r * .04, w)], "hair_red", 7)
    b.smooth = False
    for x in (-.7, -.2, .55):
        lock(b, (x * r, -r * .72, z + r * .72), (x * r * 1.3, -r * 1.02, z - r * .05), r * .16, w, "hair_red")


def straw_hat(b, r, z, w, rng):
    b.smooth = True
    b.loft([((0, 0, z + r * .52), r * 2.0, r * 2.05, w), ((0, 0, z + r * .62), r * 1.95, r * 2.0, w), ((0, .0, z + r * .66), r * 1.0, r * 1.08, w), ((0, .01, z + r * 1.2), r * .86, r * .92, w), ((0, .012, z + r * 1.36), r * .4, r * .44, w)], "hay", 13)
    b.loft([((0, .0, z + r * .68), r * 1.03, r * 1.11, w), ((0, .0, z + r * .84), r * .99, r * 1.07, w)], "rag_red", 13, caps=False)
    b.smooth = False
    tufts(6, "hair_grey", .9)(b, r, z - r * .3, w, rng)


def ranger_hat(b, r, z, w, rng):
    b.smooth = True
    b.loft([((0, 0, z + r * .56), r * 1.72, r * 1.72, w), ((0, 0, z + r * .64), r * 1.7, r * 1.7, w), ((0, 0, z + r * .66), r * .96, r * 1.02, w), ((0, 0, z + r * 1.25), r * .82, r * .86, w), ((0, 0, z + r * 1.62), r * .2, r * .3, w)], "canvas_dark", 13)
    b.loft([((0, 0, z + r * .68), r * .99, r * 1.05, w), ((0, 0, z + r * .84), r * .95, r * 1.0, w)], "leather_dark", 13, caps=False)
    b.smooth = False
    b.box((0, -r * 1.02, z + r * .8), (r * .28, r * .06, r * .24), "paint_yellow", (0, 45, 0), weight=w)
    tufts(5, "hair", .8)(b, r, z - r * .3, w, rng)


def cap(b, r, z, w, rng):
    b.smooth = True
    b.loft([((0, .0, z + r * .4), r * .98, r * 1.04, w), ((0, .004, z + r * .8), r * .84, r * .9, w), ((0, .006, z + r * 1.08), r * .34, r * .38, w)], "paint", 12)
    b.smooth = False
    b.box((r * .24, -r * 1.3, z + r * .46), (r * 1.2, r * .8, r * .07), "paint", (10, 6, -14), .86, w)
    tufts(7, "hair", .7)(b, r, z - r * .24, w, rng)


def hood(b, r, z, w, rng):
    b.smooth = True
    b.loft([((0, .03, z - r * 1.0), r * .98, r * .92, {"Neck": .5, "Head": .5}), ((0, .06, z - r * .4), r * 1.12, r * .94, w), ((0, .075, z + r * .3), r * 1.14, r * .98, w), ((0, .08, z + r * .86), r * .9, r * .84, w), ((0, .09, z + r * 1.2), r * .34, r * .4, w)], "rag_red", 12)
    # Rim of the hood, with the face in its shadow.
    rim = [((math.cos(t) * r * 1.02, -r * .5 + r * .1 * math.cos(2 * t), z + r * .12 + math.sin(t) * r * 1.02), r * .15, r * .15, w) for t in (-.9, -.4, .1, .6, 1.1, 1.571, 2.04, 2.54, 3.04, 3.54, 4.04)]
    b.loft(rim, "rag_red", 6)
    b.smooth = False


def headband(b, r, z, w, rng):
    b.smooth = True
    b.loft([((0, -.002, z + r * .42), r * .96, r * 1.02, w), ((0, 0, z + r * .66), r * .9, r * .97, w)], "bandage", 12, caps=False)
    b.smooth = False
    tufts(12, "hair", .3)(b, r, z + r * .2, w, rng)
    b.box((r * .3, r * 1.1, z + r * .3), (r * .2, r * .05, r * .8), "bandage", (24, 14, 0), .7, w)


def bald(b, r, z, w, rng):
    b.smooth = True
    b.loft([((0, -.002, z + r * .5), r * .94, r * 1.0, w), ((0, 0, z + r * .8), r * .76, r * .84, w)], "bandage", 12, caps=False)
    b.smooth = False
    tufts(4, "hair_grey", .5)(b, r, z - r * .2, w, rng)


def helmet(b, r, z, w, rng):
    b.smooth = True
    b.loft([((0, 0, z + r * .38), r * 1.18, r * 1.26, w), ((0, 0, z + r * .46), r * 1.16, r * 1.24, w), ((0, 0, z + r * .5), r * 1.02, r * 1.1, w), ((0, .004, z + r * .92), r * .84, r * .92, w), ((0, .006, z + r * 1.22), r * .3, r * .34, w)], "paint_yellow", 13)
    b.tube((0, -r * 1.02, z + r * .74), (0, -r * 1.24, z + r * .74), r * .24, r * .27, "metal_dark", 9, w, "lantern")
    b.smooth = False


def antlers(b, r, z, w, rng):
    """The forest took this one long ago: branches for a crown and leaves for hair."""
    b.smooth = True
    b.loft([((0, .01, z + r * .35), r * 1.0, r * 1.04, w), ((0, .02, z + r * .8), r * .8, r * .86, w), ((0, .02, z + r * 1.1), r * .3, r * .32, w)], "moss", 10)
    for x in (-1, 1):
        points = [Vector((x * r * .55, .02, z + r * .8)), Vector((x * r * 1.25, .05, z + r * 1.5)), Vector((x * r * 1.5, .0, z + r * 2.3)), Vector((x * r * 1.2, -.06, z + r * 3.0))]
        b.loft([(p, t, t, w) for p, t in zip(points, (r * .22, r * .17, r * .11, r * .03))], "bark_dark", 6)
        for at, to in ((1, (x * r * 2.1, -.02, z + r * 1.8)), (2, (x * r * 2.15, .06, z + r * 2.75)), (1, (x * r * .9, -.1, z + r * 2.2))):
            b.loft([(points[at], r * .12, r * .12, w), (Vector(to), r * .02, r * .02, w)], "bark_dark", 5)
    b.smooth = False
    for _ in range(26):
        a = rng.uniform(-.5, math.pi + .5)
        base = Vector((math.cos(a) * r * .9, math.sin(a) * r * .8, z + r * rng.uniform(.2, 1.0)))
        lock(b, base, base + Vector((math.cos(a) * r * .5, math.sin(a) * r * .4, -r * rng.uniform(.3, 1.1))), r * .2, w, ("leaf_dark", "moss", "leaf_mid")[rng.randrange(3)])


# ---- What each one carries -------------------------------------------------------------------------
def survivor_gear(b, body, rng):
    on = {"Spine": 1}
    c, h = body.chest, body.hip
    # Backpack with bedroll, straps, scarf and the lantern that lights the player's way.
    b.smooth = True
    b.loft([((0, .24, c - .43), .13, .085, on), ((0, .25, c - .38), .165, .11, on), ((0, .25, c - .1), .16, .105, on), ((0, .235, c + .015), .12, .07, on)], "canvas", 10)
    b.loft([((0, .345, c - .39), .09, .035, on), ((0, .35, c - .34), .11, .05, on), ((0, .345, c - .22), .105, .045, on)], "canvas_dark", 8)
    for x in (-1, 1):
        b.loft([((x * .175, .25, c - .4), .035, .06, on), ((x * .185, .25, c - .3), .045, .07, on), ((x * .175, .25, c - .2), .035, .06, on)], "canvas_dark", 7)
    b.tube((-.23, .235, c + .085), (.23, .235, c + .085), .075, .075, "rag_red", 11, on, "paper")
    b.smooth = False
    b.box((0, .245, c - .02), (.3, .2, .03), "canvas_dark", (-8, 0, 0), weight=on)
    for x in (-.13, .13):
        b.box((x, .235, c + .085), (.032, .165, .165), "leather", weight=on)
        b.box((x, -.142, c - .13), (.044, .024, .3), "leather", (4, 0, 0), weight=on)
        b.box((x, .02, c + .062), (.044, .28, .026), "leather", (4, 0, 0), weight=on)
        b.box((x, -.157, c - .1), (.05, .016, .035), "metal_light", (4, 0, 0), weight=on)
    b.tube((-.2, .33, c - .42), (-.2, .33, c - .02), .012, .012, "wood_light", 5, on)       # rolled map
    # Jacket details: zip, pockets and a lighter hem.
    b.box((0, -.148, c - .18), (.014, .012, .34), "metal_light", (3, 0, 0), weight=on)
    for x in (-1, 1):
        b.box((x * .1, -.135, h + .1), (.085, .02, .07), "jacket_dark", (2, 0, x * 16), weight={"Hips": .7, "Spine": .3})
    b.smooth = True
    b.loft([((0, 0, h - .03), .186, .149, {"Hips": 1}), ((0, 0, h + .012), .187, .15, {"Hips": 1})], "jacket_light", 12, caps=False)
    b.loft([((0, -.006, c + .02), .135, .13, on), ((0, -.012, c + .07), .128, .125, on), ((0, -.01, c + .12), .098, .1, {"Spine": .5, "Neck": .5})], "scarf", 12)
    b.loft([((.07, -.14, c + .03), .045, .03, on), ((.09, -.172, c - .08), .05, .018, on), ((.085, -.168, c - .2), .046, .014, on)], "scarf", 7)
    b.smooth = False
    hip = {"Hips": 1}
    b.box((.215, -.02, h - .06), (.075, .075, .12), "lantern", weight=hip)
    for z in (h + .008, h - .128):
        b.box((.215, -.02, z), (.095, .095, .022), "metal_dark", weight=hip)
    for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
        b.box((.215 + x * .04, -.02 + y * .04, h - .06), (.01, .01, .12), "metal_dark", weight=hip)
    b.box((-.205, .0, h - .03), (.06, .13, .13), "leather_dark", weight=hip)
    b.box((-.21, .0, h + .02), (.07, .14, .03), "leather", weight=hip)


def torn(b, body, tile, rng, count=9):
    """Loose strips that break the straight hem of the clothes."""
    k = body.bulk
    for i in range(count):
        a = 2 * math.pi * i / count
        x, y = math.cos(a) * .172 * k, math.sin(a) * .135 * k - body.belly * .5
        b.box((x, y, body.hip - .05), (.075 * k, .016, rng.uniform(.09, .2)), tile, (0, 0, math.degrees(a) + 90), .4, {"Hips": 1})


def overgrown(b, body, rng, amount=1.0, sides=(1, -1)):
    """Moss, leaves and mushrooms: these zombies come from the forest floor."""
    c, s, k = body.chest, body.shoulders, body.bulk
    for x in sides[:1 if amount < 1 else 2]:
        b.blob((x * s * .9, .02, c + .075), (.1 * k, .1 * k, .045), ["moss", "moss", "leaf_light"], rng, .2, 1, {"Spine": .8, "UpperArm" + ("L" if x > 0 else "R"): .2})
        for i in range(int(3 * amount)):
            at = Vector((x * s * (.62 + .22 * i), .05 + .03 * (i % 2), c + .1))
            t = .05 + .02 * (i % 2)
            b.smooth = True
            b.loft([(at, .014, .014, {"Spine": 1}), (at + Vector((0, 0, t)), .011, .011, {"Spine": 1})], "stem", 5)
            b.loft([(at + Vector((0, 0, t - .012)), .042, .042, {"Spine": 1}), (at + Vector((0, 0, t + .012)), .036, .036, {"Spine": 1}), (at + Vector((0, 0, t + .032)), .01, .01, {"Spine": 1})], "cap_brown" if i % 2 else "cap_red", 8)
            b.smooth = False
    for _ in range(int(7 * amount)):
        a = rng.uniform(0, 2 * math.pi)
        at = Vector((math.cos(a) * .18 * k, math.sin(a) * .14 * k, c - rng.uniform(.02, .34)))
        out = Vector((math.cos(a), math.sin(a), .3))
        ids = [b.vert(at + Vector((-.03, 0, 0)), {"Spine": 1}), b.vert(at + Vector((.03, 0, 0)), {"Spine": 1}), b.vert(at + out * .07, {"Spine": 1})]
        b.face(ids, "leaf_mid")
        b.face(ids[::-1], "leaf_dark")


def overalls(b, body, rng, tile="overall"):
    k, c, h, on = body.bulk, body.chest, body.hip, {"Spine": 1}
    b.box((0, -.143 * k - body.belly * .7, c - .19), (.24 * k, .025, .2), tile, (4, 0, 0), .86, on)
    b.box((0, -.158 * k - body.belly * .7, c - .19), (.1 * k, .012, .08), "denim_dark", (4, 0, 0), weight=on)
    for x in (-1, 1):
        b.box((x * .095 * k, -.137 * k, c - .03), (.035, .022, .16), tile, (-14, 0, 0), weight=on)
        b.box((x * .1 * k, .01, c + .072), (.035, .24 * k, .02), tile, weight=on)
        b.box((x * .09 * k, .128 * k, c - .1), (.035, .02, .3), tile, (-4, 0, -x * 6), weight=on)
        b.box((x * .1 * k, -.156 * k - body.belly * .6, c - .1), (.03, .012, .03), "paint_yellow", weight=on)


def broken_pack(b, body, rng):
    c, on = body.chest, {"Spine": 1}
    b.box((.03, .21, c - .16), (.27, .16, .34), "paint", (0, 9, 0), .86, on)
    b.box((.04, .3, c - .2), (.18, .04, .15), "paint_burnt", (0, 9, 0), .9, on)
    b.box((-.1, -.135, c - .1), (.04, .02, .3), "leather_dark", (4, 0, 0), weight=on)


def ranger_kit(b, body, rng):
    c, h, on = body.chest, body.hip, {"Spine": 1}
    for x in (-1, 1):
        b.box((x * .09, -.142, c - .09), (.085, .02, .08), "canvas_dark", (4, 0, 0), weight=on)
    b.box((.09, -.155, c - .03), (.04, .012, .045), "paint_yellow", (4, 0, 0), .5, on)
    b.box((0, -.14, c + .0), (.05, .02, .2), "leather_dark", (4, 0, 4), .6, on)
    b.box((-.2, 0, h - .02), (.05, .1, .12), "leather_dark", weight={"Hips": 1})


def wrapped(b, body, rng):
    """The heavy one: bandaged arm, chain across the chest and a shoulder plate made from a road sign."""
    k, c, s, on = body.bulk, body.chest, body.shoulders, {"Spine": 1}
    a = body.arm_bulk
    shoulder = Vector((-s, 0, c + .01))
    elbow = shoulder + Vector((-.06, .01, -body.arm * .47))
    b.smooth = True
    for i in range(4):
        at = shoulder.lerp(elbow, .3 + i * .18)
        b.loft([(at, .078 * a, .08 * a, {"UpperArmR": 1}), (at + Vector((-.004, 0, -.04)), .077 * a, .079 * a, {"UpperArmR": 1})], "bandage", 9, caps=False)
    b.smooth = False
    for i in range(9):
        t = i / 8
        b.blob((s * .8 - t * s * 1.6, -.15 * k - math.sin(t * math.pi) * .07, c - .02 - t * .3), (.032, .02, .024), "metal_dark", rng, 0, 0, on)
    b.tube((s * 1.02, -.02, c + .115), (s * 1.13, -.02, c + .145), .17, .17, "metal_mid", 8, {"Spine": .5, "UpperArmL": .5}, "paint")
    b.box((s * 1.14, -.02, c + .149), (.02, .2, .05), "paper", (0, -14, 0), weight={"Spine": .5, "UpperArmL": .5})


def pickaxe(b, body, rng):
    c, on = body.chest, {"Spine": 1}
    b.tube((.24, .2 * body.bulk, c - .55), (-.18, .2 * body.bulk, c + .22), .026, .024, "wood_light", 6, on)
    b.smooth = True
    b.loft([((-.42, .2 * body.bulk, c - .02), .01, .01, on), ((-.28, .2 * body.bulk, c + .16), .032, .024, on), ((-.12, .2 * body.bulk, c + .26), .04, .03, on), ((.1, .2 * body.bulk, c + .24), .01, .01, on)], "metal_mid", 6)
    b.smooth = False
    b.tube((-.2, .02, body.hip + .1), (.2, .02, body.hip + .1), .001, .001, "rope", 3, on)


def ancient_body(b, body, rng):
    """Plates of bark, a glowing heart and a small garden on its back."""
    k, c, s, h = body.bulk, body.chest, body.shoulders, body.hip
    on = {"Spine": 1}
    b.blob((0, -.15 * k - body.belly * .9, c - .24), (.12, .06, .14), "eye_green", rng, .08, 1, on)
    for i in range(8):
        a = 2 * math.pi * i / 8
        at = Vector((math.cos(a) * .13, -.17 * k - body.belly * .9, c - .24 + math.sin(a) * .16))
        b.box(at, (.1, .06, .07), "bark_dark", (0, -math.degrees(a) + 90, 0), .8, on)
    for side, x in (("L", 1), ("R", -1)):
        for i in range(4):
            b.box((x * s * (1.04 + .05 * i), .02 - .05 * (i % 2), c + .1 - i * .09), (.26, .3, .06), "bark_dark" if i % 2 else "bark_grey", (0, x * (24 + 14 * i), rng.uniform(-12, 12)), .7, {"UpperArm" + side: .8, "Spine": .2})
        shoulder = Vector((x * s, 0, c + .01))
        elbow = shoulder + Vector((x * .06, .01, -body.arm * .47))
        wrist = elbow + Vector((x * .025, -.03, -body.arm * .42))
        for t in (.25, .6):
            b.box(elbow.lerp(wrist, t) + Vector((x * .07 * body.arm_bulk, 0, 0)), (.06, .16, .16), "bark_grey", (0, x * 12, 0), .7, {"Forearm" + side: 1})
        for i in range(3):      # roots for claws
            b.loft([(wrist + Vector((0, (-.05 + .05 * i) * body.arm_bulk, -.13)), .022, .022, {"Hand" + side: 1}), (wrist + Vector((-x * .05, (-.07 + .06 * i) * body.arm_bulk, -.28)), .004, .004, {"Hand" + side: 1})], "bark_dark", 5)
        knee = Vector((x * .11 * k ** .5, -.012, body.leg * .5))
        b.box(knee + Vector((0, -.085 * k, 0)), (.16, .06, .2), "bark_grey", (8, 0, 0), .7, {"Shin" + side: .6, "Thigh" + side: .4})
    for i in range(9):
        a = rng.uniform(-.2, math.pi + .2)
        at = Vector((math.cos(a) * s * rng.uniform(.3, .95), .06 + math.sin(a) * .12 * k, c + rng.uniform(.02, .12)))
        b.blob(at, (.13, .12, .07), ["moss", "moss", "leaf_light"], rng, .2, 0, on)
    for x, y, t in ((-.16, .14, .16), (.12, .18, .22), (.24, .08, .12), (-.02, .2, .11)):
        at = Vector((x * k * .8, y * k * .8, c + .09))
        b.smooth = True
        b.loft([(at, .028, .028, on), (at + Vector((0, 0, t)), .02, .02, on)], "stem", 6)
        b.loft([(at + Vector((0, 0, t - .03)), t * .56, t * .56, on), (at + Vector((0, 0, t + .02)), t * .48, t * .48, on), (at + Vector((0, 0, t + .06)), t * .12, t * .12, on)], "cap_red" if t > .15 else "spore", 9)
        b.smooth = False
    for i in range(16):         # skirt of roots and leaves
        a = 2 * math.pi * i / 16
        top = Vector((math.cos(a) * .19 * k, math.sin(a) * .15 * k - body.belly * .4, h + .02))
        lock(b, top, top + Vector((math.cos(a) * .07, math.sin(a) * .07, -rng.uniform(.18, .42))), .05, {"Hips": 1}, ("leaf_dark", "bark_dark", "moss")[i % 3])


def look(**changes):
    base = dict(hips="denim", torso_low="jacket", torso="jacket", collar="jacket_dark", skin="skin", hand="leather", eye="eye", brow="hair", hair=beanie, sleeve_L="jacket", sleeve_R="jacket",
                leg_L="denim", leg_R="denim", shoe_L="leather_dark", shoe_R="leather_dark")
    base.update(changes)
    return base


def undead(**changes):
    base = dict(skin="flesh", hand="flesh_dark", eye="eye_glow", glow=True, brow="flesh_dark", mouth="wound", curl=30, frown=18)
    base.update(changes)
    return look(**base)


def dressed(*parts):
    return lambda b, body, rng: [part(b, body, rng) for part in parts]


strips = lambda tile, count=9: lambda b, body, rng: torn(b, body, tile, rng, count)
moss = lambda amount=1.0, sides=(1, -1): lambda b, body, rng: overgrown(b, body, rng, amount, sides)

CHARACTERS = {
    "Survivor": (Body(1.76, 1.0, .205, .6, .82, .162, 1.12), look(belt="leather_dark", cuff="jacket_light", knee="leather"), survivor_gear),
    # The walkers: a lumberjack, a hiker, a farmer and a ranger.
    "Zombie_Walker": (Body(1.76, 1.0, .205, .66, .82, .158, 1.08), undead(hips="denim_dark", torso_low="plaid", torso="plaid", collar="plaid", hair=tufts(12, "hair_red"), brow="hair_red", sleeve_L="flesh", short_L="plaid", sleeve_R="plaid",
                                                                          leg_L="denim_dark", leg_R="denim_dark", torn_R=True, shoe_L="leather_dark", shoe_R=None, belt="leather"), dressed(strips("plaid"), moss(1, (1, -1)))),
    "Zombie_Walker_B": (Body(1.7, .94, .195, .64, .8, .156, 1.0), undead(skin="flesh_blue", hand="flesh_blue", hips="canvas", torso_low="paint_teal", torso="paint_teal", collar="paint_teal", hair=cap, sleeve_L="rag_grey", sleeve_R="flesh_blue",
                                                                         short_R="rag_grey", leg_L="canvas_dark", leg_R="canvas_dark", torn_L=True, shoe_L="leather", shoe_R="leather", gap=2, wink=False), dressed(strips("paint_teal", 7), broken_pack, moss(.5, (-1, 1)))),
    "Zombie_Walker_C": (Body(1.78, 1.08, .21, .66, .82, .158, 1.12, .035), undead(skin="flesh_pale", hand="flesh_pale", hips="overall", torso_low="plaid_green", torso="plaid_green", collar="plaid_green", hair=straw_hat, brow="hair_grey", sleeve_L="plaid_green",
                                                                                  sleeve_R="flesh_pale", short_R="plaid_green", leg_L="overall", leg_R="overall", torn_R=True, shoe_L=None, shoe_R="leather_dark", gap=0), dressed(overalls, moss(.5))),
    "Zombie_Walker_D": (Body(1.72, .92, .19, .64, .82, .154, .98), undead(hips="canvas_dark", torso_low="uniform", torso="uniform", collar="uniform", hair=ranger_hat, sleeve_L="uniform", sleeve_R="uniform", cuff="rag_brown",
                                                                          leg_L="canvas_dark", leg_R="canvas_dark", shoe_L="leather_dark", shoe_R="leather_dark", belt="leather_dark", gap=2), dressed(ranger_kit, strips("uniform", 7), moss(1, (-1, 1)))),
    # The fast ones.
    "Zombie_Runner": (Body(1.72, .84, .182, .7, .88, .146, .88), undead(hips="rag_grey", torso_low="rag_red", torso="rag_red", collar="rag_red", hair=hood, sleeve_L="rag_red", sleeve_R="flesh", short_R="rag_red",
                                                                        leg_L="rag_grey", leg_R="rag_grey", torn_L=True, shoe_L="rubber", shoe_R="rubber", hem=.05), strips("rag_red", 7)),
    "Zombie_Runner_B": (Body(1.7, .82, .176, .68, .88, .148, .84), undead(skin="flesh_blue", hand="flesh_blue", hips="rubber", torso_low="scarf", torso="scarf", collar="flesh_blue", hair=ponytail, brow="hair_red", sleeve_L="flesh_blue", sleeve_R="flesh_blue",
                                                                          leg_L="rubber", leg_R="rubber", torn_R=True, shoe_L="paint", shoe_R=None, wink=False), dressed(strips("scarf", 5), moss(.5))),
    # The heavy ones.
    "Zombie_Brute": (Body(1.82, 1.5, .31, .78, .76, .158, 1.72, .1), undead(hips="rag_brown", torso_low="flesh", torso="rag_brown", collar="flesh_dark", hair=bald, sleeve_L="flesh", sleeve_R="flesh", leg_L="rag_brown", leg_R="rag_brown", torn_L=True,
                                                                            shoe_L="leather_dark", shoe_R="leather_dark", belt="leather_dark"), dressed(strips("rag_brown"), wrapped, moss(1))),
    "Zombie_Brute_B": (Body(1.8, 1.44, .3, .78, .78, .154, 1.66, .07), undead(skin="flesh_pale", hand="flesh_pale", hips="denim_dark", torso_low="rag_grey", torso="rag_grey", collar="flesh_pale", hair=helmet, sleeve_L="flesh_pale", sleeve_R="flesh_pale",
                                                                              short_L="rag_grey", short_R="rag_grey", leg_L="denim_dark", leg_R="denim_dark", shoe_L="rubber", shoe_R="rubber", belt="leather", gap=0), dressed(overalls, pickaxe, moss(.5))),
    # The guardian of the forest, every few hordes.
    "Zombie_Colossus": (Body(1.94, 1.66, .36, .92, .74, .15, 1.95, .1), undead(skin="bark_grey", hand="bark_dark", hips="bark_dark", torso_low="bark_dark", torso="bark_grey", collar="moss", hair=antlers, brow="bark_dark", eye="eye_green", socket="rubber", mouth="rubber",
                                                                               sleeve_L="bark_dark", sleeve_R="bark_dark", leg_L="bark_dark", leg_R="bark_dark", shoe_L=None, shoe_R=None, frown=26), dressed(ancient_body)),
}


# ---- Animation: rotations are given in the character's space (degrees), so +X always bends forward ---
def pose(rig, frame, turns, lift=0.0, forward=0.0):
    for bone in rig.pose.bones:
        bone.rotation_mode = "QUATERNION"
        x, y, z = turns.get(bone.name, (0, 0, 0))
        world = (Matrix.Rotation(math.radians(z), 3, "Z") @ Matrix.Rotation(math.radians(y), 3, "Y") @ Matrix.Rotation(math.radians(x), 3, "X"))
        rest = bone.bone.matrix_local.to_3x3()
        turn = (rest.inverted() @ world @ rest).to_quaternion()
        if bone.name in previous and previous[bone.name].dot(turn) < 0:
            turn.negate()
        previous[bone.name] = turn
        bone.rotation_quaternion = turn
        bone.keyframe_insert("rotation_quaternion", frame=frame)
        if bone.name == "Hips":
            bone.location = rest.inverted() @ Vector((0, -forward, lift))
            bone.keyframe_insert("location", frame=frame)


previous = {}


def action(rig, name, frames):
    """`frames` is a list of (seconds, turns, lift[, forward])."""
    previous.clear()
    clip = bpy.data.actions.new(name)
    clip.use_fake_user = True
    rig.animation_data_create()
    rig.animation_data.action = clip
    for seconds, turns, *move in frames:
        pose(rig, 1 + round(seconds * FPS), turns, *move)
    clip.use_frame_range = True
    clip.frame_start, clip.frame_end = 1, 1 + round(frames[-1][0] * FPS)
    return clip


def merged(*poses):
    result = {}
    for item in poses:
        for bone, turn in item.items():
            result[bone] = tuple(a + b for a, b in zip(result.get(bone, (0, 0, 0)), turn))
    return result


def gait(base, seconds, stride, knee, swing, elbow, bob, lean, steps=8, sway=3, floor=0.0):
    frames = []
    for i in range(steps + 1):
        t = 2 * math.pi * i / steps
        turns = {"Hips": (lean * .35, 0, math.sin(t) * sway), "Spine": (lean * .65, 0, -math.sin(t) * sway * 2), "Neck": (-lean * .5, 0, 0), "Head": (-lean * .4, 0, math.sin(t) * sway * .6)}
        for side, phase in (("L", 0), ("R", math.pi)):
            s, c = math.sin(t + phase), math.cos(t + phase)
            # Negative X swings a hanging limb forward, towards -Y.
            turns["Thigh" + side] = (-stride * s - stride * .16, 0, 0)
            turns["Shin" + side] = (knee * max(0, c) ** 1.3 + knee * .14, 0, 0)
            turns["Foot" + side] = (stride * .3 * s - knee * .1 * max(0, c), 0, 0)
            turns["UpperArm" + side] = (swing * s, 0, 0)
            turns["Forearm" + side] = (-elbow - swing * .25 * (1 - s), 0, 0)
        frames.append((seconds * i / steps, merged(base, turns), -bob * abs(math.sin(t)) - floor))
    return frames


def survivor_clips(rig):
    ready = {"UpperArmL": (-6, -5, 0), "UpperArmR": (-14, 7, 0), "ForearmL": (-16, 0, 0), "ForearmR": (-34, 0, 0), "HandR": (-14, 0, 0), "ThighL": (-3, -2, 0), "ThighR": (3, 2, 0), "ShinL": (5, 0, 0), "ShinR": (4, 0, 0)}
    breath = {"Spine": (2.4, 0, 0), "Head": (-1.6, 0, 3), "UpperArmL": (2, -1.5, 0), "UpperArmR": (2, 1.5, 0)}
    action(rig, "Idle", [(0, ready, 0), (.9, merged(ready, breath), -.008), (1.8, merged(ready, {"Head": (0, 0, -5)}), 0), (2.7, merged(ready, breath, {"Head": (0, 0, -6)}), -.008), (3.6, ready, 0)])
    action(rig, "Walk", gait({"UpperArmL": (0, -5, 0), "UpperArmR": (0, 7, 0)}, 1.0, 26, 42, 22, 14, .02, 4))
    action(rig, "Run", gait({"UpperArmL": (0, -8, 0), "UpperArmR": (0, 9, 0)}, .64, 42, 82, 38, 62, .045, 14, floor=.015))
    windup = {"Spine": (-7, 0, -26), "UpperArmR": (-128, 24, 0), "ForearmR": (-72, 0, 0), "UpperArmL": (-34, -10, 0), "ForearmL": (-48, 0, 0), "Head": (0, 0, 16)}
    strike = {"Spine": (20, 0, 24), "UpperArmR": (-62, -16, 0), "ForearmR": (-12, 0, 0), "HandR": (22, 0, 0), "UpperArmL": (18, -16, 0), "ForearmL": (-42, 0, 0), "Head": (-8, 0, -14)}
    follow = {"Spine": (24, 0, 34), "UpperArmR": (-28, -30, 0), "ForearmR": (-18, 0, 0), "HandR": (10, 0, 0), "UpperArmL": (24, -18, 0), "ForearmL": (-38, 0, 0), "Head": (-8, 0, -18)}
    action(rig, "Attack", [(0, ready, 0), (.1, windup, 0), (.2, strike, -.02), (.3, follow, -.02), (.5, ready, 0)])
    back_up = {"Spine": (-4, 0, 34), "UpperArmR": (-86, -44, 0), "ForearmR": (-84, 0, 0), "UpperArmL": (-20, -12, 0), "ForearmL": (-40, 0, 0), "Head": (0, 0, -20)}
    across = {"Spine": (14, 0, -20), "UpperArmR": (-72, 22, 0), "ForearmR": (-10, 0, 0), "HandR": (12, 0, 0), "UpperArmL": (22, -18, 0), "ForearmL": (-34, 0, 0), "Head": (-6, 0, 12)}
    rest = {"Spine": (16, 0, -34), "UpperArmR": (-40, 44, 0), "ForearmR": (-20, 0, 0), "UpperArmL": (26, -20, 0), "ForearmL": (-30, 0, 0), "Head": (-6, 0, 20)}
    action(rig, "Attack2", [(0, ready, 0), (.1, back_up, 0), (.2, across, -.02), (.3, rest, -.02), (.5, ready, 0)])
    tuck = {"Spine": (46, 0, 0), "Neck": (18, 0, 0), "Head": (22, 0, 0), "UpperArmL": (-52, -8, 0), "UpperArmR": (-52, 8, 0), "ForearmL": (-74, 0, 0), "ForearmR": (-74, 0, 0),
            "ThighL": (-104, -4, 0), "ThighR": (-98, 4, 0), "ShinL": (118, 0, 0), "ShinR": (112, 0, 0)}
    leap = {"Spine": (30, 0, 0), "UpperArmL": (-96, -6, 0), "UpperArmR": (-92, 6, 0), "ForearmL": (-18, 0, 0), "ForearmR": (-18, 0, 0), "ThighL": (-28, 0, 0), "ThighR": (22, 0, 0), "ShinL": (52, 0, 0), "ShinR": (28, 0, 0)}
    roll = lambda x: merged(tuck, {"Hips": (x, 0, 0)})
    action(rig, "Dodge", [(0, ready, 0), (.08, merged(leap, {"Hips": (26, 0, 0)}), -.22), (.17, roll(105), -.5), (.26, roll(195), -.52), (.35, roll(285), -.5), (.43, merged(ready, {"Hips": (360, 0, 0), "Spine": (28, 0, 0), "ThighL": (-60, 0, 0), "ThighR": (-40, 0, 0), "ShinL": (88, 0, 0), "ShinR": (80, 0, 0)}), -.24), (.55, merged(ready, {"Hips": (360, 0, 0)}), 0)])
    draw = {"Spine": (0, 0, -52), "UpperArmL": (-88, -8, 34), "ForearmL": (-6, 0, 0), "UpperArmR": (-82, 34, 0), "ForearmR": (-112, 0, 0), "Head": (0, 0, 50)}
    release = merged(draw, {"UpperArmR": (6, 16, 0), "ForearmR": (22, 0, 0)})
    action(rig, "Shoot", [(0, ready, 0), (.12, draw, 0), (.18, release, 0), (.42, draw, 0), (.62, ready, 0)])
    reach = {"Spine": (38, 0, 0), "Head": (-20, 0, 0), "UpperArmL": (-62, 4, 0), "UpperArmR": (-66, -4, 0), "ForearmL": (-22, 0, 0), "ForearmR": (-18, 0, 0)}
    action(rig, "Interact", [(0, ready, 0), (.2, reach, -.03), (.36, merged(reach, {"ForearmL": (-30, 0, 0), "ForearmR": (-30, 0, 0)}), -.03), (.6, ready, 0)])
    action(rig, "Hit", [(0, ready, 0), (.08, merged(ready, {"Spine": (-17, 0, 12), "Head": (-16, 0, 12), "UpperArmL": (-28, -24, 0), "UpperArmR": (-22, 24, 0)}), 0), (.34, ready, 0)])
    knees = merged(ready, {"Spine": (26, 0, 0), "Head": (24, 0, 0), "ThighL": (-34, -5, 0), "ThighR": (-14, 5, 0), "ShinL": (112, 0, 0), "ShinR": (96, 0, 0)})
    down = {"Hips": (82, 0, 8), "Spine": (6, 0, 6), "Head": (-6, 0, 42), "UpperArmL": (-96, -34, 0), "UpperArmR": (-48, 34, 0), "ForearmL": (-32, 0, 0), "ForearmR": (-22, 0, 0), "ThighL": (-4, -8, 0), "ThighR": (-14, 8, 0),
            "ShinL": (10, 0, 0), "ShinR": (24, 0, 0), "FootL": (40, 0, 0), "FootR": (30, 0, 0)}
    low = rig.data.bones["Hips"].head_local.z
    action(rig, "Die", [(0, ready, 0), (.16, merged(ready, {"Spine": (-16, 0, 0), "Head": (-18, 0, 0)}), 0), (.55, knees, -low * .52), (.95, down, -low + .17, .25), (1.05, down, -low + .15, .25), (1.3, down, -low + .15, .25)])


def zombie_clips(rig, runner=False, brute=False, boss=False):
    slump = 26 if runner else 12 if brute else 17
    tilt = 14 if not brute else 6
    base = {"Spine": (slump, 0, 5), "Neck": (-slump * .3, 0, 0), "Head": (-slump * .35, tilt, 0), "UpperArmL": (-46 if not brute else -16, -7 if not brute else -16, 0), "ForearmL": (-26, 0, 0),
            "UpperArmR": (-24 if not brute else -12, 9 if not brute else 17, 0), "ForearmR": (-34, 0, 0), "ThighL": (-8, -2, 0), "ThighR": (-2, 3, 0), "ShinL": (15, 0, 0), "ShinR": (10, 0, 0)}
    sway = {"Spine": (3, 5, -6), "Head": (4, -9, 8), "UpperArmL": (7, 0, 0), "UpperArmR": (-9, 0, 0)}
    action(rig, "Idle", [(0, base, -.02), (1.1, merged(base, sway), -.03), (2.1, merged(base, {"Head": (-5, 4, -10), "Hips": (0, -3, 0)}), -.02), (3.2, base, -.02)])
    upper = {k: v for k, v in base.items() if "Thigh" not in k and "Shin" not in k}
    limp = gait(upper, 1.5 if not brute else 1.8, 19, 26, 7, 0, .03, 0, sway=7, floor=.015)
    # The right leg drags behind, which makes the silhouette readable from far away.
    action(rig, "Walk", [(s, merged(t, {"ShinR": (12, 0, 0), "ThighR": (6, 3, 0), "Spine": (0, 4 * math.sin(6.283 * s / limp[-1][0]), 0)}), *m) for s, t, *m in limp])
    action(rig, "Run", gait(merged(upper, {"UpperArmL": (-22, 0, 0), "UpperArmR": (-34, 0, 0)}), .62, 40, 74, 12, 0, .04, 6, floor=.02))
    raised = merged(base, {"Spine": (-20, 0, -14), "UpperArmL": (-84, 0, 0), "UpperArmR": (-108, 0, 0), "ForearmL": (-16, 0, 0), "ForearmR": (-22, 0, 0), "Head": (-10, 0, 0)})
    swipe = merged(base, {"Spine": (22, 0, 16), "UpperArmL": (-18, 12, 0), "UpperArmR": (-22, -14, 0), "ForearmL": (12, 0, 0), "ForearmR": (20, 0, 0), "Head": (6, 0, 0)})
    action(rig, "Attack", [(0, base, -.02), (.26, raised, 0), (.4, swipe, -.05), (.52, swipe, -.05), (.85, base, -.02)])
    if brute:       # both fists against the ground
        above = merged(base, {"Spine": (-30, 0, 0), "UpperArmL": (-150, 6, 0), "UpperArmR": (-154, -6, 0), "ForearmL": (-30, 0, 0), "ForearmR": (-26, 0, 0), "Head": (-14, 0, 0), "ThighL": (-10, 0, 0), "ShinL": (16, 0, 0)})
        slam = merged(base, {"Spine": (46, 0, 0), "UpperArmL": (-44, 10, 0), "UpperArmR": (-46, -10, 0), "ForearmL": (16, 0, 0), "ForearmR": (22, 0, 0), "Head": (-20, 0, 0), "ThighL": (-34, 0, 0), "ThighR": (-26, 0, 0), "ShinL": (52, 0, 0), "ShinR": (44, 0, 0)})
        action(rig, "Attack2", [(0, base, -.02), (.42 if boss else .3, above, .02), (.52 if boss else .4, slam, -.17), (.72, slam, -.17), (1.1, base, -.02)])
    else:           # a grab with both hands
        open_arms = merged(base, {"Spine": (-14, 0, 0), "UpperArmL": (-30, -52, 0), "UpperArmR": (-52, 50, 0), "ForearmL": (-10, 0, 0), "ForearmR": (-12, 0, 0), "Head": (-16, 0, 0)})
        grab = merged(base, {"Spine": (22, 0, 0), "UpperArmL": (-36, 20, 0), "UpperArmR": (-58, -20, 0), "ForearmL": (-24, 0, 0), "ForearmR": (-20, 0, 0), "Head": (12, 0, 0)})
        action(rig, "Attack2", [(0, base, -.02), (.26, open_arms, 0), (.4, grab, -.05), (.52, grab, -.05), (.85, base, -.02)])
    tall = rig.data.bones["Hips"].head_local.z
    buried = merged(base, {"Spine": (-30, 0, 0), "UpperArmL": (-128, 0, 0), "UpperArmR": (-150, 0, 0), "ForearmL": (6, 0, 0), "ForearmR": (10, 0, 0), "Head": (-20, 0, 0)})
    push = merged(base, {"Spine": (30, 0, 12), "UpperArmL": (-10, -26, 0), "UpperArmR": (-26, 26, 0), "ForearmL": (-30, 0, 0), "ForearmR": (-26, 0, 0), "Head": (-30, 0, 0)})
    kneel = merged(base, {"Spine": (22, 0, -8), "ThighL": (-86, 0, 0), "ShinL": (92, 0, 0), "ThighR": (8, 0, 0), "ShinR": (66, 0, 0), "UpperArmL": (-22, 0, 0)})
    action(rig, "Rise", [(0, buried, -tall * 2.35), (.35, merged(buried, {"Spine": (0, 6, 0)}), -tall * 1.7), (.7, push, -tall * 1.12), (1.0, merged(push, {"Spine": (6, 0, -18)}), -tall * .84), (1.35, kneel, -tall * .4), (1.8, base, -.02)])
    if boss:
        howl = merged(base, {"Spine": (-34, 0, 0), "Head": (-28, 0, 0), "UpperArmL": (10, -58, 0), "UpperArmR": (4, 58, 0), "ForearmL": (-40, 0, 0), "ForearmR": (-40, 0, 0)})
        action(rig, "Roar", [(0, base, -.02), (.4, howl, 0), (.7, merged(howl, {"Head": (0, 0, 12)}), 0), (1.0, merged(howl, {"Head": (0, 0, -12)}), 0), (1.3, howl, 0), (1.8, base, -.02)])
    action(rig, "Hit", [(0, base, -.02), (.08, merged(base, {"Spine": (-26, 0, 18), "Head": (-20, 0, 14), "UpperArmL": (24, -14, 0), "UpperArmR": (20, 14, 0)}), -.02), (.36, base, -.02)])
    low = rig.data.bones["Hips"].head_local.z
    back = {"Hips": (-84, 0, -8), "Spine": (4, 0, -6), "Head": (10, 0, -34), "UpperArmL": (-22, -62, 0), "UpperArmR": (-34, 58, 0), "ForearmL": (-24, 0, 0), "ForearmR": (-40, 0, 0), "ThighL": (-18, -10, 0),
            "ThighR": (-4, 10, 0), "ShinL": (34, 0, 0), "ShinR": (10, 0, 0)}
    reel = merged(base, {"Spine": (-34, 0, 0), "Head": (-22, 0, 0), "ThighL": (-20, 0, 0), "ShinL": (24, 0, 0), "UpperArmL": (-30, -30, 0), "UpperArmR": (-34, 30, 0)})
    action(rig, "Die", [(0, base, -.02), (.18, reel, -.05), (.62, back, -low + .2, -.35), (.72, back, -low + .17, -.35), (1.1, back, -low + .17, -.35)])


def make(name, material):
    body, tiles, gear = CHARACTERS[name]
    rng = seeded(name)
    rig = skeleton(name + "_Rig", body)
    builder = Builder()
    flesh_out(builder, body, tiles, rng)
    gear(builder, body, rng)
    builder.shade(0, lambda p: .7 + .3 * min(1, max(0, p.z) / (body.top * .6)))
    mesh = builder.build(name, material)
    mesh.parent = rig
    mesh.modifiers.new("Armature", "ARMATURE").object = rig
    if name == "Survivor":
        survivor_clips(rig)
    else:
        zombie_clips(rig, "Runner" in name, "Brute" in name or "Colossus" in name, "Colossus" in name)
    return rig, mesh
