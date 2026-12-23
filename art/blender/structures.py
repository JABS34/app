"""
The places of the forest. No two are alike: each has its own shape, colours and light, so that the
player can find the way by looking. Metres, Z up, and the front looks at -Y.
"""
import math
from mathutils import Vector
from nature import GREEN, around, cluster

TAU = 2 * math.pi


# ---- Pieces shared by the buildings ------------------------------------------------------------
def boards(b, x0, x1, z0, z1, tiles, rng, holes=(), upright=True, thick=.08, width=.3, ruin=0.0):
    """
    A wall of boards along X, at Y = 0. `holes` are (x0, x1, z0, z1). `ruin` is the share of broken boards.
    """
    across = (x0, x1) if upright else (z0, z1)
    count = max(1, round((across[1] - across[0]) / width))
    step = (across[1] - across[0]) / count
    for i in range(count):
        middle = across[0] + step * (i + .5)
        low, high = (z0, z1) if upright else (x0, x1)
        if callable(high):
            high = high(middle)
        if ruin and rng.random() < ruin:
            high = low + (high - low) * rng.uniform(.35, .85)
        cuts = []
        for hx0, hx1, hz0, hz1 in holes:
            a0, a1, c0, c1 = (hx0, hx1, hz0, hz1) if upright else (hz0, hz1, hx0, hx1)
            if a0 < middle < a1:
                cuts.append((c0, c1))
        spans, start = [], low
        for c0, c1 in sorted(cuts):
            spans.append((start, min(c0, high)))
            start = c1
        spans.append((start, high))
        tile = tiles[rng.randrange(len(tiles))] if isinstance(tiles, (list, tuple)) else tiles
        for s0, s1 in spans:
            if s1 - s0 < .04:
                continue
            place, jut = (s0 + s1) / 2, rng.uniform(-.012, .012)
            if upright:
                b.box((middle, jut, place), (s1 - s0, thick, step - .02), tile, (0, 90, 0), ends="wood_end")
            else:
                b.box((place, jut, middle), (s1 - s0, thick, step - .02), tile, ends="wood_end")


def gable(wide, base, rise):
    """Height of a wall that ends under a pitched roof."""
    return lambda x: base + rise * (1 - abs(x) / (wide / 2))


def slope(b, rng, x0, z0, x1, z1, y0, y1, tile, rows=6, missing=0.0, thick=.09):
    """One side of a roof: overlapping rows from the eaves (x0, z0) to the ridge (x1, z1)."""
    run, rise = x1 - x0, z1 - z0
    length = math.hypot(run, rise)
    tilt = -math.degrees(math.atan2(rise, run))
    step = length / rows
    for i in range(rows):
        t = (i + .5) / rows
        pieces = max(2, round((y1 - y0) / 1.5))
        wide = (y1 - y0) / pieces
        for k in range(pieces):
            if missing and rng.random() < missing:
                continue
            y = y0 + wide * (k + .5)
            lift = .05 + (k % 2) * .012
            up = Vector((-rise, 0, run)).normalized() * lift
            b.box(Vector((x0 + run * t, y, z0 + rise * t)) + up, (step * 1.16, wide - .012, thick), tile if not isinstance(tile, (list, tuple)) else tile[(i + k) % len(tile)], (0, tilt + 4 * (1 if run > 0 else -1), rng.uniform(-.8, .8)))


def roof(b, rng, wide, long, base, rise, tile, over=.45, rows=6, missing=0.0, ridge="wood_dark", trim="wood_dark"):
    """Pitched roof with its ridge along Y."""
    k = rise / (wide / 2)
    for side in (-1, 1):
        slope(b, rng, side * (wide / 2 + over), base - over * k, 0, base + rise, -long / 2 - over, long / 2 + over, tile, rows, missing)
        for y in (-long / 2 - over, long / 2 + over):
            half = math.hypot(wide / 2 + over, rise + over * k)
            b.box((side * (wide / 2 + over) / 2, y, base + (rise - over * k) / 2 - .02), (half, .09, .2), trim, (0, side * math.degrees(math.atan(k)), 0))
    b.box((0, 0, base + rise + .07), (.3, long + over * 2 + .1, .12), ridge)


def window(b, x, z, wide, high, lit=True, frame="wood_white", shutters=None, boarded=False, rng=None, tone="warm"):
    """On a wall that looks at -Y. A lit window lights what is in front of it."""
    b.box((x, -.02, z), (wide, .06, high), "window" if lit else "glass")
    for side in (-1, 1):
        b.box((x + side * (wide / 2 + .05), -.06, z), (.1, .14, high + .2), frame)
        b.box((x, -.06, z + side * (high / 2 + .05)), (wide + .2, .14 if side > 0 else .24, .1), frame)
        if shutters:
            b.box((x + side * (wide / 2 + .1 + wide * .24), -.07, z), (wide * .46, .05, high + .1), shutters, (0, 0, side * -9))
    if not lit:
        b.box((x, -.06, z), (.05, .05, high), frame)
        b.box((x, -.06, z), (wide, .05, .05), frame)
    if boarded:
        b.box((x, -.13, z + high * .2), (wide + .4, .05, .2), "wood_grey", (0, 9, 0), ends="wood_end")
        b.box((x, -.15, z - high * .22), (wide + .36, .05, .2), "wood_mid", (0, -13, 0), ends="wood_end")
    elif lit:
        b.lamp((x, -.9, z), tone, 6, 1.6)


def door(b, x, wide=1.0, high=2.05, tile="wood_mid", frame="wood_dark", open_by=0, z=0):
    for side in (-1, 1):
        b.box((x + side * (wide / 2 + .07), -.05, z + high / 2), (.14, .2, high), frame)
    b.box((x, -.05, z + high + .07), (wide + .34, .22, .16), frame)
    if open_by:
        b.box((x, .1, z + high / 2), (wide, .04, high), "rubber")
    with b.at((x - wide / 2, -.06, z), -open_by):
        for i in range(4):
            b.box((wide * (i + .5) / 4, 0, high / 2), (high - .04, .07, wide / 4 - .015), tile, (0, 90, 0))
        for h in (.35, high - .35):
            b.box((wide / 2, -.05, h), (wide - .08, .04, .12), frame)
        b.blob((wide - .14, -.09, high * .48), .045, "metal_light", __import__("random").Random(1), 0, 0)


def footing(b, wide, long, high, tile="cobble"):
    """Stone base; a ring of blocks reads better than one flat box."""
    for side in (-1, 1):
        for along, across, turn in ((wide, long, 0), (long, wide, 90)):
            count = max(2, round(along / 1.1))
            for i in range(count):
                with b.at((0, 0, 0), turn):
                    b.box((-along / 2 + along * (i + .5) / count, side * across / 2, high / 2 - .06), (along / count - .02, .34, high + .12 + .03 * (i % 2)), tile)


def chimney(b, x, y, z0, z1, tile="cobble", smoke=True, size=.8):
    steps = max(2, round((z1 - z0) / .62))
    for i in range(steps):
        b.box((x, y, z0 + (z1 - z0) * (i + .5) / steps), (size - .03 * (i % 2), size - .03 * (i % 2), (z1 - z0) / steps), tile)
    b.box((x, y, z1 + .05), (size + .18, size + .18, .14), "stone_dark")
    if smoke:
        b.mark("smoke", (x, y, z1 + .2))


def steps(b, x, y, wide, count, tile="wood_mid", rise=.17):
    for i in range(count):
        b.box((x, y + i * .3, rise * (i + .5)), (wide, .34, rise), tile, ends="wood_end")


def post(b, x, y, z0, z1, thick=.16, tile="wood_dark"):
    b.box((x, y, (z0 + z1) / 2), (thick, thick, z1 - z0), tile)


def lantern(b, x, y, z, light=True):
    """Hangs from its top, at z."""
    b.box((x, y, z - .05), (.03, .03, .1), "metal_dark")
    b.box((x, y, z - .12), (.2, .2, .05), "metal_dark")
    b.box((x, y, z - .25), (.13, .13, .22), "lantern")
    b.box((x, y, z - .38), (.18, .18, .04), "metal_dark")
    if light:
        b.lamp((x, y, z - .3), "warm", 7, 2.0)


def crate(b, x, y, z=0, size=.62, turn=0, tile="wood_light"):
    with b.at((x, y, z), turn):
        b.box((0, 0, size / 2), (size * .94, size * .94, size * .94), tile)
        for sx in (-1, 1):
            for sy in (-1, 1):
                b.box((sx * size * .46, sy * size * .46, size / 2), (.08, .08, size), "wood_dark")
        for sz in (.04, size - .04):
            for s in (-1, 1):
                b.box((0, s * size * .47, sz), (size, .06, .09), "wood_dark")
                b.box((s * size * .47, 0, sz), (.06, size, .09), "wood_dark")
        b.box((0, -size * .49, size / 2), (size * 1.1, .03, .08), "wood_dark", (0, 40, 0))


def barrel(b, x, y, z=0, tile="wood_mid", high=.86, fallen=False):
    b.smooth = True
    ring = lambda t: .3 + .06 * math.sin(math.pi * t)
    path = [(0, 0, high * t) for t in (0, .25, .5, .75, 1)]
    with b.at((x, y, z + (.34 if fallen else 0)), 30 if fallen else 0, (90, 0) if fallen else (0, 0)):
        b.loft([(p, ring(p[2] / high), ring(p[2] / high), None) for p in path], tile, 12, cap_tile="wood_end" if tile.startswith("wood") else tile)
        b.smooth = False
        for t in (.16, .84):
            b.loft([((0, 0, high * t - .03), ring(t) + .012, ring(t) + .012, None), ((0, 0, high * t + .03), ring(t) + .012, ring(t) + .012, None)], "metal_dark", 12, caps=False)
    b.smooth = False


def woodpile(b, rng, x, y, turn=0, wide=1.7, rows=4):
    with b.at((x, y, 0), turn):
        for r in range(rows):
            for i in range(int(wide / .24) - r % 2):
                at = -wide / 2 + .12 + i * .24 + (r % 2) * .12
                b.tube((at, -.4 + rng.uniform(-.04, .04), .12 + r * .2), (at, .4 + rng.uniform(-.04, .04), .12 + r * .2), .115, .11, "bark_pine", 7, cap_tile="wood_end")
        for s in (-1, 1):
            post(b, s * (wide / 2 + .06), 0, 0, rows * .22 + .2, .09)
        b.solid((0, 0, rows * .11), (wide + .1, .85, rows * .22))


def fence(b, rng, x0, x1, tile="wood_grey", broken=.15, high=.95):
    count = max(1, round((x1 - x0) / 1.6))
    step = (x1 - x0) / count
    for i in range(count + 1):
        b.box((x0 + i * step, 0, high / 2), (.13, .13, high + rng.uniform(-.05, .1)), "wood_dark", (rng.uniform(-4, 4), rng.uniform(-4, 4), 0), .85)
    for i in range(count):
        for z in (high * .42, high * .82):
            if rng.random() > broken:
                b.box((x0 + (i + .5) * step, -.04, z), (step + .1, .05, .13), tile, (0, rng.uniform(-4, 4), 0), ends="wood_end")
            else:
                b.box((x0 + (i + .35) * step, -.06, z * .5), (step * .8, .05, .13), tile, (0, 28, 0), ends="wood_end")


def ivy(b, rng, x, z, wide, high, y=-.08, tones=GREEN):
    """Climbing plant on a wall that looks at -Y."""
    start = b.here()
    for _ in range(int(wide * high * 26)):
        u, v = rng.uniform(-.5, .5), rng.random()
        if abs(u) > .5 * (1 - v * .6):
            continue
        at, size = Vector((x + u * wide, y - rng.uniform(0, .08), z + v * high)), rng.uniform(.1, .19)
        ids = [b.vert(at + Vector((-size * .5, 0, 0))), b.vert(at + Vector((0, -.04, -size * .8))), b.vert(at + Vector((size * .5, 0, 0))), b.vert(at + Vector((0, -.03, size * .5)))]
        b.face(ids, tones[rng.randrange(1, 4)])
    for i in range(start, b.here()):
        b.tremble[i] = .25


def weeds(b, rng, spots, size=.4):
    """Tufts that hide where a building meets the ground."""
    from nature import blade
    for x, y in spots:
        start = b.here()
        for i in range(6):
            a = TAU * i / 6 + rng.uniform(-.4, .4)
            base = Vector((x, y, 0)) + around(a, .08)
            blade(b, base, base + around(a, size * .4, size * rng.uniform(.7, 1.2)), .04, ("grass_mid", "grass_light", "grass_dark")[i % 3], rng)
        b.face_up(start)
        b.breeze(start, .1, 0, size, 1.4, .3)


def rim(wide, long, step=1.5):
    """Spots around a rectangle."""
    spots = []
    for x in range(int(wide / step) + 1):
        spots += [(-wide / 2 + x * step, -long / 2 - .25), (-wide / 2 + x * step + .4, long / 2 + .25)]
    for y in range(int(long / step) + 1):
        spots += [(-wide / 2 - .25, -long / 2 + y * step + .3), (wide / 2 + .25, -long / 2 + y * step)]
    return spots


# ---- The places ----------------------------------------------------------------------------------
def cabin(b, rng):
    """The ranger's log cabin: somebody has kept the fire burning."""
    w, l, h, r = 6.4, 5.2, 2.7, .16
    footing(b, w + .3, l + .3, .35)
    b.box((0, 0, .33), (w, l, .1), "wood_dark")
    holes = [(-.55, .55, 0, 2.4), (1.35, 2.55, 1.2, 2.2), (-2.55, -1.35, 1.2, 2.2)]
    for i in range(8):
        z = .42 + r + i * (r * 2 - .03)
        for y in (-l / 2, l / 2):
            spans = [(-w / 2 - .3, w / 2 + .3)]
            if y < 0:
                cut = sorted((a, c) for a, c, z0, z1 in holes if z0 + .3 < z < z1 + .4)
                spans, start = [], -w / 2 - .3
                for a, c in cut:
                    spans.append((start, a))
                    start = c
                spans.append((start, w / 2 + .3))
            for a, c in spans:
                b.tube((a, y, z), (c, y, z), r, r, "log_side", 8, cap_tile="wood_end")
        for x in (-w / 2, w / 2):
            b.tube((x, -l / 2 - .3, z + r), (x, l / 2 + .3, z + r), r, r, "log_side", 8, cap_tile="wood_end")
    top = .42 + 8 * (r * 2 - .03) + r
    for side in (-1, 1):
        with b.at((0, side * l / 2, 0), 90 if False else 0):
            for i in range(5):
                half = (w / 2) * (1 - (i + .4) / 5.4)
                b.tube((-half, 0, top + r + i * r * 1.9), (half, 0, top + r + i * r * 1.9), r, r, "log_side", 8, cap_tile="wood_end")
    roof(b, rng, w, l, top - .05, 1.95, ("shingle", "shingle", "wood_dark"), .6, 7)
    with b.at((0, -l / 2, 0)):
        door(b, 0, 1.0, 2.0, "wood_red", z=.38)
        window(b, 1.95, 2.05, 1.1, .95, True, "wood_light", "wood_green")
        window(b, -1.95, 2.05, 1.1, .95, True, "wood_light", "wood_green")
        b.box((0, -.1, 2.75), (.5, .05, .3), "wood_light")
        for s in (-1, 1):       # antlers over the door
            b.loft([((s * .06, -.14, 2.75), .03, .03, None), ((s * .34, -.2, 2.95), .025, .025, None), ((s * .4, -.2, 3.25), .006, .006, None)], "bone", 5)
            b.tube((s * .3, -.2, 2.92), (s * .52, -.22, 3.02), .02, .005, "bone", 4)
    # Porch.
    for i in range(7):
        b.box((-w / 2 + (i + .5) * w / 7, -l / 2 - .85, .34), (1.7, .06, w / 7 - .02), "wood_mid", (0, 0, 90) if False else (90, 0, 90), ends="wood_end")
    for x in (-w / 2 + .1, -1.1, 1.1, w / 2 - .1):
        post(b, x, -l / 2 - 1.6, 0, 2.62)
    b.box((0, -l / 2 - 1.6, 2.68), (w + .2, .18, .18), "wood_dark", ends="wood_end")
    slope_rows = 4
    for i in range(slope_rows):
        b.box((0, -l / 2 - 1.9 + i * .52, 2.72 + i * .17), (w + .7, .62, .08), "shingle" if i % 2 else "wood_dark", (-14, 0, 0) if False else (17, 0, 0))
    for x0, x1 in ((-w / 2 + .1, -1.1), (1.1, w / 2 - .1)):
        b.box(((x0 + x1) / 2, -l / 2 - 1.6, 1.05), (x1 - x0, .08, .1), "wood_light")
        for k in range(4):
            b.box((x0 + (x1 - x0) * (k + .5) / 4, -l / 2 - 1.6, .7), (.06, .06, .7), "wood_light")
    steps(b, 0, -l / 2 - 2.15, 1.6, 2)
    lantern(b, -.95, -l / 2 - 1.45, 2.6)
    with b.at((2.35, -l / 2 - .8, .37), -20):       # rocking chair
        b.box((0, 0, .42), (.5, .46, .06), "wood_light")
        b.box((0, .22, .78), (.5, .05, .7), "wood_light", (-10, 0, 0))
        for s in (-1, 1):
            b.box((s * .22, 0, .06), (.05, .8, .06), "wood_dark")
            b.box((s * .22, -.18, .24), (.05, .05, .36), "wood_dark")
            b.box((s * .22, .18, .24), (.05, .05, .36), "wood_dark")
    chimney(b, w / 2 + .32, .7, 0, 5.4)
    woodpile(b, rng, -w / 2 - .75, .3, 90, 2.6, 5)
    ivy(b, rng, -2.4, .4, 1.2, 2.3, l * -.5 - .2)
    weeds(b, rng, rim(w + .4, l + .4))
    b.solid((0, 0, 1.8), (w + .5, l + .5, 3.6))
    b.solid((w / 2 + .32, .7, 2.5), (.9, .9, 5))
    b.solid((-w / 2 + .8, -l / 2 - 1, .7), (1.9, 1.5, 1.2))
    b.solid((w / 2 - .8, -l / 2 - 1, .7), (1.9, 1.5, 1.2))
    b.mark("search", (0, -l / 2 - 1.3, 0))


def barn(b, rng):
    """Red barn with a broken-backed roof, white trims and light between the boards."""
    w, l, h = 8.0, 9.6, 3.6
    footing(b, w, l, .3)
    red = ("wood_red", "wood_red", "wood_red", "wood_mid")
    crest = lambda x: h + (2.0 if abs(x) < w * .29 else 2.0 * (w / 2 - abs(x)) / (w * .21)) + (1.15 * (1 - abs(x) / (w * .29)) if abs(x) < w * .29 else 0)
    for side in (-1, 1):
        with b.at((0, side * l / 2, 0), 0 if side < 0 else 180):
            holes = [(-1.6, 1.6, 0, 3.1), (-.7, .7, 3.95, 5.1)] if side < 0 else [(-.6, .6, 3.9, 5.0)]
            boards(b, -w / 2, w / 2, .1, crest, red, rng, holes, True, .1, .32)
            for x in (-w / 2, w / 2):
                b.box((x, -.06, h / 2 + .1), (.24, .16, h), "wood_white")
            b.box((0, -.09, h + .12), (w + .1, .08, .2), "wood_white")
            if side < 0:
                for x in (-1.7, 1.7):
                    b.box((x, -.09, 1.6), (.22, .12, 3.2), "wood_white")
                b.box((0, -.09, 3.2), (3.6, .12, .22), "wood_white")
                for x in (-.8, .8):
                    b.box((x, -.09, 4.5), (.14, .1, 1.3), "wood_white")
                for z in (3.9, 5.15):
                    b.box((0, -.09, z), (1.75, .1, .14), "wood_white")
                b.box((0, .3, 4.5), (1.4, .05, 1.2), "hay")
                b.box((0, .5, 1.6), (3.2, .05, 3.1), "lantern")     # warm light inside
                for i in range(5):
                    b.box((-1.3 + i * .62, .3, .35 + .3 * (i % 2)), (.6, .5, .7 + .6 * (i % 2)), "hay")
                for x in (-.9, .7):
                    post(b, x, .35, 0, 3.1, .16)
                b.lamp((0, -1.2, 1.9), "warm", 9, 2.4)
                for s in (-1, 1):       # sliding doors, half open
                    with b.at((s * 2.35, -.2, 0)):
                        boards(b, -.85, .85, .1, 3.0, "wood_red", rng, (), True, .07, .3)
                        for t in (30, -30):
                            b.box((0, -.07, 1.55), (3.1, .05, .15), "wood_white", (0, 90 - t, 0))
                        for z in (.2, 2.9):
                            b.box((0, -.07, z), (1.7, .06, .16), "wood_white")
                        for x in (-.8, .8):
                            b.box((x, -.07, 1.55), (.14, .06, 2.8), "wood_white")
                b.box((0, -.16, 3.36), (6.6, .08, .1), "metal_dark")
    for side in (-1, 1):
        with b.at((side * w / 2, 0, 0), 90 * side):
            boards(b, -l / 2, l / 2, .1, h, red, rng, [(-2.9, -1.9, 1.5, 2.4), (1.9, 2.9, 1.5, 2.4)], True, .1, .32, .04)
            window(b, -2.4, 1.95, .9, .8, side > 0, "wood_white")
            window(b, 2.4, 1.95, .9, .8, False, "wood_white", boarded=True)
    for side in (-1, 1):
        slope(b, rng, side * (w / 2 + .4), h - .75, side * w * .29, h + 2.05, -l / 2 - .4, l / 2 + .4, ("tin", "tin", "tin_rust"), 4)
        slope(b, rng, side * w * .3, h + 1.98, 0, h + 3.2, -l / 2 - .4, l / 2 + .4, ("tin", "tin_rust", "tin"), 3, .04)
    b.box((0, 0, h + 3.3), (.34, l + 1, .12), "tin_rust")
    b.box((0, -l / 2 - .7, h + 2.75), (.16, 1.4, .16), "wood_dark")
    b.tube((0, -l / 2 - 1.15, h + 1.4), (0, -l / 2 - 1.15, h + 2.7), .02, .02, "rope", 4)
    # Cupola and weather vane.
    b.box((0, 0, h + 3.7), (1.0, 1.0, .9), "wood_white")
    b.loft([((0, 0, h + 4.1), .85, .85, None), ((0, 0, h + 4.75), .04, .04, None)], "tin_rust", 4)
    b.tube((0, 0, h + 4.7), (0, 0, h + 5.6), .02, .015, "metal_dark", 4)
    b.box((0, 0, h + 5.3), (.7, .02, .05), "metal_dark", (0, 0, 35))
    for x, y, z, t in ((3.1, -l / 2 - 1.1, 0, 12), (4.1, -l / 2 - .8, 0, -8), (3.55, -l / 2 - .95, .62, 4)):
        with b.at((x, y, z), t):
            b.box((0, 0, .31), (1.0, .62, .6), "hay")
            for s in (-.25, .25):
                b.box((s, 0, .31), (.04, .65, .63), "rope")
    barrel(b, -4.2, -l / 2 - .7)
    weeds(b, rng, rim(w + .3, l + .3), .5)
    b.solid((0, 0, 2.6), (w + .3, l + .3, 5.2))
    b.solid((3.6, -l / 2 - 1, .5), (2.1, .8, 1.2))
    b.solid((-4.2, -l / 2 - .7, .4), (.7, .7, .8))
    b.mark("search", (0, -l / 2 - .9, 0))


def farmhouse(b, rng):
    """Two floors, blue boards and a veranda. Abandoned in a hurry: one light is still on."""
    w, l, h = 7.2, 6.0, 5.2
    footing(b, w, l, .45, "brick")
    blue = ("wood_blue", "wood_blue", "wood_blue", "wood_grey")
    for side in (-1, 1):
        with b.at((0, side * l / 2, 0), 0 if side < 0 else 180):
            boards(b, -w / 2, w / 2, .4, h, blue, rng, [(-.55, .55, 0, 2.5)] if side < 0 else (), False, .09, .26, .02)
            boards(b, -w / 2 + .1, w / 2 - .1, h, gable(w - .2, h, 2.3), blue, rng, (), True, .09, .26)
            b.box((0, -.07, 2.95), (w + .1, .08, .16), "wood_white")
            for x in (-w / 2, w / 2):
                b.box((x, -.04, h / 2 + .2), (.2, .2, h), "wood_white")
            if side < 0:
                door(b, 0, 1.0, 2.05, "wood_green", "wood_white", 26, .45)
                window(b, -2.2, 1.7, 1.1, 1.25, False, boarded=True)
                window(b, 2.2, 1.7, 1.1, 1.25, True, shutters="wood_dark")
                window(b, -2.0, 4.1, 1.0, 1.2, True, shutters="wood_dark")
                window(b, 2.0, 4.1, 1.0, 1.2, False, shutters="wood_dark")
                window(b, 0, 4.1, .8, 1.2, False)
                window(b, 0, 6.15, .7, .7, False)
            else:
                window(b, -1.6, 1.7, 1.0, 1.2, False, boarded=True)
                window(b, 1.6, 4.1, 1.0, 1.2, False)
    for side in (-1, 1):
        with b.at((side * w / 2, 0, 0), 90 * side):
            boards(b, -l / 2, l / 2, .4, h, blue, rng, (), False, .09, .26, .03)
            window(b, -1.4, 1.7, 1.0, 1.2, side < 0)
            window(b, 1.4, 4.1, 1.0, 1.2, False, boarded=side > 0)
    roof(b, rng, w, l, h, 2.45, ("shingle_blue", "shingle_blue", "shingle_blue", "wood_dark"), .5, 7, .05, trim="wood_white")
    # Veranda round the front.
    y = -l / 2 - 1.8
    b.box((0, -l / 2 - .95, .42), (w + .6, 1.9, .1), "wood_grey")
    for i in range(6):
        b.box((-w / 2 + (i + .5) * w / 6, y + .02, .2), (w / 6 - .05, .06, .4), "wood_white")
    for x in (-w / 2, -w / 4 - .4, w / 4 + .4, w / 2):
        post(b, x, y + .12, .45, 2.75, .13, "wood_white")
        for s in (-1, 1):
            b.box((x + s * .17, y + .12, 2.55), (.34, .06, .08), "wood_white", (0, s * -45, 0))
    for i in range(4):
        b.box((0, y - .15 + i * .55, 2.86 + i * .14), (w + 1.0, .64, .08), "shingle_blue", (14, 0, 0))
    for x0, x1 in ((-w / 2, -w / 4 - .4), (w / 4 + .4, w / 2)):
        b.box(((x0 + x1) / 2, y + .12, 1.25), (x1 - x0, .08, .09), "wood_white")
        for k in range(5):
            b.box((x0 + (x1 - x0) * (k + .5) / 5, y + .12, .85), (.05, .05, .8), "wood_white")
    steps(b, 0, y - .55, 1.7, 3, "wood_grey")
    chimney(b, -1.9, 1.2, h + .8, h + 3.3, "brick", True, .75)
    lantern(b, .95, y + .3, 2.8)
    # Porch swing.
    b.box((-2.4, y + 1.0, 1.0), (1.4, .5, .07), "wood_light")
    b.box((-2.4, y + 1.24, 1.3), (1.4, .06, .5), "wood_light", (-8, 0, 0))
    for x in (-3.05, -1.75):
        b.tube((x, y + 1.0, 1.0), (x, y + 1.0, 2.85), .015, .015, "rope", 4)
    ivy(b, rng, 3.0, .5, 1.5, 3.6, -l / 2 - .06)
    with b.at((w / 2, 0, 0), 90):
        ivy(b, rng, .4, .3, 3.0, 3.8)
    weeds(b, rng, rim(w + .3, l + .3), .5)
    b.solid((0, 0, 3), (w + .3, l + .3, 6))
    b.solid((-w / 4 - .9, -l / 2 - .95, .8), (w / 2 - 1.4, 1.9, 1.4))
    b.solid((w / 4 + .9, -l / 2 - .95, .8), (w / 2 - 1.4, 1.9, 1.4))
    b.mark("search", (0, -l / 2 - 1.5, 0))


def chapel(b, rng):
    """White chapel with a bell tower, still the highest roof of the valley."""
    w, l, h = 5.4, 7.6, 3.5
    footing(b, w, l, .5)
    white = ("wood_white", "wood_white", "wood_white", "wood_grey")
    for side in (-1, 1):
        with b.at((side * w / 2, 0, 0), 90 * side):
            boards(b, -l / 2, l / 2, .4, h, white, rng, (), False, .09, .24, .03)
            for x in (-2.2, 0, 2.2):
                window(b, x, 2.0, .7, 1.5, x == 0 or side < 0, "wood_dark", tone="violet")
                b.loft([((x, -.03, 2.75), .35, .04, None), ((x, -.03, 3.1), .03, .03, None)], "window" if x == 0 or side < 0 else "glass", 4)
        with b.at((0, side * l / 2, 0), 0 if side < 0 else 180):
            boards(b, -w / 2, w / 2, .4, gable(w, h, 2.9), white, rng, (), True, .09, .24)
            if side > 0:
                window(b, 0, 3.6, 1.1, 1.1, True, "wood_dark", tone="violet")
    roof(b, rng, w, l, h, 3.0, ("shingle", "wood_dark", "shingle"), .4, 7, .03)
    # Tower at the front.
    with b.at((0, -l / 2 - .5, 0)):
        t = 2.3
        for side in range(4):
            with b.at((0, 0, 0), 90 * side):
                with b.at((0, -t / 2, 0)):
                    boards(b, -t / 2, t / 2, .3, 6.3, white, rng, [(-.55, .55, 0, 2.6)] if side == 0 else (), True, .09, .24)
                    b.box((0, -.03, 6.35), (t + .3, .3, .16), "wood_dark")
                    if side == 0:
                        door(b, 0, 1.05, 2.1, "wood_red", "wood_dark", 0, .5)
                        window(b, 0, 4.3, .6, 1.1, True, "wood_dark")
                for x in (-1, 1):
                    post(b, x * (t / 2 - .1), -t / 2 + .1, 6.4, 8.0, .18, "wood_white")
        b.box((0, 0, 8.05), (t + .3, t + .3, .16), "wood_dark")
        b.loft([((0, 0, 8.1), 1.75, 1.75, None), ((0, 0, 9.0), .95, .95, None), ((0, 0, 11.3), .05, .05, None)], ("shingle", "shingle"), 4, twist=0)
        b.smooth = True
        b.loft([((0, 0, 7.75), .1, .1, None), ((0, 0, 7.6), .24, .24, None), ((0, 0, 7.25), .3, .3, None), ((0, 0, 7.0), .42, .42, None)], "paint_yellow", 10)
        b.smooth = False
        b.tube((0, 0, 11.2), (0, 0, 12.0), .03, .02, "metal_dark", 5)
        b.box((0, 0, 11.75), (.42, .04, .05), "metal_dark")
        steps(b, 0, -t / 2 - .85, 1.7, 3, "stone_mid")
        b.solid((0, 0, 3.5), (t + .3, t + .3, 7))
        b.mark("perch", (.9, -.9, 8.1))
        b.mark("search", (0, -t / 2 - .7, 0))
    ivy(b, rng, 1.7, .5, 1.6, 3.4, -l / 2 - .1)
    weeds(b, rng, rim(w + .3, l + .3), .45)
    b.solid((0, 0, 2.6), (w + .3, l + .3, 5.2))


def graveyard(b, rng):
    """Old stones inside an iron fence, with pumpkins and candles."""
    for i in range(9):
        x, y = -3.2 + (i % 3) * 3.2 + rng.uniform(-.3, .3), -2.2 + (i // 3) * 2.2 + rng.uniform(-.2, .2)
        with b.at((x, y, 0), rng.uniform(-9, 9), (rng.uniform(-8, 6), rng.uniform(-7, 7))):
            kind = i % 4
            tile = ("stone_mid", "stone_light", "stone_dark")[i % 3]
            if kind == 0:
                b.box((0, 0, .42), (.62, .16, .84), tile)
                b.loft([((0, .08, .82), .31, .26, None), ((0, -.08, .82), .31, .26, None)], tile, 10)
            elif kind == 1:
                b.box((0, 0, .1), (.7, .5, .2), "stone_dark")
                b.box((0, 0, .75), (.17, .16, 1.2), tile)
                b.box((0, 0, 1.02), (.62, .15, .17), tile)
            elif kind == 2:
                b.box((0, 0, .1), (.6, .6, .2), "stone_dark")
                b.loft([((0, 0, .2), .24, .24, None), ((0, 0, 1.25), .14, .14, None), ((0, 0, 1.45), .01, .01, None)], tile, 4)
            else:
                b.box((0, 0, .34), (.7, .2, .68), tile, (0, 0, 0), .86)
            b.blob((.2, -.05, .06), (.3, .2, .08), "moss", rng, .2, 0)
        b.box((x, y - .85, .04), (.8, 1.3, .1), "dirt", (0, 0, rng.uniform(-6, 6)), .9)
        if i in (1, 5, 6):
            for k in range(3):
                b.tube((x - .2 + k * .18, y - .35, 0), (x - .2 + k * .18, y - .35, .1 + .05 * k), .03, .03, "paper", 6)
                b.blob((x - .2 + k * .18, y - .35, .16 + .05 * k), (.018, .018, .045), "flame", rng, 0, 0)
            b.lamp((x, y - .4, .4), "warm", 4, 1.0)
    for side in range(4):
        length = 9.6 if side % 2 == 0 else 7.6
        off = -3.8 if side % 2 == 0 else -4.8
        with b.at((0, 0, 0), 90 * side):
            with b.at((0, off, 0)):
                for i in range(int(length / .32) + 1):
                    x = -length / 2 + i * .32
                    if side == 0 and abs(x) < .8:
                        continue
                    b.box((x, 0, .5), (.03, .03, 1.0), "metal_dark", (0, rng.uniform(-2, 2), 0))
                    b.loft([((x, 0, .98), .035, .035, None), ((x, 0, 1.14), .002, .002, None)], "metal_dark", 4)
                for z in (.2, .85):
                    for s in ((-1, 1) if side == 0 else (0,)):
                        wide = length / 2 - .8 if side == 0 else length
                        b.box((s * (.8 + wide / 2), 0, z), (wide, .03, .05), "metal_dark")
                for x in ((-length / 2, -.85, .85) if side == 0 else (-length / 2,)):
                    b.box((x, 0, .65), (.34, .34, 1.3), "cobble")
                    b.box((x, 0, 1.34), (.42, .42, .1), "stone_dark")
                if side:
                    b.solid((0, 0, .6), (length, .2, 1.2))
                else:
                    for s in (-1, 1):
                        b.solid((s * (.8 + (length / 2 - .8) / 2), 0, .6), (length / 2 - .8, .2, 1.2))
    b.mark("search", (0, .3, 0))


def shop(b, rng):
    """Roadside petrol station with its sign still flickering."""
    w, l, h = 7.6, 5.0, 3.3
    footing(b, w, l, .25, "concrete")
    for side in (-1, 1):
        with b.at((side * w / 2, 0, 0), 90 * side):
            b.box((0, 0, h / 2), (l, .2, h), "brick")
            for i in range(4):
                for k in range(3):
                    b.box((-l / 2 + (i + .5) * l / 4, -.1, .55 + k * 1.05), (l / 4 - .01, .06, 1.04), "brick")
            window(b, 0, 1.9, 1.3, .8, side < 0, "metal_mid", tone="cold")
    with b.at((0, l / 2, 0), 180):
        for i in range(6):
            for k in range(3):
                b.box((-w / 2 + (i + .5) * w / 6, 0, .55 + k * 1.05), (w / 6 - .01, .2, 1.04), "brick")
    with b.at((0, -l / 2, 0)):
        for x in (-w / 2 + .2, -.9, .9, w / 2 - .2):
            b.box((x, 0, h / 2), (.4 if abs(x) > 2 else .2, .24, h), "brick")
        for x in (-2.3, 2.3):
            b.box((x, 0, .45), (2.7, .2, .9), "brick")
            b.box((x, 0, 1.75), (2.7, .06, 1.7), "window" if x > 0 else "glass")
            for k in (-.65, .65):
                b.box((x + k, -.04, 1.75), (.06, .08, 1.7), "metal_mid")
            b.box((x, -.06, 2.62), (2.8, .1, .1), "metal_mid")
        b.box((-2.3, -.1, 1.5), (3.0, .05, .24), "wood_grey", (0, 12, 0))
        b.box((-2.2, -.13, 2.05), (2.8, .05, .22), "wood_mid", (0, -9, 0))
        door(b, 0, 1.2, 2.2, "paint_teal", "metal_mid", 0, .1)
        b.lamp((2.3, -1.2, 1.8), "cold", 7, 2.0)
        b.box((0, -.1, 2.95), (w + .1, .3, .6), "paint_yellow")
        for i in range(9):
            b.box((-w / 2 + .5 + i * .82, -.27, 2.95), (.4, .04, .46), "paint", (0, 24, 0))
    b.box((0, 0, h + .08), (w + .5, l + .5, .2), "concrete")
    b.box((1.8, .8, h + .5), (1.3, 1.0, .7), "metal_mid")
    b.tube((1.8, .28, h + .5), (1.8, .22, h + .5), .3, .3, "metal_dark", 10)
    # Canopy with two pumps.
    y = -l / 2 - 3.6
    for x in (-2.4, 2.4):
        b.box((x, y, 1.8), (.24, .24, 3.6), "metal_light")
        b.solid((x, y, 1.5), (1.4, 1.0, 3))
        b.box((x, y, .1), (1.7, 1.1, .22), "concrete")
        for s in (-.5, .5):
            with b.at((x + s, y, .2)):
                b.box((0, 0, .75), (.52, .42, 1.5), "paint" if s < 0 else "paint_teal")
                b.box((0, -.22, 1.15), (.4, .03, .36), "paper")
                b.box((0, 0, 1.56), (.56, .46, .12), "metal_dark")
                b.loft([((.28, 0, 1.0), .025, .025, None), ((.44, -.05, .6), .025, .025, None), ((.32, -.12, .45), .025, .025, None)], "rubber", 5)
    b.box((0, y, 3.72), (7.2, 3.8, .3), "wood_white")
    b.box((0, y - 1.92, 3.72), (7.3, .08, .38), "paint")
    b.box((0, y, 3.55), (.4, 2.6, .06), "lantern")
    b.lamp((0, y, 3.0), "warm", 10, 2.6)
    # Tall sign.
    with b.at((-w / 2 - 1.2, y - .5, 0), 0, (0, 4)):
        for x in (-.7, .7):
            b.box((x, 0, 2.6), (.14, .14, 5.2), "metal_mid")
        b.box((0, 0, 5.3), (2.1, .26, 1.4), "paint_teal")
        b.box((0, -.15, 5.3), (1.8, .04, 1.1), "lantern")
        b.loft([((0, -.19, 4.95), .18, .02, None), ((0, -.19, 5.25), .3, .02, None), ((0, -.19, 5.8), .01, .02, None)], "paint", 8)     # a drop
        b.lamp((0, -.8, 5.2), "ember", 7, 1.6)
        b.solid((0, 0, 2.5), (1.7, .4, 5))
    with b.at((w / 2 - .9, -l / 2 - .5, 0)):            # drinks machine
        b.box((0, 0, .95), (.9, .7, 1.9), "paint")
        b.box((-.1, -.36, 1.1), (.6, .04, 1.2), "window")
        b.solid((0, 0, 1), (.9, .7, 2))
    weeds(b, rng, rim(w + .3, l + .3), .4)
    b.solid((0, 0, 1.8), (w + .2, l + .2, 3.6))
    b.mark("search", (0, -l / 2 - .9, 0))


def lookout(b, rng):
    """Fire lookout: the tower that is seen from everywhere."""
    top, foot, head = 8.2, 2.5, 1.7
    corner = lambda z, sx, sy: Vector((sx, sy, 0)) * (foot + (head - foot) * z / top) + Vector((0, 0, z))
    for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
        b.tube(corner(0, sx, sy), corner(top, sx, sy), .17, .14, "bark_pine", 7)
        b.box(corner(0, sx, sy) + Vector((0, 0, .1)), (.6, .6, .3), "concrete")
        b.solid(corner(1, sx, sy), (.5, .5, 2.4))
    for level in range(3):
        z0, z1 = level * top / 3 + .3, (level + 1) * top / 3
        for a, c in (((-1, -1), (1, -1)), ((1, -1), (1, 1)), ((1, 1), (-1, 1)), ((-1, 1), (-1, -1))):
            b.tube(corner(z0, *a), corner(z1, *c), .06, .06, "wood_grey", 5)
            b.tube(corner(z0, *c), corner(z1, *a), .06, .06, "wood_grey", 5)
            b.tube(corner(z1, *a), corner(z1, *c), .09, .09, "wood_dark", 5)
    for i in range(10):
        b.box((-2.6 + (i + .5) * .52, 0, top + .05), (5.2, .09, .5), "wood_mid", (0, 0, 90) if False else (90, 0, 90), ends="wood_end")
    # Cabin with windows on its four sides.
    for side in range(4):
        with b.at((0, 0, 0), 90 * side):
            with b.at((0, -1.7, top + .1)):
                boards(b, -1.7, 1.7, 0, 1.0, "wood_green", rng, [(-.45, .45, 0, 2)] if side == 0 else (), False, .08, .25)
                for x in (-1.7, -.6, .6, 1.7):
                    post(b, x, 0, 0, 2.3, .13, "wood_white")
                b.box((0, 0, 2.25), (3.5, .12, .14), "wood_white")
                for x in (-1.15, 0, 1.15):
                    if side or x:
                        b.box((x, .02, 1.6), (.98 if x else 1.1, .04, 1.1), "window" if side in (0, 1) else "glass")
                if side == 0:
                    door(b, 0, .86, 2.0, "wood_light", "wood_white")
            for x in range(6):
                b.box((-2.55 + x * 1.02, -2.55, top + .6), (.07, .07, 1.1), "wood_light")
            b.box((0, -2.55, top + 1.12), (5.2, .08, .09), "wood_light")
            b.box((0, -2.55, top + .66), (5.2, .05, .07), "wood_light")
    b.loft([((0, 0, top + 2.45), 3.0, 3.0, None), ((0, 0, top + 2.55), 3.0, 3.0, None), ((0, 0, top + 4.0), .1, .1, None)], ("tin_rust", "tin_rust"), 4)
    b.tube((.3, .3, top + 3.7), (.3, .3, top + 5.4), .03, .02, "metal_mid", 5)
    b.blob((.3, .3, top + 5.45), .08, "ember", rng, 0, 1)
    b.lamp((0, -2.4, top + 1.9), "warm", 13, 3.2)
    # Zigzag stairs on the front.
    for flight in range(3):
        z0, z1 = flight * top / 3, (flight + 1) * top / 3
        s = 1 if flight % 2 == 0 else -1
        for i in range(9):
            t = (i + .5) / 9
            b.box((s * (-1.7 + 3.4 * t), -3.1 + flight * .12, z0 + (z1 - z0) * t), (.36, .8, .07), "wood_light")
        for y in (-3.5, -2.7):
            b.tube((-1.75 * s, y + flight * .12, z0 + .05), (1.75 * s, y + flight * .12, z1), .05, .05, "wood_dark", 5)
        b.box((s * 2.1, -3.0, z1), (.9, 1.2, .08), "wood_mid")
    crate(b, 1.0, .9, 0, .7, 14)
    crate(b, -.2, 1.2, 0, .6, -20, "wood_grey")
    b.solid((.5, 1.0, .5), (1.9, .9, 1))
    b.solid((0, -3.1, .8), (3.6, .8, 1.6))
    weeds(b, rng, [(-2.4, -2.4), (2.4, -2.4), (2.4, 2.4), (-2.4, 2.4), (0, 2.6), (-2.2, .4)], .5)
    b.mark("search", (.5, 1.9, 0))
    b.mark("perch", (2.55, -2.55, top + 1.15))


def windmill(b, rng):
    """Stone foot and wooden tower. The sails are another model, because they turn."""
    b.loft([((0, 0, -.1), 2.5, 2.5, None), ((0, 0, 2.2), 2.25, 2.25, None)], "cobble", 10)
    for k in range(3):
        for i in range(10):
            a = TAU * (i + .5 * (k % 2)) / 10
            r = 2.52 - k * .1
            with b.at(around(a, r, .35 + k * .72), math.degrees(a) + 90):
                b.box((0, 0, 0), (1.42, .2, .7), "cobble")
    b.box((0, 0, 2.3), (5.3, 5.3, .16), "wood_dark")
    for i in range(16):
        a = TAU * i / 16
        b.box(around(a, 2.75, 2.8), (.07, .07, .9), "wood_light")
    b.loft([(around(TAU * i / 16, 2.75, 3.25), .05, .05, None) for i in range(17)], "wood_light", 4, caps=False)
    b.loft([((0, 0, 2.3), 2.0, 2.0, None), ((0, 0, 4.6), 1.62, 1.62, None), ((0, 0, 7.0), 1.3, 1.3, None)], ("wood_white", "wood_white"), 8)
    for i in range(8):
        a = TAU * i / 8 + TAU / 16 * 0 + math.pi / 8
        b.tube(around(a, 2.02, 2.3), around(a, 1.32, 7.0), .07, .06, "wood_dark", 5)
    b.smooth = True
    b.loft([((0, 0, 6.95), 1.55, 1.55, None), ((0, 0, 7.3), 1.6, 1.6, None), ((0, 0, 8.1), 1.15, 1.15, None), ((0, 0, 8.6), .3, .3, None)], ("wood_dark", "shingle", "shingle"), 12)
    b.smooth = False
    b.tube((0, -1.2, 7.6), (0, -2.15, 7.6), .16, .14, "wood_dark", 8)
    b.mark("sails", (0, -2.1, 7.6))
    with b.at((0, -2.46, 0)):
        door(b, 0, 1.0, 1.95, "wood_blue")
    with b.at((0, -1.78, 0), 0, (-9, 0)):
        window(b, 0, 4.4, .7, .9, True, "wood_light")
    with b.at((1.7, -.0, 0), 90, (-9, 0)):
        window(b, 0, 4.1, .6, .8, True, "wood_light")
    for x, y, t in ((2.6, -1.9, 10), (3.1, -1.4, 40), (2.8, -1.65, 0)):
        b.smooth = True
        b.blob((x, y, .28 if t else .72), (.34, .26, .34), "canvas", rng, .05, 1)
        b.smooth = False
    weeds(b, rng, [tuple(around(TAU * i / 12, 2.75))[:2] for i in range(12) if i != 9], .45)
    b.solid((0, 0, 3.5), (4.4, 4.4, 7))
    b.solid((0, 0, 1.2), (4.4, 4.4, 2.4), 45)
    b.solid((2.8, -1.6, .4), (1, 1, .8))
    b.mark("search", (0, -3.1, 0))


def sails(b, rng):
    """Turns around Y, with the hub at the origin."""
    b.tube((0, .1, 0), (0, -.3, 0), .26, .2, "wood_dark", 8)
    for i in range(4):
        with b.at((0, -.12, 0), 0, (0, 90 * i + 12)):
            b.box((0, 0, 2.1), (.13, .1, 4.2), "wood_dark")
            for k in range(9):
                b.box((.42, 0, .85 + k * .4), (.86, .04, .05), "wood_light", (0, 0, 14))
            for x in (.1, .82):
                b.box((x, .0, 2.45), (.05, .05, 3.5), "wood_light")
            if i != 2:
                b.box((.46, .05, 2.45 + (.5 if i == 1 else 0)), (.72, .025, 3.3 - (1.1 if i == 1 else 0)), "canvas", (0, 0, 14))


def treehouse(b, rng):
    """A den built around a living tree."""
    b.smooth = True
    b.loft([((0, 0, -.1), .95, .9, None), ((0, 0, .5), .62, .6, None), ((.1, .05, 3.4), .5, .48, None), ((.2, 0, 6.6), .4, .4, None)], "bark_dark", 10)
    from nature import roots, limbs, volume
    roots(b, rng, .62, 7, "bark_dark")
    ends = []
    for i in range(4):
        limbs(b, rng, Vector((.2, 0, 6.2)), (around(TAU * i / 4 + .5, 1) + Vector((0, 0, .9))).normalized(), 1.7, .22, 1, 6, ends, "bark_dark")
    b.smooth = False
    base = 3.3
    for i in range(9):
        b.box((-2.0 + (i + .5) * .445, 0, base), (4.0, .09, .43), "wood_mid", (90, 0, 90), ends="wood_end")
    for a in range(4):
        out = around(TAU * a / 4 + TAU / 8, 1)
        b.tube(Vector((0, 0, 1.7)) + out * .45, Vector((0, 0, base - .05)) + out * 2.2, .09, .09, "bark_pine", 6)
    with b.at((.35, .55, base), 0):
        w, l, h = 2.7, 2.2, 1.75
        for side in range(4):
            wide, deep = (w, l) if side % 2 == 0 else (l, w)
            with b.at((0, 0, 0), 90 * side):
                with b.at((0, -deep / 2, 0)):
                    boards(b, -wide / 2, wide / 2, .05, h if side % 2 else gable(wide, h, 1.0), ("wood_light", "wood_grey", "wood_blue", "wood_red"), rng, [(-.95, -.2, 0, 1.6)] if side == 0 else (), True, .06, .24)
                    if side == 0:
                        b.box((-.58, .12, .8), (.75, .04, 1.55), "canvas")
                        window(b, .65, 1.05, .55, .55, True, "wood_dark")
                    if side == 1:
                        window(b, 0, 1.05, .55, .55, True, "wood_dark")
        roof(b, rng, w, l, h, 1.05, ("wood_grey", "tin_rust", "wood_mid"), .3, 4)
    for x, y in ((-1.95, -1.95), (0, -1.95), (1.95, -1.95), (-1.95, 0), (-1.95, 1.95)):
        post(b, x, y, base, base + .95, .09, "bark_pine")
    for a, c in (((-1.95, -1.95), (-.5, -1.95)), ((.5, -1.95), (1.95, -1.95)), ((-1.95, -1.95), (-1.95, 1.95))):
        for z in (.45, .88):
            b.tube((*a, base + z), (*c, base + z), .025, .025, "rope", 4)
    for i in range(9):          # rope ladder
        b.tube((-.24, -2.02, .3 + i * .36), (.24, -2.02, .3 + i * .36), .03, .03, "wood_light", 5)
    for x in (-.24, .24):
        b.tube((x, -2.02, 0), (x, -2.0, base), .018, .018, "rope", 4)
    lantern(b, -1.5, -1.85, base + 1.0)
    lantern(b, 1.7, -1.7, base - .1)
    start = b.here()
    for i in range(9):
        a = TAU * i / 9
        cluster(b, rng, Vector((.2, 0, 8.2)) + around(a, 1.9 if i % 2 else 1.5, rng.uniform(-.7, .6)), rng.uniform(1.0, 1.35), GREEN, False)
    cluster(b, rng, (.2, 0, 9.3), 1.5, GREEN, False)
    volume(b, start, (.2, 0, 7.4))
    b.shade(start, lambda p: .5 + .5 * min(1, max(0, (p.z - 6.8) / 2.4)))
    b.breeze(start, .24, 6.4, 10, 1.2, .8)
    b.solid((0, 0, 1.6), (1.2, 1.2, 3.2))
    b.mark("search", (0, -2.2, 0))
    b.mark("perch", (-1.95, 1.95, base + .97))


def camper(b, rng):
    """Teal camper with a striped awning, chairs and a string of lights."""
    b.smooth = True
    shape = [(-2.3, .62), (-2.42, 1.3), (-2.0, 2.3), (-1.2, 2.62), (1.3, 2.62), (2.1, 2.3), (2.42, 1.3), (2.3, .62)]
    left, right = [b.vert((x, -1.0, z)) for x, z in shape], [b.vert((x, 1.0, z)) for x, z in shape]
    b.smooth = False
    b.face(left[::-1], "wood_white", [((x + 2.5) / 5, (z - .5) / 2.3) for x, z in shape[::-1]])
    b.face(right, "wood_white", [((x + 2.5) / 5, (z - .5) / 2.3) for x, z in shape])
    b.smooth = True
    for i in range(len(shape)):
        n = (i + 1) % len(shape)
        b.face((left[i], left[n], right[n], right[i]), "wood_white" if i != 0 else "paint_teal")
    b.smooth = False
    for y in (-1.015, 1.015):
        b.box((0, y, .95), (4.7, .04, .62), "paint_teal")
        b.box((0, y * 1.004, 1.29), (4.8, .04, .06), "metal_light")
        b.tube((.5, y - .06 * (1 if y > 0 else -1), .42), (.5, y + .08 * (1 if y > 0 else -1), .42), .4, .4, "rubber", 12, cap_tile="metal_mid")
    b.box((2.9, 0, .5), (1.3, .1, .1), "metal_dark")
    b.box((3.4, 0, .25), (.08, .08, .5), "metal_dark")
    with b.at((0, -1.02, 0)):
        door(b, -.55, .75, 1.75, "paint_teal", "metal_light", 0, .55)
        window(b, 1.1, 1.85, 1.1, .62, True, "metal_light")
        window(b, -1.55, 1.85, .7, .62, True, "metal_light")
        b.box((-.55, -.35, .3), (.8, .4, .08), "metal_mid")
    with b.at((0, 1.02, 0), 180):
        window(b, 0, 1.85, 1.4, .62, False, "metal_light")
    for i in range(10):         # awning
        b.box((-1.7 + i * .38, -1.95, 2.28), (.37, 2.0, .04), "paint" if i % 2 else "paper", (13, 0, 0))
        b.box((-1.7 + i * .38, -2.93, 1.96), (.37, .03, .2), "paint" if i % 2 else "paper")
    for x in (-1.8, 1.8):
        b.tube((x, -2.88, 0), (x, -2.88, 2.05), .03, .03, "metal_light", 5)
    for i in range(12):         # string of lights
        t = i / 11
        at = Vector((-1.8 - 2.2 * t, -2.88 - 1.0 * t, 2.05 + .5 * t - 1.1 * t * (1 - t) * 1.2))
        b.blob(at - Vector((0, 0, .06)), .05, ("lantern", "ember", "spore", "lantern")[i % 4], rng, 0, 0)
    b.tube((-4.0, -3.88, 0), (-4.0, -3.88, 2.65), .06, .05, "bark_pine", 5)
    for x, t, tile in ((-.9, 20, "paint"), (.9, -16, "paint_teal")):
        with b.at((x, -2.6, 0), t):
            b.box((0, 0, .4), (.52, .46, .04), tile)
            b.box((0, .24, .72), (.52, .04, .6), tile, (-14, 0, 0))
            for s in (-1, 1):
                b.box((s * .25, 0, .22), (.03, .5, .03), "metal_light", (38, 0, 0))
                b.box((s * .25, 0, .22), (.03, .5, .03), "metal_light", (-38, 0, 0))
    b.box((0, -2.45, .4), (.6, .5, .05), "wood_light")
    b.box((0, -2.45, .2), (.08, .08, .4), "wood_dark")
    b.tube((.1, -2.45, .43), (.1, -2.45, .58), .05, .05, "paint", 8)
    b.lamp((0, -2.4, 1.8), "warm", 8, 2.4)
    b.lamp((-3.2, -3.4, 1.8), "ember", 6, 1.2)
    barrel(b, 2.1, -1.6, 0, "rust")
    weeds(b, rng, [(-2.2, -.9), (-1.2, .9), (2.0, .9), (1.6, -1.2), (.2, 1.2)], .4)
    b.solid((0, 0, 1.4), (4.9, 2.1, 2.8))
    b.solid((2.1, -1.6, .4), (.7, .7, .9))
    b.solid((0, -2.5, .3), (2.4, .6, .7))
    b.mark("search", (-.55, -1.7, 0))


def bus(b, rng):
    """School bus that left the road. The forest is taking it back."""
    with b.at((0, 0, .1), 0, (0, 0)):
        with b.at((0, 0, 0), 0, (-3, 5)):
            b.box((0, .4, 1.0), (2.4, 7.2, .8), "paint_yellow")
            b.box((0, .4, .72), (2.44, 7.24, .1), "rubber")
            b.box((0, .4, 1.28), (2.44, 7.24, .08), "rubber")
            b.box((0, .4, 2.62), (2.3, 7.1, .3), "paint_yellow")
            b.smooth = True
            b.loft([((0, -3.1, 2.66), 1.13, .22, None), ((0, 3.95, 2.66), 1.13, .22, None)], "wood_white", 10)
            b.smooth = False
            for side in (-1, 1):
                for i in range(8):
                    b.box((side * 1.14, -3.05 + i * .99, 2.0), (.08, .14, 1.1), "paint_yellow")
                    if i < 7 and not (side < 0 and i in (0, 3)):
                        b.box((side * 1.12, -2.56 + i * .99, 2.0), (.04, .84, .92), "window" if (i, side) in ((4, -1), (5, -1), (2, 1)) else "glass")
            for y in (-3.18, 3.98):
                for x in (-1.05, 1.05):
                    b.box((x, y, 2.0), (.18, .1, 1.1), "paint_yellow")
                b.box((0, y, 2.0), (1.94, .05, .95), "glass")
            b.box((0, -3.9, .98), (2.1, 1.5, .75), "paint_yellow", (0, 0, 0), .94)        # bonnet
            b.box((0, -4.66, .85), (1.3, .06, .5), "metal_dark")
            for x in (-.8, .8):
                b.tube((x, -4.62, 1.0), (x, -4.7, 1.0), .15, .15, "metal_light", 10, cap_tile="lantern" if x > 0 else "glass")
                b.tube((x, -3.24, 2.85), (x, -3.32, 2.85), .1, .1, "ember", 8)
            b.box((0, -4.72, .55), (2.3, .12, .2), "metal_dark", (0, 5, 0))
            b.box((0, -3.24, 2.88), (1.2, .06, .26), "paper")
            for x in (-1.08, 1.08):
                for y in (-3.6, 2.6):
                    b.tube((x - .14, y, .42), (x + .14, y, .42), .5, .5, "rubber", 12, cap_tile="metal_mid")
            b.box((1.45, -2.6, 1.3), (.06, .75, 1.7), "paint_yellow", (0, 0, 35))        # open door
            b.box((1.14, -2.55, 1.3), (.05, .8, 1.7), "rubber")
    b.lamp((-1.9, 1.5, 1.9), "warm", 7, 1.6)
    b.lamp((.8, -5.6, 1.0), "cold", 8, 1.8)
    with b.at((-1.25, .5, .3), -90):
        ivy(b, rng, .2, 0, 4.4, 2.6, -.1)
    for i in range(6):
        cluster(b, rng, (rng.uniform(-.9, .9), 3.6 - i * .5, 2.95), rng.uniform(.3, .5), GREEN, False, 14)
    weeds(b, rng, rim(2.6, 8.4, 1.1), .6)
    b.solid((0, -.3, 1.5), (2.7, 8.8, 3))
    b.mark("search", (2.2, -2.6, 0))


def greenhouse(b, rng):
    """Iron and glass, with a garden that went wild inside."""
    w, l, h = 4.8, 7.0, 2.3
    footing(b, w, l, .55, "brick")
    for i in range(6):
        y = -l / 2 + i * l / 5
        for s in (-1, 1):
            b.box((s * w / 2, y, h / 2 + .25), (.1, .1, h - .1), "wood_white")
            b.tube((s * w / 2, y, h + .2), (0, y, h + 1.5), .05, .05, "wood_white", 5)
    for s in (-1, 1):
        for z in (.6, 1.45, h + .2):
            b.box((s * w / 2, 0, z), (.08, l, .08), "wood_white")
        for i in range(5):
            y = -l / 2 + (i + .5) * l / 5
            if rng.random() > .3:
                b.box((s * w / 2, y, 1.0 if i % 2 else 1.9), (.02, l / 5 - .1, .8), "glass")
            if rng.random() > .35:
                b.box((s * w / 4, y, h + .85), (w / 2 + .1, l / 5 - .1, .02), "glass", (0, s * 28.5, 0))
    b.box((0, 0, h + 1.52), (.14, l + .1, .12), "wood_white")
    for y in (-l / 2, l / 2):
        for x in (-.6, .6):
            b.box((x, y, 1.45), (.1, .1, 2.3), "wood_white")
        b.box((0, y, 2.6), (1.3, .1, .1), "wood_white")
    for s in (-1, 1):
        b.box((s * 1.55, .2, .7), (1.0, l - 1.2, .1), "wood_grey")
        b.box((s * 1.55, .2, .35), (.9, l - 1.4, .6), "wood_dark")
        for i in range(6):
            y = -l / 2 + .9 + i * 1.02
            kind = (i + (s > 0)) % 3
            if kind == 0:
                cluster(b, rng, (s * 1.55, y, 1.05), .4, GREEN, False, 18)
                for k in range(4):
                    b.blob((s * 1.55 + rng.uniform(-.35, .35), y + rng.uniform(-.3, .3), 1.0 + rng.uniform(0, .4)), .07, "apple", rng, 0, 0)
            elif kind == 1:
                b.tube((s * 1.55, y, .75), (s * 1.55, y, .95), .14, .18, "brick", 8)
                for k in range(7):
                    from nature import blade
                    a = TAU * k / 7
                    blade(b, Vector((s * 1.55, y, .92)), Vector((s * 1.55, y, .92)) + around(a, .4, .5), .07, "fern", rng)
            else:
                b.blob((s * 1.55, y, .92), (.22, .22, .18), "pumpkin", rng, .04, 1)
    start = b.here()
    for x, y in ((-w / 2, -1.5), (-w / 2, 1.0), (w / 2, 2.0)):
        cluster(b, rng, (x, y, h + .3), .6, GREEN, False, 24)
        cluster(b, rng, (x * .8, y + .5, h + .8), .45, GREEN, False, 18)
    b.breeze(start, .06, 2, 3.4, 1, .6)
    lantern(b, 0, 0, h + 1.4)
    b.lamp((0, 0, 1.4), "green", 7, 1.6)
    weeds(b, rng, rim(w + .4, l + .4, 1.2), .5)
    for s in (-1, 1):
        b.solid((s * (w / 2 - .5), 0, 1.3), (1.4, l + .2, 2.6))
    b.solid((0, l / 2, 1.3), (w, .4, 2.6))
    b.mark("search", (0, -.6, 0))


def ruins(b, rng):
    """Arches of something much older than the farms."""
    def column(x, y, high, broken=False):
        b.box((x, y, .16), (1.0, 1.0, .34), "stone_dark")
        b.smooth = True
        b.loft([((x, y, .3), .4, .4, None), ((x, y, high), .34, .34, None)], "stone_light", 10)
        b.smooth = False
        for k in range(int(high / .8)):
            b.loft([((x, y, .7 + k * .8), .405 - k * .012, .405 - k * .012, None), ((x, y, .76 + k * .8), .405 - k * .012, .405 - k * .012, None)], "stone_dark", 10, caps=False)
        if not broken:
            b.box((x, y, high + .12), (.95, .95, .26), "stone_mid")
        b.blob((x + .2, y - .2, .34), (.4, .35, .1), "moss", rng, .2, 0)
        b.solid((x, y, high / 2), (.95, .95, high))
    for y, high in ((-2.6, 3.0), (2.6, 3.0)):
        for x in (-1.9, 1.9):
            column(x, y, high)
        count = 9
        for i in range(count):
            if y > 0 and i in (5, 6, 7):
                continue
            a = math.pi * (i + .5) / count
            b.box((-math.cos(a) * 1.9, y, high + .25 + math.sin(a) * 1.55), (.62, .8, .62), "stone_light" if i % 2 else "stone_mid", (0, -90 + math.degrees(a) if True else 0, 0), .86)
        ivy(b, rng, -1.9, high - 1.9, .9, 2.2, y - .42)
    column(-4.4, 0, 1.6, True)
    column(4.4, .3, 2.3, True)
    b.tube((3.0, -1.2, .34), (5.0, -2.3, .34), .36, .36, "stone_light", 10)
    b.solid((4.0, -1.75, .35), (2.4, .8, .7), -29)
    for i in range(7):
        a = TAU * i / 7
        b.box(around(a, 1.35, .04), (1.0, .9, .14), "stone_mid", (rng.uniform(-3, 3), rng.uniform(-3, 3), math.degrees(a)))
    b.box((0, 0, .45), (1.1, 1.1, .8), "stone_dark", taper=.8)
    b.box((0, 0, .9), (1.25, 1.25, .16), "stone_light")
    b.blob((0, 0, 1.25), (.26, .26, .34), "spore", rng, .16, 0)
    b.lamp((0, 0, 1.7), "green", 9, 2.6)
    b.solid((0, 0, .6), (1.2, 1.2, 1.2))
    from nature import fern
    for x, y in ((-3.1, -1.6), (3.0, 1.6), (-2.8, 2.9)):
        with b.at((x, y, 0)):
            b.blob((0, 0, .12), (.6, .4, .22), ["stone_dark", "stone_mid"], rng, .16, 0, floor=-.02)
    weeds(b, rng, [(-2.4, -2.0), (2.5, -2.3), (-1.3, 3.2), (1.6, 3.0), (-4.0, .8), (4.0, 1.0), (-.8, 1.4), (1.0, -1.4)], .5)
    b.mark("search", (0, -1.3, 0))


def mine(b, rng):
    """Entrance of a closed mine: timber, rails and a wagon full of stone."""
    for x, y, r, h in ((-3.0, 1.4, 1.9, 3.4), (3.0, 1.4, 2.0, 3.8), (0, 2.8, 2.9, 5.0), (-4.6, 2.2, 1.5, 2.0), (4.7, 2.4, 1.6, 2.4), (-1.6, 1.8, 1.4, 4.6), (1.7, 1.7, 1.4, 4.4), (0, 1.6, 1.8, 5.0)):
        b.blob((x, y, h * .5 if y < 2.5 or x else h * .55), (r, r * .9, h * .62), ["stone_dark", "stone_mid", "stone_mid", "stone_light"], rng, .12, 1, floor=-.05 if abs(x) > 1.9 or y > 2.5 else 2.7)
    for x, y, z, r in ((-3, .9, 3.5, 1.0), (2.9, .9, 4.0, 1.1), (0, 1.2, 5.2, 1.2), (4.6, 1.9, 2.5, .8)):
        b.blob((x, y, z), (r, r * .8, .22), ["moss", "leaf_light"], rng, .16, 1)
    b.box((0, .9, 1.35), (2.5, .1, 2.7), "rubber")
    for x in (-1.3, 1.3):
        b.box((x, -.1, 1.35), (.32, .36, 2.7), "wood_dark", (0, -3 if x > 0 else 3, 0))
        b.box((x * .78, -.1, 2.3), (.18, .2, 1.0), "wood_mid", (0, 40 if x > 0 else -40, 0))
    b.box((0, -.1, 2.82), (3.5, .42, .36), "wood_dark", ends="wood_end")
    b.box((0, -.36, 3.3), (1.7, .08, .55), "wood_light", (0, 4, 0))
    for x in (-.4, 0, .4):
        b.box((x, -.42, 3.31), (.1, .03, .32), "paint_burnt")
    for i in range(9):
        b.box((0, .3 - i * .62, .03), (1.5, .2, .1), "wood_dark", (0, 0, rng.uniform(-4, 4)))
    for x in (-.5, .5):
        b.box((x, -2.3, .13), (.07, 5.4, .1), "rust")
    with b.at((0, -2.7, .12)):
        for sx in (-1, 1):
            for sy in (-.42, .42):
                b.tube((sx * .44, sy, .2), (sx * .56, sy, .2), .2, .2, "metal_dark", 10)
        b.loft([((0, 0, .3), .62, .72, None), ((0, 0, 1.0), .86, .98, None)], "rust", 4)
        for i in range(9):
            b.blob((rng.uniform(-.4, .4), rng.uniform(-.5, .5), 1.0 + rng.uniform(0, .16)), rng.uniform(.16, .26), ["stone_dark", "stone_mid", "stone_light"], rng, .14, 0)
        b.solid((0, 0, .6), (1.3, 1.6, 1.2))
    lantern(b, -1.05, -.35, 2.65)
    lantern(b, 1.75, -.35, 2.65)
    barrel(b, 2.3, -.7)
    crate(b, -2.3, -.8, 0, .7, 20)
    for x, w in ((-3.1, 3.4), (3.2, 3.6)):
        b.solid((x, 1.5, 1.7), (w, 3, 3.4))
    b.solid((0, 1.9, 1.7), (3.2, 2.2, 3.4))
    b.solid((2.3, -.7, .4), (.7, .7, .9))
    b.solid((-2.3, -.8, .35), (.8, .8, .7))
    weeds(b, rng, [(-3.4, -.4), (3.6, -.5), (-1.9, -.4), (5.6, .8), (-5.5, .8)], .5)
    b.mark("search", (0, -.9, 0))


def dock(b, rng):
    """Jetty with a rowing boat. It goes from the shore, at Y = 0, over the water towards -Y."""
    for i in range(16):
        b.box((rng.uniform(-.04, .04), -.2 - i * .42, .42), (1.7, .39, .07), ("wood_grey", "wood_mid", "wood_grey")[i % 3], (0, 0, rng.uniform(-1.5, 1.5)), ends="wood_end")
    for y in (-.4, -2.6, -4.6, -6.6):
        for x in (-.82, .82):
            b.tube((x, y, -.4), (x, y, .95 if y < -4 else .6), .1, .09, "bark_dark", 7, cap_tile="wood_end")
    b.box((0, -5.6, .34), (.1, 2.4, .1), "wood_dark")
    lantern(b, .82, -6.45, 1.35)
    b.tube((.82, -6.6, .9), (.82, -6.6, 1.5), .04, .04, "wood_dark", 5)
    with b.at((2.0, -4.4, .1), 12):         # boat
        hull = [(-1.7, .04), (-1.2, .42), (-.3, .6), (.7, .56), (1.5, .34)]
        b.smooth = True
        rows = []
        for y, half in hull:
            rows.append([b.vert((-half, y, .5)), b.vert((-half * .86, y, .18)), b.vert((0, y, .0)), b.vert((half * .86, y, .18)), b.vert((half, y, .5))])
        for i in range(len(rows) - 1):
            for k in range(4):
                b.face((rows[i][k], rows[i + 1][k], rows[i + 1][k + 1], rows[i][k + 1]), "wood_blue")
        b.smooth = False
        inner = [[b.vert((-half * .9, y, .47)), b.vert((-half * .7, y, .24)), b.vert((half * .7, y, .24)), b.vert((half * .9, y, .47))] for y, half in hull]
        for i in range(len(inner) - 1):
            for k in range(3):
                b.face((inner[i][k], inner[i][k + 1], inner[i + 1][k + 1], inner[i + 1][k]), "wood_light")
        for i in range(len(hull) - 1):
            for a, c in ((0, 0), (4, 3)):
                ids = (rows[i][a], rows[i + 1][a], inner[i + 1][c], inner[i][c])
                b.face(ids if a == 0 else ids[::-1], "wood_white")
        b.box((0, 1.52, .34), (.7, .05, .34), "wood_blue")
        for y in (-.5, .5):
            b.box((0, y, .42), (1.05, .22, .05), "wood_mid")
        b.box((.3, 0, .56), (.06, 2.2, .05), "wood_light", (4, 0, 10))
        b.box((.12, -1.2, .52), (.18, .5, .04), "wood_light", (4, 0, 10))
    b.box((-.5, -.9, .62), (.5, .4, .34), "canvas")
    b.tube((-.6, -5.2, .46), (-.6, -5.2, .8), .17, .19, "metal_mid", 9)
    b.mark("search", (0, .7, 0))


def well(b, rng):
    for k in range(3):
        for i in range(10):
            a = TAU * (i + .5 * (k % 2)) / 10
            with b.at(around(a, .88, .15 + k * .3), math.degrees(a) + 90):
                b.box((0, 0, 0), (.56, .3, .29), ("stone_mid", "stone_light", "stone_dark")[(i + k) % 3])
    b.tube((0, 0, .5), (0, 0, .52), .76, .76, "rubber", 12)
    for i in range(10):
        a = TAU * i / 10
        with b.at(around(a, .88, .98), math.degrees(a) + 90):
            b.box((0, 0, 0), (.62, .42, .12), "stone_light")
    for x in (-.95, .95):
        b.box((x, 0, 1.4), (.15, .15, 2.2), "wood_dark")
    b.tube((-1.15, 0, 1.75), (1.3, 0, 1.75), .09, .09, "wood_mid", 8, cap_tile="wood_end")
    b.tube((1.28, 0, 1.75), (1.28, .28, 1.6), .03, .03, "metal_dark", 5)
    b.tube((0, -.1, 1.75), (0, -.1, 1.28), .015, .015, "rope", 4)
    b.loft([((0, -.1, 1.02), .13, .13, None), ((0, -.1, 1.28), .17, .17, None)], "wood_light", 9)
    roof(b, rng, 1.9, 1.5, 2.4, .7, ("shingle", "wood_dark", "shingle"), .22, 3)
    ivy(b, rng, .3, 0, 1.0, .9, -1.06)
    weeds(b, rng, [tuple(around(TAU * i / 7, 1.15))[:2] for i in range(7)], .36)
    b.solid((0, 0, .6), (1.9, 1.9, 1.2))
    b.mark("search", (0, -1.2, 0))


def water_tower(b, rng):
    """Tank on legs, with the name of the village half gone."""
    for i in range(6):
        a = TAU * i / 6
        b.tube(around(a, 2.0, 0), around(a, 1.45, 6.2), .12, .1, "rust", 6)
        c = TAU * (i + 1) / 6
        b.tube(around(a, 1.85, 1.6), around(c, 1.6, 4.4), .035, .035, "metal_dark", 4)
        b.tube(around(c, 1.85, 1.6), around(a, 1.6, 4.4), .035, .035, "metal_dark", 4)
        b.tube(around(a, 1.74, 3.0), around(c, 1.74, 3.0), .06, .06, "rust", 5)
        b.solid(around(a, 1.95, 1.2), (.4, .4, 2.4))
    b.smooth = True
    b.loft([((0, 0, 6.0), .5, .5, None), ((0, 0, 6.5), 1.7, 1.7, None), ((0, 0, 6.9), 2.0, 2.0, None), ((0, 0, 9.2), 2.0, 2.0, None)], ("tin_rust", "tin", "tin"), 16)
    b.loft([((0, 0, 9.15), 2.2, 2.2, None), ((0, 0, 9.3), 2.1, 2.1, None), ((0, 0, 10.4), .1, .1, None)], "paint", 16)
    b.smooth = False
    b.loft([((0, 0, 7.7), 2.03, 2.03, None), ((0, 0, 8.4), 2.03, 2.03, None)], "paint_teal", 16, caps=False)
    b.loft([((0, 0, 6.5), 2.5, 2.5, None), ((0, 0, 6.58), 2.5, 2.5, None)], "wood_grey", 16)
    for i in range(16):
        b.box(around(TAU * i / 16, 2.44, 7.0), (.04, .04, .85), "metal_mid")
    b.loft([(around(TAU * i / 16, 2.44, 7.4), .03, .03, None) for i in range(17)], "metal_mid", 4, caps=False)
    for x in (-.22, .22):
        b.tube((x, -2.3, 0), (x, -2.3, 6.5), .035, .035, "metal_mid", 4)
    for i in range(16):
        b.box((0, -2.3, .4 + i * .4), (.44, .04, .04), "metal_mid")
    b.tube((0, 0, 0), (0, 0, 6.1), .16, .16, "metal_mid", 7)
    b.blob((0, 0, 10.5), .1, "ember", rng, 0, 1)
    b.lamp((0, -2.4, 7.4), "ember", 8, 1.6)
    crate(b, .9, .5, 0, .62, 24)
    weeds(b, rng, [tuple(around(TAU * i / 6, 2.1))[:2] for i in range(6)] + [(.3, .2)], .5)
    b.solid((.4, .2, .5), (1.6, 1.0, 1))
    b.mark("search", (.2, -1.0, 0))
    b.mark("perch", (2.44, 0, 7.45))


# ---- Small things that give life to the paths ------------------------------------------------------
def campfire(b, rng):
    for i in range(10):
        a = TAU * i / 10
        b.blob(around(a, .62, .1), (.17, .15, .15), ["stone_dark", "stone_mid", "stone_light"], rng, .12, 0)
    b.blob((0, 0, .02), (.5, .5, .08), "ember", rng, .1, 1)
    for i in range(6):
        a = TAU * i / 6 + .2
        b.tube(around(a, .44, .04), around(a + .3, .06, .52), .07, .055, "wood_burnt" if i % 2 else "bark_dark", 6, cap_tile="ember")
    for s in (-1, 1):
        b.tube((s * .8, 0, 0), (s * .8, 0, 1.15), .04, .035, "bark_pine", 5)
    b.tube((-.9, 0, 1.12), (.9, 0, 1.12), .035, .035, "bark_pine", 5)
    b.tube((0, 0, 1.12), (0, 0, .95), .012, .012, "metal_dark", 4)
    b.smooth = True
    b.loft([((0, 0, .66), .12, .12, None), ((0, 0, .74), .2, .2, None), ((0, 0, .93), .18, .18, None)], "metal_dark", 10)
    b.smooth = False
    b.solid((0, 0, .35), (1.1, 1.1, .7))


def flame(b, rng):
    """Tongues of fire that lean on each other, paler at the root and redder at the tip; the game makes them dance."""
    for x, y, r, h, lean in ((0, 0, .2, .98, .05), (.17, .04, .13, .62, .09), (-.16, -.05, .14, .7, -.1), (.03, .17, .12, .52, .04), (-.04, -.17, .12, .56, -.03), (.1, -.13, .09, .4, .08), (-.12, .12, .09, .44, -.07)):
        rings = [((x, y, .08), r * .6, r * .6, None), ((x, y, .1 + h * .2), r, r, None), ((x * .9 - lean * .5, y * .9, .1 + h * .46), r * .74, r * .7, None),
                 ((x * .75 + lean * .3, y * .75, .1 + h * .72), r * .36, r * .34, None), ((x * .7 + lean * 1.2, y * .7, .1 + h), .006, .006, None)]
        b.smooth = True
        b.loft(rings, ["flame", "flame", "ember", "ember"], 7, twist=.35)
        b.smooth = False


def seat(b, rng):
    b.tube((-1.0, 0, .24), (1.0, .03, .24), .24, .22, "bark_pine", 9, cap_tile="wood_end")
    b.box((0, 0, .45), (1.9, .3, .06), "wood_light")
    for x in (-.7, .7):
        b.box((x, 0, .05), (.2, .5, .12), "bark_dark")
    b.ground_shade(0, .3, .6)
    b.solid((0, 0, .25), (2.1, .5, .5))


def cloth(b, ids, outside, inside, uv=None):
    """A surface with two colours, whose sides are far enough apart not to fight for the same pixels."""
    b.face(ids, outside, uv)
    points = [b.verts[i] for i in ids]
    away = (points[1] - points[0]).cross(points[2] - points[0]).normalized() * .025
    b.face([b.vert(tuple(p - away)) for p in points][::-1], inside, uv and uv[::-1])


def tent(b, rng, tile, trim, open_front=True):
    w, l, h = 2.5, 3.0, 1.75
    ridge0, ridge1 = b.vert((0, -l / 2 - .15, h)), b.vert((0, l / 2 + .1, h - .1))
    for s in (-1, 1):
        a, c = b.vert((s * w / 2, -l / 2, .02)), b.vert((s * w / 2, l / 2, .02))
        m0, m1 = b.vert((s * w * .2, -l / 2 - .06, h * .56)), b.vert((s * w * .2, l / 2 + .04, h * .53))
        quads = ((a, c, m1, m0), (m0, m1, ridge1, ridge0))
        for q in quads:
            cloth(b, q if s > 0 else q[::-1], tile, trim, [(0, 0), (1, 0), (1, 1), (0, 1)])
        b.tube((s * w / 2, -l / 2, .02), (s * (w / 2 + .5), -l / 2 - .5, 0), .012, .012, "rope", 3)
        b.tube((s * w / 2, l / 2, .02), (s * (w / 2 + .5), l / 2 + .5, 0), .012, .012, "rope", 3)
        if open_front:      # flaps tied back
            ids = [b.vert((s * w / 2, -l / 2, .02)), b.vert((s * w * .2, -l / 2 - .06, h * .56)), b.vert((0, -l / 2 - .1, h)), b.vert((s * w * .34, -l / 2 - .34, .03))]
            cloth(b, ids[::-1] if s > 0 else ids, tile, trim)
    back = [b.vert((-w / 2, l / 2, .02)), b.vert((-w * .2, l / 2 + .04, h * .53)), b.vert((0, l / 2 + .1, h - .1)), b.vert((w * .2, l / 2 + .04, h * .53)), b.vert((w / 2, l / 2, .02))]
    cloth(b, back[::-1], tile, trim)
    for y in (-l / 2 - .1, l / 2 + .06):
        b.tube((0, y, 0), (0, y, h + .12), .035, .03, "wood_light", 5)
    b.box((0, .2, .06), (1.5, 2.3, .1), "canvas_dark")
    b.box((-.3, .2, .16), (.75, 1.9, .14), "beanie")
    b.smooth = True
    b.blob((-.3, 1.0, .24), (.3, .18, .1), "paper", rng, .02, 1)
    b.smooth = False
    lantern(b, 0, -.4, h - .12, False)
    b.lamp((0, -.9, .9), "warm", 5, 1.4)
    b.solid((-w / 2 + .35, 0, .5), (.8, l, 1.0))
    b.solid((w / 2 - .35, 0, .5), (.8, l, 1.0))
    b.solid((0, l / 2, .7), (w, .3, 1.4))


def signpost(b, rng):
    b.tube((0, 0, 0), (0, 0, 2.5), .09, .075, "bark_pine", 7, cap_tile="wood_end")
    for z, t, tile, long in ((2.2, 18, "wood_light", 1.2), (1.82, -150, "wood_mid", 1.05), (1.45, 70, "wood_light", .95)):
        with b.at((0, 0, z), t):
            b.box((long * .42, -.08, 0), (long, .05, .24), tile)
            tip = [b.vert((long * .92, -.105, .12)), b.vert((long * .92, -.105, -.12)), b.vert((long * 1.12, -.08, 0)), b.vert((long * .92, -.055, .12)), b.vert((long * .92, -.055, -.12))]
            for ids in ((tip[0], tip[1], tip[2]), (tip[4], tip[3], tip[2]), (tip[3], tip[0], tip[2]), (tip[1], tip[4], tip[2])):
                b.face(ids, tile)
            for k in range(4):
                b.box((long * (.14 + k * .16), -.115, 0), (.1, .015, .05), "paint_burnt")
    weeds(b, rng, [(.1, .1), (-.14, -.05)], .34)
    b.solid((0, 0, 1.2), (.3, .3, 2.4))


def lamppost(b, rng):
    b.tube((0, 0, 0), (0, 0, 2.6), .08, .06, "bark_pine", 7, cap_tile="wood_end")
    b.box((.28, 0, 2.42), (.75, .08, .08), "wood_dark", ends="wood_end")
    b.box((.18, 0, 2.2), (.42, .05, .05), "wood_dark", (0, 45, 0))
    lantern(b, .56, 0, 2.38)
    for i in range(5):
        a = TAU * i / 5
        b.blob(around(a, .16, .05), (.12, .1, .1), ["stone_dark", "stone_mid"], rng, .1, 0)
    b.solid((0, 0, 1.2), (.24, .24, 2.4))


def scarecrow(b, rng):
    b.tube((0, 0, 0), (0, 0, 1.9), .05, .045, "bark_pine", 6)
    b.tube((-.85, 0, 1.42), (.85, 0, 1.42), .04, .04, "bark_pine", 6)
    start = b.here()
    b.loft([((0, 0, .72), .34, .22, None), ((0, 0, 1.1), .24, .17, None), ((0, 0, 1.52), .28, .16, None), ((0, 0, 1.6), .1, .09, None)], "plaid", 9)
    for s in (-1, 1):
        b.loft([((s * .2, 0, 1.46), .13, .12, None), ((s * .62, 0, 1.4), .12, .11, None), ((s * .7, 0, 1.38), .14, .13, None)], "plaid", 7)
        for k in range(6):
            a = TAU * k / 6
            b.tube((s * .68, 0, 1.38), (s * .92, math.cos(a) * .12, 1.36 + math.sin(a) * .12), .014, .005, "hay", 3)
    for k in range(12):
        a = TAU * k / 12
        b.tube((math.cos(a) * .24, math.sin(a) * .16, .76), (math.cos(a) * .32, math.sin(a) * .24, .5), .016, .005, "hay", 3)
    b.smooth = True
    b.blob((0, -.01, 1.8), (.2, .19, .23), "canvas", rng, .03, 1)
    b.smooth = False
    for x in (-.07, .07):
        b.box((x, -.19, 1.84), (.05, .02, .05), "rubber", (0, 45, 0))
    b.box((0, -.19, 1.71), (.16, .02, .02), "rubber")
    b.loft([((0, 0, 1.92), .42, .42, None), ((0, 0, 1.95), .4, .4, None)], "hay", 10)
    b.loft([((0, 0, 1.94), .22, .22, None), ((.03, .03, 2.22), .08, .08, None)], "hay", 9)
    b.breeze(start, .05, .6, 2.2, 1, .4)
    b.solid((0, 0, 1), (.5, .4, 2))


def cart(b, rng):
    """Hay cart with a broken wheel."""
    with b.at((0, 0, 0), 0, (0, 5)):
        for x in range(6):
            b.box((-.75 + x * .3, 0, .82), (2.6, .07, .28), "wood_mid", (90, 0, 90), ends="wood_end")
        for x in (-.92, .92):
            for z in (1.0, 1.25):
                b.box((x, 0, z), (.06, 2.6, .16), "wood_dark")
            for y in (-1.2, 0, 1.2):
                b.box((x, y, 1.08), (.08, .08, .6), "wood_dark")
        for x in (-.5, .5):
            b.box((x, -2.0, .74), (.09, 1.7, .1), "wood_dark", (-9, 0, 0))
        for i in range(8):
            b.blob((rng.uniform(-.55, .55), rng.uniform(-.85, .95), 1.12 + rng.uniform(0, .26)), (.42, .42, .26), "hay", rng, .2, 1)
        b.tube((-1.1, .3, .6), (1.1, .3, .6), .06, .06, "wood_dark", 6)
    for x, lean in ((-1.08, 0), (1.12, 9)):
        with b.at((x, .3, .6), 0, (0, lean)):
            for i in range(12):
                a, c = TAU * i / 12, TAU * (i + 1) / 12
                if x > 0 and i in (3, 4):
                    continue
                b.tube((0, math.cos(a) * .58, math.sin(a) * .58), (0, math.cos(c) * .58, math.sin(c) * .58), .055, .055, "wood_dark", 5)
            for i in range(6):
                a = TAU * i / 6
                b.tube((0, 0, 0), (0, math.cos(a) * .56, math.sin(a) * .56), .03, .03, "wood_light", 4)
            b.tube((-.08, 0, 0), (.08, 0, 0), .1, .1, "metal_dark", 8)
    b.solid((0, 0, .8), (2.2, 2.8, 1.6))


def supplies(b, rng):
    crate(b, 0, 0, 0, .74, 8)
    crate(b, .82, .12, 0, .62, -14, "wood_grey")
    crate(b, .12, .06, .75, .52, 28)
    barrel(b, -.78, .12)
    b.smooth = True
    b.blob((.6, -.62, .2), (.36, .26, .22), "canvas", rng, .06, 1)
    b.smooth = False
    lantern(b, .85, .1, 1.04, False)
    b.lamp((.6, -.4, 1.2), "warm", 5, 1.2)
    b.ground_shade(0, .3, .65)
    b.solid((0, .1, .6), (2.2, .9, 1.2))


def fence_piece(b, rng):
    fence(b, rng, -1.6, 1.6, broken=.12)
    weeds(b, rng, [(-1.5, 0), (.2, .05), (1.4, -.05)], .32)
    b.solid((0, 0, .5), (3.2, .2, 1.0))


def hay_bale(b, rng):
    b.smooth = True
    b.tube((-.6, 0, .66), (.6, 0, .66), .68, .68, "hay", 14, cap_tile="hay")
    b.smooth = False
    for x in (-.3, .3):
        b.loft([((x - .02, 0, .66), .69, .69, None), ((x + .02, 0, .66), .69, .69, None)], "rope", 14, caps=False)
    b.ground_shade(0, .5, .6)
    b.solid((0, 0, .66), (1.25, 1.3, 1.3))


# ---- The clearing of the start screen: a corner for each game -----------------------------------

def hub_campfire(b, rng):
    """The fire of the start screen: a ring of stones and a tall stack of wood, with nothing in front of the flames."""
    for i in range(11):
        a = TAU * i / 11
        b.blob(around(a, .74, .1), (.19, .17, .16), ["stone_dark", "stone_mid", "stone_light"], rng, .12, 0)
    b.blob((0, 0, .02), (.6, .6, .08), "ember", rng, .1, 1)
    for i in range(8):
        a = TAU * i / 8 + .2
        b.tube(around(a, .56, .05), around(a + .35, .1, .5 + .1 * (i % 3)), .075, .055, "wood_burnt" if i % 2 else "bark_dark", 7, cap_tile="ember")
    for x, y, turn in ((1.15, .35, .5), (1.2, .1, .62)):
        b.tube((x, y - .35, .1), (x + turn * .4, y + .45, .1), .09, .085, "bark_pine", 7, cap_tile="wood_end")


def hub_frame(b, rng):
    """Two forked posts and a pole to hang lanterns from."""
    for s in (-1, 1):
        b.tube((s * 1.75, 0, 0), (s * 1.6, 0, 2.75), .09, .07, "bark_pine", 7, cap_tile="wood_end")
        b.tube((s * 1.62, 0, 2.45), (s * 1.95, 0, 2.95), .055, .04, "bark_pine", 6, cap_tile="wood_end")
        b.tube((s * 1.72, -.02, .02), (s * 1.3, -.02, 1.25), .05, .045, "bark_dark", 6, cap_tile="wood_end")
        for i in range(5):
            a = TAU * i / 5
            b.blob(around(a, .2, .05), (.14, .12, .11), ["stone_dark", "stone_mid"], rng, .12, 0) if s < 0 else b.blob((s * 1.75 + math.cos(a) * .2, math.sin(a) * .2, .05), (.14, .12, .11), ["stone_dark", "stone_mid"], rng, .12, 0)
        for k in range(4):
            b.tube((s * 1.62 - .1, -.09, 2.6 + k * .03), (s * 1.62 + .1, -.09, 2.66 + k * .03), .016, .016, "rope", 4)
    b.tube((-2.0, 0, 2.72), (2.0, .02, 2.68), .06, .05, "bark_pine", 7, cap_tile="wood_end")


def hub_lantern(b, rng, lit=True):
    """Hangs from its top. The rope is part of it."""
    b.tube((0, 0, 0), (0, 0, -.42), .012, .012, "rope", 4)
    b.loft([((0, 0, -.42), .03, .03, None), ((0, 0, -.5), .1, .1, None), ((0, 0, -.6), .2, .2, None), ((0, 0, -.63), .2, .2, None)], "metal_dark", 6)
    b.loft([((0, 0, -.63), .13, .13, None), ((0, 0, -.78), .165, .165, None), ((0, 0, -.98), .13, .13, None)], "lantern" if lit else "glass", 6, caps=False)
    b.loft([((0, 0, -.98), .19, .19, None), ((0, 0, -1.05), .2, .2, None), ((0, 0, -1.09), .12, .12, None)], "metal_dark", 6)
    for i in range(3):
        a = TAU * i / 3 + .3
        b.tube((math.cos(a) * .18, math.sin(a) * .18, -.62), (math.cos(a) * .18, math.sin(a) * .18, -1.0), .012, .012, "metal_mid", 4)
    if lit:
        b.tube((0, 0, -.95), (0, 0, -.74), .05, .01, "flame", 5)


def hub_rack(b, rng):
    """Two shelves where the stones of Memory stand."""
    for s in (-1, 1):
        for y in (-.16, .2):
            b.tube((s * 1.38, y, 0), (s * 1.34, y * .7, 2.72), .06, .05, "bark_pine", 6, cap_tile="wood_end")
        for z in (.46, 1.52):
            b.box((s * 1.36, .02, z - .06), (.08, .5, .08), "wood_dark", ends="wood_end")
    for z in (.52, 1.58):
        for i, y in enumerate((-.12, .1)):
            b.box((0, y, z), (2.95 - .06 * i, .2, .07), "wood_mid" if i else "wood_light", ends="wood_end")
    # A strip of shingles keeps the rain off.
    for s, tile in ((-1, "shingle"), (1, "shingle")):
        with b.at((0, s * .2, 2.8), 0, (s * 28, 0)):
            for i in range(9):
                b.box((-1.44 + i * .36, 0, .01 * (i % 2)), (.35, .5, .05), tile)
    b.box((0, 0, 2.94), (3.3, .1, .08), "wood_dark", ends="wood_end")
    weeds(b, rng, [(-1.4, -.2), (1.45, .1), (.3, .2)], .34)


def hub_stone(b, rng, sign=None):
    """A flat stone that turns around its middle. Only one side has a sign."""
    outline = [(-.3, -.34), (-.2, -.41), (.22, -.41), (.31, -.32), (.33, .2), (.22, .37), (.02, .42), (-.2, .37), (-.33, .22)]
    front, back = [b.vert((x, -.075, z)) for x, z in outline], [b.vert((x, .075, z)) for x, z in outline]
    b.face(front, "stone_mid")
    b.face(back[::-1], "stone_mid")
    for i in range(len(outline)):
        j = (i + 1) % len(outline)
        b.face((front[j], front[i], back[i], back[j]), "stone_dark")
    y = -.088
    if sign == "moon":
        outer = [(math.cos(a) * .2, math.sin(a) * .2) for a in (math.radians(50 + 260 * k / 10) for k in range(11))]
        inner = [(math.cos(a) * .165 + .085, math.sin(a) * .165) for a in (math.radians(68 + 224 * k / 10) for k in range(11))]
        rows = [[b.vert((x, y, z)) for x, z in line] for line in (outer, inner)]
        for i in range(10):
            b.face((rows[0][i], rows[0][i + 1], rows[1][i + 1], rows[1][i]), "lantern")
    elif sign == "star":
        middle = b.vert((0, y, 0))
        ring = [b.vert((math.sin(TAU * k / 10) * (.23 if k % 2 == 0 else .1), y, math.cos(TAU * k / 10) * (.23 if k % 2 == 0 else .1))) for k in range(10)]
        for i in range(10):
            b.face((middle, ring[(i + 1) % 10], ring[i]), "eye_glow")
    elif sign == "leaf":
        middle = b.vert((0, y, 0))
        side = [(0, -.24), (.11, -.12), (.14, .02), (.09, .15), (0, .25), (-.09, .15), (-.14, .02), (-.11, -.12)]
        ring = [b.vert((x, y, z)) for x, z in side]
        for i in range(8):
            b.face((middle, ring[i], ring[(i + 1) % 8]), "spore")


def hub_books(b, rng):
    """A tower of big books, for an owl to stand on."""
    z = 0
    for wide, deep, high, turn, tile in ((1.15, .86, .2, 8, "paint_teal"), (1.02, .78, .15, -14, "label"), (.96, .72, .19, 19, "leather"), (.84, .64, .13, -6, "paint_yellow"), (.78, .6, .17, 27, "plaid_green")):
        with b.at((0, 0, z), turn):
            b.box((.02, 0, high / 2), (wide - .07, deep - .06, high - .05), "paper")
            b.box((0, 0, .016), (wide, deep, .032), tile)
            b.box((0, 0, high - .016), (wide, deep, .032), tile)
            b.box((-wide / 2 + .015, 0, high / 2), (.04, deep, high), tile)
            for k in (-.3, .3):
                b.box((-wide / 2 - .006, k * deep, high / 2), (.02, .05, high * .8), "scarf")
        z += high
    for x, y, high in ((.78, -.42, .3), (.95, -.2, .18)):
        b.tube((x, y, 0), (x, y, high), .06, .055, "bandage", 7)
        b.tube((x, y, high), (x, y, high + .03), .008, .008, "rubber", 3)
        b.loft([((x, y, high + .02), .012, .012, None), ((x, y, high + .06), .035, .035, None), ((x, y, high + .16), .004, .004, None)], "flame", 5)
    with b.at((-.86, -.36, 0), 24):
        b.box((-.17, 0, .035), (.36, .5, .05), "paper", (0, 8, 0))
        b.box((.17, 0, .035), (.36, .5, .05), "paper", (0, -8, 0))
        for k in range(4):
            for s in (-1, 1):
                b.box((s * .17, -.15 + k * .1, .068), (.24, .018, .006), "rag_grey", (0, -s * 8, 0))


def hub_door(b, rng, warm=True):
    """A door with nothing behind it but light."""
    paint, light = ("paint", "lantern") if warm else ("shingle_blue", "spore")
    steps(b, 0, -.62, 1.7, 2, "stone_mid" if warm else "stone_dark", .1)
    for s in (-1, 1):
        for k in range(6):
            b.box((s * (.66 + .02 * (k % 2)), 0, .2 + .4 * k + .2), (.26, .42, .385), "cobble" if warm else "stone_dark")
    for k in range(7):
        a = math.pi * (k + .5) / 7
        b.box((math.cos(a) * .66, 0, 2.58 + math.sin(a) * .5), (.3, .44, .32), "stone_light" if k == 3 else "cobble" if warm else "stone_dark", (0, -math.degrees(a) + 90, 0))
    b.box((0, .1, 1.4), (1.1, .03, 2.4), light)
    middle = b.vert((0, .085, 2.55))
    arc = [b.vert((math.cos(math.pi * k / 8) * .54, .085, 2.55 + math.sin(math.pi * k / 8) * .38)) for k in range(9)]
    for i in range(8):
        b.face((middle, arc[i], arc[i + 1]), light)
    with b.at((-.54 if warm else .54, -.2, .2), -72 if warm else 72):
        way = 1 if warm else -1
        for i in range(4):
            b.box((way * 1.06 * (i + .5) / 4, 0, 1.16), (2.3 - .05 * abs(i - 1.5), .07, .25), paint, (0, 90, 0))
        for h in (.4, 1.95):
            b.box((way * .53, -.05, h), (.98, .04, .13), "metal_dark")
            b.box((way * .53, .05, h), (.98, .04, .13), "metal_dark")
        b.blob((way * .94, -.09, 1.1), .055, "paint_yellow" if warm else "metal_light", rng, 0, 0)
    if warm:
        ivy(b, rng, .75, .3, .3, 2.3, y=-.22)
    else:
        for x, z, tilt in ((-.75, 1.9, 18), (-.5, 2.86, -30), (.72, .9, -12)):
            b.tube((x, -.23, z), (x + math.sin(math.radians(tilt)) * .3, -.4, z - .34), .035, .004, "eye", 5)
    weeds(b, rng, [(-.95, -.1), (.98, 0), (.9, -.3)], .4)


PLACES = {
    "Hub_Campfire": hub_campfire, "Hub_Frame": hub_frame, "Hub_Lantern_On": hub_lantern, "Hub_Lantern_Off": lambda b, r: hub_lantern(b, r, False), "Hub_Rack": hub_rack,
    "Hub_Stone_Moon": lambda b, r: hub_stone(b, r, "moon"), "Hub_Stone_Star": lambda b, r: hub_stone(b, r, "star"), "Hub_Stone_Leaf": lambda b, r: hub_stone(b, r, "leaf"),
    "Hub_Books": hub_books, "Hub_Door_Warm": hub_door, "Hub_Door_Cold": lambda b, r: hub_door(b, r, False),
    "Place_Cabin": cabin, "Place_Barn": barn, "Place_Farmhouse": farmhouse, "Place_Chapel": chapel, "Place_Graveyard": graveyard, "Place_Shop": shop,
    "Place_Lookout": lookout, "Place_Windmill": windmill, "Place_Windmill_Sails": sails, "Place_Treehouse": treehouse, "Place_Camper": camper, "Place_Bus": bus,
    "Place_Greenhouse": greenhouse, "Place_Ruins": ruins, "Place_Mine": mine, "Place_Dock": dock, "Place_Well": well, "Place_WaterTower": water_tower,
    "Prop_Campfire": campfire, "Prop_Flame": flame, "Prop_Seat": seat, "Prop_Tent_A": lambda b, r: tent(b, r, "scarf", "canvas"),
    "Prop_Tent_B": lambda b, r: tent(b, r, "paint_teal", "canvas_dark"), "Prop_Signpost": signpost, "Prop_Lamppost": lamppost, "Prop_Scarecrow": scarecrow,
    "Prop_Cart": cart, "Prop_Supplies": supplies, "Prop_Fence": fence_piece, "Prop_HayBale": hay_bale,
}
