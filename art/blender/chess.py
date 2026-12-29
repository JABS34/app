"""
The chess set of the campfire: one side is carved in birch and the other is what the fire left, charcoal with embers still
alive. Both share the same foot and the same rings, so that they read as a single set. A square of the board is a metre;
the game makes them as small as it needs. Metres, Z up, and the front looks at -Y.
"""
import math
import bpy
from hub import TAU, hoop
from nature import around, mushrooms

SQUARE, HALF = 1.0, 4.0
# What each side is made of: body, its rings, and what shines or stands out on it.
WOODS = {"Light": ("bone", "wood_light", "label"), "Dark": ("rubber", "wood_burnt", "ember")}


def turned(b, profile, tile, sides=18):
    """Something made on a lathe: (height, radius) from the foot to the top."""
    b.loft([((0, 0, z), r, r, None) for z, r in profile], tile, sides)


def foot(b, woods):
    """The same for all of them: wide, so that they stand firm, and with a ring of the other colour."""
    body, ring, spark = woods
    turned(b, [(0, .35), (.03, .385), (.1, .39), (.15, .36), (.17, .33)], body)
    turned(b, [(.165, .325), (.185, .34), (.215, .34), (.235, .32)], spark)
    turned(b, [(.23, .31), (.27, .32), (.31, .27)], body)


def collar(b, z, radius, woods):
    turned(b, [(z, radius * .8), (z + .02, radius), (z + .055, radius), (z + .075, radius * .78)], woods[1])


def pawn(b, rng, side):
    woods = WOODS[side]
    b.smooth = True
    foot(b, woods)
    turned(b, [(.3, .25), (.38, .17), (.48, .135), (.56, .13)], woods[0])
    collar(b, .54, .2, woods)
    turned(b, [(.6, .1), (.64, .165), (.71, .205), (.78, .205), (.85, .165), (.9, .09), (.915, .02)], woods[0])


def rook(b, rng, side):
    woods = WOODS[side]
    b.smooth = True
    foot(b, woods)
    turned(b, [(.3, .28), (.38, .225), (.55, .205), (.68, .215)], woods[0])
    collar(b, .66, .28, woods)
    turned(b, [(.72, .22), (.76, .285), (.88, .295), (.885, .2), (.84, .19), (.835, .01)], woods[0])
    b.smooth = False
    for i in range(6):
        angle = TAU * (i + .5) / 6
        with b.at((math.cos(angle) * .245, math.sin(angle) * .245, .935), math.degrees(angle)):
            b.box((0, 0, 0), (.1, .16, .13), woods[0], taper=.94)
    turned(b, [(.836, .17), (.85, .17), (.852, .01)], woods[2], 12)


def bishop(b, rng, side):
    woods = WOODS[side]
    b.smooth = True
    foot(b, woods)
    turned(b, [(.3, .25), (.4, .165), (.55, .13), (.7, .13)], woods[0])
    collar(b, .68, .215, woods)
    turned(b, [(.745, .1), (.78, .16), (.86, .205), (.94, .195), (1.04, .14), (1.12, .07), (1.14, .035)], woods[0])
    turned(b, [(1.12, .03), (1.15, .058), (1.185, .058), (1.215, .02)], woods[2], 10)
    # The cut of the mitre.
    b.smooth = False
    b.box((.1, -.135, .985), (.04, .2, .2), woods[2], (0, 32, 0))


def queen(b, rng, side):
    woods = WOODS[side]
    b.smooth = True
    foot(b, woods)
    turned(b, [(.3, .27), (.42, .185), (.62, .145), (.84, .15)], woods[0])
    collar(b, .82, .24, woods)
    turned(b, [(.885, .13), (.93, .17), (1.05, .215), (1.13, .265), (1.14, .2), (1.09, .15), (1.085, .01)], woods[0])
    for i in range(8):
        x, y, _ = around(TAU * i / 8, .238)
        b.loft([((x, y, z), r, r, None) for z, r in ((1.115, .02), (1.14, .045), (1.175, .045), (1.2, .015))], woods[2], 7)
    turned(b, [(1.08, .13), (1.17, .12), (1.24, .06)], woods[0], 14)
    turned(b, [(1.225, .035), (1.26, .072), (1.305, .072), (1.345, .02)], woods[2], 10)


def king(b, rng, side):
    woods = WOODS[side]
    b.smooth = True
    foot(b, woods)
    turned(b, [(.3, .28), (.42, .2), (.64, .16), (.9, .165)], woods[0])
    collar(b, .88, .255, woods)
    turned(b, [(.945, .15), (.99, .18), (1.14, .235), (1.2, .245), (1.235, .2), (1.29, .09), (1.3, .02)], woods[0])
    hoop(b, (0, 0, 1.175), .238, .022, woods[2], 18, 6)
    b.smooth = False
    b.box((0, 0, 1.415), (.075, .06, .27), woods[2], taper=1.15)
    b.box((0, 0, 1.44), (.2, .058, .07), woods[2])


# The head of a horse from the side: how far forward and how high, from the chest round to the back of the neck.
HEAD = [(.24, .3), (.255, .42), (.17, .55), (.12, .63), (.2, .655), (.335, .625), (.42, .66), (.435, .745), (.4, .82), (.27, .915), (.17, .99), (.13, 1.06), (.04, 1.1), (-.1, 1.065), (-.215, .95), (-.275, .78), (-.285, .58), (-.265, .4), (-.25, .3)]


def knight(b, rng, side):
    woods = WOODS[side]
    b.smooth = True
    foot(b, woods)
    middle = (.0, .72)
    rows = []
    for x, scale in ((-.165, .5), (-.155, .74), (-.115, .93), (0, 1), (.115, .93), (.155, .74), (.165, .5)):
        rows.append([b.vert((x, -(middle[0] + (f - middle[0]) * scale) if z > .31 else -f * min(1, scale + .12), middle[1] + (z - middle[1]) * scale if z > .31 else .28)) for f, z in HEAD])
    count = len(HEAD)
    for r in range(len(rows) - 1):
        for i in range(count):
            n = (i + 1) % count
            b.face((rows[r][n], rows[r][i], rows[r + 1][i], rows[r + 1][n]), woods[0])
    for row, turn in ((rows[0], 1), (rows[-1], -1)):
        # A fan from the middle: the outline is hollow under the jaw.
        x = b.verts[row[0]].x
        center = b.vert((x, -.0, .74))
        for i in range(count):
            n = (i + 1) % count
            b.face(((row[i], row[n], center) if turn > 0 else (row[n], row[i], center)), woods[0])
    # Ears, eyes and nostrils.
    b.smooth = False
    for s in (-1, 1):
        b.loft([((s * .075, -.03, 1.04), .05, .035, None), ((s * .085, -.035, 1.13), .034, .024, None), ((s * .08, -.06, 1.2), .004, .004, None)], woods[0], 6)
        b.blob((s * .118, -.175, .9), (.026, .036, .036), woods[2], rng, 0, 1)
        b.blob((s * .1, -.385, .735), (.02, .024, .024), woods[1], rng, 0, 0)
    # The mane, cut short, all along the neck.
    for k in range(8):
        t = k / 7
        angle = math.radians(66 - 118 * t)
        f, z = -.02 - .26 * math.cos(angle * .86 - .16), .74 + .33 * math.sin(angle)
        b.box((0, -f, z), (.085, .1, .13), woods[1], (math.degrees(-angle) + 6, 0, 0), taper=.8)


def board(b, rng):
    """Sixty-four squares let into a thick frame, with its corners rounded and a line of embers around the squares."""
    top = .0
    for file in range(8):
        for rank in range(8):
            x, y = file - 3.5, rank - 3.5
            pale = (file + rank) % 2 == 1
            # In Unity the light side is nearer to the camera, at -Z, which here is the front: -Y.
            shift = rng.uniform(0, .35)
            ids = [b.vert((x + sx * .5, y + sy * .5, top)) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
            b.face(ids, "wood_light" if pale else "wood_dark", [(shift, .08), (shift + .62, .08), (shift + .62, .92), (shift, .92)])
    # The line that shines a little: it says where the board ends, even at night.
    for turn in range(4):
        with b.at((0, 0, 0), turn * 90):
            b.box((0, -HALF - .035, -.02), (8.14, .07, .07), "label")
    outer, inner, low = HALF + .62, HALF + .07, -.42

    def corner(reach, round_, z, points=5):
        ring = []
        for quarter in range(4):
            cx, cy = ((1, 1), (-1, 1), (-1, -1), (1, -1))[quarter]
            for k in range(points):
                angle = math.radians(quarter * 90 + 90 * k / (points - 1))
                ring.append(b.vert((cx * (reach - round_) + math.cos(angle) * round_, cy * (reach - round_) + math.sin(angle) * round_, z)))
        return ring

    b.smooth = True
    rings = [corner(inner, .02, .012), corner(inner + .06, .1, .04), corner(outer - .1, .34, .05), corner(outer, .42, -.03), corner(outer, .42, low + .1), corner(outer - .12, .34, low)]
    for low_ring, high_ring in zip(rings[1:], rings[:-1]):
        for i in range(len(low_ring)):
            n = (i + 1) % len(low_ring)
            b.face((low_ring[i], low_ring[n], high_ring[n], high_ring[i]), "wood_burnt")
    b.smooth = False
    # The names of the files and of the ranks, for whoever sits on each side.
    for turn in (0, 180):
        with b.at((0, 0, 0), turn):
            for i in range(8):
                engrave(b, "abcdefgh"[i if turn == 180 else 7 - i], (i - 3.5, -HALF - .34, .053), .3)
                engrave(b, str(i + 1 if turn == 180 else 8 - i), (-HALF - .34, i - 3.5, .053), .3)


def engrave(b, text, center, size):
    """A letter lying on the wood, painted in the light colour. It is read from the front."""
    curve = bpy.data.curves.new("letter", "FONT")
    curve.body, curve.size, curve.resolution_u = text, size, 2
    item = bpy.data.objects.new("letter", curve)
    bpy.context.scene.collection.objects.link(item)
    mesh = item.to_mesh()
    middle = [(min(v.co[k] for v in mesh.vertices) + max(v.co[k] for v in mesh.vertices)) / 2 for k in (0, 1)]
    ids = [b.vert((center[0] + v.co.x - middle[0], center[1] + v.co.y - middle[1], center[2])) for v in mesh.vertices]
    for face in mesh.polygons:
        b.face([ids[i] for i in face.vertices], "wood_end", [(.5, .5)] * len(face.vertices))
    item.to_mesh_clear()
    bpy.data.objects.remove(item)
    bpy.data.curves.remove(curve)


def table(b, rng):
    """The stump of a very old tree, on which the board lies. Its top is at zero."""
    # The mushrooms go first: their shade would darken whatever is already there. They shine in the dark.
    for angle, away, size in ((48, 5.9, 1.9), (140, 6.0, 1.5), (128, 5.6, 1.0), (318, 5.95, 1.4)):
        x, y, _ = around(math.radians(angle), away)
        with b.at((x, y, 0)):
            mushrooms(b, rng, "spore", 3, size)
    sides, reach = 40, 6.6
    wave = [1 + .035 * math.sin(3 * TAU * i / sides + 1) + .03 * math.sin(7 * TAU * i / sides) + rng.uniform(-.012, .012) for i in range(sides)]
    rows = []
    for z, r in ((0, .97), (-.14, 1), (-1.4, .98), (-3.4, 1.03), (-5.2, 1.22), (-6.6, 1.55)):
        rows.append([b.vert((*around(TAU * i / sides, reach * r * (1 + (wave[i] - 1) * (1 + max(0, -z - 2) * .35)))[:2], z + (rng.uniform(-.03, .03) if z == 0 else 0))) for i in range(sides)])
    b.smooth = True
    for r in range(len(rows) - 1):
        for i in range(sides):
            n = (i + 1) % sides
            v0, v1 = r * .2, r * .2 + .2
            b.face((rows[r + 1][i], rows[r + 1][n], rows[r][n], rows[r][i]), "bark_pine", [(i % 4 / 4, v0), (i % 4 / 4 + .25, v0), (i % 4 / 4 + .25, v1), (i % 4 / 4, v1)])
    b.smooth = False
    b.face(rows[0], "wood_end", [(.5 + .5 * math.cos(TAU * i / sides), .5 + .5 * math.sin(TAU * i / sides)) for i in range(sides)])
    # Moss on its edge.
    for angle, size in ((25, .9), (70, .6), (118, 1.0), (160, .7), (205, .8), (300, .55), (335, .9)):
        x, y, _ = around(math.radians(angle), reach * .97)
        b.blob((x, y, -.08), (size, size * .8, .22), ("leaf_dark", "moss", "moss"), rng, .2, 1)


PLACES = {"Chess_Board": board, "Chess_Table": table}
for _side in WOODS:
    for _name, _make in (("Pawn", pawn), ("Knight", knight), ("Bishop", bishop), ("Rook", rook), ("Queen", queen), ("King", king)):
        PLACES["Chess_%s_%s" % (_side, _name)] = lambda b, rng, make=_make, side=_side: make(b, rng, side)
