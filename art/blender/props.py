"""Items, shelter pieces, trees and other scenery. Units are metres, Z is up, the front looks at -Y."""
import math
from mathutils import Vector
from shapes import Builder, seeded

CELL = 3.0
WALL = 2.5
DOOR_W, DOOR_H = 1.2, 2.05


# ---- Items: weapons have the grip at the origin and point up; materials rest on the ground -------
def log(b, start, end, radius, sides=8):
    b.tube(start, end, radius, radius * .94, "bark_pine", sides, cap_tile="wood_end")


def item_wood(b, rng):
    log(b, (-.34, -.12, .1), (.34, -.09, .1), .1)
    log(b, (-.32, .12, .1), (.35, .1, .1), .1)
    log(b, (-.33, .02, .265), (.32, -.02, .265), .095)


def item_stone(b, rng):
    b.blob((-.1, 0, .14), (.24, .2, .17), ["stone_dark", "stone_mid", "stone_light"], rng, .1, floor=0)
    b.blob((.2, -.1, .09), (.15, .13, .11), ["stone_dark", "stone_mid", "stone_light"], rng, .1, floor=0)
    b.blob((.13, .17, .07), (.12, .12, .09), ["stone_dark", "stone_mid"], rng, .1, floor=0)


def item_fiber(b, rng):
    for i in range(13):
        a = 2 * math.pi * i / 13
        r = .05 if i % 2 else .09
        base = Vector((math.cos(a) * r * 1.9, math.sin(a) * r * 1.5, 0))
        top = Vector((math.cos(a) * r * 3.1, math.sin(a) * r * 2.3, .52 + rng.uniform(-.07, .08)))
        middle = Vector((math.cos(a) * r, math.sin(a) * r * .9, .2))
        tile = ("dry_grass", "leaf_light", "rope")[i % 3]
        b.loft([(base, .02, .012, None), (middle, .024, .016, None), (top, .006, .006, None)], tile, 4)
    b.tube((0, 0, .165), (0, 0, .235), .125, .125, "leather", 9)


def item_scrap(b, rng):
    b.box((-.05, .04, .05), (.46, .3, .035), "metal_mid", (0, 6, 14))
    b.box((.1, .08, .13), (.3, .22, .03), "rust", (10, -9, -25))
    teeth = 8
    for i in range(teeth):
        a = 360 / teeth * i
        b.box((-.1 + math.cos(math.radians(a)) * .15, -.13, .19 + math.sin(math.radians(a)) * .15), (.07, .06, .06), "metal_dark", (0, -a, 0))
    b.tube((-.1, -.165, .19), (-.1, -.095, .19), .145, .145, "metal_mid", 12)
    b.tube((-.1, -.18, .19), (-.1, -.08, .19), .05, .05, "rubber", 8)
    b.tube((.02, .1, .07), (.3, -.14, .2), .035, .035, "metal_light", 7, cap_tile="rubber")


def item_food(b, rng):
    b.tube((-.1, .03, 0), (-.1, .03, .3), .13, .13, "label", 12, cap_tile="metal_light")
    b.tube((-.1, .03, .295), (-.1, .03, .32), .135, .135, "metal_light", 12)
    b.tube((-.1, .03, 0), (-.1, .03, .025), .135, .135, "metal_light", 12)
    b.blob((.16, -.06, .11), (.12, .12, .11), "apple", rng, .02)
    b.tube((.16, -.06, .2), (.17, -.05, .27), .012, .009, "wood_dark", 5)
    b.box((.2, -.05, .26), (.08, .035, .008), "leaf_mid", (0, -18, 20))


def item_knife(b, rng):
    b.loft([((0, 0, -.1), .022, .03, None), ((0, 0, .02), .02, .026, None), ((0, 0, .1), .024, .032, None)], "leather_dark", 8)
    b.box((0, 0, .11), (.035, .1, .022), "metal_dark")
    blade = [(-.045, .12), (.035, .12), (.035, .34), (-.02, .43), (-.045, .36)]   # y, z
    left = [b.vert((-.007, y, z)) for y, z in blade]
    right = [b.vert((.007, y, z)) for y, z in blade]
    b.face(left, "metal_light")
    b.face(list(reversed(right)), "metal_light")
    for i in range(len(blade)):
        n = (i + 1) % len(blade)
        b.face((left[n], left[i], right[i], right[n]), "metal_mid")


def item_bat(b, rng):
    b.loft([((0, 0, -.12), .036, .036, None), ((0, 0, -.1), .026, .026, None), ((0, 0, .2), .026, .026, None), ((0, 0, .5), .05, .05, None),
            ((0, 0, .76), .056, .056, None), ((0, 0, .82), .036, .036, None)], ["leather_dark", "leather_dark", "wood_light", "wood_light", "wood_light"], 9)
    for i in range(6):
        a = math.radians(60 * i + 20)
        z = .52 + .045 * i
        d = Vector((math.cos(a), math.sin(a), 0))
        b.tube(d * .04 + Vector((0, 0, z)), d * .105 + Vector((0, 0, z + .01)), .008, .003, "metal_light", 4)


def item_axe(b, rng):
    b.loft([((0, .01, -.16), .024, .032, None), ((0, 0, .1), .02, .027, None), ((0, .012, .56), .02, .028, None)], "wood_light", 8, cap_tile="wood_end")
    profile = [(.05, .43), (-.05, .44), (-.2, .37), (-.235, .48), (-.2, .6), (-.05, .54), (.05, .55)]   # y, z: edge towards -Y
    half = [.026, .026, .007, .003, .007, .026, .026]
    left = [b.vert((-h, y, z)) for (y, z), h in zip(profile, half)]
    right = [b.vert((h, y, z)) for (y, z), h in zip(profile, half)]
    for side, flip in ((left, False), (right, True)):
        for quad, tile in (((0, 1, 5, 6), "metal_dark"), ((1, 2, 4, 5), "metal_mid"), ((2, 3, 4), "metal_light")):
            ids = [side[i] for i in quad]
            b.face(ids if not flip else list(reversed(ids)), tile)
    for i in range(len(profile)):
        n = (i + 1) % len(profile)
        b.face((left[n], left[i], right[i], right[n]), "metal_mid")


def item_hammer(b, rng):
    b.loft([((0, 0, -.16), .026, .03, None), ((0, 0, .5), .022, .026, None)], "wood_mid", 8, cap_tile="wood_end")
    b.box((0, 0, .5), (.12, .3, .13), "metal_mid")
    b.box((0, -.165, .5), (.14, .035, .15), "metal_light")
    b.box((0, .165, .5), (.14, .035, .15), "metal_dark")


def item_bow(b, rng):
    points = [(-.02, -.56), (.03, -.46), (-.09, -.26), (-.13, 0), (-.09, .26), (.03, .46), (-.02, .56)]   # y, z: belly towards the archer
    rings = [((0, y, z), .014 + .013 * (1 - abs(z) / .56), .016 + .012 * (1 - abs(z) / .56), None) for y, z in points]
    b.loft(rings, "wood_light", 7)
    b.tube((0, -.13, -.08), (0, -.13, .08), .036, .036, "leather", 8)
    b.tube((0, .0, -.54), (0, .0, .54), .005, .005, "paper", 4)


def item_arrow(b, rng):
    for i, x in enumerate((-.05, .0, .05)):
        y = (.02, -.03, .03)[i]
        b.tube((x, y, 0), (x, y, .68), .011, .011, "wood_light", 5)
        b.loft([((x, y, .66), .03, .012, None), ((x, y, .7), .03, .012, None), ((x, y, .78), .002, .002, None)], "stone_mid", 4)
        for turn in (0, 90):
            b.box((x, y, .1), (.075, .006, .15), ("scarf", "jacket")[i % 2], (0, 0, turn + 45))


# ---- Shelter: centred on the slot, resting on the ground --------------------------------------
def planks(b, x0, x1, z0, z1, rng, depth=.09, width=.29, y=0):
    """Vertical boards with small differences in height and tone."""
    count = max(1, round((x1 - x0) / width))
    step = (x1 - x0) / count
    for i in range(count):
        top = z1 - rng.uniform(0, .05)
        b.box((x0 + step * (i + .5), y + rng.uniform(-.008, .008), (z0 + top) / 2), (top - z0, depth, step - .022),
              ("wood_mid", "wood_light", "wood_mid", "wood_dark")[rng.randrange(4)], (0, 90, 0), ends="wood_end")


def beam(b, x0, x1, z, tile="wood_dark", y=0, thick=.2, tall=.16):
    b.box(((x0 + x1) / 2, y, z), (x1 - x0, thick, tall), tile, ends="wood_end")


def shelter_wall(b, rng):
    h = CELL / 2
    planks(b, -h, h, .04, WALL - .06, rng)
    for z in (.32, WALL - .34):
        beam(b, -h, h, z)
    b.box((0, -.075, 1.24), (3.0, .05, .15), "wood_dark", (0, -28, 0), ends="wood_end")
    for x in (-h + .09, h - .09):
        b.box((x, 0, WALL / 2), (.18, .2, WALL), "wood_dark")


def shelter_doorway(b, rng):
    h, d = CELL / 2, DOOR_W / 2
    planks(b, -h, -d - .1, .04, WALL - .06, rng)
    planks(b, d + .1, h, .04, WALL - .06, rng)
    planks(b, -d, d, DOOR_H + .1, WALL - .06, rng)
    beam(b, -h, h, WALL - .1)
    beam(b, -d - .1, d + .1, DOOR_H + .07, "wood_light")
    for x in (-h + .09, h - .09):
        b.box((x, 0, WALL / 2), (.18, .2, WALL), "wood_dark")
    for x in (-d - .06, d + .06):
        b.box((x, 0, DOOR_H / 2), (.12, .22, DOOR_H), "wood_light")
    for x0, x1 in ((-h, -d), (d, h)):
        beam(b, x0, x1, .32)


def shelter_door(b, rng):
    d = DOOR_W / 2 - .02
    planks(b, -d, d, .03, DOOR_H - .02, rng, .07, .23)
    for z in (.35, DOOR_H - .35):
        b.box((0, -.055, z), (2 * d - .06, .045, .15), "wood_dark", ends="wood_end")
        b.box((-d + .16, -.085, z), (.3, .02, .07), "metal_dark")
    b.box((0, -.055, DOOR_H / 2), (1.62, .04, .13), "wood_dark", (0, -52, 0), ends="wood_end")
    b.box((d - .14, -.1, 1.0), (.05, .06, .2), "metal_mid")


def shelter_roof(b, rng):
    h = (CELL + .2) / 2
    count = 10
    step = 2 * h / count
    for i in range(count):
        b.box((rng.uniform(-.03, .03), -h + step * (i + .5), WALL + .11 + (i % 2) * .018), (2 * h, step - .02, .07),
              ("wood_mid", "wood_dark", "wood_light")[i % 3], ends="wood_end")
    for x in (-h + .35, 0, h - .35):
        b.box((x, 0, WALL + .04), (.15, 2 * h, .09), "wood_dark")
    for _ in range(7):
        b.blob((rng.uniform(-h + .2, h - .2), rng.uniform(-h + .2, h - .2), WALL + .16), (rng.uniform(.14, .3), rng.uniform(.12, .24), .045), "moss", rng, .15, 0)


def shelter_barricade(b, rng):
    log(b, (-1.48, 0, .62), (1.48, .03, .66), .1)
    for i in range(6):
        x = -1.25 + i * .5
        lean = .34 if i % 2 else -.34
        start, end = Vector((x, lean * .75, 0)), Vector((x + rng.uniform(-.08, .08), -lean, 1.08 + rng.uniform(-.06, .06)))
        tip = end + (end - start).normalized() * .2
        b.loft([(start, .07, .07, None), (end, .062, .062, None), (tip, .006, .006, None)], ["bark_pine", "wood_light"], 7)
    for x in (-1.0, 0, 1.0):
        b.tube((x - .06, 0, .63), (x + .06, 0, .65), .125, .125, "rope", 9)


# ---- Scenery ----------------------------------------------------------------------------------
def pine(b, rng, height, radius, tiers, low):
    lean = Vector((rng.uniform(-.14, .14), rng.uniform(-.14, .14), 0))
    trunk = [(lean * t * t + Vector((0, 0, height * .92 * t)), .2 * (1 - t) + .035, .2 * (1 - t) + .035, None) for t in ((0, .3, .7, 1) if not low else (0, 1))]
    trunk[0] = (trunk[0][0], .28, .28, None)
    b.loft(trunk, "bark_pine", 5 if low else 8, caps=False)
    count = tiers if not low else 3
    for i in range(count):
        t = i / (count - 1)
        z = height * (.2 + .6 * t)
        r = radius * (1 - .74 * t) * (rng.uniform(.93, 1.07) if not low else 1)
        shift = lean * (z / height) ** 2
        tones = ("pine_dark", "pine_mid", "pine_light") if t > .4 else ("pine_dark", "pine_dark", "pine_mid")
        b.boughs(z, r, height * (.36 if low else .27), tones, rng, 5 if low else 8, offset=shift)


def branches(b, rng, start, direction, length, radius, depth, sides, ends, tile="bark_grey"):
    """Recursive limbs; the tips are collected so that foliage or fruit can hang from them."""
    bend = Vector((rng.uniform(-.2, .2), rng.uniform(-.2, .2), rng.uniform(-.05, .15)))
    middle = start + direction * length * .5 + bend * length * .22
    end = start + (direction + bend * .6).normalized() * length
    b.loft([(start, radius, radius, None), (middle, radius * .78, radius * .78, None), (end, radius * .5, radius * .5, None)], tile, sides, caps=False)
    if depth == 0:
        ends.append(end)
        return
    turn = rng.random() * 360
    count = 3 if depth > 1 else 2
    for i in range(count):
        a = math.radians(turn + 360 / count * i + rng.uniform(-22, 22))
        spread = rng.uniform(.55, .95)
        child = (direction + Vector((math.cos(a), math.sin(a), .15)) * spread).normalized()
        branches(b, rng, end - direction * radius * .3, child, length * rng.uniform(.56, .74), radius * .52, depth - 1, max(3, sides - 1), ends, tile)


def leafy(b, rng, height, crown, low, fruit=False):
    ends = []
    branches(b, rng, Vector((0, 0, -.05)), Vector((rng.uniform(-.08, .08), rng.uniform(-.08, .08), 1)).normalized(), height * .42, .24, 0 if low else 1, 5 if low else 8, ends, "bark_dark")
    center = Vector((0, 0, height * .68))
    tones = ["leaf_dark", "leaf_mid", "leaf_light"]
    b.blob(center, (crown, crown, crown * .74), tones, rng, .13, 0 if low else 1)
    if low:
        return
    count = 6
    for i in range(count):
        a = 2 * math.pi * i / count + rng.uniform(-.3, .3)
        r = crown * rng.uniform(.62, .82)
        b.blob(center + Vector((math.cos(a) * r, math.sin(a) * r, rng.uniform(-.3, .28) * crown)), crown * rng.uniform(.46, .62), tones, rng, .15, 1 if i % 2 else 0)
    b.blob(center + Vector((0, 0, crown * .62)), crown * .55, tones, rng, .14, 1)
    if fruit:
        for i in range(16):
            a = rng.random() * 2 * math.pi
            z = rng.uniform(-.62, .15)
            r = crown * 1.18 * math.sqrt(max(.1, 1 - z * z))
            b.blob(center + Vector((math.cos(a) * r, math.sin(a) * r, z * crown)), .095, "apple" if i % 4 else "apple_green", rng, .02, 0)


def bare(b, rng, height, low):
    ends = []
    branches(b, rng, Vector((0, 0, -.05)), Vector((rng.uniform(-.16, .16), rng.uniform(-.16, .16), 1)).normalized(), height * .45, .23, 1 if low else 2, 4 if low else 7, ends)


def stump(b, rng):
    b.loft([((0, 0, -.02), .34, .34, None), ((0, 0, .1), .25, .25, None), ((0, 0, .36), .22, .22, None)], "bark_pine", 9, cap_tile="wood_end")
    for i in range(5):
        a = 2 * math.pi * i / 5 + .3
        b.loft([((math.cos(a) * .2, math.sin(a) * .2, .08), .07, .05, None), ((math.cos(a) * .5, math.sin(a) * .5, -.02), .02, .02, None)], "bark_dark", 5)


def rock(b, rng, size, moss):
    tones = ["stone_dark", "stone_mid", "stone_mid", "moss" if moss else "stone_light"]
    b.blob((0, 0, size[2] * .55), size, tones, rng, .11, 1, floor=-.03)
    b.blob((size[0] * .85, size[1] * .4, .12), (size[0] * .34, size[1] * .3, .2), ["stone_dark", "stone_mid"], rng, .1, 0, floor=-.03)


def bush(b, rng, blades, height):
    for i in range(blades):
        a = 2 * math.pi * i / blades + rng.uniform(-.2, .2)
        reach = rng.uniform(.16, .5)
        base = Vector((math.cos(a) * .08, math.sin(a) * .08, -.02))
        tip = Vector((math.cos(a) * reach, math.sin(a) * reach, height * rng.uniform(.65, 1.1)))
        middle = base.lerp(tip, .5) + Vector((0, 0, height * .14))
        b.loft([(base, .03, .016, None), (middle, .042, .013, None), (tip, .004, .004, None)], ("dry_grass", "rope", "dry_grass", "leaf_light")[i % 4], 3, caps=False)
    for i in range(4):
        a = 2 * math.pi * i / 4 + .4
        b.tube((0, 0, 0), (math.cos(a) * .3, math.sin(a) * .3, height * .8), .016, .006, "bark_dark", 4)


def wreck(b, rng):
    """Burnt car: long side along Y, the front looks at -Y."""
    b.box((0, 0, .5), (1.72, 4.0, .46), "paint_burnt")
    b.box((0, -1.42, .78), (1.62, 1.1, .16), "paint", (6, 0, 0))
    b.box((0, 1.62, .78), (1.62, .72, .14), "rust")
    b.box((0, .3, 1.42), (1.38, 1.5, .07), "rust", (0, 0, 0))
    for x in (-.7, .7):
        b.box((x, -.62, 1.08), (.07, .1, .8), "paint_burnt", (-34, 0, 0))
        b.box((x, 1.1, 1.08), (.07, .1, .75), "paint_burnt", (24, 0, 0))
        b.box((x, .32, 1.08), (.06, .09, .68), "paint_burnt")
        b.box((x * 1.24, .3, .56), (.05, 1.7, .4), "paint", (0, 0, 3 if x > 0 else -2))
    b.box((0, .1, .86), (1.3, 1.5, .1), "rubber")
    for y in (-.1, .85):
        b.box((0, y, 1.0), (1.2, .16, .5), "leather_dark", (-10, 0, 0))
    for x in (-.82, .82):
        for y in (-1.3, 1.25):
            flat = x > 0 and y < 0
            z = .3 if not flat else .2
            b.tube((x - .11, y, z), (x + .11, y, z), .33 if not flat else .24, .33 if not flat else .24, "rubber", 11, cap_tile="metal_dark")
    b.box((0, -2.05, .46), (1.66, .1, .2), "metal_dark", (0, 4, 0))
    for x in (-.6, .6):
        b.tube((x, -2.02, .66), (x, -2.1, .66), .12, .12, "metal_mid", 9, cap_tile="glass")
    b.box((.45, -1.5, .9), (.8, 1.0, .05), "rust", (24, 10, 0))


def workbench(b, rng):
    for i in range(4):
        b.box((0, -.45 + i * .3, .95), (2.3, .28, .09), ("wood_light", "wood_mid")[i % 2], ends="wood_end")
    for x in (-1.0, 1.0):
        for y in (-.45, .45):
            b.box((x, y, .46), (.14, .14, .92), "wood_dark")
        b.box((x, 0, .3), (.1, .9, .12), "wood_mid")
    b.box((0, .1, .3), (2.0, .7, .05), "wood_mid")
    b.box((0, .56, 1.35), (2.2, .06, .75), "wood_dark")
    b.box((-.7, -.15, 1.06), (.34, .2, .14), "metal_dark")
    b.box((-.7, -.32, 1.06), (.3, .06, .18), "metal_mid")
    b.tube((-.7, -.36, 1.06), (-.7, -.52, 1.06), .02, .02, "metal_light", 6)
    b.box((.25, -.2, 1.01), (.5, .04, .03), "metal_light", (0, 0, 24))
    b.box((.62, -.05, 1.02), (.3, .3, .06), "canvas", (0, 0, 12))
    for i, x in enumerate((-.65, -.3, .05)):
        b.box((x, .51, 1.38), (.05, .03, .42 - i * .06), ("metal_mid", "wood_light", "metal_dark")[i])
        b.box((x, .5, 1.6 - i * .03), (.16, .05, .07), ("metal_dark", "metal_mid", "rust")[i])
    b.box((.75, .42, 1.1), (.13, .13, .22), "lantern")
    b.box((.75, .42, 1.23), (.17, .17, .04), "metal_dark")
    b.box((.75, .42, .995), (.17, .17, .03), "metal_dark")


ITEMS = {"Wood": item_wood, "Stone": item_stone, "Fiber": item_fiber, "Scrap": item_scrap, "Food": item_food, "Knife": item_knife, "Bat": item_bat,
         "Axe": item_axe, "Hammer": item_hammer, "Bow": item_bow, "Arrow": item_arrow}
SHELTER = {"Wall": shelter_wall, "Doorway": shelter_doorway, "Door": shelter_door, "Roof": shelter_roof, "Barricade": shelter_barricade}

# name: (function of builder, generator and "low" flag, whether a second level of detail is exported)
SCENERY = {
    "Tree_Pine_A": (lambda b, r, low: pine(b, r, 5.6, 1.75, 6, low), True),
    "Tree_Pine_B": (lambda b, r, low: pine(b, r, 7.0, 1.9, 7, low), True),
    "Tree_Pine_C": (lambda b, r, low: pine(b, r, 4.4, 1.6, 5, low), True),
    "Tree_Leafy_A": (lambda b, r, low: leafy(b, r, 4.9, 1.45, low), True),
    "Tree_Leafy_B": (lambda b, r, low: leafy(b, r, 5.8, 1.7, low), True),
    "Tree_Fruit": (lambda b, r, low: leafy(b, r, 4.1, 1.3, low, True), True),
    "Tree_Bare_A": (lambda b, r, low: bare(b, r, 5.0, low), True),
    "Tree_Bare_B": (lambda b, r, low: bare(b, r, 4.2, low), True),
    "Tree_Stump": (lambda b, r, low: stump(b, r), False),
    "Rock_A": (lambda b, r, low: rock(b, r, (.72, .6, .5), False), False),
    "Rock_B": (lambda b, r, low: rock(b, r, (.6, .74, .66), True), False),
    "Rock_C": (lambda b, r, low: rock(b, r, (.85, .62, .4), False), False),
    "Bush_Dry_A": (lambda b, r, low: bush(b, r, 22, .8), False),
    "Bush_Dry_B": (lambda b, r, low: bush(b, r, 17, .62), False),
    "Wreck_Car": (lambda b, r, low: wreck(b, r), False),
    "Workbench": (lambda b, r, low: workbench(b, r), False),
}


def make(name, function, material, *extra):
    builder = Builder()
    function(builder, seeded(name), *extra)
    return builder.build(name, material)
