"""Tileable ground textures for the four maps (original, generated). Usage: python3 ground_tex.py <outdir>"""
import numpy as np, sys, os
from PIL import Image
OUT = sys.argv[1]; os.makedirs(OUT, exist_ok=True)
N = 512; rng = np.random.default_rng(11)
def tnoise(scale, seed):
    r = np.random.default_rng(seed); f = np.fft.fftfreq(N)
    fx, fy = np.meshgrid(f, f); k = np.sqrt(fx ** 2 + fy ** 2) + 1e-6
    spec = (r.normal(size=(N, N)) + 1j * r.normal(size=(N, N))) * np.exp(-(k * N / scale) ** 2)
    n = np.real(np.fft.ifft2(spec)); n = (n - n.min()) / (n.max() - n.min()); return n
def hexc(h): h = h.lstrip('#'); return np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)], float)
def mixc(a, b, t): return a * (1 - t[..., None]) + b * t[..., None]
def save(name, img): Image.fromarray(np.clip(img, 0, 255).astype(np.uint8)).save(f"{OUT}/{name}.png")
# toy park: 4x4 foam tiles, cream with a few pastel tiles, soft grout
yy, xx = np.mgrid[0:N, 0:N]; tile = N // 4
grout = np.minimum(np.minimum(xx % tile, tile - xx % tile), np.minimum(yy % tile, tile - yy % tile))
g = np.clip(grout / 6.0, 0, 1)
base = np.zeros((N, N, 3)) + hexc("#FFF4E2")
pal = [hexc("#FFF4E2"), hexc("#FFE7B8"), hexc("#D9F2FB"), hexc("#FFF4E2"), hexc("#FFDCC4")]
for i in range(4):
    for j in range(4):
        base[i * tile:(i + 1) * tile, j * tile:(j + 1) * tile] = pal[(i * 3 + j * 2) % len(pal)]
img = mixc(hexc("#D6C3A3"), base, g) * (0.97 + 0.03 * tnoise(40, 1))[..., None] * 0.86   # albedo kept below ~0.85 so it never clips to white
save("ground_toypark", img)
# grass: two greens + darker clumps
n1, n2 = tnoise(18, 2), tnoise(70, 3)
img = mixc(hexc("#7DB35E"), hexc("#9CCB72"), n1 * 0.7 + n2 * 0.3)
img = mixc(img, hexc("#6A9F50"), (tnoise(120, 4) > 0.72).astype(float) * 0.35)
save("ground_grass", img)
# sand: warm cream speckles
img = mixc(hexc("#DDBE86"), hexc("#E9CF9E"), tnoise(25, 5) * 0.8 + tnoise(140, 6) * 0.2)
img = mixc(img, hexc("#D9BD86"), (rng.random((N, N)) > 0.985).astype(float) * 0.6)
save("ground_sand", img)
# snow: white with cool blue drifts
img = mixc(hexc("#DCE8F1"), hexc("#B9D1E3"), np.clip(tnoise(16, 7) * 1.3 - 0.3, 0, 1))
save("ground_snow", img)
# water: teal with light ripples
r = np.sin((xx / N) * 2 * np.pi * 6 + tnoise(30, 8) * 6) * 0.5 + 0.5
img = mixc(hexc("#1FA9D6"), hexc("#5FD0F0"), np.clip(r ** 6, 0, 1) * 0.6 + tnoise(40, 9) * 0.25)
save("ground_water", img)
# dirt path for the farm
img = mixc(hexc("#B9835A"), hexc("#C99A6E"), tnoise(20, 10))
save("ground_dirt", img)
print("ok")
