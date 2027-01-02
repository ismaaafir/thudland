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
# natural grounds: flat stylised base, large crisp-edged patches, small drawn details (2048 px, tileable, no blur)
def up(n, M):
    im = Image.fromarray((np.tile(n, (3, 3)) * 255).astype(np.uint8)).resize((M * 3, M * 3), Image.BICUBIC)
    return np.asarray(im)[M:2 * M, M:2 * M].astype(float) / 255
def patches(M, base, cols):
    """cols: (colour, noise scale, seed, threshold); edges are one soft pixel wide"""
    img = np.ones((M, M, 3)) * hexc(base)
    for col, sc, sd, th in cols:
        n = up(tnoise(sc, sd), M); g = 0.006
        a = np.clip((n - th) / g + 0.5, 0, 1)[..., None]; img = img * (1 - a) + hexc(col) * a
    return img
def ink(img, draw, n, seed):
    """draw(ctx, rnd) n times at random places, wrapped over the tile edges"""
    import cairocffi as cairo
    M = img.shape[0]; buf = np.zeros((M, M, 4), np.uint8); buf[..., :3] = np.clip(img, 0, 255)[..., ::-1]; buf[..., 3] = 255
    sf = cairo.ImageSurface.create_for_data(bytearray(buf.tobytes()), cairo.FORMAT_RGB24, M, M); c = cairo.Context(sf)
    r = np.random.default_rng(seed)
    for _ in range(n):
        x, y = r.random(2) * M; sd = int(r.integers(1 << 30))
        for dx in (-M, 0, M):
            for dy in (-M, 0, M):
                if not (-120 < x + dx < M + 120 and -120 < y + dy < M + 120): continue
                c.save(); c.translate(x + dx, y + dy); draw(c, np.random.default_rng(sd)); c.restore()
    return np.ndarray((M, M, 4), np.uint8, bytes(sf.get_data()))[..., 2::-1].astype(float)
def src(c, h): c.set_source_rgb(*[v / 255 for v in hexc(h)])
def blob(c, r, rad, squash=0.7):
    import math
    k = 9; a0 = r.random() * 6.28; pts = [(math.cos(a0 + i / k * 6.283) * rad * r.uniform(0.82, 1.1), math.sin(a0 + i / k * 6.283) * rad * squash * r.uniform(0.82, 1.1)) for i in range(k)]
    mid = [((pts[i][0] + pts[(i + 1) % k][0]) / 2, (pts[i][1] + pts[(i + 1) % k][1]) / 2) for i in range(k)]
    c.move_to(*mid[-1])
    for i in range(k):
        p0 = mid[i - 1]; p = pts[i]; q = mid[i]
        c.curve_to(p0[0] + (p[0] - p0[0]) * 2 / 3, p0[1] + (p[1] - p0[1]) * 2 / 3, q[0] + (p[0] - q[0]) * 2 / 3, q[1] + (p[1] - q[1]) * 2 / 3, *q)
    c.close_path()
def tuft(cols, h=(26, 44)):
    def f(c, r):
        src(c, cols[int(r.integers(len(cols)))]); c.set_line_cap(1)
        for k in range(int(r.integers(3, 6))):
            dx = (k - 1.8) * r.uniform(7, 11); L = r.uniform(*h); c.set_line_width(r.uniform(5, 8))
            c.move_to(dx * 0.4, 0); c.curve_to(dx * 0.6, -L * 0.5, dx, -L * 0.8, dx * 1.7, -L); c.stroke()
    return f
def pebble(light, dark, rad):
    def f(c, r):
        q = r.uniform(*rad); s = int(r.integers(1 << 30))
        c.save(); c.translate(q * 0.12, q * 0.2); blob(c, np.random.default_rng(s), q); src(c, dark); c.fill(); c.restore()
        blob(c, np.random.default_rng(s), q); src(c, light); c.fill()
    return f
def flower(c, r):
    import math
    col = ["#FFF4E2", "#FFD23F", "#FFF4E2"][int(r.integers(3))]; q = r.uniform(7, 10)
    for i in range(5): c.arc(math.cos(i * 1.2566) * q, math.sin(i * 1.2566) * q, q * 0.62, 0, 6.2832); src(c, col); c.fill()
    c.arc(0, 0, q * 0.55, 0, 6.2832); src(c, "#F2A23A" if col != "#FFD23F" else "#D98324"); c.fill()
M2 = 2048
img = patches(M2, "#8BC167", [("#97CB70", 6, 2, 0.52), ("#A3D37A", 9, 21, 0.66), ("#7FB55C", 7, 3, 0.68)])
img = ink(img, tuft(["#74AB52", "#6CA24C", "#B2DC88"]), 330, 5); img = ink(img, flower, 34, 6)
save("ground_grass", img)
img = patches(M2, "#E3C88F", [("#EAD2A0", 5, 5, 0.50), ("#DDBF84", 7, 6, 0.67)])
def ripple(c, r):
    src(c, "#D6B77B"); c.set_line_width(r.uniform(5, 8)); c.set_line_cap(1); L = r.uniform(60, 150)
    c.move_to(-L, 0); c.curve_to(-L * 0.5, -16, -L * 0.2, 14, L * 0.2, 2); c.curve_to(L * 0.5, -8, L * 0.7, 8, L, 0); c.stroke()
img = ink(img, ripple, 90, 7); img = ink(img, pebble("#F4E6C6", "#CDAE74", (5, 11)), 120, 8)
save("ground_sand", img)
img = patches(M2, "#DCE8F1", [("#CFE0EC", 5, 7, 0.52), ("#C1D6E6", 6, 71, 0.66), ("#EAF2F8", 7, 72, 0.70)])
def glint(c, r):
    src(c, "#FFFFFF"); q = r.uniform(7, 15); c.move_to(0, -q); c.curve_to(q * 0.15, -q * 0.15, q * 0.15, -q * 0.15, q, 0); c.curve_to(q * 0.15, q * 0.15, q * 0.15, q * 0.15, 0, q)
    c.curve_to(-q * 0.15, q * 0.15, -q * 0.15, q * 0.15, -q, 0); c.curve_to(-q * 0.15, -q * 0.15, -q * 0.15, -q * 0.15, 0, -q); c.fill()
img = ink(img, glint, 90, 9); img = ink(img, pebble("#EFF5FA", "#B4CBDD", (9, 20)), 46, 10)
save("ground_snow", img)
# water: teal with light ripples
r = np.sin((xx / N) * 2 * np.pi * 6 + tnoise(30, 8) * 6) * 0.5 + 0.5
img = mixc(hexc("#1FA9D6"), hexc("#5FD0F0"), np.clip(r ** 6, 0, 1) * 0.6 + tnoise(40, 9) * 0.25)
save("ground_water", img)
# dirt path for the farm: packed earth, pebbles, a few dry tufts
img = patches(M2, "#C08B60", [("#C99A6E", 5, 10, 0.52), ("#B57F55", 7, 101, 0.67)])
img = ink(img, pebble("#D8B48C", "#A06E48", (7, 20)), 190, 12); img = ink(img, pebble("#B9835A", "#99683F", (10, 26)), 60, 13); img = ink(img, tuft(["#A9B565", "#96A557"], (22, 34)), 22, 14)
save("ground_dirt", img)
# forest floor: deep moss, fallen leaves, twigs (Night Forest)
img = patches(M2, "#5F8A5C", [("#557E55", 5, 31, 0.52), ("#6C9A64", 8, 32, 0.66), ("#4C7250", 7, 33, 0.69)])
def leaf(c, r):
    c.rotate(r.random() * 6.28); q = r.uniform(13, 24); src(c, ["#C98A4B", "#B97442", "#D9A55B", "#8FA65A"][int(r.integers(4))])
    c.move_to(-q, 0); c.curve_to(-q * 0.3, -q * 0.75, q * 0.5, -q * 0.6, q, 0); c.curve_to(q * 0.5, q * 0.6, -q * 0.3, q * 0.75, -q, 0); c.fill()
    src(c, "#8A5E40"); c.set_line_width(2.6); c.move_to(-q * 1.3, 0); c.line_to(q * 0.7, 0); c.stroke()
def twig(c, r):
    c.rotate(r.random() * 6.28); L = r.uniform(26, 60); src(c, "#7A563C"); c.set_line_cap(1); c.set_line_width(r.uniform(6, 9)); c.move_to(-L, 0); c.line_to(L, 4); c.stroke(); c.set_line_width(5); c.move_to(L * 0.2, 2); c.line_to(L * 0.55, -L * 0.3); c.stroke()
img = ink(img, tuft(["#74A266", "#4A7049", "#83B072"]), 260, 34); img = ink(img, leaf, 210, 35); img = ink(img, twig, 34, 36); img = ink(img, pebble("#9AA79F", "#4A6A4E", (8, 17)), 40, 37)
save("ground_forest", img)
print("ok")
