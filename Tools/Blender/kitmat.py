"""Thudland shared material set (style bible v1 §1-2) and a remapper that moves CC0 kit models
(Kenney colormap atlases, Quaternius flat colours) onto it.

Set = the five palette colours + their derived tints, plus the desaturated environment neutrals the
bible allows (grass, leaf, wood, stone, snow). Props are matte foam/plastic: roughness 0.62, no textures.

remap(obj): for every face, sample the source colour (atlas texel at the face's UV centre, or the
material base colour), pick the nearest set colour in CIE Lab (with a chroma rule so greys stay grey),
and assign that set material. Returns {set colour: face count}.
Import with: sys.path.insert(0, "/home/claude/thud"); import kitmat
"""
import bpy, math

SET = {
    # palette + tints (hero colours: used sparingly on props)
    "orange": "#FF7A1A", "warm": "#FF9A3D", "blush": "#FF5F2E",
    "teal": "#22B8E0", "tealdk": "#1690B5", "sky": "#BFEAFF",
    "yellow": "#FFD23F", "yellowdk": "#F2B620",
    "navy": "#1B2A4A", "navylt": "#3A4E73",
    "cream": "#FFF4E2", "creamdk": "#EADFC9",
    # environment neutrals (desaturated, never competing with the hero)
    "grass": "#8DBF6A", "leaf": "#5E9E57", "leafdk": "#3F7A4A",
    "wood": "#B9835A", "wooddk": "#8A5E40",
    "stone": "#A7B0BC", "stonedk": "#6F7A8A",
    "snow": "#F4F8FB",
}
ROUGH = {"snow": 0.75, "stone": 0.8, "stonedk": 0.8, "wood": 0.7, "wooddk": 0.7}

def _s2l(c): return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4
def hex2srgb(h): h = h.lstrip('#'); return tuple(int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))
def hex2lin(h): return tuple(_s2l(c) for c in hex2srgb(h))

def srgb2lab(rgb):
    r, g, b = (_s2l(c) for c in rgb)
    x = (0.4124 * r + 0.3576 * g + 0.1805 * b) / 0.95047
    y = (0.2126 * r + 0.7152 * g + 0.0722 * b)
    z = (0.0193 * r + 0.1192 * g + 0.9505 * b) / 1.08883
    f = lambda t: t ** (1 / 3) if t > 0.008856 else 7.787 * t + 16 / 116
    fx, fy, fz = f(x), f(y), f(z)
    return (116 * fy - 16, 500 * (fx - fy), 200 * (fy - fz))

_LAB = {k: srgb2lab(hex2srgb(v)) for k, v in SET.items()}
NEUTRAL = {"cream", "creamdk", "stone", "stonedk", "snow", "navy", "navylt"}

def nearest(rgb, allow=None):
    L, a, b = srgb2lab(rgb)
    chroma = math.hypot(a, b)
    best, bd = None, 1e9
    for k, (L2, a2, b2) in _LAB.items():
        if allow and k not in allow: continue
        if chroma < 12 and k not in NEUTRAL: continue          # greys/whites stay neutral
        d = (L - L2) ** 2 * 0.6 + (a - a2) ** 2 + (b - b2) ** 2
        if d < bd: best, bd = k, d
    return best

_MATS = {}
def mat(name):
    if name in _MATS and _MATS[name].name in bpy.data.materials: return _MATS[name]
    m = bpy.data.materials.get("K_" + name) or bpy.data.materials.new("K_" + name)
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*hex2lin(SET[name]), 1)
    bsdf.inputs["Roughness"].default_value = ROUGH.get(name, 0.62)
    _MATS[name] = m
    return m

def _image_of(m):
    if not m or not m.use_nodes: return None
    for n in m.node_tree.nodes:
        if n.type == "TEX_IMAGE" and n.image: return n.image
    return None

_PIX = {}
def _pixels(img):
    if img.name not in _PIX:
        w, h = img.size
        _PIX[img.name] = (w, h, list(img.pixels[:]))   # linear floats RGBA (bpy converts sRGB on read? no: raw)
    return _PIX[img.name]

def _base_srgb(m):
    if not m or not m.use_nodes: return (0.8, 0.8, 0.8)
    b = m.node_tree.nodes.get("Principled BSDF")
    if not b: return (0.8, 0.8, 0.8)
    c = b.inputs["Base Color"].default_value
    lin2s = lambda v: 12.92 * v if v <= 0.0031308 else 1.055 * v ** (1 / 2.4) - 0.055
    return tuple(lin2s(max(0.0, min(1.0, c[i]))) for i in range(3))

def remap(obj, allow=None, override=None):
    """override: {set colour found -> set colour wanted}, e.g. {'grass': 'teal'} for a toy-park mat."""
    me = obj.data
    uv = me.uv_layers.active.data if me.uv_layers.active else None
    src = list(me.materials)
    picks, counts = [], {}
    for p in me.polygons:
        m = src[p.material_index] if p.material_index < len(src) else None
        img = _image_of(m)
        if img and uv:
            u = sum(uv[i].uv.x for i in p.loop_indices) / p.loop_total
            v = sum(uv[i].uv.y for i in p.loop_indices) / p.loop_total
            w, h, px = _pixels(img)
            x = min(w - 1, max(0, int((u % 1.0) * w))); y = min(h - 1, max(0, int((v % 1.0) * h)))
            i = (y * w + x) * 4
            rgb = (px[i], px[i + 1], px[i + 2])          # image pixels are stored as sRGB values for 8-bit PNGs
        else:
            rgb = _base_srgb(m)
        k = nearest(rgb, allow)
        if override: k = override.get(k, k)
        picks.append(k); counts[k] = counts.get(k, 0) + 1
    names = sorted(counts)
    me.materials.clear()
    for k in names: me.materials.append(mat(k))
    idx = {k: i for i, k in enumerate(names)}
    for p, k in zip(me.polygons, picks): p.material_index = idx[k]
    for p in me.polygons: p.use_smooth = p.use_smooth
    return counts
