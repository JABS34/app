"""
Buildings that can be entered: walls with real openings, a floor, furniture and a roof that is another model, because the
game takes it away while somebody is inside and looks from behind. The front looks at -Y, as everywhere else.
"""
import math

from mathutils import Vector

from structures import crate, lantern, post, roof, weeds

DOOR = 2.0          # Wide enough for whoever comes behind to find the way in.


def sides(wide, long):
    """Name, place, turn and length of the four walls. Every one looks at -Y in its own frame."""
    return {"front": ((0, -long / 2, 0), 0, wide), "right": ((wide / 2, 0, 0), 90, long), "back": ((0, long / 2, 0), 180, wide), "left": ((-wide / 2, 0, 0), -90, long)}


def wall(b, rng, length, high, outside, inside, openings, thick=.2, course=None, base="stone_dark"):
    """
    One wall along X that looks at -Y. `openings` are (x, wide, low, high): with low = 0 they can be walked through.
    """
    cuts = sorted({-length / 2, length / 2, *(round(x - w / 2, 3) for x, w, *_ in openings), *(round(x + w / 2, 3) for x, w, *_ in openings)})
    for a, z in zip(cuts, cuts[1:]):
        if z - a < .02:
            continue
        middle, holes = (a + z) / 2, sorted((low, top) for x, w, low, top in openings if x - w / 2 < (a + z) / 2 < x + w / 2)
        spans, start = [], 0
        for low, top in holes:
            spans.append((start, low))
            start = top
        spans.append((start, high))
        for low, top in spans:
            if top - low < .03:
                continue
            pieces = max(1, round((z - a) / 1.7))
            for i in range(pieces):
                x, wide = a + (z - a) * (i + .5) / pieces, (z - a) / pieces
                rows = max(1, round((top - low) / course)) if course else 1
                for k in range(rows):
                    tile = outside[(i + k) % len(outside)] if isinstance(outside, (list, tuple)) else outside
                    b.box((x, -thick * .26 + rng.uniform(-.006, .006), low + (top - low) * (k + .5) / rows), (wide - .006, thick * .5, (top - low) / rows - (.012 if rows > 1 else 0)), tile)
                b.box((x, thick * .26, (low + top) / 2), (wide, thick * .46, top - low), inside)
        if base and not any(low <= 0 for low, _ in holes):
            b.box((middle, -thick * .55, .14), (z - a, thick * .3, .28), base)
    # Only what can be walked through opens the wall.
    edges = sorted((x - w / 2, x + w / 2) for x, w, low, _ in openings if low <= 0)
    start = -length / 2 - thick / 2
    for a, z in edges + [(length / 2 + thick / 2, 0)]:
        if a - start > .05:
            b.solid(((start + a) / 2, 0, high / 2), (a - start, thick + .06, high))
        start = z


def pane(b, x, z, wide, high, lit=False, frame="wood_white", tone="warm", broken=False, planks=False, thick=.2):
    """A window in its opening, seen from both sides."""
    if not broken:
        b.box((x, 0, z), (wide, .04, high), "window" if lit else "glass")
    else:
        for k, (dx, dz, turn) in enumerate(((-.3, -.32, 14), (.34, .3, -20), (.3, -.36, 40))):
            b.box((x + dx * wide, 0, z + dz * high), (wide * .34, .03, high * .3), "glass", (0, turn, 0))
    for side in (-1, 1):
        b.box((x + side * wide / 2, 0, z), (.08, thick + .1, high + .12), frame)
        b.box((x, 0, z + side * high / 2), (wide + .16, thick + (.22 if side < 0 else .1), .08), frame)
    b.box((x, 0, z), (.05, .07, high), frame)
    if planks:
        for k, turn in ((-.24, 8), (.2, -11)):
            b.box((x, -thick * .8, z + high * k), (wide + .5, .05, .2), ("wood_grey", "wood_mid")[turn > 0], (0, turn, 0), ends="wood_end")
    if lit:
        b.lamp((x, -.9, z), tone, 5, 1.2)


def jamb(b, x, wide, high, frame="wood_dark", thick=.2, leaf=None, open_by=100, hinge=-1):
    """What surrounds a way in, with its door left open."""
    for side in (-1, 1):
        b.box((x + side * (wide / 2 + .02), 0, high / 2), (.12, thick + .12, high), frame)
    b.box((x, 0, high + .05), (wide + .28, thick + .14, .14), frame)
    if leaf:
        with b.at((x + hinge * wide / 2, -.02, 0), hinge * -open_by if hinge < 0 else 180 + open_by):
            for i in range(4):
                b.box((wide * .9 * (i + .5) / 4, 0, high / 2), (wide * .9 / 4 - .012, .07, high - .06), leaf)
            for h in (.35, high - .35):
                b.box((wide * .45, -.05, h), (wide * .82, .04, .12), frame)


def room(b, rng, wide, long, high, outside, inside="plaster", floor="wood_grey", doors=(), windows=(), frame="wood_white", leaf="wood_mid", course=None, base="stone_dark", planked=True):
    """
    Four walls and a floor. `doors` are (side, x, wide, high) and `windows` (side, x, z, wide, high[, kind]), where the kind is one
    of lit, dark, broken and planks. It leaves the mark that tells the game how big the inside is.
    """
    for name, (place, turn, length) in sides(wide, long).items():
        mine = [(x, w, 0, h) for side, x, w, h in doors if side == name] + [(x, w, z - h / 2, z + h / 2) for side, x, z, w, h, *_ in windows if side == name]
        with b.at(place, turn):
            wall(b, rng, length, high, outside, inside, mine, course=course, base=base)
            for side, x, w, h in doors:
                if side == name:
                    jamb(b, x, w, h, frame, leaf=leaf)
            for side, x, z, w, h, *kind in windows:
                if side == name:
                    kind = kind[0] if kind else "dark"
                    pane(b, x, z, w, h, kind == "lit", frame, broken=kind == "broken", planks=kind == "planks")
    for sx in (-1, 1):
        for sy in (-1, 1):
            b.box((sx * wide / 2, sy * long / 2, high / 2), (.26, .26, high), frame)
    if planked:
        count = max(3, round(long / .62))
        for i in range(count):
            b.box((0, -long / 2 + long * (i + .5) / count, .02), (wide - .1, long / count - .012, .06), floor if not isinstance(floor, (list, tuple)) else floor[i % len(floor)])
    else:
        across, along = max(2, round(wide / 1.5)), max(2, round(long / 1.5))
        for i in range(across):
            for k in range(along):
                b.box((-wide / 2 + wide * (i + .5) / across, -long / 2 + long * (k + .5) / along, .02), (wide / across - .015, long / along - .015, .06), floor if not isinstance(floor, (list, tuple)) else floor[(i + k) % len(floor)])
    b.mark("room", (wide / 2, long / 2, high))


def flat_roof(b, rng, wide, long, high, tile="concrete", edge="metal_mid", under="plaster", vents=1):
    b.box((0, 0, high + .1), (wide + .3, long + .3, .16), tile)
    b.box((0, 0, high + .01), (wide, long, .03), under)
    for side in (-1, 1):
        b.box((0, side * (long / 2 + .12), high + .32), (wide + .44, .16, .36), edge)
        b.box((side * (wide / 2 + .12), 0, high + .32), (.16, long + .1, .36), edge)
    for i in range(vents):
        x, y = rng.uniform(-.3, .3) * wide, rng.uniform(-.25, .3) * long
        b.box((x, y, high + .55), (1.1, .9, .7), "metal_mid")
        b.tube((x, y, high + .9), (x, y, high + .96), .32, .32, "metal_dark", 10)


def pitched_roof(b, rng, wide, long, high, rise, tile, wall_tile, along_x=False, over=.5, rows=6, missing=0.0):
    """Both slopes and the two triangles under them, with a ceiling so that the sky is not seen from inside."""
    with b.at((0, 0, 0), 90 if along_x else 0):
        if along_x:
            wide, long = long, wide
        roof(b, rng, wide, long, high, rise, tile, over, rows, missing)
        for y in (-long / 2, long / 2):
            count = max(4, round(wide / .5))
            for i in range(count):
                x = -wide / 2 + wide * (i + .5) / count
                top = rise * (1 - abs(x) / (wide / 2))
                if top > .08:
                    b.box((x, y, high + top / 2), (wide / count - .01, .14, top), wall_tile)
        b.box((0, 0, high + .02), (wide - .05, long - .05, .05), "wood_light")


# ---- Furniture ------------------------------------------------------------------------------------
def bed(b, x, y, turn=0, blanket="plaid", metal=False):
    """With its head at +Y."""
    with b.at((x, y, 0), turn):
        frame = "metal_mid" if metal else "wood_mid"
        for sx in (-.46, .46):
            for sy, high in ((-.98, .5), (.98, .95)):
                b.box((sx, sy, high / 2), (.08, .08, high), frame)
        b.box((0, 0, .3), (.96, 1.96, .12), frame)
        b.box((0, .98, .72), (.9, .06, .34), frame)
        b.box((0, 0, .46), (.92, 1.9, .2), "bandage")
        b.box((0, -.28, .55), (1.0, 1.3, .08), blanket)
        b.box((0, .7, .6), (.62, .36, .13), "paper", (6, 0, 0))
        b.solid((0, 0, .35), (1.0, 2.0, .7))


def table(b, x, y, turn=0, wide=1.6, long=.8, tile="wood_light", things=True, rng=None):
    with b.at((x, y, 0), turn):
        for i in range(3):
            b.box((0, -long / 2 + long * (i + .5) / 3, .76), (wide, long / 3 - .012, .06), tile, ends="wood_end" if tile.startswith("wood") else None)
        for sx in (-1, 1):
            for sy in (-1, 1):
                b.box((sx * (wide / 2 - .1), sy * (long / 2 - .08), .37), (.08, .08, .74), "wood_dark")
        if things:
            b.tube((-.3 * wide, .1, .79), (-.3 * wide, .1, .93), .05, .05, "tin", 8)
            b.box((.18 * wide, -.05, .8), (.32, .24, .03), "paper", (0, 0, 14))
            b.box((.3 * wide, .16, .84), (.16, .16, .1), "label")
        b.solid((0, 0, .4), (wide, long, .8))


def chair(b, x, y, turn=0, tile="wood_mid", fallen=False):
    """Its back is at +Y."""
    with b.at((x, y, .24 if fallen else 0), turn, (90, 0) if fallen else (0, 0)):
        b.box((0, 0, .45), (.44, .44, .06), tile)
        for sx in (-.18, .18):
            for sy in (-.18, .18):
                b.box((sx, sy, .22 if sy < 0 else .47), (.05, .05, .44 if sy < 0 else .94), "wood_dark")
        for z in (.66, .86):
            b.box((0, .19, z), (.4, .04, .12), tile)


def shelf(b, rng, x, y, turn=0, wide=2.0, high=1.7, frame="metal_mid", full=.6, both=False, deep=.5, goods=("label", "tin", "paint_teal", "paint_yellow", "wood_red", "paper", "canvas")):
    """Goods look at -Y, or at both sides."""
    with b.at((x, y, 0), turn):
        for sx in (-1, 1):
            b.box((sx * wide / 2, 0, high / 2), (.05, deep, high), frame)
        rows = max(2, round(high / .5))
        for r in range(rows):
            z = .12 + r * (high - .15) / rows
            b.box((0, 0, z), (wide, deep, .04), frame)
            for face in ((-1, 1) if both else (-1,)):
                at = -wide / 2 + .16
                while at < wide / 2 - .14:
                    size = rng.uniform(.12, .26)
                    if rng.random() < full:
                        tall = rng.uniform(.14, .32)
                        tile = goods[rng.randrange(len(goods))]
                        if rng.random() < .35:
                            b.tube((at, face * deep * .22, z + .02), (at, face * deep * .22, z + .02 + tall * .8), size * .42, size * .42, tile, 7)
                        else:
                            b.box((at, face * deep * .22, z + .02 + tall / 2), (size * .86, deep * .36, tall), tile, (0, 0, rng.uniform(-8, 8)))
                    at += size + .03
        if not both:
            b.box((0, deep / 2, high / 2), (wide, .03, high), frame)
        b.solid((0, 0, high / 2), (wide + .05, deep + .05, high))


def stove(b, x, y, turn=0, light=True):
    """Iron stove with its pipe. It looks at -Y."""
    with b.at((x, y, 0), turn):
        for sx in (-.26, .26):
            for sy in (-.2, .2):
                b.box((sx, sy, .1), (.07, .07, .2), "metal_dark")
        b.box((0, 0, .55), (.72, .58, .72), "metal_dark")
        b.box((0, 0, .94), (.82, .68, .06), "metal_mid")
        b.box((0, -.3, .5), (.44, .04, .34), "ember" if light else "rubber")
        for z in (.4, .52, .64):
            b.box((0, -.33, z), (.48, .03, .03), "metal_mid")
        b.tube((.1, .12, .96), (.1, .12, 2.7), .08, .08, "metal_mid", 9)
        b.tube((-.18, -.06, .97), (-.18, -.06, 1.14), .15, .17, "tin", 10)
        b.tube((-.02, -.06, 1.08), (.2, -.12, 1.1), .02, .02, "wood_dark", 5)
        if light:
            b.lamp((0, -.7, .7), "ember", 5, 1.6)
        b.solid((0, 0, .5), (.84, .7, 1.0))


def desk_radio(b, x, y, turn=0):
    """A table with a radio of those that reach far, its microphone and its lamp."""
    with b.at((x, y, 0), turn):
        table(b, 0, 0, 0, 1.5, .75, "wood_mid", things=False)
        b.box((-.1, .1, 1.0), (.78, .36, .4), "metal_dark")
        b.box((-.24, -.09, 1.05), (.36, .03, .2), "lantern")
        for i in range(3):
            b.tube((.12 + i * .1, -.08, .94), (.12 + i * .1, -.12, .94), .035, .035, "metal_light", 8)
        b.box((.16, -.09, 1.1), (.18, .02, .1), "rubber")
        b.tube((-.5, -.2, .8), (-.5, -.24, 1.0), .02, .02, "metal_dark", 6)
        b.blob((-.5, -.26, 1.04), .05, "metal_mid", __import__("random").Random(2), 0, 0)
        b.tube((.26, .2, 1.2), (.34, .2, 2.0), .012, .006, "metal_light", 5)
        b.box((.55, -.1, .81), (.26, .2, .03), "paper", (0, 0, 20))
        b.lamp((-.2, -.5, 1.2), "warm", 4, 1.3)


def bench_of_tools(b, rng, x, y, turn=0):
    """A workbench against a wall, which is at +Y."""
    with b.at((x, y, 0), turn):
        for i in range(3):
            b.box((0, -.25 + i * .25, .92), (2.2, .24, .08), ("wood_light", "wood_mid")[i % 2], ends="wood_end")
        for sx in (-1, 1):
            b.box((sx * .98, 0, .44), (.12, .66, .88), "wood_dark")
        b.box((0, .05, .3), (1.9, .55, .05), "wood_mid")
        b.box((0, .37, 1.5), (2.2, .05, .9), "wood_dark")
        for i in range(6):
            at = -.9 + i * .36
            b.box((at, .32, 1.5 - (i % 3) * .04), (.05, .03, .44), ("metal_mid", "wood_light", "metal_dark")[i % 3])
            b.box((at, .31, 1.74 - (i % 3) * .05), (.18, .05, .07), ("metal_dark", "rust", "metal_mid")[i % 3])
        b.box((-.7, -.12, 1.03), (.3, .2, .14), "metal_dark")
        b.box((-.7, -.3, 1.05), (.26, .06, .18), "metal_mid")
        b.box((.3, -.1, .99), (.46, .05, .03), "metal_light", (0, 0, 24))
        crate(b, .5, .05, .33, .36, 8)
        b.solid((0, 0, .5), (2.3, .85, 1.0))


def counter(b, x, y, turn=0, wide=3.0, tile="wood_mid", top="wood_light", till=True):
    with b.at((x, y, 0), turn):
        count = max(2, round(wide / .7))
        for i in range(count):
            b.box((-wide / 2 + wide * (i + .5) / count, 0, .47), (wide / count - .02, .56, .94), tile)
        b.box((0, 0, .98), (wide + .1, .68, .07), top)
        if till:
            b.box((wide * .28, .04, 1.13), (.42, .36, .22), "metal_dark")
            b.box((wide * .28, .1, 1.32), (.3, .05, .18), "glass", (-14, 0, 0))
        b.solid((0, 0, .5), (wide + .1, .7, 1.0))


def cot(b, x, y, turn=0, sheet="paper", drip=False):
    """Hospital bed with its head at +Y."""
    with b.at((x, y, 0), turn):
        for sx in (-.42, .42):
            for sy in (-.9, .9):
                b.tube((sx, sy, 0), (sx, sy, .56), .025, .025, "metal_light", 6)
                b.tube((sx - .03, sy, .06), (sx + .03, sy, .06), .06, .06, "rubber", 8)
        b.box((0, 0, .54), (.9, 1.94, .08), "metal_light")
        b.box((0, 0, .66), (.86, 1.88, .16), sheet)
        b.box((0, .66, .78), (.56, .36, .12), "paper", (10, 0, 0))
        for sy in (-.98, .98):
            b.box((0, sy, .8), (.9, .04, .5 if sy > 0 else .3), "metal_mid")
        if drip:
            b.tube((.62, .7, 0), (.62, .7, 1.9), .02, .02, "metal_light", 6)
            b.box((.62, .7, 1.72), (.16, .05, .26), "glass")
        b.solid((0, 0, .4), (.95, 2.0, .8))


def locker(b, x, y, turn=0, count=3, tile="metal_mid", open_one=-1):
    """Metal lockers against a wall at +Y."""
    with b.at((x, y, 0), turn):
        for i in range(count):
            at = (i - (count - 1) / 2) * .46
            b.box((at, 0, .95), (.45, .46, 1.9), tile if i % 2 == 0 else "tin")
            if i == open_one:
                b.box((at, -.24, .95), (.38, .02, 1.74), "rubber")
                b.box((at - .22, -.42, .95), (.03, .4, 1.8), tile)
            else:
                for z in (1.55, 1.63, 1.71):
                    b.box((at, -.24, z), (.26, .02, .03), "metal_dark")
                b.box((at + .15, -.25, 1.0), (.03, .04, .14), "metal_dark")
        b.solid((0, 0, .95), (count * .46, .5, 1.9))


def generator(b, x, y, turn=0):
    with b.at((x, y, 0), turn):
        for sx in (-.62, .62):
            for sy in (-.34, .34):
                b.tube((sx, sy, .08), (sx, sy, 1.02), .035, .035, "metal_dark", 7)
            b.tube((sx, -.34, 1.02), (sx, .34, 1.02), .035, .035, "metal_dark", 7)
        for sy in (-.34, .34):
            b.tube((-.62, sy, 1.02), (.62, sy, 1.02), .035, .035, "metal_dark", 7)
            b.tube((-.66, sy, .08), (.66, sy, .08), .04, .04, "metal_dark", 7)
        b.box((-.18, 0, .46), (.72, .52, .6), "paint_yellow")
        b.tube((.2, 0, .46), (.56, 0, .46), .24, .2, "metal_mid", 12)
        b.box((-.1, 0, .88), (.86, .5, .2), "paint")
        b.tube((-.36, 0, .98), (-.36, 0, 1.05), .07, .07, "metal_dark", 9)
        b.box((-.18, -.28, .5), (.4, .03, .3), "metal_dark")
        for i in range(3):
            b.tube((-.3 + i * .12, -.29, .52), (-.3 + i * .12, -.32, .52), .035, .035, ("lantern", "metal_light", "metal_light")[i], 8)
        b.solid((0, 0, .5), (1.4, .8, 1.05))


def pump(b, x, y, turn=0):
    """Hand pump over a trough of stone."""
    with b.at((x, y, 0), turn):
        b.box((0, 0, .08), (1.0, 1.0, .18), "cobble")
        b.tube((0, .2, .16), (0, .2, 1.05), .1, .085, "rust", 10)
        b.tube((0, .2, 1.05), (0, .2, 1.22), .13, .11, "metal_dark", 10)
        b.tube((0, .14, .86), (0, -.26, .82), .05, .045, "rust", 8)
        b.tube((0, -.26, .82), (0, -.28, .7), .045, .045, "rust", 8)
        b.tube((0, .22, 1.18), (0, .72, 1.42), .025, .025, "metal_mid", 6)
        b.box((0, -.42, .3), (.92, .5, .44), "stone_mid")
        b.box((0, -.42, .51), (.74, .34, .03), "glass")
        b.solid((0, 0, .4), (1.0, 1.0, .8))


def drum(b, x, y, tile="paint_teal", fallen=False, z=0):
    with b.at((x, y, z + (.29 if fallen else 0)), 24 if fallen else 0, (90, 0) if fallen else (0, 0)):
        b.smooth = True
        b.tube((0, 0, 0), (0, 0, .88), .29, .29, tile, 14, cap_tile="metal_mid")
        b.smooth = False
        for h in (.02, .3, .58, .86):
            b.tube((0, 0, h - .012), (0, 0, h + .012), .305, .305, "metal_dark", 14)


def sacks(b, rng, x, y, turn=0, rows=3, wide=3.0, tile="canvas"):
    """Wall of sandbags along X."""
    with b.at((x, y, 0), turn):
        for r in range(rows):
            count = round(wide / .62)
            for i in range(count - r % 2):
                at = -wide / 2 + .31 + i * wide / count + (r % 2) * .31
                b.blob((at, rng.uniform(-.03, .03), .13 + r * .21), (.35, .24, .135), [tile + "_dark" if tile == "canvas" else tile, tile, tile], rng, .06, 1)
        b.solid((0, 0, rows * .11), (wide, .55, rows * .22))


def rug(b, x, y, wide, long, tile="rag_teal", turn=0):
    with b.at((x, y, 0), turn):
        b.box((0, 0, .062), (wide, long, .02), tile)
        for s in (-1, 1):
            b.box((0, s * long * .44, .068), (wide, long * .05, .02), "paper")


def bulb(b, x, y, z, tone="warm", radius=7, power=1.8):
    """Hangs from the ceiling."""
    b.box((x, y, z + .3), (.02, .02, .6), "rubber")
    b.tube((x, y, z), (x, y, z + .1), .16, .05, "metal_dark", 9)
    b.blob((x, y, z - .03), .06, "lantern", __import__("random").Random(3), 0, 0)
    b.lamp((x, y, z - .2), tone, radius, power)


def tube_light(b, x, y, z, turn=0, on=True, tone="cold"):
    with b.at((x, y, z), turn):
        b.box((0, 0, 0), (1.5, .22, .06), "metal_light")
        b.box((0, 0, -.045), (1.36, .1, .04), "lantern" if on else "glass")
    if on:
        b.lamp((x, y, z - .3), tone, 7, 1.7)


def rubbish(b, rng, spots, tiles=("paper", "label", "rag_grey", "canvas")):
    """Papers and rags on the floor. They stop nobody."""
    for x, y in spots:
        for _ in range(3):
            b.box((x + rng.uniform(-.5, .5), y + rng.uniform(-.5, .5), .07), (rng.uniform(.12, .32), rng.uniform(.1, .24), .02), tiles[rng.randrange(len(tiles))], (0, 0, rng.uniform(0, 180)))


def around_the_house(b, rng, wide, long, doors=(), size=.42, step=1.6):
    """Weeds along the walls, but not in the doors."""
    spots = []
    for name, (place, turn, length) in sides(wide, long).items():
        for i in range(int(length / step) + 1):
            x = -length / 2 + i * step + rng.uniform(-.2, .2)
            if any(side == name and abs(x - at) < w / 2 + .5 for side, at, w, _ in doors):
                continue
            a = math.radians(turn)
            spots.append((place[0] + x * math.cos(a) + .3 * math.sin(a), place[1] + x * math.sin(a) - .3 * math.cos(a)))
    weeds(b, rng, spots, size)
