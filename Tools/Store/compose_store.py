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
PICK = {1: F + "01_throw/12", 3: F + "03_animals/15", 4: F + "04_toys/06", 5: F + "05_vehicles/13", 7: F + "07_dominoes/06"}
PHONE = {4: F + "04_toysp/06", 7: F + "07_dominoesp/06"}          # screens with game UI are rendered at the phone's own 9:16 as well
MAPS = [F + "06_map_0/08", F + "06_map_1/06", F + "06_map_2/05", F + "06_map_3/06"]                 # 1600x760 each
SKINS = [F + f"10_skin_{k}/05" for k in range(9)]                                                   # 786x1004 each
# disaster cell: frame, crop box (left, top, width) in the 1600x2560 frame
DISASTERS = [(F + "02_tornado/07", 160, 520, 1300), (F + "02_tsunami/10", 180, 500, 1300),
             (F + "02_meteor_rain/12", 0, 420, 1500), (F + "02_black_hole/06", 180, 400, 1300)]
ORDER = [1, 2, 3, 4, 5, 6, 7, 8]
OFFLINE = {1}
SIZES = {"phone": (1080, 1920), "tablet7": (1200, 1920), "tablet10": (1600, 2560)}
TABLET10_SKIP = set()

def frame(rel):
    return Image.open(os.path.join(B, rel + ".jpg")).convert("RGB")

def grade(im):
    im = ImageEnhance.Color(im).enhance(1.12); im = ImageEnhance.Contrast(im).enhance(1.06)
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
        layer = Image.new("RGB", (W, H)); layer.paste(cover(grade(frame(rel)), W, b - a, 0.5, (0.85, 0.62, 0.42, 0.85)[k]), (0, a))
        mask = Image.new("L", (W, H), 0)
        ImageDraw.Draw(mask).polygon([(0, ly(k, 0)), (W, ly(k, W)), (W, ly(k + 1, W)), (0, ly(k + 1, 0))], fill=255)
        canvas.paste(layer, (0, 0), mask)
    d = ImageDraw.Draw(canvas)
    d.line([(0, y_top), (W, y_top)], fill=CREAM, width=14)
    for k in range(1, bands): d.line([(0, ly(k, 0)), (W, ly(k, W))], fill=CREAM, width=14)
    return canvas

def skins_master():
    """Nine looks, one cell each."""
    W, H = 1600, 2560; top = int(H * 0.205); gap = 12
    canvas = caption_sky(SKINS[1], W, H); d = ImageDraw.Draw(canvas); d.rectangle((0, top - gap, W, H), fill=CREAM)
    cw = (W - 2 * gap) // 3 + 1; ch = (H - top - 2 * gap) // 3 + 1
    for k, rel in enumerate(SKINS):
        im = grade(frame(rel)); w = int(im.width * 0.86); h = int(w * ch / cw); y = im.height - h - int(im.height * 0.02)
        x = int((im.width - w) * 0.5); canvas.paste(im.crop((x, y, x + w, y + h)).resize((cw, ch), Image.LANCZOS), ((k % 3) * (cw + gap), top + (k // 3) * (ch + gap)))
    return canvas

def master(slot):
    if slot == 6: return maps_master()
    if slot == 8: return skins_master()
    if slot == 2: return disasters_master()
    return grade(frame(PICK[slot]))

def fit(im, size):
    W, H = size; w, h = im.size
    s = max(W / w, H / h); im = im.resize((round(w * s), round(h * s)), Image.LANCZOS)
    x = (im.width - W) // 2; y = (im.height - H) // 2
    return im.crop((x, y, x + W, y + H))

def font_for(lang, px):
    name = "Kanit-Black.ttf" if lang in ("th", "vi") else "Unbounded-Black.ttf"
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
    px = int(W * (0.112 if lang == "th" else 0.106 if lang == "vi" else 0.098))
    while True:
        f = font_for(lang, px)
        widths = [sum(f.getlength(p) for p, _ in parse(l)) for l in lines]
        if max(widths) <= W * 0.88 or px < 30: break
        px -= 4
    # legibility: soft navy gradient behind the caption
    grad = Image.new("L", (1, 256)); grad.putdata([int(150 * max(0, 1 - i / 255) ** 1.6) for i in range(256)])
    shade = Image.new("RGB", (W, int(H * 0.30)), NAVY)
    im.paste(shade, (0, 0), grad.resize((W, int(H * 0.30))))
    asc, desc = f.getmetrics(); kanit = lang in ("th", "vi"); lh = int((asc + desc) * (0.80 if kanit else 1.0))
    y0 = int(H * (0.030 if kanit else 0.045))
    layer = Image.new("RGBA", im.size, (0, 0, 0, 0)); d = ImageDraw.Draw(layer)
    sh = Image.new("RGBA", im.size, (0, 0, 0, 0)); ds = ImageDraw.Draw(sh)
    stroke = max(6, px // 9)
    for i, l in enumerate(lines):
        x = (W - widths[i]) / 2; y = y0 + i * lh
        for part, hl in parse(l):
            ds.text((x + stroke * 0.6, y + stroke * 1.1), part, font=f, fill=NAVY + (170,), stroke_width=stroke, stroke_fill=NAVY + (170,))
            d.text((x, y), part, font=f, fill=YELLOW if hl else CREAM, stroke_width=stroke, stroke_fill=NAVY)
            x += f.getlength(part)
    im = Image.alpha_composite(im.convert("RGBA"), sh.filter(ImageFilter.GaussianBlur(stroke)))
    return Image.alpha_composite(im, layer).convert("RGB")

def offline_badge(im, lang):
    W, H = im.size
    words = {"en-US": "PLAY OFFLINE", "es-419": "SIN INTERNET", "pt-BR": "JOGUE OFFLINE", "fr-FR": "HORS LIGNE", "id": "MAIN OFFLINE",
             "th": "เล่นออฟไลน์", "vi": "CHƠI OFFLINE"}
    t = words.get(lang, "OFFLINE")
    f = font_for(lang, int(W * (0.052 if lang in ("th", "vi") else 0.036)))
    tw = f.getlength(t); ph = int(W * 0.075); pw = int(tw + ph * 1.1)
    x = W - pw - int(W * 0.05); y = H - ph - int(H * 0.035)
    d = ImageDraw.Draw(im)
    d.rounded_rectangle((x, y + 8, x + pw, y + ph + 8), radius=ph // 2, fill=NAVY)
    d.rounded_rectangle((x, y, x + pw, y + ph), radius=ph // 2, fill=YELLOW, outline=NAVY, width=max(4, ph // 14))
    bb = f.getbbox(t); d.text((x + (pw - tw) / 2, y + (ph - (bb[3] - bb[1])) / 2 - bb[1]), t, font=f, fill=NAVY)
    return im

caps = json.load(open(caps_path))
masters = {s: master(s) for s in ORDER}
phones = {s: grade(frame(rel)) for s, rel in PHONE.items()}
for lang, texts in caps.items():
    if lang == "ru-RU" or lang.startswith("_"): continue
    for kind, size in SIZES.items():
        d = os.path.join(out, lang, kind); os.makedirs(d, exist_ok=True)
        for n, slot in enumerate(ORDER, 1):
            if kind == "tablet10" and slot in TABLET10_SKIP: continue
            im = fit(phones[slot] if kind == "phone" and slot in phones else masters[slot], size)
            im = caption(im, texts[slot - 1], lang)
            if slot in OFFLINE: im = offline_badge(im, lang)
            im.save(os.path.join(d, f"{n:02d}_ss{slot}.jpg"), quality=92)
    print("done", lang)
