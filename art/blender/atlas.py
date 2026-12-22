"""Paints the shared colour atlas used by every BERNEOX model (original, procedural)."""
import numpy as np
from PIL import Image, ImageFilter

GRID = 8
TILE = 128
SIZE = GRID * TILE

# name: (base colour, pattern, contrast)
TILES = [
    ("wood_light", "#9A6B42", "plank", .20), ("wood_mid", "#7C5233", "plank", .22), ("wood_dark", "#573722", "plank", .24), ("wood_end", "#B08556", "rings", .22),
    ("bark_pine", "#5E4030", "bark", .34), ("bark_grey", "#6B625C", "bark", .30), ("bark_dark", "#3D2C26", "bark", .32), ("rope", "#B59A68", "weave", .22),
    ("pine_dark", "#1F4A3C", "needles", .28), ("pine_mid", "#2C6350", "needles", .28), ("pine_light", "#3F7F62", "needles", .28), ("leaf_dark", "#35592F", "leaves", .28),
    ("leaf_mid", "#4C7A3B", "leaves", .28), ("leaf_light", "#6D9A48", "leaves", .28), ("dry_grass", "#A88F55", "needles", .26), ("moss", "#5C7A46", "leaves", .30),
    ("stone_dark", "#5A5C68", "stone", .22), ("stone_mid", "#7B7D88", "stone", .22), ("stone_light", "#9FA0A8", "stone", .20), ("dirt", "#4B3B33", "stone", .24),
    ("metal_dark", "#3B404C", "brushed", .14), ("metal_mid", "#747C8A", "brushed", .14), ("metal_light", "#B9C1CC", "brushed", .12), ("rust", "#8A4A2A", "stone", .34),
    ("skin", "#C98F6B", "soft", .06), ("skin_shade", "#A56F51", "soft", .06), ("flesh", "#8FA584", "stone", .16), ("flesh_dark", "#63785E", "stone", .20),
    ("bone", "#D8CDB2", "soft", .12), ("wound", "#6E2F35", "stone", .22), ("hair", "#2B2226", "needles", .22), ("eye", "#F2EEE4", "soft", .02),
    ("jacket", "#6B46C1", "cloth", .13), ("jacket_dark", "#4B3190", "cloth", .14), ("denim", "#3E5275", "cloth", .16), ("denim_dark", "#2C3A57", "cloth", .16),
    ("leather", "#7A4E31", "soft", .18), ("leather_dark", "#4C3022", "soft", .18), ("canvas", "#A39265", "cloth", .16), ("canvas_dark", "#776A49", "cloth", .16),
    ("rag_grey", "#77777C", "cloth", .24), ("rag_brown", "#6F5642", "cloth", .26), ("rag_teal", "#3F6A6C", "cloth", .24), ("rag_red", "#8A3B3E", "cloth", .24),
    ("rubber", "#26262B", "soft", .14), ("glass", "#22384A", "soft", .10), ("lantern", "#FFC46B", "soft", .03), ("eye_glow", "#FF9A52", "soft", .02),
    ("apple", "#C4343A", "soft", .10), ("apple_green", "#8CB04A", "soft", .10), ("label", "#C9543C", "label", .10), ("paint", "#7F4A3A", "stone", .26),
    ("paint_burnt", "#3A302E", "stone", .30), ("scarf", "#E8A044", "cloth", .14), ("beanie", "#2F8F86", "cloth", .18), ("paper", "#E5DCC6", "soft", .08),
]
INDEX = {name: i for i, (name, *_rest) in enumerate(TILES)}
EMISSIVE = {"lantern": 1.0, "eye_glow": 0.9}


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
        return noise(rng, (14, 14)) * 1.4 + fine
    if kind == "stone":
        return noise(rng, (6, 6)) * .9 + noise(rng, (22, 22)) * .7 + fine
    if kind == "brushed":
        return noise(rng, (4, 50)) + fine * .4
    if kind == "cloth":
        weave = np.sin(x * TILE * 1.57) * np.sin(y * TILE * 1.57) * .25
        return noise(rng, (5, 5)) + weave + fine * .4
    if kind == "weave":
        return np.sin((x + y) * 70) * .5 + fine
    if kind == "label":
        value = noise(rng, (5, 5)) * .5
        value[(y > .38) & (y < .62)] += 2.4
        return value
    return noise(rng, (5, 5)) + fine * .3


def build(color_path, emission_path):
    color = np.zeros((SIZE, SIZE, 3))
    glow = np.zeros((SIZE, SIZE, 3))
    for i, (name, base, kind, contrast) in enumerate(TILES):
        rng = np.random.default_rng(1000 + i)
        rgb = np.array([int(base[j:j + 2], 16) for j in (1, 3, 5)]) / 255
        tile = np.clip(rgb * (1 + pattern(kind, rng)[..., None] * contrast * 2), 0, 1)
        row, column = divmod(i, GRID)
        area = np.s_[row * TILE:(row + 1) * TILE, column * TILE:(column + 1) * TILE]
        color[area] = tile
        glow[area] = tile * EMISSIVE.get(name, 0)
    Image.fromarray((color * 255).astype("uint8")).filter(ImageFilter.GaussianBlur(.5)).save(color_path)
    # The glow map only needs flat tiles, so a small file is enough.
    Image.fromarray((glow * 255).astype("uint8")).resize((256, 256), Image.BOX).save(emission_path)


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


def tile_rect(name, inset=.06):
    """UV rectangle of a tile, inset so that mipmaps do not bleed from its neighbours."""
    row, column = divmod(INDEX[name], GRID)
    return ((column + inset) / GRID, 1 - (row + 1 - inset) / GRID, (1 - 2 * inset) / GRID)
