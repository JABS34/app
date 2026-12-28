"""Paints the shared colour atlas used by every BERNEOX model, and that of the road of the piano (original, procedural)."""
import math
import numpy as np
from PIL import Image, ImageFilter

COLUMNS, ROWS = 16, 8
TILE = 128
WIDTH, HEIGHT = COLUMNS * TILE, ROWS * TILE

# name: (base colour, pattern, contrast)
TILES = [
    # Wood, bark and rope
    ("wood_light", "#A97848", "plank", .20), ("wood_mid", "#86593A", "plank", .22), ("wood_dark", "#5C3C29", "plank", .24), ("wood_end", "#C29562", "rings", .22),
    ("wood_grey", "#857B70", "plank", .24), ("wood_red", "#8E3B33", "plank", .22), ("wood_blue", "#4E7186", "plank", .22), ("wood_white", "#C9C2B4", "plank", .18),
    ("wood_green", "#5B7556", "plank", .22), ("bark_pine", "#6A4835", "bark", .34), ("bark_grey", "#7A7068", "bark", .30), ("bark_dark", "#47332B", "bark", .32),
    ("bark_birch", "#E4DDD0", "birch", .30), ("rope", "#BFA26E", "weave", .22), ("log_side", "#7A5338", "bark", .22), ("wood_burnt", "#2F2624", "plank", .30),
    # Foliage
    ("pine_dark", "#1F4C3D", "needles", .15), ("pine_mid", "#2F6A50", "needles", .15), ("pine_light", "#437F5B", "needles", .15), ("pine_tip", "#669A63", "needles", .14),
    ("leaf_dark", "#3A6230", "leaves", .13), ("leaf_mid", "#558A3E", "leaves", .13), ("leaf_light", "#7FB04C", "leaves", .13), ("leaf_tip", "#B4CC62", "leaves", .13),
    ("gold_dark", "#9A6326", "leaves", .13), ("gold_mid", "#CC8E32", "leaves", .13), ("gold_light", "#E9B94F", "leaves", .13), ("red_dark", "#8B3527", "leaves", .13),
    ("red_mid", "#C2532F", "leaves", .13), ("red_light", "#E27F45", "leaves", .13), ("dry_grass", "#B89D5C", "needles", .24), ("moss", "#6C8E4A", "leaves", .18),
    # Ground plants
    ("grass_dark", "#3F6B34", "blade", .18), ("grass_mid", "#5E9440", "blade", .18), ("grass_light", "#8DBA55", "blade", .18), ("fern", "#4F8C46", "blade", .22),
    ("petal_white", "#F3EEDF", "soft", .06), ("petal_violet", "#9B73E0", "soft", .08), ("petal_yellow", "#F2C744", "soft", .08), ("petal_red", "#D9493E", "soft", .08),
    ("cap_red", "#C93B32", "dots", .10), ("cap_brown", "#A8713F", "soft", .14), ("stem", "#E9DDC2", "soft", .10), ("spore", "#73F0C6", "soft", .04),
    ("reed", "#7C8F4B", "blade", .22), ("lily", "#4F9354", "leaves", .20), ("pumpkin", "#DE7F2B", "blade", .16), ("hay", "#D3AE58", "needles", .30),
    # Stone, soil, metal
    ("stone_dark", "#5F616E", "stone", .20), ("stone_mid", "#83858F", "stone", .20), ("stone_light", "#A9AAB0", "stone", .18), ("dirt", "#5A463A", "stone", .22),
    ("cobble", "#77747A", "cobble", .26), ("brick", "#99523F", "brick", .26), ("plaster", "#CDBFA3", "plaster", .16), ("concrete", "#9C9B97", "plaster", .16),
    ("metal_dark", "#434957", "brushed", .14), ("metal_mid", "#7F8796", "brushed", .14), ("metal_light", "#C3CBD6", "brushed", .12), ("rust", "#97552F", "stone", .34),
    ("tin", "#8B9AA0", "ribs", .22), ("tin_rust", "#8D6045", "ribs", .28), ("shingle", "#6B4A3A", "shingle", .28), ("shingle_blue", "#4B5C75", "shingle", .26),
    # People
    ("skin", "#D39A74", "soft", .05), ("skin_shade", "#B37B59", "soft", .05), ("flesh", "#7F8E72", "stone", .14), ("flesh_dark", "#4F5E49", "stone", .18),
    ("flesh_blue", "#72838C", "stone", .14), ("flesh_pale", "#A6A68D", "stone", .14), ("bone", "#E3D8BC", "soft", .12), ("wound", "#3A1D22", "stone", .20),
    ("hair", "#34272A", "needles", .22), ("hair_grey", "#8C877F", "needles", .22), ("hair_red", "#9A4B28", "needles", .22), ("eye", "#F7F3EA", "soft", .02),
    ("jacket", "#7C53DB", "cloth", .10), ("jacket_dark", "#5437A6", "cloth", .12), ("jacket_light", "#9B78EE", "cloth", .08), ("denim", "#465E88", "cloth", .14),
    # Cloth
    ("denim_dark", "#2F3F61", "cloth", .16), ("leather", "#8A5936", "soft", .16), ("leather_dark", "#553626", "soft", .16), ("canvas", "#B09D6B", "cloth", .14),
    ("canvas_dark", "#80724D", "cloth", .16), ("rag_grey", "#7D7D83", "cloth", .22), ("rag_brown", "#7A5F48", "cloth", .24), ("rag_teal", "#45787A", "cloth", .22),
    ("rag_red", "#9B4043", "cloth", .22), ("plaid", "#A8372F", "plaid", .30), ("plaid_green", "#4B7142", "plaid", .30), ("overall", "#4A6489", "cloth", .20),
    ("uniform", "#7A7345", "cloth", .16), ("bandage", "#D8CCB0", "bands", .20), ("scarf", "#F0AC4B", "cloth", .12), ("beanie", "#2FA096", "cloth", .16),
    # Animals and small things
    ("fur_deer", "#A9713F", "fur", .20), ("fur_deer_dark", "#7A4C2B", "fur", .22), ("fur_cream", "#E8D6B0", "fur", .14), ("fur_fox", "#D9702C", "fur", .20),
    ("fur_grey", "#918A84", "fur", .22), ("fur_brown", "#8A6A4E", "fur", .22), ("feather", "#2C2B38", "feather", .28), ("feather_owl", "#8E6E4C", "feather", .32),
    ("rubber", "#2B2B31", "soft", .14), ("glass", "#2E4C61", "glass", .16), ("label", "#D25C42", "label", .10), ("paper", "#EADFC6", "soft", .08),
    ("paint", "#B5533C", "stone", .20), ("paint_burnt", "#443835", "stone", .28), ("paint_teal", "#3F8C8A", "stone", .16), ("paint_yellow", "#E0A93A", "stone", .16),
    # Things that shine
    ("lantern", "#FFC46B", "soft", .03), ("eye_glow", "#FF8A2E", "soft", .02), ("eye_green", "#B9F25A", "soft", .02), ("window", "#FFBE63", "window", .10),
    ("ember", "#FF7A33", "stone", .40), ("flame", "#FFB13D", "soft", .20), ("apple", "#D23A3F", "soft", .08), ("apple_green", "#9CC24E", "soft", .10),
    ("sac", "#8FA82C", "dots", .30), ("fire", "#FFA336", "fire", .06),
]

# The road of the piano has a sheet of its own: it is only read when somebody plays, and its colours are livelier.
AGAIN = ("bark_pine", "bark_dark", "pine_dark", "pine_mid", "pine_light", "pine_tip", "leaf_dark", "leaf_mid", "leaf_light", "leaf_tip", "grass_dark", "grass_mid", "grass_light",
         "fern", "stone_dark", "stone_mid", "stone_light", "moss", "wood_dark", "wood_mid", "metal_dark", "metal_light", "lantern", "cap_red", "stem")
ROAD_TILES = [tile for tile in TILES if tile[0] in AGAIN] + [
    # The city
    ("asphalt", "#30344A", "stone", .14), ("pavement", "#7C7F92", "cobble", .16), ("facade_blue", "#3A4A78", "facade", .10), ("facade_plum", "#5B3E70", "facade", .10),
    ("facade_teal", "#2C5F70", "facade", .10), ("neon_pink", "#FF5AA8", "soft", .03), ("neon_cyan", "#46E3FF", "soft", .03), ("roof", "#454C68", "plaster", .14),
    # The mountains
    ("snow", "#F2F7FF", "soft", .05), ("snow_shade", "#BCD0EC", "soft", .08), ("ice", "#8AD2F2", "glass", .16),
    # The trees in bloom
    ("bloom_dark", "#D98E10", "leaves", .13), ("bloom_mid", "#F5B916", "leaves", .13), ("bloom_light", "#FFD63C", "leaves", .12), ("bloom_tip", "#FFEE86", "leaves", .10),
    ("meadow", "#93BF56", "needles", .16),
    # The canyon
    ("sand", "#E3A569", "stone", .10), ("sand_light", "#F5CB92", "stone", .08), ("rock_red", "#B34C2C", "stone", .18), ("rock_orange", "#DB7A40", "stone", .16),
    ("rock_cream", "#F0BA82", "stone", .14), ("cactus", "#4E9158", "blade", .20),
    # The sea, over it and under it
    ("bridge", "#DB4A38", "plaster", .10), ("white", "#F6F3EC", "plaster", .06), ("seabed", "#7FC4B4", "stone", .12), ("coral_pink", "#FF6E92", "dots", .10),
    ("coral_orange", "#FF9A4A", "dots", .10), ("coral_violet", "#9E70FF", "dots", .10), ("kelp", "#2E9C72", "blade", .18), ("glow_aqua", "#74FFE8", "soft", .03), ("fish_blue", "#2F80FF", "soft", .08),
    # The stars
    ("cloud", "#BFA8FF", "soft", .06), ("cloud_light", "#FFDDF6", "soft", .04), ("crystal", "#8CE6FF", "glass", .10), ("star_gold", "#FFE07A", "soft", .03),
    ("planet", "#F08C6C", "bands", .16), ("isle", "#5D4B96", "stone", .18),
    # The gates between one landscape and the next
    ("ivory", "#FFF6E2", "soft", .03), ("ebony", "#1B1724", "soft", .10),
]


class Sheet:
    """A picture divided into tiles, and where each one is."""

    def __init__(self, tiles, columns, rows):
        assert len(tiles) <= columns * rows, len(tiles)
        self.tiles, self.columns, self.rows = tiles, columns, rows
        self.index = {name: i for i, (name, *_rest) in enumerate(tiles)}


PROPS, ROAD = Sheet(TILES, COLUMNS, ROWS), Sheet(ROAD_TILES, 8, 8)
EMISSIVE = {"neon_pink": 1.0, "neon_cyan": 1.0, "glow_aqua": 1.0, "crystal": .55, "star_gold": 1.0, "lantern": 1.0, "eye_glow": 1.0, "eye_green": 1.0, "window": .8, "ember": 1.0, "flame": 1.0, "spore": .8, "sac": .5, "fire": 1.0}
# From the root of a tongue of fire to its tip.
FIRE = ("#FFF2BC", "#FFD863", "#FFA636", "#F76A2B", "#C93C20")


def noise(rng, cells, size=TILE):
    small = rng.random((cells[1], cells[0]))
    image = Image.fromarray((small * 255).astype("uint8")).resize((size, size), Image.BICUBIC)
    return np.asarray(image, dtype=float) / 255 - .5


def pattern(kind, rng):
    y, x = np.mgrid[0:TILE, 0:TILE] / TILE
    fine = noise(rng, (48, 48)) * .35
    if kind == "plank":     # grain along x, four boards
        board = np.floor(y * 4)
        value = noise(rng, (5, 60)) + .35 * np.take(rng.random(4) - .5, board.astype(int))
        value[np.abs((y * 4) % 1) < .07] -= .9
        return value + fine * .4
    if kind == "bark":
        return noise(rng, (26, 5)) * 1.5 + fine
    if kind == "rings":
        r = np.hypot(x - .5, y - .5)
        return np.sin(r * 62 + noise(rng, (4, 4)) * 4) * .45 - r * .5
    if kind == "needles":
        return noise(rng, (40, 7)) * 1.3 + fine
    if kind == "leaves":
        return noise(rng, (9, 9)) * 1.2 + noise(rng, (26, 26)) * .7 + fine
    if kind == "stone":
        return noise(rng, (6, 6)) * .9 + noise(rng, (22, 22)) * .7 + fine
    if kind == "brushed":
        return noise(rng, (4, 50)) + fine * .4
    if kind == "cloth":
        weave = np.sin(x * TILE * 1.57) * np.sin(y * TILE * 1.57) * .25
        return noise(rng, (5, 5)) + weave + fine * .4
    if kind == "weave":
        return np.sin((x + y) * 70) * .5 + fine
    if kind == "birch":     # dark marks across a pale trunk
        value = noise(rng, (6, 6)) * .3 + fine * .5
        for _ in range(16):
            at, left, wide, tall = rng.random(), rng.random(), rng.uniform(.08, .32), rng.uniform(.008, .03)
            value[(np.abs(y - at) < tall * (1 + noise(rng, (20, 3)))) & (np.abs((x - left + .5) % 1 - .5) < wide)] -= 1.35
        return value
    if kind == "blade":     # darker at the base, veins along the leaf
        return (y * -1 + .5) * .9 + noise(rng, (22, 3)) * .7 + fine * .4
    if kind == "dots":
        value = fine * .5
        for _ in range(11):
            value[np.hypot(x - rng.random(), y - rng.random()) < rng.uniform(.035, .075)] = 4.5
        return value
    if kind in ("brick", "cobble"):
        rows = 6 if kind == "brick" else 5
        row = np.floor(y * rows)
        wide = 3 if kind == "brick" else 4
        shifted = x * wide + (row % 2) * .5 + (noise(rng, (5, 5)) * .3 if kind == "cobble" else 0)
        tone = np.take(rng.random(97) - .5, ((np.floor(shifted) % wide) * 7 + row * 13).astype(int) % 97)
        edge = np.minimum(np.minimum((y * rows) % 1, 1 - (y * rows) % 1), np.minimum(shifted % 1, 1 - shifted % 1) * rows / wide * (1.6 if kind == "brick" else 1))
        value = tone * .9 + noise(rng, (18, 18)) * .5
        return np.where(edge < .09, .55 if kind == "brick" else -1.0, value)
    if kind == "plaster":
        return noise(rng, (4, 4)) * 1.1 + noise(rng, (14, 14)) * .5 + fine * .6
    if kind == "ribs":
        return np.sin(x * 2 * np.pi * 8) * .55 + noise(rng, (5, 12)) * .8
    if kind == "shingle":
        row = np.floor(y * 4)
        shifted = x * 4 + (row % 2) * .5
        tone = np.take(rng.random(53) - .5, ((np.floor(shifted) % 4) * 5 + row * 11).astype(int) % 53)
        value = tone + ((y * 4) % 1) * -.7 + .35 + fine
        value[(shifted % 1 < .06) | ((y * 4) % 1 > .92)] -= .8
        return value
    if kind == "plaid":
        bands = ((x * 4) % 1 < .5).astype(float) + ((y * 4) % 1 < .5).astype(float)
        return .5 - bands * .75 + fine * .4
    if kind == "bands":
        return np.where((y * 6 + noise(rng, (4, 4)) * .6) % 1 < .13, -1.1, noise(rng, (6, 6)) * .6)
    if kind == "fur":
        return noise(rng, (34, 9)) * 1.1 + noise(rng, (5, 5)) * .5
    if kind == "feather":
        return np.abs(((y * 7 + np.abs(((x * 4) % 1) - .5)) % 1) - .5) * 1.6 - .5 + fine
    if kind == "glass":
        return np.where((x + y * .6) % .7 < .12, 1.3, 0) + noise(rng, (4, 4)) * .6
    if kind == "window":    # panes with a dark cross and light that fades to the corners
        value = .35 - np.hypot(x - .5, y - .45) * 1.1 + noise(rng, (4, 4)) * .3
        value[(np.abs(x - .5) < .035) | (np.abs(y - .5) < .035)] = -4.4
        return value
    if kind == "label":
        value = noise(rng, (5, 5)) * .5
        value[(y > .38) & (y < .62)] += 2.4
        return value
    return noise(rng, (5, 5)) + fine * .3


def facade(rgb, rng):
    """A wall of windows at night: some lit, warm or cold, and the rest dark. Returns its colour and its light."""
    y, x = np.mgrid[0:TILE, 0:TILE] / TILE
    color = np.clip(rgb * (1 + noise(rng, (6, 20))[..., None] * .16), 0, 1)
    glow = np.zeros_like(color)
    tones = np.array([[1, .78, .42], [1, .88, .62], [.62, .86, 1]])
    for row in range(5):
        for column in range(5):
            inside = (np.abs((x * 5) % 1 - .5) < .29) & (np.abs((y * 5) % 1 - .5) < .33) & (np.floor(x * 5) == column) & (np.floor(y * 5) == row)
            lit, tone = rng.random() < .52, tones[rng.choice(3, p=(.55, .3, .15))]
            color[inside] = tone * .92 if lit else rgb * .42
            if lit:
                glow[inside] = tone * rng.uniform(.45, 1)
    return color, glow


def build(color_path, emission_path, sheet=PROPS):
    color = np.zeros((sheet.rows * TILE, sheet.columns * TILE, 3))
    glow = np.zeros_like(color)
    for i, (name, base, kind, contrast) in enumerate(sheet.tiles):
        rng = np.random.default_rng(1000 + i)
        rgb = np.array([int(base[j:j + 2], 16) for j in (1, 3, 5)]) / 255
        if kind == "fire":
            stops = np.array([[int(tone[j:j + 2], 16) / 255 for j in (1, 3, 5)] for tone in FIRE])
            along = np.linspace(1, 0, TILE)
            rgb = np.stack([np.interp(along, np.linspace(0, 1, len(FIRE)), stops[:, c]) for c in range(3)], axis=1)[:, None, :]
        row, column = divmod(i, sheet.columns)
        area = np.s_[row * TILE:(row + 1) * TILE, column * TILE:(column + 1) * TILE]
        if kind == "facade":
            color[area], glow[area] = facade(rgb, rng)
            continue
        color[area] = tile = np.clip(rgb * (1 + pattern(kind, rng)[..., None] * contrast * 2), 0, 1)
        glow[area] = tile * EMISSIVE.get(name, 0)
    Image.fromarray((color * 255).astype("uint8")).filter(ImageFilter.GaussianBlur(.5)).save(color_path)
    # The glow map only needs flat tiles, so a small file is enough.
    Image.fromarray((glow * 255).astype("uint8")).resize((sheet.columns * 32, sheet.rows * 32) if sheet is PROPS else (512, 512), Image.BOX).save(emission_path)


def seamless(rng, size, roughness, coarsest):
    """Noise that repeats without a seam: random waves, weaker the finer they are."""
    waves = np.fft.fftfreq(size, 1 / size)
    scale = np.hypot(*np.meshgrid(waves, waves))
    strength = np.where(scale < coarsest, 0, 1 / np.maximum(scale, 1) ** roughness)
    field = np.fft.ifft2(np.fft.fft2(rng.standard_normal((size, size))) * strength).real
    return field / field.std()


def forest_floor(color_path, normal_path, size=1024):
    """Soil with moss, fallen needles and gravel, plus the matching relief."""
    rng = np.random.default_rng(77)
    broad, soil, fine = seamless(rng, size, 2.2, 2), seamless(rng, size, 1.3, 10), seamless(rng, size, .5, 90)
    needles = seamless(rng, size, .9, 60)
    paint = lambda code: np.array([int(code[i:i + 2], 16) for i in (1, 3, 5)]) / 255
    moss = np.clip(broad * .8 + soil * .35 - .35, 0, 1)[..., None]
    litter = np.clip(needles * 1.6 - 2.1, 0, 1)[..., None] * (1 - moss)
    gravel = np.clip(soil * 1.4 + fine * .9 - 3.1, 0, 1)[..., None]
    color = paint("#6A5646") * (1 + .13 * soil + .07 * fine)[..., None]
    color = color * (1 - moss) + paint("#566B42") * (1 + .1 * soil + .14 * fine)[..., None] * moss
    color = color * (1 - litter * .7) + paint("#A07D4E") * litter * .7
    color = color * (1 - gravel) + paint("#8C8D95") * gravel
    Image.fromarray((np.clip(color, 0, 1) * 255).astype("uint8")).save(color_path)

    height = soil * 1.1 + fine * .3 + moss[..., 0] * (1.4 + fine * .5) + gravel[..., 0] * 2.5
    slope_x = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * .55
    slope_y = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * .55
    normal = np.dstack((-slope_x, slope_y, np.ones_like(height)))
    normal /= np.linalg.norm(normal, axis=2, keepdims=True)
    Image.fromarray(((normal * .5 + .5) * 255).astype("uint8")).save(normal_path)


def ground_grain(path, size=512):
    """Three patterns of the ground in one picture: grass in red, earth in green and fallen leaves in blue."""
    rng = np.random.default_rng(41)
    y, x = np.mgrid[0:size, 0:size].astype(float)

    def strokes(count, length, width, spread):
        """Short brush strokes that repeat without a seam, the later ones on top."""
        field, height = np.full((size, size), .5), np.zeros((size, size))
        for i in range(count):
            cx, cy, angle = rng.uniform(0, size), rng.uniform(0, size), rng.normal(math.pi / 2, spread)
            reach = int(length + 3)
            rows, columns = (np.arange(int(c) - reach, int(c) + reach + 1) for c in (cy, cx))
            gx, gy = np.meshgrid(columns - cx, rows - cy)
            along, across = gx * math.cos(angle) + gy * math.sin(angle), -gx * math.sin(angle) + gy * math.cos(angle)
            inside = np.clip(1.2 - np.abs(across) / width - (along / length) ** 2, 0, 1)
            area = np.ix_(rows % size, columns % size)
            tone = rng.uniform(.18, .95)
            field[area] = field[area] * (1 - inside) + (tone + along / length * .12) * inside
        return field

    grass = strokes(5200, 17, 3.2, .55)
    leaves = strokes(1500, 11, 6.0, 2.0)
    broad, pebbles = seamless(rng, size, 1.7, 3), seamless(rng, size, .8, 24)
    earth = .5 + broad * .13 + np.where(pebbles > 1.55, .32, 0) - np.where(pebbles < -1.7, .22, 0)
    picture = np.clip(np.dstack((grass, earth, leaves)), 0, 1)
    Image.fromarray((picture * 255).astype("uint8")).filter(ImageFilter.GaussianBlur(.6)).save(path)


# How much each kind of surface shines, from 0 (cloth, earth) to 1 (glass), and how deep its relief is.
SHINE = {"plank": .16, "bark": .08, "rings": .14, "needles": .22, "leaves": .34, "stone": .18, "brushed": .74, "cloth": .05, "weave": .06, "birch": .16, "blade": .32, "dots": .42,
         "brick": .12, "cobble": .30, "plaster": .10, "ribs": .62, "shingle": .18, "plaid": .05, "bands": .16, "fur": .12, "feather": .30, "glass": .96, "window": .80, "label": .40, "soft": .26,
         "fire": 0, "facade": .55}
DEPTH = {"plank": 1.0, "bark": 2.2, "rings": .5, "needles": .8, "leaves": .8, "stone": 1.9, "brushed": .16, "cloth": .8, "weave": 1.4, "birch": .7, "blade": .6, "dots": .5, "brick": 1.5, "cobble": 1.7,
         "plaster": .7, "ribs": 1.7, "shingle": 1.6, "plaid": .5, "bands": .8, "fur": .9, "feather": .8, "glass": .05, "window": .4, "label": .3, "soft": .22, "fire": 0, "facade": .9}
# What does not shine like the rest of its kind: wet asphalt, polished ice, wax, slime.
SHINE_OF = {"asphalt": .66, "pavement": .5, "snow": .46, "snow_shade": .4, "ice": .95, "crystal": .97, "metal_light": .85, "rust": .22, "tin_rust": .3, "leather": .42, "leather_dark": .42, "rubber": .36, "eye": .92,
            "apple": .74, "apple_green": .74, "sac": .8, "wound": .5, "flesh": .3, "flesh_dark": .3, "flesh_blue": .34, "flesh_pale": .3, "bridge": .55, "white": .45, "paint": .6, "paint_teal": .6, "paint_yellow": .6,
            "ebony": .9, "ivory": .7, "sand": .12, "sand_light": .14, "dirt": .1, "seabed": .3, "kelp": .5, "coral_pink": .4, "coral_orange": .4, "coral_violet": .4, "cloud": 0, "cloud_light": 0, "wood_burnt": .3, "skin": .3, "skin_shade": .3}
# Rock that has cracked, and how much of it. Soft sand and flesh have none.
CRACKED = {"stone_dark": 1, "stone_mid": 1, "stone_light": .9, "rock_red": 1, "rock_orange": 1, "rock_cream": .9, "concrete": .8, "plaster": .7, "asphalt": .5, "isle": 1, "wood_burnt": .8, "paint_burnt": .6, "dirt": .5, "roof": .5}
SOFTER = {"sand": .7, "sand_light": .6, "seabed": .8, "flesh": .6, "flesh_dark": .7, "flesh_blue": .6, "flesh_pale": .6, "asphalt": .5, "paint": .4, "paint_teal": .35, "paint_yellow": .35, "ember": .6}


def cracks(rng, cells=3):
    """The network that opens in dry rock: the lines between the nearest and the second nearest of some points. 1 is the bottom of a crack."""
    y, x = np.mgrid[0:TILE, 0:TILE] / TILE
    x, y = x + noise(rng, (7, 7)) * .16 + noise(rng, (26, 26)) * .035, y + noise(rng, (7, 7)) * .16 + noise(rng, (26, 26)) * .035
    points = (np.stack(np.meshgrid(np.arange(-1, cells + 1), np.arange(-1, cells + 1)), -1).reshape(-1, 2) + rng.random(((cells + 2) ** 2, 2))) / cells
    apart = np.sort(np.hypot(x[..., None] - points[:, 0], y[..., None] - points[:, 1]), axis=2)
    edge = (apart[..., 1] - apart[..., 0]) * cells
    # Not all of them are open: some places are whole.
    open_ = np.clip(noise(rng, (4, 4)) * 2.2 + .75, 0, 1)
    return np.clip(1 - edge / .10, 0, 1) ** .8 * open_


def dunes(rng):
    """Ripples that the wind, or the sea, leaves in sand."""
    y, x = np.mgrid[0:TILE, 0:TILE] / TILE
    return np.sin((y + noise(rng, (4, 3)) * .22 + noise(rng, (9, 6)) * .05) * 2 * np.pi * 7) * .55 + noise(rng, (60, 60)) * .35


def blurred(field):
    for axis in (0, 1, 0, 1):
        wide = np.pad(field, [(1, 1) if a == axis else (0, 0) for a in (0, 1)], mode="edge")
        field = np.take(wide, range(0, TILE), axis) * .25 + np.take(wide, range(1, TILE + 1), axis) * .5 + np.take(wide, range(2, TILE + 2), axis) * .25
    return field


def surface(path, sheet=PROPS):
    """
    What the light needs to know about each material, painted by formula like its colour: red and green are the slope
    of its relief, blue how much it shines, and alpha how open it is (dark at the bottom of cracks and joints).
    """
    picture = np.zeros((sheet.rows * TILE, sheet.columns * TILE, 4))
    picture[...] = (.5, .5, .2, 1)
    for i, (name, _base, kind, _contrast) in enumerate(sheet.tiles):
        rng = np.random.default_rng(1000 + i)
        if kind == "facade":
            y, x = np.mgrid[0:TILE, 0:TILE] / TILE
            height = -((np.abs((x * 5) % 1 - .5) < .29) & (np.abs((y * 5) % 1 - .5) < .33)).astype(float) * .8
        elif name in ("sand", "sand_light", "seabed", "snow", "snow_shade"):
            height = dunes(rng) * (.45 if name.startswith("snow") else 1)
        else:
            # The same numbers that painted the colour, so relief and drawing always match.
            height = np.clip(pattern(kind, rng), -1.6, 1.6)
            if kind == "dots":
                height = height * .4
            if kind == "brick":     # the mortar is painted lighter, but it is deeper
                height = np.where(height == .55, -1, height)
        crack = cracks(np.random.default_rng(5000 + i)) * CRACKED.get(name, 0)
        smooth = blurred(height)
        height = smooth * DEPTH[kind] * SOFTER.get(name, 1) - crack * 3.6
        slope_x, slope_y = (np.gradient(height, axis=a) for a in (1, 0))
        # v goes up and rows go down.
        slope = np.stack((-slope_x, slope_y), -1) * 1.5
        slope /= np.sqrt(1 + (slope ** 2).sum(-1, keepdims=True))
        shine = np.full((TILE, TILE), SHINE_OF.get(name, SHINE[kind]))
        if name in ("asphalt", "pavement"):
            # It has rained: some of the street is a puddle, and there the relief is gone.
            wet = np.clip(noise(np.random.default_rng(9000 + i), (4, 4)) * 3.4 + .35, 0, 1)
            shine = shine * .45 + wet * .5
            slope = slope * (1 - wet * .85)[..., None]
        shine = np.clip(shine * (1 + noise(rng, (12, 12)) * .5) * (1 - crack * .8), 0, 1)
        joint = np.clip(1 + np.minimum(smooth * DEPTH[kind], 0) * .28, .62, 1) * (1 - crack * .72)
        row, column = divmod(i, sheet.columns)
        picture[row * TILE:(row + 1) * TILE, column * TILE:(column + 1) * TILE] = np.dstack((slope[..., 0] * .5 + .5, slope[..., 1] * .5 + .5, shine, joint))
    Image.fromarray((np.clip(picture, 0, 1) * 255).round().astype("uint8")).save(path)


def tile_rect(name, sheet=PROPS, inset=.06):
    """UV corner and size of a tile of a sheet, inset so that mipmaps do not bleed from its neighbours."""
    row, column = divmod(sheet.index[name], sheet.columns)
    return ((column + inset) / sheet.columns, 1 - (row + 1 - inset) / sheet.rows, (1 - 2 * inset) / sheet.columns, (1 - 2 * inset) / sheet.rows)
