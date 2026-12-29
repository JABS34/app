"""
How the survivor moves. A pose says where the hands and the boots are, and the limbs follow: two fists
stay on a handle during the whole blow, and a boot on the ground goes back at the speed of the ground.

Everything is told from the character: places are (right, front, up) in metres and turns are (forward,
to the right, turned to the right) in degrees. Hands and handles are measured from the middle of the
shoulders and turn with the chest. Boots are measured from where they stand.
"""
import math

import bpy
from mathutils import Matrix, Vector

FPS = 30
SIDES = {"R": 1, "L": -1}
# Metres per second at which each step was drawn, and seconds from the start of a blow until it lands.
# The game repeats both numbers: CharacterModelView and ItemCatalog.
PACE = {"Walk": 1.6, "Jog": 4.4, "Run": 6.9}
JOINTS = {"elbowR": (.55, -.35, -.75), "elbowL": (-.55, -.35, -.75), "kneeR": (.16, 1, .1), "kneeL": (-.16, 1, .1)}      # where they point unless a pose says otherwise
CONTACT = {"Fist": .12, "Knife": .12, "Bat": .17, "Axe": .21, "Hammer": .28, "Bow": .16, "Work": .2, "Charge": .28, "Spin": .17}


# ---- Small tools ------------------------------------------------------------------------------
def way(v):
    return Vector((-v[0], -v[1], v[2]))


def turned(t):
    lean, side, turn = t
    return (Matrix.Rotation(math.radians(-turn), 3, "Z") @ Matrix.Rotation(math.radians(-side), 3, "Y") @ Matrix.Rotation(math.radians(lean), 3, "X"))


def frame_of(first, second):
    """Axes that follow `first` exactly and `second` as much as they can."""
    a = first.normalized()
    b = second - a * second.dot(a)
    if b.length < 1e-5:
        b = a.orthogonal()
    b.normalize()
    return Matrix((a, b, a.cross(b))).transposed()


def bend(start, end, a, b, pole):
    """Two bones from `start` towards `end` with the joint on the side of `pole`: joint, reached end and axis."""
    line = end - start
    reach = min(max(line.length, abs(a - b) + .002), (a + b) * .9985)
    u = line.normalized()
    q = pole - u * pole.dot(u)
    q = q.normalized() if q.length > 1e-4 else u.orthogonal().normalized()
    c = min(1, max(-1, (a * a + reach * reach - b * b) / (2 * a * reach)))
    return start + u * (a * c) + q * (a * math.sqrt(1 - c * c)), start + u * reach, q.cross(u)


def curve(times, values, hard):
    """
    Smooth way through some values that never goes beyond them. In a `hard` key the movement arrives
    at full speed and stops dead, as an axe in a trunk.
    """
    n = len(times)
    slope = [(values[i + 1] - values[i]) / (times[i + 1] - times[i]) for i in range(n - 1)]
    into, out = [0.0] * n, [0.0] * n
    for i in range(1, n - 1):
        if hard[i]:
            into[i] = slope[i - 1] * 1.7
        elif slope[i - 1] * slope[i] > 0:
            into[i] = out[i] = 2 * slope[i - 1] * slope[i] / (slope[i - 1] + slope[i])

    def at(t):
        if t <= times[0]:
            return values[0]
        for i in range(n - 1):
            if t <= times[i + 1]:
                h = times[i + 1] - times[i]
                x = (t - times[i]) / h
                return ((2 * x ** 3 - 3 * x * x + 1) * values[i] + (x ** 3 - 2 * x * x + x) * h * out[i]
                        + (3 * x * x - 2 * x ** 3) * values[i + 1] + (x ** 3 - x * x) * h * into[i + 1])
        return values[-1]
    return at


# ---- The body ---------------------------------------------------------------------------------
class Puppet:
    """Finds the turn of every bone of a skeleton for a pose told with hands and boots."""

    def __init__(self, rig):
        self.rig = rig
        self.at = {b.name: b.head_local.copy() for b in rig.data.bones}
        self.handle = {s: (rig.data.bones[g].tail_local - rig.data.bones[g].head_local).normalized() for s, g in (("R", "Grip"), ("L", "GripL"))}
        self.palm = {"R": self.at["Grip"], "L": self.at["GripL"]}
        self.fingers = {s: (rig.data.bones["Hand" + s].tail_local - rig.data.bones["Hand" + s].head_local).normalized() for s in SIDES}
        self.middle = Vector((0, 0, self.at["UpperArmR"].z))
        self.slip = 0.0         # The most that the second hand has been away from its place in the handle.

    def limb(self, names, start, end, pole, rest_axis):
        at = self.at
        a, b = (at[names[1]] - at[names[0]]).length, (at[names[2]] - at[names[1]]).length
        joint, reached, axis = bend(start, end, a, b, pole)
        turns = []
        for first, second, low, high in ((names[0], names[1], start, joint), (names[1], names[2], joint, reached)):
            turns.append(frame_of(high - low, axis) @ frame_of(at[second] - at[first], rest_axis).transposed())
        return turns, reached

    def arm(self, side, chest, place, p, grip=None):
        at = self.at
        names = ("UpperArm" + side, "Forearm" + side, "Hand" + side)
        spot = lambda v: place + chest @ (self.middle + way(v) - at["Spine"])
        shoulder = place + chest @ (at[names[0]] - at["Spine"])
        palm, handle = grip or (spot(p["palm" + side]), chest @ way(p["aim" + side]) if "aim" + side in p else None)
        pole = chest @ way(p.get("elbow" + side, JOINTS["elbow" + side]))
        out = self.palm[side] - at[names[2]]
        if handle is not None:
            edge = chest @ way(p["edge" + side]) if "edge" + side in p and grip is None else palm - shoulder
            hand = frame_of(handle, edge) @ frame_of(self.handle[side], self.fingers[side]).transposed()
            turns, reached = self.limb(names, shoulder, palm - hand @ out, pole, Vector((-1, 0, 0)))
        else:       # an empty hand goes on straight from the forearm
            hand = chest
            for _ in range(5):
                turns, reached = self.limb(names, shoulder, palm - hand @ out, pole, Vector((-1, 0, 0)))
                hand = turns[1]
        if grip:
            self.slip = max(self.slip, (palm - reached - hand @ out).length)
        return dict(zip(names, (*turns, hand))), reached + hand @ out, hand

    def leg(self, side, hips, origin, p):
        at = self.at
        names = ("Thigh" + side, "Shin" + side, "Foot" + side)
        right, front, up, toe, turn = p["foot" + side]
        foot = turned((-toe, 0, turn))
        rest = at[names[2]]
        # A boot rolls over the ball when the heel goes up, and over the heel when the toes do.
        pivot = rest + (Vector((0, -.13, -.07)) if toe < 0 else Vector((0, .04, -.08)))
        ankle = pivot + foot @ (rest - pivot) + way((right, front, up))
        joint = origin + hips @ (at[names[0]] - at["Hips"])
        pole = turned((0, 0, (turn + p["hips"][2]) * .5)) @ way(p.get("knee" + side, JOINTS["knee" + side]))
        turns, _ = self.limb(names, joint, ankle, pole, Vector((1, 0, 0)))
        return dict(zip(names, (*turns, foot)))

    def solve(self, p):
        at = self.at
        hips = turned(p["hips"])
        origin = at["Hips"] + way(p["at"])
        chest = hips @ turned(p["chest"])
        place = origin + hips @ (at["Spine"] - at["Hips"])
        head = turned(p["head"])
        neck = chest.to_quaternion().slerp(head.to_quaternion(), .45).to_matrix()
        turns = {"Hips": hips, "Spine": chest, "Neck": neck, "Head": head}
        right, palm, hand = self.arm("R", chest, place, p)
        turns.update(right)
        grip = None
        if "haft" in p:     # the left hand on the same handle, some way down from the right one
            handle = hand @ self.handle["R"]
            grip = (palm + handle * p["haft"][0], handle)
        turns.update(self.arm("L", chest, place, p, grip)[0])
        for side in SIDES:
            turns.update(self.leg(side, hips, origin, p))
        return turns, way(p["at"])

    def key(self, frame, turns, move, previous):
        for bone in self.rig.pose.bones:
            bone.rotation_mode = "QUATERNION"
            rest = bone.bone.matrix_local.to_3x3()
            parent = turns.get(bone.parent.name) if bone.parent else None
            here = turns.get(bone.name, parent)
            local = parent.transposed() @ here if parent is not None else here
            turn = (rest.inverted() @ local @ rest).to_quaternion()
            if bone.name in previous and previous[bone.name].dot(turn) < 0:
                turn.negate()
            previous[bone.name] = turn
            bone.rotation_quaternion = turn
            bone.keyframe_insert("rotation_quaternion", frame=frame)
            if bone.name == "Hips":
                bone.location = rest.inverted() @ move
                bone.keyframe_insert("location", frame=frame)

    def record(self, name, seconds, pose_at):
        clip = bpy.data.actions.new(name)
        clip.use_fake_user = True
        self.rig.animation_data_create()
        self.rig.animation_data.action = clip
        self.slip = 0.0
        last, previous = round(seconds * FPS), {}
        for i in range(last + 1):
            self.key(1 + i, *self.solve(pose_at(seconds * i / last)), previous)
        clip.use_frame_range = True
        clip.frame_start, clip.frame_end = 1, 1 + last
        if self.slip > .03:
            print("   %s: the left hand leaves the handle by %.0f cm" % (name, self.slip * 100))
        return clip

    def play(self, name, keys):
        """`keys` is a list of (seconds, pose) or (seconds, pose, True) where the movement stops dead."""
        times, hard = [k[0] for k in keys], [len(k) > 2 for k in keys]
        ways = {}
        for channel in set().union(*(k[1] for k in keys)):
            values = [k[1].get(channel, JOINTS.get(channel)) for k in keys]
            if None in values:
                raise ValueError("%s: %s is missing in a key" % (name, channel))
            ways[channel] = [curve(times, column, hard) for column in zip(*values)]
        return self.record(name, times[-1], lambda t: {channel: tuple(c(t) for c in columns) for channel, columns in ways.items()})


def but(pose, **changes):
    """The same pose with some changes. None takes a channel away."""
    result = dict(pose, **changes)
    return {k: v for k, v in result.items() if v is not None}


# ---- Standing -----------------------------------------------------------------------------------
STAND = dict(at=(0, 0, -.012), hips=(0, 0, 0), chest=(2, 0, 0), head=(0, 0, 0), footR=(.03, -.05, 0, 0, 12), footL=(-.03, .05, 0, 0, -9),
             palmR=(.285, .05, -.53), aimR=(-.12, .9, .3), palmL=(-.285, .05, -.54), aimL=(.12, .9, .3))
# Tools that need two hands travel on the shoulder, the bow in the left hand.
SHOULDERED = but(STAND, palmR=(.235, .2, -.2), aimR=(.17, -.42, .87), edgeR=(.25, .8, .4), elbowR=(.5, .1, -.9), palmL=(-.27, .1, -.5))
ARCHER = but(STAND, palmL=(-.29, .16, -.42), aimL=(.22, .55, .8), palmR=(.28, .02, -.52))
# Ready for a blow: low, sideways and with the weapon in front.
CROUCH = dict(at=(0, -.02, -.085), hips=(0, 0, 14), chest=(13, 0, 12), head=(2, 0, 4), footR=(.1, -.2, 0, 0, 34), footL=(-.05, .2, 0, 0, -4))
FISTS = but(STAND, **CROUCH, palmR=(.13, .25, -.14), aimR=(-.9, .25, .3), palmL=(-.13, .37, -.05), aimL=(.9, .2, .3), elbowR=(.5, 0, -.9), elbowL=(-.5, 0, -.9))
BLADE = but(FISTS, palmR=(.2, .3, -.26), aimR=(-.12, .85, .5), palmL=(-.15, .3, -.16))
TWO_HANDS = but(STAND, **CROUCH, palmR=(.16, .3, -.27), aimR=(.12, .5, .86), edgeR=(-.1, .85, -.5), haft=(-.115,), elbowR=(.7, -.1, -.7), elbowL=(-.7, -.1, -.7), aimL=None, palmL=None)
BOW = but(STAND, at=(0, -.02, -.07), hips=(0, 0, 30), chest=(5, 0, 24), head=(2, 0, 2), footR=(.09, -.21, 0, 0, 55), footL=(-.03, .2, 0, 0, 6),
          palmL=(-.4, .38, -.24), aimL=(.2, .25, .95), elbowL=(-.6, 0, -.8), palmR=(.1, .25, -.26), aimR=(-.9, .3, .1), elbowR=(.7, -.2, -.5))


def breathing(puppet):
    def breathe(name, pose, seconds, gaze=5, depth=1.0):
        """A chest that fills, weight that goes from one leg to the other and eyes that do not rest."""
        def at(t):
            a = 2 * math.pi * t / seconds
            air, sway, look = math.sin(2 * a), math.sin(a), math.sin(a) + .45 * math.sin(2 * a + .8)
            p = dict(pose)
            p["at"] = (pose["at"][0] + .014 * sway, pose["at"][1], pose["at"][2] - .005 * depth * (1 - air))
            p["hips"] = (pose["hips"][0], pose["hips"][1] - 1.6 * sway, pose["hips"][2])
            p["chest"] = (pose["chest"][0] - 1.5 * depth * air, pose["chest"][1] + 2.2 * sway, pose["chest"][2])
            p["head"] = (pose["head"][0] + .8 * air, pose["head"][1], pose["head"][2] + gaze * look)
            for channel in ("palmR", "palmL"):
                if channel in pose:
                    r, f, u = pose[channel]
                    p[channel] = (r * (1 + .025 * depth * air), f + .006 * sway, u + .012 * depth * air)
            return p
        puppet.record(name, seconds, at)
    return breathe


def standing(puppet):
    breathe = breathing(puppet)
    breathe("Idle", STAND, 3.6)
    breathe("Idle_Heavy", SHOULDERED, 3.6)
    breathe("Idle_Bow", ARCHER, 3.6)
    breathe("Guard", FISTS, 1.8, 3, 1.5)
    breathe("Guard_Knife", BLADE, 1.8, 3, 1.5)
    breathe("Guard_Heavy", TWO_HANDS, 1.8, 3, 1.5)
    breathe("Guard_Bow", BOW, 1.8, 3, 1.5)
    # Without strength: bent, with the left hand on the knee.
    breathe("Tired", but(STAND, at=(0, -.07, -.075), hips=(17, 0, 0), chest=(24, 0, 4), head=(16, 0, 0), footR=(.09, -.05, 0, 0, 14), footL=(-.09, .06, 0, 0, -12),
                         palmL=(-.17, .32, -.5), aimL=(.9, .3, 0), palmR=(.3, .2, -.5), aimR=(-.1, .95, .1)), 1.5, 2, 3.2)


# ---- Steps --------------------------------------------------------------------------------------
def boot(phase, travel, duty, lift, strike, push):
    """Where a boot is in a moment of the cycle: front, up and how much its toes point up."""
    wave = lambda x: x * x * (3 - 2 * x)
    if phase < duty:
        s = phase / duty
        toe = strike * (1 - wave(min(1, s / .22))) - push * wave(max(0, (s - .55) / .45))
        return travel * (.5 - s), 0, toe
    s = (phase - duty) / (1 - duty)
    toe = -push * (1 - wave(min(1, s / .55))) + strike * wave(max(0, (s - .5) / .5))
    # It leaves with the speed of the ground, hurries and slows down again before it lands.
    k = (1 - duty) / duty
    front = -.5 - k * s + (3 + 3 * k) * s * s - (2 + 2 * k) * s ** 3
    return travel * front, lift * math.sin(math.pi * s ** .85), toe


def stepping(puppet, name, pace, seconds, duty, lift, strike, push, bob, low, lean, twist, tilt, sway, wide, hands):
    travel = pace * seconds * duty

    def at(t):
        phase = t / seconds
        a = 2 * math.pi * phase
        legs = {}
        for side, shift in (("L", 0), ("R", .5)):
            front, up, toe = boot((phase + shift) % 1, travel, duty, lift, strike, push)
            legs["foot" + side] = (SIDES[side] * wide, front, up, toe, SIDES[side] * 5)
        rest = 2 * math.pi * duty * .5      # the middle of the time in which the left boot carries the weight
        sunk = .5 + .5 * math.cos(2 * (a - (rest if name.startswith(("Jog", "Run")) else .3)))
        p = dict(legs)
        p["at"] = (-sway * math.cos(a - rest), .01, -low - bob * sunk)
        p["hips"] = (lean * .3, tilt * math.cos(a - rest), twist * math.cos(a))
        p["chest"] = (lean * .7 + 1.5 * math.cos(2 * (a - rest)), -tilt * 1.4 * math.cos(a - rest), -twist * 2.1 * math.cos(a))
        p["head"] = (lean * .25, 0, -twist * .25 * math.cos(a))
        p.update(hands(a))
        return p
    puppet.record(name, seconds, at)


def swinging(side, out, back, front, low, high, inwards, knife=False):
    """An arm that goes forward with the leg of the other side. The elbow bends more in front."""
    sign = SIDES[side]

    def at(a):
        x = math.cos(a) * sign
        s = .5 + .5 * x
        up = low + (high - low) * s ** 1.6
        return {"palm" + side: (sign * (out - inwards * s), back + (front - back) * s, up), "elbow" + side: (sign * .5, -.8, -.45),
                "aim" + side: (-sign * (.15 + .35 * s), .75, .15 + .85 * s) if not knife else (-sign * .1, .95, .2 + .35 * s)}
    return at


def together(*parts):
    return lambda a: {k: v for part in parts for k, v in part(a).items()}


def shouldered(bounce):
    return lambda a: {"palmR": (.235, .205, -.2 + bounce * math.cos(2 * a)), "aimR": (.17 + .03 * math.cos(a), -.42, .87), "edgeR": (.25, .8, .4), "elbowR": (.5, .1, -.9)}


def carried(bounce, swing, up=0.0):
    """The bow in the left hand, almost still beside the body."""
    return lambda a: {"palmL": (-.3, .12 - swing * math.cos(a), -.43 + up + bounce * math.cos(2 * a)), "aimL": (.2, .6, .75), "elbowL": (-.5, -.7, -.5)}


def across(bounce, swing):
    """A heavy tool held with both hands in front of the chest, as in a charge."""
    return lambda a: {"palmR": (.14 + swing * math.cos(a), .27, -.3 + bounce * math.cos(2 * a)), "aimR": (.45, .34, .82), "edgeR": (.1, .8, -.45), "haft": (-.115,),
                      "elbowR": (.7, -.4, -.5), "elbowL": (-.8, -.3, -.4)}


def walking():
    walk = dict(pace=PACE["Walk"], seconds=.8, duty=.6, lift=.085, strike=20, push=46, bob=.03, low=.022, lean=4, twist=6, tilt=3.4, sway=.022, wide=-.02)
    jog = dict(pace=PACE["Jog"], seconds=.56, duty=.36, lift=.24, strike=9, push=56, bob=.062, low=.035, lean=13, twist=9, tilt=4, sway=.018, wide=-.045)
    run = dict(pace=PACE["Run"], seconds=.44, duty=.29, lift=.36, strike=3, push=62, bob=.07, low=.05, lean=23, twist=12, tilt=5, sway=.014, wide=-.06)
    arm = {
        "Walk": lambda side, knife=False: swinging(side, .285, -.17, .24, -.545, -.47, .06, knife),
        "Jog": lambda side, knife=False: swinging(side, .28, -.13, .31, -.4, -.16, .13, knife),
        "Run": lambda side, knife=False: swinging(side, .27, -.2, .37, -.36, -.03, .16, knife),
    }
    return (("Walk", walk), ("Jog", jog), ("Run", run)), arm


def steps(puppet):
    ways, arm = walking()
    for name, numbers in ways:
        free = arm[name]
        stepping(puppet, name, hands=together(free("L"), free("R", True)), **numbers)
        heavy = together(free("L"), shouldered(.012 if name == "Walk" else .022)) if name != "Run" else across(.02, .035)
        stepping(puppet, name + "_Heavy", hands=heavy, **numbers)
        stepping(puppet, name + "_Bow", hands=together(carried(.01, .03 if name == "Walk" else .06, 0 if name == "Walk" else .1), free("R")), **numbers)
    # Somebody holds an ankle: the right leg pulls while the arms look for balance.
    def struggle(t):
        a = 2 * math.pi * t / .7
        pull = .5 + .5 * math.sin(a)
        return but(STAND, at=(-.05, .05 * pull, -.06), hips=(6, -4, -8), chest=(12 + 8 * pull, 6, 10 * math.sin(a)), head=(24, 0, 24), footR=(.06, -.16 + .07 * pull, .05 + .09 * pull, -14 - 22 * pull, 14), footL=(-.05, .12, 0, 0, -8),
                   palmR=(.42, .12 + .1 * pull, -.2 - .08 * pull), palmL=(-.44, .1, -.12 + .1 * pull))
    puppet.record("Struggle", .7, struggle)


# ---- Blows ----------------------------------------------------------------------------------------
# A long step with the right boot, or with the left one, that carries the weight of a blow.
STEP_R = dict(footR=(.04, .26, 0, 0, 6), footL=(-.06, -.2, 0, -26, -16))
STEP_L = dict(footL=(-.05, .3, 0, 0, -4), footR=(.09, -.26, 0, -24, 30))


def fists(puppet):
    hit = CONTACT["Fist"]
    puppet.play("Fist_1", [
        (0, FISTS),
        (.05, but(FISTS, chest=(12, 0, -6), palmL=(-.17, .2, -.08))),
        (hit, but(FISTS, at=(0, .06, -.1), hips=(3, 0, 30), chest=(14, -4, 34), head=(2, 0, 6), palmL=(-.18, .68, .0), aimL=(.95, .1, .0), palmR=(.16, .2, -.06), footL=(-.05, .3, 0, 0, -4))),
        (.2, but(FISTS, at=(0, .05, -.1), hips=(3, 0, 26), chest=(14, -3, 28), palmL=(-.17, .58, -.02), aimL=(.95, .1, .05))),
        (.42, FISTS)])
    puppet.play("Fist_2", [
        (0, but(FISTS, chest=(13, 0, 20))),
        (.05, but(FISTS, hips=(0, 0, 24), chest=(12, 0, 30), palmR=(.24, .1, -.12), palmL=(-.12, .34, -.02))),
        (hit, but(FISTS, at=(0, .08, -.11), hips=(4, 0, -20), chest=(17, 5, -36), head=(3, 0, -4), palmR=(.16, .69, .02), aimR=(-.95, .1, 0), palmL=(-.17, .16, -.06), footR=(.09, -.17, 0, -38, 6), footL=(-.05, .24, 0, 0, -6))),
        (.2, but(FISTS, at=(0, .07, -.11), hips=(4, 0, -18), chest=(17, 4, -32), palmR=(.14, .6, .0), aimR=(-.95, .1, .05), palmL=(-.17, .18, -.07), footR=(.09, -.17, 0, -36, 8), footL=(-.05, .24, 0, 0, -6))),
        (.44, FISTS)])
    # The heavy one comes from below, with the legs.
    puppet.play("Fist_3", [
        (0, FISTS),
        (.055, but(FISTS, at=(0, -.04, -.2), hips=(8, 0, 30), chest=(22, 8, 34), palmR=(.3, -.02, -.45), aimR=(-.7, .3, .4), palmL=(-.15, .33, -.02))),
        (hit, but(FISTS, at=(0, .12, -.03), hips=(-2, 0, -22), chest=(2, -8, -34), head=(-6, 0, -4), palmR=(.03, .5, .12), aimR=(-.95, .0, .3), palmL=(-.24, .06, -.2), footR=(.07, -.08, 0, -44, 2), footL=(-.05, .26, 0, 0, -4))),
        (.22, but(FISTS, at=(0, .13, .0), hips=(-4, 0, -30), chest=(-4, -10, -42), head=(-8, 0, -2), palmR=(-.06, .36, .33), aimR=(-.9, -.2, .4), palmL=(-.28, .0, -.28), footR=(.07, -.08, 0, -48, 0), footL=(-.05, .26, 0, 0, -4))),
        (.5, FISTS)])


def knives(puppet):
    hit = CONTACT["Knife"]
    puppet.play("Knife_1", [
        (0, BLADE),
        (.045, but(BLADE, hips=(0, 0, 26), chest=(8, 6, 34), palmR=(.42, .12, .04), aimR=(.55, .3, .8))),
        (hit, but(BLADE, at=(0, .06, -.1), hips=(2, 0, -6), chest=(16, 0, -12), palmR=(.1, .52, -.08), aimR=(.35, .95, .05), edgeR=None, palmL=(-.24, .1, -.2), **STEP_L)),
        (.19, but(BLADE, at=(0, .06, -.1), hips=(2, 0, -18), chest=(18, -4, -34), palmR=(-.24, .34, -.22), aimR=(-.85, .35, -.2), palmL=(-.28, .0, -.26), **STEP_L)),
        (.38, BLADE)])
    puppet.play("Knife_2", [
        (0, but(BLADE, hips=(2, 0, -14), chest=(16, 0, -26), palmR=(-.16, .3, -.2), aimR=(-.8, .4, 0))),
        (.045, but(BLADE, hips=(2, 0, -20), chest=(14, -4, -40), palmR=(-.27, .24, .0), aimR=(-.85, .1, .5))),
        (hit, but(BLADE, at=(0, .08, -.1), hips=(2, 0, 8), chest=(15, 0, 8), palmR=(.12, .54, -.06), aimR=(-.3, .95, .05), palmL=(-.22, .14, -.22), **STEP_R)),
        (.19, but(BLADE, at=(0, .08, -.1), hips=(2, 0, 22), chest=(15, 5, 36), palmR=(.46, .26, -.12), aimR=(.8, .5, -.1), palmL=(-.24, .12, -.2), **STEP_R)),
        (.38, BLADE)])
    # A lunge with the whole arm.
    lunge = but(BLADE, at=(0, .3, -.2), hips=(8, 0, -24), chest=(20, 0, -30), head=(-4, 0, 0), palmR=(.2, .69, .0), aimR=(.4, .9, .02), palmL=(-.36, -.14, -.14), footR=(.05, .62, 0, 0, 4), footL=(-.06, -.24, 0, -42, -20), kneeL=(-.2, 1, -.4))
    puppet.play("Knife_3", [
        (0, BLADE),
        (.05, but(BLADE, at=(0, -.09, -.12), hips=(2, 0, 36), chest=(6, 0, 34), palmR=(.3, -.12, -.24), aimR=(-.35, .92, .15), palmL=(-.16, .36, -.04))),
        (hit, lunge),
        (.24, but(lunge, hips=(8, 0, -22), chest=(20, 0, -28), palmR=(.2, .66, -.02), aimR=(.38, .9, .04))),
        (.46, BLADE)])


def from_right(hit, end, low=0.0, back=.09, pose=TWO_HANDS):
    """Both hands from the right shoulder to the left side, as with a bat. `low` lowers the end of the blow."""
    return [
        (0, pose),
        (back, but(pose, at=(.03, -.08, -.09), hips=(0, 0, 38), chest=(2, 4, 40), head=(2, 0, 2), palmR=(.3, .12, .05), aimR=(.32, -.55, .8), edgeR=(.3, .75, .4))),
        (hit, but(pose, at=(0, .08, -.11), hips=(4, 0, -4), chest=(15, 0, -14), palmR=(.1, .5, -.12 - low * .4), aimR=(.42, .9, -.05 - low * .4), edgeR=(-.92, .4, -.1 - low), **STEP_L)),
        (hit + .1, but(pose, at=(-.02, .09, -.11), hips=(5, 0, -26), chest=(16 + low * 14, -4, -46), palmR=(-.24, .34, -.1 - low * .5), aimR=(-.86, .2, .25 - low), edgeR=(-.2, -.9, -.1), **STEP_L)),
        (end, pose)]


def bats(puppet):
    hit = CONTACT["Bat"]
    puppet.play("Bat_1", from_right(hit, .62))
    puppet.play("Bat_2", [
        (0, but(TWO_HANDS, hips=(2, 0, -14), chest=(14, 0, -28), palmR=(-.14, .33, -.12), aimR=(-.72, .3, .5), edgeR=(-.2, -.9, 0))),
        (.08, but(TWO_HANDS, at=(-.03, -.03, -.1), hips=(2, 0, -26), chest=(8, -4, -50), palmR=(-.2, .28, .05), aimR=(-.6, -.35, .75), edgeR=(-.6, .7, .2))),
        (hit, but(TWO_HANDS, at=(0, .08, -.11), hips=(4, 0, 6), chest=(14, 0, 8), palmR=(.06, .5, -.12), aimR=(-.4, .9, 0), edgeR=(.9, .4, -.1), **STEP_R)),
        (hit + .1, but(TWO_HANDS, at=(.02, .08, -.11), hips=(4, 0, 28), chest=(13, 4, 44), palmR=(.3, .3, -.06), aimR=(.85, .25, .3), edgeR=(.3, -.9, -.1), **STEP_R)),
        (.62, TWO_HANDS)])
    # Straight down from behind the head.
    puppet.play("Bat_3", overhead(hit, .68, ground=False))


def overhead(hit, end, ground, back=.09, jump=0.0, pose=TWO_HANDS):
    wide = dict(elbowR=(.9, .2, -.2), elbowL=(-.9, .2, -.2))
    low = but(pose, at=(0, .12, -.27 if ground else -.16), hips=(16 if ground else 9, 0, 0), chest=(34 if ground else 24, 0, 0), head=(12, 0, 0), palmR=(.05, .52 if ground else .54, -.4 if ground else -.24), aimR=(0, .9, -.42 if ground else -.05),
              edgeR=(0, -.3, -.95), footL=(-.09, .3, 0, 0, -6), footR=(.12, -.12 if not jump else .16, 0, -30 if not jump else 0, 22), **wide)
    return [
        (0, pose),
        (back, but(pose, at=(0, -.05, -.02 + jump), hips=(-6, 0, 4), chest=(-14, 0, 4), head=(-4, 0, 0), palmR=(.1, .14, .42), aimR=(.05, -.8, .42), edgeR=(0, .5, .85), footL=(-.07, .14, jump * 1.1, -20 if jump else 0, -6), footR=(.1, -.18, jump * 1.1, -34, 22), **wide)),
        (hit, low, True),
        (hit + .14, but(low, palmR=(.05, low["palmR"][1] - .02, low["palmR"][2] - .02))),
        (end, pose)]


def axes(puppet):
    hit = CONTACT["Axe"]
    # Down across the body, first from the right and then from the left.
    puppet.play("Axe_1", from_right(hit, .86, low=.34, back=.12))
    puppet.play("Axe_2", [
        (0, but(TWO_HANDS, hips=(2, 0, -14), chest=(16, 0, -28), palmR=(-.14, .33, -.2), aimR=(-.72, .4, .3), edgeR=(-.2, -.9, 0))),
        (.12, but(TWO_HANDS, at=(-.03, -.05, -.07), hips=(0, 0, -28), chest=(2, -5, -46), palmR=(-.12, .3, .2), aimR=(-.45, -.5, .8), edgeR=(-.4, .8, .4))),
        (hit, but(TWO_HANDS, at=(0, .09, -.13), hips=(6, 0, 4), chest=(19, 0, 6), palmR=(.06, .5, -.2), aimR=(-.35, .9, -.2), edgeR=(.75, .3, -.6), **STEP_R)),
        (hit + .11, but(TWO_HANDS, at=(.02, .1, -.14), hips=(6, 0, 26), chest=(24, 6, 40), palmR=(.28, .32, -.34), aimR=(.75, .3, -.5), edgeR=(.4, -.8, -.4), **STEP_R)),
        (.86, TWO_HANDS)])
    puppet.play("Axe_3", overhead(hit, .92, ground=True, back=.125))


def hammers(puppet):
    hit = CONTACT["Hammer"]
    puppet.play("Hammer_1", overhead(hit, 1.05, ground=True, back=.17))
    # Low and round, from the ground up to the side.
    puppet.play("Hammer_2", [
        (0, TWO_HANDS),
        (.15, but(TWO_HANDS, at=(.05, -.1, -.16), hips=(8, 0, 46), chest=(20, 8, 50), palmR=(.3, .1, -.34), aimR=(.6, -.6, -.45), edgeR=(.5, .7, -.3))),
        (hit, but(TWO_HANDS, at=(0, .08, -.17), hips=(8, 0, 0), chest=(20, 0, -8), palmR=(.08, .5, -.3), aimR=(.35, .92, -.1), edgeR=(-.92, .35, 0), **STEP_L)),
        (hit + .14, but(TWO_HANDS, at=(-.03, .08, -.08), hips=(0, 0, -34), chest=(4, -6, -54), palmR=(-.24, .34, .1), aimR=(-.75, -.05, .65), edgeR=(-.3, -.8, -.2), **STEP_L)),
        (1.05, TWO_HANDS)])
    puppet.play("Hammer_3", overhead(hit, 1.12, ground=True, back=.17, jump=.24))


def bows(puppet):
    hit = CONTACT["Bow"]
    side = dict(at=(0, -.03, -.06), hips=(0, 0, 42), chest=(2, 0, 34), head=(1, 0, 3), footR=(.09, -.24, 0, 0, 62), footL=(-.03, .22, 0, 0, 10))
    # The chest looks sideways, so the front of the shot is at its left.
    raised = but(BOW, **side, palmL=(-.71, .2, .04), aimL=(.02, .05, 1), elbowL=(-.3, -.5, -.6), elbowR=(.8, -.45, .25))
    puppet.play("Bow_1", [
        (0, but(raised, palmL=(-.6, .26, -.08), palmR=(-.3, .34, -.02), aimR=(-.75, .3, .5))),
        (.05, but(raised, palmR=(-.2, .3, .04), aimR=(-.75, .3, .5))),
        (hit, but(raised, palmR=(.04, .13, .08), aimR=(-.75, .3, .5)), True),
        (hit + .07, but(raised, palmL=(-.72, .2, .05), aimL=(-.1, .2, .95), palmR=(.2, .02, .07), aimR=(-.6, .3, .6))),
        (.36, but(raised, palmL=(-.66, .24, .0), palmR=(.2, .04, .05), aimR=(-.6, .3, .6))),
        # Another arrow from the back, and to the string.
        (.62, but(raised, chest=(4, 0, 24), palmL=(-.5, .36, -.16), aimL=(.15, .15, .95), palmR=(.22, -.1, .17), aimR=(-.3, -.5, .8), elbowR=(.7, .5, .6))),
        (.74, but(raised, chest=(4, 0, 24), palmL=(-.5, .36, -.16), aimL=(.15, .15, .95), palmR=(.24, -.04, .24), aimR=(-.3, -.2, .95), elbowR=(.7, .5, .6))),
        (1.0, but(raised, chest=(5, 0, 24), palmL=(-.42, .38, -.22), aimL=(.2, .25, .95), palmR=(-.12, .36, -.16), aimR=(-.8, .3, .3)))])


# ---- Work, hurt and the rest --------------------------------------------------------------------
def works(puppet):
    hit, wide = CONTACT["Work"], dict(elbowR=(.9, 0, -.3), elbowL=(-.9, 0, -.3))
    plant = dict(footL=(-.09, .2, 0, 0, -6), footR=(.12, -.18, 0, 0, 34))
    pulled = but(TWO_HANDS, at=(.02, -.03, -.09), hips=(2, 0, 22), chest=(10, 3, 26), head=(5, 0, 4), palmR=(.2, .34, -.15), aimR=(.5, .5, .7), edgeR=(-.3, .8, -.3), **plant)
    # Sideways into the trunk: the blade bites, stays for an instant and comes out with a pull.
    bite = but(TWO_HANDS, at=(0, .07, -.13), hips=(5, 0, -8), chest=(16, 0, -20), head=(6, 0, -2), palmR=(.02, .5, -.08), aimR=(.5, .84, .32), edgeR=(-.86, .5, -.05), **plant)
    puppet.play("Chop", [
        (0, pulled),
        (.1, but(TWO_HANDS, at=(.04, -.08, -.07), hips=(0, 0, 40), chest=(3, 5, 46), head=(4, 0, 2), palmR=(.3, .14, -.02), aimR=(.55, -.55, .62), edgeR=(.4, .75, .2), **plant)),
        (hit, bite, True),
        (hit + .09, but(bite, palmR=(.03, .49, -.07), aimR=(.48, .84, .37))),
        (.5, pulled)])
    raise_it = but(TWO_HANDS, at=(0, -.05, -.05), hips=(-2, 0, 8), chest=(-8, 2, 8), head=(10, 0, 0), palmR=(.14, .2, .3), aimR=(.15, -.62, .75), edgeR=(0, .6, .7), **plant, **wide)
    down = but(TWO_HANDS, at=(0, .08, -.22), hips=(12, 0, 0), chest=(30, 0, -2), head=(20, 0, 0), palmR=(.05, .5, -.36), aimR=(.02, .97, -.22), edgeR=(0, -.2, -.97), **plant, **wide)
    puppet.play("Mine", [(0, but(down, palmR=(.08, .44, -.2), aimR=(.05, .8, .5), chest=(20, 0, 2))), (.1, raise_it), (hit, down, True), (hit + .07, but(down, palmR=(.06, .49, -.31), aimR=(.04, .95, .1))), (.5, but(down, palmR=(.08, .44, -.2), aimR=(.05, .8, .5), chest=(20, 0, 2)))])
    # Bare hands: hold with both and pull with the weight of the body.
    hold = but(STAND, at=(0, .06, -.2), hips=(10, 0, 0), chest=(24, 0, 0), head=(12, 0, 0), palmR=(.1, .52, -.24), aimR=(-.7, .3, .6), palmL=(-.1, .52, -.24), aimL=(.7, .3, .6), footL=(-.08, .22, 0, 0, -8), footR=(.1, -.14, 0, 0, 20), **wide)
    puppet.play("Tug", [(0, hold), (.09, but(hold, at=(0, .1, -.2))), (hit + .04, but(hold, at=(0, -.16, -.24), hips=(-10, 0, 6), chest=(-4, 0, 10), head=(4, 0, 0), palmR=(.12, .42, -.24), palmL=(-.12, .42, -.24), footL=(-.08, .22, 0, 14, -8)), True), (.34, but(hold, at=(0, -.12, -.22), hips=(-6, 0, 4), chest=(4, 0, 6))), (.5, hold)])
    knees = dict(at=(0, .0, -.36), hips=(20, 0, 4), chest=(30, 0, 6), head=(26, 0, 0), footL=(-.06, .24, 0, 0, -8), footR=(.08, -.22, 0, -44, 12))
    gather = but(STAND, **knees, palmR=(.16, .46, -.4), aimR=(-.4, .8, -.2), palmL=(-.14, .5, -.36), aimL=(.4, .8, -.2), elbowR=(.8, -.2, -.4), elbowL=(-.8, -.2, -.4))
    puppet.play("Gather", [(0, but(gather, at=(0, 0, -.3))), (.12, but(gather, palmR=(.1, .54, -.3), palmL=(-.2, .42, -.46))), (.25, but(gather, palmR=(.2, .3, -.3), palmL=(-.06, .56, -.3), chest=(28, 0, 14))), (.38, but(gather, palmR=(.08, .54, -.42), palmL=(-.2, .3, -.3), chest=(28, 0, -4))), (.55, but(gather, at=(0, 0, -.3)))])
    # Something on the ground, with the left hand: the right one never lets go of the weapon.
    stoop = but(STAND, at=(0, .04, -.44), hips=(26, 0, 6), chest=(40, -6, 16), head=(30, 0, 0), palmL=(-.12, .5, -.34), aimL=(.6, .7, 0), palmR=(.36, .1, -.36), footL=(-.05, .26, 0, 0, -8), footR=(.08, -.24, 0, -48, 14))
    puppet.play("PickUp", [(0, STAND), (.17, stoop), (.25, stoop), (.42, but(STAND, at=(0, 0, -.14), chest=(14, 0, 4), palmL=(-.12, .3, -.24), aimL=(.6, .5, .4))), (.58, STAND)])
    look = but(STAND, at=(0, .05, -.3), hips=(20, 0, 0), chest=(32, 0, 0), head=(26, 0, 8), palmR=(.16, .5, -.3), aimR=(-.3, .9, 0), palmL=(-.16, .5, -.3), aimL=(.3, .9, 0), footL=(-.07, .22, 0, 0, -8), footR=(.09, -.2, 0, -40, 14), **wide)
    puppet.play("Search", [(0, STAND), (.16, look), (.3, but(look, chest=(32, 0, 18), head=(26, 0, -12), palmR=(.24, .3, -.26), palmL=(-.06, .56, -.34))), (.44, but(look, chest=(32, 0, -16), head=(26, 0, 14), palmR=(.06, .56, -.34), palmL=(-.24, .3, -.26))), (.56, look), (.78, STAND)])
    puppet.play("Push", [(0, STAND), (.13, but(STAND, at=(0, -.02, -.06), chest=(6, 0, -14), palmL=(-.2, .24, -.08), aimL=(.8, 0, .6))), (.26, but(STAND, at=(0, .1, -.08), hips=(6, 0, 16), chest=(12, 0, 24), palmL=(-.14, .66, -.04), aimL=(.8, 0, .6), **STEP_L)), (.55, STAND)])
    # Three short knocks on a nail that the left hand holds.
    nail = but(STAND, at=(0, .03, -.1), hips=(4, 0, 6), chest=(14, 0, 8), head=(10, 0, -2), palmL=(-.08, .5, -.2), aimL=(.6, .5, .5), palmR=(.13, .46, -.18), aimR=(-.5, .72, .45), footL=(-.05, .18, 0, 0, -6), footR=(.09, -.14, 0, 0, 24), elbowR=(.8, -.2, -.4))
    lifted = but(nail, palmR=(.23, .27, .06), aimR=(-.1, -.1, .98), chest=(10, 0, 13))
    puppet.play("Repair", [(0, lifted), (.11, nail, True), (.23, lifted), (.34, nail, True), (.46, lifted), (.57, nail, True), (.74, but(nail, palmR=(.2, .34, -.2)))])
    bite = but(STAND, palmL=(-.06, .19, .14), aimL=(.7, -.1, .7), head=(8, 0, -6), elbowL=(-.7, 0, -.6))
    puppet.play("Eat", [(0, STAND), (.18, but(STAND, palmL=(-.12, .2, -.1), aimL=(.6, .1, .8), head=(4, 0, -4))), (.28, bite), (.37, but(bite, palmL=(-.08, .23, .1), head=(2, 0, -6))),
                        (.5, bite), (.62, but(bite, palmL=(-.1, .22, .06), head=(0, 0, -4))), (.86, STAND)])
    # The weapon comes from the back.
    puppet.play("Draw", [(0, but(STAND, chest=(0, 4, 12), palmR=(.2, -.08, .2), aimR=(-.3, -.4, .85), elbowR=(.7, .5, .6))), (.12, but(STAND, chest=(0, 4, 14), palmR=(.26, .05, .26), aimR=(-.1, -.2, .95), elbowR=(.8, .3, .4))),
                         (.26, but(STAND, chest=(6, 0, -4), palmR=(.22, .42, -.1), aimR=(-.1, .7, .7), elbowR=(.6, 0, -.7))), (.44, but(STAND, elbowR=(.55, -.35, -.75)))])
    up = dict(elbowR=(.9, .1, -.3), elbowL=(-.9, .1, -.3))
    cheer = but(STAND, at=(0, .02, -.01), chest=(-8, 0, 6), head=(-10, 0, 0), palmR=(.3, .1, .52), aimR=(-.1, .2, .97), palmL=(-.26, .2, -.02), aimL=(.8, 0, .5), **up)
    puppet.play("Cheer", [(0, STAND), (.16, but(cheer, at=(0, 0, -.12), chest=(10, 0, 0), palmR=(.28, .22, -.1))), (.34, cheer), (.5, but(cheer, at=(0, .01, -.05), palmR=(.3, .14, .42))), (.66, cheer), (.86, but(cheer, palmR=(.3, .12, .5))), (1.15, STAND)])


def feats(puppet):
    """Blows that begin from a run or a roll, and the fury. The turn of the spin is made by the game, so the boots stay put."""
    hit, wide = CONTACT["Charge"], dict(elbowR=(.9, .2, -.2), elbowL=(-.9, .2, -.2))
    # A leap with the point ahead.
    gathered = but(BLADE, at=(0, -.03, -.24), hips=(14, 0, 26), chest=(22, 0, 24), head=(-4, 0, 0), palmR=(.3, -.06, -.3), aimR=(-.05, .95, .2), palmL=(-.1, .42, -.1), footL=(-.05, .24, 0, 0, -4), footR=(.09, -.26, 0, -40, 20))
    flying = but(BLADE, at=(0, .1, .1), hips=(20, 0, 14), chest=(16, 0, 12), head=(-14, 0, 0), palmR=(.3, .1, .02), aimR=(-.05, .9, .4), palmL=(-.2, .46, .02), footL=(-.06, .36, .3, 10, -4), footR=(.09, -.42, .24, -58, 8))
    thrust = but(BLADE, at=(0, .16, -.24), hips=(10, 0, -20), chest=(26, 0, -34), head=(-8, 0, -2), palmR=(.06, .74, -.04), aimR=(-.02, 1, .02), palmL=(-.34, -.04, -.26), footL=(-.06, .46, 0, 0, -6), footR=(.1, -.3, 0, -46, 10))
    puppet.play("Charge", [(0, gathered), (.13, flying), (hit, thrust, True), (hit + .13, but(thrust, palmR=(.06, .7, -.06), at=(0, .14, -.22))), (.66, BLADE)])
    # The same with the weight of a tool that falls from above.
    back = but(TWO_HANDS, at=(0, -.04, -.22), hips=(8, 0, 22), chest=(12, 0, 26), palmR=(.32, .06, -.1), aimR=(.4, -.7, .6), edgeR=(.3, .7, .4), footL=(-.05, .24, 0, 0, -4), footR=(.09, -.26, 0, -40, 20))
    above = but(TWO_HANDS, at=(0, .08, .16), hips=(-4, 0, 4), chest=(-16, 0, 4), head=(-2, 0, 0), palmR=(.1, .1, .44), aimR=(.05, -.84, .34), edgeR=(0, .5, .85), footL=(-.07, .3, .34, 6, -6), footR=(.1, -.34, .28, -60, 14), **wide)
    fallen = but(TWO_HANDS, at=(0, .16, -.36), hips=(20, 0, 0), chest=(36, 0, 0), head=(10, 0, 0), palmR=(.05, .54, -.42), aimR=(0, .9, -.42), edgeR=(0, -.3, -.95), footL=(-.1, .42, 0, 0, -8), footR=(.13, -.24, 0, -44, 20), **wide)
    puppet.play("Charge_Heavy", [(0, back), (.14, above), (hit, fallen, True), (hit + .16, but(fallen, palmR=(.05, .52, -.44), at=(0, .15, -.34))), (.8, TWO_HANDS)])
    # All the way round, low and with the arm as far as it goes.
    low = dict(at=(0, 0, -.24), hips=(8, 0, 0), chest=(12, 0, 0), head=(4, 0, 0), footL=(-.16, .14, 0, 0, -16), footR=(.18, -.12, 0, -14, 30))
    open_arm = but(BLADE, **low, palmR=(.66, .2, -.12), aimR=(.92, .3, .0), palmL=(-.46, .12, -.16), aimL=(-.8, .3, .2), elbowR=(.6, -.5, -.5), elbowL=(-.6, -.5, -.5))
    puppet.play("Spin", [(0, but(BLADE, at=(0, 0, -.28), chest=(20, 0, 30), palmR=(.1, .26, -.24))), (.06, open_arm), (.3, open_arm), (.54, BLADE)])
    open_tool = but(TWO_HANDS, **low, palmR=(.12, .52, -.16), aimR=(.12, 1, -.02), edgeR=(-.95, .1, 0))
    open_tool.update(chest=(-4, 0, 0))
    puppet.play("Spin_Heavy", [(0, but(TWO_HANDS, at=(0, 0, -.28), chest=(18, 0, 34), palmR=(.24, .22, -.24))), (.06, open_tool), (.3, open_tool), (.6, TWO_HANDS)])
    # Everything that was kept inside comes out.
    inside = but(STAND, at=(0, .04, -.22), hips=(14, 0, 0), chest=(34, 0, 0), head=(24, 0, 0), palmR=(.12, .3, -.28), aimR=(-.6, .5, .5), palmL=(-.12, .3, -.24), aimL=(.6, .5, .5), footL=(-.12, .1, 0, 0, -16), footR=(.14, -.08, 0, 0, 22), elbowR=(.8, -.1, -.5), elbowL=(-.8, -.1, -.5))
    out = but(STAND, at=(0, .02, -.12), hips=(-6, 0, 0), chest=(-20, 0, 0), head=(-24, 0, 0), palmR=(.56, .06, -.24), aimR=(.3, .8, .4), palmL=(-.56, .06, -.24), aimL=(-.3, .8, .4), footL=(-.18, .12, 0, 0, -20), footR=(.2, -.08, 0, 0, 26), elbowR=(.8, -.3, -.2), elbowL=(-.8, -.3, -.2))
    puppet.play("Fury", [(0, STAND), (.13, inside), (.27, out), (.36, but(out, chest=(-17, 3, 4), head=(-20, 0, 5))), (.45, but(out, chest=(-20, -3, -4), head=(-24, 0, -5))), (.56, out), (.86, STAND)])


def leaps(puppet):
    """Off the ground. The game takes the body up and ahead, so here it only gathers, opens and lands."""
    wide = dict(elbowR=(.8, -.2, -.3), elbowL=(-.8, -.2, -.3))
    push = but(STAND, at=(0, .05, .03), hips=(6, 0, 0), chest=(4, 0, 0), head=(-10, 0, 0), palmR=(.34, .22, .08), aimR=(-.1, .7, .7), palmL=(-.34, .26, .12), aimL=(.1, .7, .7), footR=(.05, -.2, .02, -62, 10), footL=(-.05, -.06, .04, -56, -8), **wide)
    tucked = but(STAND, at=(0, .04, .06), hips=(16, 0, 4), chest=(16, 0, 0), head=(-14, 0, 0), palmR=(.4, .2, -.08), aimR=(-.05, .8, .6), palmL=(-.42, .18, -.04), aimL=(.05, .8, .6), footR=(.09, -.18, .42, -34, 12), footL=(-.07, .24, .36, -8, -8), **wide)
    reach = but(STAND, at=(0, .02, .02), hips=(4, 0, 0), chest=(10, 0, 0), head=(4, 0, 0), palmR=(.42, .12, -.2), palmL=(-.42, .14, -.18), footR=(.08, -.04, .03, -26, 12), footL=(-.07, .16, .03, -14, -8), **wide)
    knees = but(STAND, at=(0, .02, -.26), hips=(16, 0, 0), chest=(24, 0, 0), head=(-8, 0, 0), palmR=(.34, .24, -.4), palmL=(-.34, .26, -.38), footR=(.1, -.08, 0, 0, 16), footL=(-.09, .14, 0, 0, -12), **wide)
    puppet.play("Jump", [(0, but(STAND, at=(0, 0, -.14), chest=(16, 0, 0), hips=(8, 0, 0), palmR=(.3, -.14, -.46), palmL=(-.3, -.14, -.46))), (.08, push), (.26, tucked), (.42, tucked), (.62, reach), (.74, knees), (.92, STAND)])
    puppet.play("Land", [(0, reach), (.08, but(knees, at=(0, .03, -.36), chest=(30, 0, 0))), (.2, knees), (.36, STAND)])
    # The left hand on the edge, and both legs beside it.
    hand = dict(palmL=(-.2, .3, -.56), aimL=(.95, .2, .1), elbowL=(-.7, -.4, -.3))
    over = but(STAND, at=(.1, .06, .02), hips=(34, 0, -18), chest=(18, -10, -16), head=(-26, 0, 20), palmR=(.46, .1, -.06), aimR=(.1, .7, .7), footR=(.36, .02, .5, -30, 26), footL=(.2, .2, .56, -22, 14), elbowR=(.8, -.2, -.3), **hand)
    puppet.play("Vault", [(0, but(STAND, at=(0, .04, -.08), hips=(14, 0, 0), chest=(20, 0, -6), footR=(.06, -.22, .02, -50, 8), footL=(-.05, .16, .1, 0, -6), palmR=(.34, .1, -.3), elbowR=(.8, -.2, -.3), **hand)), (.16, over), (.28, but(over, palmL=(-.3, -.02, -.6), chest=(12, -4, -8), hips=(20, 0, -10))),
                          (.42, but(reach, elbowL=(-.8, -.2, -.3))), (.52, knees), (.68, STAND)])
    # On one hip, with a boot ahead that takes the legs from whoever is there.
    low = but(STAND, at=(.02, -.34, -.66), hips=(-44, 8, 10), chest=(26, 6, -8), head=(18, 0, 0), footR=(.1, .7, .1, 24, 6), footL=(-.1, .2, .06, -6, -30), palmL=(-.42, -.3, -.5), aimL=(.9, .2, 0), palmR=(.36, .36, -.12), aimR=(-.2, .5, .85), **wide)
    puppet.play("Slide", [(0, but(STAND, at=(0, -.02, -.2), hips=(-8, 0, 0), chest=(20, 0, 0), footR=(.06, .3, .1, 10, 6), footL=(-.06, -.2, 0, -30, -8), palmL=(-.34, .1, -.4), palmR=(.32, .3, -.2), **wide)), (.1, low), (.4, but(low, footR=(.1, .74, .08, 20, 6), chest=(30, 6, -4))),
                          (.54, but(STAND, at=(0, .02, -.32), hips=(10, 0, 0), chest=(28, 0, 0), footR=(.08, .28, 0, 0, 8), footL=(-.08, -.26, 0, -40, -10), palmL=(-.3, .3, -.4), palmR=(.32, .26, -.3), **wide)), (.7, STAND)])
    # The blow waits above the head for as long as the fall lasts.
    legs = dict(footR=(.13, -.3, .34, -50, 18), footL=(-.1, .1, .4, -10, -12))
    arm = but(BLADE, at=(0, .02, .12), hips=(-10, 0, 10), chest=(-18, 0, 14), head=(16, 0, -4), palmR=(.22, -.02, .5), aimR=(.05, -.5, .85), palmL=(-.36, .36, -.06), aimL=(.5, .6, .4), elbowR=(.9, -.1, .2), elbowL=(-.8, 0, -.4), **legs)
    puppet.play("Drop", [(0, but(BLADE, at=(0, 0, .02), **legs)), (.12, arm), (.6, arm)])
    down = but(BLADE, at=(0, .14, -.46), hips=(24, 0, -8), chest=(34, 0, -18), head=(-24, 0, 8), palmR=(.1, .5, -.5), aimR=(-.1, .8, -.5), palmL=(-.44, .02, -.24), aimL=(-.3, .7, .4), footL=(-.12, .36, 0, 0, -10), footR=(.14, -.3, 0, -52, 20), elbowR=(.7, .2, .1), elbowL=(-.8, -.2, -.2))
    puppet.play("Slam", [(0, arm), (.05, down, True), (.2, but(down, at=(0, .12, -.42))), (.52, BLADE)])
    lifted = but(TWO_HANDS, at=(0, .02, .14), hips=(-8, 0, 0), chest=(-20, 0, 0), head=(16, 0, 0), palmR=(.1, .06, .46), aimR=(.05, -.84, .34), edgeR=(0, .5, .85), elbowR=(.9, .2, -.2), elbowL=(-.9, .2, -.2), **legs)
    puppet.play("Drop_Heavy", [(0, but(TWO_HANDS, at=(0, 0, .02), **legs)), (.13, lifted), (.6, lifted)])
    fallen = but(TWO_HANDS, at=(0, .16, -.44), hips=(24, 0, 0), chest=(38, 0, 0), head=(-14, 0, 0), palmR=(.05, .54, -.44), aimR=(0, .9, -.42), edgeR=(0, -.3, -.95), footL=(-.12, .4, 0, 0, -10), footR=(.14, -.28, 0, -48, 20), elbowR=(.9, .2, -.2), elbowL=(-.9, .2, -.2))
    puppet.play("Slam_Heavy", [(0, lifted), (.05, fallen, True), (.24, but(fallen, at=(0, .15, -.4))), (.62, TWO_HANDS)])

    # Up a ladder, one hand and the other boot at a time.
    def climb(t):
        a = 2 * math.pi * t / .5
        s = .5 + .5 * math.sin(a)
        return but(STAND, at=(.03 * math.sin(a), 0, -.02), hips=(4, 0, 5 * math.sin(a)), chest=(6, 0, -7 * math.sin(a)), head=(-20, 0, 0), palmR=(.17, .34, .02 + .34 * s), aimR=(-1, 0, 0), palmL=(-.17, .34, .36 - .34 * s), aimL=(1, 0, 0),
                   footR=(.03, .24, .42 - .36 * s, 4, 4), footL=(-.03, .24, .06 + .36 * s, 4, -4), elbowR=(.6, -.5, -.6), elbowL=(-.6, -.5, -.6))
    puppet.record("Climb", .5, climb)

    # Under the cable the legs stay a little behind and swing.
    def hang(t):
        a = 2 * math.pi * t / 1.2
        sway, kick = math.sin(a), math.sin(a + 1.1)
        return but(STAND, at=(.015 * sway, -.02, .02), hips=(12 + 4 * sway, 2 * sway, 0), chest=(-8 - 2 * sway, -2 * sway, 3 * kick), head=(6, 0, 4 * kick), palmR=(.15, .05, .55), aimR=(-1, 0, 0), palmL=(-.15, .05, .55), aimL=(1, 0, 0),
                   footR=(.06, -.22 + .06 * kick, .12, -44, 6), footL=(-.05, -.08 - .07 * kick, .06, -40, -5), elbowR=(.9, .2, 0), elbowL=(-.9, .2, 0))
    puppet.record("Hang", 1.2, hang)


def hurts(puppet):
    puppet.play("Hit", [(0, STAND), (.07, but(STAND, at=(.02, -.09, -.05), hips=(-6, 0, 10), chest=(-14, 6, 26), head=(-10, 8, 22), palmR=(.4, .16, -.34), palmL=(-.36, .3, -.16), footR=(.05, -.2, 0, 0, 16))),
                        (.16, but(STAND, at=(.02, -.08, -.08), hips=(2, 0, 8), chest=(10, 4, 16), head=(6, 0, 8), palmR=(.32, .2, -.38), palmL=(-.2, .28, -.24), footR=(.05, -.2, 0, 0, 16))), (.38, STAND)])
    puppet.play("Hit_2", [(0, STAND), (.07, but(STAND, at=(-.02, -.07, -.05), hips=(-4, 0, -12), chest=(-8, -8, -30), head=(-8, -8, -24), palmR=(.34, .3, -.2), palmL=(-.42, .1, -.36), footL=(-.05, -.12, 0, 0, -16))),
                          (.16, but(STAND, at=(-.02, -.06, -.08), hips=(2, 0, -8), chest=(12, -4, -14), head=(8, 0, -8), palmR=(.2, .28, -.26), palmL=(-.34, .18, -.4), footL=(-.05, -.12, 0, 0, -16))), (.38, STAND)])


def survivor(rig):
    puppet = Puppet(rig)
    for part in (standing, steps, fists, knives, bats, axes, hammers, bows, works, feats, leaps, hurts):
        part(puppet)


def townsfolk(puppet):
    """The few things that somebody does who waits, talks, follows and helps."""
    breathing(puppet)("Idle", STAND, 3.6)
    ways, arm = walking()
    for name, numbers in ways[:2]:
        stepping(puppet, name, hands=together(arm[name]("L"), arm[name]("R")), **numbers)
    # One hand explains and the other one answers.
    ask = but(STAND, chest=(3, 0, 5), head=(3, 0, -6), palmR=(.24, .3, -.2), aimR=(-.1, .8, .5), elbowR=(.6, -.3, -.7))
    both = but(ask, chest=(1, 0, -4), head=(-3, 0, 5), palmR=(.28, .32, -.14), aimR=(.3, .8, .4), palmL=(-.26, .3, -.2), aimL=(-.2, .8, .4), elbowL=(-.6, -.3, -.7))
    puppet.play("Talk", [(0, STAND), (.35, ask), (.6, but(ask, palmR=(.2, .32, -.12), head=(6, 0, -4))), (.95, both), (1.3, but(both, palmR=(.3, .3, -.2), palmL=(-.24, .32, -.14), head=(2, 0, 2))), (1.75, but(ask, palmL=(-.2, .22, -.32))), (2.2, STAND)])
    high = but(STAND, at=(.01, 0, -.01), chest=(-3, 3, 4), head=(-4, 0, 0), palmR=(.36, .1, .42), aimR=(.1, .1, .98), elbowR=(.9, 0, -.4))
    puppet.play("Wave", [(0, STAND), (.22, high), (.4, but(high, palmR=(.5, .08, .36), aimR=(.5, .1, .85))), (.58, high), (.76, but(high, palmR=(.5, .08, .36), aimR=(.5, .1, .85))), (.94, high), (1.25, STAND)])
    # Whatever they have in the hand, from above.
    back = but(STAND, at=(0, -.03, -.05), hips=(0, 0, 14), chest=(0, 2, 22), palmR=(.3, -.02, .26), aimR=(.2, -.5, .85), palmL=(-.2, .34, -.12), elbowR=(.8, -.2, .2), footL=(-.06, .18, 0, 0, -6), footR=(.09, -.14, 0, 0, 26))
    land = but(back, at=(0, .08, -.1), hips=(4, 0, -10), chest=(18, 0, -16), palmR=(.06, .56, -.16), aimR=(-.1, .97, -.1), palmL=(-.26, .12, -.3), elbowR=(.7, 0, -.6))
    puppet.play("Hit", [(0, STAND), (.16, back), (.3, land, True), (.38, but(land, palmR=(.04, .52, -.22))), (.7, STAND)])
    nail = but(STAND, at=(0, .03, -.1), hips=(4, 0, 6), chest=(16, 0, 8), head=(12, 0, -2), palmL=(-.08, .46, -.24), aimL=(.6, .5, .5), palmR=(.13, .44, -.2), aimR=(-.5, .72, .45), footL=(-.05, .18, 0, 0, -6), footR=(.09, -.14, 0, 0, 24), elbowR=(.8, -.2, -.4))
    lifted = but(nail, palmR=(.23, .27, .04), aimR=(-.1, -.1, .98), chest=(12, 0, 13))
    puppet.play("Work", [(0, lifted), (.11, nail, True), (.26, lifted), (.37, nail, True), (.55, lifted), (.66, nail, True), (.95, but(nail, palmR=(.2, .34, -.18), head=(4, 0, 6))), (1.5, but(nail, palmR=(.2, .34, -.2), head=(10, 0, -8))), (1.9, lifted)])


def villager(rig):
    townsfolk(Puppet(rig))
