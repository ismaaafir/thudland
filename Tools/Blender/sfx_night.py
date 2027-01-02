"""Night Forest sounds, made from scratch like sfx.py (original work). Usage: python3 sfx_night.py <outdir>"""
import os, sys
here = os.path.dirname(os.path.abspath(__file__))
exec(compile(open(os.path.join(here, "sfx.py")).read().split("# rubber squeak")[0], "helpers", "exec"))
rng = np.random.default_rng(21)
def bp(x, lo, hi): return lp(x, hi) - lp(x, lo)
def lin(a, b, n): return np.linspace(a, b, n)

# campfire: low breath with snaps, loops (3 s)
n = int(SR * 3.0); breath = lp(noise(3.0), 0.05) * 1.5; breath = breath * lin(1, 1, n); m = int(SR * .25); breath[:m] = breath[:m] * lin(0, 1, m) + breath[-m:] * lin(1, 0, m)
x = breath[:n - m] * 0.9
for k in range(46):
    p = int(rng.uniform(0, len(x) - 900)); L = int(rng.uniform(60, 420)); c = hp(noise(L / SR), 0.35)[:L]; x[p:p + len(c)] += c * np.exp(-np.arange(len(c)) / (L / 5)) * rng.uniform(0.2, 1.0)
save("fire", x, 0.6)
# night: crickets in pairs and one far owl, loops (6 s)
n = int(SR * 6.0); x = lp(noise(6.0), 0.02) * 0.5; T = np.arange(n) / SR
for f, rate, ph, g in ((4300, 2.0, 0.0, .17), (3850, 1.5, .4, .12), (4700, 1.0, .2, .08)):
    gate = (np.sin(2 * np.pi * rate * (T + ph)) > 0.55) * (0.5 + 0.5 * np.sin(2 * np.pi * 34 * T)); x += g * np.sin(2 * np.pi * f * T) * lp(gate.astype(float), 0.03)
for at, f, d in ((2.2, 392, .34), (2.75, 370, .16), (2.98, 370, .5)):
    L = int(SR * d); p = int(SR * at); e = np.sin(np.pi * lin(0, 1, L)) ** 0.8; x[p:p + L] += .2 * e * np.sin(2 * np.pi * f * np.arange(L) / SR * (1 - .02 * lin(0, 1, L)))
save("night_loop", x, 0.5)
# grumbles: a creaky "hrmph" from a wooden throat
for i, (f0, f1, d) in enumerate(((105, 74, .55), (92, 120, .45), (128, 82, .7))):
    ph = sweep(f0, f1, d, .8) + .9 * np.sin(2 * np.pi * 19 * t(d)); saw = ((ph / (2 * np.pi)) % 1) * 2 - 1
    creak = np.sign(np.sin(sweep(f0 * 2.6, f1 * 3.1, d))) * (np.sin(2 * np.pi * 27 * t(d)) > .2); y = lp(saw, .2) + .18 * lp(creak, .3) + .12 * lp(noise(d), .15)
    save(f"grumble_{i}", y * np.sin(np.pi * lin(0, 1, len(y)) ** .7) ** .7, .85)
# hop: hollow wood on moss
for i, f in enumerate((210, 178)):
    y = np.sin(sweep(f * 1.3, f, .14, .4)) * env(int(SR * .14), .001, .035, 2.5) + .5 * lp(noise(.14), .12) * env(int(SR * .14), .002, .05, 3) * 2
    save(f"hop_{i}", y, .7)
# bonk: coconut and a cartoon ring
d = .5; y = mix(np.sin(sweep(760, 520, .1, .5)) * env(int(SR * .1), .0005, .03, 2), .9 * np.sin(sweep(330, 240, .18, .5)) * env(int(SR * .18), .001, .06, 2.5), .35 * np.sin(2 * np.pi * 1180 * t(d) + 2.2 * np.sin(2 * np.pi * 7 * t(d))) * env(int(SR * d), .002, .22, 2.2))
save("bonk", y, .95)
# huff: breath in, then a long blow
a = bp(noise(.5), .05, .35) * lin(.1, .7, int(SR * .5)) ** 1.3; b = lp(noise(.75), .22) * np.concatenate([lin(0, 1, int(SR * .08)), np.exp(-lin(0, 2.6, int(SR * .75) - int(SR * .08)))]) * 1.8
save("huff", np.concatenate([a, b]), .8)
# panic: the stump runs for the trees
d = .8; ph = sweep(430, 720, d, .6) + 2.4 * np.sin(2 * np.pi * 13 * t(d)); saw = ((ph / (2 * np.pi)) % 1) * 2 - 1
save("panic", lp(saw, .28) * env(len(saw), .02, .6, 1.5), .8)
# a log catches fire
y = lp(noise(.9), .16) * np.sin(np.pi * lin(0, 1, int(SR * .9)) ** .5) ** 1.5 * 1.5
for k in range(18): p = int(rng.uniform(.05, .8) * SR); L = 160; y[p:p + L] += hp(noise(L / SR), .3)[:L] * np.exp(-np.arange(L) / 30.) * rng.uniform(.3, .9)
save("log_burn", y, .85)
# the fire goes out: hiss
y = hp(noise(1.1), .25) * np.exp(-lin(0, 4.5, int(SR * 1.1))); save("fire_out", y, .7)
# rooster at 6 AM
def crow(f0, f1, d): ph = sweep(f0, f1, d, .7) + .5 * np.sin(2 * np.pi * 21 * t(d)); return (np.sin(ph) + .5 * np.sin(2 * ph) + .3 * np.sin(3 * ph) + .15 * np.sin(5 * ph)) * np.minimum(1, np.minimum(np.arange(len(ph)) / 300, np.arange(len(ph))[::-1] / 500))
gap = np.zeros(int(SR * .05)); save("rooster", np.concatenate([crow(560, 640, .14), gap, crow(640, 720, .12), gap, crow(700, 930, .3), crow(930, 540, .65) * lin(1, .15, int(SR * .65))]), .7)
# a bonk too many: three sad steps down
save("night_lost", np.concatenate([(np.sin(2 * np.pi * f * t(.3)) + .4 * np.sin(4 * np.pi * f * t(.3))) * env(int(SR * .3), .01, .25, 2) for f in (392, 349, 262)]), .7)
print("night sfx ok")
