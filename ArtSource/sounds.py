import glob, os, re, subprocess, sys
import numpy as np

SR = 44100
source, out = sys.argv[1], os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Resources", "Sounds")
os.makedirs(out, exist_ok=True)


def find(name):
    pack, _, name = name.rpartition("/")
    hits = [p for p in glob.glob(os.path.join(source, "**", "*.*"), recursive=True) if "__MACOSX" not in p and pack in p and p.lower().endswith((".wav", ".ogg")) and (os.path.basename(p)[:-4].lower() == name.lower() or os.path.basename(p).lower().startswith(name.lower() + "_") and "48khz" in name.lower() + os.path.basename(p).lower() or re.fullmatch(re.escape(name.lower()) + r"_s\d\d\.wav", os.path.basename(p).lower()))]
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


def make(name, take, long, level=-8, back=False, lead=0.02):
    a = find(take) if isinstance(take, str) else take
    e = loud(a)
    start = max(0, int((np.argmax(e > e.max() * 0.25) * 0.01 - lead) * SR))
    a = a[start : start + int(long * SR)].copy()
    a *= 10 ** (level / 20) / loud(a).max()
    fade = min(int(min(0.45 * long, 0.5) * SR), len(a) // 2)
    a[-fade:] *= np.cos(np.linspace(0, np.pi / 2, fade)) ** 2
    if back:
        a = a[::-1].copy()
    a[:200] *= np.linspace(0, 1, 200)
    a[-200:] *= np.linspace(1, 0, 200)
    a = np.tanh(a * 1.05)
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
    make(f"bash{i + 1}", f"impact_punch_medium_00{i}_48kHz_16bit_{(0.36, 0.35, 0.42, 0.36, 0.44)[i]}s", 0.4)
make("cut1", "knife_slice_48kHz_16bit_0.51s", 0.45)
make("stab1", "knife_slice2_48kHz_16bit_0.56s", 0.45)


def lighten(a, below=170):
    s = np.fft.rfft(a)
    f = np.fft.rfftfreq(len(a), 1 / SR)
    return np.fft.irfft(s * np.clip((f / below) ** 2, 0, 1), len(a))


def many(name, long, *takes, level=-8, by=1.0, light=False):
    for i, t in enumerate(takes, 1):
        a = t if isinstance(t, np.ndarray) else bend(find(t), by)
        make(name + (str(i) if len(takes) > 1 else ""), lighten(a) if light else a, long, level)


many("hammer", 0.6, *[blend((f"sword_clash.{c}", -5, 0, 0.62), (f"metal_hit_0{h}", 0, 0, 0.8), ("wood_hammer_02", -4, 0, 0.8)) for c, h in ((2, 1), (4, 3), (5, 4), (8, 5))], level=-6)
many("clang", 0.8, "sword_clash.1", "sword_clash.3", "sword_clash.7", "sword_clash.10")
many("parry", 0.8, *[blend((f"sword_clash.{c}", 0, 0, 0.85), ("metal_slam_01", -5, 0, 1)) for c in (6, 9, 4)], level=-6)
many("gash", 0.45, blend(("blade_03", 0, 0, 0.9), ("slime_05", -4, 0, 1)), blend(("blade_03", 0, 0, 1.1), ("slime_10", -4, 0, 1)))
many("swing", 0.4, *[blend((f"Wind Spell Impact {w}", 0, 0, 1.9), (f"swish-{q}", -3, 0.05, 1)) for w, q in ((1, 7), (2, 9), (3, 4), (5, 3))])
many("draw", 0.7, "sword.5", "sword.6", "sword.8")
many("sheathe", 0.6, "sword.4", "sword.3")
many("throw", 0.5, blend(("Wind Spell Impact 4", 0, 0, 1.6), ("sword.6", -12, 0, 1)))
many("break", 1.1, blend(("sword_clash.2", 0, 0, 0.8), ("glass_05", -4, 0.02, 0.7), ("metal_falling_01", -7, 0.1, 1)), level=-6)
many("snap", 0.7, blend(("wood_breaking_02", 0, 0, 0.7), ("sword_clash.5", -3, 0, 0.75)), level=-6)
many("slam", 0.8, blend(("slam_02", 0, 0, 0.8), ("stones_03", -6, 0.02, 0.9)), blend(("slam_03", 0, 0, 0.8), ("stones_01", -6, 0.02, 0.9)), level=-6)
many("fall", 0.6, "wood_slam_04", "slam_03", "wood-metal/misc_03", by=0.9, light=True)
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
many("grab", 0.25, "item_wood_02", "wood_02", "item_misc_01")
many("pull", 0.7, "Wind Spell Impact 2", "Wind Spell Impact 4", by=1.3)
many("rift", 1.6, blend(("Lightning Spell Impact 3", -4, 0, 0.6), ("Wind Spell Impact 1", 0, 0, 0.9)), level=-6, light=True)
many("tell", 0.5, "swish-7", "swish-9", by=0.8)
many("press", 0.25, "book_02", "item_gem_01", by=1.2)
many("page", 0.7, "book_01", "book_02", "book_03")
many("step", 0.9, blend(("item_gem_04", 0, 0, 1), ("Healing Spell Impact 4", -6, 0, 1.2)))
many("find", 0.6, "item_coins_02", "item_gem_03", "item_misc_06")
many("warn", 1.2, blend(("gong_02", 0, 0, 1), ("gong_02", -3, 0.35, 0.84)), level=-6)
many("foot", 0.25, "stones_04", "wood_hit_09", "wood_hit_05", "wood_hit_07", by=0.9)
many("tread", 0.3, "stones_04", "item_stone_01", "wood_hit_09", by=0.8, light=True)
many("stomp", 0.5, blend(("metal_07", 0, 0, 1), ("keys_03", -8, 0, 0.8)), blend(("metal_09", 0, 0, 1), ("keys_02", -8, 0, 0.8)), blend(("metal_10", 0, 0, 1), ("chain_02", -10, 0, 0.6)))
many("rattle", 0.4, "wood_falling_04", "wood_falling_02", "wood_misc_07")
many("say-Goblin", 0.9, "goblin-4", "goblin-12", "goblin-15", "goblin-9")
many("hurt-Goblin", 0.4, "goblin-7", "goblin-14", "goblin-2")
many("die-Goblin", 1.0, "goblin-3")
many("say-Skeleton", 0.9, "creature_misc_05", "skeleton2sfx_0", "wood_falling_05")
many("hurt-Skeleton", 0.4, "wood_falling_04", "wood_cracking_04")
many("die-Skeleton", 1.2, blend(("wood_falling_05", 0, 0, 0.9), ("wood_breaking_01", 0, 0, 0.9), ("wood_falling_06", -4, 0.15, 1)))
many("say-Knight", 0.9, "grunt_02", "grunt_03", "troll_02")
many("hurt-Knight", 0.5, "hurt_04", "hurt_05")
many("die-Knight", 1.2, blend(("grunt_01", 0, 0, 0.9), ("metal_falling_01", -7, 0.3, 0.8)))
many("say-Bandit", 0.8, "grunt_04", "grunt_05", "troll_03")
many("hurt-Bandit", 0.5, "hurt_03", "hurt_05")
many("die-Bandit", 0.9, "creature_hurt_02")
many("say-HauntedArmor", 1.2, blend(("monster_06", 0, 0, 0.7), ("chain_03", -10, 0, 0.6)), blend(("monster_03", 0, 0, 0.7), ("chain_01", -10, 0, 0.6)))
many("hurt-HauntedArmor", 0.6, "metal_hit_03", "metal_sheet_03", by=0.8)
many("die-HauntedArmor", 1.5, blend(("metal_falling_01", 0, 0, 0.8), ("monster_06", -3, 0, 0.6)))
many("say-Wizard", 1.0, "monster_07", "creature/weird_01", "creature/misc_05", light=True)
many("hurt-Wizard", 0.5, "hurt_01", "hurt_03", by=0.85)
many("die-Wizard", 1.1, blend(("scream_02", 0, 0, 0.8), ("Healing Spell Impact 2", -8, 0, 0.8)))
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
    write(name, np.tanh(body * 10 ** (level / 20) / np.sqrt((body**2).mean())), "4")


loop("loop-fire", lighten(find("fire-1"), 400), 0.4, -18)
loop("loop-boil", find("loop_bubbles_1"), 0.4, -24)
for name, take, extra in (("music-forge", "Exploration_0.mp3", []), ("music-fight", "battle_8.mp3", []), ("music-dragon", "war_theme_0.ogg", []), ("lost", "defeat_0.mp3", ["-t", "9", "-af", "loudnorm=I=-17,afade=t=out:st=6.5:d=2.5"])):
    p = glob.glob(os.path.join(source, "**", take), recursive=True)[0]
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", p, "-vn", "-map_metadata", "-1", "-ar", str(SR), "-ac", "2", *(extra or ["-af", "loudnorm=I=-20"]), "-c:a", "libvorbis", "-q:a", "3", os.path.join(out, name + ".ogg")], check=True)
