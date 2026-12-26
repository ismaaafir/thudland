"""Thudland 1.0 disasters as stylised toy-world meshes (used in game and for the item-bar thumbnails):
tornado (twisted funnel with candy spiral bands), tsunami wave (curling foam-capped sheet), meteor (lumpy rock with
hot cracks), black hole (navy core with an orange/yellow disc and a soft halo). Materials are kitmat K_* names,
plus K_*_glass for the see-through funnel and halo, so Unity maps them to the shared set.
Usage: python3 build_disasters.py -- <outdir>"""
import bpy, bmesh, math, os, sys, random
from mathutils import Vector, Matrix, noise
sys.path.insert(0, "/home/claude/thud")
import kitmat

OUT = sys.argv[sys.argv.index("--") + 1]; os.makedirs(OUT, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
random.seed(4)

def glass(name, alpha):
    m = kitmat.mat(name)
    g = bpy.data.materials.get(f"K_{name}_glass") or m.copy()
    g.name = f"K_{name}_glass"
    b = g.node_tree.nodes["Principled BSDF"]; b.inputs["Alpha"].default_value = alpha
    return g

def obj(name, bm, mats, smooth=True):
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    for m in mats: me.materials.append(m)
    for p in me.polygons: p.use_smooth = smooth
    ob = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(ob)
    return ob

OBJS = []
# ---------------- tornado: twisted funnel, two-tone spiral bands
bm = bmesh.new()
H, R0, R1, rings, segs, twist = 7.0, 0.35, 2.3, 28, 32, 2.4 * math.pi
grid = []
for i in range(rings + 1):
    t = i / rings
    r = R0 + (R1 - R0) * t ** 1.6
    a0 = twist * t
    row = []
    for j in range(segs):
        a = a0 + 2 * math.pi * j / segs
        wob = 1 + 0.06 * math.sin(3 * a + 5 * t)
        row.append(bm.verts.new((r * wob * math.cos(a), r * wob * math.sin(a), H * t)))
    grid.append(row)
for i in range(rings):
    for j in range(segs):
        f = bm.faces.new((grid[i][j], grid[i][(j + 1) % segs], grid[i + 1][(j + 1) % segs], grid[i + 1][j]))
        f.material_index = 0 if ((j // 4) + i // 7) % 2 == 0 else 1
bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
# make it double-sided by adding a slightly smaller inner shell with flipped normals
inner = bmesh.ops.duplicate(bm, geom=bm.faces[:])
iv = [e for e in inner["geom"] if isinstance(e, bmesh.types.BMVert)]
for v in iv: v.co.x *= 0.97; v.co.y *= 0.97
bmesh.ops.reverse_faces(bm, faces=[e for e in inner["geom"] if isinstance(e, bmesh.types.BMFace)])
OBJS.append(obj("tornado", bm, [glass("cream", 0.55), glass("sky", 0.4)]))

# ---------------- tsunami wave: a breaking wave. The front is hollow, the lip hangs over it and is thrown forward unevenly
def wave_profile(n=34):
    pts = []
    for k in range(n + 1):
        t = k / n
        if t < 0.40:                                              # long back
            u = t / 0.40; pts.append((3.3 - 2.9 * u, 2.55 * u ** 1.7))
        elif t < 0.66:                                            # over the top and down the lip (forward is -Y)
            u = (t - 0.40) / 0.26; a = math.radians(60 + 165 * u); pts.append((-0.62 + 1.12 * math.cos(a) * (1 + 0.25 * u), 1.62 + 1.08 * math.sin(a)))
        else:                                                     # back under the lip, down the hollow front to the foot
            u = (t - 0.66) / 0.34; y0, z0 = -1.55, 0.86
            pts.append((y0 + 1.75 * math.sin(u * math.pi * 0.62) * (1 - 0.55 * u) - 0.55 * u * u, z0 + 0.62 * math.sin(u * math.pi) * (1 - u) - z0 * u))
    return pts
prof = wave_profile(); W, nx = 14.0, 72
bm = bmesh.new(); rows = []
for i in range(nx + 1):
    x = -W / 2 + W * i / nx
    push = 0.42 * math.sin(x * 0.95 + 0.6) + 0.22 * math.sin(x * 2.3) + 0.10 * math.sin(x * 5.1)      # the front bulges, so the light plays on it
    tall = 1 + 0.10 * math.sin(x * 0.7 + 1.1) + 0.05 * math.sin(x * 2.7)
    rows.append([bm.verts.new((x, y - push * min(1.0, z / 1.6 + 0.15), max(0.0, z * tall))) for (y, z) in prof])
for i in range(nx):
    for k in range(len(prof) - 1):
        f = bm.faces.new((rows[i][k], rows[i + 1][k], rows[i + 1][k + 1], rows[i][k + 1])); f.material_index = 0 if k > 8 else 1
lip = [min(range(len(prof)), key=lambda k: prof[k][0])] * (nx + 1)
lip_at = [rows[i][lip[i]].co.copy() for i in range(nx + 1)]
bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
wave = obj("wave_sheet", bm, [kitmat.mat("teal"), kitmat.mat("tealdk")])
random.seed(9); blobs = []
for i in range(0, nx + 1):                                        # foam rolls along the lip, big and small
    for k in range(2):
        r = random.uniform(0.16, 0.42) if k == 0 else random.uniform(0.10, 0.2)
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=r, location=lip_at[i] + Vector((random.uniform(-0.1, 0.1), random.uniform(-0.12, 0.25), random.uniform(-0.05, 0.38 if k else 0.12))))
        o = bpy.context.active_object; o.scale.z = 0.85; o.data.materials.append(kitmat.mat("cream"))
        for p in o.data.polygons: p.use_smooth = True
        blobs.append(o)
for o in bpy.context.selected_objects: o.select_set(False)
for o in blobs + [wave]: o.select_set(True)
bpy.context.view_layer.objects.active = wave
bpy.ops.object.join(); wave = bpy.context.active_object; wave.name = "tsunami"
OBJS.append(wave)

# ---------------- meteor: lumpy rock with hot cracks
bm = bmesh.new()
bmesh.ops.create_icosphere(bm, subdivisions=3, radius=0.55)
for v in bm.verts:
    n = noise.noise(v.co * 2.2) * 0.22 + noise.noise(v.co * 5.0) * 0.07
    v.co *= 1 + n
for f in bm.faces:
    c = f.calc_center_median()
    f.material_index = 1 if noise.noise(c * 3.1 + Vector((7, 1, 3))) > 0.32 else 0
OBJS.append(obj("meteor", bm, [kitmat.mat("stonedk"), kitmat.mat("orange")], smooth=False))

# ---------------- black hole: core + disc + halo
bm = bmesh.new()
bmesh.ops.create_uvsphere(bm, u_segments=32, v_segments=18, radius=0.9)
for f in bm.faces: f.material_index = 0
disc = bmesh.new()
for ring_i, (r0, r1, mi) in enumerate([(1.15, 1.75, 1), (1.75, 2.45, 2)]):
    segs = 48
    a_in = [disc.verts.new((r0 * math.cos(2 * math.pi * j / segs), r0 * math.sin(2 * math.pi * j / segs), 0.02 * math.sin(j))) for j in range(segs)]
    a_out = [disc.verts.new((r1 * math.cos(2 * math.pi * j / segs + 0.3), r1 * math.sin(2 * math.pi * j / segs + 0.3), 0)) for j in range(segs)]
    for j in range(segs):
        f = disc.faces.new((a_in[j], a_in[(j + 1) % segs], a_out[(j + 1) % segs], a_out[j])); f.material_index = mi
dd = bpy.data.meshes.new("d"); disc.to_mesh(dd); disc.free()
bm.from_mesh(dd)
# double-sided disc
faces_disc = [f for f in bm.faces if f.material_index in (1, 2)]
dup = bmesh.ops.duplicate(bm, geom=faces_disc)
bmesh.ops.reverse_faces(bm, faces=[e for e in dup["geom"] if isinstance(e, bmesh.types.BMFace)])
bh = obj("black_hole", bm, [kitmat.mat("navy"), kitmat.mat("orange"), kitmat.mat("yellow")])
bh.rotation_euler = (math.radians(18), 0, 0)
OBJS.append(bh)

rep = []
for i, ob in enumerate(OBJS):
    for o in bpy.context.selected_objects: o.select_set(False)
    ob.select_set(True); bpy.context.view_layer.objects.active = ob
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    md = ob.modifiers.new("tri", "TRIANGULATE")
    bpy.ops.export_scene.fbx(filepath=f"{OUT}/{ob.name}.fbx", use_selection=True, apply_scale_options="FBX_SCALE_UNITS",
                             axis_forward="-Z", axis_up="Y", object_types={"MESH"}, use_mesh_modifiers=True, mesh_smooth_type="FACE")
    ob.modifiers.remove(md)
    rep.append(f"{ob.name}: {len(ob.data.polygons)} faces, {ob.dimensions.x:.1f} x {ob.dimensions.y:.1f} x {ob.dimensions.z:.1f} m")
    ob.location.x = i * 8
bpy.ops.wm.save_as_mainfile(filepath=f"{OUT}/disasters.blend")
print("\n".join(rep))
