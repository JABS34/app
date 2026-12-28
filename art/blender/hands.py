"""
What is seen of the survivor in first person: two gloves without fingertips, two sleeves and a bow whose string moves.

Everything is written in the axes of the game: X to the right, Y along what the hand holds and Z where the knuckles
point. The palm of the right hand looks to its left, and the forearm leaves towards -Z. The left hand is the same
seen in a mirror, but it is modelled again, so that no face ends up inside out.
"""
import math
from mathutils import Vector

GLOVE, SEAM, SKIN, NAIL = "leather", "leather_dark", "skin", "paper"
# How far each joint of a finger bends, in degrees, from the knuckle to the tip.
CLOSED, LOOSE, TIGHT = (76, 84, 30), (24, 34, 22), (84, 104, 62)
# Height of each finger, its thickness and its length compared with the longest, from the first to the smallest.
FINGERS = ((.0365, 1.0, .96), (.0122, 1.03, 1.03), (-.0122, 1.0, .98), (-.0352, .9, .84))
WRIST = (.004, -.004, -.082)


def tube(b, rings, tiles, up, sides=8, box=1.0, caps=True):
    """A skin over (centre, half its height, half its thickness). `up` stays up along the whole way, so a finger never twists."""
    centres = [Vector(ring[0]) for ring in rings]
    ids = []
    for i, (_, tall, wide) in enumerate(rings):
        along = (centres[min(i + 1, len(rings) - 1)] - centres[max(i - 1, 0)]).normalized()
        u = (Vector(up) - along * along.dot(Vector(up))).normalized()
        v = along.cross(u)
        ring = []
        for s in range(sides):
            angle = 2 * math.pi * (s + .5) / sides
            c, d = math.cos(angle), math.sin(angle)
            c, d = math.copysign(abs(c) ** box, c), math.copysign(abs(d) ** box, d)
            ring.append(b.vert(centres[i] + u * (c * tall) + v * (d * wide)))
        ids.append(ring)
    for i in range(len(ids) - 1):
        tile = tiles[min(i, len(tiles) - 1)] if isinstance(tiles, (list, tuple)) else tiles
        for s in range(sides):
            n = (s + 1) % sides
            u0, u1, v0, v1 = s / sides, (s + 1) / sides, i / (len(ids) - 1), (i + 1) / (len(ids) - 1)
            b.face((ids[i][s], ids[i][n], ids[i + 1][n], ids[i + 1][s]), tile, [(u0, v0), (u1, v0), (u1, v1), (u0, v1)])
    if caps:
        circle = [(.5 + .5 * math.cos(2 * math.pi * s / sides), .5 + .5 * math.sin(2 * math.pi * s / sides)) for s in range(sides)]
        first, last = (tiles[0], tiles[-1]) if isinstance(tiles, (list, tuple)) else (tiles, tiles)
        b.face(list(reversed(ids[0])), first, list(reversed(circle)))
        b.face(ids[-1], last, circle)


def axes(side):
    """From the axes of the game to those of Blender, for the right hand (1) or the left one (-1)."""
    return lambda x, y, z: Vector((-x * side, -z, y))


def finger(b, at, height, thick, long, bends):
    """From its knuckle to its tip: glove as far as the first joint, and then skin."""
    r, angle = .0128 * thick, 0.0
    x, z = .030, .036
    path = [(x + .004, z - .022, 1.02), (x, z, 1.14)]
    for length, bend in zip((.056 * long, .036 * long, .025 * long), bends):
        angle += math.radians(bend)
        step = (-math.sin(angle) * length, math.cos(angle) * length)
        path += [(x + step[0] * .5, z + step[1] * .5, .98), (x + step[0], z + step[1], 1.03)]
        x, z = x + step[0], z + step[1]
    path[-1] = (path[-1][0], path[-1][1], .74)
    end = path[-1][0] - math.sin(angle) * .005, path[-1][1] + math.cos(angle) * .005
    up = Vector((0, 0, 1))
    # The hem of the glove is a little wider than the finger that comes out of it.
    cover = path[:3]
    b.smooth = True
    tube(b, [(at(px, height, pz), r * k * 1.10, r * k * 1.14) for px, pz, k in cover], GLOVE, up, 8)
    hem = ((path[2][0] * .8 + path[3][0] * .2, path[2][1] * .8 + path[3][1] * .2), path[2])
    tube(b, [(at(px, height, pz), r * 1.2, r * 1.24) for px, pz in ((hem[1][0], hem[1][1]), hem[0])], SEAM, up, 8)
    tube(b, [(at(px, height, pz), r * k, r * k * .98) for px, pz, k in path[2:]] + [(at(end[0], height, end[1]), r * .36, r * .36)], SKIN, up, 8)
    b.smooth = False
    return path


def hand(b, side, bends, thumb):
    at, up = axes(side), Vector((0, 0, 1))
    b.smooth = True
    # The back of the hand, from the wrist to the knuckles, wide and flat.
    tube(b, [(at(*WRIST), .031, .025), (at(.010, -.002, -.060), .037, .027), (at(.018, .0, -.032), .046, .025), (at(.024, .001, -.004), .0495, .0215),
             (at(.029, .001, .022), .0495, .0185), (at(.030, .001, .038), .046, .013)], GLOVE, up, 12, .8)
    # The palm and the root of the thumb.
    tube(b, [(at(-.002, -.004, -.066), .027, .018), (at(.000, -.006, -.040), .038, .022), (at(.002, -.004, -.014), .040, .017), (at(.006, -.002, .010), .036, .010)], GLOVE, up, 10, .85)
    for height, thick, long in FINGERS:
        finger(b, at, height, thick, long, bends)
        # A stitched ridge over each knuckle.
        b.smooth = True
        tube(b, [(at(.0445, height, .010), .0052 * thick, .0035), (at(.0475, height, .026), .0098 * thick, .0062), (at(.0425, height, .044), .0086 * thick, .006), (at(.032, height, .053), .004, .003)], SEAM, up, 6)
    # The thumb: glove at its root, skin at its tip and a nail that catches the light.
    b.smooth = True
    points = [(at(*p), r, r * .96) for p, r in thumb]
    way = (points[-1][0] - points[1][0]).normalized()
    across = Vector((1, 0, 0)) if abs(way.x) < .8 else Vector((0, 1, 0))
    tube(b, [(p, r * 1.1, w * 1.1) for p, r, w in points[:3]], GLOVE, across, 8)
    tube(b, [(points[2][0], points[2][1] * 1.2, points[2][2] * 1.2), (points[2][0].lerp(points[3][0], .28), points[2][1] * 1.17, points[2][2] * 1.17)], SEAM, across, 8)
    tube(b, points[2:], SKIN, across, 8)
    # The glove ends in a wide hem with a strap, inside the sleeve.
    tube(b, [(at(.002, -.005, -.112), .0335, .030), (at(.002, -.005, -.098), .036, .0325), (at(.004, -.004, -.080), .0345, .029)], [SEAM, SEAM], up, 12, .9)
    tube(b, [(at(.003, -.0045, -.090), .038, .034), (at(.004, -.004, -.076), .0375, .0325)], "canvas_dark", up, 12, .9)
    b.smooth = False
    b.box(at(.038, .006, -.082), (.007, .017, .026), "metal_light", (0, 0, 0))


# Over the first two fingers, as when somebody holds a tool in earnest.
OVER = [((.002, .030, -.052), .0175), ((-.024, .040, -.026), .0178), ((-.047, .036, .000), .0152), ((-.0555, .025, .024), .0142), ((-.051, .012, .043), .0118), ((-.046, .007, .050), .005)]
# Apart from the others, ready to take something.
APART = [((.002, .030, -.052), .0175), ((-.018, .047, -.030), .0178), ((-.036, .057, -.006), .0152), ((-.046, .061, .020), .0142), ((-.049, .060, .042), .0116), ((-.049, .059, .050), .005)]


# A fist with nothing inside, with the thumb across the fingers.
ACROSS = [((.002, .030, -.052), .0175), ((-.020, .036, -.022), .0178), ((-.0345, .026, .008), .0152), ((-.0370, .010, .026), .0142), ((-.0360, -.006, .034), .0118), ((-.034, -.011, .037), .005)]


def fist(side):
    return lambda b, rng: hand(b, side, CLOSED, OVER)


def bare_fist(side):
    return lambda b, rng: hand(b, side, TIGHT, ACROSS)


def open_hand(side):
    return lambda b, rng: hand(b, side, LOOSE, APART)


def sleeve(side):
    """From the wrist to beyond the elbow. It is longer than an arm: its end is never on the screen."""
    def make(b, rng):
        at, up = axes(side), Vector((0, 0, 1))
        b.smooth = True
        folds = [(.000, .0520), (.030, .0535), (.052, .0590), (.075, .0555), (.105, .0610), (.135, .0580), (.175, .0650), (.215, .0635), (.260, .0705), (.330, .0720), (.420, .0760), (.520, .0780), (.640, .0800)]
        rings = [(at(math.sin(i * 2.1) * .003, math.cos(i * 1.7) * .003 - z * .02, -.030 - z), r * (1 + .02 * math.sin(i * 2.6)), r) for i, (z, r) in enumerate(folds)]
        tube(b, rings, ["jacket"] * 6 + ["jacket", "jacket", "jacket", "jacket_dark"], up, 14)
        # A thick turned-up cuff. Inside there is only darkness, so nobody sees an empty sleeve.
        tube(b, [(at(0, 0, -.052), .0575, .0575), (at(0, 0, -.040), .0605, .0605), (at(0, 0, -.004), .0590, .0590), (at(0, 0, .006), .0550, .0550), (at(0, 0, .002), .0455, .0455), (at(0, 0, -.022), .0420, .0420)],
             ["jacket_light", "jacket_light", "jacket_light", "jacket_dark", "rubber"], up, 14)
        b.smooth = False
        # A seam along the outer side and a patch: this jacket has already been mended once.
        for i in range(7):
            b.box(at(.0585 + i * .0016, .004, -.082 - i * .030), (.004, .017, .0035), "jacket_light", (0, 0, 0))
        if side < 0:
            clock(b, at)
    return make


def clock(b, at):
    """The old watch on the left wrist, over the cuff."""
    up = Vector((0, 0, 1))
    b.smooth = True
    tube(b, [(at(0, 0, -.036), .0625, .0625), (at(0, 0, -.012), .0620, .0620)], "leather_dark", up, 14)
    face = at(.020, .0585, -.024)
    way = Vector((face.x, 0, face.z)).normalized()
    side = Vector((0, 1, 0))
    tube(b, [(face - way * .004, .0185, .0185), (face + way * .007, .0185, .0185), (face + way * .009, .0165, .0165)], ["metal_mid", "metal_light"], side, 12)
    tube(b, [(face + way * .0088, .0145, .0145), (face + way * .0098, .0145, .0145)], "paper", side, 12)
    b.smooth = False
    for angle, long in ((.5, .011), (2.2, .008)):
        hand_way = side * math.cos(angle) + way.cross(side) * math.sin(angle)
        middle = face + way * .0104 + hand_way * long * .5
        tube(b, [(middle - hand_way * long * .5, .0012, .0008), (middle + hand_way * long * .5, .0008, .0008)], "rubber", way, 4)


def bow(b, rng):
    """The same bow of the backpack without its string, held by the middle."""
    points = [(-.02, -.56), (.03, -.46), (-.03, -.36), (-.09, -.24), (-.125, -.11), (-.13, 0), (-.125, .11), (-.09, .24), (-.03, .36), (.03, .46), (-.02, .56)]
    b.smooth = True
    tube(b, [((0, y + .13, z), .014 + .012 * (1 - abs(z) / .56), .013 + .013 * (1 - abs(z) / .56)) for y, z in points], ["wood_mid", "wood_light", "wood_light", "wood_light", "leather", "leather", "wood_light", "wood_light", "wood_light", "wood_mid"], (1, 0, 0), 8)
    for z in (-.10, .10, -.40, .40):
        y = -.126 if abs(z) < .2 else -.004
        tube(b, [((0, y + .13, z - .012), .031 if abs(z) < .2 else .021, .031 if abs(z) < .2 else .021), ((0, y + .13, z + .012), .031 if abs(z) < .2 else .021, .031 if abs(z) < .2 else .021)], "rope", (1, 0, 0), 8)
    b.smooth = False


def string(b, rng):
    """One metre of string, that the game stretches between two points."""
    b.tube((0, 0, 0), (0, 0, 1), .0032, .0032, "paper", 4)


def arrow(b, rng):
    """One arrow, with its notch in the origin and its point ahead."""
    b.smooth = True
    b.tube((0, 0, 0), (0, -.70, 0), .0062, .0062, "wood_light", 6)
    b.smooth = False
    b.loft([((0, -.69, 0), .0150, .0058, None), ((0, -.715, 0), .0165, .0062, None), ((0, -.775, 0), .001, .001, None)], "metal_light", 4)
    b.tube((0, -.665, 0), (0, -.695, 0), .0088, .0088, "rope", 6)
    for turn, tile in ((90, "scarf"), (210, "rag_red"), (330, "rag_red")):
        a = math.radians(turn)
        way = Vector((math.cos(a), 0, math.sin(a)))
        base = Vector((0, -.045, 0))
        ids = [b.vert(p) for p in (base + way * .005, base + way * .026 + Vector((0, .012, 0)), base + way * .026 + Vector((0, -.055, 0)), base + way * .005 + Vector((0, -.105, 0)))]
        b.face(ids, tile)
        b.face(list(reversed(ids)), tile)


HANDS = {
    "Hands_FistR": fist(1), "Hands_FistL": fist(-1), "Hands_BareR": bare_fist(1), "Hands_BareL": bare_fist(-1), "Hands_OpenR": open_hand(1), "Hands_OpenL": open_hand(-1),
    "Hands_SleeveR": sleeve(1), "Hands_SleeveL": sleeve(-1), "Hands_Bow": bow, "Hands_String": string, "Hands_Arrow": arrow,
}
