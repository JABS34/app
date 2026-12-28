"""
Synthesises every BERNEOX sound and loop. Nothing is sampled: it is all original.

    python art/audio/build_audio.py            writes the files into the Unity project (needs numpy)
    python art/audio/build_audio.py check      also measures them: level, level on a phone speaker, clicks and loop joints

Variants of one sound end in _1, _2...; the game picks one at random.
"""
import os
import sys
import wave

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.normpath(os.path.join(HERE, "../../BERNEOXGame/Assets/Resources/BERNEOX/Audio"))
RATE = 32000
TAU = 2 * np.pi
rng = np.random.default_rng(34)
# What was added to an ambience that already existed has its own dice, so nothing made after it changes.
dark = np.random.default_rng(13)
paper = np.random.default_rng(21)


# ---- Building blocks -------------------------------------------------------------------------

def span(seconds):
    return np.arange(int(seconds * RATE)) / RATE


def decay(t, tau, attack=.002):
    return np.minimum(t / attack, 1) * np.exp(-t / tau)


def noise(length, low, high, slope=0.0, dice=None):
    """Noise between two frequencies. It is periodic, so it can loop. The slope is in dB per octave."""
    spectrum = np.fft.rfft((dice or rng).standard_normal(length))
    f = np.maximum(np.fft.rfftfreq(length, 1 / RATE), 1)
    shape = 1 / (1 + (low / f) ** 6) / (1 + (f / high) ** 6) * (f / 1000) ** (slope / 6.02)
    out = np.fft.irfft(spectrum * shape, length)
    return out / np.abs(out).max()


def modes(t, partials):
    """Struck solid: (frequency, level, decay) for each partial."""
    return sum(level * np.sin(TAU * f * t + i) * np.exp(-t / tau) for i, (f, level, tau) in enumerate(partials))


def glide(t, start, end, seconds):
    f = end + (start - end) * np.exp(-t / seconds)
    return np.sin(TAU * np.cumsum(f) / RATE)


def at(length, *parts):
    """Adds (start in seconds, signal) on a line of the given length."""
    out = np.zeros(int(length * RATE))
    for start, signal in parts:
        i = int(start * RATE)
        piece = signal[:len(out) - i]
        out[i:i + len(piece)] += piece
    return out


def ring(out, start, signal):
    """Adds a note on a loop: what passes the end continues at the beginning."""
    np.add.at(out, (int(start * RATE) + np.arange(len(signal))) % len(out), signal)


def bell(f, seconds, level=1.0, bright=1.0):
    t = span(seconds)
    return level * decay(t, seconds / 5) * (np.sin(TAU * f * t) + .28 * bright * np.sin(TAU * 2 * f * t) * np.exp(-t * 6) + .12 * bright * np.sin(TAU * 3.01 * f * t) * np.exp(-t * 11))


def note(name):
    step = {"C": 0, "D": 2, "E": 4, "F": 5, "G": 7, "A": 9, "B": 11}[name[0]] + name.count("#") - name[1:].count("b")
    return 440 * 2 ** ((step + 12 * (int(name[-1]) + 1) - 69) / 12)


def string_note(midi, seconds):
    """A piano string: stretched partials that a felt hammer weakens, two strings that beat, and the knock of the key."""
    f = 440 * 2 ** ((midi - 69) / 12)
    t = span(seconds)
    stiff = 3.2e-4 * 2 ** ((midi - 69) / 14)
    last = 2.6 * 2 ** (-(midi - 48) / 22)           # low strings ring for longer
    felt = 1500 + 26 * (midi - 36)
    out = np.zeros(len(t))
    for n in range(1, 45):
        partial = n * f * np.sqrt(1 + stiff * n * n)
        if partial > .42 * RATE:
            break
        level = abs(np.sin(np.pi * n / 7.3)) / n ** .55 * np.exp(-partial / felt)
        tau = last / (1 + (partial / 2600) ** 1.3 + .05 * n)
        # The blow dies at once and what is left sings on.
        envelope = .72 * np.exp(-t / (.32 * tau)) + .28 * np.exp(-t / (1.7 * tau))
        beat = np.sin(TAU * partial * t + 1.7 * n) + .8 * np.sin(TAU * partial * 1.00042 * t + 2.9 * n)
        out += level * envelope * beat
    hammer = modes(t, [(118, .5, .02), (236, .4, .014), (512, .3, .009), (1190, .16, .005)])
    out = out / np.abs(out).max() + .1 * hammer
    return out * np.minimum(t / .0022, 1)


# ---- Effects ---------------------------------------------------------------------------------

def thud(f, seconds=.2, level=1.0):
    """Low blow. The overtones and the slap keep it audible on a phone, which plays little under 250 Hz."""
    t = span(seconds)
    low = glide(t, f * 2.1, f, .02) * decay(t, seconds / 4)
    middle = .5 * glide(t, f * 8, f * 5, .02) * decay(t, seconds / 9) + .3 * noise(len(t), 300, 1600) * decay(t, .014, .001)
    return level * (.75 * low + middle)


def knock(f, seconds=.22, crack=.5):
    t = span(seconds)
    wood = modes(t, [(f, 1, .05), (f * 2.32, .55, .03), (f * 3.85, .35, .018), (f * 5.6, .2, .01)])
    return wood * np.minimum(t / .001, 1) + crack * noise(len(t), 900, 6500) * decay(t, .012, .0005)


def zombie(f, seconds, shape, dice=None):
    """A throat: a rough low pulse through three moving resonances, with breath."""
    t = span(seconds)
    wobble = np.interp(t, np.linspace(0, seconds, 14), (dice or rng).uniform(.88, 1.12, 14))
    pitch = f * wobble * np.interp(t, [0, seconds * .3, seconds], [.85, 1.12, .7])
    phase = np.cumsum(pitch) / RATE
    source = (2 * (phase % 1) - 1) + .5 * (2 * (phase / 2 % 1) - 1) + .45 * noise(len(t), 200, 5000, dice=dice)
    out = np.zeros(len(t))
    spectrum = np.fft.rfft(source)
    freq = np.fft.rfftfreq(len(t), 1 / RATE)
    for vowel, weight in shape:
        body = sum(level / (1 + ((freq - center) / width) ** 2) for center, width, level in vowel)
        out += np.fft.irfft(spectrum * body, len(t)) * np.interp(t / seconds, *weight)
    return out * np.interp(t / seconds, [0, .12, .6, 1], [0, 1, .75, 0])


def effects():
    a = [(480, 90, 1), (1050, 140, .5), (2400, 300, .16)]
    o = [(330, 70, 1), (720, 110, .5), (2200, 300, .1)]
    opening = [(o, ([0, .5, 1], [1, .2, 1])), (a, ([0, .5, 1], [0, 1, .1]))]
    yield "Tap_1", bell(620, .09, .8, .3) + .1 * noise(int(.09 * RATE), 1500, 6000) * decay(span(.09), .006)
    yield "Denied_1", at(.3, (0, thud(190, .13, .8)), (.12, thud(150, .17, .8)))
    yield "Pickup_1", at(.26, (0, bell(587, .14, .5)), (.06, bell(880, .2, .6)), (0, .25 * noise(int(.1 * RATE), 700, 3500) * decay(span(.1), .02)))
    for i, (low, high) in enumerate([(260, 1700), (220, 1400), (300, 2000)], 1):
        t = span(.16)
        yield f"Step_{i}", noise(len(t), low, high) * decay(t, .032, .006) + .6 * thud(72, .16)
    for i, f in enumerate([210, 186], 1):
        yield f"Chop_{i}", knock(f, .26, .9) + .5 * thud(80, .26)
    for i, f in enumerate([1240, 1090], 1):
        t = span(.24)
        yield f"Rock_{i}", modes(t, [(f, .5, .022), (f * 1.71, .4, .016), (f * 2.9, .3, .01)]) + .8 * noise(len(t), 500, 7000) * decay(t, .02, .0005) + .5 * thud(110, .24)
    for i in (1, 2):
        t = span(.34)
        flutter = .55 + .45 * np.sin(TAU * (23 + 6 * i) * t + rng.uniform(0, 6)) * np.sin(TAU * 9 * t)
        yield f"Rustle_{i}", noise(len(t), 1400, 9000) * flutter * np.interp(t, [0, .05, .16, .34], [0, 1, .6, 0])
    for i, f in enumerate([410, 365], 1):
        t = span(.5)
        yield f"Metal_{i}", modes(t, [(f, .5, .1), (f * 2.76, .5, .08), (f * 5.4, .35, .05), (f * 8.9, .2, .03)]) + .5 * noise(len(t), 1200, 8000) * decay(t, .014, .0005)
    t = span(1.5)
    creak = np.sign(np.sin(TAU * np.cumsum(np.interp(t, [0, .8, 1.5], [26, 74, 74])) / RATE)) * noise(len(t), 400, 1900) * np.interp(t, [0, .3, .8, .95, 1.5], [0, .5, .8, 0, 0])
    yield "TreeFall_1", at(1.7, (0, .7 * creak), (.86, 1.1 * thud(58, .6)), (.84, .8 * noise(int(.8 * RATE), 300, 5000) * decay(span(.8), .16, .01)))
    yield "Craft_1", at(.75, (0, knock(300, .2, .4)), (.16, knock(360, .2, .4)), (.33, bell(659, .4, .5)), (.41, bell(988, .34, .5)))
    yield "Build_1", at(.5, (0, knock(170, .3, .7)), (0, .8 * thud(66, .3)), (.17, .8 * knock(196, .3, .7)))
    yield "Repair_1", at(.45, (0, knock(520, .16, .8)), (.13, .8 * knock(560, .16, .8)), (.26, .9 * knock(540, .19, .8)))
    yield "Dismantle_1", at(.45, (0, .8 * knock(240, .2, .9)), (.1, .6 * knock(180, .24, .6)), (.2, .5 * knock(150, .25, .4)))
    t = span(.45)
    hinge = np.sin(TAU * np.cumsum(np.interp(t, [0, .3, .45], [380, 620, 470])) / RATE) * (np.sin(TAU * 41 * t) > .1) * noise(len(t), 300, 3000)
    yield "Door_1", at(.62, (0, .55 * hinge * np.interp(t, [0, .08, .35, .45], [0, 1, .7, 0])), (.36, .9 * knock(150, .26, .5)))
    for i, f in enumerate([132, 118], 1):
        yield f"WoodHit_{i}", knock(f, .32, .6) + .9 * thud(60, .32)
    t = span(.9)
    splinters = [(start, rng.uniform(.25, .7) * knock(rng.uniform(190, 620), .16, 1)) for start in np.sort(rng.uniform(0, .42, 11))]
    yield "WoodBreak_1", at(.9, (0, 1.2 * thud(54, .5)), (0, noise(len(t), 400, 6000) * decay(t, .11, .001)), *splinters)
    for i, f in enumerate([900, 760], 1):
        t = span(.2)
        yield f"Swing_{i}", noise(len(t), f * .5, f * 2.4) * np.interp(t, [0, .07, .2], [0, 1, 0]) ** 2
    t = span(.4)
    yield "Arrow_1", modes(t, [(196, .8, .05), (392, .4, .035), (590, .2, .025)]) + .6 * noise(len(t), 1800, 7000) * np.interp(t, [0, .015, .06, .4], [0, 1, .35, 0]) ** 1.5
    for i, f in enumerate([92, 82], 1):
        t = span(.24)
        yield f"Hit_{i}", 1.1 * thud(f, .24) + .7 * noise(len(t), 250, 2200) * decay(t, .028, .001)
    t = span(.36)
    yield "Hurt_1", thud(74, .36, 1.1) + .5 * noise(len(t), 150, 1300) * decay(t, .05) + .25 * glide(t, 330, 160, .09) * decay(t, .08)
    bites = [(s, .8 * noise(int(.09 * RATE), 900, 6000) * decay(span(.09), .018)) for s in (0, .15, .29)]
    yield "Eat_1", at(.6, *bites, (.36, bell(698, .24, .4)))
    for i, f in enumerate([74, 62, 86], 1):
        yield f"Zombie_{i}", zombie(f, 1.1 + .15 * i, opening)
    yield "ZombieFall_1", at(1.15, (0, .8 * zombie(66, .7, opening)), (.5, thud(56, .4)), (.5, .5 * noise(int(.4 * RATE), 200, 1800) * decay(span(.4), .06)))
    horn = span(2.2)
    call = sum(np.sin(TAU * 98 * k * horn + .4 * np.sin(TAU * 4.6 * horn)) / k ** .9 for k in range(1, 13))
    yield "HordeStart_1", at(2.4, (0, .4 * call * np.interp(horn, [0, .25, 1.3, 2.2], [0, 1, .8, 0])), (0, 1.1 * thud(48, .8)), (.55, 1.1 * thud(48, .8)))
    chime = [("E5", 0), ("G5", .13), ("B5", .26), ("E6", .39)]
    yield "HordeCleared_1", at(1.7, *[(s, bell(note(n), 1.2, .55)) for n, s in chime])
    yield "Defeat_1", at(2.2, *[(s, bell(note(n), 1.4, .6, .5)) for n, s in [("E4", 0), ("C4", .28), ("A3", .56)]], (.56, .7 * thud(55, .8)))
    # The low blow draws the same noise as the sound that was here before, so the files that come later stay as they were.
    cluster = sum(string_note(m, 1.1) for m in (47, 48, 53, 54))
    yield "PianoWrong_1", at(1.1, (0, .8 * cluster), (0, .5 * thud(170, .3, .9)))
    yield "PianoStar_1", at(1.5, *[(s, .7 * string_note(m, 1.1)) for m, s in [(74, 0), (78, .07), (81, .14), (86, .21)]], (.21, bell(note("D7"), .9, .35)))
    yield "PianoEnd_1", at(2.4, *[(s, .6 * string_note(m, 1.8)) for m, s in [(62, 0), (57, .22), (53, .44), (50, .66), (38, .66)]])

def quick_games():
    """Sounds added later. They are made after the loops, so the earlier files stay as they were."""
    for i, f in enumerate([1500, 1250], 1):
        t = span(.1)
        yield f"CardFlip_{i}", noise(len(t), f * .6, f * 3) * np.interp(t, [0, .02, .1], [0, 1, 0]) ** 2 + .5 * at(.1, (.045, knock(420 + 30 * i, .05, .3)))
    yield "CardPair_1", at(.5, (0, bell(659, .3, .55)), (.09, bell(988, .4, .55)))
    yield "CardMiss_1", at(.3, (0, bell(294, .16, .55, .5)), (.1, bell(277, .2, .5, .5)))
    yield "LevelWon_1", at(1.3, *[(s, bell(note(n), .8, .45)) for n, s in [("G4", 0), ("B4", .1), ("D5", .2), ("G5", .32), ("B5", .32)]])
    yield "TimeUp_1", at(1.1, *[(s, bell(note(n), .6, .55, .6)) for n, s in [("E4", 0), ("Eb4", .2), ("B3", .42)]])
    yield "Tick_1", knock(980, .07, .15)


def forest():
    """Sounds of the renewed forest. Made last for the same reason."""
    for i, f in enumerate([420, 350], 1):
        t = span(.34)
        yield f"Dodge_{i}", noise(len(t), f * .6, f * 5) * np.interp(t, [0, .06, .2, .34], [0, 1, .35, 0]) ** 1.5 + .5 * at(.34, (.2, thud(84, .14, .8)))
    t = span(1.1)
    rubble = [(start, rng.uniform(.15, .4) * knock(rng.uniform(150, 420), .14, 1)) for start in np.sort(rng.uniform(.03, .5, 8))]
    yield "Slam_1", at(1.1, (0, 1.4 * thud(44, .7)), (0, .9 * noise(len(t), 120, 2400) * decay(t, .12, .001)), (.02, .35 * noise(len(t) - 700, 90, 700) * decay(span(len(t) / RATE)[:len(t) - 700], .3)), *rubble)
    for i in (1, 2):
        t = span(1.3)
        clods = [(start, rng.uniform(.3, .6) * thud(rng.uniform(90, 160), .12)) for start in np.sort(rng.uniform(.05, .9, 7))]
        yield f"Emerge_{i}", at(1.35, (0, .8 * noise(len(t), 160, 1500) * (.55 + .45 * np.sin(TAU * (7 + i) * t)) * np.interp(t, [0, .25, .8, 1.3], [0, .7, 1, 0])), (.45, .55 * zombie(70 - 6 * i, .8, [([(330, 70, 1), (720, 110, .5)], ([0, 1], [1, 1]))])), *clods)
    deep = [([(280, 80, 1), (560, 130, .7), (1500, 400, .25)], ([0, .4, 1], [1, .5, 1])), ([(620, 150, 1), (1150, 220, .7), (2500, 500, .3)], ([0, .4, 1], [0, 1, .2]))]
    first, second = zombie(47, 2.0, deep), zombie(61, 1.9, deep)
    yield "Roar_1", at(2.2, (0, first), (.03, .7 * second), (0, .7 * thud(46, .9)), (.1, .22 * noise(int(1.7 * RATE), 300, 3200) * np.interp(span(1.7), [0, .4, 1.1, 1.7], [0, 1, .7, 0])))
    yield "Discover_1", at(1.6, *[(s, bell(note(n), 1.1, .5, .7)) for n, s in [("D5", 0), ("A5", .12), ("D6", .26), ("E6", .42)]])


def undead():
    """A voice for each kind of zombie, and what is heard in the dark. Made last for the same reason."""
    a = [(760, 150, 1), (1250, 200, .6), (2700, 400, .3)]
    e = [(480, 90, 1), (1700, 200, .5), (2600, 300, .25)]
    u = [(300, 70, 1), (640, 110, .6), (2100, 300, .1)]
    for i, f in enumerate([128, 150], 1):       # panting, three quick breaths
        breaths = [(k * .17, (1 - k * .15) * zombie(f * (1 + .1 * k), .2, [(e, ([0, 1], [1, 1]))])) for k in range(3)]
        yield f"RunnerVoice_{i}", at(.75, *breaths, *[(k * .17 + .09, .3 * noise(int(.07 * RATE), 900, 4500) * decay(span(.07), .03, .02)) for k in range(3)])
    for i, f in enumerate([58, 70], 1):         # a body that drags itself over leaves
        t = span(1.0)
        drag = noise(len(t), 500, 5200) * np.interp(t, [0, .15, .4, .5, .7, 1], [0, .8, .1, 0, .7, 0]) * (.7 + .3 * np.sin(TAU * 31 * t))
        yield f"CrawlerVoice_{i}", at(1.15, (0, .55 * drag), (.12, .6 * zombie(f, .9, [(u, ([0, 1], [1, .4])), (a, ([0, .6, 1], [0, .5, 0]))])))
    for i in (1, 2):                            # bubbles in a full belly
        bubbles = [(s, rng.uniform(.4, .9) * glide(span(.12), rng.uniform(150, 260), rng.uniform(330, 560), .05) * decay(span(.12), .035, .012)) for s in np.sort(rng.uniform(0, .95, 11))]
        yield f"BloaterVoice_{i}", at(1.2, (0, .7 * zombie(50 + 6 * i, 1.1, [(u, ([0, 1], [1, 1]))])), *bubbles)
    for i, f in enumerate([520, 610], 1):       # iron dragged along the ground, under a groan
        t = span(.9)
        scrape = modes(t, [(f, .5, .5), (f * 2.7, .5, .4), (f * 4.3, .3, .3)]) * noise(len(t), 20, 160) + .25 * noise(len(t), 1800, 7000)
        yield f"ArmedVoice_{i}", at(1.2, (0, .5 * scrape * np.interp(t, [0, .2, .7, .9], [0, 1, .7, 0])), (.1, .8 * zombie(64 + 7 * i, 1.0, [(u, ([0, .5, 1], [1, .3, 1])), (a, ([0, .5, 1], [0, .9, 0]))])), (.86, .5 * knock(f * .8, .2, .4)))
    for i, f in enumerate([330, 370], 1):       # somebody cries among the trees
        sobs = []
        for k in range(4):
            t = span(.24 + .05 * (k == 3))
            tone = f * (1.12 - .06 * k) * (1 + .03 * np.sin(TAU * 7 * t))
            voice = sum(np.sin(TAU * np.cumsum(tone) / RATE * n) / n ** 1.4 for n in range(1, 7)) + .35 * noise(len(t), 1200, 5000)
            sobs.append((.27 * k, (.9 - .12 * k) * voice * np.sin(np.pi * t / t[-1]) ** .8))
        yield f"ScreamerVoice_{i}", at(1.35, *sobs)
    yield "Wake_1", at(1.1, (0, .9 * noise(int(.42 * RATE), 500, 3800) * np.interp(span(.42), [0, .34, .42], [0, 1, 0]) ** 2), (.36, zombie(104, .7, [(a, ([0, 1], [1, .6]))])), (.4, .7 * thud(62, .4)),
                       *[(s, .5 * knock(rng.uniform(500, 900), .06, .8)) for s in (.1, .19, .27)])
    t = span(1.2)
    tone = np.interp(t, [0, 1.2], [180, 620])
    yield "Swell_1", (noise(len(t), 900, 7500) * .7 + .45 * np.sin(TAU * np.cumsum(tone) / RATE) * np.sin(TAU * np.cumsum(np.interp(t, [0, 1.2], [9, 34])) / RATE)) * np.interp(t, [0, .2, 1.1, 1.2], [.15, .4, 1, 0]) ** 1.3
    t = span(1.2)
    drops = [(s, rng.uniform(.2, .5) * glide(span(.1), rng.uniform(500, 900), rng.uniform(180, 300), .03) * decay(span(.1), .025, .004)) for s in np.sort(rng.uniform(.06, .8, 12))]
    yield "Burst_1", at(1.2, (0, 1.3 * thud(50, .6)), (0, 1.0 * noise(len(t), 180, 3600) * decay(t, .09, .001)), (.04, .45 * noise(int(1.0 * RATE), 1500, 8000) * decay(span(1.0), .28, .03)), *drops)
    t = span(1.9)
    pitch = np.interp(t, [0, .18, .9, 1.5, 1.9], [420, 1080, 1240, 980, 520]) * (1 + .035 * np.sin(TAU * 11 * t) + .02 * noise(len(t), 20, 90))
    phase = TAU * np.cumsum(pitch) / RATE
    shriek = sum(np.sin(phase * n) / n for n in range(1, 8)) + .8 * sum(np.sin(phase * n * 1.06 + 1) / n for n in range(1, 5)) + .5 * noise(len(t), 1500, 9000)
    shriek = np.tanh(.42 * shriek)
    yield "Scream_1", (shriek - shriek.mean()) * np.interp(t, [0, .07, .4, 1.2, 1.9], [0, 1, .7, .5, 0])
    yield "LegLost_1", at(.9, (0, knock(240, .3, 1.2)), (.03, .8 * knock(410, .2, 1)), (.07, .7 * knock(180, .3, .7)), (.42, thud(58, .4)), (.42, .5 * noise(int(.4 * RATE), 300, 3000) * decay(span(.4), .08)))
    yield "Grab_1", at(.5, (0, .8 * noise(int(.2 * RATE), 600, 5000) * decay(span(.2), .05, .01)), (.05, thud(88, .3)), (.07, .5 * zombie(92, .4, [(u, ([0, 1], [1, 1]))])))
    yield "Heartbeat_1", at(.62, (0, thud(66, .3, 1.1)), (.2, thud(58, .34, .75)))
    for i, f in enumerate([640, 820, 520], 1):  # a dry branch under a foot that is not yours
        yield f"Twig_{i}", at(.5, (0, .9 * knock(f, .08, 1.4)), (.03, .5 * knock(f * 1.5, .06, 1)), (.16, .35 * noise(int(.25 * RATE), 1200, 6000) * decay(span(.25), .05, .02)))
    for i in (1, 2):                            # breath with the shape of words
        t = span(1.5)
        words = noise(len(t), 1400, 6800) * (.25 + .75 * np.abs(np.sin(TAU * (2.6 + .5 * i) * t + rng.uniform(0, 6))) ** 1.5)
        yield f"Whisper_{i}", (words + .35 * noise(len(t), 350, 1300) * (.4 + .6 * np.abs(np.sin(TAU * 2.1 * t + i)))) * np.interp(t, [0, .3, 1.1, 1.5], [0, 1, .8, 0])


def far(signal, seconds, near=.2):
    """The same sound at the other end of a valley: what arrives is mostly its echo among the trunks."""
    t = span(seconds)
    echo = noise(len(t), 180, 2600, -2, dark) * np.exp(-t / (seconds / 5)) * np.minimum(t / .04, 1)
    size = len(signal) + len(t)
    wet = np.fft.irfft(np.fft.rfft(signal, size) * np.fft.rfft(echo, size), size)
    dry = np.concatenate([signal, np.zeros(len(t))])
    return near * dry / np.abs(dry).max() + (1 - near) * wet / np.abs(wet).max()


def wail(f, seconds, bends):
    """Something that is neither a wolf nor a person."""
    t = span(seconds)
    pitch = f * np.interp(t / seconds, np.linspace(0, 1, len(bends)), bends) * (1 + .022 * np.sin(TAU * 5.3 * t) * np.interp(t / seconds, [0, .3, 1], [0, 1, 1.6]))
    phase = np.cumsum(pitch) / RATE
    source = sum(np.sin(TAU * phase * n) / n ** 1.2 for n in range(1, 9)) + .6 * sum(np.sin(TAU * phase * n * 1.028 + 1) / n ** 1.2 for n in range(1, 6)) + .25 * noise(len(t), 600, 4000, dice=dark)
    return source * np.interp(t / seconds, [0, .16, .6, 1], [0, 1, .7, 0])


def caw(f, count):
    t = span(.3)
    parts = [(k * .36, (1 - .12 * k) * zombie(f * (1 - .04 * k), .3, [([(1150, 220, 1), (1900, 320, .8), (3000, 500, .4)], ([0, 1], [1, .6]))], dark)) for k in range(count)]
    return at(.36 * count + .02, *parts)


def dread():
    """What is heard in the forest when there is nobody. Made last for the same reason."""
    yield "Howl_1", far(wail(196, 2.3, (.72, 1.0, 1.34, 1.3, 1.02, .8, .7)), 2.2)
    yield "Howl_2", far(wail(262, 1.7, (1.0, 1.42, 1.5, 1.18, 1.3, .86)), 2.0)
    # Somebody calls at a door that is not there.
    yield "Knock_1", far(at(1.7, *[(k * .56, (.75 + .12 * k) * at(.4, (0, knock(168, .3, .5)), (0, .6 * thud(92, .2)))) for k in range(3)]), 1.1, .5)
    # A music box that nobody has wound for years: it slows down and never reaches the end.
    for i, tune in enumerate((("A5", "C6", "E6", "D#6", "C6", "B5", "G#5", "B5"), ("E6", "D#6", "E6", "C6", "A5", "F5", "E5"))):
        parts, start = [], 0
        for k, name in enumerate(tune):
            f = note(name) * (1 + (.006, -.004, .009, -.011)[k % 4])
            t = span(1.3)
            parts.append((start, modes(t, [(f, 1, .34), (f * 2.004, .3, .2), (f * 5.3, .16, .05)]) * np.minimum(t / .0015, 1) + .06 * noise(len(t), 2500, 8000, dice=dark) * decay(t, .008, .0005)))
            start += .24 * 1.17 ** k
        yield f"MusicBox_{i + 1}", far(at(start + 1.2, *parts), 1.2, .6)
    # A bow on slack strings, for the moment in which it is seen.
    t = span(2.8)
    strings = sum(np.sin(TAU * np.cumsum(f * (1 + .004 * np.sin(TAU * (3 + k) * t + k))) / RATE * n + k) / n ** .9 for k, f in enumerate((110, 116.9, 155.2, 220.6, 233.4)) for n in range(1, 9))
    yield "Sting_1", at(3.0, (0, strings / np.abs(strings).max() * np.interp(t, [0, .9, 1.25, 2.8], [0, .5, 1, 0]) ** 1.4 * (.8 + .2 * np.sin(TAU * 11 * t))), (0, .3 * noise(len(t), 1800, 5200, dice=dark) * np.interp(t, [0, 1.2, 1.5, 2.8], [0, 1, .3, 0]) ** 2), (1.18, .8 * thud(52, .8)))
    for i, f in enumerate((370, 420)):
        yield f"Caw_{i + 1}", caw(f, 3 - i)


def billetes():
    """What is won, what is used and what goes on. Bright, short and never louder than the game."""
    def swish(seconds, low, high):
        t = span(seconds)
        return noise(len(t), low, high, dice=paper) * np.interp(t, [0, seconds * .35, seconds], [0, 1, 0]) ** 1.5
    for i, name in enumerate(("E6", "G6", "B6")):
        yield f"Ticket_{i + 1}", at(.6, (0, .35 * swish(.12, 2600, 9000)), (.04, bell(note(name), .5, .6)), (.09, bell(2 * note(name), .35, .25)))
    # It is torn, and something wakes up under it.
    t = span(1.1)
    yield "GoOn_1", at(2.0, (0, .5 * swish(.2, 1500, 7000)), (.1, .5 * thud(58, .3)), (.38, .5 * thud(66, .3)),
        (.16, .32 * glide(t, 170, 700, .5) * np.interp(t, [0, .7, 1.1], [0, 1, 0]) ** 1.6), *[(.62 + .07 * k, bell(note(n), 1.0, .5)) for k, n in enumerate(("D5", "F#5", "A5", "D6"))])
    # Each step of a good run starts a little higher than the one before.
    for i, steps in enumerate((("D5", "A5", "D6"), ("E5", "B5", "E6", "G#6"), ("F#5", "C#6", "F#6", "A#6", "C#7"))):
        yield f"Streak{i + 1}_1", at(1.1, (0, .25 * swish(.25, 1800, 8000)), *[(.02 + .055 * k, bell(note(n), .8, .5)) for k, n in enumerate(steps)])
    yield "Gift_1", at(1.8, (0, .4 * swish(.3, 1200, 6000)), *[(s, bell(note(n), .9, .45)) for n, s in (("G5", .1), ("B5", .19), ("D6", .28), ("G6", .42), ("B6", .42), ("D7", .56))], (.42, .4 * thud(98, .4)))


# ---- Loops -----------------------------------------------------------------------------------

def passages():
    """The logo, and the ways into the games."""
    def whoosh(seconds, low, high, peak=.6):
        t = span(seconds)
        up = np.interp(t / seconds, [0, peak, 1], [0, 1, 0]) ** 2
        body = noise(len(t), low, high) * up
        return body + .5 * noise(len(t), high * .8, min(high * 2.4, 11000)) * up ** 2

    # Light that comes from the edges, three strokes, and a tone that climbs until the lightning.
    t = span(1.75)
    climb = np.sin(TAU * np.cumsum(np.interp(t, [0, 1.7], [196, 784])) / RATE) + .5 * np.sin(TAU * np.cumsum(np.interp(t, [0, 1.7], [294, 1176])) / RATE)
    yield "IntroDraw_1", at(1.8, (0, .9 * whoosh(.7, 260, 2400, .8)), (.3, .8 * whoosh(.45, 420, 3200, .45)), (.62, .85 * whoosh(.5, 520, 3800, .45)), (.98, .95 * whoosh(.6, 640, 4600, .5)),
                            (0, .22 * climb * np.interp(t, [0, .4, 1.6, 1.75], [0, .3, 1, 0]) ** 1.5))
    # The bolt: a dry crack, its thunder, sparks, and the chord of the name.
    t = span(1.9)
    sparks = noise(len(t), 2600, 9000) * (rng.random(len(t)) < .012).astype(float)
    sparks = np.convolve(sparks, np.exp(-span(.012) / .003), "same") * np.exp(-t / .35)
    yield "IntroBolt_1", at(2.4, (0, 1.2 * noise(int(.05 * RATE), 1200, 10000) * decay(span(.05), .012, .0004)), (.02, 1.1 * noise(len(t), 160, 3000) * decay(t, .1, .001)), (.02, 1.0 * thud(46, .9)),
                            (.05, 1.5 * sparks), *[(.12 + i * .045, bell(note(n), 2.0, .5, .8)) for i, n in enumerate(("C4", "G4", "C5", "E5", "G5"))])
    yield "Whoosh_1", at(.6, (0, whoosh(.55, 240, 2600, .62)))

    def hoot(seconds, f, level):
        t = span(seconds)
        shape = np.interp(t / seconds, [0, .12, .7, 1], [0, 1, .8, 0])
        tone = np.sin(TAU * np.cumsum(f * (1 + .018 * np.sin(TAU * 5.5 * t)) * np.interp(t / seconds, [0, .2, 1], [.93, 1, .95])) / RATE)
        return level * shape * (tone + .22 * np.sin(2 * np.arcsin(tone)) + .10 * noise(len(t), 500, 1800))
    yield "Owl_1", at(1.05, (0, hoot(.2, 410, .8)), (.3, hoot(.16, 415, .7)), (.52, hoot(.48, 398, 1.0)))
    beats = []
    for i, start in enumerate((0, .2, .36, .5, .62)):
        t = span(.2)
        beats.append((start, (.6 + .14 * i) * (noise(len(t), 140, 1500, -3) * np.interp(t, [0, .05, .2], [0, 1, 0]) ** 1.4 + .5 * thud(82, .2))))
    yield "Wings_1", at(.9, *beats)
    # Old wood that sticks and slips.
    t = span(1.1)
    rate = np.interp(t, [0, .3, .7, 1.1], [26, 48, 70, 40]) * (1 + .12 * np.sin(TAU * 3.1 * t))
    slips = np.diff(np.floor(np.cumsum(rate) / RATE), prepend=0)
    grain = modes(span(.03), [(620, 1, .008), (1130, .7, .006), (1840, .5, .004)])
    yield "Creak_1", np.convolve(slips * (.6 + .4 * rng.random(len(t))), grain)[:len(t)] * np.interp(t, [0, .1, .8, 1.1], [0, .8, 1, 0])
    # A dry branch that snaps, and what falls on the leaves.
    for i, (f, drop) in enumerate(((330, .3), (270, .36))):
        t = span(.3)
        yield f"Limb_{i + 1}", at(.75, (0, 1.1 * knock(f, .16, 1.5)), (.025, .8 * knock(f * 1.7, .12, 1.2)), (.05, .5 * knock(f * .7, .2, .8)), (drop, .7 * thud(70, .22)), (drop, .5 * noise(len(t), 500, 4200) * decay(t, .07)))


def pad(f, seconds):
    t = span(seconds + 1.4)
    voice = sum(np.sin(TAU * f * d * t + p) + .22 * np.sin(TAU * 2 * f * d * t) for d, p in [(.997, 0), (1.0, 1.3), (1.0035, 2.1)])
    return voice / 3 * np.interp(t, [0, 1.3, seconds, seconds + 1.4], [0, 1, .85, 0])


def hub_music():
    beat = 60 / 72
    out = np.zeros(int(32 * beat * RATE))
    chords = [("A2", "E3", "G3", "C4", "E4"), ("F2", "C3", "E3", "A3", "C4"), ("C2", "G2", "E3", "G3", "D4"), ("G2", "D3", "F3", "B3", "D4")]
    for i in range(8):
        for k, name in enumerate(chords[i % 4]):
            ring(out, i * 4 * beat, (.34 if k == 0 else .17) * pad(note(name), 4 * beat))
    melody = [(0, "E5"), (1.5, "G5"), (3, "A5"), (6, "C5"), (7, "E5"), (9.5, "G5"), (11, "E5"), (13, "D5"),
              (16, "A5"), (17.5, "G5"), (19, "E5"), (22, "C5"), (24.5, "D5"), (26, "G5"), (29, "B4")]
    for start, name in melody:
        for echo, level in enumerate((.2, .09, .045)):
            ring(out, (start + .75 * echo) * beat, bell(note(name), 2.2, level, .5))
    return out


def horde_music():
    beat = 60 / 108
    out = np.zeros(int(32 * beat * RATE))
    for bar in range(8):
        for start, level in ((0, 1), (.75, .5), (1.5, .75), (2.5, .85), (3.5, .45)):
            ring(out, (bar * 4 + start) * beat, .5 * level * thud(52, .5))
        for start in (1, 3):
            t = span(.22)
            ring(out, (bar * 4 + start) * beat, .16 * noise(len(t), 700, 3800) * decay(t, .035))
        for step in range(8):
            f = note(("D3", "D3", "Eb3", "D3", "D3", "A2", "Eb3", "D3")[step] if bar % 4 != 3 else ("F3", "F3", "E3", "F3", "Eb3", "Eb3", "D3", "C3")[step])
            t = span(.24)
            pluck = sum(np.sin(TAU * f * k * t) / k * np.exp(-t * 7 * k) for k in range(1, 7))
            ring(out, (bar * 4 + step / 2) * beat, .26 * pluck * np.minimum(t / .003, 1))
    for i, chord in enumerate([("D2", "A2", "D3"), ("D2", "Bb2", "Eb3"), ("D2", "A2", "F3"), ("C2", "G2", "Eb3")]):
        for name in chord:
            ring(out, i * 8 * beat, .12 * pad(note(name), 8 * beat))
    return out


def night():
    seconds = 24
    t = span(seconds)
    gusts = .5 + .25 * np.sin(TAU * t / 12) + .18 * np.sin(TAU * t / 8 + 1.9) + .07 * np.sin(TAU * t / 4.8 + .7)
    out = .5 * noise(len(t), 90, 900, -5) * gusts + .09 * noise(len(t), 1500, 5000, -3) * gusts ** 2
    for f, every, pulses, level, offset in ((4300, 1.2, 4, .05, 0), (3900, 1.5, 3, .035, .5), (4700, 2.0, 5, .022, .9)):
        for k in range(round(seconds / every)):
            for pulse in range(pulses):
                p = span(.028)
                ring(out, k * every + offset + pulse * .045, level * np.sin(TAU * f * p) * np.sin(np.pi * p / .028) ** 2)
    for start, f, length in ((7.0, 392, .28), (7.45, 370, .8), (17.6, 330, .26), (18.0, 311, .75)):
        p = span(length)
        ring(out, start, .07 * np.sin(TAU * f * p + .25 * np.sin(TAU * 5 * p)) * np.sin(np.pi * p / length) ** .7)
    # Under everything, a chord that is never quite in tune, and something that answers from the other valley.
    for k, (f, level) in enumerate(((55, .10), (82.5, .06), (110, .05), (116.625, .035), (330, .012), (349.625, .009))):
        out += level * np.sin(TAU * f * t + k) * (.6 + .4 * np.sin(TAU * t * (k % 3 + 1) / seconds + k))
    out += .10 * hollow(t, gusts)
    ring(out, 12.4, .13 * far(wail(176, 2.1, (.8, 1.1, 1.28, 1.1, .82)), 2.6, .05))
    return out


def hollow(t, gusts):
    """Wind that whistles in an empty trunk: two narrow bands that come and go. It loops."""
    out = np.zeros(len(t))
    for low, high, turn in ((420, 470, 0), (610, 680, 2.1), (860, 930, 4.0)):
        band = noise(len(t), low, high, dice=dark)
        out += band * np.clip(gusts + .35 * np.sin(TAU * t * 3 / t[-1] + turn) - .35, 0, 1) ** 1.6
    return out / np.abs(out).max()


def day():
    """The forest where no bird sings: a hollow wind, old wood that complains and crows far away."""
    # The day that this forest had before used these throws of the dice. What is made later must not notice.
    rng.standard_normal(1844800)
    later = rng.bit_generator.state
    seconds = 28
    t = span(seconds)
    gusts = .5 + .3 * np.sin(TAU * t / 14 + .4) + .2 * np.sin(TAU * t / 7 + 2)
    out = .5 * noise(len(t), 90, 800, -5, dark) * gusts + .05 * noise(len(t), 1600, 6000, -3, dark) * (.3 + gusts ** 2) + .16 * hollow(t, gusts)
    for k, (f, level) in enumerate(((61.75, .06), (92.5, .04), (123.5, .03), (130.75, .02))):
        out += level * np.sin(TAU * f * t + k) * (.55 + .45 * np.sin(TAU * t * (k % 3 + 1) / seconds + k))
    for start, f, count, level in ((3.1, 390, 3, .16), (4.9, 360, 2, .10), (15.8, 410, 2, .12), (23.6, 380, 3, .08)):
        ring(out, start, level * far(caw(f, count), 1.6, .12))
    for start, level in ((8.4, .12), (19.7, .15)):
        p = span(1.5)
        slips = np.diff(np.floor(np.cumsum(np.interp(p, [0, .5, 1.1, 1.5], [14, 30, 44, 18])) / RATE), prepend=0)
        grain = modes(span(.05), [(240, 1, .016), (455, .7, .011), (760, .4, .007)])
        ring(out, start, level * far(np.convolve(slips * (.6 + .4 * dark.random(len(p))), grain)[:len(p)], 1.0, .4))
    for k in range(3):                    # an axe, or somebody who calls
        ring(out, 12.2 + k * .8, .07 * far(knock(190, .25, .4), 1.4, .15))
    rng.bit_generator.state = later
    return out


def dawn():
    """Whoever sees the sun rise hears the only birds of the forest: three that answer each other over a soft wind."""
    dice, later = np.random.default_rng(606), dark.bit_generator.state
    seconds = 26
    t = span(seconds)
    gusts = .5 + .3 * np.sin(TAU * t / 13 + 1.1) + .2 * np.sin(TAU * t / 6.5 + .3)
    out = .30 * noise(len(t), 90, 900, -5, dice) * gusts + .05 * noise(len(t), 1800, 6000, -3, dice) * (.3 + gusts ** 2)
    for k, (f, level) in enumerate(((98, .035), (146.8, .03), (196, .02), (246.9, .012))):
        out += level * np.sin(TAU * f * t + k) * (.6 + .4 * np.sin(TAU * t * (k % 3 + 1) / seconds + k))

    def chirp(low, high, length, level):
        p = span(length)
        rise = low + (high - low) * np.sin(np.pi * p / length * .8)
        return level * np.sin(TAU * np.cumsum(rise) / RATE) * np.sin(np.pi * p / length) ** 1.5

    # Each bird has its own voice, its own distance and its own hour.
    for start, base, notes, step, level, away in ((1.2, 3100, (0, 5, 3, 7, 3), .15, .16, .25), (3.4, 4300, (0, 0, 0, 0, -3), .085, .09, .5), (6.0, 3100, (7, 3, 5, 0), .16, .15, .25),
                                                  (8.9, 2400, (0, 4, 0), .26, .10, .7), (11.3, 4300, (0, 2, 0, 2, 0, 2), .08, .09, .5), (13.8, 3100, (0, 3, 7, 10, 7, 3), .14, .16, .25),
                                                  (17.0, 2400, (4, 0, 4), .25, .10, .7), (19.2, 4300, (0, 0, 0, -3), .09, .08, .5), (21.6, 3100, (5, 7, 3, 0, 0), .15, .15, .25)):
        for k, up in enumerate(notes):
            f = base * 2 ** (up / 12)
            ring(out, start + k * step, level * far(chirp(f * .86, f * 1.12, step * .72, 1), away, .55))
    # The echoes borrowed the dice of others, who must not notice.
    dark.bit_generator.state = later
    return out


def piano():
    """One string every three semitones, named by its MIDI number: the game reaches the others by changing the speed."""
    for midi in range(36, 88, 3):
        yield f"Piano_{midi}", string_note(midi, float(np.interp(midi, [36, 60, 87], [2.4, 1.9, 1.1])))


def boons():
    """The lantern, its boons and the fury. They have their own dice, so what was made before stays the same."""
    dice = np.random.default_rng(77)
    t = span(.16)
    for i, name in enumerate(("E6", "G6", "B6", "D7"), 1):
        yield f"Ember_{i}", at(.3, (0, .7 * bell(note(name), .28, 1, .5)), (0, .18 * noise(len(t), 3000, 9000, dice=dice) * decay(t, .02)))
    # The lantern opens: a breath that rises into an open chord.
    t = span(.7)
    rise = noise(len(t), 500, 6000, dice=dice) * np.interp(t, [0, .45, .7], [0, .5, 0]) ** 1.6
    chord = [(.3 + .055 * i, .6 * bell(note(n), 1.6, 1, .8)) for i, n in enumerate(("D4", "A4", "D5", "F#5", "A5"))]
    yield "Boon_1", at(2.1, (0, .5 * rise), *chord)
    yield "BoonTaken_1", at(1.5, (0, .7 * thud(70, .22)), *[(.05 * i, .7 * bell(note(n), 1.1, 1, 1.1)) for i, n in enumerate(("A4", "D5", "A5", "D6"))])
    # A roar made of low strings and breath, not of a voice.
    t = span(1.3)
    growl = np.tanh(2.4 * sum(np.sin(TAU * f * t * (1 + .02 * np.sin(TAU * 5.3 * t))) for f in (55, 82.4, 110.6, 165))) * np.interp(t, [0, .08, .5, 1.3], [0, 1, .7, 0]) ** 1.3
    yield "Fury_1", at(1.6, (0, .6 * growl), (0, .5 * noise(len(t), 200, 2600, dice=dice) * np.interp(t, [0, .1, .6, 1.3], [0, .8, .3, 0]) ** 1.5), (0, 1.1 * thud(46, .5)))
    # Time stops: a glass note that bends down.
    t = span(.9)
    yield "Perfect_1", at(1.0, (0, .5 * glide(t, 1760, 1174, .25) * decay(t, .3, .004)), (0, .35 * glide(t, 2640, 1760, .25) * decay(t, .2, .004)), (.02, .4 * bell(note("D6"), .8)), (0, .3 * noise(int(.2 * RATE), 2000, 9000, dice=dice) * np.interp(span(.2), [0, .1, .2], [0, 1, 0])))
    for i, f in enumerate((1500, 1900), 1):
        t = span(.42)
        crack = noise(len(t), f * .5, 12000, dice=dice) * decay(t, .035, .0008)
        hum = np.sign(np.sin(TAU * 98 * t)) * noise(len(t), 300, 5000, dice=dice) * decay(t, .09, .001)
        yield f"Zap_{i}", at(.7, (0, 1.2 * crack), (.012, .7 * hum), (.05, .5 * crack[::-1][:4000] * .4), (0, .7 * thud(62, .2)))
    for i, f in enumerate((210, 250, 180), 1):
        t = span(.22)
        yield f"Pop_{i}", at(.3, (0, glide(t, f * 2.2, f * .6, .03) * decay(t, .05)), (0, .6 * noise(len(t), 400, 4000, dice=dice) * decay(t, .045)))
    for i, f in enumerate((640, 760), 1):
        t = span(.16)
        yield f"Bite_{i}", at(.34, (0, .7 * noise(len(t), f, f * 5, dice=dice) * decay(t, .02)), (.06, .9 * noise(len(t), f * .7, f * 4, dice=dice) * decay(t, .022)), (.05, .4 * glide(t, f * .7, f * .4, .05) * decay(t, .05)))
    for i, f in enumerate((340, 400), 1):
        t = span(.5)
        yield f"Leap_{i}", at(.62, (0, noise(len(t), f * .6, f * 7, dice=dice) * np.interp(t, [0, .12, .24, .5], [0, .55, 1, 0]) ** 1.6), (.26, .7 * thud(74, .16)))
    # The legs of the survivor: off the ground, back on it, along it, and under a cable.
    dice = np.random.default_rng(87)
    for i, f in enumerate((300, 350), 1):
        t = span(.3)
        yield f"Jump_{i}", at(.34, (0, noise(len(t), f, f * 7, dice=dice) * np.interp(t, [0, .05, .13, .3], [0, 1, .4, 0]) ** 1.5), (0, .45 * thud(120, .1)))
    for i, f in enumerate((92, 104), 1):
        t = span(.2)
        yield f"Land_{i}", at(.32, (0, thud(f, .18)), (.012, .5 * noise(len(t), 500, 4200, dice=dice) * decay(t, .035, .003)), (.05, .3 * thud(f * 1.3, .12)))
    for i in (1, 2):
        t = span(.62)
        grit = [(start, dice.uniform(.1, .3) * noise(int(.02 * RATE), 1400, 7000, dice=dice) * decay(span(.02), .005, .0004)) for start in np.sort(dice.uniform(.04, .5, 22))]
        yield f"Slide_{i}", at(.72, (0, noise(len(t), 420, 4600, -2, dice=dice) * np.interp(t, [0, .05, .3, .62], [0, 1, .7, 0]) ** 1.3), (0, .5 * thud(88, .16)), *grit)
    t = span(2.5)
    # A small wheel on a cable: it sings higher the faster it goes.
    speed = np.interp(t, [0, .4, 1.6, 2.2, 2.5], [.25, .7, 1, .75, .5])
    phase = np.cumsum(260 + 620 * speed) / RATE
    wheel = (np.sin(TAU * phase) + .5 * np.sin(TAU * 2.02 * phase) + .3 * np.sin(TAU * 3.1 * phase)) * (.7 + .3 * np.sin(TAU * np.cumsum(18 + 30 * speed) / RATE))
    yield "Zip_1", at(2.6, (0, (.45 * wheel + .8 * noise(len(t), 700, 6500, -2, dice=dice)) * speed * np.interp(t, [0, .08, 2.1, 2.5], [0, 1, 1, 0])), (0, .6 * knock(620, .12, .8)))
    # The five that come last: a throat that spits, the mud when it falls, the door of a car, and whoever is only eyes.
    dice = np.random.default_rng(91)
    for i, f in enumerate((150, 176), 1):
        t = span(.3)
        yield f"Spit_{i}", at(.46, (0, .7 * zombie(f, .26, [([(420, 90, 1), (980, 160, .6)], ([0, 1], [1, .3]))], dice)), (.1, .8 * noise(len(t), 700, 5200, dice=dice) * decay(t, .05, .004)), (.12, .6 * glide(t, f * 3.4, f * 1.2, .05) * decay(t, .06, .002)))
    for i, f in enumerate((130, 112), 1):
        t = span(.5)
        drops = [(start, dice.uniform(.15, .35) * glide(span(.06), dice.uniform(500, 1100), dice.uniform(900, 1700), .03) * decay(span(.06), .015, .001)) for start in np.sort(dice.uniform(.06, .4, 9))]
        yield f"Splat_{i}", at(.62, (0, .9 * thud(f, .16)), (0, noise(len(t), 260, 3400, -3, dice=dice) * decay(t, .08, .002)), (.03, .5 * noise(len(t), 1200, 6500, dice=dice) * decay(t, .04, .002)), *drops)
    for i, f in enumerate((296, 340), 1):
        t = span(.9)
        sheet = modes(t, [(f, 1, .16), (f * 1.52, .8, .12), (f * 2.41, .7, .1), (f * 3.17, .5, .07), (f * 4.66, .4, .05), (f * 6.9, .25, .03)])
        rattle = [(start, .22 * noise(int(.03 * RATE), 1800, 7000, dice=dice) * decay(span(.03), .008, .0004)) for start in (.05, .09, .15, .22)]
        yield f"Clang_{i}", at(.95, (0, sheet), (0, .7 * thud(96, .2)), (0, .6 * noise(int(.05 * RATE), 1500, 9000, dice=dice) * decay(span(.05), .01, .0004)), *rattle)
    for i, f in enumerate((74, 82), 1):
        t = span(1.5)
        air = sum(noise(len(t), low, low * 1.5, dice=dice) * level for low, level in ((480, 1), (1250, .7), (2600, .4)))
        breath = air * (.6 + .4 * np.sin(TAU * (3.1 + i * .5) * t)) * np.interp(t, [0, .35, .8, 1.5], [0, 1, .7, 0])
        yield f"ShadeVoice_{i}", at(1.6, (0, .9 * breath), (.1, .35 * zombie(f, 1.3, [([(330, 80, 1), (760, 120, .4)], ([0, .5, 1], [.4, 1, .2]))], dice)))


# ---- Files -----------------------------------------------------------------------------------

def write(name, signal, peak):
    signal = signal - signal.mean()
    signal = signal / np.abs(signal).max() * peak
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as file:
        file.setnchannels(1)
        file.setsampwidth(2)
        file.setframerate(RATE)
        file.writeframes(np.round(signal * 32767).astype("<i2").tobytes())
    return signal


def finish(signal):
    """Effects end in silence, so they never click."""
    tail = int(.012 * RATE)
    signal = signal.copy()
    signal[-tail:] *= np.linspace(1, 0, tail)
    signal[:16] *= np.linspace(0, 1, 16)
    return signal


def main():
    os.makedirs(OUT, exist_ok=True)
    check = "check" in sys.argv[1:]
    made = [(name, write(name, finish(signal), .8), False) for name, signal in effects()]
    made += [(name, write(name, build(), .6), True) for name, build in (("Music_Hub", hub_music), ("Music_Horde", horde_music), ("Ambience_Night", night))]
    made += [(name, write(name, finish(signal), .8), False) for name, signal in quick_games()]
    made += [(name, write(name, finish(signal), .8), False) for name, signal in forest()]
    made.append(("Ambience_Day", write("Ambience_Day", day(), .6), True))
    made.append(("Ambience_Dawn", write("Ambience_Dawn", dawn(), .5), True))
    made += [(name, write(name, finish(signal), .8), False) for name, signal in undead()]
    made += [(name, write(name, finish(signal), .8), False) for name, signal in passages()]
    made += [(name, write(name, finish(signal), .8), False) for name, signal in piano()]
    made += [(name, write(name, finish(signal), .8), False) for name, signal in dread()]
    made += [(name, write(name, finish(signal), .8), False) for name, signal in billetes()]
    made += [(name, write(name, finish(signal), .8), False) for name, signal in boons()]
    print(len(made), "files,", round(sum(len(s) for _, s, _ in made) * 2 / 1e6, 1), "MB in", OUT)
    if not check:
        return
    failed = 0
    for name, s, loops in made:
        spectrum = np.abs(np.fft.rfft(s)) ** 2
        center = (spectrum * np.fft.rfftfreq(len(s), 1 / RATE)).sum() / spectrum.sum()
        rms = 20 * np.log10(np.sqrt((s ** 2).mean()))
        # A joint is clean when its step is no larger than the steps inside the sound.
        joint = abs(s[0] - s[-1]) / np.percentile(np.abs(np.diff(s)), 99.5) if loops else max(abs(s[0]), abs(s[-1])) * 100
        # What is left of it on a small speaker.
        phone = rms + 10 * np.log10((spectrum / (1 + (250 / np.maximum(np.fft.rfftfreq(len(s), 1 / RATE), 1)) ** 4)).sum() / spectrum.sum())
        bad = not np.isfinite(s).all() or joint > 1 or phone < -34
        failed += bad
        print(f"  {name:16} {len(s) / RATE:5.2f} s  rms {rms:6.1f} dB  phone {phone:6.1f} dB  centre {center:5.0f} Hz  joint {joint:.2f}{'  FAULT' if bad else ''}")
    sys.exit(1 if failed else 0)


if __name__ == "__main__":
    main()
