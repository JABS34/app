"""Rigged characters. They stand on Z = 0 and look at -Y. One skeleton layout serves everybody."""
import math
import bpy
from mathutils import Matrix, Quaternion, Vector
import moves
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
    if "Shielded" in name:      # what it covers itself with, on a bone of its own: it can be broken
        elbow, wrist = Vector(data.edit_bones["ForearmL"].head), Vector(data.edit_bones["ForearmL"].tail)
        middle = elbow.lerp(wrist, .6)
        bone("Shield", middle, middle + Vector((0, -.12, 0)), "ForearmL", (0, 0, 1))
    if name.startswith("Survivor"):     # the bow goes in the other hand
        grip = Vector((-grip.x, grip.y, grip.z))
        bone("GripL", grip, grip + Vector((0, -.12, .02)), "HandL", (0, 0, -1))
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

    look.get("head", head)(b, body, look, rng)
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
            curl, claw = look.get("curl", 14) / 14, look.get("claw", 0)
            tip = base + Vector((-x * .026 * curl, -.012 * curl, -.082 - claw * .35))
            b.loft([(base, .019 * a, .018 * a, {hand: 1}), (base + Vector((-x * .008 * curl, -.004, -.045 - claw * .2)), .018 * a, .017 * a, {hand: 1}), (tip, .011 * a, .011 * a, {hand: 1})], glove, 6)
            if claw:
                b.loft([(tip + Vector((0, 0, .012)), .01 * a, .01 * a, {hand: 1}), (tip + Vector((-x * .02, -.03, -claw)), .002, .002, {hand: 1})], look.get("nail", "bark_dark"), 5)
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
    if look.get("glow"):
        dead_face(b, r, z, look, rng, on)
        look["hair"](b, r, z, on, rng)
        return
    b.smooth = True
    b.loft([((0, -.014, z - r * .99), r * .4, r * .44, on), ((0, -.026, z - r * .72), r * .66, r * .76, on), ((0, -.018, z - r * .34), r * .84, r * .92, on),
            ((0, -.006, z + r * .12), r * .9, r * .97, on), ((0, .002, z + r * .5), r * .87, r * .94, on), ((0, .006, z + r * .82), r * .6, r * .66, on), ((0, .008, z + r), r * .16, r * .18, on)],
           look["skin"], 14)
    b.loft([((0, -r * .93, z + r * .1), r * .09, r * .07, on), ((0, -r * 1.12, z - r * .16), r * .15, r * .11, on), ((0, -r * 1.0, z - r * .26), r * .1, r * .06, on)], look["skin"], 7)
    for x in (-1, 1):
        b.blob((x * r * .9, .008, z - r * .06), (r * .1, r * .17, r * .24), look["skin"], rng, 0, 1, on)
        eye = Vector((x * r * .37, -r * .84, z + r * .06))
        b.blob(eye, (r * .2, r * .13, r * .225), look["eye"], rng, 0, 1, on)
        b.blob(eye + Vector((-x * r * .02, -r * .085, -r * .005)), (r * .105, r * .06, r * .135), look.get("iris", "rubber"), rng, 0, 1, on)
        b.blob(eye + Vector((x * r * .03, -r * .145, r * .06)), r * .032, "paper", rng, 0, 0, on)
        b.smooth = False
        b.box((x * r * .37, -r * .97, z + r * .37), (r * .42, r * .13, r * .11), look["brow"], (0, -x * look.get("frown", 6), x * 14), .85, on)
        b.smooth = True
    b.loft([((-r * .2, -r * .885, z - r * .52), r * .02, r * .02, on), ((0, -r * .93, z - r * .565), r * .045, r * .045, on), ((r * .22, -r * .875, z - r * .5), r * .02, r * .02, on)], look.get("mouth", "skin_shade"), 5)
    b.smooth = False
    look["hair"](b, r, z, on, rng)


def dead_face(b, r, z, look, rng, on):
    """A skull under the skin: sunken cheeks, black sockets with one spark each and a jaw that hangs."""
    drop = look.get("jaw", .3)      # How far the jaw hangs, in head radii.
    skin = look["skin"]
    b.smooth = True
    b.loft([((0, -.02, z - r * .66), r * .5, r * .66, on), ((0, -.018, z - r * .3), r * .7, r * .88, on), ((0, -.012, z - r * .06), r * .86, r * .95, on),
            ((0, -.004, z + r * .24), r * .88, r * .95, on), ((0, .004, z + r * .58), r * .86, r * .95, on), ((0, .008, z + r * .86), r * .58, r * .66, on), ((0, .01, z + r * 1.02), r * .16, r * .18, on)], skin, 14)
    # The jaw apart from the skull, with darkness in between.
    low = z - r * (.78 + drop)
    b.loft([((0, -.03, low - r * .2), r * .26, r * .3, on), ((0, -.034, low), r * .46, r * .6, on), ((0, -.026, low + r * .2), r * .5, r * .66, on)], skin, 10)
    b.blob((0, -r * .3, z - r * (.6 + drop * .5)), (r * .4, r * .42, r * (.26 + drop * .5)), look.get("mouth", "rubber"), rng, 0, 1, on)
    for x in (-1, 1):
        b.loft([((x * r * .56, -r * .3, z - r * .34), r * .1, r * .16, on), ((x * r * .44, -r * .34, low + r * .12), r * .08, r * .13, on)], look.get("sinew", "flesh_dark"), 5)
        b.blob((x * r * .6, -r * .62, z - r * .2), (r * .2, r * .16, r * .12), skin, rng, 0, 1, on)       # cheekbone
        b.blob((x * r * .9, .008, z - r * .02), (r * .08, r * .16, r * .22), skin, rng, .1, 1, on)
        eye = Vector((x * r * .35, -r * .8, z + r * .1))
        b.blob(eye, (r * .25, r * .16, r * .22), look.get("socket", "rubber"), rng, .06, 1, on)
        b.blob(eye + Vector((0, -r * .15, -r * .01)), r * (.1 if (x > 0) == look.get("wink", True) else .066), look["eye"], rng, 0, 1, on)
    b.smooth = False
    for x in (-1, 1):
        b.box((x * r * .35, -r * .92, z + r * .36), (r * .5, r * .2, r * .12), look["brow"], (18, -x * look.get("frown", 6), x * 14), .8, on)
    b.box((0, -r * .97, z - r * .14), (r * .13, r * .08, r * .24), look.get("socket", "rubber"), (0, 0, 0), .4, on)      # what is left of the nose
    teeth = look.get("teeth", 6)
    for i in range(teeth):
        x = (i / (teeth - 1) - .5) * r * .72
        front = -r * (.9 - abs(x / r) ** 2 * .7)
        long = rng.uniform(.14, .26)
        if i != look.get("gap", 1):
            b.box((x, front, z - r * (.6 + long / 2)), (r * .09, r * .07, r * long), "bone", (4, 180, 0), .45, on)
        if i != teeth - 1 - look.get("gap", 1):
            b.box((x * .8, front + r * .22, low + r * (.18 + long / 2)), (r * .085, r * .07, r * long), "bone", (-6, 0, 0), .45, on)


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


def hood_of(tile):
    return lambda b, r, z, w, rng: hood(b, r, z, w, rng, tile)


def hood(b, r, z, w, rng, tile="rag_red"):
    b.smooth = True
    b.loft([((0, .03, z - r * 1.0), r * .98, r * .92, {"Neck": .5, "Head": .5}), ((0, .06, z - r * .4), r * 1.12, r * .94, w), ((0, .075, z + r * .3), r * 1.14, r * .98, w), ((0, .08, z + r * .86), r * .9, r * .84, w), ((0, .09, z + r * 1.2), r * .34, r * .4, w)], tile, 12)
    # Rim of the hood, with the face in its shadow.
    rim = [((math.cos(t) * r * 1.02, -r * .5 + r * .1 * math.cos(2 * t), z + r * .12 + math.sin(t) * r * 1.02), r * .15, r * .15, w) for t in (-.9, -.4, .1, .6, 1.1, 1.571, 2.04, 2.54, 3.04, 3.54, 4.04)]
    b.loft(rim, tile, 6)
    b.smooth = False


def combed(tile, style="short"):
    """Clean hair that covers the whole head: short, gathered in a bun or in a ponytail."""
    def grow(b, r, z, w, rng):
        b.smooth = True
        b.loft([((0, .05, z - r * .5), r * .74, r * .74, w), ((0, .036, z - r * .1), r * .97, r * .93, w), ((0, .016, z + r * .34), r * 1.02, r * 1.0, w), ((0, .006, z + r * .7), r * .92, r * .99, w), ((0, .008, z + r * 1.0), r * .58, r * .64, w), ((0, .01, z + r * 1.13), r * .12, r * .14, w)], tile, 13)
        if style == "bun":
            b.blob((0, r * 1.1, z + r * .56), (r * .4, r * .36, r * .38), tile, rng, .08, 1, w)
        elif style == "tail":
            b.loft([((0, r * .92, z + r * .5), r * .2, r * .2, w), ((0, r * 1.5, z + r * .24), r * .32, r * .26, w), ((r * .08, r * 1.55, z - r * .7), r * .22, r * .18, w), ((r * .14, r * 1.4, z - r * 1.4), r * .04, r * .04, w)], tile, 8)
            b.loft([((0, r * .98, z + r * .5), r * .24, r * .24, w), ((0, r * 1.12, z + r * .44), r * .25, r * .25, w)], "scarf", 8)
        b.smooth = False
        for x, d in ((-.86, .5), (-.56, .24), (-.18, .14), (.24, .18), (.6, .28), (.88, .52)):
            lock(b, (x * r, -r * (.86 - abs(x) * .34), z + r * .74), (x * r * 1.12 + r * .08, -r * (1.06 - abs(x) * .42), z + r * (.6 - d)), r * .22, w, tile)
    return grow


def banded(hair, tile):
    """A ribbon across the forehead."""
    def grow(b, r, z, w, rng):
        hair(b, r, z, w, rng)
        b.smooth = True
        b.loft([((0, .004, z + r * .4), r * 1.06, r * 1.08, w), ((0, .004, z + r * .58), r * 1.03, r * 1.07, w)], tile, 13, caps=False)
        b.smooth = False
    return grow


def bearded(hat, tile):
    """Any hat, over a beard and a moustache."""
    def grow(b, r, z, w, rng):
        hat(b, r, z, w, rng)
        b.smooth = True
        b.loft([((0, -r * .24, z - r * 1.3), r * .3, r * .34, w), ((0, -r * .3, z - r * .96), r * .62, r * .66, w), ((0, -r * .2, z - r * .62), r * .8, r * .84, w), ((0, -r * .06, z - r * .34), r * .9, r * .9, w)], tile, 11, caps=False)
        b.blob((0, -r * .3, z - r * 1.2), (r * .36, r * .4, r * .22), tile, rng, .08, 1, w)
        b.smooth = False
        for x in (-1, 1):
            lock(b, (x * r * .04, -r * 1.02, z - r * .36), (x * r * .46, -r * .92, z - r * .56), r * .15, w, tile)
    return grow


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


def long_hair(b, r, z, w, rng):
    """Wet black hair that hides half of the face and reaches the chest."""
    b.smooth = True
    b.loft([((0, .05, z - r * 1.5), r * .72, r * .4, {"Neck": .4, "Spine": .6}), ((0, .055, z - r * .5), r * .96, r * .72, w), ((0, .03, z + r * .3), r * 1.0, r * .98, w), ((0, .016, z + r * .78), r * .8, r * .88, w), ((0, .012, z + r * 1.1), r * .22, r * .26, w)], "hair", 12)
    b.smooth = False
    for i in range(20):
        a = math.pi * (-.32 + 1.64 * i / 19)
        out = Vector((math.cos(a), math.sin(a), 0))
        if out.y < -.55 and out.x < .1:       # half of the face stays in sight
            continue
        base = Vector((out.x * r * .9, out.y * r * .9, z + r * rng.uniform(.35, .6)))
        lock(b, base, base + Vector((out.x * r * .3, out.y * r * .3 - r * .1, -r * rng.uniform(2.0, 3.3))), r * .2, {"Head": .75, "Spine": .25}, "hair")
    for x, d in ((.3, 1.9), (.52, 2.5), (.72, 2.2)):
        lock(b, (x * r, -r * .7, z + r * .74), (x * r * .9, -r * 1.02, z + r * (.74 - d)), r * .17, w, "hair")


def welder(b, r, z, w, rng):
    """A plate of iron for a face, with a slit where two sparks can be seen."""
    b.smooth = True
    b.loft([((0, .0, z + r * .4), r * .98, r * 1.04, w), ((0, .004, z + r * .84), r * .8, r * .86, w), ((0, .006, z + r * 1.08), r * .34, r * .38, w)], "leather_dark", 12)
    b.loft([((0, -r * .32, z - r * 1.16), r * .5, r * .66, w), ((0, -r * .26, z - r * .5), r * .86, r * .92, w), ((0, -r * .2, z + r * .3), r * .98, r * .98, w), ((0, -r * .1, z + r * .84), r * .8, r * .82, w), ((0, 0, z + r * 1.04), r * .3, r * .34, w)], ["rust", "metal_dark", "metal_dark", "rust"], 12)
    b.smooth = False
    b.box((0, -r * 1.17, z + r * .16), (r * 1.1, r * .1, r * .3), "rubber", weight=w)
    for x in (-1, 1):
        b.blob((x * r * .27, -r * 1.22, z + r * .16), (r * .11, r * .05, r * .075), "eye_glow", rng, 0, 1, w)
        b.tube((x * r * .98, -r * .1, z + r * .26), (x * r * 1.14, -r * .1, z + r * .26), r * .17, r * .15, "metal_mid", 7, w)
    for i in range(3):
        b.box((r * (-.4 + i * .4), -r * 1.12, z - r * .46), (r * .07, r * .08, r * .34), "rubber", (6, 0, 0), weight=w)


def sack_head(b, body, look, rng):
    """A sack with straw coming out, two burnt holes and a mouth that somebody sewed."""
    r, z, w = body.head, body.neck + .035 + body.head, {"Head": 1}
    b.smooth = True
    b.loft([((0, -.004, z - r * 1.24), r * .5, r * .54, {"Neck": 1}), ((0, -.01, z - r * 1.02), r * .66, r * .72, w), ((0, -.02, z - r * .5), r * 1.1, r * 1.12, w), ((.004, -.012, z + r * .2), r * 1.14, r * 1.16, w),
            ((.012, .0, z + r * .8), r * .9, r * .96, w), ((.03, .014, z + r * 1.16), r * .4, r * .46, w), ((.05, .03, z + r * 1.52), r * .3, r * .2, w), ((.075, .05, z + r * 1.66), r * .1, r * .08, w)], "canvas", 13)
    b.loft([((0, -.004, z - r * 1.22), r * .6, r * .64, {"Neck": 1}), ((0, -.006, z - r * 1.06), r * .62, r * .67, {"Neck": .6, "Head": .4})], "rope", 11, caps=False)
    for x, size in ((-1, 1.0), (1, 1.35)):
        eye = Vector((x * r * .42, -r * 1.0, z + r * .1))
        b.blob(eye, (r * .27 * size ** .5, r * .16, r * .25 * size), "rubber", rng, .16, 1, w)
        b.blob(eye + Vector((0, -r * .13, 0)), (r * .1, r * .07, r * .1 * size), "eye_glow", rng, 0, 1, w)
    b.smooth = False
    points = [Vector((x * r, -r * (1.13 - .3 * x * x), z - r * (.52 - .2 * x * x * (1 if x < 0 else 1.9)))) for x in (-.62, -.36, -.1, .16, .42, .66)]
    for a, c in zip(points, points[1:]):
        b.tube(a, c, r * .035, r * .035, "rubber", 4, w)
    for p in points:
        b.box(p, (r * .05, r * .06, r * .3), "rubber", (0, rng.uniform(-14, 14), 0), weight=w)
    b.box((r * .5, -r * .86, z + r * .66), (r * .5, r * .05, r * .42), "rag_red", (34, 12, 22), weight=w)
    for i in range(12):
        a = 2 * math.pi * i / 12
        base = Vector((math.cos(a) * r * .5, math.sin(a) * r * .54, z - r * 1.14))
        lock(b, base, base + Vector((math.cos(a) * r * .8, math.sin(a) * r * .7, -r * rng.uniform(.2, .7))), r * .09, {"Neck": 1}, "hay")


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


def limb(body, side):
    """Shoulder, elbow and wrist of one arm in the rest pose."""
    x = 1 if side == "L" else -1
    shoulder = Vector((x * body.shoulders, 0, body.chest + .01))
    elbow = shoulder + Vector((x * .06, .01, -body.arm * .47))
    return shoulder, elbow, elbow + Vector((x * .025, -.03, -body.arm * .42))


def roots(b, body, rng, amount=6, tile="bark_dark"):
    """The forest grows under their skin: dark roots along the neck, the chest and the arms."""
    k, c, n, a = body.bulk, body.chest, body.neck, body.arm_bulk
    b.smooth = True
    for i in range(amount):
        t = math.pi * (-.98 + .96 * (i + rng.random() * .6) / amount)
        points = [(Vector((math.cos(t) * .05 * k, math.sin(t) * .062 * k - .01, n + .05)), {"Neck": .5, "Head": .5}), (Vector((math.cos(t) * .078 * k ** .5, math.sin(t) * .08 * k ** .5, n - .02)), {"Neck": .5, "Spine": .5}),
                  (Vector((math.cos(t + .12) * .15 * k, math.sin(t) * .12 * k, c + .04)), {"Spine": 1}), (Vector((math.cos(t + .2) * .19 * k, math.sin(t) * .148 * k - body.belly * .3, c - rng.uniform(.06, .2))), {"Spine": 1})]
        b.loft([(p, w * a, w * a, on) for (p, on), w in zip(points, (.006, .011, .012, .002))], tile, 4)
    for side, x in (("L", 1), ("R", -1)):
        _, elbow, wrist = limb(body, side)
        for i in range(2):
            t = rng.uniform(0, 6.28)
            around = lambda p, q, w: p + Vector((math.cos(t + q) * w * a, math.sin(t + q) * w * a, 0))
            b.loft([(around(elbow, 0, .058), .005 * a, .005 * a, {"Forearm" + side: 1}), (around(elbow.lerp(wrist, .4), .5, .062), .011 * a, .011 * a, {"Forearm" + side: 1}), (around(wrist, 1.1, .046), .009 * a, .009 * a, {"Forearm" + side: .7, "Hand" + side: .3}),
                    (around(wrist + Vector((0, 0, -.1)), 1.4, .034), .002, .002, {"Hand" + side: 1})], tile, 4)
    b.smooth = False


def ribs(b, body, rng, tile="bone"):
    """Hunger: a dark hollow where the shirt is torn, and the ribs over it."""
    k, c, on = body.bulk, body.chest, {"Spine": 1}
    b.smooth = True
    b.blob((-.03, -.108 * k, c - .15), (.13 * k, .05 * k, .14), "flesh_dark", rng, .12, 1, on)
    for i in range(4):
        for x in (-1, 1):
            z = c - .055 - i * .052
            b.loft([(Vector((-.03 + x * .008, -.154 * k, z - .012)), .006, .008, on), (Vector((-.03 + x * .065 * k, -.15 * k, z)), .011, .012, on), (Vector((-.03 + x * .118 * k, -.112 * k, z + .022)), .004, .006, on)], tile, 5)
    b.smooth = False


def spores(b, body, rng):
    """About to burst: bright sacs all over the belly and the back, under a raincoat that no longer closes."""
    k, c, h, on = body.bulk, body.chest, body.hip, {"Spine": 1}
    b.smooth = True
    centre = Vector((0, -.16, h + .2))
    b.blob(centre, (.33, .32, .34), ["flesh_dark", "flesh_pale", "flesh_pale"], rng, .035, 2, {"Hips": .5, "Spine": .5})
    for turn, rise, size in ((-1.57, .1, .13), (-1.05, .42, .09), (-2.15, -.28, .1), (-.75, -.12, .085), (-2.45, .3, .08), (-1.35, -.55, .075), (-1.8, .68, .07), (-1.0, .85, .055)):
        away = Vector((math.cos(turn) * math.cos(rise), math.sin(turn) * math.cos(rise), math.sin(rise)))
        at = centre + Vector((away.x * .31, away.y * .3, away.z * .3))
        b.blob(at, size * 1.22, "flesh_dark", rng, .08, 1, {"Hips": .5, "Spine": .5})
        b.blob(at + away * size * .55, size, "sac", rng, .04, 1, {"Hips": .5, "Spine": .5})
    for x, y, z, size in ((-.15, .2, -.05, .13), (.13, .22, .02, .16), (.02, .25, -.22, .12), (-.2, .12, .1, .1), (.22, .08, .11, .09)):
        b.blob((x * k * .8, y * k * .72, c + z), size, ["flesh_dark", "sac", "sac"], rng, .05, 1, on)
    for side, x in (("L", 1), ("R", -1)):        # open coat
        b.loft([((x * .2 * k, -.1, h - .16), .07, .2, {"Hips": 1}), ((x * .22 * k, -.09, h + .16), .06, .2, {"Hips": .5, "Spine": .5}), ((x * .17 * k, -.05, c - .02), .08, .15, on)], "paint_yellow", 8)
        _, elbow, wrist = limb(body, side)
        b.blob(elbow.lerp(wrist, .5) + Vector((x * .05, -.05, 0)), .06, "sac", rng, .05, 1, {"Forearm" + side: 1})
    b.smooth = False


def held(b, body, parts):
    """A tool in the right hand. In the rest pose it points forwards, along -Y."""
    _, _, wrist = limb(body, "R")
    grip, on = wrist + Vector((0, -.02, -.075)), {"HandR": 1}
    parts(b, lambda x, y, z: grip + Vector((x, -y, z)), on)


def pitchfork(b, at, on):
    b.tube(at(0, -.62, 0), at(0, .86, 0), .02, .019, "wood_mid", 6, on)
    b.tube(at(0, .8, 0), at(0, .92, 0), .028, .024, "rust", 6, on)
    b.box(at(0, .92, 0), (.3, .035, .03), "rust", weight=on)
    for x in (-.135, 0, .135):
        b.loft([(at(x, .92, 0), .014, .014, on), (at(x, 1.14, .02), .012, .012, on), (at(x, 1.36, -.01), .002, .002, on)], "metal_mid", 5)


def great_axe(b, at, on):
    b.tube(at(0, -.4, 0), at(0, .74, 0), .024, .021, "wood_dark", 6, on)
    b.box(at(0, .64, 0), (.05, .13, .12), "metal_dark", weight=on)
    # Two wedges: thick at the handle and sharp outside.
    for way, tile, near, far, reach in ((-1, "metal_mid", .06, .2, .3), (1, "rust", .05, .1, .17)):
        inner = [b.vert(at(x, .64 + y, way * .05), on) for x, y in ((-.022, -near), (.022, -near), (.022, near), (-.022, near))]
        outer = [b.vert(at(0, .64 + y, way * z), on) for y, z in ((-far, reach), (0, reach * 1.08), (far, reach))]
        faces = [(inner[1], outer[0], outer[1], outer[2], inner[2]), (inner[3], outer[2], outer[1], outer[0], inner[0]), (inner[0], outer[0], inner[1]), (inner[2], outer[2], inner[3])]
        for face in faces:
            b.face(face if way > 0 else face[::-1], tile)


def car_door(b, body, rng):
    """The door of a car on the left forearm. It hangs in front of the body once the arm is lifted."""
    _, elbow, wrist = limb(body, "L")
    centre, on = elbow.lerp(wrist, .6) + Vector((0, -.1, 0)), {"Shield": 1}
    # In the rest pose the arm hangs, so the height of the door goes along the depth of the body.
    at = lambda x, up, out=0.0: centre + Vector((x, up, -out))
    b.box(at(-.12, .16), (.68, .56, .07), "paint_teal", weight=on)
    b.box(at(-.12, .17, .045), (.52, .3, .03), "rust", weight=on)
    b.box(at(-.12, -.09, .042), (.66, .05, .03), "metal_mid", weight=on)
    for x in (-.43, .19):       # window frame
        b.box(at(x, -.28), (.05, .36, .05), "paint_teal", weight=on)
    b.box(at(-.12, -.46), (.67, .05, .05), "paint_teal", weight=on)
    b.box(at(-.28, -.29), (.26, .3, .015), "glass", (0, 0, 12), .7, on)
    b.box(at(.1, -.02, .06), (.14, .035, .04), "metal_dark", weight=on)
    for x, y in ((-.34, .33), (-.02, .3), (.12, .08)):       # dents
        b.blob(at(x, y, .035), (.07, .06, .02), "metal_dark", rng, .2, 1, on)
    _, _, hand = limb(body, "R")
    b.box((-body.shoulders * 1.05, 0, body.chest + .09), (.2, .22, .09), "rubber", (0, 14, 0), .8, {"Spine": .5, "UpperArmR": .5})
    b.tube((0, -.14 * body.bulk, body.chest - .02), (0, -.17 * body.bulk, body.chest - .02), .11, .11, "metal_dark", 10, {"Spine": 1}, "rust")


def throat(b, body, rng):
    """A throat full of mud and moss, that shines from inside before it spits."""
    c, n, k = body.chest, body.neck, body.bulk
    b.smooth = True
    b.blob((0, -.1, n - .01), (.13, .12, .13), "flesh_dark", rng, .06, 2, {"Neck": .6, "Spine": .4})
    for x, y, z, size in ((-.07, -.18, .0, .06), (.075, -.17, .03, .065), (0, -.2, -.055, .07), (-.03, -.19, .07, .045), (.12, -.06, -.03, .05), (-.125, -.06, -.02, .05)):
        b.blob((x, y, n + z), size, "sac", rng, .05, 1, {"Neck": .6, "Spine": .4})
    for i in range(6):      # what drips from it
        x = rng.uniform(-.13, .13)
        b.loft([((x, -.13 * k - .03, c - .02), .022, .012, {"Spine": 1}), ((x + .01, -.15 * k - .02, c - rng.uniform(.12, .26)), .005, .005, {"Spine": 1})], "moss", 5)
    b.smooth = False


def buried(b, body, rng):
    """Earth on the back, roots in the hair and hands like shovels."""
    c, k, on = body.chest, body.bulk, {"Spine": 1}
    for x, y, z, size in ((-.12, .15, .02, .14), (.12, .17, -.02, .16), (0, .2, -.17, .15), (.02, .1, .1, .12), (-.2, .08, .06, .1), (.21, .06, .05, .1)):
        b.blob((x * k, y * k, c + z), size, ["bark_dark", "wood_dark", "moss"], rng, .22, 1, on)
    for side, x in (("L", 1), ("R", -1)):
        _, elbow, wrist = limb(body, side)
        on_hand = {"Hand" + side: 1}
        b.smooth = True
        b.blob(wrist + Vector((0, -.02, -.09)), (.1, .06, .12), "bark_dark", rng, .1, 1, on_hand)
        for i in range(4):
            y = -.07 + i * .035
            b.loft([(wrist + Vector((x * .01, y, -.15)), .024, .02, on_hand), (wrist + Vector((x * .03, y * 1.4 - .03, -.27)), .02, .014, on_hand), (wrist + Vector((-x * .02, y * 1.5 - .08, -.36)), .003, .003, on_hand)], "bone", 5)
        b.smooth = False
        b.box(elbow + Vector((0, -.05, 0)), (.13, .08, .16), "leather_dark", weight={"Forearm" + side: .5, "UpperArm" + side: .5})


def springs(b, body, rng):
    """Shins wrapped in roots that pull like the string of a bow."""
    for side, x in (("L", 1), ("R", -1)):
        knee, ankle = Vector((x * .11 * body.bulk ** .5, -.012, body.leg * .5)), Vector((x * .115 * body.bulk ** .5, .02, .09))
        b.smooth = True
        for i in range(3):
            t = i * 2.1
            out = Vector((math.cos(t) * .062, math.sin(t) * .062, 0))
            b.loft([(knee + out + Vector((0, 0, .1)), .008, .008, {"Thigh" + side: 1}), (knee + out * 1.25, .017, .017, {"Shin" + side: .6, "Thigh" + side: .4}), (knee.lerp(ankle, .5) + out * 1.1, .015, .015, {"Shin" + side: 1}), (ankle + out * .8, .006, .006, {"Shin" + side: 1})], "bark_dark", 5)
        b.smooth = False
        b.box(knee + Vector((0, -.07, .01)), (.11, .04, .13), "leather", (6, 0, 0), .7, {"Shin" + side: .6, "Thigh" + side: .4})
    b.box((0, -.132 * body.bulk, body.chest - .1), (.14, .012, .15), "bandage", (4, 0, 0), weight={"Spine": 1})     # the number of a race


def rags(b, body, tile, rng, long=.6, count=12):
    """A torn gown from the waist almost to the ground."""
    k, h = body.bulk, body.hip
    for i in range(count):
        a = 2 * math.pi * i / count
        out = Vector((math.cos(a), math.sin(a), 0))
        top, reach = Vector((out.x * .17 * k, out.y * .14 * k, h + .05)), long * rng.uniform(.75, 1.15)
        side = Vector((-out.y, out.x, 0)) * .062 * k
        leg = "ThighL" if out.x > .2 else "ThighR" if out.x < -.2 else "Hips"
        on, low = {"Hips": 1}, {"Hips": .45, leg: .55} if leg != "Hips" else {"Hips": 1}
        point = rng.uniform(-.8, .8)
        # Two layers a little apart: in the same place one would shade the other black.
        for layer in (0, 1):
            gap = -out * .016 * layer
            ids = [b.vert(gap + top - side, on), b.vert(gap + top + side, on), b.vert(gap + top + out * .09 + side * 1.3 - Vector((0, 0, reach * .55)), low), b.vert(gap + top + out * .09 - side * 1.3 - Vector((0, 0, reach * .55)), low),
                   b.vert(gap + top + out * .13 + side * point - Vector((0, 0, reach)), low)]
            for face in ((1, 0, 3, 2), (2, 3, 4)):
                b.face([ids[j] for j in (reversed(face) if layer else face)], tile)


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


def tool_belt(b, body, rng):
    """What a mechanic never takes off."""
    h, k, hip = body.hip, body.bulk, {"Hips": 1}
    for x, y, tile in ((.19, -.05, "leather"), (-.19, -.05, "leather_dark"), (-.12, .14, "leather")):
        b.box((x * k, y * k, h - .02), (.09, .07, .13), tile, weight=hip)
    b.tube((.2 * k, -.06, h + .02), (.21 * k, -.07, h + .13), .012, .012, "metal_light", 5, hip)
    b.tube((-.2 * k, -.06, h + .0), (-.2 * k, -.07, h + .12), .02, .02, "paint", 6, hip)
    b.box((-.2 * k, -.07, h + .13), (.09, .03, .035), "metal_mid", weight=hip)


def neckerchief(tile):
    def tie(b, body, rng):
        c, on = body.chest, {"Spine": 1}
        b.smooth = True
        b.loft([((0, -.006, c + .02), .132, .126, on), ((0, -.012, c + .07), .124, .12, on), ((0, -.01, c + .11), .098, .098, {"Spine": .5, "Neck": .5})], tile, 12)
        b.loft([((.02, -.13, c + .04), .04, .03, on), ((.0, -.156, c - .05), .05, .016, on), ((.0, -.15, c - .13), .008, .006, on)], tile, 6)
        b.smooth = False
    return tie


def apron(b, body, rng):
    k, c, h = body.bulk, body.chest, body.hip
    out = -.146 * k - body.belly
    b.box((0, out + .01, c - .17), (.26 * k, .02, .26), "canvas", (3, 0, 0), .9, {"Spine": 1})
    b.box((0, out - .006, h - .08), (.34 * k, .02, .34), "canvas", (-3, 0, 0), .94, {"Hips": 1})
    b.box((0, out - .022, h - .02), (.2 * k, .012, .11), "canvas_dark", (-3, 0, 0), weight={"Hips": 1})
    for x in (-1, 1):
        b.box((x * .1 * k, -.12 * k, c + .0), (.028, .02, .16), "canvas_dark", (-16, 0, x * 6), weight={"Spine": 1})
    b.tube((.07, out - .03, h + .02), (.08, out - .034, h + .1), .013, .02, "wood_light", 5, {"Hips": 1})


def coat(tile, long=.42):
    """The tails of a coat, open in front, that go with the legs."""
    def hang(b, body, rng):
        k, h, count = body.bulk, body.hip, 13
        b.smooth = True
        for layer in (0, 1):        # outside, and the lining a little further in
            rows = []
            for i in range(count):  # from one side of the front, around the back, to the other
                a = math.pi * (-.4 + 1.8 * i / (count - 1))
                out = Vector((math.cos(a), math.sin(a), 0))
                leg = "ThighL" if out.x > 0 else "ThighR"
                share = min(.85, abs(out.x) * 1.1)
                spread = (1 - layer * .07) * k
                rows.append([b.vert(Vector((out.x * (.184 + flare) * spread, out.y * (.152 + flare) * spread, h + .06 - long * down)), {"Hips": 1 - share * down, leg: share * down} if down else {"Hips": 1}) for down, flare in ((0, 0), (.45, .02), (1, .052 + .012 * (i % 2)))])
            for one, two in zip(rows, rows[1:]):
                for j in range(2):
                    face = [one[j], one[j + 1], two[j + 1], two[j]]
                    b.face(face[::-1] if layer else face, tile)
        b.smooth = False
    return hang


def leader(b, body, rng):
    """A keeper of keys: a sash with a radio and a ring of keys."""
    c, h, on = body.chest, body.hip, {"Spine": 1}
    for i in range(7):
        t = i / 6
        b.box((-.15 + .3 * t, -.142 - .012 * math.sin(t * math.pi), c + .02 - .34 * t), (.07, .02, .07), "leather", (4, 48, 0), weight=on)
    b.box((.13, -.165, c - .06), (.06, .035, .11), "rubber", (4, 0, 0), weight=on)
    b.tube((.15, -.165, c - .01), (.15, -.165, c + .09), .006, .006, "metal_dark", 5, on)
    for i in range(3):
        b.box((-.16 + i * .014, -.09, h - .09 - i * .012), (.012, .02, .08), "metal_light", (0, 10 * (i - 1), 0), weight={"Hips": 1})


def scout(b, body, rng):
    """A quiver at the back, with its strap."""
    c, on = body.chest, {"Spine": 1}
    b.tube((-.1, .17, c - .32), (.12, .2, c + .06), .055, .065, "leather", 9, on, "leather_dark")
    for i in range(5):
        a = i * 1.26
        base = Vector((.12 + math.cos(a) * .03, .2 + math.sin(a) * .03, c + .04))
        b.tube(base, base + Vector((.07, .01, .15)), .006, .006, "wood_light", 4, on)
        b.box(base + Vector((.075, .011, .16)), (.004, .035, .06), ("petal_white", "scarf")[i % 2], (0, 25, 0), weight=on)
    for i in range(6):
        t = i / 5
        b.box((.14 - .28 * t, -.128 - .016 * math.sin(t * math.pi), c + .04 - .3 * t), (.06, .016, .05), "leather_dark", (4, -47, 0), weight=on)


def doctor(b, body, rng):
    c, h, on = body.chest, body.hip, {"Spine": 1}
    for x in (-1, 1):           # the lapels, a badge with a green cross and the tube around the neck
        b.box((x * .055, -.146, c - .1), (.05, .014, .24), "petal_white", (4, 0, x * 14), .5, on)
    b.box((.095, -.152, c - .1), (.055, .012, .055), "paint_teal", (4, 0, 0), weight=on)
    b.box((.095, -.16, c - .1), (.036, .008, .012), "petal_white", (4, 0, 0), weight=on)
    b.box((.095, -.16, c - .1), (.012, .008, .036), "petal_white", (4, 0, 0), weight=on)
    b.smooth = True
    b.loft([((math.cos(t) * .1, -.02 - math.sin(t) * .1, c + .085 - max(0, math.sin(t)) * .1), .012, .012, on) for t in (-.7, -.2, .4, 1.0, 1.571, 2.14, 2.74, 3.34, 3.84)], "rubber", 6)
    b.loft([((0, -.145, c - .04), .011, .011, on), ((-.02, -.16, c - .15), .011, .011, on)], "rubber", 6)
    b.blob((-.02, -.166, c - .16), (.026, .014, .026), "metal_light", rng, 0, 1, on)
    b.smooth = False


def look(**changes):
    base = dict(hips="denim", torso_low="jacket", torso="jacket", collar="jacket_dark", skin="skin", hand="leather", eye="eye", brow="hair", hair=beanie, sleeve_L="jacket", sleeve_R="jacket",
                leg_L="denim", leg_R="denim", shoe_L="leather_dark", shoe_R="leather_dark")
    base.update(changes)
    return base


def undead(**changes):
    base = dict(skin="flesh", hand="flesh_dark", eye="eye_glow", glow=True, brow="flesh_dark", mouth="rubber", curl=30, frown=20, claw=.035)
    base.update(changes)
    return look(**base)


def dressed(*parts):
    return lambda b, body, rng: [part(b, body, rng) for part in parts]


veins = lambda amount=6: lambda b, body, rng: roots(b, body, rng, amount)
hollow = lambda b, body, rng: ribs(b, body, rng)
tool = lambda parts: lambda b, body, rng: held(b, body, parts)
gown = lambda tile, long=.6: lambda b, body, rng: rags(b, body, tile, rng, long)
strips = lambda tile, count=9: lambda b, body, rng: torn(b, body, tile, rng, count)
moss = lambda amount=1.0, sides=(1, -1): lambda b, body, rng: overgrown(b, body, rng, amount, sides)

CHARACTERS = {
    "Survivor": (Body(1.76, 1.0, .205, .6, .82, .162, 1.12), look(belt="leather_dark", cuff="jacket_light", knee="leather"), survivor_gear),
    # Those who live: a mechanic, a cook, the leader of the community, a carpenter, a scout and the doctor.
    "Survivor_Nora": (Body(1.72, .92, .192, .59, .82, .158, .98), look(hips="overall", torso_low="overall", torso="rag_teal", collar="rag_teal", hair=combed("hair_red", "tail"), brow="hair_red", sleeve_L="rag_teal", sleeve_R="rag_teal", hand="skin", cuff="rag_teal",
                                                                       leg_L="overall", leg_R="overall", knee="denim_dark", belt="leather_dark"), dressed(overalls, tool_belt, neckerchief("scarf"))),
    "Survivor_Bruno": (Body(1.74, 1.22, .23, .6, .78, .164, 1.24, .055), look(skin="leather", hand="leather", mouth="leather_dark", hips="canvas_dark", torso_low="plaid_green", torso="plaid_green", collar="plaid_green", hair=bearded(straw_hat, "hair_grey"), brow="hair_grey",
                                                                              sleeve_L="leather", sleeve_R="leather", short_L="plaid_green", short_R="plaid_green", leg_L="canvas_dark", leg_R="canvas_dark", shoe_L="rubber", shoe_R="rubber"), dressed(apron)),
    "Survivor_Marta": (Body(1.7, 1.0, .198, .58, .8, .158, 1.0), look(skin="skin_shade", hand="skin_shade", mouth="leather", hips="rag_brown", torso_low="uniform", torso="uniform", collar="uniform", hair=combed("hair_grey", "bun"), brow="hair_grey", sleeve_L="uniform", sleeve_R="uniform",
                                                                      cuff="canvas", leg_L="rag_brown", leg_R="rag_brown", belt="leather_dark"), dressed(coat("uniform"), leader, neckerchief("rag_red"))),
    "Survivor_Tomas": (Body(1.84, 1.16, .235, .64, .86, .16, 1.24), look(hips="denim_dark", torso_low="plaid", torso="plaid", collar="plaid", hair=bearded(combed("hair"), "hair"), sleeve_L="plaid", sleeve_R="plaid", hand="skin", leg_L="denim_dark", leg_R="denim_dark",
                                                                         belt="leather", knee="leather"), dressed(tool_belt)),
    "Survivor_Lia": (Body(1.6, .84, .176, .55, .76, .156, .88), look(skin="skin_shade", hand="leather_dark", mouth="leather", hips="canvas_dark", torso_low="paint_yellow", torso="paint_yellow", collar="paint_yellow", hair=banded(combed("hair", "tail"), "rag_red"), sleeve_L="paint_yellow", sleeve_R="paint_yellow",
                                                                     cuff="leather_dark", leg_L="canvas_dark", leg_R="canvas_dark", shoe_L="leather", shoe_R="leather", belt="leather_dark"), dressed(scout)),
    "Survivor_Salas": (Body(1.7, .9, .19, .58, .82, .156, .94), look(skin="leather", hand="leather", mouth="leather_dark", hips="paint_teal", torso_low="petal_white", torso="petal_white", collar="paint_teal", hair=combed("hair", "bun"), sleeve_L="petal_white", sleeve_R="petal_white",
                                                                     leg_L="paint_teal", leg_R="paint_teal", shoe_L="rubber", shoe_R="rubber"), dressed(coat("petal_white", .5), doctor)),
    # The walkers: a lumberjack, a hiker, a farmer and a ranger.
    "Zombie_Walker": (Body(1.76, 1.0, .205, .66, .82, .158, 1.08), undead(hips="denim_dark", torso_low="plaid", torso="plaid", collar="plaid", hair=tufts(12, "hair_red"), brow="hair_red", sleeve_L="flesh", short_L="plaid", sleeve_R="plaid",
                                                                          leg_L="denim_dark", leg_R="denim_dark", torn_R=True, shoe_L="leather_dark", shoe_R=None, belt="leather"), dressed(strips("plaid"), veins(), moss(1, (1, -1)))),
    "Zombie_Walker_B": (Body(1.7, .94, .195, .64, .8, .156, 1.0), undead(skin="flesh_blue", hand="flesh_blue", hips="canvas", torso_low="paint_teal", torso="paint_teal", collar="paint_teal", hair=cap, sleeve_L="rag_grey", sleeve_R="flesh_blue",
                                                                         short_R="rag_grey", leg_L="canvas_dark", leg_R="canvas_dark", torn_L=True, shoe_L="leather", shoe_R="leather", gap=2, wink=False), dressed(strips("paint_teal", 7), broken_pack, veins(), hollow, moss(.5, (-1, 1)))),
    "Zombie_Walker_C": (Body(1.78, 1.08, .21, .66, .82, .158, 1.12, .035), undead(skin="flesh_pale", hand="flesh_pale", hips="overall", torso_low="plaid_green", torso="plaid_green", collar="plaid_green", hair=straw_hat, brow="hair_grey", sleeve_L="plaid_green",
                                                                                  sleeve_R="flesh_pale", short_R="plaid_green", leg_L="overall", leg_R="overall", torn_R=True, shoe_L=None, shoe_R="leather_dark", gap=0), dressed(overalls, veins(5), moss(.5))),
    "Zombie_Walker_D": (Body(1.72, .92, .19, .64, .82, .154, .98), undead(hips="canvas_dark", torso_low="uniform", torso="uniform", collar="uniform", hair=ranger_hat, sleeve_L="uniform", sleeve_R="uniform", cuff="rag_brown",
                                                                          leg_L="canvas_dark", leg_R="canvas_dark", shoe_L="leather_dark", shoe_R="leather_dark", belt="leather_dark", gap=2), dressed(ranger_kit, veins(), strips("uniform", 7), moss(1, (-1, 1)))),
    # The fast ones.
    "Zombie_Runner": (Body(1.72, .82, .182, .84, .88, .146, .86), undead(hips="rag_grey", torso_low="rag_red", torso="rag_red", collar="rag_red", hair=hood, sleeve_L="rag_red", sleeve_R="flesh", short_R="rag_red",
                                                                        leg_L="rag_grey", leg_R="rag_grey", torn_L=True, shoe_L="rubber", shoe_R="rubber", hem=.05, claw=.075, jaw=.42), dressed(strips("rag_red", 7), hollow, veins(5))),
    "Zombie_Runner_B": (Body(1.7, .8, .176, .82, .88, .148, .82), undead(skin="flesh_blue", hand="flesh_blue", hips="rubber", torso_low="scarf", torso="scarf", collar="flesh_blue", hair=ponytail, brow="hair_red", sleeve_L="flesh_blue", sleeve_R="flesh_blue",
                                                                          leg_L="rubber", leg_R="rubber", torn_R=True, shoe_L="paint", shoe_R=None, wink=False, claw=.075, jaw=.36), dressed(strips("scarf", 5), hollow, veins(5), moss(.5))),
    # The heavy ones.
    "Zombie_Brute": (Body(1.82, 1.5, .31, .78, .76, .158, 1.72, .1), undead(hips="rag_brown", torso_low="flesh", torso="rag_brown", collar="flesh_dark", hair=bald, sleeve_L="flesh", sleeve_R="flesh", leg_L="rag_brown", leg_R="rag_brown", torn_L=True,
                                                                            shoe_L="leather_dark", shoe_R="leather_dark", belt="leather_dark"), dressed(strips("rag_brown"), wrapped, veins(8), moss(1))),
    "Zombie_Brute_B": (Body(1.8, 1.44, .3, .78, .78, .154, 1.66, .07), undead(skin="flesh_pale", hand="flesh_pale", hips="denim_dark", torso_low="rag_grey", torso="rag_grey", collar="flesh_pale", hair=helmet, sleeve_L="flesh_pale", sleeve_R="flesh_pale",
                                                                              short_L="rag_grey", short_R="rag_grey", leg_L="denim_dark", leg_R="denim_dark", shoe_L="rubber", shoe_R="rubber", belt="leather", gap=0), dressed(overalls, pickaxe, veins(8), moss(.5))),
    # About to burst: a walker lost its raincoat's buttons and gained a garden of spores.
    "Zombie_Bloater": (Body(1.68, 1.28, .25, .62, .68, .152, 1.3, .12), undead(skin="flesh_pale", hand="flesh_dark", hips="rag_brown", torso_low="flesh_pale", torso="flesh_pale", collar="paint_yellow", hair=bald, eye="eye_green", sleeve_L="paint_yellow", sleeve_R="paint_yellow",
                                                                                leg_L="rag_brown", leg_R="rag_brown", torn_L=True, shoe_L="rubber", shoe_R="rubber", gap=3), dressed(spores, veins(7))),
    # With a tool in the hand: a scarecrow and a welder.
    "Zombie_Armed": (Body(1.86, .9, .21, .72, .9, .156, .95), undead(skin="canvas", hand="hay", hips="overall", torso_low="rag_brown", torso="rag_brown", collar="rag_brown", head=sack_head, sleeve_L="rag_brown", sleeve_R="rag_brown", cuff="rope",
                                                                     leg_L="overall", leg_R="overall", shoe_L="leather_dark", shoe_R="leather_dark", belt="rope", claw=.05, nail="hay"), dressed(overalls, strips("rag_brown", 12), tool(pitchfork))),
    "Zombie_Armed_B": (Body(1.84, 1.2, .25, .7, .84, .156, 1.32), undead(hips="canvas_dark", torso_low="rag_grey", torso="rag_grey", collar="flesh_dark", hair=welder, sleeve_L="flesh", sleeve_R="flesh", short_L="rag_grey", short_R="rag_grey",
                                                                        leg_L="canvas_dark", leg_R="canvas_dark", shoe_L="leather_dark", shoe_R="leather_dark", belt="leather"), dressed(strips("leather_dark", 7), veins(6), tool(great_axe))),
    # The voice of the horde.
    "Zombie_Screamer": (Body(1.98, .7, .175, .94, .98, .15, .74), undead(skin="flesh_pale", hand="flesh_pale", hips="bandage", torso_low="bandage", torso="bandage", collar="flesh_pale", hair=long_hair, brow="hair", sleeve_L="flesh_pale", sleeve_R="flesh_pale",
                                                                         short_L="bandage", short_R="bandage", leg_L="flesh_pale", leg_R="flesh_pale", shoe_L=None, shoe_R=None, claw=.09, jaw=.85, teeth=8), dressed(gown("bandage", .72), hollow, veins(7))),
    # It leaps from far away: a runner of races whose legs never stopped growing.
    "Zombie_Leaper": (Body(1.84, .84, .19, .74, 1.04, .148, .88), undead(skin="flesh_blue", hand="flesh_blue", hips="scarf", torso_low="scarf", torso="plaid_green", collar="flesh_blue", hair=headband, brow="hair", sleeve_L="flesh_blue", sleeve_R="flesh_blue",
                                                                         leg_L="flesh_blue", leg_R="flesh_blue", shoe_L="paint", shoe_R="paint", claw=.05, jaw=.5), dressed(strips("scarf", 9), springs, hollow, veins(6))),
    # It spits what the swamp left in its throat: a fisherman in a green raincoat.
    "Zombie_Spitter": (Body(1.72, 1.06, .21, .68, .78, .154, 1.0, .05), undead(skin="flesh_pale", hand="flesh_dark", hips="rubber", torso_low="paint_teal", torso="paint_teal", collar="moss", hair=long_hair, eye="eye_green", sleeve_L="paint_teal", sleeve_R="paint_teal",
                                                                               leg_L="rubber", leg_R="rubber", shoe_L="rubber", shoe_R="rubber", jaw=.95, teeth=7), dressed(throat, strips("moss", 10), veins(7), moss(1))),
    # Behind the door of a car.
    "Zombie_Shielded": (Body(1.86, 1.28, .26, .7, .84, .154, 1.38), undead(hips="canvas_dark", torso_low="rag_brown", torso="leather_dark", collar="rubber", hair=helmet, sleeve_L="rag_brown", sleeve_R="flesh", short_R="rag_brown", cuff="leather",
                                                                           leg_L="canvas_dark", leg_R="canvas_dark", shoe_L="leather_dark", shoe_R="leather_dark", belt="metal_dark", gap=1), dressed(car_door, strips("rag_brown", 7), veins(6))),
    # It comes under the ground.
    "Zombie_Burrower": (Body(1.62, 1.18, .25, .86, .66, .154, 1.34), undead(skin="flesh_dark", hand="bark_dark", hips="wood_dark", torso_low="wood_dark", torso="flesh_dark", collar="bark_dark", hair=bald, eye="lantern", sleeve_L="flesh_dark", sleeve_R="flesh_dark",
                                                                            leg_L="wood_dark", leg_R="wood_dark", torn_L=True, torn_R=True, shoe_L=None, shoe_R=None, jaw=.5), dressed(buried, strips("bark_dark", 9), veins(8), moss(1))),
    # Only its eyes, until some light reaches it.
    "Zombie_Shade": (Body(1.96, .72, .18, .92, .96, .148, .72), undead(skin="paint_burnt", hand="paint_burnt", hips="rubber", torso_low="rubber", torso="rubber", collar="rubber", hair=hood_of("rubber"), sleeve_L="rubber", sleeve_R="rubber",
                                                                       leg_L="rubber", leg_R="rubber", shoe_L=None, shoe_R=None, claw=.11, jaw=.4), dressed(gown("rubber", .95), gown("paint_burnt", .7), strips("rubber", 9))),
    # The guardian of the forest, every few hordes.
    "Zombie_Colossus": (Body(1.94, 1.66, .36, .92, .74, .15, 1.95, .1), undead(skin="bark_grey", hand="bark_dark", hips="bark_dark", torso_low="bark_dark", torso="bark_grey", collar="moss", hair=antlers, brow="bark_dark", eye="eye_green", socket="rubber", mouth="rubber", sinew="bark_dark",
                                                                               sleeve_L="bark_dark", sleeve_R="bark_dark", leg_L="bark_dark", leg_R="bark_dark", shoe_L=None, shoe_R=None, frown=26), dressed(ancient_body)),
}


# ---- Animation: rotations are given in the character's space (degrees), so +X always bends forward ---
def pose(rig, frame, turns, lift=0.0, forward=0.0):
    # Whoever stands on bent knees is nearer to the ground.
    if -.3 < lift < .1:
        lift -= rig.get("bent", 0)
    for bone in rig.pose.bones:
        bone.rotation_mode = "QUATERNION"
        # A fourth number is the size of the bone: feathers that open are longer than folded ones.
        x, y, z, *size = turns.get(bone.name, (0, 0, 0))
        if size:
            bone.scale = (size[0],) * 3
            bone.keyframe_insert("scale", frame=frame)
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
    """The roll and the fall, told bone by bone. The rest of what the survivor does is in moves.py."""
    ready = {"UpperArmL": (-6, -5, 0), "UpperArmR": (-14, 7, 0), "ForearmL": (-16, 0, 0), "ForearmR": (-34, 0, 0), "HandR": (-14, 0, 0), "ThighL": (-3, -2, 0), "ThighR": (3, 2, 0), "ShinL": (5, 0, 0), "ShinR": (4, 0, 0)}
    tuck = {"Spine": (46, 0, 0), "Neck": (18, 0, 0), "Head": (22, 0, 0), "UpperArmL": (-52, -8, 0), "UpperArmR": (-52, 8, 0), "ForearmL": (-74, 0, 0), "ForearmR": (-74, 0, 0),
            "ThighL": (-104, -4, 0), "ThighR": (-98, 4, 0), "ShinL": (118, 0, 0), "ShinR": (112, 0, 0)}
    leap = {"Spine": (30, 0, 0), "UpperArmL": (-96, -6, 0), "UpperArmR": (-92, 6, 0), "ForearmL": (-18, 0, 0), "ForearmR": (-18, 0, 0), "ThighL": (-28, 0, 0), "ThighR": (22, 0, 0), "ShinL": (52, 0, 0), "ShinR": (28, 0, 0)}
    roll = lambda x: merged(tuck, {"Hips": (x, 0, 0)})
    action(rig, "Dodge", [(0, ready, 0), (.08, merged(leap, {"Hips": (26, 0, 0)}), -.22), (.17, roll(105), -.5), (.26, roll(195), -.52), (.35, roll(285), -.5), (.43, merged(ready, {"Hips": (360, 0, 0), "Spine": (28, 0, 0), "ThighL": (-60, 0, 0), "ThighR": (-40, 0, 0), "ShinL": (88, 0, 0), "ShinR": (80, 0, 0)}), -.24), (.55, merged(ready, {"Hips": (360, 0, 0)}), 0)])
    knees = merged(ready, {"Spine": (26, 0, 0), "Head": (24, 0, 0), "ThighL": (-34, -5, 0), "ThighR": (-14, 5, 0), "ShinL": (112, 0, 0), "ShinR": (96, 0, 0)})
    down = {"Hips": (82, 0, 8), "Spine": (6, 0, 6), "Head": (-6, 0, 42), "UpperArmL": (-96, -34, 0), "UpperArmR": (-48, 34, 0), "ForearmL": (-32, 0, 0), "ForearmR": (-22, 0, 0), "ThighL": (-4, -8, 0), "ThighR": (-14, 8, 0),
            "ShinL": (10, 0, 0), "ShinR": (24, 0, 0), "FootL": (40, 0, 0), "FootR": (30, 0, 0)}
    low = rig.data.bones["Hips"].head_local.z
    action(rig, "Die", [(0, ready, 0), (.16, merged(ready, {"Spine": (-16, 0, 0), "Head": (-18, 0, 0)}), 0), (.55, knees, -low * .52), (.95, down, -low + .17, .25), (1.05, down, -low + .15, .25), (1.3, down, -low + .15, .25)])
    moves.survivor(rig)


def zombie_clips(rig, name):
    runner, armed, bloater, screamer = "Runner" in name, "Armed" in name, "Bloater" in name, "Screamer" in name
    boss = "Colossus" in name
    brute = "Brute" in name or boss
    walker = "Walker" in name
    leaper, spitter, shielded, burrower, shade = ("Leaper" in name, "Spitter" in name, "Shielded" in name, "Burrower" in name, "Shade" in name)
    slump = 34 if leaper else 20 if spitter else 9 if shielded else 40 if burrower else 14 if shade else 26 if runner else 12 if brute else 6 if bloater else 10 if armed else 30 if screamer else 27
    tilt = 6 if brute or armed else 24 if screamer else 17
    base = {"Spine": (slump, 0, 5), "Neck": (slump * .12, 0, 0), "Head": (-slump * .62, tilt, 0), "UpperArmL": (-46 if not brute else -16, -7 if not brute else -16, 0), "ForearmL": (-26, 0, 0),
            "UpperArmR": (-24 if not brute else -12, 9 if not brute else 17, 0), "ForearmR": (-34, 0, 0), "ThighL": (-12, -2, 0), "ThighR": (-4, 3, 0), "ShinL": (22, 0, 0), "ShinR": (14, 0, 0)}
    if armed:       # the tool over the shoulder
        base.update({"UpperArmR": (-34, 14, 0), "ForearmR": (-72, 0, 0), "HandR": (-16, 0, 0), "UpperArmL": (-14, -10, 0), "ForearmL": (-20, 0, 0)})
    if bloater:     # arms pushed apart by the body, leaning back against the weight
        base.update({"Spine": (-7, 0, 3), "Head": (6, tilt, 0), "UpperArmL": (-14, -38, 0), "UpperArmR": (-8, 40, 0), "ForearmL": (-30, 0, 0), "ForearmR": (-38, 0, 0), "ThighL": (-6, -9, 0), "ThighR": (-2, 9, 0)})
    if screamer:    # arms that hang almost to the knees
        base.update({"UpperArmL": (-38, -4, 0), "UpperArmR": (-32, 5, 0), "ForearmL": (-14, 0, 0), "ForearmR": (-8, 0, 0), "Head": (-14, tilt, 0)})
    rig["bent"] = .185 if leaper else .075 if burrower else 0
    if leaper:      # always about to jump: knees bent and arms behind
        base.update({"UpperArmL": (24, -12, 0), "UpperArmR": (30, 12, 0), "ForearmL": (-58, 0, 0), "ForearmR": (-52, 0, 0), "ThighL": (-46, -6, 0), "ThighR": (-40, 6, 0), "ShinL": (74, 0, 0), "ShinR": (68, 0, 0), "FootL": (-24, 0, 0), "FootR": (-24, 0, 0)})
    if spitter:
        base.update({"UpperArmL": (-22, -14, 0), "UpperArmR": (-18, 14, 0), "ForearmL": (-52, 0, 0), "ForearmR": (-60, 0, 0), "Head": (-26, 8, 0)})
    if shielded:    # the arm across the body, with the door ahead of everything
        base.update({"UpperArmL": (-40, 26, 0), "ForearmL": (-56, 0, 0), "UpperArmR": (6, 14, 0), "ForearmR": (-44, 0, 0), "Head": (-4, 0, 0)})
    if burrower:
        base.update({"UpperArmL": (-54, -16, 0), "UpperArmR": (-46, 18, 0), "ForearmL": (-36, 0, 0), "ForearmR": (-44, 0, 0), "ThighL": (-34, -8, 0), "ThighR": (-26, 8, 0), "ShinL": (48, 0, 0), "ShinR": (40, 0, 0)})
    if shade:
        base.update({"UpperArmL": (-30, -10, 0), "UpperArmR": (-26, 12, 0), "ForearmL": (-30, 0, 0), "ForearmR": (-36, 0, 0), "Head": (-6, 16, 0)})
    sway = {"Spine": (3, 5, -6), "Head": (4, -9, 8), "UpperArmL": (7, 0, 0), "UpperArmR": (-9, 0, 0)}
    # A shudder of the head, too quick to be alive.
    jerk = {"Head": (6, -tilt * 1.7, 16), "Neck": (0, 0, 8)}
    action(rig, "Idle", [(0, base, -.02), (1.1, merged(base, sway), -.03), (1.6, merged(base, sway, {"Head": (0, 3, 0)}), -.03), (1.68, merged(base, sway, jerk), -.03), (1.76, merged(base, sway), -.03), (1.84, merged(base, sway, jerk), -.03),
                         (2.2, merged(base, {"Head": (-5, 4, -10), "Hips": (0, -3, 0)}), -.02), (3.2, base, -.02)])
    upper = {k: v for k, v in base.items() if "Thigh" not in k and "Shin" not in k}
    if screamer or shade:    # it glides with short steps while the rest hardly moves
        action(rig, "Walk", gait(upper, 1.0, 15, 18, 4, 0, .008, 0, sway=2, floor=.015))
        action(rig, "Run", gait(upper, .7, 26, 34, 8, 0, .015, 4, sway=3, floor=.015))
    elif bloater:
        action(rig, "Walk", [(t, merged(turns, {"Hips": (0, 9 * math.sin(6.283 * t / 1.3), 0)}), *m) for t, turns, *m in gait(upper, 1.3, 15, 20, 6, 0, .035, 0, sway=9, floor=.015)])
        action(rig, "Run", gait(upper, .8, 26, 34, 10, 0, .04, 0, sway=9, floor=.015))
    else:
        limp = gait(upper, 1.5 if not brute else 1.8, 19, 26, 7, 0, .03, 0, sway=7, floor=.015)
        # The right leg drags behind, which makes the silhouette readable from far away.
        action(rig, "Walk", [(s, merged(t, {"ShinR": (12, 0, 0), "ThighR": (6, 3, 0), "Spine": (0, 4 * math.sin(6.283 * s / limp[-1][0]), 0)}), *m) for s, t, *m in limp])
        if not runner:
            action(rig, "Run", gait(merged(upper, {} if armed else {"UpperArmL": (-22, 0, 0), "UpperArmR": (-34, 0, 0)}), .62, 40, 74, 12, 0, .04, 6, floor=.02))
    tall = rig.data.bones["Hips"].head_local.z
    if runner:
        hunt(rig, tall)
    if walker:
        ground(rig, tall, base)
    strike(rig, base, brute, boss, armed)
    if shielded:
        behind_the_door(rig, base)
    if leaper or shielded:
        dizzy(rig, base)
    if leaper:
        spring(rig, tall, base)
    if spitter:
        spit(rig, base)
    if burrower:
        dive(rig, tall, base)
    buried = merged(base, {"Spine": (-30, 0, 0), "UpperArmL": (-128, 0, 0), "UpperArmR": (-150, 0, 0), "ForearmL": (6, 0, 0), "ForearmR": (10, 0, 0), "Head": (-20, 0, 0)})
    push = merged(base, {"Spine": (30, 0, 12), "UpperArmL": (-10, -26, 0), "UpperArmR": (-26, 26, 0), "ForearmL": (-30, 0, 0), "ForearmR": (-26, 0, 0), "Head": (-30, 0, 0)})
    kneel = merged(base, {"Spine": (22, 0, -8), "ThighL": (-86, 0, 0), "ShinL": (92, 0, 0), "ThighR": (8, 0, 0), "ShinR": (66, 0, 0), "UpperArmL": (-22, 0, 0)})
    action(rig, "Rise", [(0, buried, -tall * 2.35), (.35, merged(buried, {"Spine": (0, 6, 0)}), -tall * 1.7), (.7, push, -tall * 1.12), (1.0, merged(push, {"Spine": (6, 0, -18)}), -tall * .84), (1.35, kneel, -tall * .4), (1.8, base, -.02)])
    if boss or screamer:
        howl = merged(base, {"Spine": (-34, 0, 0), "Head": (-28, 0, 0), "UpperArmL": (10, -58, 0), "UpperArmR": (4, 58, 0), "ForearmL": (-40, 0, 0), "ForearmR": (-40, 0, 0)})
        if screamer:    # it bends, fills itself with air and throws the head back
            gather = merged(base, {"Spine": (26, 0, 0), "Head": (20, 0, 0), "UpperArmL": (-30, 14, 0), "UpperArmR": (-34, -14, 0), "ForearmL": (-76, 0, 0), "ForearmR": (-80, 0, 0)})
            shake = lambda y: merged(base, {"Spine": (-52, 0, 0), "Head": (-24, -tilt + y, 0), "UpperArmL": (34, -34, 0), "UpperArmR": (30, 34, 0)})
            action(rig, "Roar", [(0, base, -.02), (.5, gather, -.12), (1.3, merged(gather, {"Spine": (4, 0, 0)}), -.14), (1.42, shake(0), .02)] + [(1.5 + i * .09, shake(7 if i % 2 else -7), .02) for i in range(10)] + [(2.8, base, -.02)])
        else:
            action(rig, "Roar", [(0, base, -.02), (.4, howl, 0), (.7, merged(howl, {"Head": (0, 0, 12)}), 0), (1.0, merged(howl, {"Head": (0, 0, -12)}), 0), (1.3, howl, 0), (1.8, base, -.02)])
    if bloater:     # it stops, grabs its own belly and shakes harder and harder
        hold = merged(base, {"Spine": (-14, 0, 0), "Head": (-26, 0, 0), "UpperArmL": (-22, 34, 0), "UpperArmR": (-28, -36, 0), "ForearmL": (-46, 0, 0), "ForearmR": (-40, 0, 0), "ThighL": (-4, -5, 0), "ThighR": (0, 5, 0)})
        action(rig, "Swell", [(0, base, -.02), (.2, hold, 0)] + [(.2 + i * .07, merged(hold, {"Spine": (0, (2 + i * .6) * (1 if i % 2 else -1), 0), "Head": (0, 0, (3 + i) * (-1 if i % 2 else 1))}), .004 * i) for i in range(1, 15)])
    action(rig, "Hit", [(0, base, -.02), (.08, merged(base, {"Spine": (-26, 0, 18), "Head": (-20, 0, 14), "UpperArmL": (24, -14, 0), "UpperArmR": (20, 14, 0)}), -.02), (.36, base, -.02)])
    reel = merged(base, {"Spine": (-34, 0, 0), "Head": (-22, 0, 0), "ThighL": (-20, 0, 0), "ShinL": (24, 0, 0), "UpperArmL": (-30, -30, 0), "UpperArmR": (-34, 30, 0)})
    action(rig, "Die", [(0, base, -.02), (.18, reel, -.05), (.62, ON_ITS_BACK, -tall + .2, -.35), (.72, ON_ITS_BACK, -tall + .17, -.35), (1.1, ON_ITS_BACK, -tall + .17, -.35)])


ON_ITS_BACK = {"Hips": (-84, 0, -8), "Spine": (4, 0, -6), "Head": (10, 0, -34), "UpperArmL": (-22, -62, 0), "UpperArmR": (-34, 58, 0), "ForearmL": (-24, 0, 0), "ForearmR": (-40, 0, 0), "ThighL": (-18, -10, 0),
               "ThighR": (-4, 10, 0), "ShinL": (34, 0, 0), "ShinR": (10, 0, 0)}


def strike(rig, base, brute, boss, armed):
    if armed:       # one wide blow from over the head, slow enough to be seen
        back = merged(base, {"Spine": (-30, 0, -34), "UpperArmR": (-98, 6, 0), "ForearmR": (6, 0, 0), "HandR": (-14, 0, 0), "UpperArmL": (-72, 0, 0), "ForearmL": (-52, 0, 0), "Head": (-6, -6, 26), "ThighL": (-22, 0, 0), "ShinL": (18, 0, 0)})
        down = merged(base, {"Spine": (40, 0, 26), "UpperArmR": (-20, -18, 0), "ForearmR": (62, 0, 0), "HandR": (44, 0, 0), "UpperArmL": (12, -12, 0), "Head": (-22, 0, -20), "ThighL": (-26, 0, 0), "ShinL": (22, 0, 0)})
        action(rig, "Attack", [(0, base, -.02), (.34, back, .01), (.5, merged(back, {"Spine": (-4, 0, -4)}), .01), (.6, down, -.08), (.82, down, -.08), (1.2, base, -.02)])
        side = merged(base, {"Spine": (4, 0, -56), "UpperArmR": (-20, 52, 0), "ForearmR": (40, 0, 0), "HandR": (30, 0, 0), "UpperArmL": (-60, 0, 0), "ForearmL": (-40, 0, 0), "Head": (0, 0, 44)})
        across = merged(base, {"Spine": (18, 0, 52), "UpperArmR": (-36, -30, 0), "ForearmR": (58, 0, 0), "HandR": (30, 0, 0), "UpperArmL": (14, -20, 0), "Head": (-8, 0, -40)})
        action(rig, "Attack2", [(0, base, -.02), (.34, side, 0), (.5, merged(side, {"Spine": (0, 0, -6)}), 0), (.6, across, -.05), (.82, across, -.05), (1.2, base, -.02)])
        return
    raised = merged(base, {"Spine": (-20, 0, -14), "UpperArmL": (-84, 0, 0), "UpperArmR": (-108, 0, 0), "ForearmL": (-16, 0, 0), "ForearmR": (-22, 0, 0), "Head": (-10, 0, 0)})
    swipe = merged(base, {"Spine": (22, 0, 16), "UpperArmL": (-18, 12, 0), "UpperArmR": (-22, -14, 0), "ForearmL": (12, 0, 0), "ForearmR": (20, 0, 0), "Head": (6, 0, 0)})
    action(rig, "Attack", [(0, base, -.02), (.26, raised, 0), (.4, swipe, -.05), (.52, swipe, -.05), (.85, base, -.02)])
    if brute:       # both fists against the ground
        above = merged(base, {"Spine": (-30, 0, 0), "UpperArmL": (-150, 6, 0), "UpperArmR": (-154, -6, 0), "ForearmL": (-30, 0, 0), "ForearmR": (-26, 0, 0), "Head": (-14, 0, 0), "ThighL": (-10, 0, 0), "ShinL": (16, 0, 0)})
        slam = merged(base, {"Spine": (46, 0, 0), "UpperArmL": (-44, 10, 0), "UpperArmR": (-46, -10, 0), "ForearmL": (16, 0, 0), "ForearmR": (22, 0, 0), "Head": (-20, 0, 0), "ThighL": (-34, 0, 0), "ThighR": (-26, 0, 0), "ShinL": (52, 0, 0), "ShinR": (44, 0, 0)})
        action(rig, "Attack2", [(0, base, -.02), (.42 if boss else .3, above, .02), (.52 if boss else .4, slam, -.17), (.72, slam, -.17), (1.1, base, -.02)])
        return
    open_arms = merged(base, {"Spine": (-14, 0, 0), "UpperArmL": (-30, -52, 0), "UpperArmR": (-52, 50, 0), "ForearmL": (-10, 0, 0), "ForearmR": (-12, 0, 0), "Head": (-16, 0, 0)})
    grab = merged(base, {"Spine": (22, 0, 0), "UpperArmL": (-36, 20, 0), "UpperArmR": (-58, -20, 0), "ForearmL": (-24, 0, 0), "ForearmR": (-20, 0, 0), "Head": (12, 0, 0)})
    action(rig, "Attack2", [(0, base, -.02), (.26, open_arms, 0), (.4, grab, -.05), (.52, grab, -.05), (.85, base, -.02)])


def behind_the_door(rig, base):
    """The right hand goes around the door, and the door itself is the second blow."""
    cocked = merged(base, {"Spine": (-14, 0, -30), "UpperArmR": (-116, 20, 0), "ForearmR": (-30, 0, 0), "Head": (0, 0, 24)})
    over = merged(base, {"Spine": (26, 0, 26), "UpperArmR": (-66, -14, 0), "ForearmR": (22, 0, 0), "Head": (-14, 0, -18)})
    action(rig, "Attack", [(0, base, -.02), (.26, cocked, 0), (.4, over, -.05), (.52, over, -.05), (.85, base, -.02)])
    pulled = merged(base, {"Spine": (-10, 0, 24), "UpperArmL": (26, 0, 0), "ForearmL": (-16, 0, 0), "ThighL": (-10, 0, 0)})
    pushed = merged(base, {"Spine": (20, 0, -22), "UpperArmL": (-34, -8, 0), "ForearmL": (24, 0, 0), "ThighL": (-24, 0, 0), "ShinL": (20, 0, 0)})
    action(rig, "Attack2", [(0, base, -.02), (.26, pulled, 0), (.4, pushed, -.05, .1), (.52, pushed, -.05, .1), (.85, base, -.02)])


def dizzy(rig, base):
    """It does not know where it is: the moment to hit it."""
    lost = merged(base, {"Spine": (4, 0, 0), "Head": (18, 0, 0), "UpperArmL": (26, -10, 0), "UpperArmR": (22, 10, 0)})
    turn = lambda t: merged(lost, {"Spine": (8 * math.sin(t), 0, 14 * math.cos(t)), "Head": (12 * math.cos(t), 0, 22 * math.sin(t)), "Hips": (0, 5 * math.sin(t), 0)})
    action(rig, "Dizzy", [(i * .2, turn(i * math.pi / 3), -.05) for i in range(7)])


def spring(rig, tall, base):
    """Down almost to the ground, up like an arrow, and both feet first."""
    ready = merged(base, {"Spine": (18, 0, 0), "UpperArmL": (34, 0, 0), "UpperArmR": (30, 0, 0), "ThighL": (-56, 0, 0), "ThighR": (-60, 0, 0), "ShinL": (52, 0, 0), "ShinR": (56, 0, 0), "Head": (-16, 0, 0)})
    shot = merged(base, {"Spine": (-30, 0, 0), "UpperArmL": (-176, 0, 0), "UpperArmR": (-184, 0, 0), "ForearmL": (40, 0, 0), "ForearmR": (36, 0, 0), "ThighL": (44, 0, 0), "ThighR": (54, 0, 0), "ShinL": (-46, 0, 0), "ShinR": (-52, 0, 0)})
    above = merged(base, {"Spine": (6, 0, 0), "UpperArmL": (-120, -30, 0), "UpperArmR": (-126, 30, 0), "ForearmL": (10, 0, 0), "ForearmR": (6, 0, 0), "ThighL": (-50, 0, 0), "ThighR": (-40, 0, 0)})
    landed = merged(ready, {"Spine": (14, 0, 0), "UpperArmL": (-70, -20, 0), "UpperArmR": (-74, 20, 0)})
    low = -tall * .4
    action(rig, "Pounce", [(0, base, -.02), (.18, ready, low), (.62, merged(ready, {"Spine": (5, 0, 0), "Head": (-6, 0, 0)}), low - .05), (.72, shot, .04), (.92, above, .02), (1.18, merged(above, {"ThighL": (-18, 0, 0), "ThighR": (-26, 0, 0)}), .02), (1.28, landed, low), (1.5, landed, low), (1.8, base, -.02)])


def spit(rig, base):
    """It fills its throat with the head back, and throws the whole body forwards."""
    fill = merged(base, {"Spine": (-38, 0, 0), "Neck": (-10, 0, 0), "Head": (-22, 0, 0), "UpperArmL": (22, -22, 0), "UpperArmR": (20, 22, 0), "ThighL": (-6, 0, 0)})
    gulp = lambda x: merged(fill, {"Neck": (0, 0, x), "Head": (0, 0, -x)})
    out = merged(base, {"Spine": (30, 0, 0), "Neck": (10, 0, 0), "Head": (-24, 0, 0), "UpperArmL": (44, -16, 0), "UpperArmR": (42, 16, 0), "ThighL": (-18, 0, 0), "ShinL": (16, 0, 0)})
    action(rig, "Spit", [(0, base, -.02), (.3, fill, 0), (.42, gulp(7), 0), (.54, gulp(-7), 0), (.64, fill, 0), (.72, out, -.06), (.9, out, -.06), (1.25, base, -.02)])


def dive(rig, tall, base):
    """Out of the ground all at once with both hands up, and head first into it again."""
    under = merged(base, {"Spine": (-44, 0, 0), "Head": (-10, 0, 0), "UpperArmL": (-120, 0, 0), "UpperArmR": (-128, 0, 0), "ForearmL": (20, 0, 0), "ForearmR": (24, 0, 0), "ThighL": (34, 0, 0), "ThighR": (26, 0, 0), "ShinL": (-44, 0, 0), "ShinR": (-36, 0, 0)})
    out = merged(under, {"Spine": (-8, 0, 0), "UpperArmL": (20, -34, 0), "UpperArmR": (24, 34, 0)})
    claw = merged(base, {"Spine": (22, 0, 0), "UpperArmL": (-30, 16, 0), "UpperArmR": (-36, -16, 0), "Head": (-10, 0, 0)})
    action(rig, "Emerge", [(0, under, -tall * 2.4), (.16, out, .22), (.3, out, .16), (.42, claw, -.16), (.62, claw, -.16), (.95, base, -.02)])
    reach = merged(base, {"Spine": (34, 0, 0), "Head": (20, 0, 0), "UpperArmL": (-60, 20, 0), "UpperArmR": (-70, -20, 0), "ForearmL": (20, 0, 0), "ForearmR": (26, 0, 0)})
    head_first = merged(reach, {"Hips": (74, 0, 0), "UpperArmL": (-40, 0, 0), "UpperArmR": (-34, 0, 0), "ThighL": (30, 0, 0), "ThighR": (22, 0, 0), "ShinL": (-20, 0, 0)})
    action(rig, "Dive", [(0, base, -.02), (.22, merged(base, {"Spine": (-26, 0, 0), "UpperArmL": (-70, 0, 0), "UpperArmR": (-76, 0, 0)}), .05), (.4, reach, -tall * .45), (.62, head_first, -tall * 1.1), (.95, head_first, -tall * 2.4)])


def hunt(rig, tall):
    """On all fours: it gathers its legs under the body and throws both arms ahead."""
    crouch = {"Hips": (58, 0, 0), "Spine": (16, 0, 0), "Neck": (-26, 0, 0), "Head": (-44, 8, 0), "UpperArmL": (-86, -8, 0), "UpperArmR": (-78, 8, 0), "ForearmL": (-10, 0, 0), "ForearmR": (-16, 0, 0),
              "ThighL": (-118, -8, 0), "ThighR": (-104, 8, 0), "ShinL": (96, 0, 0), "ShinR": (92, 0, 0), "FootL": (-20, 0, 0), "FootR": (-20, 0, 0)}
    gathered = merged(crouch, {"Hips": (12, 0, 0), "Spine": (22, 0, 0), "UpperArmL": (34, 0, 0), "UpperArmR": (26, 0, 0), "ForearmL": (-30, 0, 0), "ForearmR": (-26, 0, 0), "ThighL": (-26, 0, 0), "ThighR": (-30, 0, 0), "Head": (-14, 0, 0)})
    stretched = {"Hips": (72, 0, 0), "Spine": (-6, 0, 0), "Neck": (-22, 0, 0), "Head": (-42, -6, 0), "UpperArmL": (-142, -6, 0), "UpperArmR": (-126, 6, 0), "ForearmL": (-8, 0, 0), "ForearmR": (-14, 0, 0),
                 "ThighL": (-26, -4, 0), "ThighR": (-10, 4, 0), "ShinL": (30, 0, 0), "ShinR": (24, 0, 0), "FootL": (30, 0, 0), "FootR": (36, 0, 0)}
    low = -tall * .42
    action(rig, "Run", [(0, gathered, low - .06, .05), (.13, merged(crouch, {"UpperArmL": (-24, 0, 0), "UpperArmR": (-18, 0, 0)}), low + .03, .02), (.24, stretched, low + .12, 0), (.36, merged(stretched, {"UpperArmL": (24, 0, 0), "UpperArmR": (30, 0, 0), "Hips": (6, 0, 0)}), low - .01, 0), (.48, gathered, low - .06, .05)])
    listen = merged(crouch, {"Head": (10, 26, 20)})
    action(rig, "Idle", [(0, crouch, low), (.8, merged(crouch, {"Spine": (5, 0, 0)}), low - .02), (1.3, listen, low), (1.38, merged(listen, {"Head": (0, -40, -30)}), low), (1.9, merged(listen, {"Head": (0, -44, -34)}), low), (2.0, crouch, low), (2.8, crouch, low)])
    spring = merged(stretched, {"Hips": (-34, 0, 0), "Head": (24, 0, 0), "Neck": (12, 0, 0), "UpperArmL": (18, -14, 0), "UpperArmR": (4, 14, 0)})
    # Crouched and still for a moment, and then through the air.
    action(rig, "Pounce", [(0, crouch, low), (.12, merged(gathered, {"Spine": (8, 0, 0)}), low - .12, -.12), (.32, merged(gathered, {"Spine": (10, 0, 0)}), low - .13, -.14), (.42, spring, low + .34, .1), (.66, spring, low + .3, .1), (.8, gathered, low - .04, .05), (.95, crouch, low)])


def ground(rig, tall, base):
    """What a walker does once it can no longer stand, and how it gets up when it was only pretending."""
    flat = {"Hips": (80, 0, 0), "Spine": (-13, 0, 0), "Neck": (-24, 0, 0), "Head": (-34, 8, 0), "ThighL": (4, -7, 0), "ThighR": (8, 6, 0), "ShinL": (6, 0, 0), "FootL": (46, 0, 0), "FootR": (46, 0, 0)}
    low = -tall + .15
    def pull(left, turn, lift=0.0):
        """One arm reaches as far as it can while the other finishes pulling."""
        near, far = {"x": (-62, 30), "f": -78}, {"x": (-158, 10), "f": -12}
        l, m = (far, near) if left else (near, far)
        return merged(flat, {"Hips": (0, turn * .5, turn * .7), "Spine": (0, 0, -turn), "Head": (0, 0, turn), "UpperArmL": (l["x"][0], -l["x"][1], 0), "ForearmL": (l["f"], 0, 0), "UpperArmR": (m["x"][0], m["x"][1], 0), "ForearmR": (m["f"], 0, 0),
                             "ThighL": (-14 if left else 0, 0, 0), "ShinL": (24 if left else 0, 0, 0)}), low + lift
    action(rig, "Crawl", [(0, *pull(True, 14)), (.3, *pull(True, 4, .02)), (.55, *pull(False, -14)), (.85, *pull(False, -4, .02)), (1.1, *pull(True, 14))])
    rest, _ = pull(True, 6)
    action(rig, "CrawlIdle", [(0, rest, low), (.9, merged(rest, {"Head": (0, 22, 10)}), low), (1.0, merged(rest, {"Head": (0, -18, -14)}), low), (2.0, rest, low)])
    rear = merged(rest, {"Spine": (-30, 0, 0), "Head": (-6, 0, 0), "UpperArmL": (-8, 0, 0), "UpperArmR": (-96, 0, 0), "ForearmR": (50, 0, 0)})
    bite = merged(rest, {"Spine": (12, 0, 0), "Head": (10, 0, 0), "UpperArmL": (-6, 14, 0), "UpperArmR": (-94, -20, 0), "ForearmR": (66, 0, 0)})
    action(rig, "CrawlAttack", [(0, rest, low), (.26, rear, low + .05), (.4, bite, low, .22), (.7, merged(bite, {"Spine": (0, 0, 8)}), low, .22), (1.0, rest, low)])
    action(rig, "CrawlHit", [(0, rest, low), (.08, merged(rest, {"Spine": (-22, 0, 16), "Head": (-10, 0, 20)}), low), (.36, rest, low)])
    limp = merged(flat, {"Spine": (13, 0, 6), "Neck": (24, 0, 0), "Head": (34, -8, 40), "UpperArmL": (-150, -28, 0), "UpperArmR": (-80, 44, 0), "ForearmL": (-14, 0, 0), "ForearmR": (-40, 0, 0)})
    action(rig, "CrawlDie", [(0, rest, low), (.18, rear, low + .04), (.5, limp, low - .02), (1.1, limp, low - .02)])
    # The fall that leaves it without a leg: forwards, on its hands.
    knees = merged(base, {"Spine": (24, 0, 0), "UpperArmL": (-40, 0, 0), "UpperArmR": (-56, 0, 0), "ThighL": (-30, 0, 0), "ShinL": (84, 0, 0)})
    action(rig, "LoseLeg", [(0, base, -.02), (.22, knees, -tall * .4), (.5, merged(limp, {"Head": (-20, 0, 0)}), low), (.9, limp, low), (1.3, rest, low)])
    back, down = ON_ITS_BACK, -tall + .17
    still = merged(back, {"Head": (0, 0, 10), "UpperArmL": (0, -10, 0)})
    # Dead, except for the fingers of a hand and one turn of the head.
    action(rig, "Lie", [(0, still, down, -.35), (2.6, still, down, -.35), (2.7, merged(still, {"ForearmL": (-26, 0, 0), "HandL": (-34, 0, 0)}), down, -.35), (2.85, still, down, -.35), (4.4, still, down, -.35), (4.5, merged(still, {"Head": (0, 0, 26)}), down, -.35), (4.62, still, down, -.35), (5.6, still, down, -.35)])
    # Upright all at once, without using the hands.
    board = merged(base, {"UpperArmL": (30, 0, 0), "UpperArmR": (10, 0, 0), "Spine": (-20, 0, 0), "Head": (10, 0, 0)})
    sit = merged(still, {"Spine": (58, 0, 6), "Head": (-24, 0, 24), "UpperArmL": (-30, 30, 0), "UpperArmR": (-30, -30, 0)})
    lean = lambda x: merged(board, {"Hips": (x, 0, 0), "ThighL": (-x * .3, 0, 0), "ThighR": (-x * .2, 0, 0)})
    action(rig, "GetUp", [(0, still, down, -.35), (.18, sit, down, -.35), (.42, sit, down, -.35), (.62, lean(-58), -tall * .5, -.3), (.84, lean(-22), -tall * .12, -.12), (1.1, base, -.02)])


def joints(body):
    """Where a body can come apart: joint, way out of it, bones that leave, bone that stays and thickness."""
    x, a, k = body.shoulders, body.arm_bulk, body.bulk
    knee = Vector((-.11 * k ** .5, -.012, body.leg * .5))
    return {
        "Head": (Vector((0, -.01, body.neck + .035)), Vector((0, 0, 1)), {"Head"}, "Neck", .052 * k ** .5),
        "ArmL": (Vector((x, 0, body.chest + .01)), Vector((.25, 0, -1)), {"UpperArmL", "ForearmL", "HandL"}, "Spine", .056 * a),
        "ArmR": (Vector((-x, 0, body.chest + .01)), Vector((-.25, 0, -1)), {"UpperArmR", "ForearmR", "HandR", "Grip"}, "Spine", .056 * a),
        "LegR": (knee, Vector((0, 0, -1)), {"ShinR", "FootR"}, "ThighR", .052 * k),
    }


def splinters(b, at, way, thick, on, rng, long=1.0):
    """What there is inside of them: old wood and dry roots. Never blood."""
    b.smooth = True
    b.blob(at, thick, ["bark_dark", "wood_end", "bark_dark"], rng, .16, 1, on)
    side = way.orthogonal().normalized()
    for i in range(4):
        t = i * 1.57 + rng.uniform(-.4, .4)
        out = way.normalized() + (side * math.cos(t) + way.normalized().cross(side) * math.sin(t)) * .55
        start = at + out * thick * .5
        b.loft([(start, thick * .3, thick * .3, on), (start + out * thick * long * rng.uniform(.75, 1.05), .003, .003, on)], "bark_dark", 4)
    b.smooth = False


def dressed_body(name, low=False):
    body, tiles, gear = CHARACTERS[name]
    rng = seeded(name)
    builder = Builder(low)
    flesh_out(builder, body, tiles, rng)
    gear(builder, body, rng)
    return body, builder, rng


def parts(name, material):
    """The same body in pieces: every head, arm and leg that can come off, each around its own centre."""
    body, whole, rng = dressed_body(name)
    whole.shade(0, lambda p: .7 + .3 * min(1, max(0, p.z) / (body.top * .6)))
    middle = {"Head": Vector((0, 0, .12)), "ArmL": Vector((.07, 0, -body.arm * .5)), "ArmR": Vector((-.07, 0, -body.arm * .5)), "LegR": Vector((0, 0, -body.leg * .24))}
    pieces = []
    for part, (at, way, bones, _, thick) in joints(body).items():
        piece = whole.cut(bones, at + middle[part])
        splinters(piece, -middle[part] + way * thick * .3, -way, thick * .95, None, rng, 1.3)
        pieces.append(piece.build("Parts_%s_%s" % (name, part), material))
    return pieces


# The one that bursts leaves nothing behind, the guardian is all one trunk and a shade is only smoke.
COMES_APART = [name for name in CHARACTERS if not name.startswith("Survivor") and name not in ("Zombie_Bloater", "Zombie_Colossus", "Zombie_Shade")]


def skin(name, material, rig, title, low=False):
    """What covers a skeleton. Several skins can share the same one: the simple version is for far away."""
    body, builder, rng = dressed_body(name, low)
    if name in COMES_APART:     # what is seen where a limb was; it hides inside of the body meanwhile
        for at, way, _, stays, thick in joints(body).values():
            splinters(builder, at + way.normalized() * thick * .1, way, thick * .82, {stays: 1}, rng, .55)
    builder.shade(0, lambda p: .7 + .3 * min(1, max(0, p.z) / (body.top * .6)))
    mesh = builder.build(title, material)
    mesh.parent = rig
    mesh.modifiers.new("Armature", "ARMATURE").object = rig
    return mesh


def make(name, material):
    rig = skeleton(name + "_Rig", CHARACTERS[name][0])
    mesh = skin(name, material, rig, name)
    if name == "Survivor":
        survivor_clips(rig)
    elif name.startswith("Survivor"):
        moves.villager(rig)
    else:
        zombie_clips(rig, name)
    return rig, mesh
