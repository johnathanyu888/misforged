import glob, os, re, subprocess, sys
import numpy as np

SR = 44100
source, out = sys.argv[1], sys.argv[2] if len(sys.argv) > 2 else os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Resources", "Sounds")
os.makedirs(out, exist_ok=True)


def find(name):
    pack, _, name = name.rpartition("/")
    hits = [p for p in glob.glob(os.path.join(source, "**", "*.*"), recursive=True) if "__MACOSX" not in p and pack in p and p.lower().endswith((".wav", ".ogg", ".mp3")) and (os.path.basename(p)[:-4].lower() == name.lower() or os.path.basename(p).lower().startswith(name.lower() + "_") and "48khz" in name.lower() + os.path.basename(p).lower() or re.fullmatch(re.escape(name.lower()) + r"_s\d\d\.wav", os.path.basename(p).lower()))]
    assert len(hits) == 1, (name, hits)
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", hits[0], "-ac", "1", "-ar", str(SR), "-f", "f32le", "-"], capture_output=True, check=True).stdout
    return np.frombuffer(raw, "<f4").astype(float)


def loud(a):
    k = SR // 100
    return np.sqrt((a[: len(a) // k * k].reshape(-1, k) ** 2).mean(1) + 1e-12)


def bend(a, by):
    n = int(len(a) / by)
    return np.interp(np.arange(n) * by, np.arange(len(a)), a)


def blend(*parts):
    parts = [(bend(find(take), by), gain, at) for take, gain, at, by in parts]
    a = np.zeros(max(len(b) + int(at * SR) for b, _, at in parts))
    for b, gain, at in parts:
        k = int(at * SR)
        a[k : k + len(b)] += b / loud(b).max() * 10 ** (gain / 20)
    return a


def write(name, a, quality="5"):
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "f32le", "-ar", str(SR), "-ac", "1", "-i", "-", "-c:a", "libvorbis", "-q:a", quality, os.path.join(out, name + ".ogg")], input=a.astype("<f4").tobytes(), check=True)


hall = np.random.default_rng(7).standard_normal(int(1.1 * SR))
hall = np.fft.irfft(np.fft.rfft(hall) / (1 + (np.fft.rfftfreq(len(hall), 1 / SR) / 2600) ** 2), len(hall)) * np.exp(-np.arange(len(hall)) / SR * 5.2)
hall[: int(0.014 * SR)] = 0
hall /= np.sqrt((hall**2).sum())
WET = {"clang": 0.30, "parry": 0.34, "hammer": 0.26, "slam": 0.30, "boom": 0.24, "stomp": 0.16, "tread": 0.12, "foot": 0.08, "cut": 0.10, "gash": 0.10, "stab": 0.10, "bash": 0.12, "punch": 0.14, "thump": 0.10, "break": 0.26, "guard": 0.22, "fall": 0.18, "drop": 0.20, "say": 0.16, "hurt": 0.16, "die": 0.22, "held": 0.12, "thrown": 0.24, "el": 0.18, "swing": 0.06, "draw": 0.18, "sheathe": 0.14, "enrage": 0.26, "champion": 0.30, "chop": 0.16, "chip": 0.18, "beat": 0.16}


def room(a, wet):
    n = len(a) + len(hall)
    b = np.fft.irfft(np.fft.rfft(a, n) * np.fft.rfft(hall, n), n)
    return np.concatenate([a, np.zeros(len(hall))]) + b * wet


def soften(a, above=9500):
    s = np.fft.rfft(a)
    return np.fft.irfft(s / np.sqrt(1 + (np.fft.rfftfreq(len(a), 1 / SR) / above) ** 4), len(a))


def make(name, take, long, level=-8, back=False, lead=0.02):
    a = find(take) if isinstance(take, str) else take
    wet = WET.get(re.sub(r"[-\d].*", "", name), 0)
    e = loud(a)
    start = max(0, int((np.argmax(e > e.max() * 0.25) * 0.01 - lead) * SR))
    a = a[start : start + int(long * SR)].copy()
    a *= 10 ** (level / 20) / loud(a).max()
    fade = min(int(min(0.45 * long, 0.5) * SR), len(a) // 2)
    a[-fade:] *= np.cos(np.linspace(0, np.pi / 2, fade)) ** 2
    a = soften(a)
    if wet and not back:
        a = room(a, wet)[: int((long + 0.25 + 1.6 * wet) * SR)]
        tail = min(len(a) // 3, int(0.3 * SR))
        a[-tail:] *= np.linspace(1, 0, tail) ** 2
    if back:
        a = a[::-1].copy()
    a[:200] *= np.linspace(0, 1, 200)
    a[-200:] *= np.linspace(1, 0, 200)
    a = np.tanh(a * 1.05) * 0.82
    write(name, a)


for kind, word in dict(fire="Fire", water="Water", wind="Wind", earth="Earth", ice="Ice", lightning="Lightning", plant="Plant").items():
    for i in range(1, 6):
        make(f"el-{kind}{i}", f"{word} Spell Impact {i}", 1.7)
for i, n in enumerate((10, 12, 2, 4), 1):
    make(f"grace{i}", f"Healing Spell Impact {n}", 1.3)
for i, n in enumerate((1, 6), 1):
    make(f"reveal{i}", f"Healing Spell Impact {n}", 2.4)
make("rise1", "Healing Spell Impact 12", 0.55, back=True)
make("rise2", "Healing Spell Impact 4", 0.55, back=True)
for i, n in enumerate((3, 5, 1), 1):
    make(f"rush{i}", f"Wind Spell Impact {n}", 0.6)
for i in range(2):
    make(f"boom{i + 1}", f"low_frequency_explosion_00{i}_48kHz_16bit_{2 - i}s", 1.4, -6)
for i in range(5):
    make(f"thump{i + 1}", f"impact_punch_heavy_00{i}_48kHz_16bit_{(0.65, 0.54, 0.46, 0.47, 0.54)[i]}s", 0.45, -6)


def lighten(a, below=170):
    s = np.fft.rfft(a)
    f = np.fft.rfftfreq(len(a), 1 / SR)
    return np.fft.irfft(s * np.clip((f / below) ** 2, 0, 1), len(a))


def many(name, long, *takes, level=-8, by=1.0, light=False):
    for i, t in enumerate(takes, 1):
        a = t if isinstance(t, np.ndarray) else bend(find(t), by)
        make(name + (str(i) if len(takes) > 1 else ""), lighten(a) if light else a, long, level)


heavy = [f"impact_punch_heavy_00{i}_48kHz_16bit_{(0.65, 0.54, 0.46, 0.47, 0.54)[i]}s" for i in range(5)]
medium = [f"impact_punch_medium_00{i}_48kHz_16bit_{(0.36, 0.35, 0.42, 0.36, 0.44)[i]}s" for i in range(5)]
slice1, slice2 = "knife_slice_48kHz_16bit_0.51s", "knife_slice2_48kHz_16bit_0.56s"
many("cut", 0.6, *[blend((k, 0, 0, a), (f"sword.{q}", -9, 0, 1.15), (f"slime_{w}", -5, 0.03, b), (medium[i], -7, 0.01, 0.8)) for i, (k, a, q, w, b) in enumerate(((slice1, 1.0, 1, "05", 1.0), (slice2, 0.92, 2, "10", 0.9), (slice1, 1.12, 7, "12", 1.1), (slice2, 1.05, 9, "07", 0.95)))], level=-6)
many("gash", 0.5, *[blend((k, 0, 0, a), (f"blade_0{q}", -4, 0, 1), (f"slime_{w}", -7, 0.02, 1.2)) for k, a, q, w in ((slice2, 1.15, 3, "03"), (slice1, 1.25, 1, "09"), (slice2, 1.3, 2, "13"))])
many("stab", 0.55, *[blend((k, 0, 0, a), (f"slime_{w}", -3, 0.03, 0.85), (medium[i], -4, 0, 0.75), (f"sword.{q}", -12, 0.05, 1.3)) for i, (k, a, w, q) in enumerate(((slice2, 0.95, "06", 3), (slice1, 0.85, "11", 4), (slice2, 1.05, "14", 10)))])
many("bash", 0.45, *[blend((m, 0, 0, 0.95), (f"wood_hit_0{i + 1}", -9, 0, 0.7), ("book_04", -10, 0, 0.9)) for i, m in enumerate(medium)])
many("punch", 0.5, *[blend((h, 0, 0, 1.05), (medium[i], -3, 0.004, 1.2), (f"swish-{q}", -13, 0, 1.2), ("book_04", -9, 0, 0.75)) for i, (h, q) in enumerate(zip(heavy, (4, 7, 9, 2, 11)))], level=-6)
many("fist", 0.3, *[blend((f"swish-{q}", 0, 0, 0.9), ("paper_02", -16, 0, 1)) for q in (2, 5, 8)], level=-14)
many("clang", 1.0, *[blend((f"sword_clash.{c}", 0, 0, a), (f"metal_hit_0{h}", -8, 0, 1.1)) for c, a, h in ((1, 1, 1), (3, 0.96, 2), (7, 1.03, 4), (10, 1, 5), (5, 0.9, 3), (8, 1.06, 1))])
stone, gravel = "steps/stone01", "steps/gravel"
many("foot", 0.28, *[blend((stone, 0, 0, a), (gravel, -15 + g, 0, b), (heavy[i % 5], -20, 0, 1.3)) for i, (a, b, g) in enumerate(((1, 1.1, 0), (0.93, 1, 2), (1.07, 1.2, -1), (0.97, 0.9, 1), (1.03, 1.3, 0), (0.9, 1.1, 2)))], level=-14)
many("grass", 0.36, *[blend((t, 0, 0, a), ("steps/mud02", -12, 0, 1)) for t, a in (("steps/leaves01", 1), ("steps/leaves02", 1), ("steps/leaves01", 0.88), ("steps/leaves02", 1.12))], level=-14)
many("tread", 0.32, *[blend((stone, 0, 0, a), (gravel, -11, 0, 0.9), (heavy[i], -10, 0, 0.8)) for i, a in enumerate((0.82, 0.76, 0.88, 0.8))], level=-11)
many("stomp", 0.5, *[blend((stone, -2, 0, a), (heavy[i], 0, 0, 0.62), (f"metal_{m}", -12, 0.02, 0.8), (k, -13, 0.03, 0.8)) for i, (a, m, k) in enumerate(((0.62, "07", "keys_03"), (0.58, "09", "chain_02"), (0.66, "10", "keys_02"), (0.6, "07", "chain_01")))], level=-8)
many("fall", 0.8, *[blend((heavy[i], 0, 0, 0.55), (stone, -8, 0.04, 0.7), (extra, -9, 0.05, 0.9)) for i, extra in enumerate(("wood_slam_04", "slam_03", "wood-metal/misc_03"))], level=-7)
many("grab", 0.2, *[blend(("paper_02", 0, 0, a), (medium[i], -8, 0, 1.5)) for i, a in enumerate((1, 1.2, 0.9))], level=-16)
many("grab-stone", 0.3, "item_stone_02", "item_stone_03", "stones_02", level=-13)
many("grab-wood", 0.25, "item_wood_02", "item_wood_01", "wood_02", level=-13)
many("grab-metal", 0.35, "tools_08", "wood-metal/tools_05", "100-CC0-SFX/metal_05", level=-14)
many("grab-gem", 0.5, "item_gem_01", "item_gem_02", "item_gem_03", level=-15)
many("drop-stone", 0.4, *[blend((f"stones_0{i}", 0, 0, 0.9), (stone, -6, 0, 0.8)) for i in (1, 3, 4)], level=-10)
many("drop-wood", 0.45, "wood_falling_01", "wood_falling_03", "wood_hit_06", level=-11)
many("drop-metal", 0.7, blend(("metal_falling_02", 0, 0, 0.9), (stone, -10, 0, 0.8)), blend(("metal_hit_02", 0, 0, 0.8), (stone, -10, 0, 0.8)), blend(("100-CC0-SFX/metal_01", 0, 0, 0.8), (stone, -10, 0, 0.9)), level=-11)
many("drop-gem", 0.5, "item_gem_02", "glass_01", by=0.9, level=-14)
many("splash", 0.6, "splash_03", "splash_05", "splash_09", level=-12)
many("link", 0.5, *[blend((f"Healing Spell Impact {n}", 0, 0, 1.25), ("item_gem_04", -9, 0, 1.2)) for n in (12, 10, 4)], level=-15)
many("squeeze", 0.7, *[blend((f"Healing Spell Impact {n}", 0, 0, 0.8), ("low_frequency_explosion_001_48kHz_16bit_1s", -9, 0, 1.4)) for n in (8, 9)], level=-13)
many("stretch", 0.7, blend(("Wind Spell Impact 2", 0, 0, 0.8), ("Healing Spell Impact 11", -8, 0, 0.9)), blend(("Wind Spell Impact 4", 0, 0, 0.75), ("Healing Spell Impact 13", -8, 0, 0.9)), level=-13)
many("empty", 0.5, blend(("Healing Spell Impact 12", 0, 0, 0.55), ("wood_hammer_01", -10, 0, 0.6)), level=-14)
many("combo", 0.8, *[blend((f"sword.{q}", -7, 0, 1.2), (f"Healing Spell Impact {n}", 0, 0, 1.1), ("gong_02", -16, 0, 1.6)) for q, n in ((8, 5), (6, 7), (5, 14))], level=-9)
many("champion", 1.8, blend(("gong_01", -3, 0, 0.6), ("monster_06", 0, 0.12, 0.6), ("low_frequency_explosion_000_48kHz_16bit_2s", -3, 0, 0.9)), level=-7)
many("enrage", 1.4, blend(("roar_01", 0, 0, 0.75), ("spell_fire_01", -6, 0, 0.8), (heavy[0], -3, 0, 0.6)), blend(("roar_03", 0, 0, 0.8), ("spell_fire_02", -6, 0, 0.8), (heavy[2], -3, 0, 0.6)), level=-7)
many("menu", 0.8, blend(("metal_open_01", 0, 0, 0.8), (stone, -8, 0, 0.7), ("spell_fire_07", -12, 0.05, 1)), level=-11)
many("shut", 0.6, blend(("metal_close_01", 0, 0, 0.85), (stone, -8, 0, 0.7)), level=-12)
many("hover", 0.12, "switch_01", "switch_02", by=1.15, level=-22)
react = dict(steam=("spell_fire_03", 1.5, 1.1), ember=("spell_fire_07", 1.2, 0.7), molten=("bubble_01", 0.7, 0.6), spray=("splash_06", 1.35, 0.6), grit=("steps/gravel", 1.3, 0.5), sprout=("Plant Spell Impact 2", 1.3, 0.7))
for word, (take, by, long) in react.items():
    many("react-" + word, long, bend(find(take), by), bend(find(take), by * 0.88), bend(find(take), by * 1.12), level=-20, light=True)
many("hammer", 0.6, *[blend((f"sword_clash.{c}", -5, 0, 0.62), (f"metal_hit_0{h}", 0, 0, 0.8), ("wood_hammer_02", -4, 0, 0.8)) for c, h in ((2, 1), (4, 3), (5, 4), (8, 5))], level=-6)
many("parry", 0.8, *[blend((f"sword_clash.{c}", 0, 0, 0.85), ("metal_slam_01", -5, 0, 1)) for c in (6, 9, 4)], level=-6)
many("swing", 0.4, *[blend((f"Wind Spell Impact {w}", 0, 0, 1.9), (f"swish-{q}", -3, 0.05, 1)) for w, q in ((1, 7), (2, 9), (3, 4), (5, 3))])
many("draw", 0.7, "sword.5", "sword.6", "sword.8")
many("sheathe", 0.6, "sword.4", "sword.3")
many("throw", 0.5, blend(("Wind Spell Impact 4", 0, 0, 1.6), ("sword.6", -12, 0, 1)))
many("break", 1.1, blend(("sword_clash.2", 0, 0, 0.8), ("glass_05", -4, 0.02, 0.7), ("metal_falling_01", -7, 0.1, 1)), level=-6)
many("snap", 0.7, blend(("wood_breaking_02", 0, 0, 0.7), ("sword_clash.5", -3, 0, 0.75)), level=-6)
many("slam", 0.8, blend(("slam_02", 0, 0, 0.8), ("stones_03", -6, 0.02, 0.9)), blend(("slam_03", 0, 0, 0.8), ("stones_01", -6, 0.02, 0.9)), level=-6)
many("melt", 1.0, blend(("spell_fire_06", 0, 0, 1), ("bubble_03", -5, 0.1, 0.7)))
many("pour", 1.3, blend(("loop_bubbles_1", 0, 0, 0.8), ("spell_fire_04", -6, 0, 0.8)))
many("hiss", 1.6, blend(("splash_08", 0, 0, 0.9), ("spell_fire_03", -2, 0.05, 1.5)), blend(("splash_13", 0, 0, 0.9), ("spell_fire_03", -2, 0.05, 1.4)))
many("cool", 0.9, blend(("item_gem_04", 0, 0, 0.8), ("bubble_02", -8, 0, 1)))
many("burn", 0.6, "spell_fire_07", "spell_fire_06", by=1.4)
many("lift", 0.5, "100-CC0-SFX/metal_02", "100-CC0-SFX/metal_03")
many("clasp", 0.4, "tools_08", "wood-metal/tools_05")
many("clamp", 0.4, "wood_close_01", "wood_close_02")
many("chop", 0.35, "wood_hit_04", "wood_hit_03", "wood_hit_08", "wood_slam_01")
many("carve", 0.35, "wood_misc_01", "wood_squeak_01", "wood_misc_05")
many("chip", 0.4, "item_stone_01", "stones_04", "stones_01", "item_stone_04")
many("slip", 0.4, "metal_sheet_05", "metal_sheet_01")
many("handle", 0.4, "item_wood_01", "item_wood_03")
many("guard", 0.5, "metal_hit_03", "lock_01")
many("beat", 0.35, "wood_hammer_01", "wood_hammer_02")
many("join", 0.7, blend(("wood_hammer_01", 0, 0, 0.9), ("metal_hit_02", -6, 0, 0.8)))
many("sword", 2.2, blend(("sword.8", 0, 0, 1), ("Healing Spell Impact 6", -4, 0.1, 1), ("gong_01", -10, 0.1, 1)), level=-6)
many("pull", 0.7, "Wind Spell Impact 2", "Wind Spell Impact 4", by=1.3)
many("rift", 1.6, blend(("Lightning Spell Impact 3", -4, 0, 0.6), ("Wind Spell Impact 1", 0, 0, 0.9)), level=-6, light=True)
many("tell", 0.5, "swish-7", "swish-9", by=0.8)
many("press", 0.25, "book_02", "item_gem_01", by=1.2)
many("page", 0.7, "book_01", "book_02", "book_03")
many("step", 0.9, blend(("item_gem_04", 0, 0, 1), ("Healing Spell Impact 4", -6, 0, 1.2)))
many("find", 0.6, "item_coins_02", "item_gem_03", "item_misc_06")
many("warn", 1.2, blend(("gong_02", 0, 0, 1), ("gong_02", -3, 0.35, 0.84)), level=-6)
many("rattle", 0.4, "wood_falling_04", "wood_falling_02", "wood_misc_07")
men = lambda *takes: ["men-" + t for t in takes]
many("say-Bandit", 0.95, *men("3yell8", "3yell5", "3yell14", "3yell15", "3yell12"))
many("hurt-Bandit", 0.5, *men("3grunt4", "3grunt1", "3grunt5", "3grunt3", "3grunt2", "3yell3", "3yell4"))
many("die-Bandit", 1.6, *men("3yell1", "3yell10", "3yell2"))
many("held-Bandit", 0.8, *men("3grunt6", "3yell7"))
many("thrown-Bandit", 1.6, *men("3yell9", "3yell6"))
many("say-Knight", 1.05, *men("yell8", "yell4", "yell3", "yell6"), by=0.93)
many("hurt-Knight", 0.6, *men("yell13", "yell12", "yell7"), by=0.93)
many("die-Knight", 1.7, *[blend((t, 0, 0, 0.93), ("metal_falling_01", -13, 0.5, 0.8)) for t in men("yell1", "yell2", "yell5")])
many("held-Knight", 0.8, *men("yell9"), by=0.93)
many("thrown-Knight", 1.7, *men("yell10", "yell11"), by=0.93)
many("say-Wizard", 0.95, *men("2yell9", "2yell2", "2yell11", "2yell3"), by=0.96)
many("hurt-Wizard", 0.55, *men("2yell1", "2yell10", "2yell7"), by=0.96)
many("die-Wizard", 1.4, *men("2yell4"), by=0.96)
many("held-Wizard", 1.0, *men("2yell5"), by=0.96)
many("thrown-Wizard", 1.2, *men("2yell8"), by=0.96)
many("say-Goblin", 0.6, *men("1yell4", "1yell3", "1yell5", "1yell10", "1yell12"), by=1.2)
many("hurt-Goblin", 0.4, *men("1yell15", "1yell9", "1yell7", "1yell1", "1yell6", "1yell2"), by=1.2)
many("die-Goblin", 0.7, *men("1yell13", "1yell11"), by=1.08)
many("held-Goblin", 0.5, *men("1yell14", "1yell16"), by=1.2)
many("thrown-Goblin", 0.6, *men("1yell8"), by=1.08)
many("say-Skeleton", 1.0, *[blend((t, 0, 0, 0.82), (b, -8, 0, 1)) for t, b in zip(men("2yell9", "2yell2", "2yell3"), ("wood_falling_05", "wood_falling_04", "wood_falling_06"))], light=True)
many("hurt-Skeleton", 0.55, *[blend((b, 0, 0, 1), (t, -4, 0, 0.82)) for t, b in zip(men("2yell1", "2yell10"), ("wood_falling_04", "wood_cracking_04"))])
many("die-Skeleton", 1.4, blend(("wood_falling_05", 0, 0, 0.9), ("wood_breaking_01", 0, 0, 0.9), ("wood_falling_06", -4, 0.15, 1), ("men-2yell4", -3, 0, 0.82)))
many("held-Skeleton", 1.0, blend(("men-2yell5", 0, 0, 0.82), ("wood_cracking_04", -5, 0, 0.8)))
many("thrown-Skeleton", 1.2, blend(("men-2yell8", 0, 0, 0.82), ("wood_falling_06", -7, 0.1, 1)))
many("say-HauntedArmor", 1.3, *[blend((t, 0, 0, 0.68), (c, -10, 0, 0.6)) for t, c in zip(men("3yell5", "3yell14", "3yell2"), ("chain_03", "chain_01", "chain_03"))])
many("hurt-HauntedArmor", 0.7, *[blend((m, -2, 0, 0.8), (t, 0, 0, 0.68)) for t, m in zip(men("3grunt6", "3grunt2"), ("metal_hit_03", "metal_sheet_03"))])
many("die-HauntedArmor", 1.8, blend(("metal_falling_01", 0, 0, 0.8), ("men-3yell1", 0, 0, 0.68)))
many("held-HauntedArmor", 1.1, blend(("men-3yell7", 0, 0, 0.68), ("chain_01", -8, 0, 0.6)))
many("thrown-HauntedArmor", 1.6, blend(("men-3yell9", 0, 0, 0.68), ("chain_03", -8, 0, 0.6)))
many("say-Dragon", 1.8, *[blend((roar, 0, 0, 0.9), (rasp, -3, 0.08, 0.45)) for roar, rasp in (("creature_roar_03", "grunt_04"), ("creature_roar_02", "troll_02"), ("monster_03", "cough_03"))], level=-5, light=True)
many("hurt-Dragon", 1.2, blend(("creature_hurt_02", 0, 0, 0.55), ("creature_roar_01", -3, 0, 1)), blend(("hurt_01", 0, 0, 0.45), ("roar_02", -3, 0, 1)), level=-6, light=True)
many("die-Dragon", 2.0, blend(("creature_roar_03", 0, 0, 0.5), ("creature_hurt_02", -2, 0.3, 0.4)), level=-5, light=True)
many("stinger-fight", 2.0, blend(("gong_01", 0, 0, 0.7), ("low_frequency_explosion_000_48kHz_16bit_2s", 0, 0, 1)), level=-6)
many("stinger-dragon", 2.4, blend(("gong_01", 0, 0, 0.5), ("creature_roar_03", 0, 0.3, 0.55)), level=-5)
many("won", 2.4, blend(("gong_01", -4, 0, 1), ("Healing Spell Impact 6", 0, 0.05, 1)))


def loop(name, a, seam, level):
    n = int(seam * SR)
    k = np.sin(np.linspace(0, np.pi / 2, n))
    body = a[n:].copy()
    body[-n:] = body[-n:] * k[::-1] + a[:n] * k
    write(name, np.tanh(body * 10 ** (level / 20) / np.sqrt((body**2).mean())) * 0.85, "4")


loop("loop-fire", lighten(find("fire-1"), 400), 0.4, -20.5)
loop("loop-boil", find("loop_bubbles_1"), 0.4, -24)
loop("loop-water", blend(("loop_water_02", 0, 0, 1), ("loop_rain", -9, 0, 0.8))[: 9 * SR], 0.6, -20)
loop("loop-night", blend(("ambience/crickets", -7, 0, 0.92), ("ambience/forest", 0, 0, 1))[: 11 * SR], 1.2, -27)
for name, take, extra in (("music-forge", "Exploration_0.mp3", []), ("music-fight", "battle_8.mp3", []), ("music-dragon", "war_theme_0.ogg", []), ("lost", "defeat_0.mp3", ["-t", "9", "-af", "loudnorm=I=-17,afade=t=out:st=6.5:d=2.5"])):
    p = glob.glob(os.path.join(source, "**", take), recursive=True)[0]
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", p, "-vn", "-map_metadata", "-1", "-ar", str(SR), "-ac", "2", *(extra or ["-af", "loudnorm=I=-20"]), "-c:a", "libvorbis", "-q:a", "3", os.path.join(out, name + ".ogg")], check=True)
