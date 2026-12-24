"""Thud hero textures: face expressions (front-projected on the head) and chest badge.
Palette = style bible v1. Drawn with cairo (antialiased vector shapes)."""
import math, sys, cairocffi as cairo

PAL = {
    "orange": "#FF7A1A", "teal": "#22B8E0", "yellow": "#FFD23F",
    "navy": "#1B2A4A", "cream": "#FFF4E2",
}
DER = {  # tints/shades derived from the 5 core colours
    "white": "#FFFBF5", "blush": "#FF5F2E", "tongue": "#E8452C", "mouth": "#24344F",
}

def rgb(h):
    h = h.lstrip('#'); return tuple(int(h[i:i+2], 16) / 255 for i in (0, 2, 4))

def ellipse(ctx, cx, cy, rx, ry, rot=0.0):
    ctx.save(); ctx.translate(cx, cy); ctx.rotate(rot); ctx.scale(rx, ry)
    ctx.arc(0, 0, 1, 0, 2 * math.pi); ctx.restore()

def fill(ctx, col, a=1.0):
    r, g, b = rgb(col); ctx.set_source_rgba(r, g, b, a); ctx.fill()

def stroke(ctx, col, w):
    r, g, b = rgb(col); ctx.set_source_rgb(r, g, b); ctx.set_line_width(w)
    ctx.set_line_cap(cairo.LINE_CAP_ROUND); ctx.set_line_join(cairo.LINE_JOIN_ROUND); ctx.stroke()

def eye(ctx, cx, cy, S, look=(0.0, 0.0), kind="open", pupil=1.0):
    rx, ry = 0.098 * S, 0.128 * S
    if kind == "closed":       # tight > < squint
        ctx.move_to(cx - rx, cy - ry * 0.45); ctx.line_to(cx + rx * 0.7, cy); ctx.line_to(cx - rx, cy + ry * 0.45)
        stroke(ctx, DER["mouth"], 0.026 * S); return
    if kind == "spiral":
        ellipse(ctx, cx, cy, rx, ry); fill(ctx, DER["white"])
        ctx.save(); ctx.translate(cx, cy)
        t = 0.0; ctx.move_to(0, 0)
        while t < 5.2 * math.pi:
            r = 0.0105 * S * t; ctx.line_to(r * math.cos(t) * 0.82, r * math.sin(t)); t += 0.15
        ctx.restore(); stroke(ctx, PAL["navy"], 0.017 * S); return
    ellipse(ctx, cx, cy, rx, ry); fill(ctx, DER["white"])
    ellipse(ctx, cx, cy, rx, ry); stroke(ctx, PAL["navy"], 0.010 * S)
    px, py = cx + look[0] * rx * 0.35, cy + look[1] * ry * 0.3
    pr = 0.064 * S * pupil
    ellipse(ctx, px, py, pr, pr * 1.08); fill(ctx, PAL["navy"])
    ellipse(ctx, px - pr * 0.32, py - pr * 0.38, pr * 0.34, pr * 0.34); fill(ctx, DER["white"])
    ellipse(ctx, px + pr * 0.36, py + pr * 0.34, pr * 0.14, pr * 0.14); fill(ctx, DER["white"])

def face(path, expr, size=1024):
    S = size
    surf = cairo.ImageSurface(cairo.FORMAT_RGB24, S, S); ctx = cairo.Context(surf)
    ctx.rectangle(0, 0, S, S); fill(ctx, PAL["orange"])
    ex, ey = 0.145, 0.40   # eye offset from centre (u), eye height (v from top)
    # cheeks
    for sx in (-1, 1):
        ellipse(ctx, S * (0.5 + sx * 0.235), S * 0.585, 0.06 * S, 0.035 * S); fill(ctx, DER["blush"], 0.55)
    if expr == "wow":            # delighted shock: icon + key art
        for sx in (-1, 1):
            eye(ctx, S * (0.5 + sx * ex), S * ey, S, look=(0, -0.2), pupil=0.92)
            ctx.move_to(S * (0.5 + sx * 0.075), S * 0.255)
            ctx.curve_to(S * (0.5 + sx * 0.12), S * 0.215, S * (0.5 + sx * 0.19), S * 0.215, S * (0.5 + sx * 0.235), S * 0.25)
            stroke(ctx, PAL["navy"], 0.03 * S)
        # big open grin (D shape): flat-ish top, deep round bottom
        cx, top, w, h = S * 0.5, S * 0.585, S * 0.17, S * 0.165
        ctx.move_to(cx - w, top); ctx.curve_to(cx - w * 0.5, top - S * 0.022, cx + w * 0.5, top - S * 0.022, cx + w, top)
        ctx.curve_to(cx + w * 1.0, top + h * 0.95, cx - w * 1.0, top + h * 0.95, cx - w, top); ctx.close_path()
        path_m = ctx.copy_path(); fill(ctx, DER["mouth"])
        ctx.save(); ctx.append_path(path_m); ctx.clip()
        ctx.rectangle(cx - w, top - S * 0.03, 2 * w, S * 0.045); fill(ctx, DER["white"])   # top teeth
        ellipse(ctx, cx + w * 0.1, top + h * 0.78, w * 0.62, h * 0.32); fill(ctx, DER["tongue"])
        ctx.restore()
        ctx.append_path(path_m); stroke(ctx, PAL["navy"], 0.012 * S)
    elif expr == "shock":        # airborne: wide eyes, small pupils, round O mouth (the icon's expression)
        for sx in (-1, 1):
            c = S * (0.5 + sx * ex)
            ellipse(ctx, c, S * (ey - 0.005), 0.108 * S, 0.142 * S); fill(ctx, DER["white"])
            ellipse(ctx, c, S * (ey - 0.005), 0.108 * S, 0.142 * S); stroke(ctx, PAL["navy"], 0.011 * S)
            pr = 0.050 * S; px, py = c - sx * S * 0.012, S * (ey + 0.01)
            ellipse(ctx, px, py, pr, pr * 1.08); fill(ctx, PAL["navy"])
            ellipse(ctx, px - pr * 0.32, py - pr * 0.38, pr * 0.36, pr * 0.36); fill(ctx, DER["white"])
            ctx.move_to(S * (0.5 + sx * 0.07), S * 0.205)
            ctx.curve_to(S * (0.5 + sx * 0.12), S * 0.165, S * (0.5 + sx * 0.19), S * 0.175, S * (0.5 + sx * 0.245), S * 0.225)
            stroke(ctx, PAL["navy"], 0.03 * S)
        cx, cy, rx, ry = S * 0.5, S * 0.665, S * 0.088, S * 0.105
        ellipse(ctx, cx, cy, rx, ry); fill(ctx, DER["mouth"])
        ctx.save(); ellipse(ctx, cx, cy, rx, ry); ctx.clip()
        ctx.rectangle(cx - rx, cy - ry, 2 * rx, S * 0.034); fill(ctx, DER["white"])
        ellipse(ctx, cx, cy + ry * 0.72, rx * 0.72, ry * 0.45); fill(ctx, DER["tongue"])
        ctx.restore(); ellipse(ctx, cx, cy, rx, ry); stroke(ctx, PAL["navy"], 0.013 * S)
    elif expr == "grin":         # idle
        for sx in (-1, 1):
            eye(ctx, S * (0.5 + sx * ex), S * (ey + 0.01), S, look=(0, 0.1), pupil=1.0)
            ctx.move_to(S * (0.5 + sx * 0.08), S * 0.27); ctx.line_to(S * (0.5 + sx * 0.22), S * 0.265)
            stroke(ctx, PAL["navy"], 0.028 * S)
        cx, y, w = S * 0.5, S * 0.60, S * 0.13
        ctx.move_to(cx - w, y); ctx.curve_to(cx - w * 0.5, y + S * 0.085, cx + w * 0.5, y + S * 0.085, cx + w, y)
        ctx.curve_to(cx + w * 0.4, y + S * 0.02, cx - w * 0.4, y + S * 0.02, cx - w, y); ctx.close_path()
        fill(ctx, DER["mouth"])
    elif expr == "dizzy":
        for sx in (-1, 1):
            eye(ctx, S * (0.5 + sx * ex), S * ey, S, kind="spiral")
        cx, y = S * 0.5, S * 0.64
        ctx.move_to(cx - S * 0.11, y)
        for k in range(1, 7):
            ctx.line_to(cx - S * 0.11 + k * S * 0.0367, y + (S * 0.02 if k % 2 else -S * 0.01))
        stroke(ctx, DER["mouth"], 0.022 * S)
    elif expr == "ouch":         # squint wince
        eye(ctx, S * (0.5 - ex), S * ey, S, kind="closed")
        ctx.save(); ctx.translate(S * (0.5 + ex), S * ey); ctx.scale(-1, 1); ctx.translate(-S * (0.5 + ex), -S * ey)
        eye(ctx, S * (0.5 + ex), S * ey, S, kind="closed"); ctx.restore()
        cx, y, w = S * 0.5, S * 0.62, S * 0.11
        ctx.move_to(cx - w, y + S * 0.02); ctx.curve_to(cx - w * 0.4, y - S * 0.03, cx + w * 0.4, y - S * 0.03, cx + w, y + S * 0.02)
        ctx.curve_to(cx + w * 0.4, y + S * 0.06, cx - w * 0.4, y + S * 0.06, cx - w, y + S * 0.02); ctx.close_path()
        fill(ctx, DER["mouth"])
        ctx.rectangle(cx - w * 0.75, y - S * 0.012, w * 1.5, S * 0.03); fill(ctx, DER["white"])
    surf.write_to_png(path)

def chest(path, size=1024):
    S = size
    surf = cairo.ImageSurface(cairo.FORMAT_RGB24, S, S); ctx = cairo.Context(surf)
    ctx.rectangle(0, 0, S, S); fill(ctx, PAL["orange"])
    cx, cy, r = S * 0.5, S * 0.42, S * 0.11
    ellipse(ctx, cx, cy, r * 1.18, r * 1.18); fill(ctx, PAL["cream"])
    for k in range(4):           # quadrant test-marker badge
        ctx.move_to(cx, cy); ctx.arc(cx, cy, r, k * math.pi / 2 - math.pi / 2, (k + 1) * math.pi / 2 - math.pi / 2); ctx.close_path()
        fill(ctx, PAL["yellow"] if k % 2 == 0 else PAL["navy"])
    ellipse(ctx, cx, cy, r, r); stroke(ctx, PAL["navy"], S * 0.012)
    surf.write_to_png(path)

if __name__ == "__main__":
    out = sys.argv[1]
    for e in ("wow", "shock", "grin", "dizzy", "ouch"):
        face(f"{out}/face_{e}.png", e)
    chest(f"{out}/chest.png")
    print("ok")
