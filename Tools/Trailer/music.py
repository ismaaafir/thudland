# Thudland trailer music: original 128 BPM bouncy toy-pop loop, synthesised here (no third-party audio).
import numpy as np, wave, sys
SR = 44100; BPM = 128; BEAT = 60 / BPM; BARS = 16
dur = BARS * 4 * BEAT; N = int(dur * SR) + SR
L = np.zeros(N); R = np.zeros(N)
rng = np.random.default_rng(7)
def note(f): return 440 * 2 ** ((f - 69) / 12)
def env(n, a=0.005, d=0.15, s=0.0, r=0.05):
    t = np.arange(n) / SR; e = np.minimum(t / a, 1) * (s + (1 - s) * np.exp(-t / d)); tail = int(r * SR)
    if tail < n: e[-tail:] *= np.linspace(1, 0, tail)
    return e
def add(buf, start, sig, pan=0.0, g=1.0):
    i = int(start * SR); j = min(i + len(sig), N); sig = sig[:j - i] * g
    L[i:j] += sig * (1 - max(pan, 0)); R[i:j] += sig * (1 + min(pan, 0))
def kick(t):
    n = int(0.35 * SR); tt = np.arange(n) / SR; f = 50 + 110 * np.exp(-tt * 30)
    add(L, t, np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-tt * 9), 0, 0.9)
def snare(t):
    n = int(0.25 * SR); tt = np.arange(n) / SR
    s = rng.standard_normal(n) * np.exp(-tt * 18) * 0.5 + np.sin(2 * np.pi * 190 * tt) * np.exp(-tt * 25) * 0.5
    add(L, t, s, 0, 0.5)
def hat(t, open_=False):
    n = int((0.12 if open_ else 0.04) * SR); tt = np.arange(n) / SR
    s = rng.standard_normal(n); s = np.diff(np.concatenate([[0], s])) * np.exp(-tt * (25 if open_ else 80))
    add(L, t, s, 0.3, 0.18)
def bass(t, m, length):
    n = int(length * SR); tt = np.arange(n) / SR; f = note(m)
    s = np.sign(np.sin(2 * np.pi * f * tt)) * 0.4 + np.sin(2 * np.pi * f * tt) * 0.6
    add(L, t, s * env(n, 0.004, 0.18, 0.35, 0.03), 0, 0.32)
def pluck(t, m, g=0.22, pan=0.0):
    n = int(0.4 * SR); tt = np.arange(n) / SR; f = note(m)
    s = np.sin(2 * np.pi * f * tt + 1.2 * np.sin(2 * np.pi * f * 2 * tt) * np.exp(-tt * 12))
    add(L, t, s * env(n, 0.002, 0.12, 0, 0.05), pan, g)
def pad(t, ms, length):
    n = int(length * SR); tt = np.arange(n) / SR; s = np.zeros(n)
    for m in ms:
        for det in (-0.08, 0.08): s += np.sin(2 * np.pi * note(m + det) * tt) + 0.3 * np.sin(2 * np.pi * note(m + 12 + det) * tt)
    e = np.minimum(tt / 0.08, 1) * np.minimum((length - tt) / 0.1, 1)
    add(L, t, s * e / len(ms), 0, 0.06)
# I–V–vi–IV in C, bouncy
chords = [(48, [60, 64, 67]), (43, [59, 62, 67]), (45, [60, 64, 69]), (41, [60, 65, 69])]
melody = [72, 76, 79, 76, 74, 79, 74, 71, 72, 76, 81, 79, 77, 76, 74, 72]
for bar in range(BARS):
    t0 = bar * 4 * BEAT; root, ch = chords[bar % 4]
    build = bar >= 2
    pad(t0, ch, 4 * BEAT)
    for b in range(4):
        tb = t0 + b * BEAT
        if build or b == 0: kick(tb)
        if build and b % 2 == 1: snare(tb)
        hat(tb + BEAT / 2, open_=(b == 3)); 
        if bar >= 4: hat(tb)
        bass(tb, root if b % 2 == 0 else root + 12, BEAT * 0.45); bass(tb + BEAT / 2, root + 7, BEAT * 0.4)
    if bar >= 4 and bar < 15:
        for k in range(8):
            m = melody[(bar * 8 + k) % 16] if (k % 2 == 0 or bar % 2) else None
            if m: pluck(t0 + k * BEAT / 2, m, 0.2, 0.25 if k % 2 else -0.25)
    if bar == 3:   # riser into the drop
        n = int(4 * BEAT * SR); tt = np.arange(n) / SR
        add(L, t0, rng.standard_normal(n) * (tt / tt[-1]) ** 2 * 0.15, 0, 1)
# final hit
pluck(BARS * 4 * BEAT, 72, 0.3); pluck(BARS * 4 * BEAT, 79, 0.25); kick(BARS * 4 * BEAT)
mix = np.stack([L, R], 1)
mix /= np.max(np.abs(mix)) * 1.12
with wave.open(sys.argv[1], "wb") as w:
    w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes((mix * 32767).astype(np.int16).tobytes())
print("music", round(dur, 1), "s")
