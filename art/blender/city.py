"""
San Martín, the city where the story begins: a few streets that everybody left in a hurry. Houses that can be entered, blocks that
cannot, and what there is in a street. The front of everything looks at -Y.
"""
import math

from mathutils import Vector

from props import wreck
from rooms import (around_the_house, bed, bench_of_tools, bulb, chair, cot, counter, desk_radio, drum, flat_roof, generator, locker, pitched_roof, room, rubbish, rug,
                   sacks, shelf, sides, stove, table, tube_light)
from structures import barrel, chimney, crate, ivy, post, weeds


# ---- Fronts ---------------------------------------------------------------------------------------
def panel(b, x, z, wide, high, tile, y=0.0):
    """One face that looks at -Y."""
    b.face([b.vert((x - wide / 2, y, z - high / 2)), b.vert((x + wide / 2, y, z - high / 2)), b.vert((x + wide / 2, y, z + high / 2)), b.vert((x - wide / 2, y, z + high / 2))], tile)


def skin(b, length, low, high, tile, step=2.0):
    """A wall of flat faces, small enough for its bricks to look like bricks."""
    across, up = max(1, round(length / step)), max(1, round((high - low) / step * 1.3))
    for i in range(across):
        for k in range(up):
            panel(b, -length / 2 + length * (i + .5) / across, low + (high - low) * (k + .5) / up, length / across, (high - low) / up, tile)


def opening(b, rng, x, z, wide, high, frame="metal_dark", lit=.1, sill="concrete", cross=True):
    luck = rng.random()
    panel(b, x, z, wide + .16, high + .16, frame, -.04)
    panel(b, x, z, wide, high, "window" if luck < lit else "rubber" if luck > .9 else "glass", -.08)
    if cross:
        panel(b, x, z, .06, high, frame, -.11)
    if sill:
        b.box((x, -.1, z - high / 2 - .08), (wide + .3, .24, .1), sill)
    if .3 < luck < .36:         # Boards of whoever wanted nobody to look in.
        b.box((x, -.14, z + .1), (wide + .4, .05, .22), "wood_grey", (0, 10, 0))
        b.box((x, -.15, z - .3), (wide + .4, .05, .22), "wood_mid", (0, -8, 0))
    elif .5 < luck < .54:       # A sheet with a message.
        b.box((x, -.16, z - .5), (wide * 1.1, .03, high * .9), "paper", (4, 0, 0))
        b.box((x, -.19, z - .45), (wide * .7, .02, .12), "paint", (4, 0, 0))


def block(b, rng, wide, long, floors, tile, trim, each=3.0, ground=3.4, windows=(3.0, 1.3, 1.5), balcony=None, shops=False, lit=.1, step=2.0):
    """A whole building nobody can enter."""
    high = ground + each * (floors - 1)
    for name, (place, turn, length) in sides(wide, long).items():
        with b.at(place, turn):
            skin(b, length, 0, ground, tile if not shops else "concrete", step)
            skin(b, length, ground, high, tile, step)
            count = max(1, int((length - .8) / windows[0]))
            for f in range(floors):
                z = ground * .5 if f == 0 else ground + each * (f - .5)
                if f == 0 and (shops or name == "front"):
                    continue
                for i in range(count):
                    x = (i - (count - 1) / 2) * windows[0]
                    opening(b, rng, x, z + .1, windows[1], windows[2] if f else 1.2, lit=lit if f else 0)
                    if balcony and f and name in ("front", "back") and i % 2 == f % 2:
                        b.box((x, -.55, z - windows[2] / 2 - .24), (windows[1] + 1.0, 1.1, .12), "concrete")
                        b.box((x, -1.06, z - windows[2] / 2 + .3), (windows[1] + 1.0, .06, .9), balcony)
                        for s in (-1, 1):
                            b.box((x + s * (windows[1] + .96) / 2, -.55, z - windows[2] / 2 + .3), (.06, 1.0, .9), balcony)
                        if rng.random() < .4:
                            b.blob((x + .5, -.7, z - windows[2] / 2 + .3), (.24, .24, .3), ["leaf_dark", "dry_grass"], rng, .2, 0)
            b.box((0, -.08, ground), (length + .2, .2, .22), trim)
            b.box((0, -.12, high + .1), (length + .3, .3, .5), trim)
            if name == "front" and not shops:       # The way in, shut for ever.
                b.box((0, -.1, 1.25), (1.9, .12, 2.5), "metal_dark")
                for s in (-1, 1):
                    panel(b, s * .42, 1.2, .74, 2.1, "wood_dark" if floors % 2 else "paint_burnt", -.18)
                b.box((0, -.7, 2.75), (2.8, 1.4, .14), trim)
                b.box((0, -.18, 1.3), (1.9, .05, .2), "wood_grey", (0, 28, 0))
                b.box((0, -.2, 1.3), (1.9, .05, .2), "wood_mid", (0, -26, 0))
                for s in (-1, 1):
                    for i in range(max(1, int((length / 2 - 2) / windows[0]) + 1)):
                        x = s * (2.4 + i * windows[0])
                        if abs(x) < length / 2 - .8:
                            opening(b, rng, x, ground * .5 + .1, windows[1], 1.2, lit=0)
    b.face([b.vert((-wide / 2, -long / 2, high + .12)), b.vert((wide / 2, -long / 2, high + .12)), b.vert((wide / 2, long / 2, high + .12)), b.vert((-wide / 2, long / 2, high + .12))], "stone_dark")
    b.solid((0, 0, 3), (wide + .1, long + .1, 6))
    return high


def roof_things(b, rng, wide, long, high):
    b.box((-wide * .22, long * .1, high + 1.2), (2.6, 2.4, 2.2), "concrete")
    panel(b, -wide * .22, high + 1.0, .9, 1.8, "metal_dark", long * .1 - 1.24)
    with b.at((wide * .24, long * .16, high)):
        for sx in (-.6, .6):
            for sy in (-.6, .6):
                b.box((sx, sy, .6), (.1, .1, 1.2), "metal_dark")
        b.tube((0, 0, 1.2), (0, 0, 2.9), .95, .95, "wood_mid", 12, cap_tile="wood_dark")
        b.tube((0, 0, 2.9), (0, 0, 3.5), 1.02, .06, "shingle", 12)
    b.box((wide * .1, -long * .28, high + .5), (1.3, 1.0, .8), "metal_mid")
    for x in (-.1, .02):
        b.tube((wide * x, long * .36, high), (wide * x, long * .36, high + 2.4), .03, .02, "metal_mid", 4)


def flats_a(b, rng):
    high = block(b, rng, 12, 10, 5, "brick", "concrete", balcony="metal_dark", lit=.05)
    roof_things(b, rng, 12, 10, high)
    with b.at((6, 0, 0), 90):
        ivy(b, rng, 2.0, .1, 3.0, 6.5, -.12)
    rubbish(b, rng, ((1.6, -5.8), (-2.4, -5.7)))


def flats_b(b, rng):
    high = block(b, rng, 10, 10, 4, "plaster", "paint_teal", windows=(2.6, 1.2, 1.5), balcony="wood_white", lit=.07, step=3.0)
    roof_things(b, rng, 10, 10, high)
    for x in (-3.0, 3.2):
        b.box((x, -5.3, 6.0), (.8, .5, .6), "metal_light")
    with b.at((-5, 0, 0), -90):         # The fire escape.
        for f in range(1, 4):
            z = 3.4 + 3 * (f - 1)
            b.box((0, -.7, z), (4.2, 1.2, .08), "metal_dark")
            b.box((0, -1.26, z + .9), (4.2, .05, .06), "metal_dark")
            b.box((.2 if f % 2 else -.2, -.7, z - 1.5), (3.6, .6, .08), "metal_dark", (0, 40 if f % 2 else -40, 0))
            for x in (-2.0, 0, 2.0):
                b.box((x, -1.26, z + .45), (.05, .05, .9), "metal_dark")


def flats_c(b, rng):
    """Two floors of homes over three shops."""
    w, l = 14, 9
    high = block(b, rng, w, l, 3, "wood_red", "wood_white", windows=(2.8, 1.3, 1.5), shops=True, lit=.12, step=2.4)
    with b.at((0, -l / 2, 0)):
        for i, (x, tile) in enumerate(((-4.6, "paint_yellow"), (0, "paint_teal"), (4.6, "paint"))):
            panel(b, x, 1.5, 4.0, 2.7, "metal_dark", -.05)
            panel(b, x - .6, 1.6, 2.4, 2.1, "window" if i == 1 else "glass", -.09)
            panel(b, x + 1.3, 1.3, 1.1, 2.3, "wood_dark" if i else "rubber", -.09)
            for k in range(6):          # Striped awning, torn in one of them.
                if i == 2 and k in (1, 2):
                    continue
                b.box((x - 1.75 + k * .7, -.7, 2.72), (.69, 1.4, .05), tile if k % 2 else "paper", (-22, 0, 0))
            b.box((x, -.14, 3.12), (4.1, .16, .5), tile)
            for k in range(6):
                b.box((x - 1.2 + k * .48, -.24, 3.12), (.3, .03, .28), "paper")
        for k in range(4):
            b.box((-4.6, -.16, .6 + k * .5), (3.8, .04, .44), "tin")
        b.lamp((-.6, -1.6, 1.7), "warm", 8, 2.0)
        rubbish(b, rng, ((4.4, -1.4), (2.6, -1.0), (-2.4, -1.2)))
    for x in (-4, 3):
        b.box((x, 1, high + .5), (1.4, 1.2, .8), "metal_mid")


def office(b, rng):
    """Concrete and ribbons of glass, with some floors in the dark and one still lit."""
    w, l, floors, each = 12, 12, 7, 3.2
    high = floors * each
    for name, (place, turn, length) in sides(w, l).items():
        with b.at(place, turn):
            for f in range(floors):
                skin(b, length, f * each, f * each + 1.1, "concrete", 4)
                for i in range(5):
                    luck = rng.random()
                    panel(b, -length / 2 + length * (i + .5) / 5, f * each + 2.15, length / 5 - .1, 2.1, "window" if f == 4 and luck < .5 else "rubber" if luck > .93 else "glass", .03)
                    b.box((-length / 2 + length * i / 5, -.02, f * each + 2.15), (.16, .16, 2.1), "metal_mid")
            b.box((0, -.06, high + .3), (length + .24, .24, .8), "concrete")
            if name == "front":
                b.box((0, -1.0, 3.3), (5.2, 2.2, .3), "metal_mid")
                panel(b, 0, 1.45, 3.4, 2.9, "metal_dark", -.06)
                for s in (-1, 1):
                    panel(b, s * .82, 1.4, 1.5, 2.6, "glass", -.1)
                    b.box((s * 2.3, -1.8, 1.6), (.24, .24, 3.2), "metal_mid")
    b.face([b.vert((-w / 2, -l / 2, high + .2)), b.vert((w / 2, -l / 2, high + .2)), b.vert((w / 2, l / 2, high + .2)), b.vert((-w / 2, l / 2, high + .2))], "stone_dark")
    roof_things(b, rng, w, l, high)
    b.solid((0, 0, 3), (w + .1, l + .1, 6))


def far(wide, high, seed):
    """Seen from behind the containers: a shape with some light in it."""
    def make(b, rng):
        for name, (place, turn, length) in sides(wide, wide * .8).items():
            with b.at(place, turn):
                panel(b, 0, high / 2, length, high, ("concrete", "brick", "stone_dark")[seed])
                if name == "back":
                    continue
                for z in range(int(high / 3.4)):
                    if rng.random() < .24:
                        continue
                    panel(b, 0, 2.6 + z * 3.4, length * .84, 1.5, "glass", -.1)
                    for i in range(3):
                        if rng.random() < .16:
                            panel(b, (rng.random() - .5) * length * .7, 2.6 + z * 3.4, 1.4, 1.4, "window", -.16)
        b.face([b.vert((-wide / 2, -wide * .4, high)), b.vert((wide / 2, -wide * .4, high)), b.vert((wide / 2, wide * .4, high)), b.vert((-wide / 2, wide * .4, high))], "stone_dark")
        b.box((wide * .16, 0, high + 1.2), (wide * .3, wide * .3, 2.4), "stone_dark")
        if seed == 1:
            b.box((-wide * .2, 0, high + 3), (.24, .24, 6), "metal_dark")
    return make


# ---- Houses that can be entered ---------------------------------------------------------------------
HOME = (8.4, 6.8, 2.8)


def home(b, rng):
    """Where everything begins: somebody packed half of a life and left the rest."""
    w, l, h = HOME
    doors = [("front", -1.4, 2.0, 2.2)]
    windows = [("front", 2.1, 1.6, 1.8, 1.2, "planks"), ("right", -.6, 1.6, 1.5, 1.1, "lit"), ("left", .8, 1.6, 1.4, 1.1, "dark"), ("back", 1.4, 1.7, 1.4, 1.0, "dark")]
    room(b, rng, w, l, h, "brick", "plaster", ("wood_mid", "wood_light", "wood_mid"), doors, windows, "wood_white", "paint_teal", course=.9)
    b.box((-1.4, -l / 2 - .7, .07), (2.6, 1.3, .16), "concrete")
    for x in (-2.6, -.2):
        b.box((x, -l / 2 - 1.2, 1.2), (.12, .12, 2.4), "wood_white")
        b.solid((x, -l / 2 - 1.2, 1.2), (.16, .16, 2.4))
    b.box((-1.4, -l / 2 - .7, 2.46), (2.9, 1.5, .1), "shingle", (-7, 0, 0))
    bed(b, 3.3, 2.0, 0, "rag_teal")
    with b.at((2.2, 2.95, 0)):          # Bedside table and its lamp.
        b.box((0, 0, .28), (.5, .42, .56), "wood_dark")
        b.tube((0, 0, .56), (0, 0, .8), .03, .03, "metal_mid", 6)
        b.tube((0, 0, .78), (0, 0, 1.0), .16, .1, "lantern", 9)
        b.lamp((0, -.4, 1.1), "warm", 5, 1.5)
        b.solid((0, 0, .4), (.5, .45, .8))
    desk_radio(b, -3.5, -.6, 90)
    chair(b, -2.6, -.6, -90)
    for i in range(3):                  # Kitchen along the back.
        b.box((-3.4 + i * .82, 2.95, .46), (.8, .6, .92), ("wood_white", "wood_blue", "wood_white")[i])
        b.box((-3.4 + i * .82, 2.95, .95), (.82, .64, .06), "stone_light")
        b.box((-3.4 + i * .82, 3.12, 2.0), (.8, .34, .7), "wood_white")
    b.solid((-2.58, 2.95, .5), (2.5, .66, 1.0))
    b.box((-.5, 2.9, .95), (.78, .7, 1.9), "metal_light")
    b.box((-.5, 2.53, 1.2), (.7, .03, .04), "metal_dark")
    b.solid((-.5, 2.9, .95), (.8, .72, 1.9))
    table(b, .7, .3, 0, 1.4, .8, "wood_mid")
    chair(b, .4, -.5, 180)
    chair(b, 1.9, .7, 60, fallen=True)
    with b.at((3.2, -1.7, 0), 90):      # Sofa.
        b.box((0, 0, .26), (1.9, .8, .36), "rag_red")
        b.box((0, .36, .62), (1.9, .22, .6), "rag_red")
        for s in (-1, 1):
            b.box((s * .94, 0, .42), (.2, .84, .5), "rag_red")
        b.solid((0, .05, .4), (2.1, .9, .8))
    rug(b, 1.6, -1.7, 1.6, 2.2, "rag_teal", 4)
    with b.at((.1, -2.4, 0), -18):      # The suitcase that stayed.
        b.box((0, 0, .16), (.8, .5, .28), "leather")
        b.box((0, .26, .5), (.8, .06, .5), "leather_dark", (-12, 0, 0))
        b.box((.1, 0, .32), (.4, .3, .08), "denim")
        b.box((-.2, -.05, .33), (.26, .3, .06), "plaid")
    for i in range(3):
        b.box((.9 + i * .55, 3.27, 1.7 + (i % 2) * .14), (.36, .03, .44), "wood_dark")
        b.box((.9 + i * .55, 3.245, 1.7 + (i % 2) * .14), (.28, .02, .36), ("leaf_light", "paint_teal", "gold_mid")[i])
    bulb(b, -.6, .2, h - .5)
    rubbish(b, rng, ((-1.4, -1.6), (.4, 1.6)))
    b.mark("search", (-2.5, 2.1, 0))
    b.mark("use_radio", (-2.6, -.6, 0), 90)
    b.mark("use_bed", (2.4, 1.4, 0), -90)
    around_the_house(b, rng, w, l, doors, .36, 2.0)


def home_roof(b, rng):
    """The floor above and the roof: both go away while somebody is inside."""
    w, l, h = HOME
    b.box((0, 0, h + .06), (w + .3, l + .3, .16), "wood_white")
    for name, (place, turn, length) in sides(w, l).items():
        with b.at(place, turn):
            skin(b, length, h + .1, h + 2.8, "wood_blue", 1.7)
            for x in ((-2.2, 2.2) if length > 7 else (-1.4, 1.4)):
                opening(b, rng, x, h + 1.5, 1.2, 1.3, "wood_white", lit=0, sill="wood_white")
    with b.at((0, 0, 0)):
        pitched_roof(b, rng, w, l, h + 2.8, 1.9, ("shingle", "shingle", "tin_rust"), "wood_blue", True)
    chimney(b, 2.9, 1.5, h + 3.0, h + 5.6, "brick", False, .7)


GARAGE = (11.0, 8.0, 3.8)


def garage(b, rng):
    """The mechanic's: a car on the lift and batteries on the shelf."""
    w, l, h = GARAGE
    doors = [("front", -1.8, 4.4, 3.1), ("front", 3.9, 2.0, 2.2)]
    windows = [("right", 0, 2.0, 2.2, 1.0, "dark"), ("left", 1.0, 2.2, 2.0, .9, "broken"), ("back", -2.0, 2.5, 2.6, .8, "lit")]
    room(b, rng, w, l, h, "brick", "concrete", ("concrete", "stone_dark", "concrete"), doors, windows, "metal_mid", None, course=.95, planked=False)
    for i in range(3):          # The shutter, half open.
        b.box((-1.8, -l / 2 - .05, 2.62 + i * .17), (4.3, .08, .16), "tin")
    with b.at((0, -l / 2 - .2, 3.45)):
        b.box((0, 0, 0), (8.6, .16, .6), "paint_yellow")
        for i in range(13):
            b.box((-3.0 + i * .5, -.1, 0), (.32, .03, .32), "rubber")
    with b.at((-2.2, .4, 0)):           # The lift, and the car that nobody will come for.
        for s in (-1, 1):
            b.box((s * 1.5, .2, 1.5), (.3, .4, 3.0), "paint")
            b.box((s * .9, .2, 1.4), (1.0, .2, .12), "metal_dark")
            b.solid((s * 1.5, .2, 1.5), (.4, .5, 3))
        with b.at((0, 0, 1.42)):
            wreck(b, rng)
        b.solid((0, .2, 2.4), (1.8, 4.0, 1.6))
    bench_of_tools(b, rng, 3.2, 3.5, 0)
    shelf(b, rng, .6, 3.6, 0, 1.8, 2.0, "metal_dark", .8, goods=("rubber", "metal_dark", "paint_yellow", "rust", "metal_mid"))
    with b.at((4.9, .4, 0), -90):       # Batteries, being charged by the last light of the sun.
        b.box((0, 0, .8), (1.8, .6, .08), "metal_mid")
        for x in (-.8, .8):
            b.box((x, 0, .4), (.08, .5, .8), "metal_dark")
        for i in range(3):
            b.box((-.55 + i * .55, 0, .98), (.4, .3, .28), "metal_dark")
            for s, tile in ((-.1, "paint"), (.1, "metal_light")):
                b.tube((-.55 + i * .55 + s, 0, 1.12), (-.55 + i * .55 + s, 0, 1.19), .035, .035, tile, 7)
        b.solid((0, 0, .6), (1.9, .7, 1.2))
    for i in range(4):
        b.tube((-4.8, 2.9, .13 + i * .22), (-4.8, 2.9, .33 + i * .22), .36, .36, "rubber", 14, cap_tile="metal_dark")
    b.solid((-4.8, 2.9, .5), (.8, .8, 1))
    drum(b, -4.8, -1.2, "paint_teal")
    drum(b, -4.7, -1.9, "rust")
    b.solid((-4.75, -1.55, .45), (.7, 1.4, .9))
    tube_light(b, 2.6, .6, h - .1, 90)
    tube_light(b, -2.2, 2.6, h - .1, 0, False)
    b.box((1.6, -.6, .065), (1.4, 1.0, .01), "rubber", (0, 0, 20))
    b.mark("search", (.6, 2.5, 0))
    b.mark("item_battery", (4.0, .4, 0), -90)
    b.mark("use_bench", (3.2, 2.5, 0), 0)
    around_the_house(b, rng, w, l, doors, .36, 2.2)


def garage_roof(b, rng):
    w, l, h = GARAGE
    flat_roof(b, rng, w, l, h, "stone_dark", "concrete", "concrete", 2)
    b.tube((-3.6, 1.5, h + .2), (-3.6, 1.5, h + 1.1), .7, .7, "rubber", 16, cap_tile="metal_dark")


MARKET = (15.0, 11.0, 3.6)


def market(b, rng):
    """The supermarket. Almost everything is gone, and not everybody left."""
    w, l, h = MARKET
    doors = [("front", 0, 2.6, 2.5), ("back", 5.4, 2.0, 2.2)]
    windows = [("front", -4.4, 1.55, 4.2, 2.0, "dark"), ("front", 4.4, 1.55, 4.2, 2.0, "planks"), ("left", 0, 2.5, 3.0, .8, "dark")]
    room(b, rng, w, l, h, "concrete", "wood_white", ("concrete", "stone_light"), doors, windows, "metal_mid", None, planked=False)
    with b.at((0, -l / 2 - .3, 3.35)):
        b.box((0, 0, 0), (w - 1.2, .3, .9), "paint")
        for i in range(12):
            b.box((-3.4 + i * .62, -.17, .02), (.42, .04, .5), "lantern" if i not in (4, 9) else "glass")
        b.lamp((0, -1.2, -.4), "ember", 9, 2.0)
    for i, x in enumerate((-5.4, -2.7, 2.7, 5.4)):         # Aisles.
        for y in (-.4, 2.1):
            shelf(b, rng, x, y, 90, 2.4, 1.8, "metal_light", .42 + .1 * (i % 2), True, .8)
    shelf(b, rng, -4.2, 5.1, 0, 3.4, 2.0, "metal_light", .5)
    with b.at((0, 5.05, 0)):             # Fridges.
        for i in range(3):
            b.box((-1.3 + i * 1.3, 0, 1.0), (1.26, .7, 2.0), "metal_light")
            b.box((-1.3 + i * 1.3, -.36, 1.05), (1.06, .03, 1.6), "window" if i == 1 else "glass")
        b.solid((0, 0, 1), (3.9, .75, 2))
        b.lamp((0, -1.0, 1.4), "cold", 7, 1.8)
    counter(b, -4.6, -3.7, 90, 1.9, "paint_teal", "metal_light")
    counter(b, -2.6, -3.7, 90, 1.9, "paint_teal", "metal_light")
    with b.at((3.6, -3.4, .34), 30, (0, 90)):            # A trolley on its side.
        for i in range(6):
            b.box((-.4 + i * .16, 0, .5), (.02, .6, .5), "metal_light")
            b.box((0, -.3 + i * .12, .5), (.9, .02, .5), "metal_light")
        b.box((.5, 0, .85), (.06, .62, .05), "paint")
    crate(b, 6.4, -3.6, 0, .7, 12)
    crate(b, 6.5, -2.8, 0, .6, 50)
    b.solid((6.45, -3.2, .4), (.9, 1.6, .8))
    for x, y, on in ((-4, 1, True), (4, 1, False), (0, -3, False), (0, 3.4, True)):
        tube_light(b, x, y, h - .1, 90, on)
    rubbish(b, rng, ((-1, -1), (1, 1.4), (-4, -1.8), (4.2, 3.6), (0, -3.4), (5.6, -.8)), ("paper", "label", "paint_yellow", "rag_grey"))
    b.mark("search", (-4.2, 4.2, 0))
    b.mark("item_food", (0, 4.0, 0), 0)
    around_the_house(b, rng, w, l, doors, .34, 2.6)


def market_roof(b, rng):
    w, l, h = MARKET
    flat_roof(b, rng, w, l, h, "stone_dark", "paint_yellow", "wood_white", 4)


PHARMACY = (8.4, 7.0, 3.1)


def pharmacy(b, rng):
    w, l, h = PHARMACY
    doors = [("front", 1.6, 2.0, 2.3)]
    windows = [("front", -1.9, 1.55, 3.2, 1.8, "lit"), ("right", 0, 2.2, 1.8, .8, "dark")]
    room(b, rng, w, l, h, "plaster", "wood_white", ("stone_light", "concrete"), doors, windows, "paint_teal", None, planked=False)
    with b.at((-2.6, -l / 2 - .8, 3.3)):          # Its cross, still on.
        b.box((0, .4, 0), (.08, .8, .08), "metal_dark")
        b.box((0, 0, 0), (.2, 1.0, .36), "spore")
        b.box((0, 0, 0), (.2, .36, 1.0), "spore")
        b.lamp((0, -.7, -.6), "spirit", 7, 1.8)
    b.box((1.2, -l / 2 - .14, 2.8), (4.6, .14, .5), "paint_teal")
    for i in range(8):
        b.box((-.4 + i * .46, -l / 2 - .23, 2.8), (.3, .03, .28), "wood_white")
    counter(b, -.6, .6, 0, 4.0, "wood_white", "metal_light")
    for x in (-2.8, -.6, 1.6):
        shelf(b, rng, x, 3.1, 0, 2.0, 2.1, "wood_white", .75, goods=("paper", "label", "petal_red", "paint_teal", "bandage", "wood_white"))
    shelf(b, rng, -3.8, -1.4, -90, 2.0, 1.7, "wood_white", .5, goods=("paper", "label", "paint_teal"))
    chair(b, 3.6, .2, 90)
    chair(b, 3.6, -.6, 90)
    tube_light(b, 0, 1.8, h - .1)
    tube_light(b, 0, -1.6, h - .1, 0, False)
    rubbish(b, rng, ((1.0, -1.6), (-1.4, -.8), (.6, 1.8)))
    b.mark("search", (-.6, 2.1, 0))
    around_the_house(b, rng, w, l, doors, .34, 2.2)


def pharmacy_roof(b, rng):
    w, l, h = PHARMACY
    for name, (place, turn, length) in sides(w, l).items():
        with b.at(place, turn):
            skin(b, length, h, h + 3.0, "plaster", 3)
            for x in (-2.2, 0, 2.2):
                opening(b, rng, x, h + 1.6, 1.1, 1.4, lit=.1)
    b.box((0, 0, h + .02), (w, l, .05), "wood_white")
    flat_roof(b, rng, w, l, h + 3.0, "stone_dark", "paint_teal", "plaster", 1)


REFUGE = (18.0, 13.0, 4.4)


def refuge(b, rng):
    """The sports hall of San Martín. On the radio they said that it was safe."""
    w, l, h = REFUGE
    doors = [("front", 0, 3.0, 2.7), ("right", 3.6, 2.0, 2.3)]
    windows = [("front", -5.6, 3.3, 4.4, .9, "dark"), ("front", 5.6, 3.3, 4.4, .9, "lit"), ("left", 0, 3.3, 6.0, .9, "broken"), ("back", -4.0, 3.3, 5.0, .9, "dark"), ("back", 4.0, 3.3, 5.0, .9, "dark")]
    room(b, rng, w, l, h, "brick", "wood_white", ("wood_light", "wood_light", "wood_mid"), doors, windows, "metal_mid", None, course=1.1)
    with b.at((0, -l / 2 - .3, 3.6)):           # The banner, hung in a hurry.
        b.box((0, 0, 0), (6.4, .05, 1.1), "paper", (3, 1.5, 0))
        for i in range(7):
            b.box((-2.4 + i * .8, -.05, .16), (.5, .02, .44), "paint")
        for i in range(9):
            b.box((-2.4 + i * .6, -.06, -.3), (.36, .02, .16), "rubber")
    for s in (-1, 1):
        sacks(b, rng, s * 3.4, -l / 2 - 1.8, s * -12, 4, 3.2)
    with b.at((3.0, -l / 2 - 3.2, 0), 30):       # A barrier on the floor, and that says enough.
        b.box((0, 0, .1), (2.4, .06, .14), "paint_yellow")
        b.box((0, .3, .12), (2.4, .06, .14), "wood_white")
    # Inside: rows of camp beds, a stage, the canteen and lockers.
    for i, (x, y, sheet) in enumerate(((-7.6, 3.6, "bandage"), (-5.6, 3.8, "rag_teal"), (-3.6, 3.5, "bandage"), (-7.5, .2, "rag_grey"), (-5.5, 0, "bandage"), (-3.4, .4, "canvas"), (-7.6, -3.4, "bandage"), (-5.4, -3.2, "rag_red"))):
        if i in (2, 5):
            with b.at((x, y, .5), 24 * (1 if i == 2 else -1), (0, 82)):        # Overturned.
                b.box((0, 0, 0), (.86, 1.9, .1), "canvas")
                for sy in (-.7, .7):
                    b.box((0, sy, -.2), (.8, .06, .3), "metal_mid")
            b.solid((x, y, .4), (.8, 1.8, .9))
        else:
            cot(b, x, y, (i * 7) % 11 - 5, sheet)
    b.box((5.4, 4.7, .4), (6.0, 3.0, .8), "wood_mid")
    b.solid((5.4, 4.7, .4), (6.0, 3.0, .8))
    for x in (2.7, 8.1):
        b.box((x, 4.9, 2.4), (.7, .2, 3.4), "rag_red")
    b.box((5.4, 6.0, 2.6), (4.6, .06, 2.2), "paper", (0, 2, 0))
    for i in range(4):
        b.box((4.0 + i * .9, 5.96, 2.4 + i * .16), (.6, .02, .9 - i * .14), ("paint", "gold_mid", "leaf_light", "paint_teal")[i])
    table(b, 6.6, -2.6, 90, 3.0, .9, "metal_light")
    table(b, 4.6, -4.6, 0, 2.2, .9, "metal_light", False)
    for i in range(3):
        crate(b, 8.2, -.6 + i * .8, 0, .66, i * 20)
    crate(b, 8.2, -.2, .66, .5, 34)
    b.solid((8.2, .2, .5), (.8, 2.5, 1.0))
    locker(b, 1.2, 6.1, 0, 4, "paint_teal", 2)
    with b.at((-8.6, -.0, 0), 90):              # The hoop of the matches.
        b.box((0, .1, 3.2), (1.8, .06, 1.1), "wood_white")
        b.box((0, .06, 3.0), (.6, .02, .46), "paint")
        b.loft([((0, -.3, 2.86), .24, .24, None), ((0, -.3, 2.89), .24, .24, None)], "paint", 12, caps=False)
    for x, y, on in ((-5, -2, False), (-5, 3, True), (4, -2, True), (5, 3, False)):
        tube_light(b, x, y, h - .12, 0, on)
    rubbish(b, rng, ((-1, -3), (1.2, .4), (-2, 2.4), (3, 2), (0, -5), (6, .6), (-6, -5)), ("paper", "rag_grey", "bandage", "label"))
    b.mark("search", (1.2, 5.1, 0))
    b.mark("person_refuge", (4.3, 2.4, 0), 0)
    around_the_house(b, rng, w, l, doors, .4, 2.4)


def refuge_roof(b, rng):
    w, l, h = REFUGE
    pitched_roof(b, rng, w, l, h, 2.6, ("tin", "tin", "tin_rust"), "brick", True, .5, 7)
    b.box((0, 0, h + 2.9), (1.2, 1.0, .9), "metal_mid")


HOSPITAL = (17.0, 12.0, 3.3)


def hospital(b, rng):
    """Reception, wards and, behind everything, the store of medicines."""
    w, l, h = HOSPITAL
    doors = [("front", 0, 3.0, 2.6), ("left", 3.4, 2.0, 2.3)]
    windows = [("front", -5.0, 1.7, 4.6, 1.4, "lit"), ("front", 5.0, 1.7, 4.6, 1.4, "dark"), ("right", -2.4, 1.7, 2.4, 1.3, "dark"), ("right", 2.6, 1.7, 2.4, 1.3, "lit"), ("back", -4.6, 1.8, 3.0, 1.1, "dark"), ("back", 4.6, 1.8, 3.0, 1.1, "broken")]
    room(b, rng, w, l, h, ("wood_white", "concrete"), "wood_white", ("stone_light", "metal_light"), doors, windows, "metal_mid", None, planked=False)
    b.box((0, -l / 2 - 1.5, 3.0), (6.4, 3.0, .24), "metal_light")
    b.solid((0, -l / 2 - 1.5, 3.0), (6.4, 3.0, .3))
    b.box((0, -l / 2 - 3.02, 3.0), (6.4, .06, .34), "paint")
    for x in (-2.9, 2.9):
        b.box((x, -l / 2 - 2.7, 1.45), (.24, .24, 2.9), "metal_mid")
        b.solid((x, -l / 2 - 2.7, 1.4), (.3, .3, 2.8))
    b.lamp((0, -l / 2 - 1.6, 2.4), "cold", 9, 2.2)

    def partition(x, y, length, turn, tile="paint_teal"):
        with b.at((x, y, 0), turn):
            count = max(1, round(length / 1.6))
            for i in range(count):
                at = -length / 2 + length * (i + .5) / count
                b.box((at, 0, .55), (length / count, .14, 1.1), tile)
                b.box((at, 0, 1.8), (length / count, .12, 1.4), "wood_white")
            b.solid((0, 0, h / 2), (length, .2, h))

    partition(-3.0, 3.6, 4.6, 90)
    partition(-3.0, -2.9, 2.2, 90)
    partition(3.0, 3.6, 4.6, 90)
    partition(3.0, -2.9, 2.2, 90)
    partition(-6.4, .6, 4.0, 0)
    partition(6.4, .6, 4.0, 0)
    counter(b, 0, .9, 0, 2.5, "wood_white", "paint_teal")
    for x in (-7.4, -5.6):
        for y, turn in ((4.6, 0), (-4.4, 180)):
            cot(b, x, y, turn, "bandage" if x < -6 else "paper", x < -6)
    for y in (4.6, 2.4):
        cot(b, 7.4, y, -90, "paper", y > 4)
    for x, y in ((6.0, -4.6), (4.3, -4.6)):
        shelf(b, rng, x, y, 180, 1.6, 1.9, "wood_white", .8, goods=("paper", "label", "petal_red", "paint_teal", "bandage"))
    shelf(b, rng, 4.4, 5.6, 0, 2.2, 1.9, "wood_white", .8, goods=("paper", "label", "petal_red", "paint_teal", "bandage"))
    locker(b, 0, 5.6, 0, 5, "wood_white", 1)
    with b.at((-1.6, -3.4, 0), 40):             # A wheelchair alone in the hall.
        for s in (-1, 1):
            b.loft([((s * .3, .1, .32), .32, .32, None), ((s * .34, .1, .32), .32, .32, None)], "rubber", 14, cap_tile="metal_mid")
            b.tube((s * .28, -.34, .1), (s * .32, -.34, .1), .1, .1, "rubber", 9)
        b.box((0, 0, .5), (.52, .5, .06), "denim_dark")
        b.box((0, .26, .82), (.52, .05, .6), "denim_dark", (-8, 0, 0))
        b.solid((0, 0, .4), (.7, .8, .9))
    for x, y, on in ((0, -3, True), (-6, 3.4, False), (6, 3.4, True), (-6, -3, True), (6, -3, False), (0, 3.6, False)):
        tube_light(b, x, y, h - .1, 90, on)
    rubbish(b, rng, ((1, -1.4), (-1, 2.4), (-5, -1), (5, 1.8), (1.6, -4.4), (-6.4, 2)), ("paper", "bandage", "rag_teal"))
    b.mark("search", (4.4, 4.6, 0))
    b.mark("item_medicine", (5.2, -3.6, 0), 180)
    b.mark("person_hospital", (0, 2.6, 0), 0)
    around_the_house(b, rng, w, l, doors, .34, 2.6)


def hospital_roof(b, rng):
    w, l, h = HOSPITAL
    b.box((0, 0, h + .02), (w, l, .06), "wood_white")
    top = h + 9.0
    for name, (place, turn, length) in sides(w, l).items():
        with b.at(place, turn):
            skin(b, length, h, top, "wood_white", 3)
            for f in range(3):
                b.box((0, -.05, h + .1 + f * 3), (length + .1, .14, .2), "paint_teal")
                count = int((length - 1) / 2.5)
                for i in range(count):
                    opening(b, rng, (i - (count - 1) / 2) * 2.5, h + 1.7 + f * 3, 1.5, 1.4, lit=.14, sill=None)
            if name == "front":
                b.box((0, -.2, top - .6), (3.0, .2, 3.0), "wood_white")
                for t in (0, 90):
                    b.box((0, -.34, top - .6), (2.0, .1, .62), "spore", (0, t, 0))
                b.lamp((0, -2.2, top - .6), "spirit", 14, 2.6)
    flat_roof(b, rng, w, l, top, "stone_dark", "metal_light", "wood_white", 3)
    b.tube((4.6, 1.6, top + .2), (4.6, 1.6, top + .24), 2.6, 2.6, "concrete", 20)
    b.box((4.6, 1.6, top + .26), (.4, 2.4, .02), "paint_yellow")


# ---- Open places ----------------------------------------------------------------------------------
def coach(b, rng, tile="paint_teal"):
    """The bus that can still leave. It looks at -Y."""
    b.box((0, 0, 1.15), (2.5, 9.0, 1.1), tile)
    b.box((0, 0, 1.72), (2.54, 9.04, .1), "paint_yellow")
    b.box((0, 0, .6), (2.44, 8.9, .14), "metal_dark")
    b.box((0, 0, 3.0), (2.46, 8.9, .3), "wood_white")
    b.box((0, .6, 3.24), (1.6, 3.2, .24), "metal_mid")
    for s in (-1, 1):
        for i in range(8):
            b.box((s * 1.2, -4.4 + i * 1.257, 2.3), (.08, .14, 1.2), "wood_white")
            if i < 7 and not (s < 0 and i == 0):
                b.box((s * 1.18, -3.78 + i * 1.257, 2.3), (.04, 1.1, 1.06), "window" if i in (3, 4) else "glass")
    for y in (-4.5, 4.5):
        b.box((0, y, 2.26), (2.3, .06, 1.2), "glass")
    b.box((-1.27, -3.78, 1.65), (.05, .9, 2.0), "rubber")           # The door, open.
    b.box((-1.5, -4.2, 1.65), (.5, .05, 2.0), "glass")
    b.box((0, -4.54, 2.98), (1.5, .06, .3), "lantern")
    b.box((0, -4.56, .75), (2.5, .16, .3), "metal_dark")
    for x in (-.9, .9):
        b.tube((x, -4.5, 1.05), (x, -4.58, 1.05), .16, .16, "metal_light", 10, cap_tile="lantern")
        for y in (-2.9, 2.7):
            b.tube((x * 1.24 - .15, y, .5), (x * 1.24 + .15, y, .5), .5, .5, "rubber", 14, cap_tile="metal_mid")
    b.solid((0, 0, 1.6), (2.7, 9.2, 3.2))


def station(b, rng):
    """Platforms under a long roof, and one bus that only lacks a battery and fuel."""
    for i in range(7):
        b.box((-6 + i * 2, 2.4, .06), (1.98, 4.4, .14), ("concrete", "stone_light")[i % 2])
    for x in (-6.2, -2.1, 2.1, 6.2):
        b.box((x, 2.0, 1.8), (.26, .26, 3.6), "metal_mid")
        b.solid((x, 2.0, 1.8), (.3, .3, 3.6))
        b.box((x, 1.0, 3.4), (.16, 3.0, .16), "metal_mid", (12, 0, 0))
    b.box((0, 1.2, 3.72), (14.0, 5.0, .14), "tin", (6, 0, 0))
    b.solid((0, 1.2, 3.72), (14.0, 5.0, .5))         # Under it, the camera stays under it.
    b.box((0, -1.32, 3.6), (14.0, .1, .5), "paint_yellow")
    for i in range(14):
        b.box((-4.2 + i * .64, -1.39, 3.6), (.4, .03, .28), "rubber")
    with b.at((-4.6, 3.6, 0)):              # Tickets.
        b.box((0, 0, .6), (3.0, 1.6, 1.2), "paint_teal")
        b.box((0, 0, 1.9), (3.0, 1.6, 1.4), "glass")
        b.box((0, 0, 2.7), (3.3, 1.9, .2), "metal_mid")
        b.box((0, -.86, 1.24), (2.6, .3, .06), "metal_light")
        b.solid((0, 0, 1.4), (3.1, 1.7, 2.8))
        b.lamp((0, -1.3, 1.9), "warm", 6, 1.6)
    for x in (.4, 3.4):
        with b.at((x, 3.4, .1)):
            for k in range(3):
                b.box((0, -.16 + k * .16, .46), (2.0, .13, .05), "wood_mid")
            b.box((0, .28, .78), (2.0, .05, .4), "wood_mid", (-10, 0, 0))
            for s in (-.8, .8):
                b.box((s, 0, .22), (.08, .44, .44), "metal_dark")
            b.solid((0, 0, .4), (2.1, .7, .8))
    with b.at((5.9, 3.7, 0)):
        b.box((0, 0, 1.2), (1.3, .2, 2.2), "metal_dark")
        b.box((0, -.12, 1.4), (1.1, .03, 1.5), "paper")
        for i in range(6):
            b.box((0, -.15, 1.96 - i * .22), (.9, .02, .05), "rubber")
        b.solid((0, 0, 1.2), (1.4, .3, 2.4))
    with b.at((.6, -4.0, 0), 90):
        coach(b, rng)
    rubbish(b, rng, ((-2, 1), (2, 2), (5, .8), (-5, -1)))
    weeds(b, rng, [(-6.8, .4), (6.9, 1.0), (-3, 5), (2, 5.1), (6.6, 4.4)], .4)
    b.mark("search", (-4.6, 2.0, 0))
    b.mark("use_bus", (-3.6, -2.2, 0), 180)
    b.mark("person_station", (-1.4, .4, 0), 0)


def fountain(b, rng):
    """The square: dry since they left, with a founder who lost an arm."""
    count = 16
    for i in range(count):
        a = math.tau * i / count
        b.box((math.cos(a) * 3.0, math.sin(a) * 3.0, .28), (.44, 1.24, .56), "stone_light", (0, 0, math.degrees(a)))
        b.box((math.cos(a) * 3.0, math.sin(a) * 3.0, .6), (.6, 1.26, .1), "stone_mid", (0, 0, math.degrees(a)))
    b.tube((0, 0, 0), (0, 0, .12), 2.8, 2.8, "stone_dark", 20)
    b.loft([((0, 0, .1), .9, .9, None), ((0, 0, .9), .7, .7, None), ((0, 0, 1.1), 1.0, 1.0, None), ((0, 0, 1.3), 1.0, 1.0, None)], "stone_mid", 8)
    with b.at((0, 0, 1.3)):
        for s in (-.13, .13):
            b.tube((s, 0, 0), (s * .9, 0, .86), .12, .13, "rust", 8)
        b.tube((0, 0, .82), (0, 0, 1.5), .22, .28, "rust", 9)
        b.tube((0, 0, 1.5), (0, 0, 1.62), .1, .08, "rust", 7)
        b.blob((0, 0, 1.78), (.16, .18, .2), "rust", rng, .03, 1)
        b.tube((.28, 0, 1.42), (.62, -.3, 1.72), .08, .06, "rust", 7)
        b.box((0, .14, .8), (.7, .1, 1.3), "tin_rust", (8, 0, 0))
        b.tube((-.28, 0, 1.42), (-.42, 0, 1.3), .08, .09, "rust", 7)
    for i in range(7):
        a = math.tau * i / 7 + .3
        b.box((math.cos(a) * 1.9, math.sin(a) * 1.9, .15), (.3, .22, .03), ("gold_dark", "red_mid", "paper")[i % 3], (0, 0, i * 50))
    b.solid((0, 0, .4), (5.4, 5.4, .8))
    b.solid((0, 0, .4), (5.4, 5.4, .8), 45)
    b.solid((0, 0, 1.6), (1.6, 1.6, 3.2))
    for i in range(6):
        a = math.tau * i / 6
        b.box((math.cos(a) * 3.9, math.sin(a) * 3.9, .06), (.16, .16, .1), "petal_yellow" if i % 2 else "petal_red")
    b.mark("search", (0, -4.0, 0))


# ---- In the street --------------------------------------------------------------------------------
def swings(b, rng):
    for x in (-1.9, 1.9):
        for s in (-1, 1):
            b.tube((x, s * .8, 0), (x, 0, 2.4), .05, .05, "paint", 7)
        b.solid((x, 0, 1.0), (.2, 1.6, 2))
    b.tube((-2.0, 0, 2.4), (2.0, 0, 2.4), .05, .05, "paint_yellow", 7)
    for x, lean in ((-.8, 0), (.8, 12)):
        with b.at((x, 0, 2.4), 0, (lean, 0)):
            for s in (-.22, .22):
                b.tube((s, 0, 0), (s, 0, -1.85), .012, .012, "metal_mid", 4)
            b.box((0, 0, -1.87), (.54, .24, .04), "rubber")


def slide(b, rng):
    for x in (-.4, .4):
        for y in (.9, 1.7):
            b.box((x, y, .85 if y < 1 else 1.1), (.07, .07, 1.7 if y < 1 else 2.2), "paint_teal")
        b.box((x, -.6, .95), (.05, 3.3, .22), "paint_yellow", (-29, 0, 0))
    b.box((0, -.6, .9), (.74, 3.3, .04), "metal_light", (-29, 0, 0))
    b.box((0, 1.3, 1.7), (.9, .9, .06), "wood_mid")
    for i in range(5):
        b.box((0, 1.82 + i * .02, .3 + i * .32), (.7, .06, .06), "metal_mid")
    b.solid((0, 0, .8), (1.0, 3.6, 1.6))


def bench(b, rng):
    for k in range(4):
        b.box((0, -.2 + k * .14, .46), (1.9, .12, .05), "wood_mid", ends="wood_end")
    for k in range(3):
        b.box((0, .3 + k * .03, .62 + k * .16), (1.9, .05, .13), "wood_mid", (-10, 0, 0), ends="wood_end")
    for x in (-.75, .75):
        b.box((x, 0, .22), (.08, .5, .44), "metal_dark")
        b.box((x, .34, .7), (.07, .07, .7), "metal_dark", (-10, 0, 0))
    b.solid((0, .05, .4), (1.95, .7, .9))


def kiosk(b, rng):
    """Newspapers of the last day."""
    b.box((0, .2, .55), (2.3, 1.7, 1.1), "paint")
    b.box((0, .9, 1.7), (2.3, .1, 1.2), "wood_dark")
    for x in (-1.1, 1.1):
        b.box((x, .2, 1.7), (.1, 1.6, 1.2), "paint")
    b.box((0, .1, 2.42), (2.8, 2.4, .16), "paint_yellow")
    b.box((0, -1.1, 2.3), (2.8, .5, .06), "paper", (-26, 0, 0))
    for i in range(5):
        b.box((-.8 + i * .4, -.55, 1.14), (.34, .5, .05), ("paper", "label", "paper", "paint_teal", "paper")[i], (0, 0, rng.uniform(-8, 8)))
        b.box((-.8 + i * .4, .82, 1.8), (.32, .03, .5), ("label", "paper", "gold_mid", "paper", "label")[i])
    b.lamp((0, -.6, 1.9), "warm", 5, 1.4)
    b.solid((0, .2, 1.2), (2.4, 1.8, 2.4))
    rubbish(b, rng, ((0, -1.4), (1.4, -1)), ("paper",))


def barricade(b, rng):
    """Furniture, tyres and wire across the street. It leaves the pavements free."""
    for i in range(9):
        x = -3.6 + i * .9
        b.box((x, rng.uniform(-.2, .3), rng.uniform(.4, .6)), (rng.uniform(.8, 1.3), rng.uniform(.5, .9), rng.uniform(.7, 1.1)), ("wood_mid", "wood_grey", "metal_mid", "wood_red", "wood_blue")[i % 5], (rng.uniform(-14, 14), rng.uniform(-18, 18), rng.uniform(-30, 30)))
    for i in range(6):
        b.box((-3.2 + i * 1.25, -.5, .9), (.09, 2.2, .14), "wood_light", (38, 0, rng.uniform(-14, 14)), ends="wood_end")
    for x, z in ((-2.4, .2), (-1.8, .2), (-2.1, .42), (2.6, .2), (3.1, .2)):
        b.tube((x, -.9, z - .1), (x, -.9, z + .1), .33, .33, "rubber", 12, cap_tile="metal_dark")
    with b.at((.8, .5, .7), 12, (0, 24)):
        b.box((0, 0, 0), (1.9, .8, .4), "rag_teal")
        b.box((0, .34, .34), (1.9, .2, .5), "rag_teal")
    b.box((0, -.72, 1.25), (2.2, .05, .7), "paint_yellow", (0, 5, 0))
    b.box((0, -.76, 1.25), (1.6, .03, .14), "rubber", (0, 5, 0))
    for i in range(12):
        a = i * .9
        b.tube((-4 + i * .68, math.sin(a) * .2, 1.35 + math.cos(a) * .24), (-3.32 + i * .68, math.sin(a + .9) * .2, 1.35 + math.cos(a + .9) * .24), .014, .014, "metal_light", 4)
    b.solid((0, 0, .7), (8.2, 1.4, 1.6))


def dumpster(b, rng):
    b.loft([((0, 0, .2), 1.2, .7, None), ((0, 0, 1.2), 1.36, .86, None)], "wood_green", 4, twist=0)
    b.box((0, .1, 1.26), (1.9, 1.2, .08), "rubber", (8, 0, 0))
    b.box((0, -.64, .9), (1.8, .06, .1), "metal_dark")
    for x, y in ((-1.3, -.7), (1.2, -.8), (1.5, .1)):
        b.blob((x, y, .26), (.34, .3, .3), ["rubber", "metal_dark"], rng, .16, 1, floor=0)
    b.solid((0, 0, .65), (2.0, 1.4, 1.3))


def hydrant(b, rng):
    b.tube((0, 0, 0), (0, 0, .1), .2, .2, "paint", 10)
    b.tube((0, 0, .1), (0, 0, .62), .13, .13, "paint", 10)
    b.tube((0, 0, .62), (0, 0, .78), .17, .05, "paint_yellow", 10)
    b.tube((-.22, 0, .46), (.22, 0, .46), .06, .06, "paint_yellow", 8)
    b.tube((0, -.2, .42), (0, 0, .42), .08, .08, "metal_mid", 8)
    b.solid((0, 0, .4), (.4, .4, .8))


def taxi(b, rng):
    wreck(b, rng)
    for x in (-.88, .88):
        b.box((x, .3, .56), (.04, 1.8, .42), "paint_yellow")
        for i in range(6):
            b.box((x * 1.03, -.45 + i * .3, .66), (.02, .15, .1), "rubber" if i % 2 else "wood_white")
    b.box((0, -1.42, .88), (1.6, 1.12, .06), "paint_yellow", (6, 0, 0))
    b.box((0, .3, 1.48), (1.42, 1.5, .06), "paint_yellow")
    b.box((0, .1, 1.62), (.6, .24, .2), "lantern")


def van(b, rng):
    """Delivery van with its back doors open."""
    b.box((0, .5, 1.3), (1.9, 3.4, 1.7), "wood_white")
    b.box((0, -1.6, .85), (1.86, 1.2, .8), "wood_white")
    b.box((0, -1.28, 1.6), (1.76, .1, .8), "glass", (-30, 0, 0))
    b.box((0, -1.05, 2.08), (1.8, .6, .1), "wood_white")
    b.box((0, .3, .42), (1.84, 4.6, .16), "metal_dark")
    for s in (-1, 1):
        b.box((s * .96, .7, 1.4), (.02, 1.9, .7), "paint_teal")
        b.box((s * .97, .7, 1.4), (.02, 1.2, .16), "paper")
        b.box((s * .95, -1.0, 1.55), (.03, .6, .5), "glass")
        b.tube((s * .7, -2.2, .85), (s * .7, -2.26, .85), .13, .13, "metal_light", 9, cap_tile="glass")
        b.box((s * 1.3, 2.5, 1.3), (.8, .06, 1.6), "wood_white", (0, 0, s * 40))
        for y in (-1.4, 1.5):
            b.tube((s * .84 - .12, y, .36), (s * .84 + .12, y, .36 if s > 0 or y < 0 else .3), .36, .36 if s > 0 or y < 0 else .3, "rubber", 12, cap_tile="metal_dark")
    b.box((0, 2.21, 1.3), (1.7, .02, 1.5), "rubber")
    crate(b, .3, 2.7, 0, .55, 20)
    crate(b, -.5, 2.9, 0, .45, 60)


def crash(b, rng):
    with b.at((-.7, 0, 0), 14):
        wreck(b, rng)
        b.solid((0, 0, .8), (1.9, 4.2, 1.6))
    with b.at((1.3, -2.6, .1), 84, (0, -5)):
        taxi(b, rng)
        b.solid((0, 0, .8), (1.9, 4.2, 1.6))
    rubbish(b, rng, ((1.6, .6), (-1.6, -2.8)), ("glass", "metal_mid", "rubber"))


def phone(b, rng):
    for x in (-.46, .46):
        for y in (-.46, .46):
            b.box((x, y, 1.15), (.08, .08, 2.3), "paint")
    b.box((0, 0, 2.36), (1.1, 1.1, .2), "paint")
    b.box((0, 0, .05), (1.0, 1.0, .1), "concrete")
    b.box((.46, 0, 1.25), (.03, .84, 1.8), "glass")
    b.box((0, .46, 1.25), (.84, .03, 1.8), "glass")
    b.box((0, .36, 1.35), (.36, .16, .5), "metal_dark")
    b.tube((-.1, .24, 1.3), (-.1, .1, .6), .015, .015, "rubber", 4)
    b.box((-.1, .08, .56), (.06, .08, .22), "rubber")
    b.lamp((0, -.3, 2.0), "cold", 4, 1.1)
    b.solid((0, 0, 1.2), (1.05, 1.05, 2.4))


def street_lamp(b, rng):
    b.tube((0, 0, 0), (0, 0, .5), .12, .1, "metal_dark", 8)
    b.tube((0, 0, .5), (0, 0, 5.2), .07, .055, "metal_dark", 7)
    b.tube((0, 0, 5.2), (0, -1.5, 5.6), .05, .04, "metal_dark", 6)
    b.box((0, -1.7, 5.58), (.3, .8, .12), "metal_mid")
    b.box((0, -1.7, 5.5), (.22, .66, .05), "lantern")
    b.lamp((0, -1.7, 4.6), "warm", 11, 2.4)
    b.solid((0, 0, 1.5), (.26, .26, 3))


def signal(b, rng):
    b.tube((0, 0, 0), (0, 0, 4.6), .08, .06, "metal_dark", 7)
    b.tube((0, 0, 4.5), (-2.4, -.0, 4.7), .05, .04, "metal_dark", 6)
    for x, z in ((-2.3, 4.2), (0, 3.0)):
        b.box((x, -.12, z), (.3, .24, .9), "rubber")
        for i, tile in enumerate(("paint_burnt", "ember", "pine_dark")):
            b.tube((x, -.24, z + .28 - i * .28), (x, -.29, z + .28 - i * .28), .1, .1, tile, 9)
    b.solid((0, 0, 1.5), (.26, .26, 3))


def containers(b, rng):
    """The army closed every street with these. Fourteen metres of wall."""
    for x, z, tile, wide in ((-3.6, 1.3, "wood_blue", 6.6), (3.5, 1.3, "wood_red", 6.6), (-.4, 3.9, "wood_green", 6.8)):
        b.box((x, 0, z), (wide, 2.4, 2.56), tile)
        for i in range(12):
            b.box((x - wide / 2 + (i + .5) * wide / 12, -1.22, z), (.18, .06, 2.4), tile)
        for s in (-1, 1):
            b.box((x, s * 1.2, z + 1.24), (wide + .06, .1, .12), "metal_dark")
            b.box((x, s * 1.2, z - 1.24), (wide + .06, .1, .12), "metal_dark")
    b.box((0, -1.4, 1.7), (3.2, .06, 1.4), "paint_yellow", (0, 3, 0))
    for z, w in ((2.0, 2.4), (1.65, 1.9), (1.3, 2.2)):
        b.box((0, -1.45, z), (w, .03, .16), "rubber", (0, 3, 0))
    b.solid((0, 0, 2.6), (14, 2.6, 5.4))
    b.lamp((0, -2.6, 2.6), "ember", 8, 1.6)


def ground_paint(shape):
    """Flat faces just over the asphalt."""
    def make(b, rng):
        def patch(x, y, wide, long):
            b.face([b.vert((x - wide / 2, y - long / 2, .02)), b.vert((x + wide / 2, y - long / 2, .02)), b.vert((x + wide / 2, y + long / 2, .02)), b.vert((x - wide / 2, y + long / 2, .02))], "wood_white")
        if shape == "line":
            patch(0, 0, .16, 2.0)
        else:
            for i in range(8):
                patch(-3.85 + i * 1.1, rng.uniform(-.05, .05), .56, 2.3)
    return make


def kerb(b, rng):
    b.box((0, 0, .04), (.22, 1.98, .12), "stone_light")


PLACES = {
    "Place_Home": home, "Place_Home_Roof": home_roof, "Place_Garage": garage, "Place_Garage_Roof": garage_roof, "Place_Market": market, "Place_Market_Roof": market_roof,
    "Place_Pharmacy": pharmacy, "Place_Pharmacy_Roof": pharmacy_roof, "Place_Refuge": refuge, "Place_Refuge_Roof": refuge_roof, "Place_Hospital": hospital, "Place_Hospital_Roof": hospital_roof,
    "Place_Station": station, "Place_Fountain": fountain,
    "City_Flats_A": flats_a, "City_Flats_B": flats_b, "City_Flats_C": flats_c, "City_Office": office, "City_Far_A": far(15, 24, 0), "City_Far_B": far(13, 34, 1), "City_Far_C": far(16, 18, 2),
    "City_Swings": swings, "City_Slide": slide, "City_Bench": bench, "City_Kiosk": kiosk, "City_Barricade": barricade, "City_Dumpster": dumpster, "City_Hydrant": hydrant, "City_Crash": crash,
    "City_Phone": phone, "City_Lamp": street_lamp, "City_Signal": signal, "City_Containers": containers, "City_Crossing": ground_paint("crossing"), "City_Line": ground_paint("line"), "City_Kerb": kerb,
    "Wreck_Taxi": taxi, "Wreck_Van": van,
}
