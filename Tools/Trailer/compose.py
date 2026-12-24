# Thudland promo video: cuts the frame-locked editor captures, adds captions in the brand font, an end card,
# original synthesised music and the game's own SFX. Runs on the laptop VM (ffmpeg + Pillow).
# usage: python3 compose.py <tall|wide> <project_dir> <out.mp4>
import os, subprocess, sys
from PIL import Image, ImageDraw, ImageFont, ImageFilter

mode, proj, out = sys.argv[1], sys.argv[2], sys.argv[3]
tall = mode == "tall"
W, H = (1080, 1920) if tall else (1920, 1080)
B = os.path.join(proj, "Bridge", "trailer2")
CLIPS = os.path.join(B, mode)
FONT = os.path.join(proj, "Assets", "Thudland", "Resources", "Fonts", "Unbounded-Black.ttf")
FONT2 = os.path.join(proj, "Assets", "Thudland", "Resources", "Fonts", "Nunito-Black.ttf")
SFX = os.path.join(proj, "Assets", "Thudland", "Resources", "Sfx")
ICON = os.path.join(proj, "PLAY-UPLOAD", "prereg", "art", "icon-512.png")
WORK = os.path.join(B, "compose_" + mode); os.makedirs(WORK, exist_ok=True)
ORANGE, TEAL, YELLOW, NAVY, CREAM = "#FF7A1A", "#22B8E0", "#FFD23F", "#1B2A4A", "#FFF4E2"

# (clip, trim start, length, caption, [(sfx, time in clip after trim, volume)])
SHOTS = [
    ("00_close", 0.2, 0.8, "GRAB HIM...", [("squeak_1", 0.05, 0.7), ("whoosh", 0.35, 0.5)]),
    ("00_grab", 0.45, 2.2, "...& THROW!", [("squeak_2", 0.1, 0.6), ("whoosh", 0.45, 0.6), ("whoosh", 1.0, 1.0), ("impact", 1.75, 1.0)]),
    ("04_tornado", 0.7, 1.7, "TORNADOES!", [("wind", 0.0, 0.9), ("whoosh", 0.8, 0.6)]),
    ("01_punch", 0.15, 1.05, "TOY WEAPONS!", [("punch", 0.35, 1.0), ("squeak_0", 0.5, 0.7), ("impact", 0.8, 0.8)]),
    ("01_cannon", 0.1, 0.95, "", [("confetti", 0.13, 1.0), ("whoosh", 0.2, 0.7), ("squeak_2", 0.4, 0.6)]),
    ("01_bomb", 0.85, 1.1, "", [("boom", 0.4, 0.9), ("confetti", 0.45, 0.8), ("squeak_1", 0.6, 0.6)]),
    ("02_bull", 0.5, 1.6, "BULL CHARGE!", [("bull", 0.0, 0.9), ("impact", 0.75, 0.9), ("squeak_0", 0.85, 0.6)]),
    ("03_kart", 0.7, 1.7, "CRASH KARTS!", [("engine", 0.0, 0.5), ("impact", 0.8, 1.0), ("whoosh", 0.85, 0.7)]),
    ("03_rocket", 0.1, 1.3, "ROCKET RIDES!", [("rocket", 0.0, 0.8), ("impact", 0.7, 1.0)]),
    ("05_meteors", 0.1, 2.0, "METEOR RAIN!", [("whistle", 0.0, 0.5), ("boom", 0.6, 0.9), ("boom", 0.95, 1.0), ("boom", 1.3, 0.7)]),
    ("12_tray", 0.0, 1.8, "34 THINGS TO TRY!", [("ui_tap", 0.3 * i, 0.8) for i in range(5)] + [("spawn", 0.3 * i + 0.05, 0.7) for i in range(4)]),
    ("06_blackhole", 0.0, 2.0, "BLACK HOLES!", [("hum", 0.0, 0.8), ("implode", 1.4, 0.7)]),
    ("07_tsunami", 0.0, 1.25, "TSUNAMIS!", [("wave", 0.0, 1.0), ("splash", 0.8, 0.8)]),
    ("11_goal", 0.2, 1.4, "WIN STARS!", [("whoosh", 0.2, 0.7), ("thwock", 0.45, 1.0), ("chime", 0.55, 0.9)]),
    ("08_skins", 0.0, 1.7, "UNLOCK LOOKS!", [("pop", 0.2 * i, 0.8) for i in range(8)]),
    ("10_up", 0.5, 1.85, "HE GETS BACK UP!", [("boing", 0.4, 0.6), ("squeak_1", 0.8, 0.5)]),
]
END = 2.6
def font(path, size): return ImageFont.truetype(path, size)

def caption_png(text, path, room=0.88):
    size = 104 if tall else 112
    f = font(FONT, size)
    while f.getbbox(text)[2] > W * room: size -= 4; f = font(FONT, size)
    pad = 60
    bb = f.getbbox(text); tw, th = bb[2] - bb[0], bb[3] - bb[1]
    im = Image.new("RGBA", (tw + pad * 2, th + pad * 2), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    # drop shadow, then a thick navy stroke and cream fill (brand style)
    sh = Image.new("RGBA", im.size, (0, 0, 0, 0)); ImageDraw.Draw(sh).text((pad - bb[0] + 8, pad - bb[1] + 12), text, font=f, fill=(27, 42, 74, 150), stroke_width=12, stroke_fill=(27, 42, 74, 150))
    im = Image.alpha_composite(im, sh.filter(ImageFilter.GaussianBlur(6)))
    d = ImageDraw.Draw(im)
    d.text((pad - bb[0], pad - bb[1]), text, font=f, fill=CREAM, stroke_width=12, stroke_fill=NAVY)
    im = im.rotate(3.5, resample=Image.BICUBIC, expand=True)
    im.save(path)
    return im.size

def hand(size):
    """The same pointing hand as in the first screenshot (fingertip = where it is placed)."""
    S = 1040; k = S / 260.0; W3 = (255, 255, 255, 255); NV = (27, 42, 74, 255)
    def shapes(d, g, fill):
        def rr(a, b, c, e, r): a, b, c, e = a + 30, b + 20, c + 30, e + 20; d.rounded_rectangle(((a - g) * k, (b - g) * k, (c + g) * k, (e + g) * k), radius=(r + g) * k, fill=fill)
        rr(62, 14, 92, 130, 15); rr(92, 74, 120, 130, 14); rr(119, 80, 146, 134, 13); rr(144, 90, 168, 138, 12); rr(62, 100, 168, 178, 30)
        d.line([(66 * k, 128 * k), (102 * k, 170 * k)], fill=fill, width=int((26 + 2 * g) * k)); d.ellipse(((53 - g) * k, (115 - g) * k, (79 + g) * k, (141 + g) * k), fill=fill)
    a = Image.new("RGBA", (S, S), (0, 0, 0, 0)); d = ImageDraw.Draw(a); shapes(d, 8, NV); shapes(d, 0, W3)
    for lx, y0, y1 in ((122, 124, 146), (149, 122, 146), (174, 126, 148)): d.line([(lx * k, y0 * k), (lx * k, y1 * k)], fill=NV, width=int(5 * k))
    a = a.rotate(3, resample=Image.BICUBIC, center=(107 * k, 42 * k)).resize((size, size), Image.LANCZOS)
    return a, (int(107 / 260 * size), int(46 / 260 * size))

def with_hand(src, rings, out_dir):
    """Copies of a clip's frames with the hand following the touch ring."""
    os.makedirs(out_dir, exist_ok=True); h, tip = hand(int((W * 0.40) if tall else (H * 0.40)))
    pos = [None if l.strip() == "-" else tuple(float(v) for v in l.split()) for l in open(rings)]
    for n, p in enumerate(pos):
        im = Image.open(os.path.join(src, f"{n:04d}.jpg")).convert("RGB")
        if p and -0.1 < p[0] < 1.1: im.paste(h, (int(p[0] * im.width) - tip[0], int((1 - p[1]) * im.height) - tip[1]), h)
        im.save(os.path.join(out_dir, f"{n:04d}.jpg"), quality=93)
    return out_dir

def end_card(path):
    im = Image.new("RGB", (W, H), TEAL)
    d = ImageDraw.Draw(im)
    # soft radial light behind the icon
    glow = Image.new("L", (W, H), 0); gd = ImageDraw.Draw(glow)
    cx, cy = W // 2, int(H * (0.31 if tall else 0.27))
    r = int(min(W, H) * 0.42); gd.ellipse((cx - r, cy - r, cx + r, cy + r), fill=120)
    im.paste(Image.new("RGB", (W, H), "#BFEAFF"), (0, 0), glow.filter(ImageFilter.GaussianBlur(r // 3)))
    icon = Image.open(ICON).convert("RGBA")
    isz = int(min(W, H) * (0.42 if tall else 0.36)); icon = icon.resize((isz, isz), Image.LANCZOS)
    m = Image.new("L", (isz, isz), 0); ImageDraw.Draw(m).rounded_rectangle((0, 0, isz - 1, isz - 1), radius=int(isz * 0.22), fill=255)
    sh = Image.new("RGBA", (W, H), (0, 0, 0, 0)); ImageDraw.Draw(sh).rounded_rectangle((cx - isz // 2 + 10, cy - isz // 2 + 22, cx + isz // 2 + 10, cy + isz // 2 + 22), radius=int(isz * 0.22), fill=(27, 42, 74, 110))
    im = Image.alpha_composite(im.convert("RGBA"), sh.filter(ImageFilter.GaussianBlur(14)))
    im.paste(icon, (cx - isz // 2, cy - isz // 2), m)
    d = ImageDraw.Draw(im)
    def ctext(t, y, f, fill, stroke=0):
        bb = d.textbbox((0, 0), t, font=f, stroke_width=stroke); d.text(((W - (bb[2] - bb[0])) // 2 - bb[0], y), t, font=f, fill=fill, stroke_width=stroke, stroke_fill=NAVY)
    y = cy + isz // 2 + (70 if tall else 40)
    wm = Image.open(os.path.join(proj, "Assets", "Thudland", "Resources", "Icons", "wordmark.png")).convert("RGBA"); ww = int(W * (0.86 if tall else 0.42)); wm = wm.resize((ww, round(ww * wm.height / wm.width)), Image.LANCZOS)
    im.paste(wm, ((W - ww) // 2, y - 6), wm); d = ImageDraw.Draw(im)
    y += 170 if tall else 135
    ctext("RAGDOLL SANDBOX 3D", y, font(FONT2, 64 if tall else 54), NAVY)
    y += 140 if tall else 92
    f = font(FONT, 62 if tall else 50); t = "THROW HIM YOURSELF!"; tw = d.textlength(t, font=f); ph = 150 if tall else 116; x0 = (W - tw) / 2 - 48
    d.rounded_rectangle((x0, y + 12, x0 + tw + 96, y + ph + 12), 44, fill=NAVY); d.rounded_rectangle((x0, y, x0 + tw + 96, y + ph), 44, fill=YELLOW, outline=NAVY, width=9)
    d.text((W / 2, y + ph / 2 - 2), t, font=f, fill=NAVY, anchor="mm")
    y += ph + (52 if tall else 34)
    ctext("Works offline", y, font(FONT2, 62 if tall else 52), NAVY)
    im.convert("RGB").save(path)

# ---- build inputs
inputs, vf, t = [], [], 0.0
caps = []
for i, (clip, ss, ln, cap, sfx) in enumerate(SHOTS):
    phone = False            # the game is portrait: show the real phone screen, over a blurred copy
    src = os.path.join(B, "tall", clip) if phone else os.path.join(CLIPS, clip)
    if clip in ("00_close", "00_grab") and os.path.exists(src + ".rings.txt"): src = with_hand(src, src + ".rings.txt", os.path.join(WORK, clip))
    inputs += ["-framerate", "30", "-start_number", str(round(ss * 30)), "-t", f"{ln}", "-i", os.path.join(src, "%04d.jpg")]
    if phone:                                       # full-height portrait capture; its own picture, blurred, fills the sides
        pw = round(H * 1080 / 1920 / 2) * 2; px = int(W * 0.70 - pw / 2)
        vf.append(f"[{i}:v]fps=30,split[pa{i}][pb{i}];[pa{i}]scale={W // 8}:-2,crop={W // 8}:{H // 8},gblur=sigma=5,eq=brightness=-0.10:saturation=1.1,scale={W}:{H}[bg{i}];[pb{i}]scale={pw}:{H}[fg{i}];[bg{i}][fg{i}]overlay=x={px}:y=0,setsar=1,format=yuv420p[v{i}]")
    else: vf.append(f"[{i}:v]scale={W}:{H},setsar=1,fps=30,format=yuv420p[v{i}]")
    p = os.path.join(WORK, f"cap{i}.png"); size = caption_png(cap or " ", p, 0.88)
    span = ln; j = i + 1                                                             # one caption stays over the wordless shots that follow
    while j < len(SHOTS) and not SHOTS[j][3]: span += SHOTS[j][2]; j += 1
    if cap: caps.append((p, t + 0.06, t + span, size, (0.235 if tall else 0.07) if clip in ("09_ui", "12_tray") else ((0.255 if clip == "11_goal" else 0.16) if tall else 0.045)))
    t += ln
nclip = len(SHOTS)
endp = os.path.join(WORK, "end.png"); end_card(endp)
inputs += ["-loop", "1", "-t", f"{END}", "-i", endp]
vf.append(f"[{nclip}:v]scale={int(W*1.06)}:-1,zoompan=z='1.0':x='(iw-{W})/2':y='(ih-{H})/2':d=1:s={W}x{H}:fps=30,setsar=1,format=yuv420p[v{nclip}]")
total = t + END
ex = nclip + 1
vf.append("".join(f"[v{i}]" for i in range(nclip + 1)) + f"concat=n={nclip + 1}:v=1:a=0[base]")
last = "base"; idx = ex
for k, (p, a, b, (cw, ch), yf) in enumerate(caps):
    inputs += ["-loop", "1", "-framerate", "30", "-t", f"{b - a + 0.4:.2f}", "-i", p]
    side = False
    x = "W*0.27-w/2" if side else "(W-w)/2"; y = "(H-h)/2" if side else f"{int(H * yf)}"
    # pop: scale 0.55 -> 1.1 -> 1.0 over the first 0.25 s
    vf.append(f"[{idx}:v]format=rgba,scale=w='trunc({cw}*if(lt(t,0.12),0.55+t/0.12*0.55,if(lt(t,0.25),1.1-(t-0.12)/0.13*0.1,1))/2)*2':h=-2:eval=frame,setpts=PTS+{a:.3f}/TB[c{k}]")
    vf.append(f"[{last}][c{k}]overlay=x='{x}':y='{y}':eof_action=pass:enable='between(t,{a:.3f},{b - 0.01:.3f})'[o{k}]")
    last = f"o{k}"; idx += 1
vf.append(f"[{last}]tpad=stop_mode=clone:stop_duration=2,trim=0:{total:.2f}[vout]")
# ---- audio: music + SFX at their times
music = os.path.join(proj, "Bridge", "trailer2", "music.wav")
inputs += ["-i", music]; mi = idx; idx += 1
af = [f"[{mi}:a]volume=0.62,atrim=0:{total:.2f},afade=out:st={total - 1.2:.2f}:d=1.2[mus]"]
mixes = ["[mus]"]; t = 0.0
for (clip, ss, ln, cap, sfx) in SHOTS:
    for (name, at, vol) in sfx:
        path = os.path.join(SFX, name + ".wav")
        if not os.path.exists(path): print("missing sfx", name); continue
        inputs += ["-i", path]
        ms = int((t + at) * 1000)
        af.append(f"[{idx}:a]aresample=44100,aformat=channel_layouts=stereo,volume={vol},adelay={ms}|{ms}[s{idx}]")
        mixes.append(f"[s{idx}]"); idx += 1
    t += ln
chime = os.path.join(SFX, "chime.wav")
if os.path.exists(chime):
    inputs += ["-i", chime]; ms = int(t * 1000)
    af.append(f"[{idx}:a]aresample=44100,aformat=channel_layouts=stereo,volume=0.9,adelay={ms}|{ms}[s{idx}]"); mixes.append(f"[s{idx}]"); idx += 1
af.append("".join(mixes) + f"amix=inputs={len(mixes)}:normalize=0:duration=first,alimiter=limit=0.95[aout]")
graph = ";".join(vf + af)
open(os.path.join(WORK, "graph.txt"), "w").write(graph)
cmd = ["ffmpeg", "-y", "-loglevel", "error"] + inputs + ["-filter_complex_script", os.path.join(WORK, "graph.txt"),
       "-map", "[vout]", "-map", "[aout]", "-c:v", "libx264", "-preset", "veryfast", "-crf", "20", "-pix_fmt", "yuv420p",
       "-c:a", "aac", "-b:a", "160k", "-r", "30", "-movflags", "+faststart", "-t", f"{total:.2f}", out]
r = subprocess.run(cmd, capture_output=True, text=True)
print("ffmpeg rc", r.returncode, r.stderr[-1500:])
print("duration", round(total, 2))
