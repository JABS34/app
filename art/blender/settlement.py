"""
What there is in the outer ring of the country: the road block where the city ends, the sawmill, the quarry, the field laboratory
and the aerial, and Valle Claro, the community that still holds. The front of everything looks at -Y.
"""
import math

from mathutils import Vector

from rooms import (around_the_house, bed, bench_of_tools, bulb, chair, cot, counter, desk_radio, drum, flat_roof, generator, locker, pitched_roof, pump, room, rubbish, rug,
                   sacks, shelf, stove, table, tube_light)
from structures import barrel, chimney, crate, fence, ivy, lantern, post, roof, steps, tent, weeds, woodpile


# ---- The road block -------------------------------------------------------------------------------
def checkpoint(b, rng):
    """Where the soldiers stopped everybody who came out of the city. Nobody stops anybody now."""
    for i in range(7):      # The road that comes from the city and dies here.
        b.box((rng.uniform(-.1, .1), 5.6 - i * 1.5, .015), (6.4 + rng.uniform(-.5, .4), 1.46, .05), "stone_dark", (0, 0, rng.uniform(-1.5, 1.5)))
        if i % 2:
            b.box((0, 5.6 - i * 1.5, .045), (.16, 1.0, .02), "paint_yellow")
    # The booth.
    with b.at((-4.4, .6, 0), 90):
        for x in (-1.05, 1.05):
            for y in (-.95, .95):
                post(b, x, y, 0, 2.4, .12, "metal_dark")
        for y in (-.95, .95):
            b.box((0, y, .55), (2.0, .08, 1.1), "tin")
            b.box((0, y, 1.6), (2.0, .03, .9), "glass")
        b.box((1.05, 0, .55), (.08, 1.8, 1.1), "tin")
        b.box((1.05, 0, 1.6), (.03, 1.8, .9), "glass")
        b.box((0, 0, 2.46), (2.7, 2.5, .14), "metal_mid")
        b.box((0, -1.28, 2.3), (2.6, .05, .3), "paint_yellow")
        b.box((.7, 0, .78), (.5, 1.5, .06), "wood_mid")
        chair(b, -.1, .2, 90)
        b.solid((0, .95, 1.1), (2.2, .16, 2.2))
        b.solid((0, -.95, 1.1), (2.2, .16, 2.2))
        b.solid((1.05, 0, 1.1), (.16, 2.0, 2.2))
        b.lamp((0, 0, 2.0), "cold", 6, 1.6)
    # Barriers: one up, one broken.
    for side, turn in ((-1, -62), (1, 7)):
        with b.at((side * 3.5, .4, 0)):
            b.box((0, 0, .5), (.34, .34, 1.0), "paint_yellow")
            b.box((side * .34, 0, .92), (.4, .3, .3), "metal_dark")
            for i in range(6):
                a = math.radians(turn if side < 0 else 180 + turn)
                b.box((math.cos(a) * (.4 + i * .5), 0, .95 - math.sin(a) * (.4 + i * .5) * (1 if side < 0 else -1)), (.5, .07, .12), "paint" if i % 2 else "wood_white", (0, turn, 0))
            b.solid((0, 0, .5), (.5, .5, 1.0))
    for x, y, turn in ((-1.9, -2.6, 14), (1.7, -3.2, -20), (5.0, -.9, 78), (4.9, 1.5, 96)):
        with b.at((x, y, 0), turn):         # Concrete blocks of the road.
            b.box((0, 0, .18), (1.9, .62, .36), "concrete")
            b.box((0, 0, .6), (1.9, .3, .5), "concrete", taper=.82)
            for i in range(3):
                b.box((-.6 + i * .6, -.32, .24), (.3, .02, .2), "paint" if i % 2 else "paint_yellow", (0, 24, 0))
            b.solid((0, 0, .43), (1.9, .62, .86))
    sacks(b, rng, 3.9, 3.6, 24, 4, 3.0)
    sacks(b, rng, -4.3, 3.9, -20, 4, 3.0)
    # The lorry that stayed.
    with b.at((5.1, -4.0, 0), 26):
        b.box((0, .4, .72), (2.0, 4.6, .2), "metal_dark")
        b.box((0, -1.5, 1.35), (2.0, 1.2, 1.1), "canvas_dark")
        b.box((0, -2.14, 1.66), (1.7, .06, .5), "glass")
        b.box((0, -2.3, .95), (1.9, .5, .5), "canvas_dark")
        for i in range(5):
            b.loft([((0, -.7 + i * .7, 1.0), .02, .02, None), ((0, -.7 + i * .7, 1.02), .02, .02, None)], "metal_dark", 4)
            for s in (-1, 1):
                b.box((s * 1.0, -.7 + i * .7, 1.45), (.06, .06, 1.3), "metal_dark")
            b.box((0, -.7 + i * .7, 2.12), (2.06, .06, .06), "metal_dark")
        b.box((0, .75, 2.18), (2.16, 2.0, .05), "canvas", (3, 2, 0))
        b.box((-1.05, .35, 1.7), (.04, 1.3, .9), "canvas", (0, 6, 0))
        for s in (-.92, .92):
            for y in (-1.5, 1.0, 1.95):
                b.tube((s - .14, y, .44), (s + .14, y, .44), .44, .44, "rubber", 12, cap_tile="metal_dark")
        crate(b, -.4, 1.6, .82, .6, 12)
        b.solid((0, .1, 1.1), (2.2, 5.2, 2.2))
    with b.at((-1.6, 3.4, 0), 8):       # What it said.
        for x in (-.9, .9):
            b.box((x, 0, .9), (.08, .08, 1.8), "metal_mid")
        b.box((0, -.05, 1.5), (2.2, .06, .9), "paint_yellow")
        for z, w in ((1.72, 1.7), (1.5, 1.3), (1.28, 1.6)):
            b.box((0, -.09, z), (w, .02, .09), "rubber")
        b.solid((0, 0, .9), (2.0, .2, 1.8))
    drum(b, -2.7, -1.3, "paint_yellow")
    drum(b, 2.6, -1.6, "rust", True)
    rubbish(b, rng, ((0, -1), (-1, 2), (2, 3)))
    weeds(b, rng, [(-3.6, -2.4), (3.6, -2.2), (-5.9, .8), (6.2, 1.8), (-3.4, 5.2), (3.7, 5.4)], .5)
    b.mark("search", (-3.0, -.3, 0))


# ---- The sawmill ----------------------------------------------------------------------------------
def sawmill(b, rng):
    """An open shed over a round saw, with its trunks waiting. Its front looks at the trail."""
    w, l, h = 9.6, 6.0, 3.5
    for x in (-w / 2, -w / 6, w / 6, w / 2):
        for y in (-l / 2, l / 2):
            post(b, x, y, 0, h, .26, "log_side")
            b.solid((x, y, 1.5), (.3, .3, 3))
    for y in (-l / 2, l / 2):
        b.box((0, y, h), (w + .8, .24, .26), "wood_dark", ends="wood_end")
    with b.at((0, 0, 0), 90):
        roof(b, rng, l, w, h + .1, 1.7, ("tin", "tin_rust", "tin"), .7, 6, .05)
    for i in range(16):         # The wall behind is only half there.
        if rng.random() < .8:
            b.box((-w / 2 + .3 + i * .6, l / 2 - .02, 1.1), (.52, .06, rng.uniform(1.6, 2.3)), ("wood_mid", "wood_grey", "wood_light")[i % 3], (0, rng.uniform(-2, 2), 0))
    b.solid((0, l / 2, 1.1), (w, .2, 2.2))
    with b.at((1.0, .3, 0)):        # The saw and its table.
        b.box((0, 0, .84), (1.3, 5.0, .12), "metal_mid")
        for y in (-2.2, -.7, .8, 2.2):
            for x in (-.5, .5):
                b.box((x, y, .4), (.14, .14, .8), "metal_dark")
            b.tube((-.6, y, .95), (.6, y, .95), .06, .06, "metal_light", 8)
        b.loft([((-.03, .3, 1.0), .72, .72, None), ((.03, .3, 1.0), .72, .72, None)], "metal_light", 22)
        for i in range(22):
            a = math.tau * i / 22
            b.box((0, .3 + math.cos(a) * .75, 1.0 + math.sin(a) * .75), (.04, .1, .08), "metal_light", (math.degrees(a), 0, 0))
        b.box((0, .3, 1.86), (.2, 1.0, .12), "paint")
        b.tube((0, -2.6, 1.2), (0, -.5, 1.2), .24, .24, "log_side", 10, cap_tile="wood_end")
        b.box((1.0, .4, .5), (.6, .9, 1.0), "paint_teal")
        b.tube((.7, .3, 1.0), (.1, .3, 1.0), .05, .05, "metal_dark", 7)
        b.solid((0, 0, .6), (1.4, 5.0, 1.2))
        b.solid((1.0, .4, .5), (.7, 1.0, 1.0))
    for k, (x, y, turn) in enumerate(((-2.9, .9, 0), (-3.1, -1.9, 4))):     # Planks already cut.
        with b.at((x, y, 0), turn):
            for r in range(4 - k):
                for i in range(5):
                    b.box((-.62 + i * .31, 0, .16 + r * .14), (.28, 2.4, .06), ("wood_light", "wood_mid", "wood_light")[(i + r) % 3], (0, 0, rng.uniform(-1, 1)))
                for s in (-.9, .9):
                    b.box((0, s, .09 + r * .14), (1.5, .08, .07), "wood_dark")
            b.solid((0, 0, .3), (1.6, 2.4, .7))
    with b.at((6.9, -.4, 0), 90):           # Trunks as they came.
        for r, count in enumerate((4, 3, 2)):
            for i in range(count):
                y = (i - (count - 1) / 2) * .66
                b.tube((-2.3 + rng.uniform(-.2, .2), y, .33 + r * .56), (2.3 + rng.uniform(-.2, .2), y, .33 + r * .56), .32, .29, ("bark_pine", "bark_dark")[(i + r) % 2], 10, cap_tile="wood_end")
        for x in (-1.7, 1.7):
            for s in (-1, 1):
                b.box((x, s * 1.42, .6), (.14, .14, 1.2), "wood_dark", (s * 8, 0, 0))
        b.solid((0, 0, .8), (4.8, 2.7, 1.6))
    for x, y, r in ((2.6, -2.1, .9), (.2, 2.1, .6)):        # Sawdust.
        b.blob((x, y, 0), (r, r * .9, r * .42), ["hay", "wood_light", "hay"], rng, .08, 1, floor=0)
    with b.at((-4.0, 1.9, 0)):
        for i in range(3):
            b.box((0, -.2 + i * .2, .8), (1.3, .19, .07), "wood_light", ends="wood_end")
        for x in (-.5, .5):
            b.box((x, 0, .4), (.1, .5, .8), "wood_dark")
        b.solid((0, 0, .45), (1.3, .7, .9))
    with b.at((-1.8, -2.75, 0)):        # The axe in its block.
        b.tube((0, 0, 0), (0, 0, .52), .34, .32, "bark_pine", 11, cap_tile="wood_end")
        b.tube((-.05, 0, .62), (.52, 0, 1.0), .022, .026, "wood_light", 6)
        b.box((.0, 0, .56), (.24, .05, .16), "metal_mid", (0, -35, 0))
        b.solid((0, 0, .3), (.6, .6, .6))
    for x in (-w / 2 + .1, w / 2 - .1):
        lantern(b, x, -l / 2 - .3, 2.75)
    with b.at((0, -l / 2 - .62, h + .55)):
        b.box((0, 0, 0), (3.4, .08, .7), "wood_light", (0, 1.5, 0))
        b.loft([((-.9, -.06, 0), .24, .24, None), ((-.9, -.09, 0), .24, .24, None)], "metal_mid", 16)
        for i in range(5):
            b.box((-.3 + i * .36, -.06, 0), (.22, .03, .3), "paint_burnt")
    weeds(b, rng, [(-5.2, -2.6), (-5.3, 1.2), (4.9, 3.3), (-2, 3.4), (2.4, 3.4), (8.4, 2.2), (5.4, -3.2)], .5)
    b.mark("search", (-4.0, .9, 0))
    b.mark("person_sawmill", (-.6, -1.9, 0), 0)
    b.mark("use_saw", (-.3, .4, 0), 90)


# ---- The quarry -----------------------------------------------------------------------------------
def quarry(b, rng):
    """A cut in the hill with its terraces, the crane and the wagon. There is stone for whoever has a pick."""
    for k, (y, high) in enumerate(((5.6, 3.8), (4.0, 2.2), (2.7, 1.0))):
        for i in range(7):
            x = -6 + i * 2 + rng.uniform(-.2, .2)
            tall = high * rng.uniform(.85, 1.1)
            b.box((x, y + rng.uniform(-.2, .2) + abs(x) * -.12, tall / 2 - .1), (2.1, 2.2, tall), ("stone_mid", "stone_light", "stone_dark")[(i + k) % 3], (rng.uniform(-3, 3), rng.uniform(-3, 3), rng.uniform(-8, 8)), .92)
    b.solid((0, 4.4, 1.6), (14, 3.4, 3.2))
    for x, y, r in ((-5.6, .9, 1.0), (5.9, 1.2, 1.2), (3.9, -.4, .6), (-4.2, -1.4, .55), (-6.4, -1.6, .8)):
        b.blob((x, y, r * .3), (r, r * .9, r * .75), ["stone_dark", "stone_mid", "stone_light"], rng, .16, 1, floor=-.1)
        b.solid((x, y, r * .5), (r * 1.6, r * 1.5, r))
    with b.at((2.4, .6, 0), 20):            # The crane.
        for s in (-1, 1):
            b.box((s * .55, 0, 2.3), (.18, .18, 4.7), "wood_dark", (0, -s * 9, 0))
        for z in (1.0, 2.3, 3.5):
            b.box((0, 0, z), (1.3 - z * .2, .12, .14), "wood_mid")
        b.box((0, -1.3, 4.5), (.2, 4.2, .22), "wood_dark", (12, 0, 0), ends="wood_end")
        b.tube((0, -3.1, 4.1), (0, -3.1, 1.5), .02, .02, "rope", 5)
        b.box((0, -3.1, 1.15), (.8, .6, .6), "stone_light", (0, 0, 14))
        for t in (0, 90):
            b.box((0, -3.1, 1.15), (.84, .07, .64), "rope", (0, 0, 14 + t))
        b.tube((-.34, .1, 1.2), (.34, .1, 1.2), .2, .2, "rope", 10, cap_tile="wood_end")
        b.solid((0, 0, 1.5), (1.4, .5, 3))
    for i in range(8):          # Rails and the wagon.
        b.box((-2.2 + rng.uniform(-.04, .04), 2.0 - i * .8, .04), (1.5, .2, .1), "wood_dark", (0, 0, rng.uniform(-4, 4)))
    for x in (-2.7, -1.7):
        b.box((x, -.8, .14), (.07, 6.4, .1), "rust")
    with b.at((-2.2, -.9, .14)):
        for sx in (-1, 1):
            for sy in (-.42, .42):
                b.tube((sx * .44, sy, .2), (sx * .56, sy, .2), .2, .2, "metal_dark", 10)
        b.loft([((0, 0, .3), .62, .72, None), ((0, 0, 1.0), .86, .98, None)], "rust", 4)
        for i in range(9):
            b.blob((rng.uniform(-.4, .4), rng.uniform(-.5, .5), 1.0 + rng.uniform(0, .16)), rng.uniform(.16, .26), ["stone_dark", "stone_mid", "stone_light"], rng, .14, 0)
        b.solid((0, 0, .6), (1.3, 1.6, 1.2))
    with b.at((5.2, -3.4, 0), -24):         # Shelter of the workers.
        for x in (-1.2, 1.2):
            post(b, x, -.8, 0, 2.3, .12)
            post(b, x, .8, 0, 1.9, .12)
        b.box((0, 0, 2.16), (3.0, 2.3, .06), "tin_rust", (13, 0, 0))
        table(b, 0, .2, 0, 1.7, .8, "wood_grey")
        lantern(b, 0, -.7, 2.2)
        for x in (-1.2, 1.2):
            b.solid((x, 0, 1.1), (.2, 1.8, 2.2))
    crate(b, 3.2, -3.0, 0, .7, 16)
    crate(b, 3.3, -3.1, .7, .5, 40)
    b.solid((3.2, -3.0, .5), (.8, .8, 1.1))
    barrel(b, -5.0, -3.4)
    b.solid((-5.0, -3.4, .4), (.7, .7, .9))
    weeds(b, rng, [(-6.8, -.2), (6.8, -.6), (-3.8, -3.4), (.6, -2.8), (2.0, 1.6)], .4)
    b.mark("search", (4.4, -2.3, 0))


# ---- The field laboratory --------------------------------------------------------------------------
LAB = (10.0, 7.6, 2.9)


def lab(b, rng):
    """Two white modules joined together where they were close to a cure."""
    w, l, h = LAB
    b.box((0, 0, -.12), (w + .6, l + .6, .3), "concrete")
    doors = [("front", -1.8, 2.0, 2.25)]
    windows = [("front", 2.4, 1.6, 2.2, 1.0, "lit"), ("right", 0, 1.6, 2.0, .9, "dark"), ("left", 1.4, 1.6, 1.6, .9, "lit"), ("back", 2.8, 1.8, 1.4, .7, "broken")]
    room(b, rng, w, l, h, ("wood_white", "metal_light", "wood_white"), "wood_white", ("metal_light", "concrete"), doors, windows, "metal_mid", "metal_mid", planked=False, base="metal_dark")
    with b.at((0, -l / 2 - .02, 0)):
        b.box((1.0, -.12, 2.55), (3.6, .05, .5), "paint_teal")
        for t in (0, 90):
            b.box((-.3, -.16, 2.55), (.36, .02, .11), "wood_white", (0, t, 0))
        for i in range(5):
            b.box((.4 + i * .42, -.16, 2.55), (.28, .02, .22), "wood_white")
    # Inside: tables of glass, the fridge of the samples and the big machine.
    for x in (.6, 3.0):
        with b.at((x, .1, 0), 90):
            b.box((0, 0, .9), (2.6, .9, .06), "metal_light")
            b.box((0, 0, .45), (2.4, .7, .84), "wood_white")
            for i in range(5):
                at = -1.0 + i * .5
                b.tube((at, .1, .93), (at, .1, 1.08), .07, .05, "glass", 9)
                b.tube((at, .1, 1.08), (at, .1, 1.2), .03, .03, "glass", 7)
                b.tube((at, .1, .94), (at, .1, 1.0), .055, .055, ("spore", "eye_green", "paint_teal", "petal_violet", "spore")[i], 9)
            b.box((.4, -.2, 1.0), (.3, .22, .14), "metal_dark")
            b.solid((0, 0, .5), (2.7, .95, 1.0))
    with b.at((-3.9, 2.7, 0)):
        b.box((0, 0, 1.0), (1.4, .8, 2.0), "metal_light")
        b.box((0, -.41, 1.1), (1.1, .03, 1.5), "glass")
        for z in (.6, 1.0, 1.4):
            for i in range(4):
                b.tube((-.36 + i * .24, -.44, z), (-.36 + i * .24, -.44, z + .2), .05, .05, "spore" if i % 2 else "eye_green", 7)
        b.solid((0, 0, 1.0), (1.5, .9, 2))
        b.lamp((0, -1.1, 1.2), "cold", 5, 1.5)
    with b.at((1.7, 2.9, 0)):           # Where the cure is made.
        b.box((0, 0, .5), (1.8, .9, 1.0), "metal_mid")
        b.tube((0, 0, 1.0), (0, 0, 2.1), .4, .4, "glass", 16)
        b.tube((0, 0, 1.02), (0, 0, 1.6), .33, .33, "spore", 14)
        b.tube((0, 0, 2.1), (0, 0, 2.3), .46, .36, "metal_dark", 16)
        for s in (-1, 1):
            b.tube((s * .7, 0, 1.0), (s * .7, 0, 1.7), .12, .12, "metal_light", 10)
            b.tube((s * .7, 0, 1.6), (s * .36, 0, 1.9), .035, .035, "rubber", 6)
        for i in range(4):
            b.tube((-.6 + i * .2, -.46, .7), (-.6 + i * .2, -.49, .7), .05, .05, ("lantern", "metal_light", "eye_green", "metal_light")[i], 8)
        b.solid((0, 0, 1.0), (1.9, 1.0, 2.1))
        b.lamp((0, -1.0, 1.6), "spirit", 6, 1.8)
    desk_radio(b, -4.2, -1.0, 90)
    chair(b, -3.2, -1.0, -80)
    chair(b, 1.9, -.9, 160, fallen=True)
    for x in (-2.4, 2.4):
        tube_light(b, x, .2, h - .08, 90, x > 0)
    rubbish(b, rng, ((-1.5, .5), (-2.5, 1.6), (1.8, -2.2)))
    # Outside: the generator, the fence and the tent of quarantine.
    generator(b, 6.4, -1.4, 90)
    drum(b, 6.4, .3)
    drum(b, 6.9, .8, "paint_yellow")
    b.solid((6.6, .55, .45), (1.2, 1.1, .9))
    with b.at((-6.4, -1.6, 0)):
        for i in range(5):
            b.box((0, -1.4 + i * .7, 1.1), (.08, .08, 2.2), "metal_mid")
        for z in (.4, 1.1, 1.8):
            b.box((0, 0, z), (.03, 2.9, .05), "metal_light")
        b.box((-.02, 0, 1.0), (.02, 2.8, 1.7), "canvas", (0, 3, 0))
        b.solid((0, 0, 1.1), (.2, 3.0, 2.2))
    sacks(b, rng, 2.4, -5.3, 6, 3, 2.6)
    around_the_house(b, rng, w + .6, l + .6, doors)
    b.mark("search", (-3.9, 1.6, 0))
    b.mark("use_cure", (1.7, 1.8, 0), 0)
    b.mark("use_generator", (6.4, -2.4, 0), 0)
    b.mark("use_radio", (-3.4, -1.0, 0), 90)
    b.mark("person_lab", (0, 1.9, 0), 0)


def lab_roof(b, rng):
    w, l, h = LAB
    flat_roof(b, rng, w, l, h, "metal_light", "wood_white", "wood_white", 2)
    b.box((-2.6, .6, h + .5), (2.4, 1.6, .07), "glass", (-22, 0, 0))
    b.box((2.9, 1.8, h + .5), (2.0, 1.4, .07), "glass", (-22, 0, 0))
    b.tube((4.2, -2.6, h + .1), (4.2, -2.6, h + 2.6), .04, .03, "metal_mid", 6)
    b.box((4.2, -2.6, h + 2.6), (.14, .14, .14), "ember")


# ---- The lost camp --------------------------------------------------------------------------------
def camp(b, rng):
    """People who were looking for Valle Claro and did not arrive. Their things are still here."""
    for x, y, turn, tile, trim in ((-3.2, 1.6, 40, "rag_teal", "canvas_dark"), (.4, 3.1, 4, "scarf", "canvas"), (3.7, 1.4, -44, "paint_teal", "canvas_dark")):
        with b.at((x, y, 0), turn):
            tent(b, rng, tile, trim)
            b.solid((0, .1, .6), (1.8, 2.0, 1.2))
    for i in range(11):
        a = math.tau * i / 11
        b.blob((math.cos(a) * .75, -.6 + math.sin(a) * .75, .08), rng.uniform(.14, .2), ["stone_dark", "stone_mid", "stone_mid"], rng, .16, 0)
    b.blob((0, -.6, .02), (.6, .6, .08), ["paint_burnt", "wood_burnt"], rng, .1, 1, floor=0)
    for turn in (10, 70, 130):
        with b.at((0, -.6, .16), turn):
            b.tube((-.5, 0, 0), (.5, 0, .07), .06, .05, "wood_burnt", 7)
    for x, y, turn in ((-1.8, -1.2, 60), (1.7, -1.5, -50)):
        with b.at((x, y, 0), turn):
            b.tube((-.8, 0, .2), (.8, 0, .2), .2, .19, "bark_dark", 9, cap_tile="wood_end")
            b.solid((0, 0, .2), (1.6, .4, .4))
    with b.at((-4.7, -2.4, 0), 30):         # A cart with what they could carry.
        b.box((0, 0, .7), (1.3, 2.2, .1), "wood_mid")
        for s in (-1, 1):
            b.box((s * .62, 0, .95), (.07, 2.2, .42), "wood_light")
            b.loft([((s * .74, .2, .52), .5, .5, None), ((s * .82, .2, .52), .5, .5, None)], "wood_dark", 14)
        crate(b, -.2, .4, .74, .56, 10)
        b.blob((.3, -.4, .95), (.3, .34, .26), ["canvas_dark", "canvas"], rng, .1, 1)
        b.box((0, -1.6, .6), (.1, 1.2, .08), "wood_dark", (14, 0, 0))
        b.solid((0, 0, .6), (1.6, 2.4, 1.2))
    for i, x in enumerate((-1.2, -.4, .5, 1.3)):        # Washing that nobody took in.
        b.box((x, -3.6, 1.36), (.5, .02, .62), ("rag_red", "bandage", "denim", "plaid_green")[i], (rng.uniform(-6, 6), 0, 0))
    for x in (-2.0, 2.0):
        b.tube((x, -3.6, 0), (x, -3.6, 1.9), .05, .04, "bark_grey", 6)
        b.solid((x, -3.6, .9), (.2, .2, 1.8))
    b.tube((-2, -3.6, 1.7), (2, -3.6, 1.7), .012, .012, "rope", 4)
    with b.at((3.6, -2.6, 0), -20):     # The board where they counted the days.
        for x in (-.6, .6):
            b.box((x, 0, .8), (.09, .09, 1.6), "wood_dark")
        b.box((0, -.04, 1.2), (1.6, .06, .9), "wood_grey", (0, 3, 0))
        for i in range(12):
            b.box((-.6 + (i % 6) * .22, -.08, 1.36 - (i // 6) * .34), (.03, .02, .22), "wood_white", (0, 34 if i % 5 == 4 else 0, 0))
        b.solid((0, 0, .8), (1.4, .2, 1.6))
    lantern(b, -.9, 1.9, 1.5, False)
    b.tube((-.9, 1.9, 0), (-.9, 1.9, 1.5), .03, .03, "wood_dark", 5)
    rubbish(b, rng, ((1.4, .3), (-1.6, .6), (2.6, -1.0), (-2.6, -2.6)))
    weeds(b, rng, [(-4.6, .4), (5.1, .2), (2.2, 4.6), (-1.9, 3.9), (4.9, -3.4)], .5)
    b.mark("search", (-3.7, -1.5, 0))


# ---- The aerial -----------------------------------------------------------------------------------
def antenna(b, rng):
    """The mast on the hill, with the hut from where the valley used to be heard."""
    high = 15.0
    legs = [Vector((math.cos(math.radians(a)) * 1.0, 1.6 + math.sin(math.radians(a)) * 1.0, 0)) for a in (90, 210, 330)]
    top = Vector((0, 1.6, high))
    for k, leg in enumerate(legs):
        b.tube(leg, leg.lerp(top, .97), .07, .045, "paint", 6)
        b.box((leg.x, leg.y, .1), (.5, .5, .3), "concrete")
    levels = 13
    for i in range(levels):
        t, n = i / levels, (i + 1) / levels
        for k in range(3):
            a, c = legs[k].lerp(top, t * .97), legs[(k + 1) % 3].lerp(top, t * .97)
            up = legs[(k + 1) % 3].lerp(top, n * .97)
            tile = "wood_white" if (i // 2) % 2 else "paint"
            b.tube(a, c, .028, .028, tile, 4)
            b.tube(a, up, .022, .022, tile, 4)
    b.tube(top - Vector((0, 0, .5)), top + Vector((0, 0, 2.2)), .05, .02, "metal_light", 6)
    b.blob(top + Vector((0, 0, 2.3)), .12, "ember", rng, 0, 0)
    b.lamp(tuple(top + Vector((0, 0, 1.6))), "ember", 14, 2.4)
    for z, turn in ((9.5, 200), (11.5, 40)):
        with b.at((0, 1.6, z), turn):
            b.loft([((0, -.42, 0), .12, .12, None), ((0, -.55, 0), .5, .5, None), ((0, -.72, 0), .68, .68, None)], "metal_light", 16, cap_tile="metal_mid")
    b.solid((0, 1.6, 2), (2.0, 1.9, 4))
    for a in (90, 210, 330):                # The ropes that hold it.
        x, y = math.cos(math.radians(a + 60)) * 4.4, 1.6 + math.sin(math.radians(a + 60)) * 4.4
        b.tube((x, y, .1), (0, 1.6, 10.5), .014, .014, "metal_dark", 4)
        b.box((x, y, .1), (.36, .36, .3), "concrete")
    # The hut, open at the front, with the radio inside.
    with b.at((0, -1.7, 0)):
        for x in (-1.5, 1.5):
            b.box((x, .2, 1.15), (.12, 2.2, 2.3), "tin")
            b.solid((x, .2, 1.15), (.2, 2.2, 2.3))
        b.box((0, 1.28, 1.15), (3.0, .12, 2.3), "tin")
        b.solid((0, 1.28, 1.15), (3.0, .2, 2.3))
        b.box((0, .1, 2.42), (3.6, 3.0, .1), "tin_rust", (-6, 0, 0))
        b.box((0, .2, .03), (2.9, 2.2, .08), "wood_grey")
        desk_radio(b, 0, .75, 0)
        b.lamp((0, -.8, 1.9), "warm", 7, 1.8)
    b.box((2.9, -.9, .7), (1.7, .1, 1.1), "glass", (-34, 0, -10))
    b.box((2.9, -.7, .4), (.1, .1, .8), "metal_mid")
    b.solid((2.9, -.8, .5), (1.7, .7, 1.0))
    weeds(b, rng, [(-2.4, -1.2), (2.1, -2.8), (-1.6, 3.2), (1.8, 3.1), (3.9, 1.0)], .45)
    b.mark("search", (-2.3, .1, 0))
    b.mark("use_radio", (0, -1.7, 0), 0)
    b.mark("perch", (0, 1.6, high + 1.9))


# ---- Valle Claro ----------------------------------------------------------------------------------
HALL = (11.0, 8.4, 3.0)


def hall(b, rng):
    """The old school of the valley, where everybody eats and sleeps now."""
    w, l, h = HALL
    doors = [("front", 0, 2.2, 2.35), ("back", 3.4, 2.0, 2.25)]
    windows = [("front", -3.5, 1.65, 1.5, 1.25, "lit"), ("front", 3.5, 1.65, 1.5, 1.25, "lit"), ("left", -2.0, 1.65, 1.4, 1.2, "lit"), ("left", 2.0, 1.65, 1.4, 1.2, "dark"),
               ("right", -2.0, 1.65, 1.4, 1.2, "dark"), ("right", 2.0, 1.65, 1.4, 1.2, "lit"), ("back", -2.6, 1.65, 1.5, 1.2, "planks")]
    room(b, rng, w, l, h, ("wood_blue", "wood_blue", "wood_white"), "wood_light", ("wood_light", "wood_mid", "wood_light"), doors, windows, "wood_white", "wood_red", base="cobble")
    for i, x in enumerate((-1.6, 1.6)):         # Porch.
        post(b, x, -l / 2 - 1.5, 0, 2.6, .18, "wood_white")
        b.solid((x, -l / 2 - 1.5, 1.2), (.2, .2, 2.4))
        lantern(b, x, -l / 2 - 1.7, 2.5, i == 0)
    b.box((0, -l / 2 - .85, 2.74), (4.2, 2.1, .1), "shingle_blue", (-9, 0, 0))
    b.box((0, -l / 2 - .85, .04), (4.0, 1.7, .1), "wood_grey")
    b.box((0, -l / 2 - 1.86, 2.86), (3.4, .08, .56), "wood_light")
    for i in range(10):
        b.box((-1.35 + i * .3, -l / 2 - 1.92, 2.86), (.18, .03, .3), "paint_teal")
    # The long table, the kitchen, a corner to sleep and the board with who does what.
    for x in (-1.6, .1):
        table(b, x, .1, 0, 1.7, .9, "wood_light")
        for sx in (-.4, .4):
            chair(b, x + sx, -.72, 180)
            chair(b, x + sx, .92, 0)
    stove(b, -4.7, 3.3, 0)
    counter(b, -2.9, 3.5, 0, 2.2, "wood_mid", "wood_light", False)
    for i in range(4):
        b.tube((-3.6 + i * .4, 3.5, 1.02), (-3.6 + i * .4, 3.5, 1.16 + .04 * (i % 2)), .11, .13, ("tin", "paint", "tin", "paint_teal")[i], 10)
    for y, blanket in ((-2.9, "plaid"), (-1.2, "rag_teal"), (.5, "scarf")):
        bed(b, 4.7, y, -90, blanket)
    rug(b, 2.9, -1.0, 1.4, 3.2, "rag_red")
    with b.at((-5.34, .2, 0), 90):
        b.box((0, 0, 1.6), (2.2, .06, 1.1), "pine_dark")
        b.box((0, -.02, 1.02), (2.3, .1, .08), "wood_light")
        for i in range(9):
            b.box((-.8 + (i % 3) * .75, -.045, 1.95 - (i // 3) * .34), (.52, .02, .05 + .05 * (i % 2)), "wood_white")
    for x, y in ((-2.6, 0), (2.4, -.4)):
        bulb(b, x, y, h - .5)
    b.mark("search", (3.0, 3.2, 0))
    b.mark("use_bed", (3.7, -2.9, 0), -90)
    b.mark("use_stove", (-4.7, 2.4, 0), 0)
    b.mark("person_hall", (-1.4, -6.5, 0), 0)
    b.mark("person_kitchen", (-3.2, 2.5, 0), 0)
    around_the_house(b, rng, w, l, doors, .36, 2.0)
    ivy(b, rng, -4.6, .1, 1.6, 2.4, -l / 2 - .16)


def hall_roof(b, rng):
    w, l, h = HALL
    pitched_roof(b, rng, w, l, h, 2.3, ("shingle_blue", "shingle_blue", "shingle"), "wood_blue", True)
    chimney(b, -4.6, 3.1, h + .4, h + 2.9, "brick", True, .7)
    with b.at((0, 0, h + 2.25)):            # The bell that calls to eat, and to run.
        for x in (-.5, .5):
            for y in (-.5, .5):
                b.box((x, y, .6), (.12, .12, 1.2), "wood_white")
        b.loft([((0, 0, 1.2), .95, .95, None), ((0, 0, 2.0), .04, .04, None)], "shingle", 4)
        b.loft([((0, 0, .45), .3, .3, None), ((0, 0, .6), .22, .22, None), ((0, 0, .95), .12, .12, None)], "paint_yellow", 12)
    b.mark("perch", (0, 0, h + 4.3))


CLINIC = (7.4, 6.4, 2.8)


def clinic(b, rng):
    """A small white house with its green cross."""
    w, l, h = CLINIC
    doors = [("front", -1.2, 2.0, 2.2)]
    windows = [("front", 1.9, 1.6, 1.6, 1.1, "lit"), ("right", 0, 1.6, 1.5, 1.1, "lit"), ("left", .8, 1.6, 1.4, 1.1, "dark"), ("back", 0, 1.7, 1.6, .9, "dark")]
    room(b, rng, w, l, h, ("wood_white", "plaster", "wood_white"), "wood_white", ("wood_grey", "wood_light"), doors, windows, "paint_teal", "paint_teal", base="cobble")
    with b.at((1.9, -l / 2 - .16, 2.5)):
        b.box((0, 0, 0), (.9, .05, .5), "wood_white")
        for t in (0, 90):
            b.box((0, -.035, 0), (.34, .02, .11), "paint_teal", (0, t, 0))
    for y, sheet in ((1.9, "paper"), (.2, "bandage")):
        cot(b, 2.5, y, -90, sheet, y > 1)
    shelf(b, rng, -2.6, 2.8, 0, 1.7, 1.8, "wood_white", .8, goods=("paper", "label", "paint_teal", "bandage", "petal_red"))
    table(b, -2.7, .3, 90, 1.5, .75, "wood_white")
    chair(b, -1.9, .3, -90)
    bulb(b, 0, 0, h - .45, "cold")
    rug(b, .2, -.6, 1.8, 1.2, "rag_teal")
    b.box((-3.0, -l / 2 - .7, .3), (1.4, .4, .5), "wood_mid")
    b.mark("search", (-2.6, 1.9, 0))
    b.mark("use_medicine", (.9, 1.9, 0), -90)
    b.mark("person_clinic", (-1.3, 1.5, 0), 0)
    around_the_house(b, rng, w, l, doors, .34, 1.8)


def clinic_roof(b, rng):
    w, l, h = CLINIC
    pitched_roof(b, rng, w, l, h, 1.9, ("shingle", "shingle", "wood_red"), "wood_white", True)


WORKSHOP = (7.4, 6.4, 3.0)


def workshop(b, rng):
    """Half garage and half smithy: what breaks in Valle Claro ends here."""
    w, l, h = WORKSHOP
    doors = [("front", 0, 3.6, 2.6)]
    windows = [("left", 0, 1.7, 1.6, 1.0, "dark"), ("right", 0, 1.7, 1.6, 1.0, "lit")]
    room(b, rng, w, l, h, ("tin", "tin_rust", "tin"), "wood_mid", ("concrete", "stone_dark"), doors, windows, "wood_dark", None, planked=False, base="stone_dark")
    bench_of_tools(b, rng, -1.7, 2.7, 0)
    shelf(b, rng, 1.6, 2.85, 0, 2.2, 2.0, "metal_dark", .75, goods=("metal_dark", "rust", "paint", "metal_mid", "wood_mid", "rubber"))
    with b.at((2.6, .4, 0)):            # The forge and its anvil.
        b.box((0, 0, .45), (1.1, 1.1, .9), "brick")
        b.box((0, 0, .92), (.8, .8, .08), "ember")
        b.loft([((0, 0, 1.7), .7, .7, None), ((0, 0, 2.3), .2, .2, None), ((0, 0, 3.0), .16, .16, None)], "metal_dark", 4)
        b.lamp((0, -.6, 1.2), "ember", 6, 2.0)
        b.solid((0, 0, .5), (1.2, 1.2, 1.0))
    with b.at((1.1, -.2, 0)):
        b.tube((0, 0, 0), (0, 0, .5), .24, .22, "bark_dark", 9, cap_tile="wood_end")
        b.box((0, 0, .6), (.3, .18, .2), "metal_dark")
        b.box((.06, 0, .74), (.62, .24, .12), "metal_mid")
        b.solid((0, 0, .4), (.5, .4, .8))
    for i in range(3):
        b.tube((-3.0, .4, .12 + i * .2), (-3.0, .4, .3 + i * .2), .34, .34, "rubber", 14, cap_tile="metal_dark")
    b.solid((-3.0, .4, .35), (.7, .7, .8))
    drum(b, -3.0, -1.4, "paint")
    b.solid((-3.0, -1.4, .45), (.6, .6, .9))
    bulb(b, -1.0, 0, h - .5)
    with b.at((0, -l / 2 - .2, h - .15)):
        b.box((0, 0, 0), (2.6, .07, .5), "wood_light", (0, -1.5, 0))
        for i in range(2):
            b.box((0, -.05, 0), (.7, .03, .09), "metal_dark", (0, 40 if i else -40, 0))
    b.mark("search", (1.6, 1.9, 0))
    b.mark("use_bench", (-1.7, 1.7, 0), 0)
    b.mark("person_workshop", (.1, .9, 0), 0)
    around_the_house(b, rng, w, l, doors, .4, 1.8)


def workshop_roof(b, rng):
    w, l, h = WORKSHOP
    pitched_roof(b, rng, w, l, h, 1.3, ("tin", "tin_rust"), "tin", True, .5, 5)


# ---- What closes Valle Claro ------------------------------------------------------------------------
def gate(b, rng):
    """Two towers of trunks with the gate open. People pass along Y."""
    for s in (-1, 1):
        for x in (s * 2.0, s * 3.1):
            for y in (-.5, .5):
                b.tube((x, y, 0), (x, y, 4.0), .16, .14, "log_side", 8, cap_tile="wood_end")
        b.box((s * 2.55, 0, 2.5), (1.5, 1.4, .12), "wood_mid")
        b.box((s * 2.55, -.66, 2.95), (1.5, .08, .7), "wood_grey")
        b.box((s * 2.55, 0, 4.1), (1.9, 1.9, .1), "tin_rust", (8, 0, 0))
        lantern(b, s * 1.75, -.7, 3.0)
        b.solid((s * 2.55, 0, 1.5), (1.5, 1.4, 3))
        with b.at((s * 1.75, .1, 0), 0 if s < 0 else 180):          # Open inwards.
            for i in range(4):
                b.box((0, (.25 + i * .4) * -s, 1.2), (.09, .37, 2.3), ("wood_mid", "wood_light")[i % 2])
            for z in (.5, 1.9):
                b.box((.07, .85 * -s, z), (.06, 1.6, .14), "wood_dark")
    b.box((0, 0, 3.6), (4.4, .22, .24), "log_side", ends="wood_end")
    b.box((0, -.16, 3.15), (2.7, .08, .62), "wood_light")
    for i in range(10):
        b.box((-1.1 + i * .245, -.21, 3.15), (.15, .03, .3), "paint_teal")
    for x in (-.95, .95):
        b.tube((x, 0, 3.5), (x, -.1, 3.44), .015, .015, "rope", 4)


def palisade(b, rng):
    """Four metres of sharpened trunks along X."""
    count = 13
    for i in range(count):
        x, high = -2 + 4 * (i + .5) / count, rng.uniform(2.1, 2.55)
        lean = rng.uniform(-.04, .04)
        b.tube((x, 0, -.5), (x + lean, 0, high), .165, .15, ("log_side", "bark_pine", "log_side")[i % 3], 7)
        b.tube((x + lean, 0, high), (x + lean, 0, high + .34), .15, .01, "wood_light", 7)
    for z in (.7, 1.75):
        b.box((0, .2, z), (4.05, .1, .16), "wood_dark")
    b.solid((0, 0, 1.2), (4.1, .4, 2.6))


def garden(b, rng):
    """Beds of vegetables between boards."""
    from structures import GREEN
    for k, x in enumerate((-1.4, 1.4)):
        b.box((x, 0, .1), (2.0, 3.4, .2), "dirt")
        for s in (-1, 1):
            b.box((x + s * 1.0, 0, .16), (.08, 3.5, .32), "wood_grey")
            b.box((x, s * 1.72, .16), (2.0, .08, .32), "wood_grey")
        for i in range(8):
            px, py = x - .5 + (i % 2) * 1.0, -1.3 + (i // 2) * .85
            if (i + k) % 3 == 0:
                b.blob((px, py, .34), (.26, .26, .2), ["leaf_dark", "leaf_light", "leaf_tip"], rng, .12, 1)
            elif (i + k) % 3 == 1:
                b.tube((px, py, .18), (px, py, 1.0), .02, .015, "wood_light", 4)
                for t in range(4):
                    b.blob((px + rng.uniform(-.1, .1), py + rng.uniform(-.1, .1), .4 + t * .18), (.15, .15, .12), ["leaf_dark", "leaf_mid"], rng, .16, 0)
                for t in range(3):
                    b.blob((px + rng.uniform(-.16, .16), py - .1, .45 + t * .2), .055, "apple", rng, 0, 0)
            else:
                b.blob((px, py, .3), (.2, .2, .16), ["pumpkin", "pumpkin", "gold_mid"], rng, .06, 1)
        b.solid((x, 0, .16), (2.1, 3.5, .34))
    b.tube((0, 1.2, .1), (.05, 1.25, 1.3), .02, .02, "wood_light", 5)
    b.box((0, 1.2, .1), (.24, .04, .28), "metal_mid")


def long_table(b, rng):
    """Where Valle Claro eats when it does not rain."""
    table(b, 0, 0, 0, 2.6, .95, "wood_light")
    for s in (-1, 1):
        b.box((0, s * .85, .44), (2.4, .3, .06), "wood_mid", ends="wood_end")
        for x in (-1, 1):
            b.box((x, s * .85, .2), (.08, .26, .42), "wood_dark")
        b.solid((0, s * .85, .24), (2.4, .32, .48))
    for x, tile in ((-.7, "tin"), (.1, "paint_teal"), (.8, "tin")):
        b.tube((x, .1, .79), (x, .1, .85), .15, .18, tile, 11)
        b.blob((x, .1, .85), (.13, .13, .05), ["pumpkin", "gold_light"], rng, .1, 0)
    b.tube((-1.1, 0, .79), (-1.1, 0, 1.05), .07, .06, "lantern", 9)
    b.lamp((-1.1, -.2, 1.2), "warm", 5, 1.4)


def watch_tower(b, rng):
    """From here somebody shoots at whatever comes too close."""
    high = 4.2
    for sx in (-1, 1):
        for sy in (-1, 1):
            b.tube((sx * 1.15, sy * 1.15, 0), (sx * .9, sy * .9, high + 2.0), .13, .1, "log_side", 8)
    for z in (1.2, 2.8):
        for turn in range(4):
            with b.at((0, 0, z), turn * 90):
                b.box((0, -1.06 + z * .05, 0), (2.3, .09, .12), "wood_dark", (0, 24 if turn % 2 else -24, 0))
    b.box((0, 0, high), (2.6, 2.6, .12), "wood_mid")
    for turn in range(4):
        with b.at((0, 0, high), turn * 90):
            b.box((0, -1.24, .55), (2.6, .06, .16), "wood_grey")
            b.box((0, -1.24, .85), (2.6, .06, .16), "wood_light")
    b.loft([((0, 0, high + 2.0), 2.0, 2.0, None), ((0, 0, high + 2.9), .05, .05, None)], "canvas", 4)
    for i in range(12):
        b.box((0, 1.42 - i * .03, .3 + i * .33), (.56, .05, .06), "wood_light")
    for x in (-.3, .3):
        b.box((x, 1.26, 2.1), (.07, .07, 4.3), "wood_dark", (-5, 0, 0))
    lantern(b, .9, -1.1, high + 1.8)
    b.solid((0, 0, 2), (2.5, 2.7, 4))
    b.mark("guard", (0, 0, high + .06))
    b.mark("perch", (0, 0, high + 2.9))


PLACES = {
    "Place_Checkpoint": checkpoint, "Place_Sawmill": sawmill, "Place_Quarry": quarry, "Place_Lab": lab, "Place_Lab_Roof": lab_roof, "Place_Camp": camp, "Place_Antenna": antenna,
    "Place_Hall": hall, "Place_Hall_Roof": hall_roof, "Place_Clinic": clinic, "Place_Clinic_Roof": clinic_roof, "Place_Workshop": workshop, "Place_Workshop_Roof": workshop_roof,
    "Prop_Gate": gate, "Prop_Palisade": palisade, "Prop_Garden": garden, "Prop_Table": long_table, "Prop_Tower": watch_tower,
}
