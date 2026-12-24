# Thudland 1.0 store screenshots from real in-game captures (DevTest.StoreShots bursts, 1600x2560, no HUD).
# Same eight messages and order as the pre-registration set (captions.json); only the art changes to real frames.
# usage: python3 compose_store.py <project_dir> <captions.json> <out_dir>
import json, os, sys
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageEnhance

proj, caps_path, out = sys.argv[1:4]
B = os.path.join(proj, "Bridge")
FONTS = os.path.join(proj, "Assets", "Thudland", "Resources", "Fonts")
NAVY, YELLOW, CREAM, ORANGE = (27, 42, 74), (255, 210, 63), (255, 244, 226), (255, 122, 26)
F = "store4_final/"
PICK = {1: F + "01_throw/12", 3: F + "03_animals/16", 4: F + "04_toys/10", 5: F + "05_vehicles/12", 7: F + "07_dominoes/22"}
PHONE = {4: F + "04_toysp/10", 7: F + "07_dominoesp/22"}          # screens with game UI are rendered at the phone's own 9:16 as well
# the game's pop-up messages are English: other languages use the neighbouring frame, taken without the message
PICK_LOC, PHONE_LOC = {7: F + "07_dominoes/23"}, {7: F + "07_dominoesp/23"}
MAPS = [F + "06_map_0/05", F + "06_map_1/06", F + "06_map_2/04", F + "06_map_3/05"]                 # 1600x760 each
GOAL, GOAL_LOC = (F + "08_goal/10", 0, 430, 1600), (F + "08_goal/11", 230, 800, 1300)          # frame, crop left, top, width
SKINS = [F + f"10_skin_{k}/05" for k in range(9)]                                                   # 786x1004 each
LOOKS, LOOK_W = [SKINS[k] for k in (1, 2, 3, 6)], 0.56
LOOK_X = (0.58, 0.42, 0.55, 0.47)                                                                   # where the head is in each look frame
# disaster cell: frame, crop box (left, top, width) in the 1600x2560 frame
DISASTERS = [(F + "02_tornado/07", 160, 520, 1300), (F + "02_tsunami/10", 180, 500, 1300),
             (F + "02_meteor_rain/12", 0, 420, 1500), (F + "02_black_hole/06", 180, 400, 1300)]
CROP = {1: (0.045, 0.10, 0.90), 3: (0.0, 0.08, 0.92)}      # tighter framing: left, top, size (part of the frame)
RING = (0.76, 0.444)                                                # centre of the touch ring in the shot 1 frame
ORDER = [1, 2, 3, 4, 5, 6, 7, 8]
OFFLINE = {1}
SIZES = {"phone": (1080, 1920), "tablet7": (1200, 1920), "tablet10": (1600, 2560)}
TABLET10_SKIP = set()

def frame(rel):
    return Image.open(os.path.join(B, rel + ".jpg")).convert("RGB")

def grade(im):
    im = ImageEnhance.Color(im).enhance(1.04); im = ImageEnhance.Contrast(im).enhance(1.02)          # the game grades its own picture now
    return im

def disasters_master():
    """All four disasters, one cell each, under the caption."""
    W, H = 1600, 2560; top = int(H * 0.205); gap = 14
    canvas = caption_sky(F + "02_black_hole/08", W, H)
    d = ImageDraw.Draw(canvas); d.rectangle((0, top - gap, W, H), fill=CREAM)
    cw = (W - gap) // 2; ch = (H - top - gap) // 2
    for k, (rel, x, y, w) in enumerate(DISASTERS):
        h = round(w * ch / cw); cell = grade(frame(rel)).crop((x, y, x + w, y + h)).resize((cw, ch), Image.LANCZOS)
        canvas.paste(cell, ((k % 2) * (cw + gap), top + (k // 2) * (ch + gap)))
    return canvas

def cover(im, w, h, fx=0.5, fy=0.5):
    s = max(w / im.width, h / im.height); im = im.resize((round(im.width * s), round(im.height * s)), Image.LANCZOS)
    x = round((im.width - w) * fx); y = round((im.height - h) * fy); return im.crop((x, y, x + w, y + h))

def caption_sky(rel, W, H):
    g = Image.new("RGB", (1, 2)); g.putpixel((0, 0), (58, 160, 214)); g.putpixel((0, 1), (150, 214, 240))          # plain sky behind the caption
    im = Image.new("RGB", (W, H), (150, 214, 240)); h = int(H * 0.21); im.paste(g.resize((W, h), Image.BILINEAR), (0, 0)); return im

def maps_master():
    """Four maps in slanted bands, each a wide frame with its own sky."""
    W, H = 1600, 2560; bands = len(MAPS); slope = 130; y_top = int(H * 0.205); bh = (H - y_top) / bands
    canvas = caption_sky(MAPS[0], W, H)
    def ly(k, x): return y_top + k * bh + (slope / 2 - slope * x / W if 0 < k < bands else 0) if k < bands else H
    for k, rel in enumerate(MAPS):
        a, b = int(min(ly(k, 0), ly(k, W))), int(max(ly(k + 1, 0), ly(k + 1, W))) + 1
        layer = Image.new("RGB", (W, H)); layer.paste(cover(grade(frame(rel)), W, b - a, 0.5, (0.9, 0.85, 0.6, 0.9)[k]), (0, a))
        mask = Image.new("L", (W, H), 0)
        ImageDraw.Draw(mask).polygon([(0, ly(k, 0)), (W, ly(k, W)), (W, ly(k + 1, W)), (0, ly(k + 1, 0))], fill=255)
        canvas.paste(layer, (0, 0), mask)
    d = ImageDraw.Draw(canvas)
    d.line([(0, y_top), (W, y_top)], fill=CREAM, width=14)
    for k in range(1, bands): d.line([(0, ly(k, 0)), (W, ly(k, W))], fill=CREAM, width=14)
    return canvas

def goals_master(goal):
    """A goal being hit (real HUD) over the looks its stars unlock."""
    W, H = 1600, 2560; top = int(H * 0.205); gap = 14; gh = 1400; n = len(LOOKS)
    canvas = caption_sky(SKINS[1], W, H); d = ImageDraw.Draw(canvas); d.rectangle((0, top - gap, W, H), fill=CREAM)
    rel, gx, gy, zw = goal; zh = round(gh * zw / W); canvas.paste(grade(frame(rel)).crop((gx, gy, gx + zw, gy + zh)).resize((W, gh), Image.LANCZOS), (0, top))
    y0 = top + gh + gap; x0 = 80; cw = (W - 2 * x0 - (n - 1) * gap) // n + 1; ch = H - y0
    for k, rel in enumerate(LOOKS):
        im = grade(frame(rel)); ww = int(im.width * LOOK_W); hh = int(ww * ch / cw); hh = min(hh, im.height); x = int(min(max(im.width * LOOK_X[k] - ww / 2, 0), im.width - ww)); y = int(im.height * 0.93) - hh
        cell = im.crop((x, y, x + ww, y + hh)).resize((cw, ch), Image.LANCZOS); px = x0 + k * (cw + gap)
        canvas.paste(cell, (px, y0))
        if k == 0: canvas.paste(cell.crop((0, 0, 1, ch)).resize((x0, ch)), (0, y0)); canvas.paste(cell, (px, y0))
        if k == n - 1: canvas.paste(cell.crop((cw - 1, 0, cw, ch)).resize((W - px - cw + 1, ch)), (px + cw - 1, y0))
    return canvas

def master(slot, loc=False):
    if slot == 6: return maps_master()
    if slot == 8: return goals_master(GOAL_LOC if loc else GOAL)
    if slot == 2: return disasters_master()
    im = grade(frame(PICK_LOC.get(slot, PICK[slot]) if loc else PICK[slot]))
    if slot not in CROP: return im
    W, H = im.size; x, y, k = CROP[slot]; im = im.crop((round(x * W), round(y * H), round((x + k) * W), round((y + k) * H))).resize((W, H), Image.LANCZOS)
    if slot == 1: im = touch_hand(im, (RING[0] - x) / k * W, (RING[1] - y) / k * H, W * 0.32)
    return im

def touch_hand(im, x, y, size):
    """A pointing hand whose fingertip sits on the ring: shows that the ring is your finger."""
    u = 4; S = int(size) * u // 2; k = S / 260.0
    def shapes(d, g, fill):
        def rr(a, b, c, e, r): a, b, c, e = a + 30, b + 20, c + 30, e + 20; d.rounded_rectangle(((a - g) * k, (b - g) * k, (c + g) * k, (e + g) * k), radius=(r + g) * k, fill=fill)
        rr(62, 14, 92, 130, 15)                                       # index finger
        rr(92, 74, 120, 130, 14); rr(119, 80, 146, 134, 13); rr(144, 90, 168, 138, 12)      # folded fingers
        rr(62, 100, 168, 178, 30)                                     # palm
        d.line([(66 * k, 128 * k), (102 * k, 170 * k)], fill=fill, width=int((26 + 2 * g) * k)); d.ellipse(((53 - g) * k, (115 - g) * k, (79 + g) * k, (141 + g) * k), fill=fill)      # thumb
    a = Image.new("RGBA", (S, S), (0, 0, 0, 0)); d = ImageDraw.Draw(a); shapes(d, 8, NAVY + (255,)); shapes(d, 0, (255, 255, 255, 255))
    for lx, y0, y1 in ((122, 124, 146), (149, 122, 146), (174, 126, 148)): d.line([(lx * k, y0 * k), (lx * k, y1 * k)], fill=NAVY + (255,), width=int(5 * k))
    a = a.rotate(3, resample=Image.BICUBIC, center=(107 * k, 42 * k)); a = a.resize((int(size), int(size)), Image.LANCZOS)
    tip = (107 / 260 * size, 46 / 260 * size); pos = (int(x - tip[0]), int(y - tip[1]))
    base = im.convert("RGBA"); lay = Image.new("RGBA", im.size, (0, 0, 0, 0)); sh = Image.new("RGBA", a.size, NAVY + (0,)); sh.putalpha(a.getchannel("A").point(lambda v: v * 110 // 255))
    lay.paste(sh, (pos[0] + 10, pos[1] + 18)); lay = lay.filter(ImageFilter.GaussianBlur(8)); lay.alpha_composite(a, pos) if min(pos) >= 0 else lay.paste(a, pos, a)
    return Image.alpha_composite(base, lay).convert("RGB")

def fit(im, size):
    W, H = size; w, h = im.size
    s = max(W / w, H / h); im = im.resize((round(w * s), round(h * s)), Image.LANCZOS)
    x = (im.width - W) // 2; y = (im.height - H) // 2
    return im.crop((x, y, x + W, y + H))

def font_for(lang, px):
    name = "Kanit-Black.ttf" if lang == "th" else "Unbounded-Black.ttf"
    return ImageFont.truetype(os.path.join(FONTS, name), px)

def parse(line):
    out, hl = [], False
    for part in line.split("*"):
        if part: out.append((part, hl))
        hl = not hl
    return out

def caption(im, text, lang):
    W, H = im.size
    lines = text.split("\n")
    px = int(W * (0.122 if lang == "th" else 0.1))
    while True:
        f = font_for(lang, px)
        widths = [sum(f.getlength(p) for p, _ in parse(l)) for l in lines]
        if max(widths) <= W * 0.93 or px < 30: break
        px -= 4
    # legibility: soft navy gradient behind the caption
    grad = Image.new("L", (1, 256)); grad.putdata([int(150 * max(0, 1 - i / 255) ** 1.6) for i in range(256)])
    shade = Image.new("RGB", (W, int(H * 0.30)), NAVY)
    im.paste(shade, (0, 0), grad.resize((W, int(H * 0.30))))
    asc, desc = f.getmetrics(); kanit = lang == "th"; lh = int((asc + desc) * (0.80 if kanit else 1.30 if lang == "vi" else 1.0))
    y0 = int(H * (0.030 if kanit else 0.045))
    layer = Image.new("RGBA", im.size, (0, 0, 0, 0)); d = ImageDraw.Draw(layer)
    sh = Image.new("RGBA", im.size, (0, 0, 0, 0)); ds = ImageDraw.Draw(sh)
    stroke = max(6, px // 9); fat = 0
    for i, l in enumerate(lines):
        x = (W - widths[i]) / 2; y = y0 + i * lh
        for part, hl in parse(l):
            ds.text((x + stroke * 0.6, y + stroke * 1.1), part, font=f, fill=NAVY + (170,), stroke_width=stroke, stroke_fill=NAVY + (170,))
            d.text((x, y), part, font=f, fill=NAVY, stroke_width=stroke + fat, stroke_fill=NAVY); d.text((x, y), part, font=f, fill=YELLOW if hl else CREAM, stroke_width=fat, stroke_fill=YELLOW if hl else CREAM)
            x += f.getlength(part)
    im = Image.alpha_composite(im.convert("RGBA"), sh.filter(ImageFilter.GaussianBlur(stroke)))
    return Image.alpha_composite(im, layer).convert("RGB")

def offline_badge(im, lang):
    """A flat label in the corner (not a button): works without a connection."""
    W, H = im.size
    words = {"en-US": "WORKS OFFLINE", "es-419": "SIN INTERNET", "pt-BR": "SEM INTERNET", "fr-FR": "HORS LIGNE", "id": "TANPA INTERNET",
             "th": "ไม่ต้องใช้เน็ต", "vi": "KHÔNG CẦN MẠNG"}
    t = words.get(lang, "OFFLINE")
    f = font_for(lang, int(W * (0.062 if lang == "th" else 0.034)))
    tw = f.getlength(t); ph = int(W * 0.078); pw = int(tw + ph * 1.0); y = H - ph - int(H * 0.03)
    layer = Image.new("RGBA", im.size, (0, 0, 0, 0)); d = ImageDraw.Draw(layer)
    x0 = W - pw; d.polygon([(x0, y), (W, y), (W, y + ph), (x0 - ph // 3, y + ph)], fill=NAVY + (225,))
    bb = f.getbbox(t); d.text((x0 + ph * 0.42, y + (ph - (bb[3] - bb[1])) / 2 - bb[1]), t, font=f, fill=CREAM)
    return Image.alpha_composite(im.convert("RGBA"), layer).convert("RGB")

caps = json.load(open(caps_path))
M, PH = {}, {}
for loc in (False, True):
    for k in ORDER: M[loc, k] = master(k, loc) if not loc or k in PICK_LOC or k == 8 else M[False, k]
    for k, rel in PHONE.items(): PH[loc, k] = grade(frame(PHONE_LOC.get(k, rel) if loc else rel))
for lang, texts in caps.items():
    if lang == "ru-RU" or lang.startswith("_"): continue
    for kind, size in SIZES.items():
        d = os.path.join(out, lang, kind); os.makedirs(d, exist_ok=True)
        for n, slot in enumerate(ORDER, 1):
            if kind == "tablet10" and slot in TABLET10_SKIP: continue
            loc = lang != "en-US"
            im = fit(PH[loc, slot] if kind == "phone" and (loc, slot) in PH else M[loc, slot], size)
            im = caption(im, texts[slot - 1], lang)
            if slot in OFFLINE: im = offline_badge(im, lang)
            im.save(os.path.join(d, f"{n:02d}_ss{slot}.jpg"), quality=92)
    print("done", lang)
