"""Thudland 1.0 animals (bull, goat, ostrich) as segmented vinyl toys in the hero's style:
superellipsoid body parts, cream ball joints at every pivot, geometry eyes, palette tints plus
the bible's desaturated naturals. Every part is a separate mesh parented at its joint pivot, so Unity
can animate it (walk, charge, kick) and turn it into a ragdoll on impact, like Thud.
Facing -Y, Z up, metres. Exports <out>/<animal>.fbx/.glb + animals.blend + animals_report.txt.
Usage: python3 build_animals.py -- <outdir>"""
import bpy, bmesh, math, os, sys
from mathutils import Vector

OUT = sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else "/home/claude/thud/out/animals"
os.makedirs(OUT, exist_ok=True)

def srgb2lin(c): return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4
def hexlin(h): h = h.lstrip('#'); return (*[srgb2lin(int(h[i:i+2], 16) / 255) for i in (0, 2, 4)], 1.0)
def spow(x, p): return math.copysign(abs(x) ** p, x)

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene

MATS = {}
def vinyl(hexcol, rough=0.42, coat=0.2):
    key = (hexcol, rough, coat)
    if key in MATS: return MATS[key]
    mt = bpy.data.materials.new(f"A_{hexcol.lstrip('#')}_{int(rough*100)}"); mt.use_nodes = True
    b = mt.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = hexlin(hexcol); b.inputs["Roughness"].default_value = rough
    for k, v in (("Coat Weight", coat), ("Coat Roughness", 0.25), ("Subsurface Weight", 0.04)):
        if k in b.inputs: b.inputs[k].default_value = v
    if "Subsurface Radius" in b.inputs: b.inputs["Subsurface Radius"].default_value = (0.06, 0.03, 0.02)
    if "Subsurface Scale" in b.inputs: b.inputs["Subsurface Scale"].default_value = 0.02
    MATS[key] = mt
    return mt

CREAM, NAVY, YELLOW, EYEW = "#FFF4E2", "#1B2A4A", "#FFD23F", "#FFFBF5"

# ---------------------------------------------------------------- geometry
def ell(bm, a, b, c, off=(0, 0, 0), n1=2.4, n2=2.4, rings=16, segs=24, m=0):
    """superellipsoid (n=2 sphere, larger = boxier)."""
    e1, e2 = 2.0 / n1, 2.0 / n2; ox, oy, oz = off
    bot = bm.verts.new((ox, oy, oz - c)); top = bm.verts.new((ox, oy, oz + c)); grid = []
    for i in range(1, rings):
        th = -math.pi / 2 + math.pi * i / rings; row = []
        for j in range(segs):
            ph = -math.pi + 2 * math.pi * j / segs
            row.append(bm.verts.new((ox + a * spow(math.cos(th), e1) * spow(math.cos(ph), e2),
                                     oy + b * spow(math.cos(th), e1) * spow(math.sin(ph), e2),
                                     oz + c * spow(math.sin(th), e1))))
        grid.append(row)
    fs = []
    for j in range(segs):
        j2 = (j + 1) % segs
        fs.append(bm.faces.new((bot, grid[0][j2], grid[0][j]))); fs.append(bm.faces.new((top, grid[-1][j], grid[-1][j2])))
        for i in range(len(grid) - 1):
            fs.append(bm.faces.new((grid[i][j], grid[i][j2], grid[i + 1][j2], grid[i + 1][j])))
    for f in fs: f.material_index = m

def ball(bm, r, off=(0, 0, 0), m=0, rings=10, segs=16): ell(bm, r, r, r, off, 2.0, 2.0, rings, segs, m)

def tube(bm, pts, r0, r1=None, segs=14, m=0, cap=True):
    """tapered round tube through 3D points (horns, necks, tails, legs)."""
    r1 = r0 if r1 is None else r1
    P = [Vector(p) for p in pts]; n = len(P); rings = []
    for k, p in enumerate(P):
        t = (P[min(k + 1, n - 1)] - P[max(k - 1, 0)]).normalized()
        up = Vector((0, 0, 1)) if abs(t.z) < 0.9 else Vector((1, 0, 0))
        u = t.cross(up).normalized(); v = t.cross(u).normalized()
        r = r0 + (r1 - r0) * k / (n - 1)
        rings.append([bm.verts.new(p + r * (math.cos(2 * math.pi * j / segs) * u + math.sin(2 * math.pi * j / segs) * v)) for j in range(segs)])
    fs = []
    for k in range(n - 1):
        for j in range(segs):
            j2 = (j + 1) % segs
            fs.append(bm.faces.new((rings[k][j], rings[k][j2], rings[k + 1][j2], rings[k + 1][j])))
    if cap:
        for ring, p, flip in ((rings[0], P[0], True), (rings[-1], P[-1], False)):
            c = bm.verts.new(p)
            for j in range(segs):
                j2 = (j + 1) % segs
                fs.append(bm.faces.new((c, ring[j2], ring[j]) if flip else (c, ring[j], ring[j2])))
    for f in fs: f.material_index = m

def eye(bm, off, r, look=(0, -1, 0), mw=0, mp=1):
    """cartoon eye: cream ball + navy pupil + cream glint, pushed along `look`."""
    o = Vector(off); L = Vector(look).normalized()
    ball(bm, r, o, mw, 12, 18)
    ball(bm, r * 0.55, o + L * (r * 0.62), mp, 10, 14)
    ball(bm, r * 0.16, o + L * (r * 1.02) + Vector((r * 0.18, 0, r * 0.22)), mw, 6, 8)

PARTS = {}
def part(name, build, mats, pivot, parent=None):
    me = bpy.data.meshes.new(name); bm = bmesh.new(); build(bm); bm.normal_update()
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    bm.to_mesh(me); bm.free()
    for mt in mats: me.materials.append(mt)
    for p in me.polygons: p.use_smooth = True
    ob = bpy.data.objects.new(name, me); scene.collection.objects.link(ob)
    PARTS[name] = (ob, Vector(pivot))
    if parent:
        ob.parent = parent; ob.location = Vector(pivot) - PARTS[parent.name][1]
    else:
        ob.location = pivot
    uv = me.uv_layers.new(name="UV")
    for poly in me.polygons:
        for li in poly.loop_indices:
            v = me.vertices[me.loops[li].vertex_index].co
            uv.data[li].uv = (math.atan2(v.y, v.x) / (2 * math.pi) + 0.5, v.z * 0.5 + 0.5)
    return ob

def leg(prefix, side, hip, knee_z, foot, body, r_up, r_lo, col, joint, hoof, hoof_shape=(1, 1.25, 0.6)):
    """two-segment leg: upper (pivot at hip, ends at the knee) and lower (pivot at knee, ends in a hoof/foot)."""
    hx, hy, hz = hip
    up = part(f"{prefix}Upper.{side}", lambda bm: (ball(bm, r_up * 1.15, (0, 0, 0), 1),
              tube(bm, [(0, 0, -0.02), (0, 0, (knee_z - hz) * 0.55), (0, 0, knee_z - hz)], r_up, r_up * 0.85, m=0)),
              [col, joint], hip, body)
    fx, fy = foot
    lo = part(f"{prefix}Lower.{side}", lambda bm: (ball(bm, r_lo * 1.2, (0, 0, 0), 1),
              tube(bm, [(0, 0, -0.02), (fx * 0.5, fy * 0.5, -knee_z * 0.5), (fx, fy, -knee_z + r_lo * 1.6)], r_lo, r_lo * 0.85, m=0),
              ell(bm, r_lo * 1.25 * hoof_shape[0], r_lo * 1.25 * hoof_shape[1], r_lo * 1.25 * hoof_shape[2], (fx, fy - r_lo * 0.3, -knee_z + r_lo * 0.75), 2.6, 2.6, 10, 16, 2)),
              [col, joint, hoof], (hx, hy, knee_z), up)
    return up, lo

def root(name, body):
    rig = bpy.data.objects.new(name, None); scene.collection.objects.link(rig); body.parent = rig
    return rig

# ================================================================ BULL (shoulder ~1.0 m, length ~1.7 m)
def build_bull():
    BODY, BODYDK, MUZ, HORN = vinyl("#8A5E40", 0.5), vinyl("#6E4A33", 0.5), vinyl("#F2C9A8", 0.45), vinyl(CREAM, 0.4)
    J, N, Y, EW = vinyl(CREAM, 0.42), vinyl(NAVY, 0.5, 0.1), vinyl(YELLOW, 0.35, 0.3), vinyl(EYEW, 0.3, 0.3)
    body = part("Bull_Body", lambda bm: (
        ell(bm, 0.36, 0.62, 0.34, (0, 0.04, 0), 2.6, 2.4, 18, 28, 0),           # barrel
        ell(bm, 0.38, 0.3, 0.38, (0, -0.38, 0.08), 2.4, 2.4, 16, 24, 0),        # shoulder hump
        ell(bm, 0.26, 0.2, 0.16, (0, -0.32, -0.26), 2.2, 2.2, 10, 18, 1),       # chest tuft (darker)
        ball(bm, 0.12, (0, -0.66, 0.12), 2)),                                    # neck joint
        [BODY, BODYDK, J], (0, 0, 0.86))
    head = part("Bull_Head", lambda bm: (
        ell(bm, 0.25, 0.24, 0.25, (0, -0.16, 0.02), 2.5, 2.4, 16, 24, 0),        # skull
        ell(bm, 0.22, 0.15, 0.16, (0, -0.38, -0.1), 2.6, 2.6, 12, 20, 1),       # muzzle
        ball(bm, 0.035, (-0.08, -0.52, -0.08), 2), ball(bm, 0.035, (0.08, -0.52, -0.08), 2),   # nostrils
        tube(bm, [(0, -0.5, -0.18), (0.05, -0.53, -0.21), (0, -0.55, -0.25), (-0.05, -0.53, -0.21), (0, -0.5, -0.18)], 0.016, m=3, cap=False),  # nose ring
        tube(bm, [(0.18, -0.1, 0.16), (0.32, -0.1, 0.2), (0.42, -0.16, 0.32), (0.44, -0.24, 0.42)], 0.07, 0.018, m=4),   # horns
        tube(bm, [(-0.18, -0.1, 0.16), (-0.32, -0.1, 0.2), (-0.42, -0.16, 0.32), (-0.44, -0.24, 0.42)], 0.07, 0.018, m=4),
        ell(bm, 0.12, 0.05, 0.07, (0.3, -0.04, 0.06), 2.2, 2.2, 8, 14, 0), ell(bm, 0.12, 0.05, 0.07, (-0.3, -0.04, 0.06), 2.2, 2.2, 8, 14, 0),  # ears
        ell(bm, 0.1, 0.08, 0.05, (0, -0.24, 0.24), 2.4, 2.4, 8, 14, 5),         # brow tuft
        eye(bm, (0.13, -0.34, 0.1), 0.065, (0.35, -1, 0.1), 6, 2), eye(bm, (-0.13, -0.34, 0.1), 0.065, (-0.35, -1, 0.1), 6, 2),
        tube(bm, [(0.05, -0.4, 0.15), (0.13, -0.39, 0.18), (0.21, -0.34, 0.2)], 0.024, 0.018, m=2),     # determined brows
        tube(bm, [(-0.05, -0.4, 0.15), (-0.13, -0.39, 0.18), (-0.21, -0.34, 0.2)], 0.024, 0.018, m=2)),
        [BODY, MUZ, N, Y, HORN, BODYDK, EW], (0, -0.66, 0.98), body)
    tail = part("Bull_Tail", lambda bm: (ball(bm, 0.05, (0, 0, 0), 1),
                tube(bm, [(0, 0, 0), (0, 0.1, -0.12), (0, 0.13, -0.3), (0, 0.12, -0.42)], 0.03, 0.022, m=0),
                ell(bm, 0.06, 0.06, 0.09, (0, 0.12, -0.48), 2.2, 2.2, 8, 12, 2)),
                [BODY, J, BODYDK], (0, 0.64, 1.0), body)
    for side, sx in (("L", 1), ("R", -1)):
        for end, sy in (("F", -1), ("B", 1)):
            leg(f"Bull_{end}Leg", side, (sx * 0.22, sy * 0.4 - 0.04, 0.62), 0.32, (0, 0), body, 0.1, 0.085, BODY, J, N)
    return root("Bull", body)

# ================================================================ GOAT (shoulder ~0.65 m)
def build_goat():
    BODY, BODYDK, MUZ, HORN = vinyl(CREAM, 0.5), vinyl("#EADFC9", 0.5), vinyl("#F2C9A8", 0.45), vinyl("#A7B0BC", 0.5)
    J, N, EW, Y = vinyl("#EADFC9", 0.42), vinyl(NAVY, 0.5, 0.1), vinyl(EYEW, 0.3, 0.3), vinyl(YELLOW, 0.35, 0.3)
    body = part("Goat_Body", lambda bm: (
        ell(bm, 0.2, 0.36, 0.2, (0, 0.02, 0), 2.4, 2.4, 16, 24, 0),
        ell(bm, 0.12, 0.14, 0.12, (0, 0.28, 0.12), 2.2, 2.2, 8, 14, 1),          # rump fluff
        ball(bm, 0.075, (0, -0.36, 0.1), 2)),
        [BODY, BODYDK, J], (0, 0, 0.58))
    head = part("Goat_Head", lambda bm: (
        tube(bm, [(0, 0, 0), (0, -0.05, 0.1), (0, -0.07, 0.18)], 0.075, 0.07, m=0),      # neck
        ell(bm, 0.13, 0.16, 0.13, (0, -0.14, 0.26), 2.4, 2.4, 14, 22, 0),               # head
        ell(bm, 0.1, 0.11, 0.085, (0, -0.3, 0.2), 2.4, 2.4, 10, 18, 1),                 # muzzle
        ball(bm, 0.02, (-0.04, -0.4, 0.22), 2), ball(bm, 0.02, (0.04, -0.4, 0.22), 2),
        tube(bm, [(0, -0.3, 0.12), (0, -0.33, 0.04), (0, -0.33, -0.04)], 0.035, 0.008, m=5),   # beard
        tube(bm, [(0.06, -0.12, 0.36), (0.09, -0.06, 0.46), (0.11, 0.04, 0.5), (0.12, 0.12, 0.46)], 0.035, 0.012, m=3),  # horns
        tube(bm, [(-0.06, -0.12, 0.36), (-0.09, -0.06, 0.46), (-0.11, 0.04, 0.5), (-0.12, 0.12, 0.46)], 0.035, 0.012, m=3),
        ell(bm, 0.11, 0.035, 0.045, (0.17, -0.1, 0.3), 2.2, 2.2, 8, 12, 0), ell(bm, 0.11, 0.035, 0.045, (-0.17, -0.1, 0.3), 2.2, 2.2, 8, 12, 0),
        tube(bm, [(0, -0.03, 0.12), (0, -0.06, 0.06)], 0.012, m=6), ball(bm, 0.035, (0, -0.07, 0.04), 6),        # bell
        eye(bm, (0.075, -0.24, 0.3), 0.045, (0.4, -1, 0.1), 4, 2), eye(bm, (-0.075, -0.24, 0.3), 0.045, (-0.4, -1, 0.1), 4, 2)),
        [BODY, MUZ, N, HORN, EW, BODYDK, Y], (0, -0.36, 0.68), body)
    tail = part("Goat_Tail", lambda bm: (ball(bm, 0.03, (0, 0, 0), 1), ell(bm, 0.04, 0.05, 0.08, (0, 0.03, 0.05), 2.2, 2.2, 8, 12, 0)),
                [BODY, J], (0, 0.38, 0.72), body)
    for side, sx in (("L", 1), ("R", -1)):
        for end, sy in (("F", -1), ("B", 1)):
            leg(f"Goat_{end}Leg", side, (sx * 0.12, sy * 0.24, 0.44), 0.22, (0, 0), body, 0.055, 0.045, BODY, J, vinyl("#3A4E73", 0.5, 0.1), (1, 1.1, 0.7))
    return root("Goat", body)

# ================================================================ OSTRICH (head ~1.9 m)
def build_ostrich():
    FEA, FEADK, SKIN, BEAK = vinyl(NAVY, 0.6, 0.1), vinyl("#3A4E73", 0.6, 0.1), vinyl("#FFC2A6", 0.45), vinyl(YELLOW, 0.35, 0.3)
    J, EW, WHITE, N = vinyl("#FFF4E2", 0.42), vinyl(EYEW, 0.3, 0.3), vinyl(CREAM, 0.6), vinyl(NAVY, 0.5, 0.1)
    body = part("Ostrich_Body", lambda bm: (
        ell(bm, 0.3, 0.4, 0.28, (0, 0.04, 0), 2.2, 2.2, 18, 26, 0),               # feather ball
        ell(bm, 0.12, 0.26, 0.2, (0.27, 0.06, 0.04), 2.2, 2.2, 10, 16, 1),         # wings
        ell(bm, 0.12, 0.26, 0.2, (-0.27, 0.06, 0.04), 2.2, 2.2, 10, 16, 1),
        ell(bm, 0.2, 0.14, 0.2, (0, 0.42, 0.14), 2.0, 2.0, 12, 18, 2),             # white tail plume
        ball(bm, 0.07, (0, -0.32, 0.18), 3)),
        [FEA, FEADK, WHITE, J], (0, 0, 1.06))
    neck = part("Ostrich_Neck", lambda bm: (tube(bm, [(0, 0, 0), (0, -0.06, 0.2), (0, -0.04, 0.4), (0, 0.0, 0.54)], 0.07, 0.05, m=0),
                ell(bm, 0.12, 0.1, 0.1, (0, -0.02, 0.02), 2.2, 2.2, 10, 16, 1)),           # feather collar
                [SKIN, WHITE], (0, -0.32, 1.24), body)
    head = part("Ostrich_Head", lambda bm: (
        ball(bm, 0.055, (0, 0, 0), 4),
        ell(bm, 0.1, 0.11, 0.09, (0, -0.04, 0.08), 2.3, 2.3, 14, 20, 0),
        ell(bm, 0.055, 0.09, 0.03, (0, -0.17, 0.05), 2.6, 2.6, 8, 14, 1),           # flat beak
        tube(bm, [(0, -0.04, 0.16), (0.01, -0.02, 0.21)], 0.016, 0.006, m=0), tube(bm, [(0, -0.02, 0.16), (-0.02, 0.0, 0.2)], 0.014, 0.005, m=0),  # tufts
        eye(bm, (0.065, -0.06, 0.1), 0.05, (0.6, -1, 0.15), 2, 3), eye(bm, (-0.065, -0.06, 0.1), 0.05, (-0.6, -1, 0.15), 2, 3)),
        [SKIN, BEAK, EW, N, J], (0, -0.32, 1.78), neck)
    for side, sx in (("L", 1), ("R", -1)):
        up = part(f"Ostrich_LegUpper.{side}", lambda bm: (ball(bm, 0.08, (0, 0, 0), 1),
                  ell(bm, 0.1, 0.12, 0.18, (0, 0.03, -0.16), 2.2, 2.2, 12, 18, 0)),               # fluffy thigh
                  [SKIN, J], (sx * 0.14, 0.02, 0.9), body)
        lo = part(f"Ostrich_LegLower.{side}", lambda bm: (ball(bm, 0.055, (0, 0, 0), 1),
                  tube(bm, [(0, 0, -0.02), (0, 0.04, -0.28), (0, 0.0, -0.52)], 0.04, 0.032, m=0),
                  ball(bm, 0.045, (0, 0.0, -0.53), 1),
                  ell(bm, 0.06, 0.14, 0.035, (0, -0.07, -0.56), 2.4, 2.4, 8, 14, 2),         # two-toe foot
                  ell(bm, 0.035, 0.07, 0.03, (0.06, -0.08, -0.565), 2.4, 2.4, 6, 10, 2)),
                  [SKIN, J, BEAK], (sx * 0.14, 0.04, 0.6), up)
    return root("Ostrich", body)

# ---------------------------------------------------------------- build, report, export
report = []
rigs = {"bull": build_bull(), "goat": build_goat(), "ostrich": build_ostrich()}
for i, (name, rig) in enumerate(rigs.items()):
    obs = [rig] + list(rig.children_recursive)
    tris = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in obs if o.type == "MESH")
    bpy.context.view_layer.update()
    pts = [o.matrix_world @ Vector(c) for o in obs if o.type == "MESH" for c in o.bound_box]
    mn = Vector([min(p[k] for p in pts) for k in range(3)]); mx = Vector([max(p[k] for p in pts) for k in range(3)])
    report.append(f"{name}: {len(obs) - 1} parts, {tris} tris, {mx.x - mn.x:.2f} x {mx.y - mn.y:.2f} x {mx.z - mn.z:.2f} m, feet at z={mn.z:.3f}")
    bpy.ops.object.select_all(action="DESELECT")
    for o in obs: o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=f"{OUT}/{name}.fbx", use_selection=True, apply_scale_options="FBX_SCALE_ALL",
                             axis_forward="-Z", axis_up="Y", bake_space_transform=True, mesh_smooth_type="FACE")
    bpy.ops.export_scene.gltf(filepath=f"{OUT}/{name}.glb", use_selection=True, export_format="GLB")
for i, rig in enumerate(rigs.values()):
    rig.location.x = (i - 1) * 2.0
bpy.ops.wm.save_as_mainfile(filepath=f"{OUT}/animals.blend")
open(f"{OUT}/animals_report.txt", "w").write("\n".join(report) + "\n")
print("\n".join(report))
