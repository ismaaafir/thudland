# Thudland 1.0 store screenshots from real in-game captures (DevTest.StoreShots bursts, 1600x2560, no HUD).
# Same eight messages and order as the pre-registration set (captions.json); only the art changes to real frames.
# usage: python3 compose_store.py <project_dir> <captions.json> <out_dir>
import json, os, sys
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageEnhance

proj, caps_path, out = sys.argv[1:4]
B = os.path.join(proj, "Bridge")
FONTS = os.path.join(proj, "Assets", "Thudland", "Resources", "Fonts")
NAVY, YELLOW, CREAM, ORANGE = (27, 42, 74), (255, 210, 63), (255, 244, 226), (255, 122, 26)
PICK = {1: "store_keep/01_throw/13", 2: "store_keep/02b_blackhole/04", 3: "store_keep/03_animals/07", 4: "store_keep/04_toys/11",
        5: "store_keep/05_kart/12", 7: "store_keep/07_dominoes/04", 8: "store/08_target/04"}
MAPS = ["store/06_map_0/01", "store/06_map_1/01", "store/06_map_2/01", "store/06_map_3/01"]
ORDER = [1, 2, 6, 3, 4, 5, 7, 8]           # listing order (file 01..08 = ss1, ss2, ss6, ss3, ss4, ss5, ss7, ss8)
OFFLINE = {1, 8}
SIZES = {"phone": (1080, 1920), "tablet7": (1200, 1920), "tablet10": (1600, 2560)}
TABLET10_SKIP = {8}

def frame(rel):
    return Image.open(os.path.join(B, rel + ".jpg")).convert("RGB")

def grade(im):
    im = ImageEnhance.Color(im).enhance(1.12); im = ImageEnhance.Contrast(im).enhance(1.06)
    return im

def maps_master():
    W, H = 1600, 2560
    canvas = grade(frame(MAPS[0])).copy()        # sky above the first band
    bands = len(MAPS); slope = 240; y_top = int(H * 0.20); bh = (H - y_top) / bands
    def line_y(k, x):                              # cut line k: lower on the left, higher on the right
        base = y_top + k * bh
        return base + slope / 2 - slope * x / W if 0 < k < bands else (base if k == 0 else H)
    for k, rel in enumerate(MAPS):
        im = grade(frame(rel))
        centre = (line_y(k, W / 2) + line_y(k + 1, W / 2)) / 2
        shifted = Image.new("RGB", (W, H)); shifted.paste(im, (0, int(centre - H * 0.47)))
        if centre - H * 0.47 > 0: shifted.paste(im.crop((0, 0, W, 1)).resize((W, int(centre - H * 0.47) + 1)), (0, 0))
        mask = Image.new("L", (W, H), 0)
        ImageDraw.Draw(mask).polygon([(0, line_y(k, 0)), (W, line_y(k, W)), (W, line_y(k + 1, W)), (0, line_y(k + 1, 0))], fill=255)
        canvas.paste(shifted, (0, 0), mask)
    d = ImageDraw.Draw(canvas)
    for k in range(1, bands):
        d.line([(0, line_y(k, 0)), (W, line_y(k, W))], fill=CREAM, width=14)
    return canvas

def master(slot):
    if slot == 6: return maps_master()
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
    px = int(W * 0.098)
    while True:
        f = font_for(lang, px)
        widths = [sum(f.getlength(p) for p, _ in parse(l)) for l in lines]
        if max(widths) <= W * 0.88 or px < 30: break
        px -= 4
    # legibility: soft navy gradient behind the caption
    grad = Image.new("L", (1, 256)); grad.putdata([int(150 * max(0, 1 - i / 255) ** 1.6) for i in range(256)])
    shade = Image.new("RGB", (W, int(H * 0.30)), NAVY)
    im.paste(shade, (0, 0), grad.resize((W, int(H * 0.30))))
    asc, desc = f.getmetrics(); lh = int((asc + desc) * 1.0)
    y0 = int(H * 0.045)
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
    f = font_for(lang, int(W * 0.036))
    tw = f.getlength(t); ph = int(W * 0.075); pw = int(tw + ph * 1.1)
    x = W - pw - int(W * 0.05); y = H - ph - int(H * 0.035)
    d = ImageDraw.Draw(im)
    d.rounded_rectangle((x, y + 8, x + pw, y + ph + 8), radius=ph // 2, fill=NAVY)
    d.rounded_rectangle((x, y, x + pw, y + ph), radius=ph // 2, fill=YELLOW, outline=NAVY, width=max(4, ph // 14))
    bb = f.getbbox(t); d.text((x + (pw - tw) / 2, y + (ph - (bb[3] - bb[1])) / 2 - bb[1]), t, font=f, fill=NAVY)
    return im

caps = json.load(open(caps_path))
masters = {s: master(s) for s in ORDER}
for lang, texts in caps.items():
    if lang == "ru-RU": continue
    for kind, size in SIZES.items():
        d = os.path.join(out, lang, kind); os.makedirs(d, exist_ok=True)
        for n, slot in enumerate(ORDER, 1):
            if kind == "tablet10" and slot in TABLET10_SKIP: continue
            im = fit(masters[slot], size)
            im = caption(im, texts[slot - 1], lang)
            if slot in OFFLINE: im = offline_badge(im, lang)
            im.save(os.path.join(d, f"{n:02d}_ss{slot}.jpg"), quality=92)
    print("done", lang)
