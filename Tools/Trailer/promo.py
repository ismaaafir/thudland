# Thudland landscape promo for the Play listing and YouTube: "CAN HE SURVIVE THIS?"
# One toy against everything, a SURVIVED counter, he gets back up, then the player's own hands.
# Frames come from DevTest.TrailerWide / Trailer (Bridge/trailer2). usage: python3 promo.py <project_dir> <out.mp4>
import os, subprocess, sys
from PIL import Image, ImageDraw, ImageFont, ImageFilter
proj, out = sys.argv[1], sys.argv[2]
W, H = 1920, 1080
B = os.path.join(proj, "Bridge", "trailer2"); R = os.path.join(proj, "Assets", "Thudland", "Resources")
FONT, FONT2, SFX = os.path.join(R, "Fonts", "Unbounded-Black.ttf"), os.path.join(R, "Fonts", "Nunito-Black.ttf"), os.path.join(R, "Sfx")
WORK = os.path.join(proj, "Bridge", "promo", "work"); os.makedirs(WORK, exist_ok=True)
ORANGE, TEAL, YELLOW, NAVY, CREAM = "#FF7A1A", "#22B8E0", "#FFD23F", "#1B2A4A", "#FFF4E2"
# clip, trim start, length, caption, counter after the hit ("" = none, "a>b@t" = ticks over at t), sfx
S = [
 ("01_punch",   0.20, 1.55, "CAN HE SURVIVE THIS?", "0>1@0.95", [("punch",0.28,1.0),("squeak_0",0.45,.7),("impact",0.75,.8)]),
 ("02_bull",    0.50, 1.60, "A BULL?",       "1>2@0.95", [("bull",0,.9),("impact",.75,.9),("squeak_0",.85,.6)]),
 ("01_bomb",    0.75, 1.30, "A PARTY BOMB?", "2>3@0.65", [("boom",.5,.9),("confetti",.55,.8),("squeak_1",.7,.6)]),
 ("03_kart",    0.70, 1.80, "A KART CRASH?", "3>4@1.0",  [("engine",0,.5),("impact",.8,1.0),("whoosh",.85,.7)]),
 ("04_tornado", 0.50, 1.90, "A TORNADO?",    "4>5@1.4",  [("wind",0,.9),("whoosh",.8,.6)]),
 ("07_tsunami", 0.00, 1.60, "A TSUNAMI?",    "5>6@1.15",  [("wave",0,1.0),("splash",.9,.8)]),
 ("05_meteors", 0.20, 1.75, "METEORS?!",     "6>7@1.3",  [("whistle",0,.5),("boom",.6,.9),("boom",.95,1.0),("boom",1.3,.7)]),
 ("06_blackhole",0.25, 2.10, "A BLACK HOLE?!","7>8@1.6", [("hum",0,.8),("implode",1.4,.7)]),
 ("10_up",      0.35, 2.05, "...HE'S FINE!", "", [("boing",.4,.6),("squeak_1",.9,.5),("chime",1.1,.6)]),
 ("00_grab",    0.10, 2.70, "YOU GRAB. YOU THROW.", "", [("squeak_2",.35,.6),("whoosh",.8,.6),("whoosh",1.35,1.0),("impact",2.1,1.0)]),
 ("P:09_ui",    0.10, 2.30, "34 THINGS\nTO PLAY WITH", "", [("ui_tap",.15,.8),("spawn",.2,.7),("impact",1.25,.9),("squeak_0",1.3,.6)]),
 ("03_rocket",  0.10, 1.30, "CRASHABLE RIDES", "", [("rocket",0,.8),("impact",.7,1.0)]),
 ("11_goal",    0.40, 1.35, "STARS TO WIN",  "", [("whoosh",.05,.7),("thwock",.25,1.0),("chime",.4,.9)]),
 ("08_skins",   0.00, 1.70, "18 LOOKS",      "", [("pop",.2*i,.8) for i in range(8)]),
]
END = 2.6
def font(p, s): return ImageFont.truetype(p, s)
def text_png(text, path, size, fill=CREAM, room=.88, rot=3.0):
    f = font(FONT, size); lines = text.split("\n")
    while max(f.getlength(l) for l in lines) > W * room: size -= 4; f = font(FONT, size)
    pad = 60; lh = int(size * 1.18); tw = int(max(f.getlength(l) for l in lines)); im = Image.new("RGBA", (tw + pad * 2, lh * len(lines) + pad * 2))
    sh = Image.new("RGBA", im.size)
    for i, l in enumerate(lines): ImageDraw.Draw(sh).text((im.width / 2 + 7, pad + lh * (i + .5) + 11), l, font=f, anchor="mm", fill=(27,42,74,150), stroke_width=13, stroke_fill=(27,42,74,150))
    im = Image.alpha_composite(im, sh.filter(ImageFilter.GaussianBlur(6)))
    for i, l in enumerate(lines): ImageDraw.Draw(im).text((im.width / 2, pad + lh * (i + .5)), l, font=f, anchor="mm", fill=fill, stroke_width=13, stroke_fill=NAVY)
    im = im.rotate(rot, resample=Image.BICUBIC, expand=True); im = im.crop((0, 0, im.width // 2 * 2, im.height // 2 * 2)); im.save(path); return im.size
def counter_png(n, path, hot):
    f, f2 = font(FONT2, 46), font(FONT, 58); label = "SURVIVED"; w = int(f.getlength(label) + f2.getlength("8") + 118); w += w % 2; im = Image.new("RGBA", (w, 104)); d = ImageDraw.Draw(im)
    d.rounded_rectangle((4, 10, w - 4, 100), 40, fill=NAVY); d.rounded_rectangle((4, 4, w - 4, 92), 40, fill=YELLOW if hot else CREAM, outline=NAVY, width=7)
    d.text((40, 47), label, font=f, fill=NAVY, anchor="lm"); d.text((w - 44, 46), str(n), font=f2, fill=ORANGE, anchor="rm", stroke_width=5, stroke_fill=NAVY); im.save(path)
sys.argv = ["compose.py", "wide", proj, "-"]                       # the pointing hand is shared with the older composer
src = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "compose.py"), encoding="utf-8").read(); a = src.index("def hand("); b = src.index("def end_card(")
tall = False; exec(src[a:b])
def end_card(path):
    base = os.path.join(CL("10_up"), sorted(os.listdir(CL("10_up")))[-1]); im = Image.open(base).convert("RGB").resize((W, H)).filter(ImageFilter.GaussianBlur(22)); im = Image.blend(im, Image.new("RGB", (W, H), TEAL), .45).convert("RGBA")
    wm = Image.open(os.path.join(R, "Icons", "wordmark.png")).convert("RGBA"); ww = 1180; wm = wm.resize((ww, round(ww * wm.height / wm.width)), Image.LANCZOS); y = 330; im.paste(wm, ((W - ww) // 2, y), wm); y += wm.height + 74
    d = ImageDraw.Draw(im); d.text((W / 2, y), "RAGDOLL SANDBOX 3D", font=font(FONT2, 74), fill=NAVY, anchor="mm", stroke_width=8, stroke_fill=CREAM); y += 128
    t = "4 MAPS   •   4 DISASTERS   •   PLAYS OFFLINE"; f = font(FONT2, 54); w = f.getlength(t) + 110; x = (W - w) / 2
    d.rounded_rectangle((x, y - 46, x + w, y + 62), 52, fill=NAVY); d.rounded_rectangle((x, y - 54, x + w, y + 50), 50, fill=YELLOW, outline=NAVY, width=8); d.text((W / 2, y - 3), t, font=f, fill=NAVY, anchor="mm"); im.convert("RGB").save(path)
def CL(c): return os.path.join(B, "tall", c[2:]) if c.startswith("P:") else os.path.join(B, "wide", c)
inp, vf, ov, t = [], [], [], 0.0
for i, (c, ss, ln, cap, cnt, sfx) in enumerate(S):
    d = CL(c)
    if c == "00_grab": d = with_hand(d, d + ".rings.txt", os.path.join(WORK, c))
    inp += ["-framerate", "30", "-start_number", str(round(ss * 30)), "-t", f"{ln}", "-i", os.path.join(d, "%04d.jpg")]
    if c.startswith("P:"):                                          # the real portrait screen beside its caption
        ph = 1000; pw = 562; vf.append(f"[{i}:v]fps=30,split[a{i}][b{i}];[a{i}]scale=240:-2,crop=240:135,gblur=sigma=5,eq=brightness=-0.08,scale={W}:{H}[g{i}];[b{i}]scale={pw}:{ph},pad={pw+24}:{ph+24}:12:12:color=0x1B2A4A[f{i}];[g{i}][f{i}]overlay=x=1130:y={(H-ph-24)//2},setsar=1,format=yuv420p[v{i}]")
    else: vf.append(f"[{i}:v]scale={W}:{H},setsar=1,fps=30,format=yuv420p[v{i}]")
    p = os.path.join(WORK, f"cap{i}.png"); phone = c.startswith("P:"); sz = text_png(cap, p, 96 if phone else 118, room=.5 if phone else .86, fill=YELLOW if cap.startswith("...") else CREAM)
    ov.append((p, t + (0 if i == 0 else .05), t + ln, sz, "560-w/2" if phone else "(W-w)/2", "(H-h)/2" if phone else "26", i != 0))
    if cnt:
        a, r = cnt.split("@"); lo, hi = a.split(">"); at = float(r)
        for n, x0, x1, hot in ((lo, 0, at, False), (hi, at, ln, True)):
            q = os.path.join(WORK, f"cnt{n}{int(hot)}.png"); counter_png(n, q, hot); ov.append((q, t + x0, t + x1, Image.open(q).size, "48", "H-h-40", hot))
    t += ln
n = len(S); e = os.path.join(WORK, "end.png"); end_card(e); inp += ["-loop", "1", "-framerate", "30", "-t", f"{END}", "-i", e]; vf.append(f"[{n}:v]scale={W}:{H},setsar=1,fps=30,format=yuv420p,fade=in:0:6:color=white[v{n}]"); total = t + END
vf.append("".join(f"[v{i}]" for i in range(n + 1)) + f"concat=n={n+1}:v=1:a=0[base]"); last = "base"; idx = n + 1
for k, (p, a, b, (cw, ch), x, y, pop) in enumerate(ov):
    inp += ["-loop", "1", "-framerate", "30", "-t", f"{b-a+.3:.2f}", "-i", p]
    sc = f"scale=w='trunc({cw}*if(lt(t,0.10),0.6+t/0.10*0.5,if(lt(t,0.22),1.1-(t-0.10)/0.12*0.1,1))/2)*2':h=-2:eval=frame," if pop else ""
    vf.append(f"[{idx}:v]format=rgba,{sc}setpts=PTS+{a:.3f}/TB[c{k}]"); vf.append(f"[{last}][c{k}]overlay=x='{x}':y='{y}':eof_action=pass:enable='between(t,{a:.3f},{b-.01:.3f})'[o{k}]"); last = f"o{k}"; idx += 1
vf.append(f"[{last}]tpad=stop_mode=clone:stop_duration=2,trim=0:{total:.2f}[vout]")
inp += ["-i", os.path.join(B, "music.wav")]; af = [f"[{idx}:a]volume=0.55,atrim=0:{total:.2f},afade=out:st={total-1.4:.2f}:d=1.4[mus]"]; mx = ["[mus]"]; idx += 1; t = 0.0
for (c, ss, ln, cap, cnt, sfx) in S:
    ev = list(sfx) + ([("ui_tap", float(cnt.split("@")[1]), .9)] if cnt else [])
    for (name, at, vol) in ev:
        q = os.path.join(SFX, name + ".wav")
        if not os.path.exists(q): print("missing sfx", name); continue
        ms = int((t + at) * 1000); inp += ["-t", f"{max(.3, ln - at + .5):.2f}", "-i", q]; af.append(f"[{idx}:a]aresample=44100,aformat=channel_layouts=stereo,volume={vol},adelay={ms}|{ms}[s{idx}]"); mx.append(f"[s{idx}]"); idx += 1
    t += ln
af.append("".join(mx) + f"amix=inputs={len(mx)}:normalize=0:duration=first,aformat=channel_layouts=stereo,loudnorm=I=-14:TP=-1.5,aresample=48000,aformat=channel_layouts=stereo[aout]")
g = os.path.join(WORK, "graph.txt"); open(g, "w").write(";".join(vf + af))
r = subprocess.run(["ffmpeg", "-y", "-loglevel", "error"] + inp + ["-filter_complex_script", g, "-map", "[vout]", "-map", "[aout]", "-c:v", "libx264", "-preset", "medium", "-crf", "18", "-pix_fmt", "yuv420p", "-c:a", "aac", "-b:a", "192k", "-r", "30", "-movflags", "+faststart", "-t", f"{total:.2f}", out], capture_output=True, text=True)
print("ffmpeg rc", r.returncode, r.stderr[-1500:]); print("duration", round(total, 2))
