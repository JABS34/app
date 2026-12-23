"""
What tells the survivor that somebody else lives in the forest: signs made with sticks, skulls and candles,
a swing that nobody pushes, and the Watcher, who only looks. There is no blood in any of them.
"""
import math

from mathutils import Vector

TAU = 2 * math.pi


def path(b, points, tile, sides=6):
    """A limb through several points: (position, thickness)."""
    b.loft([(Vector(p), r, r, None) for p, r in points], tile, sides, caps=False)


def skull(b, rng, wide=1.0, tile="bone"):
    """Skull of a deer that looks towards -Y, with its base at the origin."""
    b.smooth = True
    b.loft([((0, .13, .10), .03, .03, None), ((0, .10, .11), .105 * wide, .10, None), ((0, .0, .10), .12 * wide, .11, None), ((0, -.12, .05), .085 * wide, .085, None),
            ((0, -.26, -.04), .055 * wide, .055, None), ((0, -.36, -.10), .05 * wide, .035, None), ((0, -.385, -.115), .02, .015, None)], tile, 9)
    b.smooth = False
    for s in (-1, 1):
        b.blob((s * .088 * wide, -.075, .105), (.036, .042, .042), "rubber", rng, .05, 1)      # sockets
        b.blob((s * .02, -.365, -.085), (.012, .03, .02), "rubber", rng, 0, 0)                  # nose
        b.tube((s * .035, -.22, -.075), (s * .03, -.34, -.135), .012, .008, tile, 4)            # teeth


def antlers(b, rng, size, tile="bone", tips=4):
    for s in (-1, 1):
        points = [Vector((s * .07, .03, .19)), Vector((s * .22, .10, .42)) * size, Vector((s * .42, .07, .66)) * size, Vector((s * .46, -.02, .98)) * size, Vector((s * .36, -.08, 1.24)) * size]
        points[0] = Vector((s * .07, .03, .17))
        path(b, [(p, .032 * (1 - .19 * i)) for i, p in enumerate(points)], tile, 5)
        for k in range(tips):
            at = k / tips * 3.2 + .7
            i = int(at)
            root = points[i].lerp(points[min(i + 1, 4)], at - i)
            way = Vector((s * (.75 if k % 2 else -.45), rng.uniform(-.3, .1), rng.uniform(.6, .9))).normalized()
            path(b, [(root, .018), (root + way * .13 * size, .013), (root + (way + Vector((0, 0, .5))).normalized() * rng.uniform(.24, .36) * size, .003)], tile, 4)


def stick_man(b, rng, top, size):
    """A little figure of tied sticks that hangs from a rope."""
    x, y, z = top
    drop = rng.uniform(.25, .5)
    b.tube((x, y, z), (x, y, z - drop), .008, .008, "rope", 3)
    with b.at((x, y, z - drop), rng.uniform(-50, 50), (0, rng.uniform(-7, 7))):
        def stick(a, c, r=.024):
            b.tube((a[0] * size, 0, a[1] * size), (c[0] * size, rng.uniform(-.02, .02), c[1] * size), r, r * .7, "bark_grey", 4)
        stick((0, .02), (0, -.42), .03)
        stick((-.26, -.10), (.26, -.15))
        stick((0, -.38), (-.17, -.74))
        stick((0, -.38), (.17, -.74))
        # The head is a hoop of twigs.
        ring = [Vector((math.cos(a) * .085 * size, 0, (.10 + math.sin(a) * .1) * size)) for a in [TAU * k / 7 for k in range(8)]]
        for p, q in zip(ring, ring[1:]):
            b.tube(p, q, .015, .015, "bark_grey", 4)
        b.box((0, 0, -.13 * size), (.07, .06, .06), "rope", (0, 45, 0))


def candle(b, rng, x, y, height):
    b.tube((x, y, -.01), (x, y, height), .042, .036, "paper", 7, cap_tile="paper")
    b.blob((x, y, .01), (.075, .07, .02), "paper", rng, .2, 0)
    b.blob((x, y, height + .055), (.017, .017, .05), "flame", rng, 0, 0)


def effigy(b, rng):
    """Three crossed poles with little figures of sticks."""
    start = b.here()
    path(b, [((-1.25, 0, -.1), .07), ((-1.12, .04, 1.3), .055), ((-1.2, -.02, 2.75), .03)], "bark_dark")
    path(b, [((1.2, .05, -.1), .075), ((1.3, 0, 1.2), .06), ((1.12, .06, 2.6), .03)], "bark_dark")
    path(b, [((-1.5, .02, 2.42), .035), ((0, -.03, 2.52), .045), ((1.55, .05, 2.36), .028)], "bark_dark")
    for s in (-1, 1):
        for k in range(4):
            b.tube((s * 1.2, -.07 + k * .012, 2.36 + k * .045), (s * 1.12, .08, 2.40 + k * .045), .013, .013, "rope", 4)
        # Broken twigs that nobody cut.
        path(b, [((s * 1.16, 0, 1.75), .022), ((s * 1.42, .06, 2.0), .014), ((s * 1.5, .02, 2.26), .003)], "bark_dark", 4)
    b.ground_shade(start, .5, .6)
    hung = b.here()
    for x, size in ((-.72, .85), (-.02, 1.15), (.66, .95)):
        stick_man(b, rng, (x, 0, 2.48), size)
    b.tube((.36, 0, 2.48), (.36, 0, 1.95), .007, .007, "rope", 3)
    b.blob((.36, 0, 1.9), (.07, .06, .08), "bone", rng, .1, 1)
    b.breeze(hung, .03, 1.4, 2.4, 1, .5)
    b.solid((-1.2, 0, 1.2), (.2, .2, 2.4))
    b.solid((1.2, 0, 1.2), (.2, .2, 2.4))


def totem(b, rng):
    """A stake with the skull of a deer, rags and bones around."""
    path(b, [((0, 0, -.1), .085), ((.03, .02, .9), .07), ((-.02, 0, 1.72), .055)], "bark_dark", 7)
    b.tube((-.46, 0, 1.36), (.5, .03, 1.44), .028, .02, "bark_dark", 5)
    with b.at((0, -.05, 1.72), 0, (-8, rng.uniform(-6, 6))):
        skull(b, rng, 1.15)
        antlers(b, rng, .82, "bark_grey")
    hung = b.here()
    for x, tile in ((-.42, "rag_red"), (-.2, "rag_grey"), (.24, "rag_red"), (.44, "rag_brown")):
        long = rng.uniform(.4, .75)
        b.box((x, -.03, 1.4 - long / 2), (.09, .012, long), tile, (rng.uniform(-5, 5), rng.uniform(-6, 6), 0), .8)
    for x in (-.32, .1, .34):
        b.tube((x, 0, 1.38), (x, -.01, 1.05), .006, .006, "rope", 3)
        b.box((x, -.01, .98), (.045, .012, .17), "feather", (0, rng.uniform(-14, 14), 0), .4)
    b.breeze(hung, .04, .6, 1.4, 1, .5)
    for k in range(9):
        a = TAU * k / 9 + rng.uniform(-.2, .2)
        b.blob((math.cos(a) * .5, math.sin(a) * .5, .05), (.12, .11, .09), ("stone_dark", "stone_mid"), rng, .2, 0)
    for k in range(5):
        a, reach = rng.uniform(0, TAU), rng.uniform(.2, .38)
        spot = Vector((math.cos(a) * reach, math.sin(a) * reach, .035))
        way = Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), 0)).normalized() * .13
        b.tube(spot - way, spot + way, .018, .018, "bone", 5)
        for end in (spot - way, spot + way):
            b.blob(end, (.03, .03, .026), "bone", rng, .1, 0)
    b.solid((0, 0, 1), (.4, .4, 2))


def lone_grave(b, rng):
    """A mound far from the cemetery, a cross of sticks and a candle that somebody lit."""
    b.blob((0, -.5, .0), (.52, .98, .26), "dirt", rng, .1, 2)
    with b.at((0, .42, 0), rng.uniform(-10, 10), (rng.uniform(4, 9), rng.uniform(-11, -6))):
        path(b, [((0, 0, -.1), .055), ((.01, 0, .6), .05), ((-.01, 0, 1.18), .038)], "bark_grey")
        path(b, [((-.38, 0, .80), .03), ((0, -.02, .84), .04), ((.36, 0, .78), .026)], "bark_grey")
        for k in range(4):
            b.tube((-.055, -.055, .80 + k * .022), (.055, -.055, .86 + k * .022), .011, .011, "rope", 4)
        b.box((.1, -.05, .58), (.13, .02, .34), "rag_red", (0, 8, 0), .7)
    b.smooth = True
    b.loft([((.36, -1.16, .02), .10, .13, None), ((.36, -1.15, .10), .09, .12, None), ((.36, -1.08, .2), .06, .07, None), ((.36, -1.07, .32), .07, .075, None)], "leather_dark", 7)
    b.smooth = False
    candle(b, rng, -.36, -.98, .15)
    candle(b, rng, -.24, -1.12, .09)
    for k in range(7):
        a = TAU * k / 7 + .3
        b.blob((math.cos(a) * .62, -.5 + math.sin(a) * 1.08, .03), (.11, .1, .08), ("stone_dark", "stone_mid"), rng, .2, 0)
    b.lamp((-.3, -1.0, .45), "ember", 3.6, .9)
    b.solid((0, .42, .6), (.4, .3, 1.2))


def ring(b, rng):
    """Candles around a sign of bones on burnt ground."""
    b.loft([((0, 0, -.02), 1.5, 1.5, None), ((0, 0, .012), 1.36, 1.36, None)], "paint_burnt", 16, cap_tile="paint_burnt")
    for k in range(9):
        a = TAU * k / 9
        candle(b, rng, math.cos(a) * 1.22, math.sin(a) * 1.22, rng.uniform(.10, .30))
        if k % 2:
            b.blob((math.cos(a + .35) * 1.3, math.sin(a + .35) * 1.3, .04), (.12, .1, .09), ("stone_dark", "stone_mid"), rng, .2, 0)
    corners = [Vector((math.cos(TAU * k / 5 + .31) * .98, math.sin(TAU * k / 5 + .31) * .98, .03)) for k in range(5)]
    for k in range(5):
        b.tube(corners[k], corners[(k + 2) % 5], .022, .016, "bark_grey", 4)
    with b.at((0, .08, .06), 18):
        skull(b, rng, 1.0)
        antlers(b, rng, .6, "bone", 3)
    b.lamp((0, 0, .7), "ember", 5, 1.3)
    b.solid((0, 0, .15), (.5, .6, .3))


def swing(b, rng):
    """A dead tree with one long branch. The seat is another model, because it moves on its own."""
    b.smooth = True
    path(b, [((-1.7, 0, -.1), .30), ((-1.62, .05, .9), .21), ((-1.75, 0, 1.9), .18), ((-1.5, -.02, 2.8), .15), ((-1.15, .02, 3.7), .1), ((-1.3, .1, 4.5), .04)], "bark_dark", 8)
    path(b, [((-1.58, 0, 2.55), .13), ((-.8, .02, 2.98), .11), ((.2, 0, 3.02), .085), ((1.05, .05, 2.86), .06), ((1.5, .02, 3.05), .02)], "bark_dark", 7)
    for root, way, reach in (((-1.2, 0, 3.6), (.8, .3, .5), 1.0), ((-1.25, .05, 4.0), (-.9, -.2, .35), .9), ((-1.72, 0, 1.95), (-.8, .4, .35), .85), ((.9, .04, 2.9), (.5, -.6, .7), .5)):
        root, way = Vector(root), Vector(way).normalized()
        middle = root + way * reach * .55 + Vector((0, 0, .1))
        path(b, [(root, .055), (middle, .035), (middle + (way + Vector((0, 0, -.5))) * reach * .45, .006)], "bark_dark", 5)
        path(b, [(middle, .024), (middle + (way * .5 + Vector((.2, -.3, .5))) * reach * .4, .004)], "bark_dark", 4)
    for k in range(6):
        a = TAU * k / 6 + .2
        path(b, [((-1.7 + math.cos(a) * .16, math.sin(a) * .16, .34), .12), ((-1.7 + math.cos(a) * .42, math.sin(a) * .42, .08), .08), ((-1.7 + math.cos(a) * .85, math.sin(a) * .85, -.05), .02)], "bark_dark", 5)
    b.smooth = False
    b.ground_shade(0, .8, .55)
    b.mark("swing", (.28, 0, 2.94))
    b.mark("perch", (-1.3, .1, 4.5))
    b.solid((-1.68, 0, 1.4), (.55, .55, 2.8))


def swing_seat(b, rng):
    """Its origin is where the ropes are tied."""
    for s in (-1, 1):
        b.tube((s * .27, 0, 0), (s * .25, 0, -2.4), .014, .014, "rope", 4)
        b.box((s * .27, 0, -.02), (.07, .2, .09), "rope")
        b.box((s * .25, 0, -2.47), (.05, .05, .06), "rope")
    b.box((0, 0, -2.42), (.66, .24, .04), "wood_grey", (0, 3, 0), ends="wood_end")


def watcher(b, rng):
    """Taller than a door, thinner than a man, with the head of a deer. Its eyes are drawn by the game."""
    b.smooth = True
    # Legs like two roots, and a body that is almost only ribs under the cloak.
    for s in (-1, 1):
        path(b, [((s * .13, -.16, .0), .03), ((s * .12, .02, .07), .045), ((s * .16, -.06, .72), .038), ((s * .10, .06, 1.3), .055)], "bark_dark", 6)
    b.loft([((0, .05, 1.05), .13, .10, None), ((0, .08, 1.5), .15, .12, None), ((0, .13, 2.0), .22, .15, None), ((0, .13, 2.36), .30, .16, None),
            ((0, .06, 2.58), .19, .15, None), ((0, -.06, 2.72), .08, .08, None)], ("rubber", "rubber", "wood_burnt", "rubber", "rubber"), 9)
    b.smooth = False
    # What is left of the cloak hangs in strips, each one torn at its own height.
    for k in range(17):
        a = TAU * k / 17 + rng.uniform(-.1, .1)
        long = rng.uniform(.75, 1.45) if math.sin(a) > -.3 else rng.uniform(.35, .85)
        with b.at((math.cos(a) * .19, .07 + math.sin(a) * .15, 1.66), math.degrees(a) + 90):
            b.box((0, 0, -long / 2), (rng.uniform(.03, .06), .015, long), ("wood_burnt", "rubber")[k % 2], (rng.uniform(-9, -3), rng.uniform(-5, 5), 0), 2.6)
    for k in range(13):
        a = TAU * k / 13 + rng.uniform(-.1, .1)
        long = rng.uniform(.35, .85)
        with b.at((math.cos(a) * .27, .10 + math.sin(a) * .15, 2.44), math.degrees(a) + 90):
            b.box((0, 0, -long / 2), (rng.uniform(.03, .06), .015, long), ("rubber", "wood_burnt")[k % 2], (rng.uniform(-15, -7), rng.uniform(-5, 5), 0), 2.8)
    # Dead branches that grow from its back.
    for s, x, reach in ((-1, .16, .62), (1, .2, .5), (-1, .06, .4), (1, .08, .74)):
        root = Vector((s * x, .2, 2.3))
        middle = root + Vector((s * reach * .45, .16, reach * .5))
        path(b, [(root, .03), (middle, .02), (middle + Vector((s * reach * .15, .05, reach * .55)), .003)], "bark_dark", 4)
        path(b, [(middle, .013), (middle + Vector((s * reach * .4, .02, reach * .1)), .002)], "bark_dark", 3)
    for s in (-1, 1):                            # arms that reach below the knees, and fingers like twigs
        shoulder, elbow, wrist = Vector((s * .31, .04, 2.4)), Vector((s * .5, .10, 1.62)), Vector((s * .43, -.12, .92))
        path(b, [(shoulder, .055), (shoulder.lerp(elbow, .5) + Vector((s * .03, .02, 0)), .042), (elbow, .045), (elbow.lerp(wrist, .5), .032), (wrist, .034)], "bark_dark", 6)
        for f in range(4):
            root = wrist + Vector((s * (f - 1.5) * .022, (f - 1.5) * .03, -.02))
            knuckle = root + Vector((s * (.02 + .035 * (f - 1)), -.05 - .015 * f, -.2))
            path(b, [(root, .016), (knuckle, .014), (knuckle + Vector((-s * .02, -.05, -.24)), .003)], "bark_dark", 4)
    with b.at((0, -.13, 2.68), 0, (10, 5)):
        skull(b, rng, 1.3)
        antlers(b, rng, 1.05, "bark_grey", 5)


OMENS = {
    "Omen_Effigy": effigy, "Omen_Totem": totem, "Omen_Grave": lone_grave, "Omen_Ring": ring, "Omen_Swing": swing, "Omen_Swing_Seat": swing_seat, "Omen_Watcher": watcher,
}
