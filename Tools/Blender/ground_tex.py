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
yy, xx = np.mgrid[0:N, 0:N]
# toy park: rubber playground floor, mint with painted circles, a hopscotch and wavy lanes (1024 px = 12 m, tileable)
def toypark():
    import cairocffi as cairo, math
    M = 1024; sf = cairo.ImageSurface(cairo.FORMAT_RGB24, M, M); c = cairo.Context(sf)
    rgb = lambda h: [v / 255 for v in hexc(h)]
    c.set_source_rgb(*rgb("#8FD3BE")); c.paint()
    def wrap(fn):
        for dx in (-M, 0, M):
            for dy in (-M, 0, M): c.save(); c.translate(dx, dy); fn(); c.restore()
    def ring(x, y, r, col, line="#F3EBDA", w=13):
        def f():
            c.arc(x, y, r, 0, 2 * math.pi); c.set_source_rgb(*rgb(col)); c.fill_preserve(); c.set_source_rgb(*rgb(line)); c.set_line_width(w); c.stroke()
        wrap(f)
    def lane(y0, amp, col, w):
        def f():
            c.move_to(-20, y0)
            for x in range(-20, M + 40, 8): c.line_to(x, y0 + amp * math.sin(x / M * 2 * math.pi))
            c.set_source_rgb(*rgb(col)); c.set_line_width(w); c.stroke()
        wrap(f)
    lane(560, 46, "#7CC6E2", 150); lane(560, 46, "#F3EBDA", 8)
    ring(235, 215, 150, "#F2C95C"); ring(235, 215, 84, "#F0A070", w=10)
    ring(800, 240, 104, "#7CC6E2"); ring(430, 850, 92, "#F0A070"); ring(95, 850, 62, "#F2C95C", w=10)
    def hop():
        cols = ["#F2C95C", "#F0A070", "#7CC6E2", "#F2C95C", "#F0A070"]; S = 74
        cells = [(0, 0), (1, -0.5), (1, 0.5), (2, 0), (3, -0.5), (3, 0.5), (4, 0)]
        for k, (i, j) in enumerate(cells):
            x, y = 720 + i * S * 0.0 + j * S, 640 + i * S
            c.rectangle(x, y, S, S); c.set_source_rgb(*rgb(cols[k % 5])); c.fill_preserve(); c.set_source_rgb(*rgb("#F3EBDA")); c.set_line_width(8); c.stroke()
    wrap(hop)
    arr = np.ndarray((M, M, 4), np.uint8, bytes(sf.get_data()))[..., 2::-1].astype(float)
    r = np.random.default_rng(3); grain = r.normal(size=(M, M, 1)) * 3.2                       # rubber crumb
    n = np.kron(tnoise(24, 1), np.ones((2, 2)))[..., None]
    return arr * (0.95 + 0.06 * n) + grain
save("ground_toypark", toypark())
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
