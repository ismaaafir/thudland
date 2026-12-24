import os
"""Thud hero dummy: procedural, bevelled vinyl-toy ragdoll built in Blender (bpy).
11 separate segments with pivots at the joints (ragdoll-ready), smooth normals, UVs,
face + chest textures front-projected. Exports .blend, .fbx and .glb.
Style bible v1: palette orange/teal/yellow/navy/cream, soft vinyl, no outlines."""
import bpy, bmesh, math, os, sys
from mathutils import Vector

OUT = sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else "/home/claude/thud/out"
TEX = "/home/claude/thud/tex"
os.makedirs(OUT, exist_ok=True)

def srgb2lin(c):
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4

def hexlin(h, a=1.0):
    h = h.lstrip('#'); return (*[srgb2lin(int(h[i:i+2], 16) / 255) for i in (0, 2, 4)], a)

PAL = {"orange": "#FF7A1A", "teal": "#22B8E0", "yellow": "#FFD23F", "navy": "#1B2A4A", "cream": "#FFF4E2"}

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene

# ---------- mesh builders ----------
def spow(x, p):
    return math.copysign(abs(x) ** p, x)

def bm_superellipsoid(bm, a, b, c, n1=2.6, n2=2.6, rings=26, segs=36, offset=(0, 0, 0), m=None):
    e1, e2 = 2.0 / n1, 2.0 / n2
    ox, oy, oz = offset
    bot = bm.verts.new((ox, oy, oz - c)); top = bm.verts.new((ox, oy, oz + c))
    grid = []
    for i in range(1, rings):
        th = -math.pi / 2 + math.pi * i / rings
        row = []
        for j in range(segs):
            ph = -math.pi + 2 * math.pi * j / segs
            x = a * spow(math.cos(th), e1) * spow(math.cos(ph), e2)
            y = b * spow(math.cos(th), e1) * spow(math.sin(ph), e2)
            z = c * spow(math.sin(th), e1)
            row.append(bm.verts.new((ox + x, oy + y, oz + z)))
        grid.append(row)
    faces = []
    for j in range(segs):
        j2 = (j + 1) % segs
        faces.append(bm.faces.new((bot, grid[0][j2], grid[0][j])))
        faces.append(bm.faces.new((top, grid[-1][j], grid[-1][j2])))
        for i in range(len(grid) - 1):
            faces.append(bm.faces.new((grid[i][j], grid[i][j2], grid[i + 1][j2], grid[i + 1][j])))
    if m is not None:
        for f in faces: f.material_index = m
    return faces

def bm_lathe(bm, profile, segs=28, sy=1.0, offset=(0, 0, 0), m=None):
    """profile: list of (r, z) bottom->top. r==0 at an end makes a pole."""
    ox, oy, oz = offset
    rings, poles = [], {}
    for k, (r, z) in enumerate(profile):
        if r <= 1e-6:
            poles[k] = bm.verts.new((ox, oy, oz + z)); rings.append(None); continue
        rings.append([bm.verts.new((ox + r * math.cos(2 * math.pi * j / segs), oy + sy * r * math.sin(2 * math.pi * j / segs), oz + z)) for j in range(segs)])
    faces = []
    for k in range(len(profile) - 1):
        A, B = rings[k], rings[k + 1]
        for j in range(segs):
            j2 = (j + 1) % segs
            if A is None:   faces.append(bm.faces.new((poles[k], B[j2], B[j])))
            elif B is None: faces.append(bm.faces.new((A[j], A[j2], poles[k + 1])))
            else:           faces.append(bm.faces.new((A[j], A[j2], B[j2], B[j])))
    if m is not None:
        for f in faces: f.material_index = m
    return faces

def capsule_profile(r_top, r_bot, length, n=5):
    """Limb hanging from the pivot (z=0) down to z=-length, round ends."""
    pts = []
    for k in range(n + 1):            # bottom hemisphere
        a = -math.pi / 2 + (math.pi / 2) * k / n
        pts.append((r_bot * math.cos(a), -length + r_bot * math.sin(a)))
    for k in range(1, 4):             # shaft
        t = k / 4; pts.append((r_bot + (r_top - r_bot) * t, -length + length * t))
    for k in range(n + 1):            # top hemisphere
        a = (math.pi / 2) * k / n
        pts.append((r_top * math.cos(a), r_top * math.sin(a)))
    return pts

WORLD = {}
def make_obj(name, build, mats, pivot, parent=None):
    me = bpy.data.meshes.new(name); bm = bmesh.new()
    build(bm)
    bm.normal_update()
    bm.to_mesh(me); bm.free()
    for mt in mats: me.materials.append(mt)
    for p in me.polygons: p.use_smooth = True
    ob = bpy.data.objects.new(name, me); scene.collection.objects.link(ob)
    WORLD[name] = Vector(pivot)
    if parent:
        ob.parent = parent
        ob.location = Vector(pivot) - WORLD[parent.name]
    else:
        ob.location = pivot
    return ob

def uv_default(ob):
    me = ob.data
    uv = me.uv_layers.new(name="UV")
    for poly in me.polygons:
        for li in poly.loop_indices:
            v = me.vertices[me.loops[li].vertex_index].co
            uv.data[li].uv = (math.atan2(v.y, v.x) / (2 * math.pi) + 0.5, v.z * 0.5 + 0.5)

def uv_front(ob, cx, cz, half, mat_index=None):
    """Front projection (character faces -Y). Back-facing loops map to a plain corner of the texture."""
    me = ob.data
    uv = me.uv_layers.new(name="UV")
    for poly in me.polygons:
        front = poly.center.y < -0.004 and poly.normal.y < 0.25
        for li in poly.loop_indices:
            v = me.vertices[me.loops[li].vertex_index].co
            if front and (mat_index is None or poly.material_index == mat_index):
                uv.data[li].uv = (0.5 + (v.x - cx) / (2 * half), 0.5 + (v.z - cz) / (2 * half))
            else:
                uv.data[li].uv = (0.03, 0.97)

# ---------- materials ----------
def vinyl(name, hexcol, rough=0.38, coat=0.25, image=None, sss=0.06):
    mt = bpy.data.materials.new(name); mt.use_nodes = True
    bsdf = mt.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = hexlin(hexcol)
    bsdf.inputs["Roughness"].default_value = rough
    for key, val in (("Coat Weight", coat), ("Coat Roughness", 0.22), ("Subsurface Weight", sss), ("Specular IOR Level", 0.5)):
        if key in bsdf.inputs: bsdf.inputs[key].default_value = val
    if "Subsurface Radius" in bsdf.inputs: bsdf.inputs["Subsurface Radius"].default_value = (0.06, 0.03, 0.02)
    if "Subsurface Scale" in bsdf.inputs: bsdf.inputs["Subsurface Scale"].default_value = 0.02
    if image:
        tex = mt.node_tree.nodes.new("ShaderNodeTexImage")
        tex.image = bpy.data.images.load(image); tex.interpolation = "Cubic"
        tex.extension = "EXTEND"
        mt.node_tree.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    return mt

M_ORANGE = vinyl("Thud_Orange", PAL["orange"])
M_CREAM = vinyl("Thud_Cream", PAL["cream"], rough=0.42, coat=0.15, sss=0.04)
M_TEAL = vinyl("Thud_Teal", PAL["teal"], rough=0.4)
M_NAVY = vinyl("Thud_Navy", PAL["navy"], rough=0.5, coat=0.1, sss=0.0)
EXPR = os.environ.get("THUD_FACE", "wow")
M_FACE = vinyl("Thud_Face", PAL["orange"], image=f"{TEX}/face_{EXPR}.png")
M_CHEST = vinyl("Thud_Chest", PAL["orange"], image=f"{TEX}/chest.png")

# ---------- skeleton layout (metres, Z up, facing -Y) ----------
PELVIS = (0, 0, 0.62); CHEST = (0, 0, 0.68); NECK = (0, 0, 1.065)
SHO = 0.235; SHO_Z = 0.985; ELB_Z = 0.775
HIP = 0.098; HIP_Z = 0.585; KNEE_Z = 0.365

pelvis = make_obj("Pelvis", lambda bm: (
    bm_superellipsoid(bm, 0.175, 0.125, 0.095, 2.8, 2.6, offset=(0, 0, -0.01), m=0),
    bm_lathe(bm, [(0.0, 0.03), (0.13, 0.03), (0.155, 0.055), (0.15, 0.085), (0.0, 0.085)], segs=32, sy=0.72, m=1)),
    [M_TEAL, M_CREAM], PELVIS)

def torso(bm):
    prof = [(0.0, 0.0), (0.12, 0.0), (0.145, 0.03), (0.15, 0.08), (0.17, 0.15), (0.195, 0.23),
            (0.205, 0.29), (0.198, 0.33), (0.17, 0.365), (0.12, 0.39), (0.0, 0.40)]
    bm_lathe(bm, prof, segs=40, sy=0.70, m=0)
    bm_superellipsoid(bm, 0.075, 0.07, 0.05, 2.0, 2.0, rings=14, segs=20, offset=(0, 0, 0.40), m=1)  # neck ball
chest = make_obj("Chest", torso, [M_CHEST, M_CREAM], CHEST, pelvis)
uv_front(chest, 0, 0.21, 0.30, mat_index=0)

def head(bm):
    bm_superellipsoid(bm, 0.315, 0.27, 0.29, 2.5, 2.7, rings=26, segs=38, offset=(0, 0, 0.27), m=0)
head_ob = make_obj("Head", head, [M_FACE], NECK, chest)
uv_front(head_ob, 0, 0.27, 0.32)

def arm_upper(bm):
    bm_superellipsoid(bm, 0.086, 0.086, 0.086, 2.0, 2.0, rings=10, segs=18, m=1)        # shoulder ball
    bm_lathe(bm, capsule_profile(0.074, 0.066, 0.19), segs=18, offset=(0, 0, -0.02), m=0)

def arm_lower(bm, side):
    bm_superellipsoid(bm, 0.072, 0.072, 0.072, 2.0, 2.0, rings=10, segs=16, m=1)        # elbow ball
    bm_lathe(bm, capsule_profile(0.064, 0.058, 0.15), segs=18, offset=(0, 0, -0.02), m=0)
    bm_superellipsoid(bm, 0.088, 0.064, 0.098, 2.6, 2.4, rings=12, segs=18, offset=(0, 0, -0.245), m=1)  # mitten
    bm_lathe(bm, capsule_profile(0.032, 0.03, 0.05), segs=14, offset=(side * 0.0, -0.062, -0.21), m=1)  # thumb

def leg_upper(bm):
    bm_superellipsoid(bm, 0.1, 0.1, 0.1, 2.0, 2.0, rings=10, segs=18, m=1)        # hip ball
    bm_lathe(bm, capsule_profile(0.094, 0.084, 0.19), segs=20, offset=(0, 0, -0.02), m=0)

def leg_lower(bm):
    bm_superellipsoid(bm, 0.088, 0.088, 0.088, 2.0, 2.0, rings=10, segs=18, m=1)           # knee ball
    bm_lathe(bm, capsule_profile(0.08, 0.074, 0.17), segs=20, offset=(0, 0, -0.02), m=0)
    bm_superellipsoid(bm, 0.1, 0.16, 0.075, 2.8, 2.6, rings=12, segs=20, offset=(0, -0.04, -0.29), m=2)  # boot
    bm_lathe(bm, [(0.0, -0.367), (0.086, -0.367), (0.094, -0.35), (0.0, -0.35)], segs=26, sy=1.65, offset=(0, -0.04, 0), m=1)  # sole

parts = [chest, head_ob, pelvis]
for side, sx in (("L", 1), ("R", -1)):
    ua = make_obj(f"UpperArm.{side}", arm_upper, [M_ORANGE, M_CREAM], (sx * SHO, 0, SHO_Z), chest)
    la = make_obj(f"LowerArm.{side}", lambda bm, s=sx: arm_lower(bm, s), [M_ORANGE, M_CREAM], (sx * SHO, 0, ELB_Z), ua)
    ul = make_obj(f"UpperLeg.{side}", leg_upper, [M_ORANGE, M_CREAM], (sx * HIP, 0, HIP_Z), pelvis)
    ll = make_obj(f"LowerLeg.{side}", leg_lower, [M_ORANGE, M_CREAM, M_NAVY], (sx * HIP, 0, KNEE_Z), ul)
    parts += [ua, la, ul, ll]
for ob in parts:
    if ob.name not in ("Chest", "Head"): uv_default(ob)

rig = bpy.data.objects.new("Thud", None); scene.collection.objects.link(rig)
pelvis.parent = rig

tris = sum(sum(len(p.vertices) - 2 for p in ob.data.polygons) for ob in parts)
print("TRIS", tris)
bpy.ops.wm.save_as_mainfile(filepath=f"{OUT}/thud.blend")
import sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import fbx_hier                                   # nested parts: never bake_space_transform (see fbx_hier.py)
fbx_hier.export(rig, f"{OUT}/thud.fbx", path_mode="COPY", embed_textures=False)
bpy.ops.object.select_all(action="SELECT")
bpy.ops.export_scene.gltf(filepath=f"{OUT}/thud.glb", export_format="GLB", use_selection=True)
print("EXPORTED")
