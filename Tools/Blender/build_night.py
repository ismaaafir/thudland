"""Thudland Night Forest: the Grumpstump (our own grumpy walking tree stump), the campfire and the firewood log.
Uses the helpers of build_animals.py (superellipsoids, tubes, parts at their pivots) and the shared material set.
Facing -Y, Z up, metres. Usage: python3 build_night.py -- <outdir>  -> grumpstump.fbx, campfire.fbx, log.fbx"""
import os, sys, math
here = os.path.dirname(os.path.abspath(__file__))
src = open(os.path.join(here, "build_animals.py")).read().split("# ================================================================ BULL")[0]
exec(compile(src.replace("os.path.abspath(__file__)", repr(os.path.join(here, "x.py"))), "helpers", "exec"))
import random
random.seed(4)
def tube(bm, pts, r0, r1=None, segs=14, m=0, cap=True):
    """like the helper, but the ring never twists where the tube bends past the vertical"""
    r1 = r0 if r1 is None else r1; P = [Vector(p) for p in pts]; n = len(P); rings = []; u = None
    for k, p in enumerate(P):
        d = (P[min(k + 1, n - 1)] - P[max(k - 1, 0)]).normalized()
        if u is None: u = d.cross(Vector((0, 0, 1)) if abs(d.z) < 0.9 else Vector((1, 0, 0)))
        u = (u - d * u.dot(d)).normalized(); v = d.cross(u).normalized(); r = r0 + (r1 - r0) * k / (n - 1)
        rings.append([bm.verts.new(p + r * (math.cos(2 * math.pi * j / segs) * u + math.sin(2 * math.pi * j / segs) * v)) for j in range(segs)])
    fs = [bm.faces.new((a[j], a[(j + 1) % segs], b[(j + 1) % segs], b[j])) for a, b in zip(rings, rings[1:]) for j in range(segs)]
    if cap:
        for ring, p, flip in ((rings[0], P[0], True), (rings[-1], P[-1], False)):
            c = bm.verts.new(p)
            for j in range(segs): j2 = (j + 1) % segs; fs.append(bm.faces.new((c, ring[j2], ring[j]) if flip else (c, ring[j], ring[j2])))
    for f in fs: f.material_index = m
_ell = ell
def ell(bm, a, b, c, off=(0, 0, 0), n1=2.4, n2=2.4, rings=16, segs=24, m=0): _ell(bm, a, b, c, off, n1, n2, max(5, round(rings * 0.72)), max(8, round(segs * 0.72)), m)      # phones: up to five on screen
HEX = {"wood": "#B9835A", "wooddk": "#8A5E40", "creamdk": "#EADFC9", "cream": "#FFF4E2", "navy": "#1B2A4A", "leaf": "#5E9E57", "grass": "#8DBF6A",
       "blush": "#FF5F2E", "stone": "#A7B0BC", "stonedk": "#6F7A8A", "glow": "#FFE25A", "flamea": "#FF5F2E", "flameb": "#FF9A3D", "flamec": "#FFE08A", "bark": "#80553B", "barkdk": "#54392B"}
KM = {}
def K(n):
    if n in KM: return KM[n]
    m = bpy.data.materials.new("K_" + n); m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = hexlin(HEX[n]); b.inputs["Roughness"].default_value = 0.65
    if n in ("glow", "flamea", "flameb", "flamec"): b.inputs["Emission Color"].default_value = hexlin(HEX[n]); b.inputs["Emission Strength"].default_value = 1.2
    KM[n] = m; return m

def trunk(bm, h, prof, m=0, top=1, segs=40, flare=0.17, ridge=0.05, jag=0.0, seed=0.0):
    """ridged bark tube: prof = [(t, radius)], roots flare at the foot, pale cut face on top"""
    def rad(t):
        for (a, ra), (b, rb) in zip(prof, prof[1:]):
            if t <= b: k = (t - a) / (b - a); k = k * k * (3 - 2 * k); return ra + (rb - ra) * k
        return prof[-1][1]
    zs = [0, 0.02, 0.05, 0.1, 0.17, 0.27, 0.4, 0.55, 0.7, 0.84, 0.95, 1.0]; rows = []
    for t in zs:
        row = []
        for j in range(segs):
            ph = 2 * math.pi * j / segs; c = max(0.0, math.cos(2.5 * ph + 0.3)) if False else max(0.0, math.cos(5 * ph * 0.5 * 2 + seed))
            r = rad(t) * (1 + ridge * (0.6 * math.cos(10 * ph + 2 * math.sin(3 * t + seed)) + 0.4 * math.cos(6 * ph + 1.3)))
            r += flare * c ** 2.2 * math.exp(-t / 0.10)
            z = h * t + (jag * (0.5 + 0.5 * math.cos(3 * ph + 1.1)) * max(0, t - 0.9) * 10 if jag else 0)
            row.append(bm.verts.new((r * math.sin(ph), -r * math.cos(ph), z)))
        rows.append(row)
    fs = []
    for a, b in zip(rows, rows[1:]):
        for j in range(segs): k = (j + 1) % segs; fs.append(bm.faces.new((a[j], a[k], b[k], b[j])))
    for f in fs: f.material_index = m
    c = bm.verts.new((0, 0, 0))
    for j in range(segs): f = bm.faces.new((c, rows[0][(j + 1) % segs], rows[0][j])); f.material_index = m
    # rim in, then the cut face with two growth rings
    prev = rows[-1]
    for s, dz, mi in ((0.86, 0.0, m), (0.82, -0.02, top), (0.6, -0.02, top), (0.54, -0.02, top + 1), (0.34, -0.02, top), (0.28, -0.02, top + 1)):
        row = [bm.verts.new((v.co.x * s / prevs, v.co.y * s / prevs, h + dz + (v.co.z - h) * 0.6)) for v in prev] if False else None
        row = []
        for v in rows[-1]: row.append(bm.verts.new((v.co.x * s, v.co.y * s, v.co.z * 0.5 + h * 0.5 + dz if jag else h + dz)))
        for j in range(segs): k = (j + 1) % segs; f = bm.faces.new((prev[j], prev[k], row[k], row[j])); f.material_index = mi
        prev = row
    c = bm.verts.new((0, 0, h - 0.02))
    for j in range(segs): f = bm.faces.new((c, prev[j], prev[(j + 1) % segs])); f.material_index = top + 1

def spike(bm, base, tip, r, m):
    """chunky splinter with a rounded end"""
    b, t = Vector(base), Vector(tip); tube(bm, [b, b.lerp(t, 0.5) + Vector((0.015, 0, 0)), t], r, r * 0.42, segs=10, m=m); ball(bm, r * 0.43, tuple(t), m, 6, 10)

def leafy(bm, at, d, size, m):
    o = Vector(at); d = Vector(d).normalized(); s = d.cross(Vector((0, 0, 1))).normalized()
    pts = [(0, 0), (0.35, 0.34), (0.7, 0.3), (1.0, 0.0)]; up = Vector((0, 0, 1))
    mid = [bm.verts.new(o + d * size * a + up * size * (0.5 * a - 0.35 * a * a) ) for a, _ in pts]
    for sg in (1, -1):
        side = [bm.verts.new(o + d * size * a + s * sg * size * w + up * size * (0.5 * a - 0.35 * a * a + 0.16 * w * 2)) for a, w in pts[1:3]]
        for tri in ((mid[0], side[0], mid[1]), (mid[1], side[0], side[1]), (mid[1], side[1], mid[2]), (mid[2], side[1], mid[3])):
            for o2 in (0, 1):
                vs = tri if o2 == 0 else tuple(bm.verts.new(v.co + up * 0.006) for v in reversed(tri))
                f = bm.faces.new(vs); f.material_index = m

def cap(bm, at, r, m, mw, stem=0.09):
    x, y, z = at
    tube(bm, [(x, y, z), (x, y, z + stem)], r * 0.36, r * 0.3, segs=10, m=mw)
    ell(bm, r, r, r * 0.62, (x, y, z + stem), 2.0, 2.0, 10, 18, m)
    for a, e in ((0.4, 0.7), (2.3, 0.55), (4.3, 0.75), (1.2, 1.25)): ell(bm, r * 0.17, r * 0.17, r * 0.17, (x + r * 0.9 * math.cos(a) * math.cos(e), y + r * 0.9 * math.sin(a) * math.cos(e), z + stem + r * 0.58 * math.sin(e)), 2, 2, 5, 8, mw)

# ================================================================ GRUMPSTUMP (1.05 m, arms to the ground)
def build_stump():
    BODY = [K("bark"), K("creamdk"), K("wood"), K("barkdk"), K("leaf"), K("blush"), K("cream"), K("grass")]
    def b(bm):
        trunk(bm, 0.98, [(0, 0.40), (0.3, 0.34), (0.65, 0.33), (1.0, 0.385)], 0, 1, 30, 0.17, 0.05, 0.07)
        # splintered back: the tree that used to be there
        for x, y, zt, r in ((-0.19, 0.22, 1.2, 0.125), (0.02, 0.25, 1.4, 0.15), (0.22, 0.17, 1.12, 0.115)): spike(bm, (x, y, 0.84), (x * 1.15, y * 1.12, zt), r, 0)
        # heavy brow: two knotted branches that meet low in the middle
        tube(bm, [(0.03, -0.37, 0.70), (0.17, -0.385, 0.775), (0.31, -0.29, 0.845), (0.37, -0.2, 0.86)], 0.062, 0.05, m=3)
        tube(bm, [(-0.03, -0.37, 0.70), (-0.17, -0.385, 0.765), (-0.30, -0.29, 0.80), (-0.36, -0.2, 0.80)], 0.062, 0.05, m=3)
        # broken-off twig for a nose
        tube(bm, [(0, -0.30, 0.565), (0.01, -0.42, 0.575), (0.03, -0.50, 0.60)], 0.055, 0.045, segs=10, m=0); ell(bm, 0.043, 0.012, 0.043, (0.032, -0.506, 0.602), 2, 2, 6, 10, 1)
        # moss and toadstools
        ell(bm, 0.19, 0.13, 0.05, (-0.2, -0.16, 0.985), 2.2, 2.2, 8, 16, 7); ell(bm, 0.1, 0.06, 0.13, (-0.33, -0.13, 0.9), 2.2, 2.2, 8, 12, 7)
        cap(bm, (-0.2, -0.13, 1.0), 0.105, 5, 6); cap(bm, (-0.30, 0.02, 0.97), 0.07, 5, 6, 0.07)
        # one hopeful sprout
        tube(bm, [(0.14, -0.1, 0.95), (0.15, -0.11, 1.08), (0.13, -0.12, 1.2)], 0.016, 0.011, segs=8, m=4); leafy(bm, (0.13, -0.12, 1.19), (0.9, -0.5, 0), 0.17, 4); leafy(bm, (0.13, -0.12, 1.17), (-0.8, -0.3, 0), 0.13, 7)
        # eye sockets
        ell(bm, 0.14, 0.05, 0.135, (0.165, -0.30, 0.665), 2.2, 2.2, 8, 18, 3); ell(bm, 0.125, 0.05, 0.12, (-0.16, -0.30, 0.655), 2.2, 2.2, 8, 18, 3)
    body = part("Stump_Body", b, BODY, (0, 0, 0))
    for side, sx, r, z in (("L", 1, 0.112, 0.655), ("R", -1, 0.096, 0.645)):
        part(f"Stump_Eye.{side}", lambda bm: (ell(bm, r, r * 0.62, r, (0, 0, 0), 2, 2, 12, 20, 0), ell(bm, r * 0.36, r * 0.24, r * 0.46, (-sx * r * 0.22, -r * 0.56, 0.0), 2, 2, 8, 12, 1)), [K("glow"), K("navy")], (sx * 0.162, -0.325, z), body)
    part("Stump_Mouth", lambda bm: (ell(bm, 0.175, 0.05, 0.075, (0, 0, 0), 2.6, 2.2, 10, 24, 0),
         ell(bm, 0.032, 0.022, 0.04, (-0.07, -0.045, 0.035), 4, 4, 6, 10, 1), ell(bm, 0.036, 0.022, 0.035, (0.06, -0.045, -0.04), 4, 4, 6, 10, 1)), [K("navy"), K("cream")], (0, -0.315, 0.37), body)
    for side, sx in (("L", 1), ("R", -1)):
        def arm(bm, s=sx):
            ball(bm, 0.1, (0, 0, 0), 1)
            tube(bm, [(0, 0, 0), (s * 0.13, 0, -0.08), (s * 0.2, -0.02, -0.25), (s * 0.19, -0.05, -0.42)], 0.078, 0.062, m=0)
            tube(bm, [(s * 0.17, 0, -0.16), (s * 0.27, 0.02, -0.13)], 0.03, 0.022, segs=8, m=0); leafy(bm, (s * 0.26, 0.02, -0.13), (s, 0.2, 0), 0.1, 2)
            ell(bm, 0.115, 0.1, 0.1, (s * 0.19, -0.06, -0.5), 2.4, 2.4, 10, 18, 0)
            for a, b2 in ((-0.07, -0.05), (0.0, -0.085), (0.07, -0.05)): tube(bm, [(s * 0.19 + a, -0.08 + b2 * 0.3, -0.54), (s * 0.19 + a * 1.35, -0.09 + b2, -0.63), (s * 0.19 + a * 1.2, -0.1 + b2 * 1.5, -0.69)], 0.042, 0.026, segs=9, m=0)
        part(f"Stump_Arm.{side}", arm, [K("bark"), K("barkdk"), K("leaf")], (sx * 0.35, -0.02, 0.58), body)
    return root("Grumpstump", body)

# ================================================================ CAMPFIRE (stones 1.5 m across; three flames that the game moves)
def flame(bm, h, r, m, twist, n=5):
    segs = 20; rows = []
    for i in range(11):
        t = i / 10; rr = r * (math.sin(math.pi * min(1, t * 0.9 + 0.16)) ** 1.1) * (1 - t) ** 0.35; row = []
        for j in range(segs):
            ph = 2 * math.pi * j / segs; k = rr * (1 + 0.22 * t * math.cos(3 * ph + twist + 2.5 * t))
            row.append(bm.verts.new((k * math.cos(ph) + 0.10 * h * t * t * math.cos(twist), k * math.sin(ph) + 0.10 * h * t * t * math.sin(twist), h * t)))
        rows.append(row)
    for a, b in zip(rows, rows[1:]):
        for j in range(segs): k = (j + 1) % segs; f = bm.faces.new((a[j], a[k], b[k], b[j])); f.material_index = m

def build_fire():
    def base(bm):
        for i in range(11):
            a = 2 * math.pi * i / 11 + random.uniform(-0.06, 0.06); s = random.uniform(0.9, 1.15)
            ell(bm, 0.19 * s, 0.155 * s, 0.14 * s, (0.72 * math.cos(a), 0.72 * math.sin(a), 0.08), 2.8, 2.6, 8, 12, i % 2)
        ell(bm, 0.6, 0.6, 0.07, (0, 0, 0.0), 2, 2, 6, 24, 2)
        for i in range(5):
            a = 2 * math.pi * i / 5 + 0.3; c, s = math.cos(a), math.sin(a)
            tube(bm, [(0.56 * c, 0.56 * s, 0.07), (0.28 * c, 0.28 * s, 0.24), (-0.03 * c, -0.03 * s, 0.44)], 0.088, 0.07, segs=12, m=3)
            ell(bm, 0.082, 0.082, 0.03, (0.575 * c, 0.575 * s, 0.065), 2, 2, 6, 12, 4)
    b = part("Fire_Base", base, [K("stone"), K("stonedk"), K("barkdk"), K("bark"), K("creamdk")], (0, 0, 0))
    part("Fire_FlameA", lambda bm: flame(bm, 1.35, 0.44, 0, 0.4), [K("flamea")], (0, 0, 0.12), b)
    part("Fire_FlameB", lambda bm: flame(bm, 1.02, 0.34, 0, 2.3), [K("flameb")], (0.03, -0.14, 0.12), b)
    part("Fire_FlameC", lambda bm: flame(bm, 0.68, 0.23, 0, 4.2), [K("flamec")], (0, -0.27, 0.12), b)
    return root("Campfire", b)

def build_log():
    def l(bm):
        tube(bm, [(-0.5, 0, 0.15), (-0.2, 0, 0.155), (0.15, 0, 0.15), (0.5, 0, 0.15)], 0.15, 0.14, segs=20, m=0, cap=False)
        for x, r in ((-0.5, 0.15), (0.5, 0.14)):
            ell(bm, 0.02, r * 0.99, r * 0.99, (x, 0, 0.15), 2, 2, 8, 20, 1); ell(bm, 0.026, r * 0.6, r * 0.6, (x, 0, 0.15), 2, 2, 8, 16, 2); ell(bm, 0.03, r * 0.3, r * 0.3, (x, 0, 0.15), 2, 2, 8, 12, 1)
        tube(bm, [(0.1, 0.06, 0.22), (0.17, 0.12, 0.34)], 0.05, 0.042, segs=10, m=0); ell(bm, 0.03, 0.035, 0.02, (0.174, 0.124, 0.345), 2, 2, 6, 10, 1)
        for a in range(6): an = a * 1.05 + 0.3; x = -0.3 + 0.13 * a; tube(bm, [(x - 0.14, 0.148 * math.cos(an), 0.15 + 0.148 * math.sin(an)), (x + 0.16, 0.146 * math.cos(an), 0.15 + 0.146 * math.sin(an))], 0.014, 0.01, segs=6, m=3)
        ell(bm, 0.14, 0.09, 0.03, (-0.22, -0.02, 0.29), 2.2, 2.2, 6, 14, 4)
    return root("Log", part("Log_Body", l, [K("bark"), K("creamdk"), K("wood"), K("barkdk"), K("grass")], (0, 0, 0)))

rigs = {"grumpstump": build_stump(), "campfire": build_fire(), "log": build_log()}
for name, rig in rigs.items():
    obs = [rig] + list(rig.children_recursive)
    tris = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in obs if o.type == "MESH")
    print(name, len(obs) - 1, "parts", tris, "tris")
    fbx_hier.export(rig, f"{OUT}/{name}.fbx")
if "--render" in sys.argv:
    rigs["campfire"].location.x = -1.9; rigs["log"].location = (1.5, -0.3, 0)
    bpy.ops.mesh.primitive_plane_add(size=30); g = bpy.context.active_object; gm = bpy.data.materials.new("g"); gm.use_nodes = True; gm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = hexlin("#4E6B55"); g.data.materials.append(gm)
    cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); scene.collection.objects.link(cam); scene.camera = cam
    cam.location = (0.9, -4.6, 1.9); d = Vector((-0.25, 0, 0.6)) - cam.location; cam.rotation_euler = d.to_track_quat("-Z", "Y").to_euler(); cam.data.lens = 42
    for loc, e, c in (((3, -4, 5), 260, (1, .95, .85)), ((-4, 2, 4), 200, (.6, .75, 1))):
        l = bpy.data.lights.new("l", "AREA"); l.energy = e; l.size = 3; l.color = c; lo = bpy.data.objects.new("l", l); lo.location = loc; lo.rotation_euler = (Vector((0, 0, .5)) - Vector(loc)).to_track_quat("-Z", "Y").to_euler(); scene.collection.objects.link(lo)
    w = bpy.data.worlds.new("w"); scene.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (.2, .25, .35, 1)
    scene.render.engine = "CYCLES"; scene.cycles.samples = 24; scene.cycles.device = "CPU"; scene.render.resolution_x = 1100; scene.render.resolution_y = 760; scene.render.filepath = f"{OUT}/night.png"; bpy.ops.render.render(write_still=True)
