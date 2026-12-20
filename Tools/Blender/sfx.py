"""Thudland toy SFX, synthesized from scratch (original work, no licence needed).
Writes 16-bit mono 22.05 kHz WAVs to <outdir>. Usage: python3 sfx.py <outdir>"""
import numpy as np, wave, sys, os

SR = 22050
OUT = sys.argv[1]; os.makedirs(OUT, exist_ok=True)
rng = np.random.default_rng(7)

def t(sec): return np.arange(int(SR * sec)) / SR
def env(n, a=0.005, d=0.2, curve=4.0):
    x = np.arange(n) / SR
    e = np.minimum(1.0, x / max(a, 1e-4)) * np.exp(-np.maximum(0, x - a) * curve / max(d, 1e-4))
    return e
def lp(x, k):                       # one-pole low-pass, k in (0,1]: smaller = darker
    y = np.empty_like(x); acc = 0.0
    for i, v in enumerate(x): acc += k * (v - acc); y[i] = acc
    return y
def hp(x, k): return x - lp(x, k)
def sweep(f0, f1, sec, shape=1.0):
    n = int(SR * sec); u = np.linspace(0, 1, n) ** shape
    f = f0 + (f1 - f0) * u
    return 2 * np.pi * np.cumsum(f) / SR
def noise(sec): return rng.uniform(-1, 1, int(SR * sec))
def mix(*arrs):
    n = max(len(a) for a in arrs); out = np.zeros(n)
    for a in arrs: out[:len(a)] += a
    return out
def save(name, x, gain=0.9):
    x = np.asarray(x, dtype=np.float64)
    fade = min(len(x), 220); x[-fade:] *= np.linspace(1, 0, fade)
    x = x / (np.max(np.abs(x)) + 1e-9) * gain
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((x * 32767).astype(np.int16).tobytes())

# rubber squeak (toy hammer): rising pitch with fast vibrato, slightly nasal
for i, (f0, f1) in enumerate([(820, 1500), (900, 1650), (760, 1380)]):
    ph = sweep(f0, f1, 0.22, 0.6) + 0.35 * np.sin(2 * np.pi * 34 * t(0.22))
    x = np.sin(ph) + 0.35 * np.sin(2 * ph) + 0.15 * np.sin(3 * ph)
    save(f"squeak_{i}", x * env(len(x), 0.01, 0.12, 2.5))

# rubber chicken squawk: harsh buzzy wail, pitch rises then falls
ph = np.concatenate([sweep(420, 980, 0.18, 0.7), sweep(980, 620, 0.32, 1.2)])
ph = np.cumsum(np.gradient(ph)) + 0.6 * np.sin(2 * np.pi * 23 * np.arange(len(ph)) / SR)
saw = ((ph / (2 * np.pi)) % 1.0) * 2 - 1
x = lp(saw, 0.35) + 0.25 * noise(len(saw) / SR)
save("squawk", x * env(len(x), 0.02, 0.4, 2.0))

# pop (cork / confetti start)
a = np.sin(sweep(900, 180, 0.09, 0.5)); b = hp(noise(0.09), 0.3)
x = mix(a * env(len(a), 0.001, 0.03, 3), 0.6 * b * env(len(b), 0.0005, 0.015, 3))
save("pop", x)

# confetti burst: pop + crackle tail
crack = np.zeros(int(SR * 0.7))
for k in range(60):
    p = int(rng.uniform(0.03, 0.65) * SR); L = int(SR * 0.006)
    crack[p:p + L] += rng.uniform(0.2, 0.7) * hp(noise(L / SR), 0.4) * np.linspace(1, 0, L)[:len(crack[p:p + L])]
x = mix(np.sin(sweep(700, 150, 0.12, 0.5)) * env(int(SR * 0.12), 0.001, 0.05, 3), crack)
save("confetti", x)

# boom (party bomb): sub thump + noise body + crackle
thump = np.sin(sweep(110, 38, 1.2, 0.4)); thump = thump * env(len(thump), 0.002, 0.5, 3)
body = lp(noise(1.2), 0.08); body = body * env(len(body), 0.003, 0.6, 3.5) * 2.2
x = mix(thump * 1.2, body, 0.4 * crack)
save("boom", x)

# splash (water balloon)
x = hp(noise(0.6), 0.25); x = x * env(len(x), 0.003, 0.25, 3)
for k in range(12):
    f = rng.uniform(500, 1400); s0 = int(rng.uniform(0.05, 0.4) * SR); L = int(SR * 0.05)
    seg = np.sin(sweep(f, f * 1.8, 0.05)) * np.linspace(1, 0, L) * 0.4
    x[s0:s0 + L] += seg[:len(x[s0:s0 + L])]
save("splash", x)

# whoosh (throw, swing): band-passed noise swell
x = hp(lp(noise(0.45), 0.25), 0.05); x = x * np.sin(np.pi * np.linspace(0, 1, len(x))) ** 1.5
save("whoosh", x, 0.7)

# boing (trampoline, spring glove)
ph = sweep(260, 130, 0.5, 0.6) + 0.5 * np.sin(2 * np.pi * 14 * t(0.5))
x = (np.sin(ph) + 0.3 * np.sin(2.01 * ph)) * env(len(ph), 0.003, 0.3, 2.5)
save("boing", x)

# punch (spring glove hit): thump + click
a = np.sin(sweep(160, 60, 0.25, 0.5)); b = hp(noise(0.25), 0.5)
x = mix(a * env(len(a), 0.001, 0.08, 3), 0.5 * b * env(len(b), 0.0005, 0.01, 3))
save("punch", x)

# plunger thwock (stick)
a = np.sin(sweep(520, 300, 0.3, 0.3)); b = lp(noise(0.3), 0.2)
x = mix(a * env(len(a), 0.001, 0.09, 3), 0.3 * b * env(len(b), 0.001, 0.03, 3))
save("thwock", x)

# bubble blow + pop
a = np.sin(sweep(300, 1200, 0.2, 2.0)); save("bubble", a * env(len(a), 0.02, 0.1, 2) * 0.8)
a = np.sin(sweep(1800, 500, 0.08, 0.5)); b = hp(noise(0.08), 0.5)
save("bubble_pop", mix(a * env(len(a), 0.0005, 0.02, 3), 0.3 * b * env(len(b), 0.0003, 0.008, 3)))

# fuse hiss (loopable 1 s)
x = hp(noise(1.0), 0.6) * (0.7 + 0.3 * np.sin(2 * np.pi * 9 * t(1.0)))
save("fuse", x, 0.5)

# magnet hum (loopable 1 s, 120 Hz family)
x = sum(a * np.sin(2 * np.pi * f * t(1.0)) for f, a in [(120, 1), (240, 0.5), (360, 0.3), (600, 0.12)])
x *= 0.85 + 0.15 * np.sin(2 * np.pi * 6 * t(1.0))
save("magnet", x, 0.55)

# leaf blower (loopable 1 s): low noise roar + motor buzz
saw = ((165 * t(1.0)) % 1.0) * 2 - 1
x = lp(noise(1.0), 0.12) * 1.5 + 0.35 * lp(saw, 0.3)
save("blower", x, 0.6)

# kart engine (loopable 1 s): put-put 2-stroke
base = 48
x = np.zeros(SR)
for k in range(base):
    s0 = int(k * SR / base); L = int(SR * 0.012)
    x[s0:s0 + L] += lp(noise(L / SR), 0.3) * np.linspace(1, 0, L)
x = lp(x, 0.25) + 0.3 * np.sin(2 * np.pi * base * 2 * t(1.0))
save("engine", x, 0.6)

# rocket roar (loopable 1 s)
x = lp(noise(1.0), 0.35) + 0.6 * lp(noise(1.0), 0.05)
save("rocket", x, 0.65)

# moo-ish bellow (bull), bleat (goat), honk (ostrich)
def voice(f0, f1, sec, vib, nasal, name, rough=0.0):
    ph = sweep(f0, f1, sec, 0.8) + vib[0] * np.sin(2 * np.pi * vib[1] * t(sec))
    saw = ((ph / (2 * np.pi)) % 1.0) * 2 - 1
    x = lp(saw, nasal) + rough * lp(noise(sec), 0.2)
    save(name, x * env(len(x), 0.06, sec * 0.7, 1.6))
voice(140, 95, 0.9, (0.4, 5), 0.12, "bull", 0.15)
voice(520, 480, 0.6, (3.5, 11), 0.3, "goat", 0.05)
voice(240, 330, 0.35, (0.8, 7), 0.25, "ostrich", 0.2)

# UI: tap, spawn plop, unlock chime
a = np.sin(sweep(1200, 900, 0.05)); save("ui_tap", a * env(len(a), 0.001, 0.02, 3), 0.6)
a = np.sin(sweep(300, 700, 0.18, 0.5)); save("spawn", a * env(len(a), 0.003, 0.08, 2.5), 0.7)
x = np.concatenate([np.sin(2 * np.pi * f * t(0.12)) * env(int(SR * 0.12), 0.002, 0.1, 2) for f in (660, 880, 1320)])
save("chime", x, 0.7)
print("ok", len(os.listdir(OUT)))

# ---------------- disasters
# wind (tornado), loopable 2 s: band-limited noise with slow swirl LFO and a whistle
x = lp(noise(2.0), 0.18) * (0.6 + 0.4 * np.sin(2 * np.pi * 0.5 * t(2.0)) ** 2)
x += 0.15 * np.sin(2 * np.pi * (520 + 80 * np.sin(2 * np.pi * 0.5 * t(2.0))) * t(2.0))
save("wind", x, 0.6)
# wave roar (tsunami), 4 s swell
x = lp(noise(4.0), 0.12) * np.sin(np.pi * np.linspace(0, 1, int(SR * 4.0))) ** 0.8 + 0.4 * hp(noise(4.0), 0.3) * np.linspace(0, 1, int(SR * 4.0)) ** 3
save("wave", x, 0.8)
# meteor whistle (falling), 0.9 s descending
a = np.sin(sweep(1800, 500, 0.9, 1.4)); save("whistle", a * np.linspace(0.2, 1, len(a)) * 0.6 + 0.2 * lp(noise(0.9), 0.3), 0.55)
# meteor impact: shorter boom
thump = np.sin(sweep(140, 45, 0.6, 0.4)); thump = thump * env(len(thump), 0.001, 0.25, 3)
body = lp(noise(0.6), 0.15); body = body * env(len(body), 0.002, 0.25, 3.5) * 1.6
save("impact", mix(thump, body), 0.9)
# black hole hum, loopable 2 s: deep wobbling drone
x = sum(a * np.sin(2 * np.pi * f * t(2.0) + 0.8 * np.sin(2 * np.pi * 0.5 * t(2.0))) for f, a in [(55, 1), (110, 0.5), (82.5, 0.35)])
x += 0.25 * lp(noise(2.0), 0.05)
save("hum", x, 0.7)
# implode / spit-out: reverse whoosh then pop
w = hp(lp(noise(0.6), 0.3), 0.05); w = w * np.linspace(0, 1, len(w)) ** 2
p = np.sin(sweep(200, 900, 0.15, 0.5)); p = p * env(len(p), 0.001, 0.06, 3)
save("implode", np.concatenate([w, p]), 0.9)
print("disaster sfx ok")
