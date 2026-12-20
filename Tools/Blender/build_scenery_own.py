"""Thudland maps: original scenery pieces (playground slide, swing set, barn, beach hut, beach umbrella),
matte foam/plastic on the shared material set. Origin on the ground at the centre. Usage: python3 build_scenery_own.py -- <outdir>"""
import bpy, bmesh, math, os, sys
from mathutils import Vector
sys.path.insert(0, "/home/claude/thud")
import kitmat
OUT = sys.argv[sys.argv.index("--") + 1]; os.makedirs(OUT, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
M = kitmat.mat

def fin(ob, m, bevel=0.0, smooth=False):
    bpy.context.view_layer.objects.active = ob
    ob.data.materials.clear(); ob.data.materials.append(m)
    if bevel:
        md = ob.modifiers.new("b", "BEVEL"); md.width = bevel; md.segments = 2; md.limit_method = "ANGLE"
        bpy.ops.object.modifier_apply(modifier=md.name)
    for p in ob.data.polygons: p.use_smooth = smooth
    return ob

def box(size, loc, m, bevel=0.04, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc, rotation=rot)
    ob = bpy.context.active_object; ob.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    return fin(ob, m, bevel)

def cyl(r, h, loc, m, rot=(0, 0, 0), v=16, r2=None, smooth=True):
    bpy.ops.mesh.primitive_cone_add(vertices=v, radius1=r, radius2=r if r2 is None else r2, depth=h, location=loc, rotation=rot)
    return fin(bpy.context.active_object, m, 0, smooth)

def tube(a, b, r, m):
    a, b = Vector(a), Vector(b); d = b - a
    ob = cyl(r, d.length, (a + b) / 2, m)
    ob.rotation_euler = d.to_track_quat("Z", "Y").to_euler()
    return ob

def join(name, parts):
    for o in bpy.context.selected_objects: o.select_set(False)
    for p in parts: p.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join(); ob = bpy.context.active_object; ob.name = name; ob.data.name = name
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    return ob

OBJS = []
# ---- slide: platform with ladder, yellow chute, teal rails
parts = [box((1.2, 1.2, 0.15), (0, 0, 2.0), M("teal"))]
for x in (-0.55, 0.55):
    for y in (-0.55, 0.55): parts.append(tube((x, y, 0), (x, y, 2.0), 0.07, M("orange")))
for x in (-0.45, 0.45): parts.append(tube((x, 0.6, 0), (x, 1.5, 2.0), 0.05, M("navylt")))
for k in range(1, 6):
    z = k * 0.36; y = 0.6 + 0.9 * z / 2.0
    parts.append(tube((-0.45, y, z), (0.45, y, z), 0.04, M("cream")))
n = 14
for k in range(n):
    t0, t1 = k / n, (k + 1) / n
    y0, y1 = -0.6 - 3.0 * t0, -0.6 - 3.0 * t1
    z0, z1 = 2.0 - 1.75 * (t0 ** 0.9), 2.0 - 1.75 * (t1 ** 0.9)
    seg = box((1.0, abs(y1 - y0) + 0.02, 0.08), (0, (y0 + y1) / 2, (z0 + z1) / 2), M("yellow"), 0.0, rot=(math.atan2(z0 - z1, y0 - y1), 0, 0))
    parts.append(seg)
    for x in (-0.5, 0.5):
        parts.append(box((0.08, abs(y1 - y0) + 0.02, 0.22), (x, (y0 + y1) / 2, (z0 + z1) / 2 + 0.1), M("yellowdk"), 0.0, rot=(math.atan2(z0 - z1, y0 - y1), 0, 0)))
OBJS.append(join("sc_slide", parts))

# ---- swing set: A-frames + bar + two swings
parts = []
for x in (-1.8, 1.8):
    parts += [tube((x, -0.9, 0), (x, 0, 2.4), 0.08, M("orange")), tube((x, 0.9, 0), (x, 0, 2.4), 0.08, M("orange"))]
parts.append(tube((-1.9, 0, 2.4), (1.9, 0, 2.4), 0.09, M("teal")))
for x in (-0.8, 0.8):
    parts += [tube((x - 0.28, 0, 2.4), (x - 0.28, 0, 0.55), 0.02, M("cream")), tube((x + 0.28, 0, 2.4), (x + 0.28, 0, 0.55), 0.02, M("cream")),
              box((0.7, 0.28, 0.07), (x, 0, 0.52), M("yellow"), 0.03)]
OBJS.append(join("sc_swings", parts))

# ---- barn: blush walls, cream trim, navy-light roof
parts = [box((6, 8, 3.6), (0, 0, 1.8), M("blush"), 0.05)]
# gable roof: two slanted slabs
for s in (-1, 1):
    parts.append(box((3.7, 8.4, 0.25), (s * 1.55, 0, 4.4), M("navylt"), 0.04, rot=(0, s * math.radians(38), 0)))
# gable end walls (triangles)
for y in (-4.0, 4.0):
    bm = bmesh.new()
    v = [bm.verts.new(c) for c in [(-3, y, 3.6), (3, y, 3.6), (0, y, 5.9)]]
    bm.faces.new(v); bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    me = bpy.data.meshes.new("g"); bm.to_mesh(me); bm.free()
    g = bpy.data.objects.new("g", me); bpy.context.scene.collection.objects.link(g)
    sol = g.modifiers.new("s", "SOLIDIFY"); sol.thickness = 0.12
    bpy.context.view_layer.objects.active = g; bpy.ops.object.modifier_apply(modifier="s")
    parts.append(fin(g, M("blush")))
# big door with cream X trim
parts.append(box((2.4, 0.1, 2.6), (0, -4.04, 1.3), M("wooddk"), 0.02))
for a in (1, -1):
    parts.append(box((0.16, 0.06, 3.4), (0, -4.1, 1.3), M("cream"), 0.0, rot=(0, a * math.atan2(2.4, 2.6), 0)))
parts += [box((2.6, 0.08, 0.16), (0, -4.1, 2.62), M("cream"), 0.0), box((0.16, 0.08, 2.6), (-1.28, -4.1, 1.3), M("cream"), 0.0), box((0.16, 0.08, 2.6), (1.28, -4.1, 1.3), M("cream"), 0.0)]
parts.append(box((1.0, 0.08, 0.8), (0, -4.06, 4.5), M("cream"), 0.02))   # hay loft window
OBJS.append(join("sc_barn", parts))

# ---- beach hut: striped walls, yellow roof
parts = []
for k in range(6):
    m = M("teal") if k % 2 == 0 else M("cream")
    parts.append(box((2.2, 2.2, 0.36), (0, 0, 0.18 + k * 0.36), m, 0.0))
for s in (-1, 1):
    parts.append(box((1.5, 2.6, 0.12), (s * 0.62, 0, 2.55), M("yellow"), 0.03, rot=(0, s * math.radians(32), 0)))
parts.append(box((0.9, 0.06, 1.6), (0, -1.12, 0.8), M("navylt"), 0.02))
OBJS.append(join("sc_beach_hut", parts))

# ---- beach umbrella: pole + 8-gore canopy
parts = [tube((0, 0, 0), (0, 0, 2.3), 0.05, M("cream"))]
segs = 8
for k in range(segs):
    a0, a1 = 2 * math.pi * k / segs, 2 * math.pi * (k + 1) / segs
    bm = bmesh.new()
    v = [bm.verts.new((0, 0, 2.55)), bm.verts.new((1.4 * math.cos(a0), 1.4 * math.sin(a0), 2.05)), bm.verts.new((1.4 * math.cos(a1), 1.4 * math.sin(a1), 2.05))]
    bm.faces.new(v); bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    me = bpy.data.meshes.new("u"); bm.to_mesh(me); bm.free()
    u = bpy.data.objects.new("u", me); bpy.context.scene.collection.objects.link(u)
    sol = u.modifiers.new("s", "SOLIDIFY"); sol.thickness = 0.04
    bpy.context.view_layer.objects.active = u; bpy.ops.object.modifier_apply(modifier="s")
    parts.append(fin(u, M("orange") if k % 2 == 0 else M("cream")))
OBJS.append(join("sc_umbrella", parts))

# ---- toy pedestal (also a spawnable prop): round teal drum with a yellow rim
parts = [cyl(1.0, 0.5, (0, 0, 0.25), M("teal"), v=32), cyl(1.06, 0.1, (0, 0, 0.5), M("yellow"), v=32), cyl(0.9, 0.04, (0, 0, 0.57), M("cream"), v=32)]
OBJS.append(join("sc_pedestal", parts))

rep = []
for i, ob in enumerate(OBJS):
    for o in bpy.context.selected_objects: o.select_set(False)
    ob.select_set(True); bpy.context.view_layer.objects.active = ob
    md = ob.modifiers.new("tri", "TRIANGULATE")
    bpy.ops.export_scene.fbx(filepath=f"{OUT}/{ob.name}.fbx", use_selection=True, apply_scale_options="FBX_SCALE_UNITS",
                             axis_forward="-Z", axis_up="Y", object_types={"MESH"}, use_mesh_modifiers=True)
    ob.modifiers.remove(md)
    rep.append(f"{ob.name}: {len(ob.data.polygons)} faces, {ob.dimensions.x:.1f} x {ob.dimensions.y:.1f} x {ob.dimensions.z:.1f}")
    ob.location.x = i * 9
bpy.ops.wm.save_as_mainfile(filepath=f"{OUT}/scenery_own.blend")
print("\n".join(rep))
