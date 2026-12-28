"""
The road of the piano: the eight landscapes that it crosses. The camera runs along it and only sees a narrow strip at
each side, so what matters stands near the road or rises over it.

    Road_<Place>_A, _B, _C   eighteen metres of one side. The road is at -Y and the ground goes away towards +Y.
    Road_<Place>_Over        what crosses over the road, three metres of it at each side of the middle.
    Road_<Place>_Far         what closes the view, always at the same distance from the camera.

Metres, Z up. Every piece is painted with the sheet of the road, and what grows sways with the wind.
"""
import math
from mathutils import Vector
from atlas import ROAD
from hub import path
from nature import GREEN, around, broadleaf, cluster, fern, grass, pine, volume
from shapes import Builder, seeded

TAU = 2 * math.pi
LONG, DEEP = 18.0, 30.0
HALF = LONG / 2


# ---- Pieces ------------------------------------------------------------------------------------------
def grown(b, function, position, turn=0.0, scale=1.0, swap=None):
    """Something that grows, made apart and then planted here."""
    plant = Builder(sheet=ROAD)
    plant.swap = swap or {}
    function(plant)
    b.merge(plant, position, turn, scale)


def ground(b, tiles, height, rows=(0, .5, 2.5, 6, 11, 18, DEEP), columns=6, skirt="stone_dark", deep=6.0):
    """The strip of land of a piece. Its height is free inside and depends only on the distance at both ends, so that any piece follows any other."""
    b.smooth, ids = True, []
    for y in rows:
        line = []
        for i in range(columns + 1):
            x = -HALF + LONG * i / columns
            line.append(b.vert((x, y, height(x * .999, y))))
        ids.append(line)
    for r in range(len(rows) - 1):
        for i in range(columns):
            b.face((ids[r][i], ids[r][i + 1], ids[r + 1][i + 1], ids[r + 1][i]), tiles[min(r, len(tiles) - 1)], [(0, 0), (1, 0), (1, 1), (0, 1)])
    b.smooth = False
    # The cut of the land, which is seen where it ends over the sea.
    for x, way in ((0, -1), (columns, 1)):
        for r in range(len(rows) - 1):
            a, c = b.verts[ids[r][x]], b.verts[ids[r + 1][x]]
            quad = [b.vert(b.frame.inverted() @ p) for p in (a, c, Vector((c.x, c.y, -deep)), Vector((a.x, a.y, -deep)))]
            b.face(quad if way < 0 else quad[::-1], skirt)
    for i in range(columns):
        a, c = b.verts[ids[0][i]], b.verts[ids[0][i + 1]]
        b.face([b.vert(b.frame.inverted() @ p) for p in (Vector((a.x, a.y, -deep)), Vector((c.x, c.y, -deep)), c, a)], skirt)


def rolling(rng, size, calm=1.5):
    """Soft bumps that die at the ends of the piece and by the road."""
    a, c, d, e = (rng.uniform(0, TAU) for _ in range(4))
    def height(x, y):
        edge = max(0, 1 - (x / HALF) ** 4) * min(1, max(0, y - .4) / calm)
        return -.05 + size * edge * (.5 + .5 * math.sin(x * .55 + a + y * .23) * math.cos(y * .41 + c)) + edge * size * .25 * math.sin(x * 1.3 + d) * math.sin(y * 1.1 + e)
    return height


def wall(b, start, end, low, high, tile, cell=5.0):
    """A wall in squares that repeat its picture, so that every window has the same size. Its front is on the right of the way."""
    start, end = Vector((*start, 0)), Vector((*end, 0))
    across, up = max(1, round((end - start).length / cell)), max(1, round((high - low) / cell))
    for i in range(across):
        for k in range(up):
            a, c = start.lerp(end, i / across), start.lerp(end, (i + 1) / across)
            z0, z1 = low + (high - low) * k / up, low + (high - low) * (k + 1) / up
            b.face([b.vert((p.x, p.y, z)) for p, z in ((a, z0), (c, z0), (c, z1), (a, z1))], tile, [(0, 0), (1, 0), (1, 1), (0, 1)])


def tower(b, x, y, wide, deep, high, tile, low=0.0, cap="roof"):
    """A building with windows all around but at its back, that nobody sees."""
    x0, x1, y1 = x - wide / 2, x + wide / 2, y + deep
    wall(b, (x0, y), (x1, y), low, high, tile)
    wall(b, (x1, y), (x1, y1), low, high, tile)
    wall(b, (x0, y1), (x0, y), low, high, tile)
    b.box((x, y + deep / 2, high + .12), (wide + .3, deep + .3, .34), cap)


def lamp_post(b, x, y, height=5.2, tile="metal_dark", glow="lantern", arm=1.3):
    """A street lamp that leans over the road."""
    path(b, [(x, y, 0), (x, y, height * .82), (x, y - arm * .35, height * .97), (x, y - arm, height)], [.09, .06, .05, .045], tile, 6)
    b.box((x, y - arm - .12, height - .05), (.3, .56, .12), tile)
    b.box((x, y - arm - .12, height - .14), (.22, .46, .08), glow)
    b.tube((x, y, 0), (x, y, .5), .15, .11, tile, 7)


def garland(b, start, end, sag, bulbs, tiles, wire="metal_dark", size=.13):
    """A string of lights between two points."""
    a, z = Vector(start), Vector(end)
    points = [a.lerp(z, i / 8) - Vector((0, 0, sag * 4 * (i / 8) * (1 - i / 8))) for i in range(9)]
    path(b, points, .025, wire, 3, caps=False)
    for i in range(bulbs):
        t = (i + .5) / bulbs
        p = a.lerp(z, t) - Vector((0, 0, sag * 4 * t * (1 - t) + size))
        b.box(p, (size, size, size * 1.5), tiles[i % len(tiles)], (0, 0, 45), .5)


def stone(b, rng, x, y, size, tones=("stone_dark", "stone_mid", "stone_light"), detail=1, z=0.0):
    b.blob((x, y, z + size[2] * .4), size, list(tones), rng, .15, detail, floor=z - .4)


# ---- The city, at night -------------------------------------------------------------------------------
def city(b, rng, kind):
    ground(b, ("pavement", "asphalt", "asphalt"), lambda x, y: .16 if y < 3.2 else .12, rows=(0, 3.2, 10, DEEP), columns=4, skirt="asphalt")
    walls = [("facade_blue", "facade_plum", "facade_teal"), ("facade_teal", "facade_blue", "facade_plum"), ("facade_plum", "facade_teal", "facade_blue")][kind]
    plan = [((-6.2, 5.2, 15), (-.4, 5.6, 22), (5.9, 5.8, 11)), ((-5.6, 6.4, 10), (1.0, 5.4, 17), (6.5, 4.6, 25)), ((-6.6, 4.4, 20), (-1.2, 5.0, 12), (5.0, 7.4, 16))][kind]
    for (x, wide, high), tile in zip(plan, walls):
        y = 3.4 + rng.uniform(0, .5)
        tower(b, x, y, wide - .5, 7, high, tile, 3.4)
        # The ground floor is a shop with its light on.
        b.box((x, y + 3.5, 1.75), (wide - .5, 7, 3.5), "roof")
        b.box((x, y - .03, 1.5), (wide - 1.6, .06, 2.1), "lantern")
        for i in range(3):
            b.box((x - (wide - 1.6) / 2 + (wide - 1.6) * i / 2, y - .07, 1.5), (.12, .06, 2.2), "metal_dark")
        awning = rng.choice(("neon_pink", "neon_cyan", "cap_red", "bridge"))
        b.box((x, y - .55, 2.85), (wide - 1.2, 1.2, .1), awning if awning in ("cap_red", "bridge") else "white", (16, 0, 0))
        if awning.startswith("neon"):
            b.box((x, y - .1, 3.25), (wide - 1.8, .12, .16), awning)
        # Something on the roof: an antenna with its red light, a tank or a sign.
        what = rng.randrange(3)
        if what == 0:
            b.tube((x + wide * .2, y + 2, high), (x + wide * .2, y + 2, high + 3.4), .08, .03, "metal_light", 5)
            b.blob((x + wide * .2, y + 2, high + 3.5), .16, "neon_pink", rng, 0, 0)
        elif what == 1:
            for side in (-.7, .7):
                b.tube((x + side, y + 2, high), (x + side * .8, y + 2, high + 1.3), .07, .07, "wood_dark", 4)
            b.tube((x, y + 2, high + 1.2), (x, y + 2, high + 2.9), 1.05, 1.0, "wood_mid", 9)
            b.tube((x, y + 2, high + 2.9), (x, y + 2, high + 3.7), 1.12, .05, "roof", 9)
        else:
            b.box((x, y + .5, high + 1.1), (wide * .6, .12, 1.3), "metal_dark")
            b.box((x, y + .41, high + 1.1), (wide * .5, .06, .22), rng.choice(("neon_pink", "neon_cyan")))
            b.box((x, y + .41, high + 1.45), (wide * .34, .06, .16), "lantern")
    # Tall signs that stick out of the walls and are read from far away.
    sign, tone = [(3.4, "neon_pink"), (-2.2, "neon_cyan"), (1.6, "neon_pink")][kind]
    b.box((sign, 2.9, 7.4), (.24, 1.2, 4.6), "ebony")
    for i in range(4):
        b.box((sign, 2.9, 5.7 + i * 1.12), (.3, .74, .5 if i % 2 else .74), tone if i % 2 == 0 else "lantern")
    lamp_post(b, -7.4 + kind * 1.2, .8)
    # A tree in its pot, with small lights.
    spot = (2.4 - kind * 3.1, 1.9, .16)
    b.box((spot[0], spot[1], .46), (1.0, 1.0, .62), "stone_mid", taper=1.12)
    grown(b, lambda t: broadleaf(t, rng, 3.4, 1.15, GREEN, False, count=3), (spot[0], spot[1], .6))
    for i in range(9):
        a = i * 2.4
        b.box((spot[0] + math.cos(a) * 1.15, spot[1] + math.sin(a) * 1.15, 3.0 + .75 * math.sin(i * 1.7)), (.09, .09, .12), "lantern")


def city_over(b, rng):
    for side in (-1, 1):
        path(b, [(0, side * 4.3, 0), (0, side * 4.3, 9.6)], [.13, .08], "metal_dark", 6)
        b.blob((0, side * 4.3, 9.75), .17, "neon_cyan", rng, 0, 0)
    garland(b, (0, -4.3, 9.4), (0, 4.3, 9.4), .9, 15, ("lantern", "neon_pink", "lantern", "neon_cyan"))
    garland(b, (0, -4.3, 8.5), (0, 4.3, 8.5), .7, 13, ("neon_cyan", "lantern", "neon_pink", "lantern"))


def city_far(b, rng):
    x = -44
    while x < 44:
        wide, near = rng.uniform(5, 9), abs(x) / 44
        high = rng.uniform(13, 21) * (1.15 - .4 * near)
        tower(b, x + wide / 2, rng.uniform(0, 5), wide - .7, 5, high, rng.choice(("facade_blue", "facade_plum", "facade_teal")), 0)
        if rng.random() < .5:
            b.tube((x + wide / 2, 2, high), (x + wide / 2, 2, high + rng.uniform(2, 5)), .22, .06, "metal_dark", 4)
        x += wide
    # The tower of the piano: the tallest one, with the black keys down its front.
    tower(b, -9, -2, 8, 6, 26, "facade_plum", 0)
    for i in range(7):
        b.box((-9, -2.15, 5 + i * 3), (5.4, .2, 2.6), "ivory")
        if i % 7 not in (2, 6):
            b.box((-10.1, -2.35, 6.5 + i * 3), (3.1, .2, 1.3), "ebony")
    b.box((-9, -2.3, 26.6), (6.4, .3, .5), "neon_cyan")


# ---- The forest ---------------------------------------------------------------------------------------
def forest(b, rng, kind):
    shape = rolling(rng, 1.1)
    ground(b, ("grass_mid", "moss", "grass_dark", "grass_dark"), shape)
    spots = [((-6.4, 4.2, 12), (-1.6, 8.5, 15), (3.4, 5.0, 11), (7.2, 10.5, 14), (-7.4, 14, 16)), ((-7.2, 7.5, 15), (.4, 4.6, 12), (5.6, 7.2, 14), (-3.2, 13, 16)), ((-4.6, 5.4, 13), (6.6, 4.4, 11), (1.4, 10.5, 16), (-8, 11, 14))][kind]
    for x, y, high in spots:
        grown(b, lambda t: pine(t, rng, high, high * .27, 6, False), (x, y, shape(x, y) - .1), rng.uniform(0, 360))
    if kind == 0:
        grown(b, lambda t: broadleaf(t, rng, 7.5, 2.7, GREEN, False, count=5), (2.0, 13, shape(2, 13)))
    elif kind == 1:
        stone(b, rng, -4.2, 3.0, (1.3, 1.1, 1.0), ("stone_dark", "stone_mid", "moss"))
        stone(b, rng, -2.8, 2.6, (.6, .5, .45), ("stone_dark", "stone_mid", "moss"), 0)
        # A fallen trunk that serves as a bench, with a lantern somebody left on it.
        b.tube((2.6, 2.6, .45), (6.4, 3.2, .5), .38, .3, "bark_dark", 9)
        b.box((4.2, 2.85, 1.02), (.3, .3, .4), "lantern")
        b.box((4.2, 2.85, 1.26), (.4, .4, .08), "metal_dark")
    else:
        # A tiny door between the roots: somebody lives in this trunk.
        b.smooth = True
        b.loft([((-.6, 3.6, -.2), 1.5, 1.4, None), ((-.6, 3.6, .7), .95, .9, None), ((-.5, 3.7, 2.4), .8, .75, None), ((-.3, 3.8, 3.4), .62, .6, None)], "bark_dark", 9)
        b.smooth = False
        b.box((-.6, 2.68, .82), (.62, .16, 1.16), "wood_mid")
        b.box((-.6, 2.62, 1.62), (.3, .14, .3), "lantern", (0, 45, 0))
    for i in range(9):
        x, y = rng.uniform(-8.4, 8.4), rng.uniform(.9, 5.4)
        if i % 3 == 0:
            grown(b, lambda t: fern(t, rng, 8, .75), (x, y, shape(x, y)), 0, 1.2)
        else:
            grown(b, lambda t: grass(t, rng, 7, .62, ("grass_mid", "grass_light", "leaf_light")), (x, y, shape(x, y)), 0, 1.3)
    # Mushrooms that give light.
    for x in (-5.6 + kind, 1.2 + kind * 2):
        for i in range(3):
            at = Vector((x + rng.uniform(-.5, .5), 1.4 + rng.uniform(-.4, .5), 0))
            tall = rng.uniform(.3, .62)
            b.tube(at, at + Vector((0, 0, tall)), .06, .045, "stem", 6)
            b.blob(at + Vector((0, 0, tall)), (tall * .42, tall * .42, tall * .26), "glow_aqua", rng, .04, 0)


def forest_over(b, rng):
    # Two old trees that join their branches over the road.
    for side in (-1, 1):
        b.smooth = True
        b.loft([((0, side * 5.0, -.3), .8, .8, None), ((0, side * 4.8, 2.4), .46, .46, None), ((.2, side * 4.5, 5.6), .36, .36, None), ((0, side * 3.4, 8.2), .24, .24, None), ((0, side * 1.6, 9.4), .1, .1, None)], "bark_dark", 8)
        b.smooth = False
        grown(b, lambda t: crowned(t, rng, [((0, 0, 0), 1.5), ((1.0, -side * .9, .4), 1.1), ((-1.0, -side * 1.4, .5), 1.2), ((.2, -side * 2.6, .7), 1.0)], GREEN), (0, side * 4.3, 8.9))
    garland(b, (.3, -3.6, 8.2), (.3, 3.6, 8.2), .8, 7, ("lantern", "glow_aqua"), "bark_dark", .16)


def crowned(b, rng, balls, tones, leaves=None):
    """Clumps of leaves lit as one crown."""
    start = b.here()
    for center, radius in balls:
        cluster(b, rng, center, radius, tones, False, leaves)
    volume(b, start, (0, 0, -.6))
    low = min(p.z for p in b.verts)
    b.shade(start, lambda p: .5 + .5 * min(1, (p.z - low) / 2.2))
    for i in range(start, b.here()):
        b.wind[i], b.tremble[i] = .16, .8


def forest_far(b, rng):
    for i in range(26):
        x, y = -44 + i * 3.5 + rng.uniform(-1, 1), rng.uniform(0, 9)
        high = rng.uniform(11, 19)
        for k in range(4):
            b.boughs(high * (.12 + .22 * k), high * .23 * (1 - .2 * k), high * .36, ("pine_dark", "pine_dark", "pine_mid") if k < 2 else ("pine_dark", "pine_mid", "pine_light"), rng, 6, .3, (x, y))


# ---- The bridge over the sea --------------------------------------------------------------------------
def cable_height(x, middle):
    """How high the great cable hangs: from the top of a tower to the middle of the bridge, which is one piece away."""
    away = LONG - abs(x) if not middle else abs(x)
    return 3.4 + 11.6 * (away / LONG) ** 2


def bridge(b, rng, kind):
    b.box((0, .45, -.25), (LONG, .9, .7), "bridge")
    b.box((0, .45, -1.7), (LONG, .3, .3), "bridge")
    for i in range(7):
        b.tube((-HALF + i * 3, .45, -.6), (-HALF + i * 3 + 1.5, .45, -1.7), .09, .09, "bridge", 4)
    for z, thick in ((.72, .07), (1.12, .09)):
        b.box((0, .5, z), (LONG, thick, thick), "white")
    for i in range(12):
        b.box((-HALF + .75 + i * 1.5, .5, .62), (.08, .08, 1.05), "white")
    b.smooth = True
    points = [(x, 1.0, cable_height(x, kind == 1)) for x in (-9, -6, -3, 0, 3, 6, 9)]
    path(b, points, .17, "bridge", 7, caps=False)
    b.smooth = False
    for i in range(6):
        x = -7.5 + i * 3
        b.tube((x, 1.0, .1), (x, 1.0, cable_height(x, kind == 1)), .035, .035, "white", 4)
    if kind == 1:
        for x in (-5.5, 5.5):
            lamp_post(b, x, 1.0, 4.6, "white", "lantern", 1.2)
    else:
        # One foot of the tower goes down to the sea.
        b.box((0, 1.5, 5.2), (1.5, 1.5, 22), "bridge", taper=.8)
        b.box((0, 1.5, -5.4), (3.2, 3.4, 2.2), "stone_mid", taper=.86)
        for z in (3, 8.4, 13.4):
            b.box((0, 1.5, z), (1.7, 1.7, .3), "white")
        b.blob((0, 1.5, 16.6), .34, "neon_pink", rng, 0, 1)


def bridge_over(b, rng):
    for z, high in ((10.4, 1.0), (14.6, 1.3)):
        b.box((0, 0, z), (.9, 9.0, high), "bridge")
    for side in (-1, 1):
        b.tube((0, side * 4.2, 11), (0, side * .3, 14.1), .2, .2, "bridge", 5)
        b.tube((0, side * .3, 11), (0, side * 4.2, 14.1), .2, .2, "bridge", 5)
    garland(b, (-.6, -4.2, 10), (-.6, 4.2, 10), .5, 11, ("lantern",), "bridge", .14)


def bridge_far(b, rng):
    # Islands on the horizon and, on the nearest one, a lighthouse.
    for x, y, wide, high in ((-34, 6, 13, 5), (-17, 0, 8, 3.2), (21, 2, 10, 6), (38, 8, 14, 8)):
        b.blob((x, y, -.4), (wide, 5, high), ["stone_dark", "leaf_dark", "leaf_mid", "leaf_light"], rng, .14, 1, floor=-3)
    for i in range(6):
        b.tube((-17, -1, 2 + i * 1.6), (-17, -1, 3.6 + i * 1.6), 1.25 - i * .1, 1.15 - i * .1, "bridge" if i % 2 else "white", 10)
    b.tube((-17, -1, 11.6), (-17, -1, 13), .7, .7, "lantern", 8)
    b.tube((-17, -1, 13), (-17, -1, 14.2), 1.0, .05, "bridge", 8)


def boat(b, rng):
    b.smooth = True
    b.loft([((-2.6, 0, .5), .05, .3, None), ((-1.6, 0, .25), .62, .5, None), ((.2, 0, .15), .9, .55, None), ((2.0, 0, .3), .7, .5, None), ((2.4, 0, .35), .5, .42, None)], "white", 9)
    b.smooth = False
    b.box((.1, 0, .66), (3.6, 1.3, .1), "wood_mid")
    b.tube((0, 0, .5), (0, 0, 6.6), .07, .04, "wood_dark", 5)
    for points, tile in ((((-.15, 0, 1.2), (-2.5, 0, 1.0), (-.12, 0, 6.0)), "white"), (((.15, 0, 1.0), (2.7, .5, 1.2), (2.2, .5, 1.9), (.12, 0, 6.4)), "bridge")):
        ids = [b.vert(p) for p in points]
        b.face(ids, tile)


# ---- The mountains, under the lights of the north -----------------------------------------------------
SNOWED = {"pine_tip": "snow", "pine_light": "snow", "pine_mid": "snow_shade"}


def snow(b, rng, kind):
    shape = rolling(rng, 1.7, 2.4)
    ground(b, ("snow", "snow", "snow_shade", "snow_shade"), lambda x, y: shape(x, y) + min(4, max(0, y - 8) * .3), columns=8, skirt="ice")
    spots = [((-6.6, 5.0, 10), (-2.4, 9.0, 13), (6.4, 6.0, 11), (2.6, 13, 14)), ((-7.4, 9.0, 13), (7.6, 9.4, 12)), ((-5.8, 4.8, 9), (4.8, 8.6, 13), (-1.0, 12, 14))][kind]
    for x, y, high in spots:
        grown(b, lambda t: pine(t, rng, high, high * .28, 5, False), (x, y, shape(x, y) + min(4, max(0, y - 8) * .3) - .2), rng.uniform(0, 360), 1, SNOWED)
    if kind == 0:
        stone(b, rng, 2.2, 3.6, (1.7, 1.4, 1.2), ("stone_dark", "stone_mid", "snow", "snow"))
        stone(b, rng, 4.0, 3.0, (.8, .7, .6), ("stone_dark", "snow"), 0)
    elif kind == 1:
        cabin(b, rng, .4, 6.4)
    else:
        for x, y, high, lean in ((1.2, 3.4, 3.6, 10), (2.0, 3.0, 2.4, -14), (.4, 3.0, 1.9, 22), (2.6, 3.8, 3.0, 4), (1.5, 2.5, 1.2, -30)):
            shard(b, (x, y, -.1), high, .34 + high * .06, "ice", lean)
    # Poles with a lantern, half buried in the snow.
    for x in (-3.4 + kind * 1.3, 5.6 - kind):
        b.tube((x, .9, -.2), (x, .9, 1.9), .07, .06, "wood_dark", 5)
        b.box((x, .9, 2.06), (.3, .3, .4), "lantern")
        b.blob((x, .9, 2.32), (.28, .28, .14), "snow", rng, .05, 0)
        b.blob((x, .95, 0), (.7, .6, .3), "snow", rng, .08, 1)


def shard(b, base, high, wide, tile, lean, sides=5):
    """A crystal: a crooked column that ends in a point."""
    with b.at(base, lean * 7, (lean * .6, lean)):
        b.loft([((0, 0, 0), wide * .8, wide * .8, None), ((0, 0, high * .72), wide, wide, None), ((0, 0, high), .03, .03, None)], tile, sides)


def cabin(b, rng, x, y):
    wide, deep, high = 6.2, 4.6, 2.7
    for i in range(7):
        b.tube((x - wide / 2 - .25, y, .2 + i * .4), (x + wide / 2 + .25, y, .2 + i * .4), .21, .21, "wood_mid" if i % 2 else "wood_dark", 6)
    for side in (-1, 1):
        b.box((x + side * wide / 2, y + deep / 2, high / 2), (.3, deep, high), "wood_dark")
    b.box((x, y + deep / 2, high / 2), (wide - .2, deep - .4, high), "wood_dark")
    for at in (-1.9, 1.9):
        b.box((x + at, y - .16, 1.6), (1.2, .2, 1.05), "lantern")
        b.box((x + at, y - .28, 1.6), (.09, .08, 1.1), "wood_dark")
        b.box((x + at, y - .28, 1.6), (1.25, .08, .09), "wood_dark")
    b.box((x, y - .18, 1.1), (1.1, .2, 2.1), "bark_dark")
    # A roof with a metre of snow on it.
    for side in (-1, 1):
        b.box((x + side * 1.95, y + deep / 2, high + 1.15), (4.5, deep + 1.4, .22), "wood_dark", (0, side * 34, 0))
        b.box((x + side * 1.9, y + deep / 2, high + 1.5), (4.5, deep + 1.5, .5), "snow", (0, side * 34, 0))
    gable = [b.vert(p) for p in ((x - wide / 2, y - .02, high), (x + wide / 2, y - .02, high), (x, y - .02, high + 2.15))]
    b.face(gable, "wood_mid")
    b.box((x + 1.5, y + 3, high + 2.6), (.8, .8, 2.4), "stone_mid")
    b.box((x + 1.5, y + 3, high + 3.85), (1.0, 1.0, .25), "snow")


def snow_over(b, rng):
    # An arch of ice with its icicles.
    b.smooth = True
    points = [(0, math.cos(a) * 4.7, math.sin(a) * 9.6) for a in (math.pi * i / 12 for i in range(13))]
    b.loft([(p, .5 + .28 * abs(math.cos(i * 1.9)), .6 + .2 * abs(math.sin(i * 2.3)), None) for i, p in enumerate(points)], ["ice", "snow_shade", "ice", "ice"], 7)
    b.smooth = False
    for i in range(11):
        a = math.pi * (.2 + .6 * i / 10)
        top, long = Vector((0, math.cos(a) * 4.6, math.sin(a) * 9.5 - .3)), rng.uniform(.6, 1.7)
        b.tube(top - Vector((0, 0, long)), top, .015, .15, "ice", 5)
    for side in (-1, 1):
        b.blob((0, side * 4.8, .1), (1.6, 1.2, .9), "snow", rng, .08, 1, floor=-.3)


def snow_far(b, rng):
    for x, y, wide, high in ((-38, 12, 17, 21), (-20, 5, 14, 17), (-3, 14, 20, 27), (16, 6, 14, 18), (34, 11, 18, 23)):
        peak(b, rng, x, y, wide, high, ("stone_dark", "snow_shade", "snow", "snow"))


def peak(b, rng, x, y, wide, high, tones):
    """A mountain: rings that close towards a crooked top, darker on one face than on the next."""
    sides, rings = 9, 5
    turn, ids = rng.uniform(0, TAU), []
    for r in range(rings):
        t = r / rings
        line = []
        for s in range(sides):
            a = turn + TAU * s / sides
            reach = wide * (1 - t) ** 1.15 * (1 + (.2 if s % 2 else -.12)) * rng.uniform(.9, 1.1)
            line.append(b.vert((x + math.cos(a) * reach, y + math.sin(a) * reach * .55, high * t * rng.uniform(.93, 1.05) - 1)))
        ids.append(line)
    top = b.vert((x, y, high))
    for r in range(rings - 1):
        for s in range(sides):
            n = (s + 1) % sides
            b.face((ids[r][s], ids[r][n], ids[r + 1][n], ids[r + 1][s]), tones[min(r, len(tones) - 1)])
    for s in range(sides):
        b.face((ids[-1][s], ids[-1][(s + 1) % sides], top), tones[-1])


# ---- The guayacanes, that bloom all at once -----------------------------------------------------------
BLOOM = ("bloom_dark", "bloom_mid", "bloom_light", "bloom_tip")


def guayacan(b, rng, height, radius):
    """Bare branches and, over them, nothing but flowers."""
    b.smooth = True
    fork = Vector((rng.uniform(-.3, .3), rng.uniform(-.3, .3), height * .42))
    b.loft([((0, 0, -.2), .42, .42, None), ((0, 0, .5), .25, .25, None), (fork, .2, .2, None)], "bark_dark", 7)
    center = Vector((0, 0, height * .72))
    balls = [(Vector((0, 0, height * .1)), radius * .62)]
    for i in range(5):
        a = TAU * i / 5 + rng.uniform(-.25, .25)
        tip = center + around(a, radius * rng.uniform(.55, .75), rng.uniform(-.5, .5) * radius * .4)
        b.loft([(fork, .14, .14, None), (fork.lerp(tip, .5) + Vector((0, 0, .3)), .09, .09, None), (tip, .04, .04, None)], "bark_dark", 5, caps=False)
        balls.append((tip - center, radius * rng.uniform(.44, .58)))
    b.smooth = False
    start = b.here()
    for at, size in balls:
        cluster(b, rng, center + at, size, BLOOM, False, 20)
    b.shade(start, lambda p: .62 + .38 * min(1, max(0, p.z - height * .45) / (height * .5)))
    volume(b, start, center - Vector((0, 0, radius * .4)))
    b.breeze(0, .22, height * .2, height, 1.5, .7)


def bloom(b, rng, kind):
    shape = rolling(rng, 1.0)
    ground(b, ("bloom_mid", "meadow", "meadow", "grass_mid"), shape)
    spots = [((-5.6, 4.4, 8.5, 3.0), (3.2, 5.4, 9.5, 3.4), (-1.0, 12, 10, 3.6)), ((-7.0, 6.6, 9, 3.1), (7.0, 4.6, 8.4, 2.9), (4.0, 13, 10.5, 3.6)), ((-1.8, 4.6, 9.4, 3.4), (6.6, 8.2, 9, 3.2), (-7.4, 11, 10, 3.4))][kind]
    for x, y, high, wide in spots:
        # The flowers that have fallen draw the shadow of the tree in gold.
        for i in range(7):
            a, r = rng.random() * TAU, rng.random() * wide
            px, py = x + math.cos(a) * r, max(.5, y + math.sin(a) * r)
            b.blob((px, py, shape(px, py) + .02), (rng.uniform(.5, 1.0), rng.uniform(.4, .9), .05), "bloom_light", rng, .1, 0)
        grown(b, lambda t: guayacan(t, rng, high, wide), (x, y, shape(x, y) - .1), rng.uniform(0, 360))
    if kind == 1:
        cottage(b, rng, -.2, 7.4)
    else:
        # A dry wall of round stones along the way.
        for i in range(12):
            stone(b, rng, -7.6 + i * 1.32, 1.5, (.72, .42, .5), ("stone_mid", "stone_light"), 0)
    for i in range(10):
        x, y = rng.uniform(-8.4, 8.4), rng.uniform(.9, 5)
        grown(b, lambda t: grass(t, rng, 7, .55, ("grass_light", "meadow", "bloom_light")), (x, y, shape(x, y)), 0, 1.3)


def cottage(b, rng, x, y):
    """A white house of the hills, with its red roof and its blue door."""
    wide, deep, high = 5.6, 4.4, 2.8
    b.box((x, y + deep / 2, high / 2), (wide, deep, high), "white")
    for side in (-1, 1):
        b.box((x, y + deep / 2 + side * 1.35, high + .72), (wide + 1.0, 3.3, .2), "rock_red", (-side * 28, 0, 0))
    for side in (-1, 1):
        ids = [b.vert(p) for p in ((x + side * wide / 2, y, high), (x + side * wide / 2, y + deep, high), (x + side * wide / 2, y + deep / 2, high + 1.4))]
        b.face(ids if side > 0 else ids[::-1], "white")
    b.box((x - .2, y - .04, 1.05), (1.0, .12, 2.1), "fish_blue")
    for at in (-1.9, 1.7):
        b.box((x + at, y - .04, 1.65), (1.0, .12, .95), "wood_dark")
        b.box((x + at, y - .1, 1.12), (1.1, .3, .16), "wood_mid")
        for i in range(4):
            b.blob((x + at - .4 + i * .27, y - .2, 1.3), .14, "coral_pink", rng, .1, 0)


def bloom_over(b, rng):
    for side in (-1, 1):
        b.smooth = True
        b.loft([((0, side * 4.9, -.3), .6, .6, None), ((0, side * 4.8, 2.2), .32, .32, None), ((.2, side * 4.4, 5.6), .26, .26, None), ((0, side * 3.0, 8.4), .16, .16, None), ((0, side * 1.2, 9.6), .07, .07, None)], "bark_dark", 7)
        b.smooth = False
        grown(b, lambda t: crowned(t, rng, [((0, 0, 0), 1.6), ((1.1, -side * 1.0, .5), 1.2), ((-1.1, -side * 1.6, .6), 1.3), ((.2, -side * 2.9, 1.0), 1.15), ((0, side * 1.2, -.7), 1.2)], BLOOM, 26), (0, side * 4.1, 9.0))


def bloom_far(b, rng):
    # Green hills with golden woods and, behind them, a volcano with snow on its head.
    peak(b, rng, 9, 16, 26, 24, ("grass_dark", "stone_mid", "snow_shade", "snow"))
    for x, wide, high in ((-36, 20, 8), (-12, 17, 6), (14, 18, 5.4), (38, 20, 9)):
        b.blob((x, 2, -1), (wide, 7, high), ["grass_mid", "meadow", "meadow"], rng, .05, 1, floor=-3)
        for i in range(6):
            at = x + rng.uniform(-.75, .75) * wide
            b.blob((at, -2.5, max(1, high * .72 * math.sqrt(max(.05, 1 - ((at - x) / wide) ** 2)))), rng.uniform(1.3, 2.2), ["bloom_dark", "bloom_mid", "bloom_light"], rng, .14, 0)


# ---- The red canyon ---------------------------------------------------------------------------------
STRATA = ("rock_red", "rock_orange", "rock_cream", "rock_red", "rock_orange", "rock_red", "rock_cream", "rock_orange")


def butte(b, rng, x, y, wide, high, sides=9, layers=7, z=-.6):
    """A tower of rock in layers, each one worn in its own way."""
    turn, ids = rng.uniform(0, TAU), []
    bumps = [rng.uniform(.82, 1.14) for _ in range(sides)]
    for r in range(layers + 1):
        t = r / layers
        reach = wide * (1.22 - .42 * t + (.10 if r % 2 else -.05))
        ids.append([b.vert((x + math.cos(turn + TAU * s / sides) * reach * bumps[s], y + math.sin(turn + TAU * s / sides) * reach * bumps[s] * .85, z + high * t)) for s in range(sides)])
    shift = rng.randrange(8)
    for r in range(layers):
        for s in range(sides):
            n = (s + 1) % sides
            b.face((ids[r][s], ids[r][n], ids[r + 1][n], ids[r + 1][s]), STRATA[(r + shift) % 8])
    b.face(ids[-1], "sand_light")


def saguaro(b, rng, x, y, high, z=0.0):
    b.smooth = True
    b.loft([((x, y, z - .1), .3, .3, None), ((x, y, z + high * .6), .34, .34, None), ((x, y, z + high * .94), .26, .26, None), ((x, y, z + high), .08, .08, None)], "cactus", 9)
    for side, at in ((-1, rng.uniform(.34, .5)), (1, rng.uniform(.45, .62))):
        h = z + high * at
        path(b, [(x, y, h), (x + side * .62, y, h + .08), (x + side * .84, y, h + .5), (x + side * .84, y, h + high * .3)], [.17, .19, .2, .1], "cactus", 7)
    b.smooth = False
    b.blob((x, y, z + high + .06), .13, "coral_pink", rng, .1, 0)


def desert(b, rng, kind):
    shape = rolling(rng, 1.2)
    ground(b, ("sand", "sand_light", "sand", "rock_orange"), shape, skirt="rock_red")
    if kind == 0:
        butte(b, rng, -3.6, 8.6, 3.6, 13)
        butte(b, rng, 5.8, 12.5, 3.8, 18)
        saguaro(b, rng, 4.2, 3.4, 4.2, shape(4.2, 3.4))
    elif kind == 1:
        butte(b, rng, 4.8, 7.4, 3.0, 16)
        butte(b, rng, .6, 9.4, 2.2, 9)
        butte(b, rng, -7.4, 13, 3.2, 14)
        saguaro(b, rng, -4.4, 4.0, 5.0, shape(-4.4, 4))
        saguaro(b, rng, -2.6, 2.6, 2.6, shape(-2.6, 2.6))
    else:
        # A rock that the wind has left on a foot too thin for it.
        butte(b, rng, -5.8, 9.5, 3.4, 15)
        b.smooth = True
        b.loft([((3.4, 4.6, -.4), 1.3, 1.2, None), ((3.4, 4.6, 1.4), .62, .6, None), ((3.5, 4.6, 3.0), .8, .76, None), ((3.6, 4.6, 3.7), 1.9, 1.7, None), ((3.6, 4.6, 4.9), 2.1, 1.8, None), ((3.5, 4.6, 5.6), 1.2, 1.1, None)], ["rock_red", "rock_orange", "rock_cream", "rock_red", "rock_orange"], 10)
        b.smooth = False
        saguaro(b, rng, 7.4, 3.0, 3.4, shape(7.4, 3))
    for i in range(6):
        x, y = rng.uniform(-8.2, 8.2), rng.uniform(1.0, 5)
        if i % 2:
            stone(b, rng, x, y, (rng.uniform(.3, .7), .4, .35), ("rock_red", "rock_orange"), 0, shape(x, y))
        else:
            grown(b, lambda t: grass(t, rng, 7, .6, ("bloom_dark", "sand_light", "bloom_mid")), (x, y, shape(x, y)), 0, 1.2)


def desert_over(b, rng):
    # A natural arch, worn by the wind.
    points = [(rng.uniform(-.2, .2), math.cos(a) * 5.2, math.sin(a) * 9.8 - .6) for a in (math.pi * i / 11 for i in range(12))]
    b.loft([(p, 1.5 - .75 * math.sin(math.pi * i / 11) + rng.uniform(-.1, .1), 1.25 - .55 * math.sin(math.pi * i / 11), None) for i, p in enumerate(points)], [STRATA[i % 8] for i in range(11)], 8)
    for side in (-1, 1):
        stone(b, rng, .4, side * 5.4, (1.8, 1.4, 1.2), ("rock_red", "rock_orange"), 1)


def desert_far(b, rng):
    for x, y, wide, high in ((-38, 8, 9, 15), (-24, 3, 5, 19), (-10, 10, 8, 12), (12, 6, 6, 21), (25, 2, 8, 13), (40, 9, 9, 18)):
        butte(b, rng, x, y, wide, high, 10, 7, -1)
    b.blob((0, 6, -2), (48, 9, 4.5), ["rock_orange", "sand", "sand_light"], rng, .05, 1, floor=-3)


def balloon(b, rng):
    b.smooth = True
    rows = [(0, .5), (.5, .95), (1.5, 1.9), (2.8, 2.55), (4.1, 2.6), (5.2, 2.0), (5.9, 1.1), (6.2, .1)]
    sides, ids = 12, []
    for z, r in rows:
        ids.append([b.vert((math.cos(TAU * s / sides) * r, math.sin(TAU * s / sides) * r, z + 2)) for s in range(sides)])
    for r in range(len(rows) - 1):
        for s in range(sides):
            n = (s + 1) % sides
            b.face((ids[r][s], ids[r][n], ids[r + 1][n], ids[r + 1][s]), ("bridge", "bloom_light", "white", "coral_violet")[s % 4])
    b.smooth = False
    b.box((0, 0, .45), (1.1, 1.1, .8), "wood_mid", taper=1.15)
    b.blob((0, 0, 1.6), (.25, .25, .45), "lantern", rng, .1, 0)
    for x in (-.5, .5):
        for y in (-.5, .5):
            b.tube((x, y, .85), (x * .8, y * .8, 2.1), .025, .025, "wood_dark", 3)


# ---- Under the sea ------------------------------------------------------------------------------------
def branch_coral(b, rng, x, y, z, high, tile, arms=6):
    b.smooth = True
    for i in range(arms):
        a = TAU * i / arms + rng.uniform(-.4, .4)
        lean, tall = rng.uniform(.25, .6) * high, high * rng.uniform(.65, 1.05)
        knee = Vector((x, y, z)) + around(a, lean * .55, tall * .45)
        tip = Vector((x, y, z)) + around(a + .2, lean, tall)
        path(b, [(x, y, z - .1), knee, tip], [high * .07, high * .06, high * .045], tile, 5)
        b.blob(tip, high * .075, tile, rng, .05, 0)
        side = knee + around(a + rng.choice((-1.2, 1.2)), lean * .5, tall * .3)
        path(b, [knee, side], [high * .05, high * .035], tile, 5)
    b.smooth = False


def kelp(b, rng, x, y, z, high):
    """A ribbon that climbs towards the light and dances with the water."""
    start, side, phase = b.here(), around(rng.uniform(0, TAU), 1), rng.uniform(0, TAU)
    steps, ids = 9, []
    for i in range(steps + 1):
        t = i / steps
        middle = Vector((x, y, z)) + side * math.sin(t * 7 + phase) * .32 * t + Vector((0, 0, high * t))
        wide = .3 * (1 - t ** 3) * (1 if i % 2 else .62) + .02
        ids.append((b.vert(middle - side * wide), b.vert(middle + side * wide)))
    for i in range(steps):
        b.face((ids[i][0], ids[i][1], ids[i + 1][1], ids[i + 1][0]), "kelp", [(0, i / steps), (1, i / steps), (1, (i + 1) / steps), (0, (i + 1) / steps)])
    b.face_up(start)
    b.breeze(start, .9, z, z + high, 1.3, .4)


def reef(b, rng, kind):
    shape = rolling(rng, 1.5)
    ground(b, ("seabed", "seabed", "stone_mid", "stone_dark"), shape)
    if kind == 0:
        stone(b, rng, -4.6, 6.4, (3.0, 2.4, 3.4), ("stone_dark", "stone_mid", "coral_violet"))
        stone(b, rng, 4.6, 9.0, (3.6, 2.8, 5.6), ("stone_dark", "stone_mid", "coral_orange"))
    elif kind == 1:
        # What is left of a temple: columns, one of them on the ground.
        for x, high in ((-6.2, 6.8), (-2.2, 4.0), (1.8, 7.4), (5.8, 7.4)):
            b.tube((x, 6, -.2), (x, 6, high), .62, .54, "stone_light", 10)
            b.box((x, 6, high + .2), (1.6, 1.6, .4), "white")
            b.blob((x + .3, 5.5, rng.uniform(.8, high - 1)), .34, "coral_pink", rng, .12, 0)
        b.box((3.8, 6, 8.1), (6.4, 1.8, .9), "stone_light", (0, 2, 0))
        b.tube((-7.4, 3.0, .5), (-3.2, 3.8, .55), .56, .5, "stone_light", 10)
    else:
        # The ribs of an old ship.
        for i in range(6):
            x, size = -5 + i * 1.9, 1 - abs(i - 2.4) * .13
            path(b, [(x, 8.4, -.3), (x - .2, 5.6, .7 * size), (x - .3, 4.4, 2.6 * size), (x - .2, 4.9, 4.8 * size)], [.24, .22, .18, .1], "wood_dark", 6)
        b.box((-.2, 7.6, .3), (12, .6, .6), "wood_dark", (0, -3, 0))
        path(b, [(-.4, 7.4, 0), (-.2, 7.2, 7.4)], [.24, .13], "wood_mid", 7)
        b.box((-.2, 7.2, 5.6), (4.6, .2, .2), "wood_mid", (0, 12, 0))
    for i in range(6):
        x, y = -7.6 + i * 3.0 + rng.uniform(-.5, .5), rng.uniform(1.3, 3.4)
        tile = ("coral_pink", "coral_orange", "coral_violet")[(i + kind) % 3]
        if i % 3 == 1:
            b.smooth = True
            b.blob((x, y, shape(x, y) + .1), (.9, .8, .72), [tile], rng, .04, 1)
            b.smooth = False
        else:
            branch_coral(b, rng, x, y, shape(x, y), rng.uniform(1.4, 2.4), tile)
    for i in range(9):
        x, y = rng.uniform(-8.4, 8.4), rng.uniform(4, 13)
        kelp(b, rng, x, y, shape(x, y) - .1, rng.uniform(6, 13))
    for i in range(6):
        x, y = rng.uniform(-8, 8), rng.uniform(.8, 2.4)
        b.blob((x, y, shape(x, y) + .1), .13, "glow_aqua", rng, .05, 0)


def reef_over(b, rng):
    # A hoop of coral with pearls of light: the way goes through a row of them.
    b.smooth = True
    points = [(0, math.cos(a) * 4.8, math.sin(a) * 9.4 - .2) for a in (math.pi * i / 14 for i in range(15))]
    b.loft([(p, .34 + .1 * math.sin(i * 2.1), .34 + .1 * math.cos(i * 1.7), None) for i, p in enumerate(points)], ["coral_pink", "coral_violet", "coral_orange", "coral_pink", "coral_violet"], 7)
    b.smooth = False
    for i in range(1, 14):
        p = Vector(points[i])
        b.blob(p + Vector((-.2, 0, -.42)), .2, "glow_aqua", rng, 0, 1)
        if i % 3 == 0:
            branch_coral(b, rng, p.x, p.y, p.z + .2, 1.2, ("coral_orange", "coral_pink")[i % 2], 4)


def reef_far(b, rng):
    for x, y, wide, high in ((-38, 8, 10, 14), (-21, 4, 7, 9), (18, 6, 8, 12), (37, 9, 11, 17)):
        b.blob((x, y, -1), (wide, 5, high), ["stone_dark", "stone_mid", "coral_violet"], rng, .16, 1, floor=-3)
    # The whale that goes by, bigger than anything else.
    b.smooth = True
    b.loft([((-11, 0, 12.2), .2, .3, None), ((-8, 0, 12.0), .9, 1.0, None), ((-3, 0, 12.2), 2.6, 2.6, None), ((2, 0, 12.4), 3.2, 3.0, None), ((6, 0, 12.2), 2.6, 2.4, None), ((8.6, 0, 11.8), 1.0, 1.0, None)], ["fish_blue", "fish_blue", "fish_blue"], 10)
    b.smooth = False
    for side in (-1, 1):
        for points in (((-10.6, side * .1, 12.3), (-13.2, side * 2.6, 13.4), (-12.2, side * .4, 12.6)), ((2.6, side * 2.6, 11.2), (-.6, side * 6.4, 9.6), (.8, side * 2.4, 10.8))):
            ids = [b.vert(p) for p in points]
            b.face(ids if side > 0 else ids[::-1], "fish_blue")


def fish(b, rng):
    """A small school, all of them one way."""
    for i in range(9):
        a = i * 2.4
        x, y, z, size = math.cos(a) * 1.5 * math.sqrt(i / 3), math.sin(a) * .9 * math.sqrt(i / 3), .5 * math.sin(i * 1.9), rng.uniform(.26, .4)
        tile = ("bloom_light", "coral_orange", "fish_blue")[i % 3]
        b.loft([((x + size, y, z), .02, .02, None), ((x + size * .4, y, z), size * .22, size * .42, None), ((x - size * .4, y, z), size * .16, size * .3, None), ((x - size * .8, y, z), .02, size * .08, None)], tile, 6)
        ids = [b.vert(p) for p in ((x - size * .7, y, z), (x - size * 1.3, y, z + size * .42), (x - size * 1.3, y, z - size * .42))]
        b.face(ids, "white" if i % 3 else tile)


def jelly(b, rng):
    b.smooth = True
    rows = ((0, .82), (.18, .95), (.5, .84), (.8, .5), (.95, .05))
    ids = [[b.vert((math.cos(TAU * s / 10) * r, math.sin(TAU * s / 10) * r, z)) for s in range(10)] for z, r in rows]
    for r in range(len(rows) - 1):
        for s in range(10):
            b.face((ids[r][s], ids[r][(s + 1) % 10], ids[r + 1][(s + 1) % 10], ids[r + 1][s]), "glow_aqua" if r in (0, 3) else "coral_violet")
    b.smooth = False
    for i in range(7):
        a, start = TAU * i / 7, b.here()
        path(b, [around(a, .55, .05), around(a + .3, .62, -.7), around(a, .5, -1.4), around(a + .4, .58, -2.2)], [.045, .035, .03, .01], "coral_pink" if i % 2 else "glow_aqua", 4, caps=False)
        for v in range(start, b.here()):
            b.wind[v] = min(1, max(0, -b.verts[v].z) * .2)


# ---- The road of the stars ------------------------------------------------------------------------------
def clouds(b, rng, x, y, z, size, tiles=("cloud", "cloud", "cloud_light")):
    b.smooth = True
    for i in range(5):
        a = TAU * i / 5 + rng.uniform(-.4, .4)
        r = size * (.8 if i else 0)
        b.blob((x + math.cos(a) * r, y + math.sin(a) * r * .7, z + rng.uniform(-.12, .2) * size), (size * rng.uniform(.6, .95), size * rng.uniform(.55, .8), size * rng.uniform(.42, .6)), list(tiles), rng, .04, 1)
    b.smooth = False


def islet(b, rng, x, y, z, size):
    """A piece of land that floats, with its roots in the air."""
    b.blob((x, y, z - size * .5), (size * .8, size * .7, size * 1.1), ["isle", "isle", "isle"], rng, .2, 1)
    b.blob((x, y, z + size * .02), (size, size * .86, size * .2), ["isle", "meadow", "meadow"], rng, .06, 1)


def stars(b, rng, kind):
    for x, y, z, size in [((-6, 2.6, -1.4, 1.9), (0, 4.4, -2.0, 2.6), (6, 2.8, -1.5, 2.1)), ((-4, 3.0, -1.6, 2.2), (4.6, 3.6, -1.8, 2.5), (8, 8, -1.6, 2.4)), ((-7, 3.4, -1.6, 2.3), (-1, 2.6, -1.4, 1.8), (5.4, 4.2, -2.0, 2.7))][kind]:
        clouds(b, rng, x, y, z, size)
    if kind == 0:
        islet(b, rng, 1.8, 8.5, 3.0, 3.0)
        grown(b, lambda t: crowned(t, rng, [((0, 0, 2.6), 1.3), ((.8, .2, 2.1), .9), ((-.8, -.2, 2.2), 1.0)], ("coral_violet", "coral_pink", "cloud", "cloud_light")), (1.4, 8.3, 3.3))
        b.tube((1.4, 8.3, 3.2), (1.4, 8.3, 5.6), .22, .14, "bark_dark", 6)
    elif kind == 1:
        islet(b, rng, -1.6, 7.0, 1.4, 2.4)
        for x, y, high, lean in ((-1.8, 7, 4.4, 6), (-.9, 6.6, 2.8, -16), (-2.7, 7.2, 2.6, 20), (-1.4, 6.2, 1.7, -28)):
            shard(b, (x, y, 1.5), high, .3 + high * .07, "crystal", lean)
    else:
        # A moon hung from nothing, to sit on.
        moon(b, (2.6, 6.4, 7.4), 2.5)
        b.tube((2.6, 6.4, 9.9), (2.6, 6.4, 16), .03, .03, "star_gold", 3)
    for i in range(7):
        x, y, z = -8 + i * 2.6 + rng.uniform(-.6, .6), rng.uniform(1.6, 11), rng.uniform(.8, 11)
        star(b, (x, y, z), rng.uniform(.22, .6), rng.uniform(0, 72))
    # Small beacons along the edge, to see where the road ends.
    for i in range(6):
        b.blob((-7.5 + i * 3, .5, .3), .16, "star_gold" if i % 2 else "neon_cyan", rng, 0, 0)


def star(b, at, size, turn=0.0):
    """Five points, with a ridge in the middle, seen from the road."""
    at = Vector(at)
    front, back = b.vert(at + Vector((0, -size * .3, 0))), b.vert(at + Vector((0, size * .3, 0)))
    ring = []
    for i in range(10):
        a, r = math.radians(turn + 90 + i * 36), size if i % 2 == 0 else size * .45
        ring.append(b.vert(at + Vector((math.cos(a) * r, 0, math.sin(a) * r))))
    for i in range(10):
        n = (i + 1) % 10
        b.face((ring[i], ring[n], front), "star_gold")
        b.face((ring[n], ring[i], back), "star_gold")


def moon(b, at, size):
    """A waning moon, thick in the middle."""
    b.smooth = True
    rows = []
    for i in range(11):
        t = i / 10
        a = math.radians(-68 + 316 * t - 90)
        thick = size * .34 * math.sin(math.pi * t) ** .8 + .02
        rows.append((Vector(at) + Vector((math.cos(a), 0, math.sin(a))) * (size - thick * .2), thick, thick * .8, None))
    b.loft(rows, "star_gold", 7)
    b.smooth = False


def stars_over(b, rng):
    for i in range(13):
        a = math.pi * i / 12
        star(b, (0, math.cos(a) * 4.8, math.sin(a) * 9.0 + .8), .42 + .3 * math.sin(a), i * 17)
    points = [(0, math.cos(a) * 4.8, math.sin(a) * 9.0 + .8) for a in (math.pi * i / 16 for i in range(17))]
    path(b, points, .05, "neon_cyan", 4)


def stars_far(b, rng):
    # A planet with its ring and two small moons.
    b.smooth = True
    b.blob((-15, 8, 12), 7.4, ["planet", "planet"], rng, 0, 2)
    b.blob((17, 4, 15), 2.6, ["cloud", "cloud_light"], rng, 0, 1)
    b.blob((27, 9, 8), 1.6, ["crystal"], rng, 0, 1)
    b.smooth = False
    with b.at((-15, 8, 12), 0, (24, 14)):
        for low, high, tile in ((9.4, 10.6, "star_gold"), (10.9, 12.6, "sand_light")):
            for i in range(36):
                a, n = TAU * i / 36, TAU * (i + 1) / 36
                quad = [b.vert((math.cos(t) * r, math.sin(t) * r, 0)) for t, r in ((a, low), (a, high), (n, high), (n, low))]
                b.face(quad, tile)
    for x in range(-42, 46, 9):
        clouds(b, rng, x + rng.uniform(-2, 2), rng.uniform(-1, 3), -1.6, rng.uniform(4, 6))


# ---- The gate between two landscapes --------------------------------------------------------------------
def gate(b, rng):
    """Two pillars and, over the road, a keyboard that plays the change."""
    for side in (-1, 1):
        b.box((0, side * 4.6, 5.2), (1.1, 1.1, 10.8), "ebony", taper=.86)
        b.box((0, side * 4.6, .3), (1.7, 1.7, .9), "ivory")
        for z in range(5):
            b.box((0, side * 4.6, 2.0 + z * 1.8), (1.2 - z * .02, 1.2 - z * .02, .1), "lantern")
        b.blob((0, side * 4.6, 12.3), .62, "star_gold", rng, 0, 1)
    b.box((0, 0, 11.0), (1.2, 10.6, .5), "ebony")
    b.box((0, 0, 9.1), (1.0, 8.6, .22), "ebony")
    for i in range(12):
        y = -3.96 + i * .72
        b.box((0, y, 9.98), (.9, .66, 1.6), "ivory")
        if i % 7 not in (2, 6) and i < 11:
            b.box((0, y + .36, 10.3), (1.02, .38, 1.0), "ebony")
    b.box((-.62, 0, 11.35), (.08, 9.6, .14), "lantern")
    b.box((.62, 0, 11.35), (.08, 9.6, .14), "lantern")


# ---- The ground beyond the pieces ------------------------------------------------------------------------
def floor(tile):
    """A metre of ground, that the game stretches under everything until the haze closes it."""
    def draw(b, rng):
        b.face([b.vert(p) for p in ((-.5, -.5, 0), (.5, -.5, 0), (.5, .5, 0), (-.5, .5, 0))], tile, [(.3, .3), (.7, .3), (.7, .7), (.3, .7)])
    return draw


FLOORS = {"City": "asphalt", "Forest": "grass_dark", "Snow": "snow_shade", "Bloom": "meadow", "Desert": "sand", "Reef": "seabed"}


# ---- The list -------------------------------------------------------------------------------------------
SIDES = {"City": city, "Forest": forest, "Bridge": bridge, "Snow": snow, "Bloom": bloom, "Desert": desert, "Reef": reef, "Stars": stars}
OVERS = {"City": city_over, "Forest": forest_over, "Bridge": bridge_over, "Snow": snow_over, "Bloom": bloom_over, "Desert": desert_over, "Reef": reef_over, "Stars": stars_over}
FARS = {"City": city_far, "Forest": forest_far, "Bridge": bridge_far, "Snow": snow_far, "Bloom": bloom_far, "Desert": desert_far, "Reef": reef_far, "Stars": stars_far}

PLACES = {"Road_%s_%s" % (place, "ABC"[kind]): (lambda b, rng, f=function, k=kind: f(b, rng, k)) for place, function in SIDES.items() for kind in range(2 if place == "Bridge" else 3)}
PLACES.update({"Road_%s_Over" % place: function for place, function in OVERS.items()})
PLACES.update({"Road_%s_Far" % place: function for place, function in FARS.items()})
PLACES.update({"Road_%s_Floor" % place: floor(tile) for place, tile in FLOORS.items()})
PLACES.update({"Road_Gate": gate, "Road_Boat": boat, "Road_Balloon": balloon, "Road_Fish": fish, "Road_Jelly": jelly})


def make(name, material):
    builder = Builder(sheet=ROAD)
    PLACES[name](builder, seeded(name))
    return builder.build(name, material)
