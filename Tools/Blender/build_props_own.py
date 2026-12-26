"""Thudland 1.0 original props (matte foam, chunky bevels, shared material set):
ramp, foam_block, domino, beach_ball, target_board, hay_bale. Origin on the ground at the centre.
Materials are kitmat "K_<colour>" so Unity maps them like the repainted kit props.
Usage: python3 build_props_own.py -- <outdir>"""
import bpy, bmesh, math, os, sys
from mathutils import Vector, Matrix
sys.path.insert(0, "/home/claude/thud")
import kitmat

OUT = sys.argv[sys.argv.index("--") + 1]; os.makedirs(OUT, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
M = kitmat.mat

def obj_from_bm(name, bm, mats):
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    for m in mats: me.materials.append(m)
    ob = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(ob)
    return ob

def finish(ob, bevel=0.0, segs=3, smooth=True, subd=0):
    bpy.context.view_layer.objects.active = ob
    for o in bpy.context.selected_objects: o.select_set(False)
    ob.select_set(True)
    if bevel:
        md = ob.modifiers.new("bev", "BEVEL"); md.width = bevel; md.segments = segs; md.limit_method = "ANGLE"; md.angle_limit = math.radians(35)
    if subd:
        md = ob.modifiers.new("sub", "SUBSURF"); md.levels = subd
    for md in list(ob.modifiers): bpy.ops.object.modifier_apply(modifier=md.name)
    for p in ob.data.polygons: p.use_smooth = smooth
    return ob

def box(name, size, loc, m, bevel=0.03):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc)
    ob = bpy.context.active_object; ob.name = name; ob.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    ob.data.materials.append(m)
    return finish(ob, bevel)

def join(name, parts):
    for o in bpy.context.selected_objects: o.select_set(False)
    for p in parts: p.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    if len(parts) > 1: bpy.ops.object.join()
    ob = bpy.context.active_object; ob.name = name; ob.data.name = name
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    return ob

OBJS = []
# ---- ramp: foam wedge, yellow deck, teal sides, cream lip
def wedge(L, W, H, m_top, m_side):
    bm = bmesh.new()
    p = [(-W / 2, -L / 2, 0), (W / 2, -L / 2, 0), (W / 2, L / 2, 0), (-W / 2, L / 2, 0), (-W / 2, L / 2, H), (W / 2, L / 2, H)]
    v = [bm.verts.new(c) for c in p]
    faces = [((0, 1, 2, 3), 1), ((3, 2, 5, 4), 1), ((0, 4, 5, 1), 0), ((0, 3, 4), 1), ((1, 5, 2), 1)]
    for idx, mi in faces:
        f = bm.faces.new([v[i] for i in idx]); f.material_index = mi
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    return finish(obj_from_bm("ramp_body", bm, [m_top, m_side]), bevel=0.0, smooth=False)   # bevel spiked on the 19° front edge
r = wedge(2.2, 1.3, 0.75, M("yellow"), M("teal"))
stripes = [box("s", (1.26, 0.08, 0.02), (0, y, 0.75 * (y + 1.1) / 2.2 + 0.012), M("orange"), 0.008) for y in (-0.55, 0.0, 0.55)]
for s, y in zip(stripes, (-0.55, 0.0, 0.55)):
    s.rotation_euler = (math.atan2(0.75, 2.2), 0, 0); s.location.z = 0.75 * (y + 1.1) / 2.2 + 0.02
lip = box("lip", (1.34, 0.1, 0.08), (0, 1.1, 0.76), M("cream"), 0.03)
OBJS.append(join("ramp_own", [r, lip] + stripes))

# ---- foam block (tinted at runtime)
def foam_block():
    """Soft-play cube: round corners, a pressed groove round every face and a raised cushion inside it, so it reads as moulded foam."""
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=0.5)
    bmesh.ops.bevel(bm, geom=bm.edges[:], offset=0.075, segments=2, profile=0.55, affect="EDGES")
    big = [f for f in bm.faces if f.calc_area() > 0.08]
    r = bmesh.ops.inset_individual(bm, faces=big, thickness=0.02, depth=0.0)
    bmesh.ops.inset_individual(bm, faces=big, thickness=0.016, depth=-0.022)
    bmesh.ops.inset_individual(bm, faces=big, thickness=0.03, depth=0.030)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    for x in bm.verts: x.co.z += 0.25
    ob = obj_from_bm("fb", bm, [M("orange")])
    for p in ob.data.polygons: p.use_smooth = True
    bpy.context.view_layer.objects.active = ob
    md = ob.modifiers.new("e", "EDGE_SPLIT"); md.split_angle = math.radians(42); bpy.ops.object.modifier_apply(modifier="e")
    return ob
OBJS.append(join("foam_block", [foam_block()]))

# ---- domino slab with dots
dom = box("dom", (0.5, 0.12, 0.9), (0, 0, 0.45), M("cream"), 0.035)
bar = box("bar", (0.4, 0.126, 0.03), (0, 0, 0.45), M("navy"), 0.008)
dots = []
for z in (0.22, 0.68):
    for x in (-0.12, 0.12):
        bpy.ops.mesh.primitive_uv_sphere_add(segments=12, ring_count=8, radius=0.04, location=(x, -0.055, z))
        d = bpy.context.active_object; d.scale = (1, 0.35, 1); bpy.ops.object.transform_apply(scale=True)
        d.data.materials.append(M("navy")); finish(d); dots.append(d)
        bpy.ops.mesh.primitive_uv_sphere_add(segments=12, ring_count=8, radius=0.04, location=(x, 0.055, z))
        d = bpy.context.active_object; d.scale = (1, 0.35, 1); bpy.ops.object.transform_apply(scale=True)
        d.data.materials.append(M("navy")); finish(d); dots.append(d)
OBJS.append(join("domino", [dom, bar] + dots))

# ---- beach ball: 6 gores in palette colours + cream caps
bm = bmesh.new()
cols = [M("orange"), M("cream"), M("teal"), M("cream"), M("yellow"), M("cream"), M("navylt")]
R, rings, segs = 0.32, 16, 36
bmesh.ops.create_uvsphere(bm, u_segments=segs, v_segments=rings, radius=R)
for f in bm.faces:
    c = f.calc_center_median()
    if abs(c.z) > R * 0.86: f.material_index = 1
    else:
        a = (math.atan2(c.y, c.x) + math.pi) / (2 * math.pi)
        f.material_index = [0, 2, 4, 0, 2, 4][int(a * 6) % 6]
bmesh.ops.translate(bm, verts=bm.verts[:], vec=(0, 0, R))
OBJS.append(finish(obj_from_bm("beach_ball", bm, cols)))

# ---- target board on an A-stand
bm = bmesh.new()
rings_c = [(0.6, 3), (0.48, 1), (0.36, 0), (0.24, 1), (0.12, 2)]
mats_t = [M("orange"), M("cream"), M("yellow"), M("teal"), M("navy")]
for i, (rad, mi) in enumerate(rings_c):
    geom = bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=48, radius1=rad, radius2=rad, depth=0.08 + 0.012 * i)
    for f in {f for v in geom["verts"] for f in v.link_faces}: f.material_index = mi
bmesh.ops.rotate(bm, verts=bm.verts[:], cent=(0, 0, 0), matrix=Matrix.Rotation(math.radians(90), 3, "X"))
bmesh.ops.translate(bm, verts=bm.verts[:], vec=(0, 0, 0.95))
tb = finish(obj_from_bm("target_disc", bm, mats_t), bevel=0.012, segs=2, smooth=True)
legs = []
for x, y, tx, ty in ((-0.3, 0.12, 0.25, 0.0), (0.3, 0.12, -0.25, 0.0), (0.0, 0.32, 0.0, 0.45)):   # all legs behind the disc
    bpy.ops.mesh.primitive_cylinder_add(radius=0.035, depth=1.05, location=(x, y, 0.5), vertices=12)
    l = bpy.context.active_object
    l.rotation_euler = (ty, tx, 0)
    l.data.materials.append(M("navylt")); finish(l, 0.01); legs.append(l)
OBJS.append(join("target_board", [tb] + legs))

# ---- hay bale with two bands
hb = box("hb", (1.0, 0.55, 0.5), (0, 0, 0.25), M("yellowdk"), 0.08)
bands = [box("band", (0.06, 0.57, 0.52), (x, 0, 0.25), M("wood"), 0.02) for x in (-0.26, 0.26)]
OBJS.append(join("hay_bale", [hb] + bands))

rep = []
for i, ob in enumerate(OBJS):
    for o in bpy.context.selected_objects: o.select_set(False)
    ob.select_set(True); bpy.context.view_layer.objects.active = ob
    md = ob.modifiers.new("tri", "TRIANGULATE")
    bpy.ops.export_scene.fbx(filepath=f"{OUT}/{ob.name}.fbx", use_selection=True, apply_scale_options="FBX_SCALE_UNITS",
                             axis_forward="-Z", axis_up="Y", object_types={"MESH"}, use_mesh_modifiers=True)
    ob.modifiers.remove(md)
    tris = sum(len(p.vertices) - 2 for p in ob.data.polygons)
    rep.append(f"{ob.name}: {tris} tris, {ob.dimensions.x:.2f} x {ob.dimensions.y:.2f} x {ob.dimensions.z:.2f} m")
    ob.location.x = i * 2.5
bpy.ops.wm.save_as_mainfile(filepath=f"{OUT}/props_own.blend")
print("\n".join(rep))
