# Thudland HUD icons, two-tone wordmark and the disaster tray pictures, drawn with cairo in the style-bible colours.
# usage: python3 icons.py <project_dir>
import cairocffi as cairo, math, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
P = sys.argv[1]; R = os.path.join(P, "Assets", "Thudland", "Resources"); IC = os.path.join(R, "Icons"); TH = os.path.join(R, "Thumbs")
os.makedirs(IC, exist_ok=True)
H = lambda h: tuple(int(h[i:i + 2], 16) / 255 for i in (1, 3, 5))
NAVY, WHITE, CREAM, YEL, ORG, TEAL, SKY, GREEN = map(H, ("#1B2A4A", "#FFFFFF", "#FFF4E2", "#FFD23F", "#FF7A1A", "#22B8E0", "#BFEAFF", "#6CC24A"))
S = 160; LW = 9

def surf(n=S):
    s = cairo.ImageSurface(cairo.FORMAT_ARGB32, n, n); c = cairo.Context(s); c.set_line_join(cairo.LINE_JOIN_ROUND); c.set_line_cap(cairo.LINE_CAP_ROUND); return s, c
def out(c, fill, lw=LW):
    c.set_source_rgb(*fill); c.fill_preserve(); c.set_source_rgb(*NAVY); c.set_line_width(lw); c.stroke()
def rr(c, x, y, w, h, r):
    c.new_sub_path(); c.arc(x + w - r, y + r, r, -math.pi / 2, 0); c.arc(x + w - r, y + h - r, r, 0, math.pi / 2); c.arc(x + r, y + h - r, r, math.pi / 2, math.pi); c.arc(x + r, y + r, r, math.pi, 1.5 * math.pi); c.close_path()
def save(s, name, d=IC): s.write_to_png(os.path.join(d, name + ".png"))
def cloud(c, x, y, k, fill=WHITE):
    c.new_path(); c.arc(x + 34 * k, y + 52 * k, 24 * k, math.pi * 0.5, math.pi * 1.5); c.arc(x + 62 * k, y + 34 * k, 30 * k, math.pi * 1.08, math.pi * 1.86); c.arc(x + 96 * k, y + 50 * k, 26 * k, math.pi * 1.45, math.pi * 0.5); c.close_path(); out(c, fill)
def star(c, x, y, r, r2=0.5, n=5, a0=-math.pi / 2):
    c.new_path()
    for i in range(n * 2):
        a = a0 + math.pi * i / n; q = r if i % 2 == 0 else r * r2; (c.move_to if i == 0 else c.line_to)(x + q * math.cos(a), y + q * math.sin(a))
    c.close_path()

s, c = surf()                                                   # menu: three bars
for i in range(3): rr(c, 28, 34 + i * 34, 104, 22, 10); out(c, WHITE, 8)
save(s, "menu")
s, c = surf()                                                   # map: folded sheet with a pin
c.move_to(20, 48); c.line_to(60, 34); c.line_to(100, 48); c.line_to(140, 34); c.line_to(140, 118); c.line_to(100, 134); c.line_to(60, 118); c.line_to(20, 134); c.close_path(); out(c, GREEN)
c.set_line_width(6); c.move_to(60, 36); c.line_to(60, 116); c.move_to(100, 50); c.line_to(100, 132); c.stroke()
c.new_path(); c.arc(84, 46, 27, math.pi * 0.86, math.pi * 2.14); c.line_to(84, 104); c.close_path(); out(c, ORG); c.arc(84, 46, 10, 0, 7); out(c, WHITE, 6)
save(s, "map")
s, c = surf()                                                   # goal: target with a star
for r, f in ((58, ORG), (40, WHITE), (22, ORG)): c.arc(74, 84, r, 0, 7); out(c, f, LW if r == 58 else 5)
star(c, 112, 46, 38, 0.5); out(c, YEL, 8); save(s, "goal")
def rays(c, x, y, r0, r1, n, col, lw):
    for lwk, cc in ((lw + 11, NAVY), (lw, col)):
        c.set_line_width(lwk); c.set_source_rgb(*cc)
        for i in range(n): a = 2 * math.pi * i / n; c.move_to(x + r0 * math.cos(a), y + r0 * math.sin(a)); c.line_to(x + r1 * math.cos(a), y + r1 * math.sin(a)); c.stroke()
s, c = surf(); rays(c, 80, 80, 46, 62, 8, YEL, 9); c.arc(80, 80, 34, 0, 7); out(c, YEL); save(s, "day")
s, c = surf(); rays(c, 80, 100, 50, 68, 12, ORG, 8); c.rectangle(0, 108, 160, 60); c.set_operator(cairo.OPERATOR_CLEAR); c.fill(); c.set_operator(cairo.OPERATOR_OVER)
c.new_path(); c.arc(80, 100, 38, math.pi, 2 * math.pi); c.close_path(); out(c, ORG); c.set_line_width(LW); c.move_to(18, 104); c.line_to(142, 104); c.move_to(44, 126); c.line_to(116, 126); c.stroke(); save(s, "dusk")
s, c = surf(); ax, ay, ar, bx, by, br = 74, 84, 56, 106, 60, 46; D = math.hypot(bx - ax, by - ay); q = (ar * ar - br * br + D * D) / (2 * D); w = math.sqrt(ar * ar - q * q); ux, uy = (bx - ax) / D, (by - ay) / D
P1, P2 = (ax + q * ux - w * uy, ay + q * uy + w * ux), (ax + q * ux + w * uy, ay + q * uy - w * ux); an = lambda x, y, p: math.atan2(p[1] - y, p[0] - x)
c.arc(ax, ay, ar, an(ax, ay, P1), an(ax, ay, P2)); c.arc_negative(bx, by, br, an(bx, by, P2), an(bx, by, P1)); c.close_path(); out(c, CREAM); star(c, 116, 52, 20, 0.45, 4); out(c, YEL, 6); save(s, "night")
s, c = surf(); rays(c, 100, 56, 36, 48, 8, YEL, 7); c.arc(100, 56, 26, 0, 7); out(c, YEL); cloud(c, 10, 54, 1.12); save(s, "clear")
s, c = surf(); cloud(c, 14, 18, 1.05)
for x in (50, 82, 114): c.move_to(x + 6, 98); c.curve_to(x + 22, 122, x + 12, 138, x, 138); c.curve_to(x - 14, 138, x - 14, 120, x + 6, 98); c.close_path(); out(c, TEAL, 7)
save(s, "rain")
s, c = surf(); cloud(c, 14, 14, 1.05)
for x, y in ((48, 120), (82, 132), (116, 118)):
    for lw, cc in ((15, NAVY), (6, WHITE)):
        c.set_line_width(lw); c.set_source_rgb(*cc)
        for i in range(3): a = math.pi * i / 3 + 0.3; c.move_to(x - 13 * math.cos(a), y - 13 * math.sin(a)); c.line_to(x + 13 * math.cos(a), y + 13 * math.sin(a)); c.stroke()
save(s, "snow")
s, c = surf()                                                   # reset: round arrow
for lw, cc in ((36, NAVY), (19, WHITE)):
    c.set_line_width(lw); c.set_source_rgb(*cc); c.set_line_cap(cairo.LINE_CAP_ROUND); c.new_path(); c.arc(78, 88, 44, -math.pi * 0.02, math.pi * 1.5); c.stroke()
c.new_path(); c.move_to(76, 12); c.line_to(126, 44); c.line_to(76, 76); c.close_path(); out(c, WHITE, 9); c.set_source_rgb(*WHITE); c.set_line_width(19); c.set_line_cap(cairo.LINE_CAP_BUTT); c.move_to(66, 45.5); c.line_to(84, 44); c.stroke(); save(s, "reset")
s, c = surf()                                                   # clear the floor: a bin
c.move_to(38, 56); c.line_to(46, 136); c.line_to(114, 136); c.line_to(122, 56); c.close_path(); out(c, WHITE)
c.set_line_width(8); 
for x in (64, 80, 96): c.move_to(x, 74); c.line_to(x + (x - 80) * -0.12, 118); c.stroke()
rr(c, 26, 36, 108, 22, 10); out(c, WHITE); rr(c, 60, 18, 40, 18, 8); out(c, WHITE); save(s, "clear_all")
s, c = surf()                                                   # lock
for lw, cc in ((30, NAVY), (12, WHITE)): c.set_line_width(lw); c.set_source_rgb(*cc); c.set_line_cap(cairo.LINE_CAP_BUTT); c.move_to(52, 78); c.line_to(52, 54); c.arc(80, 54, 28, math.pi, 0); c.line_to(108, 78); c.stroke()
c.set_line_cap(cairo.LINE_CAP_ROUND); rr(c, 32, 72, 96, 70, 16); out(c, YEL, 10); c.set_source_rgb(*NAVY); c.arc(80, 100, 10, 0, 7); c.fill(); c.set_line_width(10); c.move_to(80, 104); c.line_to(80, 120); c.stroke(); save(s, "lock")
s, c = surf(); rr(c, 14, 34, 132, 92, 20); out(c, WHITE); c.move_to(64, 56); c.line_to(104, 80); c.line_to(64, 104); c.close_path(); out(c, ORG, 7); save(s, "video")

s, c = surf()                                                   # skins: a crown
c.move_to(26, 122); c.line_to(18, 50); c.line_to(52, 78); c.line_to(80, 30); c.line_to(108, 78); c.line_to(142, 50); c.line_to(134, 122); c.close_path(); out(c, YEL, 10)
rr(c, 24, 112, 112, 24, 9); out(c, ORG, 10)
for x, y in ((18, 46), (80, 26), (142, 46)): c.new_path(); c.arc(x, y, 12, 0, 7); out(c, TEAL, 8)
save(s, "skins")
# ---- wordmark: THUD yellow, LAND cream, thick navy outline and drop (as on the store art)
F = ImageFont.truetype(os.path.join(R, "Fonts", "Unbounded-Black.ttf"), 196); W, Hh, st = 1800, 330, 22
wm = Image.new("RGBA", (W, Hh), (0, 0, 0, 0)); d = ImageDraw.Draw(wm); tot = F.getlength("THUDLAND"); x0 = (W - tot) / 2; y0 = 30; nv = (27, 42, 74, 255)
for dx, dy in ((0, 20), (0, 0)): d.text((x0, y0 + dy), "THUDLAND", font=F, fill=nv, stroke_width=st, stroke_fill=nv)
d.text((x0, y0), "THUD", font=F, fill=(255, 210, 63, 255)); d.text((x0 + F.getlength("THUD"), y0), "LAND", font=F, fill=(255, 244, 226, 255))
wm.crop(wm.getbbox()).save(os.path.join(IC, "wordmark.png"))

# ---- disaster tray pictures (256 px, clear background)
N = 512
def shrink(a, name): Image.fromarray(a, "RGBA").resize((256, 256), Image.LANCZOS).save(os.path.join(TH, name + ".png"))
yy, xx = np.mgrid[0:N, 0:N].astype(np.float32); h = 1 - (yy - 24) / 440.0; hh = np.clip(h, 0, 1)
cx = 256 + 20 * np.sin(hh * 5.2) * (1 - hh * 0.4); r = 26 + 176 * hh ** 1.45; u = (xx - cx) / r; m = (np.abs(u) < 1) & (h > 0) & (h < 1)
uu = np.clip(u, -0.999, 0.999); ang = np.arcsin(uu) / (2 * np.pi); p = ang * 2 + hh ** 0.72 * 5.2 - uu * 0.0 + np.sqrt(1 - uu * uu) * -0.55; f = np.abs(p % 1 - 0.5) * 2
sm = lambda a, b, v: np.clip((v - a) / (b - a), 0, 1) ** 2 * (3 - 2 * np.clip((v - a) / (b - a), 0, 1))
rib = sm(0.44, 0.60, f)[..., None]; c3 = lambda t: np.array(t, np.float32)[None, None]
col = c3((0.36, 0.70, 0.90)) * (1 - rib) + c3((0.95, 0.99, 1.0)) * rib; low = sm(0.02, 0.30, hh)[..., None]; col = c3((0.88, 0.74, 0.55)) * (0.9 + 0.15 * rib) * (1 - low) + col * low
ndv = np.sqrt(1 - uu * uu); col = col * (0.70 + 0.34 * sm(0, 0.7, ndv))[..., None] * (1.0 - 0.10 * uu)[..., None]
a = np.zeros((N, N, 4), np.uint8); a[..., :3] = np.clip(col * 255, 0, 255); a[..., 3] = m * 255
im = Image.fromarray(a, "RGBA"); mk = im.getchannel("A"); edge = mk.filter(ImageFilter.MaxFilter(17)); base = Image.new("RGBA", (N, N), nv[:3] + (0,)); base.putalpha(edge); im = Image.alpha_composite(base, im)
sf = cairo.ImageSurface(cairo.FORMAT_ARGB32, N, N); c = cairo.Context(sf); c.set_line_join(cairo.LINE_JOIN_ROUND)
for x, y, q in ((176, 454, 34), (336, 456, 36), (222, 468, 40), (290, 470, 40)): c.new_path(); c.arc(x, y, q + 9, 0, 7); c.set_source_rgb(*NAVY); c.fill()
for x, y, q in ((176, 454, 34), (336, 456, 36), (222, 468, 40), (290, 470, 40)): c.new_path(); c.arc(x, y, q, 0, 7); c.set_source_rgb(*H("#F3E3C6")); c.fill()
for x, y, q, t in ((70, 190, 24, 0.4), (430, 270, 26, -0.5), (120, 330, 20, 0.9)):
    c.save(); c.translate(x, y); c.rotate(t); c.rectangle(-q, -q, 2 * q, 2 * q); out(c, ORG, 9); c.restore()
def fromcairo(sf): b = np.frombuffer(bytes(sf.get_data()), np.uint8).reshape(N, N, 4).astype(np.float32); al = b[..., 3:4]; rgb = np.where(al > 0, b[..., :3] * 255 / np.maximum(al, 1), 0)[..., ::-1]; return Image.fromarray(np.concatenate([rgb, al], 2).clip(0, 255).astype(np.uint8), "RGBA")
im = Image.alpha_composite(im, fromcairo(sf)); shrink(np.asarray(im), "tornado")

sf = cairo.ImageSurface(cairo.FORMAT_ARGB32, N, N); c = cairo.Context(sf); c.set_line_join(cairo.LINE_JOIN_ROUND); c.set_line_cap(cairo.LINE_CAP_ROUND)
def wave(): c.new_path(); c.move_to(24, 452); c.curve_to(60, 330, 110, 70, 310, 62); c.curve_to(420, 58, 486, 150, 470, 232); c.curve_to(440, 170, 372, 160, 336, 212); c.curve_to(290, 280, 330, 400, 488, 452); c.close_path()
g = cairo.LinearGradient(0, 60, 0, 452); g.add_color_stop_rgb(0, *H("#8FEBFF")); g.add_color_stop_rgb(0.45, *H("#22B8E0")); g.add_color_stop_rgb(1, *H("#0E6FA8"))
wave(); c.set_source(g); c.fill_preserve(); c.set_source_rgb(*NAVY); c.set_line_width(20); c.stroke()
c.save(); wave(); c.clip(); c.set_source_rgba(1, 1, 1, 0.75); c.set_line_width(15)
for k in (0, 1, 2): c.move_to(92 + k * 58, 452); c.curve_to(120 + k * 52, 330, 160 + k * 42, 190 + k * 26, 268 + k * 22, 150 + k * 40); c.stroke()
c.restore()
foam = ((150, 128, 34), (206, 92, 40), (270, 66, 44), (338, 60, 44), (402, 84, 42), (450, 132, 38), (468, 188, 30), (464, 236, 22))
for grow, cc in ((10, NAVY), (0, WHITE)):
    for x, y, q in foam: c.new_path(); c.arc(x, y, q + grow, 0, 7); c.set_source_rgb(*cc); c.fill()
for grow, cc in ((10, NAVY), (0, WHITE)):
    for x, y, q in ((60, 452, 26), (110, 462, 30), (440, 456, 30), (478, 462, 20), (390, 464, 24)): c.new_path(); c.arc(x, y, q + grow, 0, 7); c.set_source_rgb(*cc); c.fill()
shrink(np.asarray(fromcairo(sf)), "tsunami")

old = Image.open(os.path.join(TH, "meteor_rain.png")).convert("RGBA") if not os.path.exists("/tmp/meteor_src.png") else Image.open("/tmp/meteor_src.png").convert("RGBA")
old.save("/tmp/meteor_src.png"); sf = cairo.ImageSurface(cairo.FORMAT_ARGB32, N, N); c = cairo.Context(sf); c.set_line_join(cairo.LINE_JOIN_ROUND)
def flame(k): c.new_path(); c.move_to(196 - 128 * k, 330 - 60 * k); c.curve_to(200, 200, 330, 150, 478 - (1 - k) * 90, 24 + (1 - k) * 84); c.curve_to(440, 150, 470, 150, 500 - (1 - k) * 110, 140 + (1 - k) * 20); c.curve_to(440, 250, 400, 330, 250 + 60 * k, 316 + 128 * k); c.close_path()
flame(1.0); out(c, H("#FF5F2E"), 18); flame(0.72); c.set_source_rgb(*ORG); c.fill(); flame(0.42); c.set_source_rgb(*YEL); c.fill()
b = fromcairo(sf); rk = old.crop(old.getbbox()).resize((300, 300), Image.LANCZOS); lay = Image.new("RGBA", (N, N), (0, 0, 0, 0)); lay.paste(rk, (24, 190), rk); ed = lay.getchannel("A").filter(ImageFilter.MaxFilter(15)); nb = Image.new("RGBA", (N, N), nv[:3] + (0,)); nb.putalpha(ed)
shrink(np.asarray(Image.alpha_composite(Image.alpha_composite(b, nb), lay)), "meteor_rain")
sf = cairo.ImageSurface(cairo.FORMAT_ARGB32, N, N); c = cairo.Context(sf); c.set_line_join(cairo.LINE_JOIN_ROUND); c.set_line_cap(cairo.LINE_CAP_ROUND)
def disc(rx, ry, col, lw=0, a0=0, a1=2 * math.pi):
    c.save(); c.translate(256, 266); c.rotate(-0.20); c.scale(rx, ry); c.new_path(); c.arc(0, 0, 1, a0, a1); c.restore(); c.set_source_rgb(*col)
    (c.stroke() if lw else c.fill())
def rings():
    disc(240, 98, NAVY); disc(224, 84, ORG); disc(186, 66, YEL); disc(148, 50, H("#FF9A3D"))
    c.set_line_width(9); c.save(); c.translate(256, 266); c.rotate(-0.20); c.scale(1, 0.375); c.set_source_rgb(*CREAM)
    for a, q in ((0.3, 206), (2.2, 168), (3.6, 206), (5.0, 168)): c.new_path(); c.arc(0, 0, q, a, a + 0.75); c.stroke()
    c.restore()
rings()
g = cairo.RadialGradient(216, 196, 10, 256, 240, 128); g.add_color_stop_rgb(0, *H("#5B6FA8")); g.add_color_stop_rgb(0.35, *H("#2A3A66")); g.add_color_stop_rgb(1, *H("#0E1730"))
c.new_path(); c.arc(256, 240, 118, 0, 7); c.set_source(g); c.fill_preserve(); c.set_source_rgb(*NAVY); c.set_line_width(14); c.stroke()
c.save(); c.translate(256, 266); c.rotate(-0.20); c.rectangle(-300, 14, 600, 300); c.restore(); c.clip(); rings(); c.save(); c.translate(256, 266); c.rotate(-0.2); c.scale(132, 40); c.new_path(); c.arc(0, 0, 1, 0, 7); c.restore(); c.set_source_rgb(*H("#0E1730")); c.fill(); c.reset_clip()
for x, y, q, t in ((92, 116, 24, 0.4), (416, 96, 28, -0.5), (440, 400, 20, 0.9)): c.save(); c.translate(x, y); c.rotate(t); c.rectangle(-q, -q, 2 * q, 2 * q); out(c, TEAL, 10); c.restore()
shrink(np.asarray(fromcairo(sf)), "black_hole")
print("ok")
