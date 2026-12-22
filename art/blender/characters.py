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
    # Torso: one closed loft from the crotch to the neck.
    b.loft([
        ((0, .005, h - .07), .12 * k, .1 * k, {"Hips": 1}),
        ((0, .005, h + .02), .165 * k, .125 * k, {"Hips": 1}),
        ((0, -body.belly * .5, mid), .155 * k + body.belly * .4, .115 * k + body.belly, {"Hips": .5, "Spine": .5}),
        ((0, -body.belly * .3, (mid + c) / 2), .185 * k, .13 * k + body.belly * .4, {"Spine": 1}),
        ((0, 0, c - .02), s * 1.02, .125 * k, {"Spine": 1}),
        ((0, .005, c + .06), s * .62, .095 * k, {"Spine": 1}),
        ((0, 0, n - .02), .07 * k ** .5, .068 * k ** .5, {"Spine": .4, "Neck": .6}),
    ], [look["hips"], look["hips"], look["torso_low"], look["torso"], look["torso"], look["collar"]], 10)
    b.loft([((0, 0, n - .05), .062 * k ** .5, .062 * k ** .5, {"Neck": 1}), ((0, -.012, n + .06), .06 * k ** .5, .062 * k ** .5, {"Neck": .5, "Head": .5})], look["skin"], 8, caps=False)
    if look.get("belt"):
        b.loft([((0, .003, h + .015), .172 * k, .132 * k, {"Hips": 1}), ((0, .003, h + .06), .17 * k, .13 * k, {"Hips": 1})], look["belt"], 10, caps=False)

    # Head: skull, jaw, nose, ears and eyes.
    r = body.head
    z = n + .035 + r
    on_head = {"Head": 1}
    b.loft([((0, -.012, z - r * .98), r * .42, r * .5, on_head), ((0, -.018, z - r * .62), r * .68, r * .76, on_head), ((0, -.012, z - r * .1), r * .86, r * .95, on_head),
            ((0, -.002, z + r * .42), r * .85, r * .96, on_head), ((0, .006, z + r * .84), r * .56, r * .64, on_head), ((0, .008, z + r), r * .16, r * .18, on_head)],
           look["skin"], 10)
    b.box((0, -r * 1.0, z - r * .16), (r * .2, r * .3, r * .36), look["skin"], (-12, 0, 0), .6, on_head)
    for x in (-1, 1):
        b.box((x * r * .87, .005, z - r * .08), (r * .12, r * .3, r * .4), look["skin"], weight=on_head)
        b.box((x * r * .36, -r * .93, z + r * .1), (r * .3, r * .1, r * (.22 if not look.get("glow") else .26)), look["eye"], weight=on_head)
        if not look.get("glow"):
            b.box((x * r * .34, -r * .975, z + r * .1), (r * .13, r * .06, r * .2), "rubber", weight=on_head)
        b.box((x * r * .37, -r * .95, z + r * .31), (r * .42, r * .12, r * .1), look["brow"], (0, -x * look.get("frown", 6), 0), weight=on_head)
    b.box((0, -r * .9, z - r * .54), (r * .52, r * .12, r * .1), look.get("mouth", "skin_shade"), weight=on_head)
    look["hair"](b, r, z, on_head, rng)

    for side, x in (("L", 1), ("R", -1)):
        shoulder = Vector((x * s, 0, c + .01))
        elbow = shoulder + Vector((x * .06, .01, -body.arm * .47))
        wrist = elbow + Vector((x * .025, -.03, -body.arm * .42))
        upper, fore, hand = "UpperArm" + side, "Forearm" + side, "Hand" + side
        sleeve = look["sleeve_" + side]
        b.loft([(shoulder + Vector((-x * .05, 0, .035)), .055 * a, .07 * a, {"Spine": .6, upper: .4}), (shoulder + Vector((x * .018, 0, -.012)), .074 * a, .08 * a, {upper: 1}),
                (shoulder.lerp(elbow, .55), .06 * a, .062 * a, {upper: 1}), (elbow, .052 * a, .054 * a, {upper: .5, fore: .5}),
                (elbow.lerp(wrist, .4), .051 * a, .053 * a, {fore: 1}), (wrist, .037 * a, .037 * a, {fore: .7, hand: .3})], sleeve, 8)
        if look.get("cuff"):
            b.loft([(elbow.lerp(wrist, .82), .046 * a, .046 * a, {fore: 1}), (elbow.lerp(wrist, .97), .046 * a, .046 * a, {fore: 1})], look["cuff"], 8)
        palm = wrist + Vector((x * .004, -.008, -.055))
        b.box(palm, (.042 * a, .078 * a, .09), look["hand"], weight={hand: 1})
        for f in range(3):
            b.box(palm + Vector((-x * .008, (-.027 + .027 * f) * a, -.07)), (.034 * a, .023 * a, .06), look["hand"], (0, x * look.get("curl", 14), 0), .8, {hand: 1})
        b.box(palm + Vector((-x * .01, -.05 * a, -.012)), (.03 * a, .026 * a, .06), look["hand"], (28, 0, 0), .8, {hand: 1})

        t = body.bulk ** .5
        hip = Vector((x * .1 * t, 0, h - .02))
        knee = Vector((x * .11 * t, -.012, body.leg * .5))
        ankle = Vector((x * .115 * t, .02, .09))
        thigh, shin, foot = "Thigh" + side, "Shin" + side, "Foot" + side
        trouser = look["leg_" + side]
        b.loft([(hip + Vector((0, 0, .03)), .092 * k, .1 * k, {"Hips": .6, thigh: .4}), (hip.lerp(knee, .3), .086 * k, .094 * k, {thigh: 1}), (hip.lerp(knee, .85), .064 * k, .068 * k, {thigh: .85, shin: .15}),
                (knee, .061 * k, .065 * k, {thigh: .5, shin: .5}), (knee.lerp(ankle, .3), .062 * k, .067 * k, {shin: 1}), (ankle + Vector((0, 0, .07)), .05 * k, .054 * k, {shin: 1})], trouser, 8)
        if look.get("knee"):
            b.box(knee + Vector((0, -.058 * k, .0)), (.085, .03, .11), look["knee"], weight={shin: .5, thigh: .5})
        shoe = look["shoe_" + side]
        if shoe:
            b.loft([(ankle + Vector((0, 0, .14)), .064 * k, .07 * k, {shin: 1}), (ankle + Vector((0, 0, .0)), .056 * k, .064 * k, {shin: .4, foot: .6})], shoe, 8)
            b.box(ankle + Vector((0, -.055, -.043)), (.105 * t, .27 * t, .085), shoe, taper=.86, weight={foot: 1})
            b.box(ankle + Vector((0, -.057, -.08)), (.112 * t, .285 * t, .022), "rubber", weight={foot: 1})
        else:
            b.box(ankle + Vector((0, -.05, -.05)), (.09 * t, .23 * t, .07), look["skin"], taper=.7, weight={foot: 1})


# ---- Looks ------------------------------------------------------------------------------------
def beanie(b, r, z, w, rng):
    b.loft([((0, .0, z + r * .2), r * .96, r * 1.05, w), ((0, .002, z + r * .42), r * .97, r * 1.06, w)], "canvas", 10, caps=False)
    b.loft([((0, .002, z + r * .4), r * .92, r * 1.02, w), ((0, .012, z + r * .82), r * .72, r * .8, w), ((0, .02, z + r * 1.12), r * .28, r * .32, w)], "beanie", 10)
    b.loft([((0, .05, z + r * .2), r * .8, r * .72, w), ((0, .045, z - r * .52), r * .66, r * .62, w)], "hair", 9)


def tufts(count, tile="hair"):
    def grow(b, r, z, w, rng):
        for _ in range(count):
            a = rng.uniform(.1, 1.0) * math.pi
            base = Vector((math.cos(a) * r * .7, math.sin(a) * r * .5 + .01, z + r * rng.uniform(.35, .8)))
            b.loft([(base, r * .24, r * .16, w), (base + Vector((math.cos(a) * r * .4, r * .4, -r * rng.uniform(.1, .7))), r * .04, r * .04, w)], tile, 4)
    return grow


def hood(b, r, z, w, rng):
    b.loft([((0, .03, z - r * .95), r * .95, r * .95, {"Neck": .5, "Head": .5}), ((0, .045, z - r * .2), r * 1.08, r * 1.0, w), ((0, .055, z + r * .5), r * 1.02, r * .96, w),
            ((0, .07, z + r * 1.05), r * .5, r * .52, w)], "rag_red", 9)
    # Opening of the hood: the face sits in front of it.
    b.loft([((0, -.035, z - r * .75), r * .3, r * .72, w), ((0, -.03, z + r * .55), r * .42, r * .74, w)], "flesh_dark", 8)


def bald(b, r, z, w, rng):
    b.box((r * .3, -r * .1, z + r * .9), (r * .5, r * .5, r * .12), "wound", (0, 22, 10), .6, w)


def survivor_gear(b, body, rng):
    on = {"Spine": 1}
    c, h = body.chest, body.hip
    # Backpack with bedroll, straps, scarf and the lantern that lights the player's way.
    b.box((0, .2, c - .2), (.3, .17, .38), "canvas", taper=.88, weight=on)
    b.box((0, .295, c - .26), (.21, .05, .18), "canvas_dark", taper=.9, weight=on)
    b.box((0, .215, c - .02), (.31, .19, .06), "canvas_dark", weight=on)
    b.tube((-.21, .2, c + .06), (.21, .2, c + .06), .068, .068, "beanie", 9, on, "paper")
    for x in (-.12, .12):
        b.box((x, .2, c + .055), (.03, .155, .155), "leather", weight=on)
        b.box((x, -.122, c - .12), (.042, .024, .3), "leather", (5, 0, 0), weight=on)
        b.box((x, .0, c + .05), (.042, .26, .024), "leather", (0, 0, 0), weight=on)
    b.loft([((0, -.004, c + .02), .118, .112, on), ((0, -.008, c + .075), .105, .1, on), ((0, -.006, c + .115), .088, .086, {"Spine": .5, "Neck": .5})], "scarf", 10)
    b.box((.055, -.128, c - .05), (.075, .028, .17), "scarf", (6, 8, 0), .8, on)
    hip = {"Hips": 1}
    b.box((.185, -.03, h - .05), (.075, .075, .13), "lantern", weight=hip)
    for z in (h + .02, h - .12):
        b.box((.185, -.03, z), (.09, .09, .022), "metal_dark", weight=hip)
    b.box((-.175, .01, h - .035), (.06, .13, .14), "leather_dark", weight=hip)


def torn(b, body, tile, rng):
    """Loose strips that break the straight hem of the clothes."""
    k = body.bulk
    for i in range(7):
        a = 2 * math.pi * i / 7
        x, y = math.cos(a) * .15 * k, math.sin(a) * .115 * k - body.belly * .4
        b.box((x, y, body.hip - .05), (.08 * k, .016, rng.uniform(.1, .2)), tile, (0, 0, math.degrees(a) + 90), .5, {"Hips": 1})


def look(**changes):
    base = dict(hips="denim", torso_low="jacket", torso="jacket", collar="jacket_dark", skin="skin", hand="skin", eye="eye", brow="hair", hair=beanie, sleeve_L="jacket", sleeve_R="jacket",
                leg_L="denim", leg_R="denim", shoe_L="leather_dark", shoe_R="leather_dark")
    base.update(changes)
    return base


ZOMBIE = dict(skin="flesh", hand="flesh_dark", eye="eye_glow", glow=True, brow="flesh_dark", mouth="wound", curl=26, frown=16)

CHARACTERS = {
    "Survivor": (Body(), look(belt="leather_dark", cuff="jacket_dark", knee="leather"), survivor_gear),
    "Zombie_Walker": (Body(1.74, .95, .19, .64), look(**ZOMBIE, hips="denim_dark", torso_low="rag_teal", torso="rag_teal", collar="rag_grey", hair=tufts(9), sleeve_L="flesh", sleeve_R="rag_teal",
                                                      leg_L="denim_dark", leg_R="rag_grey", shoe_L="leather_dark", shoe_R=None), lambda b, body, rng: torn(b, body, "rag_teal", rng)),
    "Zombie_Runner": (Body(1.72, .8, .175, .68, .9, .125, .82), look(**ZOMBIE, hips="rag_grey", torso_low="rag_red", torso="rag_red", collar="rag_red", hair=hood, sleeve_L="rag_red", sleeve_R="flesh",
                                                                     leg_L="rag_grey", leg_R="rag_grey", shoe_L="rubber", shoe_R="rubber"), lambda b, body, rng: torn(b, body, "rag_red", rng)),
    "Zombie_Brute": (Body(1.8, 1.42, .29, .76, .78, .14, 1.62, .09), look(**ZOMBIE, hips="rag_brown", torso_low="flesh", torso="rag_brown", collar="flesh_dark", hair=bald, sleeve_L="flesh",
                                                                           sleeve_R="flesh", leg_L="rag_brown", leg_R="rag_brown", shoe_L="leather_dark", shoe_R="leather_dark", belt="leather_dark"),
                     lambda b, body, rng: torn(b, body, "rag_brown", rng)),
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


def zombie_clips(rig, runner=False, brute=False):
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
    mesh = builder.build(name, material)
    mesh.parent = rig
    mesh.modifiers.new("Armature", "ARMATURE").object = rig
    if name == "Survivor":
        survivor_clips(rig)
    else:
        zombie_clips(rig, name.endswith("Runner"), name.endswith("Brute"))
    return rig, mesh
