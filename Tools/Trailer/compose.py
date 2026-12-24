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
    ("00_grab", 0.6, 2.2, "GRAB & THROW!", [("squeak_1", 0.05, 0.6), ("whoosh", 0.4, 0.6), ("squeak_2", 0.8, 0.6), ("whoosh", 1.35, 1.0), ("impact", 1.7, 1.0)]),
    ("04_tornado", 0.0, 1.7, "TORNADOES!", [("wind", 0.0, 0.9), ("whoosh", 0.8, 0.6)]),
    ("01_punch", 0.1, 1.7, "PUNCH HIM!", [("punch", 0.26, 1.0), ("squeak_0", 0.4, 0.7), ("impact", 0.7, 0.8)]),
    ("02_bull", 0.45, 1.9, "BULL CHARGE!", [("bull", 0.0, 0.9), ("impact", 0.75, 0.9), ("squeak_0", 0.85, 0.6)]),
    ("03_kart", 0.35, 2.0, "CRASH KARTS!", [("engine", 0.0, 0.5), ("impact", 1.15, 1.0), ("whoosh", 1.2, 0.7)]),
    ("05_meteors", 0.35, 2.0, "METEOR RAIN!", [("whistle", 0.0, 0.5), ("boom", 0.5, 0.9), ("boom", 0.85, 1.0), ("boom", 1.3, 0.7)]),
    ("06_blackhole", 0.0, 1.9, "BLACK HOLES!", [("hum", 0.0, 0.8), ("implode", 1.3, 0.8)]),
    ("07_tsunami", 0.3, 1.8, "TSUNAMIS!", [("wave", 0.0, 1.0), ("splash", 0.9, 0.8)]),
    ("08_skins", 0.0, 1.45, "18 LOOKS!", [("pop", 0.267 * i, 0.8) for i in range(5)]),
    ("09_ui", 0.1, 2.4, "34 THINGS TO TRY!", [("ui_tap", 0.1, 0.8), ("spawn", 0.2, 0.8), ("thwock", 1.2, 0.9), ("squeak_2", 1.3, 0.9)]),
    ("10_up", 0.55, 1.75, "HE GETS BACK UP!", [("boing", 0.4, 0.6), ("squeak_1", 0.9, 0.5)]),
]
END = 1.7
def font(path, size): return ImageFont.truetype(path, size)

def caption_png(text, path, room=0.88):
    size = 104 if tall else 96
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

def end_card(path):
    im = Image.new("RGB", (W, H), TEAL)
    d = ImageDraw.Draw(im)
    # soft radial light behind the icon
    glow = Image.new("L", (W, H), 0); gd = ImageDraw.Draw(glow)
    cx, cy = W // 2, int(H * (0.36 if tall else 0.40))
    r = int(min(W, H) * 0.42); gd.ellipse((cx - r, cy - r, cx + r, cy + r), fill=120)
    im.paste(Image.new("RGB", (W, H), "#BFEAFF"), (0, 0), glow.filter(ImageFilter.GaussianBlur(r // 3)))
    icon = Image.open(ICON).convert("RGBA")
    isz = int(min(W, H) * (0.42 if tall else 0.40)); icon = icon.resize((isz, isz), Image.LANCZOS)
    m = Image.new("L", (isz, isz), 0); ImageDraw.Draw(m).rounded_rectangle((0, 0, isz - 1, isz - 1), radius=int(isz * 0.22), fill=255)
    sh = Image.new("RGBA", (W, H), (0, 0, 0, 0)); ImageDraw.Draw(sh).rounded_rectangle((cx - isz // 2 + 10, cy - isz // 2 + 22, cx + isz // 2 + 10, cy + isz // 2 + 22), radius=int(isz * 0.22), fill=(27, 42, 74, 110))
    im = Image.alpha_composite(im.convert("RGBA"), sh.filter(ImageFilter.GaussianBlur(14)))
    im.paste(icon, (cx - isz // 2, cy - isz // 2), m)
    d = ImageDraw.Draw(im)
    def ctext(t, y, f, fill, stroke=0):
        bb = d.textbbox((0, 0), t, font=f, stroke_width=stroke); d.text(((W - (bb[2] - bb[0])) // 2 - bb[0], y), t, font=f, fill=fill, stroke_width=stroke, stroke_fill=NAVY)
    y = cy + isz // 2 + (70 if tall else 40)
    ctext("THUDLAND", y, font(FONT, 128 if tall else 104), CREAM, 12)
    y += 170 if tall else 135
    ctext("RAGDOLL SANDBOX 3D", y, font(FONT2, 64 if tall else 54), NAVY)
    y += 130 if tall else 95
    pill_f = font(FONT2, 48 if tall else 44)
    t = "Play it offline, anywhere"
    bb = d.textbbox((0, 0), t, font=pill_f); pw, ph = bb[2] - bb[0] + 90, bb[3] - bb[1] + 56
    d.rounded_rectangle(((W - pw) // 2, y + 8, (W + pw) // 2, y + ph + 8), radius=ph // 2, fill=NAVY)
    d.rounded_rectangle(((W - pw) // 2, y, (W + pw) // 2, y + ph), radius=ph // 2, fill=YELLOW, outline=NAVY, width=6)
    d.text(((W - (bb[2] - bb[0])) // 2 - bb[0], y + 28 - bb[1]), t, font=pill_f, fill=NAVY)
    im.convert("RGB").save(path)

def phone_art(bg, mask, px, py, pw, ph):
    """Brand background with the real item pictures from the tray, and a rounded phone body."""
    im = Image.new("RGB", (W, H), TEAL); g = Image.new("L", (W, H), 0); ImageDraw.Draw(g).ellipse((-200, -300, W * 0.75, H * 1.3), fill=150)
    im.paste(Image.new("RGB", (W, H), "#BFEAFF"), (0, 0), g.filter(ImageFilter.GaussianBlur(220))); im = im.convert("RGBA")
    ids = ["spring_glove", "bull", "monster_truck", "party_bomb", "chicken_flail", "go_kart", "ostrich", "toy_hammer", "trampoline", "tornado"]
    c = 172
    for k, n in enumerate(ids):
        x, y = 78 + (k % 5) * (c + 18), (110 if k < 5 else H - 110 - c)
        d = ImageDraw.Draw(im); d.rounded_rectangle((x, y + 7, x + c, y + c + 7), radius=34, fill=NAVY); d.rounded_rectangle((x, y, x + c, y + c), radius=34, fill="#E9F8FF", outline=NAVY, width=6)
        t = Image.open(os.path.join(proj, "Assets", "Thudland", "Resources", "Thumbs", n + ".png")).convert("RGBA"); t = t.crop(t.getchannel("A").getbbox() or (0, 0) + t.size); t.thumbnail((c - 34, c - 34), Image.LANCZOS); im.paste(t, (x + (c - t.width) // 2, y + (c - t.height) // 2), t)
    d = ImageDraw.Draw(im); b = 16
    d.rounded_rectangle((px - b + 10, py - b + 16, px + pw + b + 10, py + ph + b + 16), radius=64, fill=(27, 42, 74, 90)); d.rounded_rectangle((px - b, py - b, px + pw + b, py + ph + b), radius=62, fill=NAVY)
    im.convert("RGB").save(bg)
    m = Image.new("L", (pw, ph), 0); ImageDraw.Draw(m).rounded_rectangle((0, 0, pw - 1, ph - 1), radius=46, fill=255); m.save(mask)

extra = []
# ---- build inputs
inputs, vf, t = [], [], 0.0
caps = []
for i, (clip, ss, ln, cap, sfx) in enumerate(SHOTS):
    phone = clip == "09_ui" and not tall            # the game is portrait: show the real phone screen, over a blurred copy
    src = os.path.join(B, "tall", clip) if phone else os.path.join(CLIPS, clip)
    inputs += ["-framerate", "30", "-start_number", str(round(ss * 30)), "-t", f"{ln}", "-i", os.path.join(src, "%04d.jpg")]
    if phone:
        ph = round(H * 0.92 / 2) * 2; pw = round(ph * 1080 / 1920 / 2) * 2; px, py = int(W * 0.69 - pw / 2), (H - ph) // 2
        bgp, mkp = os.path.join(WORK, "phone_bg.png"), os.path.join(WORK, "phone_mask.png"); phone_art(bgp, mkp, px, py, pw, ph)
        extra.append((bgp, mkp, i, px, py, pw, ph, ln))
        vf.append(f"[{i}:v]scale={pw}:{ph},fps=30,format=rgba[pc{i}]")
    else: vf.append(f"[{i}:v]scale={W}:{H},setsar=1,fps=30,format=yuv420p[v{i}]")
    p = os.path.join(WORK, f"cap{i}.png"); size = caption_png(cap, p, 0.42 if clip == "09_ui" and not tall else 0.88)
    caps.append((p, t + 0.08, t + ln - 0.05, size, 0.235 if clip == "09_ui" else (0.16 if tall else 0.10)))
    t += ln
nclip = len(SHOTS)
endp = os.path.join(WORK, "end.png"); end_card(endp)
inputs += ["-loop", "1", "-t", f"{END}", "-i", endp]
vf.append(f"[{nclip}:v]scale={int(W*1.06)}:-1,zoompan=z='1.0':x='(iw-{W})/2':y='(ih-{H})/2':d=1:s={W}x{H}:fps=30,setsar=1,format=yuv420p[v{nclip}]")
total = t + END
ex = nclip + 1
for (bgp, mkp, i, px, py, pw, ph, ln) in extra:
    inputs += ["-loop", "1", "-t", f"{ln}", "-i", bgp, "-loop", "1", "-t", f"{ln}", "-i", mkp]
    vf.append(f"[{ex + 1}:v]fps=30,format=gray[mk{i}];[pc{i}][mk{i}]alphamerge[pm{i}];[{ex}:v]fps=30,format=rgba[bg{i}];[bg{i}][pm{i}]overlay=x={px}:y={py}:shortest=1,setsar=1,format=yuv420p[v{i}]"); ex += 2
vf.append("".join(f"[v{i}]" for i in range(nclip + 1)) + f"concat=n={nclip + 1}:v=1:a=0[base]")
last = "base"; idx = ex
for k, (p, a, b, (cw, ch), yf) in enumerate(caps):
    inputs += ["-loop", "1", "-t", f"{b - a:.2f}", "-i", p]
    side = SHOTS[k][0] == "09_ui" and not tall
    x = "W*0.285-w/2" if side else "(W-w)/2"; y = "(H-h)/2" if side else f"{int(H * yf)}"
    # pop: scale 0.55 -> 1.1 -> 1.0 over the first 0.25 s
    vf.append(f"[{idx}:v]format=rgba,scale=w='trunc({cw}*if(lt(t,0.12),0.55+t/0.12*0.55,if(lt(t,0.25),1.1-(t-0.12)/0.13*0.1,1))/2)*2':h=-2:eval=frame,fade=out:st={b - a - 0.12:.2f}:d=0.12:alpha=1,setpts=PTS+{a:.3f}/TB[c{k}]")
    vf.append(f"[{last}][c{k}]overlay=x='{x}':y='{y}':eof_action=pass:enable='between(t,{a:.3f},{b:.3f})'[o{k}]")
    last = f"o{k}"; idx += 1
vf.append(f"[{last}]tpad=stop_mode=clone:stop_duration=2,trim=0:{total:.2f}[vout]")
# ---- audio: music + SFX at their times
music = os.path.join(proj, "Bridge", "trailer", "music.wav")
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
