"""
The objects of the start screen: a corner for each game around one fire. They are seen from very near and
one at a time, so they are rounder and have more detail than what stands in the forest.
Metres, Z up, and the front looks at -Y.
"""
import math
from mathutils import Vector
from nature import around
from shapes import seeded
from structures import ivy, steps, weeds

TAU = 2 * math.pi


# ---- Pieces ----------------------------------------------------------------------------------------
def path(b, points, radii, tile, sides=9, cap_tile=None, caps=True):
    """A round bar that follows some points."""
    if not hasattr(radii, "__len__"):
        radii = [radii] * len(points)
    b.loft([(p, r, r, None) for p, r in zip(points, radii)], tile, sides, caps, cap_tile=cap_tile)


def hoop(b, center, radius, thick, tile, sides=16, section=5, upright=False, squash=1.0):
    """A ring of wire or rope, lying down or facing the front."""
    ids = []
    for i in range(sides):
        a = TAU * i / sides
        row = []
        for k in range(section):
            c = TAU * k / section
            away, lift = radius + math.cos(c) * thick, math.sin(c) * thick * squash
            row.append(b.vert(Vector(center) + (Vector((math.cos(a) * away, lift, math.sin(a) * away)) if upright else Vector((math.cos(a) * away, math.sin(a) * away, lift)))))
        ids.append(row)
    for i in range(sides):
        n = (i + 1) % sides
        for k in range(section):
            m = (k + 1) % section
            quad = (ids[i][k], ids[n][k], ids[n][m], ids[i][m])
            b.face(quad[::-1] if upright else quad, tile)


def limb(b, start, end, r0, r1, tile, rng, bend=.03, sides=9, cap_tile="wood_end"):
    """A pole that grew on a tree: never quite straight, with a knot here and there."""
    a, z = Vector(start), Vector(end)
    points, radii = [], []
    for i in range(5):
        t = i / 4
        off = Vector((rng.uniform(-bend, bend), rng.uniform(-bend, bend), 0)) if 0 < i < 4 else Vector()
        points.append(a.lerp(z, t) + off)
        radii.append((r0 + (r1 - r0) * t) * (rng.uniform(.94, 1.12) if 0 < i < 4 else 1))
    b.smooth = True
    path(b, points, radii, tile, sides, cap_tile)
    b.smooth = False


def outline(points, scale, y):
    return [(x * scale, y, z * scale) for x, z in points]


def slab(b, points, rows, tiles, cap, front=True):
    """The front (or the back) of something flat: rows of the same outline, from its edge to its middle."""
    way = 1 if front else -1
    ids = [[b.vert((x, y * way, z)) for x, y, z in outline(points, scale, y)] for scale, y in rows]
    count = len(points)
    for r in range(len(ids) - 1):
        for i in range(count):
            n = (i + 1) % count
            quad = (ids[r][i], ids[r][n], ids[r + 1][n], ids[r + 1][i])
            b.face(quad if front else quad[::-1], tiles[r])
    b.face(ids[-1] if front else ids[-1][::-1], cap)
    return ids[0]


def drop(b, base, height, radius, lean=(0, 0), sides=10, rings=10, curl=.0):
    """A tongue of fire: round low down, hollow towards the tip, and bent in an S. Its colour goes from pale to red along it."""
    rows = []
    for i in range(rings):
        t = i / (rings - 1)
        r = radius * (.5 + .5 * math.sin(min(1, t / .24) * math.pi / 2)) if t < .24 else radius * max(.02, (1 - (t - .24) / .76) ** 1.35)
        s = math.sin(t * math.pi * 1.7) * curl * t
        rows.append(((base[0] + lean[0] * t * t + s, base[1] + lean[1] * t * t - s * .5, base[2] + height * t), r, r, None))
    b.smooth = True
    b.loft(rows, "fire", sides)
    b.smooth = False


# ---- Zombie Survival: the fire ------------------------------------------------------------------------
def campfire(b, rng):
    start = b.here()
    b.smooth = True
    for i in range(12):
        a = TAU * i / 12 + rng.uniform(-.06, .06)
        size = rng.uniform(.15, .2)
        with b.at(around(a, .78, size * .42), rng.uniform(0, 360)):
            b.blob((0, 0, 0), (size, size * .82, size * .72), ["stone_dark", "stone_mid", "stone_mid", "stone_light"], rng, .055, 1)
    b.smooth = False
    b.shade(start, lambda p: .5 + .5 * min(1, max(0, (math.hypot(p.x, p.y) - .55) / .3)) if p.z > .05 else .6)
    # Ash, and coals that still burn.
    b.smooth = True
    b.loft([((0, 0, 0), .66, .66, None), ((0, 0, .05), .56, .56, None), ((0, 0, .1), .26, .26, None)], ["wood_burnt", "stone_dark"], 16)
    b.smooth = False
    for i in range(20):
        away = .5 * math.sqrt(rng.random())
        size = rng.uniform(.035, .075)
        b.blob(around(rng.random() * TAU, away, .11 - away * .1), (size, size, size * .7), "ember" if i % 3 else "wood_burnt", rng, .16, 0)
    for i in range(7):
        a = TAU * i / 7 + .25
        low, top = Vector(around(a, .6, .06)), Vector(around(a + .5, .08, .62 + .09 * (i % 3)))
        limb(b, low, top, .085, .055, "bark_dark" if i % 2 else "wood_burnt", rng, .018, 9, "wood_end")
        if i % 2:
            middle = low.lerp(top, .45)
            limb(b, middle, middle + Vector(around(a, .15, .1)), .026, .014, "bark_dark", rng, .004, 6)
    # What will burn next.
    for x, y, z, turn in ((1.2, .1, .1, .52), (1.42, .05, .1, .6), (1.31, .1, .27, .44)):
        way = Vector((math.sin(turn), math.cos(turn), 0)) * .48
        limb(b, Vector((x, y, z)) - way, Vector((x, y, z)) + way, .1, .094, "bark_pine", rng, .008, 10)


def flame(b, rng, kind):
    """One tongue. The game puts several together and moves each of them on its own."""
    if kind == "A":
        drop(b, (0, 0, 0), 1.0, .19, (.07, .02), 14, 13, .11)
    elif kind == "B":
        drop(b, (0, 0, 0), .74, .145, (.13, -.03), 12, 11, -.1)
    else:
        drop(b, (0, 0, 0), .4, .085, (.07, 0), 9, 9, .05)


# ---- Piano: the one that plays by itself -----------------------------------------------------------------
# Two octaves of keys that are wider than real ones: they have to be seen from the other side of the fire.
KEY, KEYS = .128, 15


def white_key(b, rng):
    """It turns around its back edge, which is the origin."""
    b.box((0, -.215, -.03), (KEY - .009, .43, .06), "petal_white")
    b.box((0, -.434, -.034), (KEY - .012, .012, .05), "bandage")
    b.box((0, -.21, .002), (KEY - .024, .39, .006), "eye")


def black_key(b, rng):
    b.box((0, -.135, .02), (.07, .27, .075), "rubber", taper=.86)
    b.box((0, -.14, .06), (.046, .2, .006), "metal_dark")


def piano(b, rng):
    """An old upright piano that somebody left in the clearing. Its keys and its flames are other models, because they move."""
    half = KEY * KEYS / 2 + .015
    side = half + .1
    start = b.here()
    # Foot, back, sides and the bed of the keys.
    b.box((0, .1, .06), (side * 2 + .06, .66, .12), "wood_dark", ends="wood_end")
    b.box((0, .33, .86), (side * 2 - .04, .1, 1.56), "wood_dark")
    for s in (-1, 1):
        b.box((s * (side - .05), .1, .88), (.1, .56, 1.6), "wood_dark")
        # The arm at each end of the keyboard, with its scroll and the leg under it.
        b.box((s * (half + .05), -.4, .8), (.1, .5, .17), "wood_dark")
        b.box((s * (half + .05), -.38, .9), (.112, .44, .04), "wood_red")
        with b.at((s * (half + .05), -.6, .87), 0, (0, 90)):
            b.smooth = True
            b.loft([((0, 0, z), r, r, None) for z, r in ((-.056, .05), (-.05, .066), (.05, .066), (.056, .05))], "wood_red", 14, cap_tile="paint_yellow")
            b.smooth = False
        b.smooth = True
        x = s * (half + .045)
        b.loft([((x, -.57, z), r, r, None) for z, r in ((.12, .05), (.16, .062), (.2, .04), (.34, .036), (.42, .05), (.5, .074), (.58, .06), (.64, .038), (.68, .07), (.72, .076))], ["wood_red", "wood_dark"], 14)
        b.smooth = False
        b.box((x, -.57, .09), (.13, .13, .07), "wood_dark")
    b.box((0, -.37, .745), (half * 2, .52, .07), "wood_dark")
    b.box((0, -.632, .77), (half * 2, .03, .085), "wood_red")
    b.box((0, -.17, .87), (half * 2, .06, .16), "leather_dark")
    # The red felt that is seen behind the keys.
    b.box((0, -.205, .872), (half * 2 - .01, .012, .03), "petal_red")
    # Lower panel, with the pedals.
    b.box((0, -.15, .42), (half * 2, .05, .6), "wood_mid")
    for s in (-1, 1):
        b.box((s * half * .5, -.18, .43), (half * .84, .03, .44), "wood_red")
        b.box((s * half * .5, -.196, .43), (half * .7, .014, .32), "wood_dark")
    for x in (-.14, 0, .14):
        b.smooth = True
        path(b, [(x, -.17, .1), (x, -.29, .085), (x, -.36, .07)], [.016, .024, .034], "paint_yellow", 8)
        b.smooth = False
    # Upper panel: three frames, the middle one with its lace of wood, and the desk for the score.
    b.box((0, -.11, 1.3), (half * 2, .05, .74), "wood_mid")
    for x, wide in ((-half * .7, .52), (0, .74), (half * .7, .52)):
        b.box((x, -.142, 1.32), (wide, .026, .58), "wood_red")
        b.box((x, -.158, 1.32), (wide - .1, .012, .48), "wood_dark")
    b.smooth = True
    for s in (-1, 1):
        points = [(s * (half * .7 + math.cos(k * .31) * (.2 - k * .0065)), -.168, 1.32 + math.sin(k * .31) * (.19 - k * .006)) for k in range(27)]
        path(b, points, [.012 - k * .0002 for k in range(27)], "paint_yellow", 6)
    b.smooth = False
    b.box((0, -.2, 1.06), (.82, .11, .025), "wood_red")
    b.box((0, -.25, 1.082), (.82, .016, .03), "wood_red")
    for s in (-1, 1):
        with b.at((s * .185, -.2, 1.265), 0, (-11, 0)):
            b.box((0, 0, 0), (.355, .008, .37), "paper")
            b.box((s * .176, -.003, 0), (.006, .01, .37), "bandage")
            for row in range(4):
                z = .13 - row * .085
                for k in range(3):
                    b.box((0, -.0055, z - k * .013), (.29, .002, .0028), "rag_grey")
                for k in range(6):
                    b.box((-.12 + k * .047 + rng.uniform(-.006, .006), -.007, z - .013 + rng.uniform(-.018, .018)), (.017, .003, .012), "rubber")
    # The lid, half fallen: it opens on one side, and there is dark inside.
    b.box((0, .1, 1.7), (side * 2 + .1, .6, .05), "wood_dark", ends="wood_end")
    b.box((0, -.2, 1.705), (side * 2 + .12, .03, .07), "wood_red")
    with b.at((-.42, .12, 1.74), 0, (0, -9)):
        b.box((0, 0, .02), (1.2, .52, .035), "wood_red", ends="wood_end")
    # Two arms of brass for the candles.
    for s in (-1, 1):
        x = s * half * .7
        with b.at((x, -.16, 1.02)):
            b.smooth = True
            b.blob((0, .0, 0), (.045, .02, .045), "paint_yellow", rng, 0, 1)
            path(b, [(0, 0, 0), (0, -.08, -.05), (0, -.17, -.035), (0, -.2, .03)], .011, "paint_yellow", 7)
            b.loft([((0, -.2, z), r, r, None) for z, r in ((.025, .02), (.032, .062), (.05, .07), (.046, .035))], "paint_yellow", 12)
            b.loft([((0, -.2, z), r, r, None) for z, r in ((.04, .031), (.12, .029), (.2, .027), (.206, .02))], "bandage", 10)
            for k in range(3):
                a = rng.random() * TAU
                b.blob((math.cos(a) * .027, -.2 + math.sin(a) * .027, .18 - rng.uniform(0, .05)), (.008, .008, rng.uniform(.02, .045)), "bandage", rng, 0, 0)
            path(b, [(0, -.2, .204), (.002, -.2, .226)], .0035, "rubber", 5)
            b.smooth = False
    b.shade(start, lambda p: .62 + .38 * min(1, max(0, p.z) / .5))
    # What a whole winter outside leaves on it: moss, ivy and mushrooms at its foot.
    b.smooth = True
    for x, y, size in ((.7, -.08, .16), (.92, .1, .2), (.5, .16, .13), (-1.0, .2, .12)):
        b.blob((x, y, 1.735), (size, size * .8, .035), ["moss", "leaf_dark"], rng, .16, 1)
    b.smooth = False
    ivy(b, rng, side - .05, .07, .15, 1.75, y=-.19)
    ivy(b, rng, -side + .05, .06, .9, 1.7, y=-.19)
    for x, y, high in ((-side - .14, -.2, .18), (-side - .05, -.34, .12), (-side - .22, -.34, .09)):
        b.smooth = True
        path(b, [(x, y, 0), (x + .01, y, high)], [.022, .018], "stem", 8)
        b.loft([((x + .01, y, high - .01), .07, .07, None), ((x + .01, y, high + .03), .062, .062, None), ((x + .01, y, high + .062), .03, .03, None)], "cap_red", 10)
        b.smooth = False
    weeds(b, rng, [(-side - .1, .1), (side + .1, -.1), (side + .16, .16), (.5, -.3)], .36)
    # Sheets that the wind took from the desk.
    for x, y, turn in ((.86, -.86, 24), (-.52, -1.02, -38), (1.2, -.5, 70)):
        with b.at((x, y, .012), turn, (rng.uniform(-3, 3), 0)):
            b.box((0, 0, 0), (.3, .4, .006), "paper")
            for k in range(5):
                b.box((0, .13 - k * .065, .0045), (.24, .012, .002), "rag_grey")


# ---- Memory: the stones ---------------------------------------------------------------------------------
def rack(b, rng):
    """Two shelves where the stones of Memory stand."""
    for s in (-1, 1):
        for y in (-.17, .21):
            limb(b, (s * 1.4, y, 0), (s * 1.34, y * .7, 2.74), .066, .052, "bark_pine", rng, .014, 9)
        for z in (.45, 1.51):
            b.box((s * 1.37, .02, z - .05), (.09, .54, .09), "wood_dark", ends="wood_end")
            # A brace under each shelf.
            b.box((s * 1.24, -.12, z - .17), (.05, .05, .36), "wood_dark", (0, s * 45, 0))
        b.box((s * 1.37, .02, 2.62), (.08, .62, .08), "wood_dark", ends="wood_end")
        b.smooth = True
        for z in (.45, 1.51):
            for k in range(3):
                hoop(b, (s * 1.385, -.165, z - .09 + k * .032), .078, .015, "rope", 10, 4)
        b.smooth = False
    for z in (.52, 1.58):
        for i, y in enumerate((-.19, -.04, .11)):
            b.box((rng.uniform(-.03, .03), y, z), (2.96 + rng.uniform(-.06, .06), .14, .062), ("wood_light", "wood_mid", "wood_mid")[i], ends="wood_end")
        # The front edge, with a nail at each end.
        b.box((0, -.265, z + .012), (2.98, .03, .1), "wood_mid", ends="wood_end")
        for s in (-1, 1):
            b.blob((s * 1.38, -.285, z + .012), .017, "metal_light", rng, 0, 0)
    # Two rows of shingles on each side of the ridge.
    for s in (-1, 1):
        with b.at((0, s * .19, 2.83), 0, (s * 30, 0)):
            for row in range(2):
                for i in range(12):
                    shift = .14 if row else 0
                    b.box((-1.6 + shift + i * .278, s * (.12 - row * .23), .014 + row * .03 + rng.uniform(0, .008)), (.262, .27, .03), "shingle" if (i + row) % 3 else "wood_dark", (s * -3, 0, rng.uniform(-2, 2)))
    limb(b, (-1.78, 0, 2.965), (1.78, 0, 2.965), .05, .046, "bark_pine", rng, .008, 9)
    # A small light at each end of the roof.
    for s in (-1, 1):
        with b.at((s * 1.62, -.34, 2.72)):
            b.smooth = True
            path(b, [(0, 0, .02), (0, 0, -.14)], .006, "rope", 5)
            b.loft([((0, 0, z), r, r, None) for z, r in ((-.13, .012), (-.15, .05), (-.17, .055))], "metal_dark", 10)
            b.loft([((0, 0, z), r, r, None) for z, r in ((-.17, .036), (-.21, .052), (-.25, .038))], "lantern", 10)
            b.loft([((0, 0, z), r, r, None) for z, r in ((-.25, .05), (-.275, .045))], "metal_dark", 10)
            b.smooth = False
    ivy(b, rng, 1.36, .34, 1.2, 2.5, y=-.2)
    ivy(b, rng, -1.38, .3, .1, 1.1, y=-.22)
    weeds(b, rng, [(-1.4, -.25), (1.45, .1), (.3, .2), (-.5, .15)], .34)


def stone(b, rng, sign=None):
    """A carved stone that turns around its middle. One side has a sign that shines; the other, a bolt."""
    points = []
    for k in range(22):
        # A rounded rectangle, a little worn.
        a = -math.pi / 2 + TAU * k / 22
        c, s = math.cos(a), math.sin(a)
        wear = rng.uniform(.985, 1.01)
        points.append((math.copysign(abs(c) ** .42, c) * .33 * wear, math.copysign(abs(s) ** .42, s) * .415 * wear))
    rows = [(1, -.058), (.93, -.088), (.83, -.088), (.8, -.074), (.76, -.074), (.73, -.088)]
    tiles = ["stone_light", "stone_mid", "stone_dark", "stone_dark", "stone_dark"]
    near = slab(b, points, rows, tiles, "stone_mid")
    far = slab(b, points, rows, tiles, "stone_mid", False)
    b.smooth = True
    for i in range(len(points)):
        n = (i + 1) % len(points)
        b.face((far[i], far[n], near[n], near[i]), "stone_dark")
    b.smooth = False
    y, high = -.088, -.122
    if sign == "moon":
        turns = 13
        outer = [(math.cos(a) * .205, math.sin(a) * .205) for a in (math.radians(48 + 264 * k / (turns - 1)) for k in range(turns))]
        inner = [(math.cos(a) * .168 + .09, math.sin(a) * .168) for a in (math.radians(66 + 228 * k / (turns - 1)) for k in range(turns))]
        ridge = [((o[0] * .52 + i[0] * .48), (o[1] * .52 + i[1] * .48)) for o, i in zip(outer, inner)]
        lines = [[b.vert((x - .02, depth, z)) for x, z in line] for line, depth in ((outer, y), (ridge, high), (inner, y))]
        for r in range(2):
            for i in range(turns - 1):
                b.face((lines[r][i], lines[r][i + 1], lines[r + 1][i + 1], lines[r + 1][i]), "lantern")
    elif sign == "star":
        middle = b.vert((0, high - .012, 0))
        ring = [b.vert((math.sin(TAU * k / 10) * (.245 if k % 2 == 0 else .112), y, math.cos(TAU * k / 10) * (.245 if k % 2 == 0 else .112))) for k in range(10)]
        for i in range(10):
            b.face((middle, ring[(i + 1) % 10], ring[i]), "lantern" if i % 2 else "eye_glow")
    elif sign == "leaf":
        # Two halves that fall away from a vein, a stem that curls and three veins on each side.
        side = [(.02, -.2), (.105, -.15), (.158, -.06), (.15, .04), (.095, .14), (.04, .21), (0, .27)]
        spine = [b.vert((0, high if k < 6 else y, z)) for k, (_x, z) in enumerate(side)]
        for s in (-1, 1):
            edge = [b.vert((x * s, y, z)) for x, z in side[:-1]] + [spine[-1]]
            for i in range(6):
                quad = [spine[i], edge[i], edge[i + 1], spine[i + 1]] if s > 0 else [spine[i + 1], edge[i + 1], edge[i], spine[i]]
                quad = list(dict.fromkeys(quad))
                b.face(quad, "spore" if s > 0 else "eye_green")
            for k, (reach, low) in enumerate(((.085, -.13), (.1, -.03), (.075, .07))):
                b.box((s * reach * .55, high + .008, low + reach * .4), (reach, .008, .012), "stone_dark", (0, -s * 36, 0))
        path(b, [(0, high + .02, -.2), (.012, high + .02, -.25), (.045, high + .02, -.285)], .011, "spore", 6)
    # The same bolt as in the logo, on the side that is seen first.
    bolt = [(.05, .25), (-.13, -.03), (-.02, -.03), (-.06, -.25), (.13, .05), (.02, .05)]
    for scale, depth, tile in ((1.22, -.09, "stone_dark"), (1, -.112, "stone_light")):
        ids = [b.vert((-x * scale, -depth, z * scale)) for x, z in bolt]
        for tri in ((0, 1, 5), (1, 2, 5), (5, 2, 4), (2, 3, 4)):
            b.face([ids[t] for t in tri], tile)
    for _ in range(4):
        x = rng.uniform(-.26, .26)
        b.blob((x, rng.uniform(-.04, .04), .405), (rng.uniform(.05, .09), .07, .026), ["moss", "leaf_mid"], rng, .16, 0)


# ---- Trivia: the books ----------------------------------------------------------------------------------
def book(b, wide, deep, high, tile, trim="paint_yellow"):
    """A bound book lying down, with its spine to the left and its pages to the right."""
    cover = .026
    b.box((.02, 0, high / 2), (wide - .08, deep - .07, high - cover * 1.6), "paper")
    for k in range(3):
        b.box((.02, 0, high * (.3 + .2 * k)), (wide - .076, deep - .066, .007), "bandage")
    for z in (cover / 2, high - cover / 2):
        b.box((.01, 0, z), (wide, deep, cover), tile)
    b.smooth = True
    b.loft([((-wide / 2 + .02, s * deep / 2, high / 2), high * .36, high / 2, None) for s in (-1, 1)], tile, 14)
    for k in (-.36, -.18, .18, .36):
        b.loft([((-wide / 2 + .02, k * deep + s * .017, high / 2), high * .36 + .012, high / 2 + .01, None) for s in (-1, 1)], trim, 14)
    b.smooth = False
    # Metal on the corners of the lid.
    for s in (-1, 1):
        b.box((wide / 2 - .055, s * (deep / 2 - .055), high + .001), (.13, .13, .012), trim)
    b.box((.05, 0, high + .001), (wide * .4, deep * .36, .01), trim)
    b.box((.05, 0, high + .004), (wide * .36, deep * .3, .01), tile)


def books(b, rng):
    """A tower of big books, for an owl to stand on."""
    z = 0
    for wide, deep, high, turn, tile, trim in ((1.15, .86, .2, 8, "paint_teal", "paint_yellow"), (1.02, .78, .15, -14, "label", "bandage"), (.96, .72, .19, 19, "leather", "paint_yellow"), (.84, .64, .13, -6, "jacket", "scarf"), (.78, .6, .17, 27, "plaid_green", "paint_yellow")):
        with b.at((0, 0, z), turn):
            book(b, wide, deep, high, tile, trim)
            if tile in ("label", "jacket"):
                b.box((wide / 2 - .02, -deep / 2 + .02, high * .3), (.05, .012, high * 1.15), "rag_red" if tile == "jacket" else "scarf", (0, 0, 12))
        z += high
    # Candles that have dripped over their dish.
    for x, y, high in ((.8, -.42, .3), (.98, -.2, .19), (1.02, -.46, .12)):
        b.smooth = True
        b.loft([((x, y, h), r, r, None) for h, r in ((0, .1), (.012, .12), (.03, .125), (.022, .07))], "metal_mid", 14)
        b.loft([((x, y, h), r, r, None) for h, r in ((.015, .066), (high * .5, .058), (high - .012, .056), (high, .044))], "bandage", 12)
        for k in range(4):
            a = rng.random() * TAU
            b.blob((x + math.cos(a) * .056, y + math.sin(a) * .056, high - rng.uniform(.03, .1)), (.013, .013, rng.uniform(.03, .06)), "bandage", rng, 0, 0)
        path(b, [(x, y, high - .01), (x + .004, y, high + .03)], .006, "rubber", 5)
        b.smooth = False
        drop(b, (x + .004, y, high + .012), .16, .034, (.012, 0), 9, 8, .012)
    # An open one, with its pages in a curve.
    with b.at((-.9, -.4, .012), 24):
        for s in (-1, 1):
            b.box((s * .2, 0, .012), (.42, .56, .022), "leather")
            b.smooth = True
            rows = [[b.vert((s * x, y, h)) for y in (-.255, .255)] for x, h in ((0, .045), (.06, .088), (.16, .094), (.28, .07), (.385, .05))]
            for i in range(4):
                quad = (rows[i][0], rows[i + 1][0], rows[i + 1][1], rows[i][1])
                b.face(quad if s > 0 else quad[::-1], "paper")
            b.smooth = False
            b.box((s * .386, 0, .035), (.008, .51, .03), "bandage")
            b.box((s * .2, -.25, .046), (.36, .012, .05), "bandage")
            for k in range(6):
                b.box((s * .215, -.19 + k * .075, .0905 - abs(.2 - .16) * .2), (.24 - (k % 3) * .05, .014, .004), "rag_grey", (0, s * 10, 0))
        b.box((.03, -.26, .06), (.03, .16, .006), "rag_red", (24, 0, 0))


# ---- ¿Qué prefieres?: the doors ---------------------------------------------------------------------------
def door(b, rng, warm=True):
    """A door with nothing behind it but light. Its leaf is another model, because it moves."""
    paint, light = ("paint", "lantern") if warm else ("shingle_blue", "spore")
    wall, pale = ("cobble", "stone_light") if warm else ("stone_dark", "stone_mid")
    steps(b, 0, -.62, 1.7, 2, "stone_mid" if warm else "stone_dark", .1)
    for s in (-1, 1):
        for k in range(6):
            b.box((s * (.68 + .022 * (k % 2)), 0, .2 + .4 * k + .2), (.27, .44, .385), wall, taper=.96)
        # Foot and head of the pillar, and a moulding along the opening.
        b.box((s * .68, 0, .26), (.36, .54, .13), pale)
        b.box((s * .68, 0, 2.54), (.36, .54, .1), pale)
        b.box((s * .545, -.03, 1.4), (.05, .4, 2.3), pale)
    for k in range(9):
        a = math.pi * (k + .5) / 9
        key = k == 4
        b.box((math.cos(a) * .7, 0, 2.6 + math.sin(a) * .54), (.34 if key else .29, .52 if key else .45, .265 if key else .25), pale if key else wall, (0, -math.degrees(a) + 90, 0), taper=1.14)
    b.smooth = True
    path(b, [(math.cos(math.pi * k / 12) * .55, -.2, 2.56 + math.sin(math.pi * k / 12) * .4) for k in range(13)], .036, pale, 7)
    b.smooth = False
    # The sign over each one: a sun and a flake of ice.
    with b.at((0, -.285, 3.16)):
        if warm:
            b.smooth = True
            b.blob((0, 0, 0), (.062, .03, .062), light, rng, 0, 1)
            b.smooth = False
            for k in range(8):
                a = TAU * k / 8
                b.box((math.cos(a) * .1, 0, math.sin(a) * .1), (.05, .018, .02), light, (0, -math.degrees(a), 0), taper=.5)
        else:
            for k in range(6):
                a = TAU * k / 6 + math.pi / 6
                b.box((math.cos(a) * .055, 0, math.sin(a) * .055), (.11, .018, .017), light, (0, -math.degrees(a), 0))
                for s in (-1, 1):
                    c = a + s * .45
                    b.box((math.cos(c) * .085, 0, math.sin(c) * .085), (.036, .016, .012), light, (0, -math.degrees(a + s * 1.0), 0))
    # The light, brighter towards its middle.
    for scale, y, tile in ((1, .1, "flame" if warm else light), (.86, .092, light)):
        b.box((0, y, .2 + 1.18), (1.1 * scale, .01, 2.36), tile)
        middle = b.vert((0, y - .006, 2.54))
        arc = [b.vert((math.cos(math.pi * k / 14) * .55 * scale, y - .006, 2.54 + math.sin(math.pi * k / 14) * .4 * scale)) for k in range(15)]
        for i in range(14):
            b.face((middle, arc[i], arc[i + 1]), tile)
    # A lamp on an arm of iron, on the side where the leaf does not reach.
    side = 1 if warm else -1
    with b.at((side * .72, -.24, 2.06)):
        b.smooth = True
        path(b, [(0, .02, 0), (0, -.12, .06), (0, -.24, .05), (0, -.28, 0)], .015, "metal_dark", 7)
        path(b, [(0, -.28, 0), (0, -.28, -.05)], .007, "metal_light", 5)
        b.loft([((0, -.28, z), r, r, None) for z, r in ((-.04, .014), (-.07, .07), (-.09, .075))], "metal_dark", 12)
        b.loft([((0, -.28, z), r, r, None) for z, r in ((-.09, .046), (-.15, .066), (-.21, .046))], light, 12)
        b.loft([((0, -.28, z), r, r, None) for z, r in ((-.21, .068), (-.235, .06))], "metal_dark", 12)
        b.smooth = False
    if warm:
        ivy(b, rng, .78, .3, .3, 1.9, y=-.25)
        ivy(b, rng, -.8, .32, 1.7, 3.0, y=-.25)
    else:
        for x, z, tilt, size in ((-.78, 1.9, 18, 1), (-.6, 2.92, -30, 1.1), (.74, .9, -12, .9), (-.7, 1.2, 8, .7), (.45, 3.08, 24, .9), (-.8, .55, -20, .8)):
            with b.at((x, -.24, z), 0, (62, tilt)):
                b.loft([((0, 0, 0), .05 * size, .05 * size, None), ((0, 0, .13 * size), .042 * size, .042 * size, None), ((0, 0, .34 * size), .004, .004, None)], ["eye", "spore"], 6)
    weeds(b, rng, [(-.98, -.1), (1.0, 0), (.92, -.32), (-.9, .2)], .4)


def leaf(b, rng, warm=True):
    """The leaf of a door, closed. It turns around its hinge, which is the origin: boards cut in an arch, straps of iron and a ring to knock with."""
    way, paint, other, metal = (1, "paint", "wood_red", "paint_yellow") if warm else (-1, "shingle_blue", "wood_blue", "metal_light")
    for i in range(5):
        x = (i + .5) / 5
        high = 2.34 + .38 * math.sin(math.pi * x)
        b.box((way * 1.06 * x, 0, high / 2), (.205, .075, high - .02), paint if i % 2 else other)
    for h in (.36, 1.2, 2.02):
        for y in (-.05, .05):
            b.box((way * .5, y, h), (.92, .026, .1), "metal_dark")
            b.box((way * .97, y, h), (.07, .026, .07), "metal_dark", (0, 45, 0))
            for k in range(4):
                b.blob((way * (.1 + k * .26), y * 1.36, h), .019, "metal_light", rng, 0, 0)
        b.smooth = True
        path(b, [(0, 0, h - .09), (0, 0, h + .09)], .042, "metal_mid", 9)
        b.smooth = False
    b.smooth = True
    b.blob((way * .9, -.075, 1.42), (.045, .03, .045), metal, rng, 0, 1)
    hoop(b, (way * .9, -.1, 1.34), .08, .014, metal, 16, 5, True)
    b.smooth = False


def page(b, rng):
    """A loose page that bends in the air, with its lines of ink on both sides."""
    for way in (1, -1):
        off = way * .0015
        for part in range(4):
            x0, x1 = -.13 + part * .065, -.065 + part * .065
            h0, h1 = (.035 * math.sin((x + .13) / .26 * math.pi) for x in (x0, x1))
            quad = [b.vert(p) for p in ((x0, -.18, h0 + off), (x1, -.18, h1 + off), (x1, .18, h1 + off), (x0, .18, h0 + off))]
            b.face(quad if way > 0 else quad[::-1], "paper")
        for k in range(5):
            y, wide = .12 - k * .055, .17 - (k % 3) * .04
            quad = [b.vert(p) for p in ((-wide / 2, y - .008, .036 + off * 2), (wide / 2, y - .008, .036 + off * 2), (wide / 2, y + .008, .036 + off * 2), (-wide / 2, y + .008, .036 + off * 2))]
            b.face(quad if way > 0 else quad[::-1], "rag_grey")


PLACES = {
    "Hub_Campfire": campfire, "Hub_Flame_A": lambda b, r: flame(b, r, "A"), "Hub_Flame_B": lambda b, r: flame(b, r, "B"), "Hub_Flame_C": lambda b, r: flame(b, r, "C"),
    "Hub_Piano": piano, "Hub_Key_White": white_key, "Hub_Key_Black": black_key, "Hub_Rack": rack,
    "Hub_Stone_Moon": lambda b, r: stone(b, r, "moon"), "Hub_Stone_Star": lambda b, r: stone(b, r, "star"), "Hub_Stone_Leaf": lambda b, r: stone(b, r, "leaf"),
    "Hub_Books": books, "Hub_Page": page, "Hub_Leaf_Warm": leaf, "Hub_Leaf_Cold": lambda b, r: leaf(b, r, False), "Hub_Door_Warm": door, "Hub_Door_Cold": lambda b, r: door(b, r, False),
}
