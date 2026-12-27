import glob, os, subprocess, sys, wave
import numpy as np

SR = 44100
source, out = sys.argv[1], os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Resources", "Sounds")
os.makedirs(out, exist_ok=True)


def find(name):
    hits = [p for p in glob.glob(os.path.join(source, "**", "*.wav"), recursive=True) if os.path.basename(p).lower().startswith(name.lower() + "_")]
    assert len(hits) == 1, (name, hits)
    w = wave.open(hits[0])
    assert w.getsampwidth() == 2
    a = np.frombuffer(w.readframes(w.getnframes()), "<i2").astype(float).reshape(-1, w.getnchannels()).mean(1) / 32768
    n = int(len(a) * SR / w.getframerate())
    return np.interp(np.arange(n) * w.getframerate() / SR, np.arange(len(a)), a)


def loud(a):
    k = SR // 100
    return np.sqrt((a[: len(a) // k * k].reshape(-1, k) ** 2).mean(1) + 1e-12)


def make(name, take, long, level=-8, back=False, lead=0.02):
    a = find(take)
    e = loud(a)
    start = max(0, int((np.argmax(e > e.max() * 0.25) * 0.01 - lead) * SR))
    a = a[start : start + int(long * SR)].copy()
    a *= 10 ** (level / 20) / loud(a).max()
    fade = int(min(0.45 * long, 0.5) * SR)
    a[-fade:] *= np.cos(np.linspace(0, np.pi / 2, fade)) ** 2
    if back:
        a = a[::-1].copy()
    a[:200] *= np.linspace(0, 1, 200)
    a[-200:] *= np.linspace(1, 0, 200)
    a = np.tanh(a * 1.05)
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "f32le", "-ar", str(SR), "-ac", "1", "-i", "-", "-c:a", "libvorbis", "-q:a", "5", os.path.join(out, name + ".ogg")], input=a.astype("<f4").tobytes(), check=True)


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
