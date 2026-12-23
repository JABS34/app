"""Everything that grows: trees, bushes, ground plants, rocks and fallen logs. Metres, Z up."""
import math
from mathutils import Vector
from shapes import seeded  # noqa: F401  (kept so that every art module offers the same names)

TAU = 2 * math.pi


def around(angle, radius, z=0.0):
    return Vector((math.cos(angle) * radius, math.sin(angle) * radius, z))


# ---- Conifers: every tier is a ring of drooping boughs -----------------------------------------
def bough(b, root, angle, length, width, droop, tiles, rng):
    """A bent leaf with a ridge: dark by the trunk, light at the tip."""
    out, side = around(angle, 1), around(angle + math.pi / 2, 1)
    middle = root + out * length * .56 + Vector((0, 0, -droop * length * .3))
    tip = root + out * length + Vector((0, 0, -droop * length * rng.uniform(.8, 1.1)))
    sag = Vector((0, 0, -width * .3))
    ridge = [b.vert(root + Vector((0, 0, width * .3))), b.vert(middle + Vector((0, 0, width * .12))), b.vert(tip)]
    left = [b.vert(root + side * width * .3 + sag * .2), b.vert(middle + side * width * .56 + sag - out * length * .08)]
    right = [b.vert(root - side * width * .3 + sag * .2), b.vert(middle - side * width * .56 + sag - out * length * .08)]
    for i in (ridge[0], left[0], right[0]):
        b.light[i] = .42
    for i in (left[1], right[1]):
        b.light[i] = .85
    b.face((left[0], ridge[0], ridge[1], left[1]), tiles[0], [(0, 0), (.4, 0), (.4, 1), (0, 1)])
    b.face((ridge[0], right[0], right[1], ridge[1]), tiles[0], [(.5, 0), (.9, 0), (.9, 1), (.5, 1)])
    b.face((left[1], ridge[1], ridge[2]), tiles[1], [(0, 0), (.4, 0), (.2, 1)])
    b.face((ridge[1], right[1], ridge[2]), tiles[1], [(.5, 0), (.9, 0), (.7, 1)])


def pine(b, rng, height, radius, tiers, low, snow=False):
    lean = Vector((rng.uniform(-.16, .16), rng.uniform(-.16, .16), 0))
    trunk = [(lean * t * t + Vector((0, 0, height * .94 * t)), .2 * (1 - t) + .03, .2 * (1 - t) + .03, None) for t in ((0, .12, .5, 1) if not low else (0, 1))]
    trunk[0] = (trunk[0][0], .3, .3, None)
    b.smooth = True
    b.loft(trunk, "bark_pine", 5 if low else 8, caps=False)
    b.smooth = False
    b.shade(0, lambda p: .75)
    if not low:
        for i in range(5):      # broken twigs under the crown
            a, z = rng.random() * TAU, height * rng.uniform(.07, .17)
            b.tube(around(a, .12, z), around(a, rng.uniform(.4, .7), z + .08), .025, .008, "bark_dark", 3)
    start = b.here()
    if low:
        for i in range(4):
            t = i / 3
            b.boughs(height * (.2 + .56 * t), radius * (1 - .72 * t) * .95, height * .3, ("pine_dark", "pine_dark" if t < .5 else "pine_mid", "pine_mid" if t < .5 else "pine_light"), rng, 6, offset=lean * t * t)
        b.shade(start, lambda p: .5 + .5 * min(1, math.hypot(p.x, p.y) / (radius * max(.1, 1 - p.z / height * .9))))
    else:
        for i in range(tiers):
            t = i / (tiers - 1)
            z = height * (.17 + .75 * t)
            reach = radius * (1 - t) ** .82 * rng.uniform(.92, 1.08) + .16
            count = max(4, round(10 - 6 * t))
            turn = rng.random() * TAU
            tones = ("pine_dark", "pine_mid") if t < .35 else ("pine_mid", "pine_light") if t < .75 else ("pine_light", "pine_tip")
            for k in range(count):
                a = turn + TAU * k / count + rng.uniform(-.14, .14)
                root = lean * (z / height) ** 2 + Vector((0, 0, z + rng.uniform(-.06, .06) * height * .1))
                bough(b, root, a, reach * rng.uniform(.84, 1.12), reach * 1.02 * TAU / count * .62 + .1, .52 - .2 * t, (tones[0], tones[1] if k % 3 else "pine_tip"), rng)
        top = height * 1.0
        b.loft([(lean + Vector((0, 0, height * .86)), .13, .13, None), (lean + Vector((0, 0, top)), .01, .01, None)], "pine_tip", 5)
    b.puff(start, (0, 0, height * .3), .5)
    b.breeze(0, .34, height * .15, height, 1.7, .55)


# ---- Broadleaf trees ----------------------------------------------------------------------------
def limbs(b, rng, start, direction, length, radius, depth, sides, ends, tile):
    """Recursive branches; the tips are collected so that foliage or fruit can hang from them."""
    bend = Vector((rng.uniform(-.22, .22), rng.uniform(-.22, .22), rng.uniform(-.05, .16)))
    middle = start + direction * length * .5 + bend * length * .24
    end = start + (direction + bend * .6).normalized() * length
    b.loft([(start, radius, radius, None), (middle, radius * .76, radius * .76, None), (end, radius * .5, radius * .5, None)], tile, sides, caps=False)
    if depth == 0:
        ends.append(end)
        return
    turn, count = rng.random() * 360, 3 if depth > 1 else 2
    for i in range(count):
        a = math.radians(turn + 360 / count * i + rng.uniform(-22, 22))
        child = (direction + Vector((math.cos(a), math.sin(a), .15)) * rng.uniform(.55, .95)).normalized()
        limbs(b, rng, end - direction * radius * .3, child, length * rng.uniform(.56, .74), radius * .52, depth - 1, max(3, sides - 1), ends, tile)


def roots(b, rng, radius, count, tile):
    for i in range(count):
        a = TAU * i / count + rng.uniform(-.25, .25)
        reach = radius * rng.uniform(2.0, 3.0)
        b.loft([(around(a, radius * .55, radius * 1.3), radius * .42, radius * .42, None), (around(a, radius * 1.15, radius * .3), radius * .3, radius * .3, None),
                (around(a, reach, -.04), radius * .1, radius * .08, None)], tile, 5, caps=False)


def cluster(b, rng, center, radius, tones, low, leaves=None):
    """A clump of foliage: a rough lump almost hidden by the leaves that grow on it."""
    center, start = Vector(center), b.here()
    leaves = leaves or round(14 + 24 * radius * radius)
    b.blob(center, (radius * .9, radius * .9, radius * .8), tones[:3], rng, .16, 0)
    for i in range(start, b.here()):
        b.clump[i] = center
    if low:
        return
    for i in range(leaves):
        z = 1 - 1.7 * (i + .5) / leaves
        a, r = i * 2.4 + rng.uniform(-.3, .3), math.sqrt(max(0, 1 - z * z))
        out = Vector((math.cos(a) * r, math.sin(a) * r, z * .9))
        at = center + out * radius * rng.uniform(.72, .86)
        side = out.cross(Vector((0, 0, 1)))
        side = (side.normalized() if side.length > .1 else Vector((1, 0, 0))) + Vector((0, 0, rng.uniform(-.5, .5)))
        fall = (out + Vector((0, 0, -rng.uniform(.15, .8)))).normalized()
        size = min(radius, .85) * rng.uniform(.42, .62)
        ids = [b.vert(at + side * size * .1), b.vert(at + side * size * .52 + fall * size * .42), b.vert(at + fall * size), b.vert(at - side * size * .52 + fall * size * .42), b.vert(at - side * size * .1)]
        b.face(ids, tones[3 if z > .45 else 2 if z > -.05 else 1], [(.4, 0), (1, .45), (.5, 1), (0, .45), (.6, 0)])
        for n in (ids[0], ids[4]):
            b.light[n] = .72
    for i in range(start, b.here()):
        b.clump[i] = center


GREEN = ("leaf_dark", "leaf_mid", "leaf_light", "leaf_tip")
GOLD = ("gold_dark", "gold_mid", "gold_light", "gold_light")
RED = ("red_dark", "red_mid", "red_light", "red_light")


def volume(b, start, center):
    """Lights every clump as a ball of its own inside the volume of the whole crown."""
    for i in range(start, b.here()):
        whole, own = b.verts[i] - Vector(center), b.verts[i] - b.clump.get(i, Vector(center))
        b.normals[i] = (whole.normalized() * .55 + own.normalized() * .75 + Vector((0, 0, .32))).normalized()


def crown(b, rng, center, radius, count, tones, low, flat=.72, size=(.44, .62)):
    start = b.here()
    center = Vector(center)
    cluster(b, rng, center, radius * .72, tones, low)
    if low:
        cluster(b, rng, center + Vector((radius * .5, 0, -radius * .15)), radius * .55, tones, True)
        cluster(b, rng, center + Vector((-radius * .45, radius * .25, 0)), radius * .55, tones, True)
    else:
        for i in range(count):
            a = TAU * i / count * 1.0 + rng.uniform(-.3, .3)
            r = radius * rng.uniform(.55, .8)
            cluster(b, rng, center + Vector((math.cos(a) * r, math.sin(a) * r, (rng.uniform(-.42, .38) + (i % 2) * .16) * radius * flat)), radius * rng.uniform(*size), tones, False)
        cluster(b, rng, center + Vector((0, 0, radius * flat * .8)), radius * .52, tones, False)
    low_z, high_z = center.z - radius * flat, center.z + radius * flat * 1.2
    b.shade(start, lambda p: .45 + .55 * min(1, max(0, (p.z - low_z) / (high_z - low_z)) ** .8 + .12))
    volume(b, start, center - Vector((0, 0, radius * .35)))
    return start


def broadleaf(b, rng, height, radius, tones, low, bark="bark_dark", fruit=False, thick=.24, count=7, flat=.72):
    ends = []
    b.smooth = True
    limbs(b, rng, Vector((0, 0, -.05)), Vector((rng.uniform(-.08, .08), rng.uniform(-.08, .08), 1)).normalized(), height * (.62 if low else .45), thick, 0 if low else 1, 5 if low else 8, ends, bark)
    if not low:
        roots(b, rng, thick, 5, bark)
    b.smooth = False
    b.shade(0, lambda p: .8)
    center = Vector((0, 0, height - radius * flat * .95))
    crown(b, rng, center, radius, count, tones, low, flat)
    if fruit and not low:
        for i in range(18):
            a, z = rng.random() * TAU, rng.uniform(-.62, .2)
            r = radius * 1.12 * math.sqrt(max(.1, 1 - z * z))
            b.blob(center + Vector((math.cos(a) * r, math.sin(a) * r, z * radius * flat)), .1, "apple" if i % 4 else "apple_green", rng, .02, 0)
    b.breeze(0, .3, height * .2, height, 1.5, .8)


def birch(b, rng, height, tones, low):
    curve = Vector((rng.uniform(-.35, .35), rng.uniform(-.35, .35), 0))
    at = lambda t: curve * t * t + Vector((0, 0, height * .88 * t))
    b.smooth = True
    steps = (0, 1) if low else (0, .2, .45, .7, 1)
    b.loft([(at(t), .125 * (1 - t * .72), .125 * (1 - t * .72), None) for t in steps], "bark_birch", 5 if low else 8, caps=False)
    if not low:
        for i in range(7):
            t = rng.uniform(.38, .85)
            a = TAU * i / 7 + rng.uniform(-.3, .3)
            b.tube(at(t), at(t) + around(a, rng.uniform(.5, .9), rng.uniform(.25, .55)), .035, .01, "bark_birch", 4)
    b.smooth = False
    start = b.here()
    if low:
        for t, r in ((.62, .8), (.86, .66)):
            cluster(b, rng, at(t), r, tones, True)
    else:
        for i in range(11):
            t = .42 + .6 * i / 10
            r = .92 * math.sin(math.pi * (.2 + .72 * (t - .42) / .6)) ** .8
            cluster(b, rng, at(t) + around(i * 2.4, r * .52, rng.uniform(-.1, .1)), r * .62 + .12, tones, False, 22)
    b.shade(start, lambda p: .5 + .5 * min(1, max(0, (p.z - height * .36) / (height * .5))))
    volume(b, start, at(.55))
    b.breeze(0, .42, height * .12, height, 1.5, 1.0)


def willow(b, rng, height, low):
    ends = []
    b.smooth = True
    limbs(b, rng, Vector((0, 0, -.05)), Vector((.14, .05, 1)).normalized(), height * .42, .34, 0 if low else 1, 5 if low else 8, ends, "bark_dark")
    if not low:
        roots(b, rng, .34, 6, "bark_dark")
    b.smooth = False
    center = Vector((.2, .05, height * .72))
    start = b.here()
    cluster(b, rng, center, height * .27, GREEN, low, 30)
    for i in range(12 if low else 44):
        a = TAU * i / (12 if low else 44) + rng.uniform(-.1, .1)
        r = height * (.2 if i % 3 == 0 else .3) * rng.uniform(.86, 1.14)
        top = center + around(a, r * .72, height * rng.uniform(.04, .14))
        length = height * rng.uniform(.34, .58)
        side = around(a + math.pi / 2, .13 if not low else .4)
        points = [top, top + around(a, r * .34, -length * .3), top + around(a, r * .42, -length * .7), top + around(a, r * .4, -length)]
        ids = [(b.vert(p + side * w), b.vert(p - side * w)) for p, w in zip(points, (.7, 1, .8, .15))]
        for k in range(3):
            b.face((ids[k][0], ids[k][1], ids[k + 1][1], ids[k + 1][0]), ("leaf_dark", "leaf_mid", "leaf_light")[k] if i % 2 else ("leaf_mid", "leaf_light", "leaf_tip")[k], [(0, k / 3), (.6, k / 3), (.6, (k + 1) / 3), (0, (k + 1) / 3)])
        for n, pair in enumerate(ids):
            for v in pair:
                b.wind[v], b.tremble[v] = .12 + .16 * n, .3 + .2 * n
                b.light[v] = .62 + .12 * n
    b.puff(start, center, .35)


def bare(b, rng, height, low, tile="bark_grey"):
    ends = []
    b.smooth = True
    limbs(b, rng, Vector((0, 0, -.05)), Vector((rng.uniform(-.2, .2), rng.uniform(-.2, .2), 1)).normalized(), height * .45, .24, 1 if low else 2, 4 if low else 7, ends, tile)
    if not low:
        roots(b, rng, .24, 5, tile)
        for end in ends[::2]:
            b.tube(end, end + Vector((rng.uniform(-.4, .4), rng.uniform(-.4, .4), rng.uniform(.2, .5))), .03, .006, tile, 3)
    b.smooth = False
    b.ground_shade(0, .8, .6)
    b.breeze(0, .12, height * .3, height, 2)
    if ends:
        b.mark("perch", max(ends, key=lambda e: e.z))


def twisted(b, rng, height, low, tile, bend, hollow):
    """A tree that died in pain: a trunk that turns on itself and branches that end in claws."""
    sides = 4 if low else 7
    lean, turn = rng.uniform(0, TAU), rng.choice((-1, 1)) * bend
    b.smooth = True
    spine = []
    for i in range(4 if low else 8):
        t = i / (3 if low else 7)
        a = lean + turn * t * 3.6
        spine.append((around(a, .62 * t * math.sin(t * 2.6), t * height * .66 - .08), .33 * (1 - t) ** 1.2 + .11))
    b.loft([(p, r, r * .9, None) for p, r in spine], tile, sides, caps=False, twist=0 if low else .22)
    top = spine[-1][0]
    b.loft([(top, .11, .11, None), (top + around(lean + turn * 4.2, .3, height * .16), .07, .07, None), (top + around(lean + turn * 5.4, .12, height * .33), .01, .01, None)], tile, sides, caps=False)
    ends = [top + around(lean + turn * 5.4, .12, height * .33)]
    for i in range(3 if low else 6):
        at, a = .42 + .1 * i if not low else .5 + .2 * i, lean + i * 2.1 + rng.uniform(-.3, .3)
        root = spine[min(len(spine) - 1, round(at * (len(spine) - 1)))][0]
        reach = height * rng.uniform(.24, .36) * (1.15 - .3 * at)
        # Up and out, and then down again, like an arm.
        bow, hand = root + around(a, reach * .5, reach * .42), root + around(a + .25 * turn, reach, reach * rng.uniform(.1, .34))
        b.loft([(root, .1, .1, None), (bow, .065, .065, None), (hand, .035, .035, None)], tile, 3 if low else 5, caps=False)
        ends.append(bow)
        if low:
            continue
        for finger in range(4):
            f = a + (finger - 1.5) * .5
            knuckle = hand + around(f, reach * .28, rng.uniform(-.04, .12))
            b.loft([(hand, .028, .028, None), (knuckle, .018, .018, None), (knuckle + around(f + .2, reach * .16, -reach * rng.uniform(.18, .34)), .003, .003, None)], tile, 3, caps=False)
        b.loft([(bow, .035, .035, None), (bow + around(a - .8, reach * .3, reach * .34), .004, .004, None)], tile, 3, caps=False)
    if not low:
        roots(b, rng, .32, 6, tile)
    b.smooth = False
    if hollow and not low:
        # Three holes that, from the right side, are a face.
        look = lean + 2
        beside = around(look + math.pi / 2, 1)
        for x, z, wide, tall in ((-.1, 1.74, .062, .085), (.1, 1.79, .07, .075), (.01, 1.36, .085, .2)):
            i = min(len(spine) - 2, int(z / (height * .66) * 7))
            t = z / (height * .66) * 7 - i
            heart, thick = spine[i][0].lerp(spine[i + 1][0], t), spine[i][1] * (1 - t) + spine[i + 1][1] * t
            b.blob(heart + around(look, thick * .86) + beside * x, (wide, wide, tall), "rubber", rng, .1, 1)
    b.ground_shade(0, .9, .6)
    b.breeze(0, .1, height * .35, height, 2)
    b.mark("perch", max(ends, key=lambda e: e.z) if low else ends[0])


def thorns(b, rng):
    """Brambles without leaves."""
    for i in range(6):
        a, reach, high = TAU * i / 6 + rng.uniform(-.4, .4), rng.uniform(.5, .95), rng.uniform(.3, .75)
        foot = around(rng.uniform(0, TAU), rng.uniform(.05, .34), -.03)
        points = [foot, foot + around(a, reach * .35, high), foot + around(a + .4, reach * .75, high * .7), foot + around(a + .75, reach * 1.05, .02)]
        b.loft([(p, r, r, None) for p, r in zip(points, (.022, .018, .014, .006))], "bark_dark", 3, caps=False)
        for k in range(3):
            t = rng.uniform(.3, 2.8)
            root = points[int(t)].lerp(points[int(t) + 1], t % 1)
            b.tube(root, root + Vector((rng.uniform(-.07, .07), rng.uniform(-.07, .07), rng.uniform(.02, .08))), .008, .001, "bark_dark", 3)
    b.ground_shade(0, .3, .6)


def ancient(b, rng, low):
    """The old oak: one of the places that help to find the way."""
    b.smooth = True
    sides = 6 if low else 12
    b.loft([(Vector((0, 0, -.1)), 1.35, 1.25, None), (Vector((.05, 0, .5)), .95, .9, None), (Vector((.12, .05, 1.8)), .74, .7, None), (Vector((0, .1, 3.2)), .8, .74, None), (Vector((0, .1, 3.9)), .5, .5, None)], "bark_dark", sides)
    ends = []
    for i in range(3 if low else 6):
        a = TAU * i / (3 if low else 6) + .3
        limbs(b, rng, Vector((0, .1, 3.1)) + around(a, .3), (around(a, 1) + Vector((0, 0, .75))).normalized(), 2.4, .32, 0 if low else 1, 4 if low else 7, ends, "bark_dark")
    if not low:
        roots(b, rng, .95, 8, "bark_dark")
    b.smooth = False
    if not low:
        b.blob((.02, -.88, 1.25), (.34, .16, .5), "rubber", rng, .06, 1)       # hollow
        for i in range(4):
            b.blob(around(i * 1.7 + .5, .95, .7 + i * .35), (.3, .3, .06), "cap_brown", rng, .05, 0)
    b.ground_shade(0, 1.2, .55)
    crown(b, rng, (0, .1, 5.9), 3.5, 11, GREEN if low else ("leaf_dark", "leaf_mid", "leaf_light", "gold_light"), low, .6, (.36, .5))
    b.breeze(0, .3, 3, 8, 1.4, .8)
    b.solid((0, 0, 2), (1.7, 1.6, 4))
    b.mark("perch", (0, -1.9, 4.4))


def stump(b, rng):
    b.smooth = True
    b.loft([((0, 0, -.02), .34, .34, None), ((0, 0, .1), .25, .25, None), ((0, 0, .36), .22, .22, None)], "bark_pine", 9, caps=False)
    roots(b, rng, .22, 5, "bark_pine")
    b.smooth = False
    ring = [b.vert(around(TAU * i / 9, .222, .36 + rng.uniform(-.01, .02))) for i in range(9)]
    b.face(ring, "wood_end", [(.5 + .5 * math.cos(TAU * i / 9), .5 + .5 * math.sin(TAU * i / 9)) for i in range(9)])
    b.ground_shade(0, .3)


def log(b, rng):
    """A fallen trunk with moss, a broken end and mushrooms."""
    b.smooth = True
    b.loft([((-1.7, 0, .3), .3, .3, None), ((-.6, .05, .29), .29, .29, None), ((.7, 0, .27), .26, .26, None), ((1.6, .08, .25), .22, .22, None)], "bark_dark", 9, caps=False)
    b.smooth = False
    for x, r, side in ((-1.7, .3, -1), (1.6, .22, 1)):
        ring = [b.vert((x, math.cos(TAU * i / 9) * r * .97 + (.08 if x > 0 else 0), .3 - (.05 if x > 0 else 0) + math.sin(TAU * i / 9) * r * .97)) for i in range(9)]
        b.face(ring if side > 0 else ring[::-1], "wood_end", [(.5 + .5 * math.cos(TAU * i / 9), .5 + .5 * math.sin(TAU * i / 9)) for i in range(9)])
    b.tube((.4, .1, .45), (.62, .5, .95), .07, .03, "bark_dark", 5)
    b.tube((-.8, -.1, .4), (-1.0, -.55, .62), .06, .03, "bark_dark", 5)
    for _ in range(9):
        x = rng.uniform(-1.5, 1.4)
        b.blob((x, rng.uniform(-.12, .16), .5), (rng.uniform(.16, .34), .17, .08), ["moss", "moss", "leaf_light"], rng, .2, 0)
    for i in range(4):
        x = -1.1 + i * .55
        b.blob((x, -.3, .28 + rng.uniform(-.06, .1)), (.12, .1, .035), "cap_brown", rng, .05, 0)
    b.ground_shade(0, .45, .5)
    b.solid((0, .02, .3), (3.3, .55, .6))


# ---- Rocks --------------------------------------------------------------------------------------
def rock(b, rng, size, moss, pieces=2):
    tones = ["stone_dark", "stone_mid", "stone_mid", "stone_light"]
    b.blob((0, 0, size[2] * .5), size, tones, rng, .13, 1, floor=-.03)
    for i in range(pieces):
        a = rng.random() * TAU
        k = rng.uniform(.26, .42)
        b.blob((math.cos(a) * size[0] * .95, math.sin(a) * size[1] * .95, size[2] * .16), (size[0] * k, size[1] * k, size[2] * k * .9), tones[:3], rng, .12, 0, floor=-.03)
    b.ground_shade(0, size[2] * .8, .5)
    if moss:
        for _ in range(4):
            a, r = rng.random() * TAU, rng.random() * .45
            b.blob((math.cos(a) * size[0] * r, math.sin(a) * size[1] * r, size[2] * (1.36 - r * .5)), (size[0] * rng.uniform(.3, .5), size[1] * .36, size[2] * .16), ["moss", "leaf_light"], rng, .16, 0)


def boulder(b, rng):
    """A group of standing rocks, taller than a person."""
    for x, y, r, h, lean in ((0, 0, 1.25, 2.5, .2), (1.5, .4, .95, 1.6, -.15), (-1.2, .7, .8, 1.3, .1), (.5, -1.1, .7, .8, 0)):
        b.blob((x, y, h * .42), (r, r * .86, h * .62), ["stone_dark", "stone_mid", "stone_mid", "stone_light"], rng, .12, 1, floor=-.05)
        b.blob((x + lean * .5, y, h * .97), (r * .5, r * .46, .1), ["moss", "leaf_light"], rng, .16, 0)
    b.ground_shade(0, 1.4, .45)
    b.solid((0, 0, 1.1), (2.2, 1.9, 2.4), 10)
    b.solid((1.5, .4, .8), (1.6, 1.4, 1.6))
    b.solid((-1.2, .7, .6), (1.3, 1.2, 1.3))


# ---- Bushes and ground plants ---------------------------------------------------------------------
def shrub(b, rng, radius, tones, berries=None):
    start = b.here()
    for i in range(5):
        a = TAU * i / 5 + rng.uniform(-.3, .3)
        r = radius * (.52 if i else 0)
        cluster(b, rng, around(a, r, radius * rng.uniform(.42, .66)), radius * rng.uniform(.56, .7), tones, False, 20)
    b.shade(start, lambda p: .45 + .55 * min(1, max(0, p.z) / (radius * 1.1)))
    volume(b, start, (0, 0, radius * .1))
    if berries:
        for _ in range(16):
            a, z = rng.random() * TAU, rng.uniform(.25, .95)
            r = radius * 1.02 * math.sqrt(1 - (z * .8) ** 2)
            b.blob(around(a, r, radius * (.35 + z * .75)), .055, berries, rng, .02, 0)
    b.breeze(0, .1, 0, radius * 1.4, 1.3, .8)


def blade(b, base, tip, width, tile, rng, bend=.2):
    """Narrow leaf in two parts that curves over its own weight."""
    along = tip - base
    flat = Vector((along.x, along.y, 0))
    side = flat.cross(Vector((0, 0, 1)))
    side = side.normalized() if side.length > 1e-4 else Vector((1, 0, 0))
    middle = base + along * .55 + Vector((0, 0, along.z * bend))
    ids = [b.vert(base + side * width), b.vert(base - side * width), b.vert(middle - side * width * .8), b.vert(middle + side * width * .8), b.vert(tip)]
    u = rng.random() * .6
    b.face(ids[:4], tile, [(u, 0), (u + .4, 0), (u + .36, .55), (u + .04, .55)])
    b.face((ids[3], ids[2], ids[4]), tile, [(u + .04, .55), (u + .36, .55), (u + .2, 1)])


def grass(b, rng, count, height, tiles, spread=.16, lean=.5, width=.045):
    for i in range(count):
        a = TAU * i / count + rng.uniform(-.4, .4)
        base = around(a, rng.random() * spread, -.02)
        tall = height * rng.uniform(.6, 1.1)
        blade(b, base, base + around(a, tall * lean * rng.uniform(.5, 1.1), tall), width * rng.uniform(.8, 1.3), tiles[i % len(tiles)], rng)
    top = height
    b.shade(0, lambda p: .5 + .5 * min(1, max(0, p.z) / (top * .7)))
    for i in range(len(b.verts)):
        b.normals[i] = Vector((0, 0, 1))
    b.breeze(0, height * .3, 0, height, 1.4, .35)


def flowers(b, rng, petal, count=5, height=.3):
    grass(b, rng, 5, height * .7, ("grass_mid", "grass_light"), .1)
    for i in range(count):
        a = TAU * i / count + rng.uniform(-.5, .5)
        head = around(a, rng.uniform(.05, .2), height * rng.uniform(.75, 1.15))
        start = b.here()
        b.tube(around(a, .03, -.02), head, .008, .007, "grass_mid", 3)
        ring = [b.vert(head + around(TAU * k / 6, .055 if k % 2 == 0 else .03, .012 if k % 2 == 0 else 0)) for k in range(6)]
        b.face(ring, petal, [(.5 + .4 * math.cos(TAU * k / 6), .5 + .4 * math.sin(TAU * k / 6)) for k in range(6)])
        b.box(head + Vector((0, 0, .012)), (.026, .026, .02), "petal_yellow" if petal != "petal_yellow" else "cap_brown")
        for v in range(start, b.here()):
            b.normals[v] = Vector((0, 0, 1))
        b.breeze(start, height * .3, 0, height, 1.2, .3)


def fern(b, rng, count=9, reach=.62):
    for i in range(count):
        a = TAU * i / count + rng.uniform(-.2, .2)
        long, high = reach * rng.uniform(.8, 1.15), rng.uniform(.3, .46)
        out, side = around(a, 1), around(a + math.pi / 2, 1)
        spine = [Vector((0, 0, 0)), out * long * .4 + Vector((0, 0, high)), out * long * .78 + Vector((0, 0, high * .82)), out * long * 1.06 + Vector((0, 0, high * .36))]
        widths = (.03, .15, .11, .012)
        ridge = [b.vert(p + Vector((0, 0, .02))) for p in spine]
        left = [b.vert(p + side * w - Vector((0, 0, w * .35))) for p, w in zip(spine, widths)]
        right = [b.vert(p - side * w - Vector((0, 0, w * .35))) for p, w in zip(spine, widths)]
        for k in range(3):
            v0, v1 = k / 3, (k + 1) / 3
            b.face((left[k], ridge[k], ridge[k + 1], left[k + 1]), "fern", [(0, v0), (.45, v0), (.45, v1), (0, v1)])
            b.face((ridge[k], right[k], right[k + 1], ridge[k + 1]), "fern", [(.5, v0), (.95, v0), (.95, v1), (.5, v1)])
    b.face_up()
    b.shade(0, lambda p: .45 + .55 * min(1, math.hypot(p.x, p.y) / (reach * .7)))
    b.breeze(0, .1, 0, .45, 1, .5)


def thicket(b, rng, blades, height):
    """Tall dry grass with ears: the source of fibre, readable from far away."""
    for i in range(blades):
        a = TAU * i / blades + rng.uniform(-.2, .2)
        reach = rng.uniform(.14, .46)
        base = around(a, rng.uniform(.03, .14), -.02)
        tip = around(a, reach, height * rng.uniform(.7, 1.12))
        blade(b, base, tip, .034, ("dry_grass", "hay", "dry_grass", "grass_light")[i % 4], rng, .12)
        if i % 3 == 0:
            up = (tip - base).normalized()
            b.loft([(tip - up * .06, .012, .012, None), (tip + up * .05, .034, .034, None), (tip + up * .2, .006, .006, None)], "hay", 5)
    b.shade(0, lambda p: .5 + .5 * min(1, max(0, p.z) / (height * .6)))
    b.face_up()
    b.breeze(0, .22, 0, height * 1.1, 1.4, .4)


def mushrooms(b, rng, cap, count=4, size=1.0):
    for i in range(count):
        a = TAU * i / count + rng.uniform(-.5, .5)
        k = size * rng.uniform(.6, 1.15) * (1.35 if i == 0 else 1)
        at = around(a, .0 if i == 0 else .19 * size)
        tall = .17 * k
        b.smooth = True
        b.loft([(at, .036 * k, .036 * k, None), (at + Vector((0, 0, tall)), .026 * k, .026 * k, None)], "stem", 6, caps=False)
        b.loft([(at + Vector((0, 0, tall - .025 * k)), .11 * k, .11 * k, None), (at + Vector((0, 0, tall + .015 * k)), .115 * k, .115 * k, None),
                (at + Vector((0, 0, tall + .06 * k)), .075 * k, .075 * k, None), (at + Vector((0, 0, tall + .085 * k)), .02 * k, .02 * k, None)], cap, 8)
        b.smooth = False
    b.ground_shade(0, .12, .6)


def reeds(b, rng):
    grass(b, rng, 12, 1.15, ("reed", "grass_mid", "reed"), .3, .22, .03)
    for i in range(4):
        a = TAU * i / 4 + .4
        top = around(a, .26, rng.uniform(1.05, 1.4))
        start = b.here()
        b.tube(around(a, .16, 0), top, .012, .01, "reed", 4)
        b.tube(top - Vector((0, 0, .24)), top - Vector((0, 0, .04)), .036, .036, "leather_dark", 6)
        b.breeze(start, .3, 0, 1.3, 1.4, .1)


def lilies(b, rng):
    for i in range(5):
        a = TAU * i / 5 + rng.uniform(-.4, .4)
        at, r = around(a, rng.uniform(.3, .75), .05), rng.uniform(.2, .34)
        cut = rng.random() * TAU
        ring = [b.vert(at)] + [b.vert(at + around(cut + .3 + (TAU - .6) * k / 8, r, .006)) for k in range(9)]
        for k in range(1, 9):
            b.face((ring[0], ring[k], ring[k + 1]), "lily", [(.5, .5), (.2, .9), (.8, .9)])
    for a, petal in ((.6, "petal_white"), (3.4, "petal_violet")):
        at = around(a, .55, .08)
        for k in range(8):
            c = TAU * k / 8
            ids = [b.vert(at + around(c - .3, .04)), b.vert(at + around(c + .3, .04)), b.vert(at + around(c, .15, .1))]
            b.face(ids, petal, [(0, 0), (1, 0), (.5, 1)])
        b.blob(at + Vector((0, 0, .04)), .04, "petal_yellow", rng, .05, 0)
    b.face_up()


def pumpkins(b, rng):
    for x, y, r in ((0, 0, .3), (.52, .2, .2), (-.36, .4, .16)):
        for k in range(8):
            a = TAU * k / 8
            b.blob((x + math.cos(a) * r * .5, y + math.sin(a) * r * .5, r * .66), (r * .52, r * .52, r * .68), "pumpkin", rng, .02, 0)
        b.tube((x, y, r * 1.2), (x + .04, y, r * 1.62), .035, .025, "leaf_dark", 5)
    for a in (.4, 2.2, 3.8):
        at = around(a, .5, .1)
        ids = [b.vert(at), b.vert(at + around(a + .7, .3, .08)), b.vert(at + around(a, .42, .02)), b.vert(at + around(a - .7, .3, .08))]
        b.face(ids, "leaf_mid")
        for v in ids:
            b.normals[v] = Vector((0, 0, 1))
    b.ground_shade(0, .3, .55)


# name: (function of builder, generator and "low" flag, whether a second level of detail is exported)
PLANTS = {
    "Tree_Pine_A": (lambda b, r, low: pine(b, r, 6.4, 1.8, 9, low), True),
    "Tree_Pine_B": (lambda b, r, low: pine(b, r, 8.6, 2.05, 12, low), True),
    "Tree_Pine_C": (lambda b, r, low: pine(b, r, 4.6, 1.5, 7, low), True),
    "Tree_Leafy_A": (lambda b, r, low: broadleaf(b, r, 5.4, 1.65, GREEN, low), True),
    "Tree_Leafy_B": (lambda b, r, low: broadleaf(b, r, 6.6, 2.0, GREEN, low, count=8), True),
    "Tree_Maple": (lambda b, r, low: broadleaf(b, r, 5.8, 1.75, RED, low), True),
    "Tree_Birch_A": (lambda b, r, low: birch(b, r, 6.4, GOLD, low), True),
    "Tree_Birch_B": (lambda b, r, low: birch(b, r, 5.3, ("leaf_mid", "leaf_light", "gold_light", "leaf_tip"), low), True),
    "Tree_Fruit": (lambda b, r, low: broadleaf(b, r, 4.3, 1.4, GREEN, low, "bark_pine", True, .2, 6), True),
    "Tree_Bare_A": (lambda b, r, low: bare(b, r, 5.6, low), True),
    "Tree_Bare_B": (lambda b, r, low: bare(b, r, 4.6, low, "bark_dark"), True),
    "Tree_Twisted_A": (lambda b, r, low: twisted(b, r, 6.4, low, "bark_dark", 1.0, True), True),
    "Tree_Twisted_B": (lambda b, r, low: twisted(b, r, 5.2, low, "bark_grey", 1.5, False), True),
    "Tree_Willow": (lambda b, r, low: willow(b, r, 6.6, low), True),
    "Tree_Ancient": (lambda b, r, low: ancient(b, r, low), True),
    "Tree_Stump": (lambda b, r, low: stump(b, r), False),
    "Log_Mossy": (lambda b, r, low: log(b, r), False),
    "Rock_A": (lambda b, r, low: rock(b, r, (.72, .6, .5), False), False),
    "Rock_B": (lambda b, r, low: rock(b, r, (.62, .74, .62), True), False),
    "Rock_C": (lambda b, r, low: rock(b, r, (.85, .62, .42), True, 3), False),
    "Rock_Tall": (lambda b, r, low: boulder(b, r), False),
    "Bush_Dry_A": (lambda b, r, low: thicket(b, r, 24, .95), False),
    "Bush_Dry_B": (lambda b, r, low: thicket(b, r, 18, .78), False),
    "Bush_Green": (lambda b, r, low: shrub(b, r, .62, GREEN), False),
    "Bush_Berry": (lambda b, r, low: shrub(b, r, .58, ("leaf_dark", "leaf_dark", "leaf_mid", "leaf_light"), "apple"), False),
    "Bush_Gold": (lambda b, r, low: shrub(b, r, .55, GOLD), False),
    "Plant_Thorns": (lambda b, r, low: thorns(b, r), False),
    "Plant_Fern": (lambda b, r, low: fern(b, r), False),
    "Plant_Grass_A": (lambda b, r, low: grass(b, r, 9, .34, ("grass_dark", "grass_mid", "grass_mid", "grass_light"), .22), False),
    "Plant_Grass_B": (lambda b, r, low: grass(b, r, 12, .5, ("grass_mid", "grass_light", "grass_dark"), .26, .46, .05), False),
    "Plant_Flower_White": (lambda b, r, low: flowers(b, r, "petal_white"), False),
    "Plant_Flower_Violet": (lambda b, r, low: flowers(b, r, "petal_violet", 6, .36), False),
    "Plant_Flower_Yellow": (lambda b, r, low: flowers(b, r, "petal_yellow", 5, .27), False),
    "Plant_Mushroom_Red": (lambda b, r, low: mushrooms(b, r, "cap_red", 4, 1.25), False),
    "Plant_Mushroom_Glow": (lambda b, r, low: mushrooms(b, r, "spore", 5, 1.0), False),
    "Plant_Reeds": (lambda b, r, low: reeds(b, r), False),
    "Plant_Lilies": (lambda b, r, low: lilies(b, r), False),
    "Plant_Pumpkins": (lambda b, r, low: pumpkins(b, r), False),
}
