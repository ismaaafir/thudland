"""Thudland hero skins: 9 hats built to sit on Thud's head (vinyl style, palette tints). Each hat's origin is Thud's
neck pivot (the Head segment's pivot), so in Unity it is a child of Head at local zero. Exported like thud.fbx
(FBX_SCALE_ALL, baked space transform) so the importer scale can be copied from the hero.
Also renders 18 skin portraits (hat + outfit colour) for the picker. Usage: python3 build_hats.py -- <outdir> [render]"""
import bpy, bmesh, math, os, sys
from mathutils import Vector

args = sys.argv[sys.argv.index("--") + 1:]
OUT = args[0]; RENDER = len(args) > 1 and args[1] == "render"
os.makedirs(OUT, exist_ok=True)

def srgb2lin(c): return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4
def lin(h): h = h.lstrip('#'); return (*[srgb2lin(int(h[i:i+2], 16) / 255) for i in (0, 2, 4)], 1.0)
def spow(x, p): return math.copysign(abs(x) ** p, x)

bpy.ops.wm.open_mainfile(filepath="/home/claude/thud/out/thud.blend")
scene = bpy.context.scene
NECK = Vector(bpy.data.objects["Head"].matrix_world.translation)
MATS = {}
def vinyl(h, rough=0.42, coat=0.2):
    if h in MATS: return MATS[h]
    m = bpy.data.materials.new("A_" + h.lstrip("#").upper() + "_" + str(int(rough * 100))); m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]; b.inputs["Base Color"].default_value = lin(h); b.inputs["Roughness"].default_value = rough
    if "Coat Weight" in b.inputs: b.inputs["Coat Weight"].default_value = coat
    MATS[h] = m; return m
O, T, Y, N, C = "#FF7A1A", "#22B8E0", "#FFD23F", "#1B2A4A", "#FFF4E2"
NL, W, WD, YD, BL = "#3A4E73", "#B9835A", "#8A5E40", "#F2B620", "#FF5F2E"

def ell(bm, a, b, c, off, m, n=2.2, rings=14, segs=24, zmin=-1.0):
    e = 2.0 / n; ox, oy, oz = off; grid = []
    for i in range(rings + 1):
        th = -math.pi / 2 + math.pi * i / rings
        if math.sin(th) < zmin: continue
        row = []
        for j in range(segs):
            ph = 2 * math.pi * j / segs
            row.append(bm.verts.new((ox + a * spow(math.cos(th), e) * spow(math.cos(ph), e), oy + b * spow(math.cos(th), e) * spow(math.sin(ph), e), oz + c * spow(math.sin(th), e))))
        grid.append(row)
    for i in range(len(grid) - 1):
        for j in range(segs):
            f = bm.faces.new((grid[i][j], grid[i][(j + 1) % segs], grid[i + 1][(j + 1) % segs], grid[i + 1][j])); f.material_index = m
    if zmin > -1.0:   # cap the open bottom
        f = bm.faces.new(list(reversed(grid[0]))); f.material_index = m

def cone(bm, r0, r1, z0, z1, m, segs=24, off=(0, 0)):
    a = [bm.verts.new((off[0] + r0 * math.cos(2 * math.pi * j / segs), off[1] + r0 * math.sin(2 * math.pi * j / segs), z0)) for j in range(segs)]
    if r1 <= 1e-4:
        tip = bm.verts.new((off[0], off[1], z1))
        for j in range(segs): f = bm.faces.new((a[j], a[(j + 1) % segs], tip)); f.material_index = m
    else:
        b = [bm.verts.new((off[0] + r1 * math.cos(2 * math.pi * j / segs), off[1] + r1 * math.sin(2 * math.pi * j / segs), z1)) for j in range(segs)]
        for j in range(segs): f = bm.faces.new((a[j], a[(j + 1) % segs], b[(j + 1) % segs], b[j])); f.material_index = m
        f = bm.faces.new(b); f.material_index = m
    f = bm.faces.new(list(reversed(a))); f.material_index = m

def torus(bm, R, r, z, m, segs=32, sides=10, sy=1.0, off=(0, 0)):
    rings = []
    for j in range(segs):
        a = 2 * math.pi * j / segs; ring = []
        for k in range(sides):
            b = 2 * math.pi * k / sides
            rr = R + r * math.cos(b)
            ring.append(bm.verts.new((off[0] + rr * math.cos(a), off[1] + sy * rr * math.sin(a), z + r * math.sin(b))))
        rings.append(ring)
    for j in range(segs):
        for k in range(sides):
            f = bm.faces.new((rings[j][k], rings[(j + 1) % segs][k], rings[(j + 1) % segs][(k + 1) % sides], rings[j][(k + 1) % sides])); f.material_index = m

def disc(bm, r, z, m, segs=32, sy=1.0, off=(0, 0), thick=0.02):
    cone_pts = (r, r, z, z + thick)
    a = [bm.verts.new((off[0] + r * math.cos(2 * math.pi * j / segs), off[1] + sy * r * math.sin(2 * math.pi * j / segs), z)) for j in range(segs)]
    b = [bm.verts.new((off[0] + r * math.cos(2 * math.pi * j / segs), off[1] + sy * r * math.sin(2 * math.pi * j / segs), z + thick)) for j in range(segs)]
    for j in range(segs): f = bm.faces.new((a[j], a[(j + 1) % segs], b[(j + 1) % segs], b[j])); f.material_index = m
    f = bm.faces.new(b); f.material_index = m; f = bm.faces.new(list(reversed(a))); f.material_index = m

TOP = 0.52     # head crown height above the neck pivot (head is ~0.56 tall from the neck)
HATS = {}
def hat(name, mats, build):
    bm = bmesh.new(); build(bm)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    for h in mats: me.materials.append(vinyl(h))
    for p in me.polygons: p.use_smooth = True
    ob = bpy.data.objects.new(name, me); scene.collection.objects.link(ob)
    ob.location = NECK
    HATS[name] = ob

def party(bm):
    n = 6
    for k in range(n):
        z0, z1 = TOP - 0.02 + k * 0.06, TOP - 0.02 + (k + 1) * 0.06
        r0, r1 = 0.16 * (1 - k / n), 0.16 * (1 - (k + 1) / n) + (0.0 if k == n - 1 else 0.0)
        cone(bm, r0, max(r1, 0.0001) if k < n - 1 else 0.0, z0, z1, k % 2)
    ell(bm, 0.045, 0.045, 0.045, (0, 0, TOP + 0.38), 2, 2.0, 8, 12)
hat("hat_party", [O, Y, C], party)

def cap(bm):
    ell(bm, 0.30, 0.27, 0.17, (0, 0.01, TOP - 0.12), 0, 2.2, 12, 28, zmin=0.0)
    disc(bm, 0.2, TOP - 0.12, 1, sy=1.0, off=(0, -0.3), thick=0.025)
    ell(bm, 0.03, 0.03, 0.02, (0, 0.01, TOP + 0.05), 2, 2.0, 6, 10)
hat("hat_cap", [T, T, Y], cap)

def crown(bm):
    cone(bm, 0.2, 0.21, TOP - 0.03, TOP + 0.1, 0, 28)
    for k in range(6):
        a = 2 * math.pi * k / 6
        cone(bm, 0.045, 0.0, TOP + 0.1, TOP + 0.2, 0, 10, off=(0.19 * math.cos(a), 0.19 * math.sin(a)))
        ell(bm, 0.022, 0.022, 0.022, (0.215 * math.cos(a + 0.52), 0.215 * math.sin(a + 0.52), TOP + 0.04), 1, 2.0, 6, 10)
hat("hat_crown", [Y, BL], crown)

def cowboy(bm):
    disc(bm, 0.46, TOP - 0.06, 0, sy=0.85, thick=0.025)
    cone(bm, 0.22, 0.19, TOP - 0.05, TOP + 0.2, 0, 28)
    ell(bm, 0.19, 0.19, 0.06, (0, 0, TOP + 0.2), 0, 2.4, 8, 28, zmin=0.0)
    cone(bm, 0.225, 0.222, TOP - 0.03, TOP + 0.03, 1, 28)
hat("hat_cowboy", [W, O], cowboy)

def viking(bm):
    ell(bm, 0.31, 0.28, 0.2, (0, 0, TOP - 0.1), 0, 2.3, 12, 28, zmin=0.0)
    torus(bm, 0.3, 0.025, TOP - 0.1, 2, sy=0.9)
    for s in (-1, 1):
        pts = [(s * (0.26 + 0.12 * t), 0.0, TOP - 0.02 + 0.28 * t ** 1.6) for t in [k / 6 for k in range(7)]]
        for k in range(6):
            r0, r1 = 0.07 * (1 - k / 6) + 0.01, 0.07 * (1 - (k + 1) / 6) + 0.01
            a, b = Vector(pts[k]), Vector(pts[k + 1])
            # short cone segment along a->b
            d = (b - a); q = d.to_track_quat("Z", "Y")
            seg = bmesh.ops.create_cone(bm, cap_ends=True, segments=12, radius1=r0, radius2=r1 if k < 5 else 0.0, depth=d.length)
            for v in seg["verts"]: v.co = q @ v.co + (a + b) / 2
            for f in {f for v in seg["verts"] for f in v.link_faces}: f.material_index = 1
hat("hat_viking", [NL, C, Y], viking)

def chef(bm):
    cone(bm, 0.22, 0.24, TOP - 0.06, TOP + 0.16, 0, 28)
    for k in range(7):
        a = 2 * math.pi * k / 7
        ell(bm, 0.12, 0.12, 0.1, (0.15 * math.cos(a), 0.15 * math.sin(a), TOP + 0.22), 0, 2.0, 8, 14)
    ell(bm, 0.14, 0.14, 0.12, (0, 0, TOP + 0.27), 0, 2.0, 8, 14)
hat("hat_chef", [C], chef)

def beanie(bm):
    ell(bm, 0.30, 0.27, 0.22, (0, 0, TOP - 0.12), 0, 2.2, 12, 28, zmin=0.0)
    torus(bm, 0.29, 0.045, TOP - 0.1, 1, sy=0.9)
    ell(bm, 0.07, 0.07, 0.07, (0, 0, TOP + 0.14), 2, 2.0, 8, 12)
hat("hat_beanie", [T, "#1690B5", Y], beanie)

def propeller(bm):
    ell(bm, 0.30, 0.27, 0.16, (0, 0, TOP - 0.11), 0, 2.2, 12, 28, zmin=0.0)
    cone(bm, 0.012, 0.012, TOP + 0.04, TOP + 0.12, 2, 8)
    for s in (-1, 1):
        bm2 = bmesh.ops.create_cube(bm, size=1.0)
        for v in bm2["verts"]: v.co = Vector((v.co.x * 0.22 + s * 0.12, v.co.y * 0.05, v.co.z * 0.012 + TOP + 0.125))
        for f in {f for v in bm2["verts"] for f in v.link_faces}: f.material_index = 1
    ell(bm, 0.025, 0.025, 0.02, (0, 0, TOP + 0.135), 2, 2.0, 6, 10)
hat("hat_propeller", [Y, O, T], propeller)

def tophat(bm):
    disc(bm, 0.32, TOP - 0.05, 0, thick=0.025)
    cone(bm, 0.19, 0.2, TOP - 0.04, TOP + 0.32, 0, 28)
    cone(bm, 0.195, 0.196, TOP - 0.02, TOP + 0.05, 1, 28)
hat("hat_tophat", [N, O], tophat)

# ---- export hats (origin at the neck pivot)
for name, ob in HATS.items():
    for o in bpy.context.selected_objects: o.select_set(False)
    ob.select_set(True); bpy.context.view_layer.objects.active = ob
    loc = ob.location.copy(); ob.location = (0, 0, 0)
    bpy.ops.export_scene.fbx(filepath=f"{OUT}/{name}.fbx", use_selection=True, apply_scale_options="FBX_SCALE_ALL",
                             axis_forward="-Z", axis_up="Y", bake_space_transform=True, mesh_smooth_type="FACE")
    ob.location = loc
    ob.hide_render = True
print("hats:", ", ".join(HATS))

# ---- skin portraits: (name, hat, shorts, boots)
SKINS = [("Classic", None, T, N), ("Party", "hat_party", Y, N), ("Sporty", "hat_cap", T, N), ("Cozy", "hat_beanie", O, NL),
         ("Chef", "hat_chef", C, N), ("Cowboy", "hat_cowboy", W, WD),
         ("Royal", "hat_crown", Y, YD), ("Viking", "hat_viking", NL, WD), ("Whirly", "hat_propeller", T, O), ("Fancy", "hat_tophat", N, N),
         ("Golden Party", "hat_party", YD, YD), ("Sunset Cap", "hat_cap", O, BL), ("Snow Beanie", "hat_beanie", C, T), ("Rodeo", "hat_cowboy", O, N),
         ("Ice King", "hat_crown", "#BFEAFF", T), ("Night Chef", "hat_chef", N, N), ("Sky Whirly", "hat_propeller", "#BFEAFF", Y), ("Gentle Thud", "hat_tophat", C, NL)]
open(f"{OUT}/skins.txt", "w").write("\n".join(f"{i};{n};{h or ''};{s};{b}" for i, (n, h, s, b) in enumerate(SKINS)) + "\n")
if RENDER:
    exec(open("/home/claude/thud/render_skin_rig.py").read())
