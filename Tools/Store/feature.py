# Feature graphic 1024x500 from a real in-game frame (DevTest.StoreShots 09_feature), with the THUDLAND wordmark.
# usage: python3 feature.py <project_dir> <frame.jpg> <out.png>
import sys, os
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageEnhance
proj, src, out = sys.argv[1:4]
F = os.path.join(proj, "Assets", "Thudland", "Resources", "Fonts")
NAVY, YELLOW, CREAM, ORANGE = (27, 42, 74), (255, 210, 63), (255, 244, 226), (255, 122, 26)
S = 2; W, H = 1024 * S, 500 * S
im = Image.open(src).convert("RGB")
bx, by, bw = 330, 40, 1450; im = im.crop((bx, by, bx + bw, by + round(bw * 500 / 1024)))      # closer on Thud
im = im.resize((W, round(im.height * W / im.width)), Image.LANCZOS); im = im.crop((0, 0, W, H))
im = ImageEnhance.Color(im).enhance(1.14); im = ImageEnhance.Contrast(im).enhance(1.06)
# soft navy shade on the left so the logo reads
g = Image.new("L", (256, 1)); g.putdata([int(120 * max(0, 1 - i / 150) ** 1.4) for i in range(256)])
im.paste(Image.new("RGB", (W, H), NAVY), (0, 0), g.resize((W, H)))
def text(layer_im, xy, t, f, fill, stroke, shadow=10):
    sh = Image.new("RGBA", layer_im.size, (0, 0, 0, 0)); ImageDraw.Draw(sh).text((xy[0] + shadow * 0.5, xy[1] + shadow), t, font=f, fill=NAVY + (190,), stroke_width=stroke, stroke_fill=NAVY + (190,))
    layer_im = Image.alpha_composite(layer_im, sh.filter(ImageFilter.GaussianBlur(shadow * 0.7)))
    ImageDraw.Draw(layer_im).text(xy, t, font=f, fill=fill, stroke_width=stroke, stroke_fill=NAVY); return layer_im
r = im.convert("RGBA")
f1 = ImageFont.truetype(os.path.join(F, "Unbounded-Black.ttf"), 82 * S)
while f1.getlength("THUDLAND") > W * 0.52: f1 = ImageFont.truetype(f1.path, f1.size - 4)
logo = Image.new("RGBA", (W, H), (0, 0, 0, 0)); x, y = 44 * S, 150 * S
logo = text(logo, (x, y), "THUD", f1, YELLOW, 9 * S, 12); logo = text(logo, (x + f1.getlength("THUD"), y), "LAND", f1, CREAM, 9 * S, 12)
f2 = ImageFont.truetype(os.path.join(F, "Nunito-Black.ttf"), 34 * S)
logo = text(logo, (x + 6 * S, y + f1.size + 26 * S), "RAGDOLL SANDBOX 3D", f2, CREAM, 5 * S, 8)
logo = logo.rotate(2.5, resample=Image.BICUBIC, center=(x + 250 * S, y + 60 * S))
r = Image.alpha_composite(r, logo).convert("RGB").resize((1024, 500), Image.LANCZOS); r.save(out)
print("ok", r.size)
