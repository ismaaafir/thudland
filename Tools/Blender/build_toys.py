"""Thudland 1.0 — the 12 toy weapons and gadgets (binding launch set), built procedurally in Blender.
Style bible v1: matte foam/plastic, chunky bevels (>= 4 % of size), palette tints only, no outlines.
Each toy: origin at the grip (where the hand closes), long axis +Z, separate meshes joined per toy,
smooth normals, < 3K triangles. Exports <out>/<name>.fbx + .glb and one .blend with all toys.
Usage: python3 build_toys.py -- <outdir>"""
import bpy, bmesh, math, os, sys
from mathutils import Vector, Matrix

OUT = sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else "/home/claude/thud/out/toys"
os.makedirs(OUT, exist_ok=True)

def srgb2lin(c): return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4
def lin(h): h = h.lstrip('#'); return (*[srgb2lin(int(h[i:i+2], 16) / 255) for i in (0, 2, 4)], 1.0)

# palette + derived tints/shades only (style bible §1)
P = {"orange": "#FF7A1A", "teal": "#22B8E0", "yellow": "#FFD23F", "navy": "#1B2A4A", "cream": "#FFF4E2",
     "warm": "#FF9A3D", "blush": "#FF5F2E", "sky": "#BFEAFF", "tealdk": "#1690B5", "navylt": "#3A4E73",
     "yellowdk": "#F2B620", "creamdk": "#EADFC9", "tongue": "#E8452C"}

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
MATS = {}
def mat(name, rough=0.62, alpha=1.0, coat=0.0):
    key = (name, rough, alpha, coat)
    if key in MATS: return MATS[key]
    m = bpy.data.materials.new(f"T_{name}_{int(rough*100)}" + ("_glass" if alpha < 1 else ""))
    m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = lin(P[name]); b.inputs["Roughness"].default_value = rough
    if coat: b.inputs["Coat Weight"].default_value = coat; b.inputs["Coat Roughness"].default_value = 0.2
    if alpha < 1:
        b.inputs["Alpha"].default_value = alpha; b.inputs["Transmission Weight"].default_value = 0.6
        m.blend_method = "BLEND" if hasattr(m, "blend_method") else None
    MATS[key] = m
    return m

def finish(ob, m, bevel=0.0, segs=3, subd=0, smooth=True):
    """assign material, add bevel / subdivision, apply, smooth shade."""
    bpy.context.view_layer.objects.active = ob
    ob.data.materials.clear(); ob.data.materials.append(m)
    if bevel > 0:
        md = ob.modifiers.new("bev", "BEVEL"); md.width = bevel; md.segments = segs; md.limit_method = "ANGLE"; md.angle_limit = math.radians(40)
    if subd:
        md = ob.modifiers.new("sub", "SUBSURF"); md.levels = subd; md.render_levels = subd
    for md in list(ob.modifiers):
        bpy.ops.object.modifier_apply(modifier=md.name)
    if smooth:
        for p in ob.data.polygons: p.use_smooth = True
    return ob

def cyl(r, h, z0=0.0, verts=24, m=None, bevel=0.0, r2=None, loc=(0, 0, 0), rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cone_add(vertices=verts, radius1=r, radius2=r if r2 is None else r2, depth=h,
                                    location=(loc[0], loc[1], loc[2] + z0 + h / 2), rotation=rot)
    return finish(bpy.context.active_object, m, bevel=bevel)

def sph(r, loc=(0, 0, 0), scale=(1, 1, 1), m=None, seg=20, rings=12):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=rings, radius=r, location=loc)
    ob = bpy.context.active_object; ob.scale = scale
    bpy.ops.object.transform_apply(scale=True)
    return finish(ob, m)

def box(size, loc=(0, 0, 0), m=None, bevel=0.02, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc, rotation=rot)
    ob = bpy.context.active_object; ob.scale = size
    bpy.ops.object.transform_apply(scale=True)
    return finish(ob, m, bevel=bevel, segs=3)

def torus(R, r, loc=(0, 0, 0), rot=(0, 0, 0), m=None, maj=20, mn=8):
    bpy.ops.mesh.primitive_torus_add(major_radius=R, minor_radius=r, major_segments=maj, minor_segments=mn, location=loc, rotation=rot)
    return finish(bpy.context.active_object, m)

def tube_path(points, r, m=None, res=4, bevel_res=3):
    """round tube along a poly-bezier through points (springs, fuses, bands)."""
    cd = bpy.data.curves.new("tube", "CURVE"); cd.dimensions = "3D"; cd.bevel_depth = r; cd.bevel_resolution = bevel_res
    cd.resolution_u = res; cd.use_fill_caps = True
    sp = cd.splines.new("POLY"); sp.points.add(len(points) - 1)
    for i, p in enumerate(points): sp.points[i].co = (*p, 1)
    ob = bpy.data.objects.new("tube", cd); scene.collection.objects.link(ob)
    bpy.context.view_layer.objects.active = ob; ob.select_set(True)
    bpy.ops.object.convert(target="MESH")
    return finish(ob, m)

def helix(r, pitch, turns, z0, steps=14):
    pts = []
    for i in range(int(turns * steps) + 1):
        a = 2 * math.pi * i / steps
        pts.append((r * math.cos(a), r * math.sin(a), z0 + pitch * i / steps))
    return pts

def grip(h=0.16, r=0.024):
    """navy rubber grip with a cream end cap; spans z -0.06 .. h-0.06 so the hand sits on the origin."""
    g = cyl(r, h, z0=-0.06, m=mat("navy", 0.75), bevel=0.006)
    c = cyl(r * 1.25, 0.022, z0=-0.075, m=mat("cream", 0.6), bevel=0.008)
    return [g, c]

def make(name, parts):
    for o in bpy.context.selected_objects: o.select_set(False)
    for p in parts: p.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    ob = bpy.context.active_object; ob.name = name; ob.data.name = name
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")   # cursor at world origin = grip
    tris = sum(len(p.vertices) - 2 for p in ob.data.polygons)
    return ob, tris

TOYS = []
def add(name, parts, offset):
    ob, tris = make(name, parts)
    TOYS.append((ob, tris, offset))

# ---------------------------------------------------------------- 1. foam bat
add("foam_bat", grip(0.2) + [
    cyl(0.03, 0.08, z0=0.14, r2=0.045, m=mat("yellow"), bevel=0.01),
    cyl(0.045, 0.46, z0=0.22, r2=0.075, m=mat("orange"), bevel=0.0),
    sph(0.075, loc=(0, 0, 0.68), scale=(1, 1, 0.55), m=mat("orange")),
    torus(0.06, 0.012, loc=(0, 0, 0.36), m=mat("yellow")),
    torus(0.068, 0.012, loc=(0, 0, 0.5), m=mat("yellow")),
], 0)

# ---------------------------------------------------------------- 2. spring boxing glove
glove = sph(0.11, loc=(0, 0.0, 0.53), scale=(1.0, 0.9, 1.15), m=mat("orange", 0.45, coat=0.2))
thumb = sph(0.045, loc=(0.085, -0.03, 0.47), scale=(1, 0.9, 1.3), m=mat("orange", 0.45, coat=0.2))
cuff = cyl(0.085, 0.07, z0=0.37, m=mat("cream"), bevel=0.012)
spring = tube_path(helix(0.035, 0.045, 6.5, 0.08), 0.008, m=mat("sky", 0.35))
add("spring_glove", grip(0.16) + [cyl(0.03, 0.025, z0=0.06, m=mat("teal"), bevel=0.006), spring, cuff, glove, thumb], 1)

# ---------------------------------------------------------------- 3. toy hammer (squeaky)
head = cyl(0.075, 0.24, z0=-0.12, m=mat("teal"), bevel=0.02, loc=(0, 0, 0.5), rot=(0, math.radians(90), 0))
capL = cyl(0.082, 0.05, z0=-0.025, m=mat("yellow"), bevel=0.015, loc=(-0.13, 0, 0.5), rot=(0, math.radians(90), 0))
capR = cyl(0.082, 0.05, z0=-0.025, m=mat("yellow"), bevel=0.015, loc=(0.13, 0, 0.5), rot=(0, math.radians(90), 0))
add("toy_hammer", grip(0.22) + [cyl(0.022, 0.3, z0=0.15, m=mat("cream"), bevel=0.006), head, capL, capR], 2)

# ---------------------------------------------------------------- 4. bouncy party bomb
bomb = sph(0.13, loc=(0, 0, 0.13), m=mat("teal", 0.45, coat=0.25), seg=24, rings=14)
band = torus(0.13, 0.018, loc=(0, 0, 0.13), m=mat("yellow"))
band2 = torus(0.13, 0.018, loc=(0, 0, 0.13), rot=(math.radians(90), 0, 0), m=mat("yellow"))
neck = cyl(0.045, 0.05, z0=0.245, m=mat("navylt"), bevel=0.01)
fuse = tube_path([(0, 0, 0.29), (0.02, 0, 0.33), (0.05, 0.01, 0.36), (0.08, 0.0, 0.37)], 0.009, m=mat("cream"))
spark = sph(0.022, loc=(0.085, 0, 0.375), m=mat("yellowdk", 0.3))
add("party_bomb", [bomb, band, band2, neck, fuse, spark], 3)

# ---------------------------------------------------------------- 5. confetti cannon
barrel = cyl(0.05, 0.42, z0=0.06, r2=0.075, m=mat("cream"), bevel=0.0)
rings5 = [torus(0.058 + 0.004 * k, 0.012, loc=(0, 0, 0.14 + 0.11 * k), m=mat("orange")) for k in range(3)]
mouth = cyl(0.085, 0.04, z0=0.47, m=mat("yellow"), bevel=0.012)
conf = [box((0.03, 0.006, 0.02), loc=(0.03 * math.cos(a), 0.03 * math.sin(a), 0.53 + 0.01 * (i % 3)), rot=(0.3 * i, 0.5, a),
            m=mat(["teal", "yellow", "orange", "blush"][i % 4]), bevel=0.002) for i, a in enumerate([0.3, 1.5, 2.6, 3.7, 4.9, 5.8])]
add("confetti_cannon", grip(0.16) + [barrel, mouth] + rings5 + conf, 4)

# ---------------------------------------------------------------- 6. water-balloon slingshot
fork = tube_path([(-0.09, 0, 0.34), (-0.075, 0, 0.22), (-0.03, 0, 0.13), (0, 0, 0.1), (0.03, 0, 0.13), (0.075, 0, 0.22), (0.09, 0, 0.34)], 0.022, m=mat("orange"))
tips = [sph(0.03, loc=(x, 0, 0.35), m=mat("yellow")) for x in (-0.09, 0.09)]
bandv = tube_path([(-0.09, 0, 0.34), (-0.05, -0.08, 0.3), (0, -0.12, 0.29), (0.05, -0.08, 0.3), (0.09, 0, 0.34)], 0.007, m=mat("navylt", 0.5))
balloon = sph(0.065, loc=(0, -0.14, 0.29), scale=(1, 1, 1.15), m=mat("teal", 0.25, coat=0.4))
knot = sph(0.015, loc=(0, -0.14, 0.215), m=mat("tealdk", 0.3))
add("balloon_slingshot", grip(0.16) + [fork, bandv, balloon, knot] + tips, 5)

# ---------------------------------------------------------------- 7. pillow mace
bpy.ops.mesh.primitive_cube_add(size=2, location=(0, 0, 0))
pillow = bpy.context.active_object
bm = bmesh.new(); bm.from_mesh(pillow.data)
bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=6, use_grid_fill=True)
PX, PZ, PT = 0.165, 0.135, 0.075       # half width, half height, half thickness: thin seams, pointed corners
for v in bm.verts:
    x, y, z = v.co
    f = max(0.0, 1 - x * x) ** 0.7 * max(0.0, 1 - z * z) ** 0.7
    v.co = (PX * x, y * (PT * f + 0.01), 0.55 + PZ * z)
bm.to_mesh(pillow.data); bm.free()
bpy.ops.mesh.primitive_cube_add(size=0.01)   # placeholder so finish() acts on the pillow below
bpy.data.objects.remove(bpy.context.active_object)
pillow.select_set(True); bpy.context.view_layer.objects.active = pillow
finish(pillow, mat("cream", 0.8), subd=1)
corners = [sph(0.03, loc=(x * 0.165, 0, 0.55 + z * 0.135), m=mat("yellow")) for x in (-1, 1) for z in (-1, 1)]
studs = [cyl(0.032, 0.07, z0=0, r2=0.008, m=mat("orange", 0.55), loc=(x, sy * 0.04, 0.55 + z), rot=(math.radians(-90 * sy), 0, 0))
         for sy in (-1, 1) for x, z in [(-0.07, 0.04), (0.07, 0.04), (0, -0.05)]]
piping = sph(0.01, loc=(0, 0, 0.42), m=mat("teal"))
add("pillow_mace", grip(0.2) + [cyl(0.02, 0.3, z0=0.12, m=mat("teal"), bevel=0.006), pillow, piping] + corners + studs, 6)

# ---------------------------------------------------------------- 8. rubber-chicken flail
links = [torus(0.022, 0.007, loc=(0, 0, 0.16 + 0.035 * k), rot=(0, math.radians(90 * (k % 2)), 0), m=mat("sky", 0.35), maj=12, mn=6) for k in range(5)]
cz = 0.42
body = sph(0.085, loc=(0, 0, cz), scale=(0.85, 0.75, 1.25), m=mat("yellow", 0.5))
neckc = sph(0.04, loc=(0, -0.02, cz + 0.13), scale=(0.8, 0.8, 1.6), m=mat("yellow", 0.5))
headc = sph(0.045, loc=(0, -0.035, cz + 0.2), m=mat("yellow", 0.5))
beak = cyl(0.016, 0.05, z0=0, r2=0.003, m=mat("orange"), loc=(0, -0.075, cz + 0.2), rot=(math.radians(90), 0, 0))
comb = sph(0.025, loc=(0, -0.025, cz + 0.245), scale=(0.35, 1, 0.8), m=mat("blush"))
eyes = [sph(0.009, loc=(x, -0.07, cz + 0.215), m=mat("navy", 0.3)) for x in (-0.022, 0.022)]
wings = [sph(0.04, loc=(x, 0, cz), scale=(0.35, 0.9, 1.2), m=mat("yellowdk", 0.5)) for x in (-0.07, 0.07)]
feet = [cyl(0.008, 0.08, z0=-0.08, m=mat("orange"), loc=(x, 0, cz - 0.08)) for x in (-0.03, 0.03)]
add("chicken_flail", grip(0.16) + links + [body, neckc, headc, beak, comb] + eyes + wings + feet, 7)

# ---------------------------------------------------------------- 9. plunger launcher
lbody = cyl(0.06, 0.34, z0=0.02, m=mat("teal"), bevel=0.0)
lback = cyl(0.068, 0.04, z0=0.0, m=mat("navylt"), bevel=0.012)
lfront = cyl(0.07, 0.035, z0=0.35, m=mat("yellow"), bevel=0.012)
stick = cyl(0.014, 0.16, z0=0.37, m=mat("cream"), bevel=0.004)
cup = cyl(0.06, 0.05, z0=0.53, r2=0.02, m=mat("orange", 0.5), bevel=0.0, rot=(math.radians(180), 0, 0))
trigger = box((0.02, 0.05, 0.05), loc=(0, -0.07, 0.07), m=mat("yellow"), bevel=0.008)
add("plunger_launcher", grip(0.14) + [lbody, lback, lfront, stick, cup, trigger], 8)

# ---------------------------------------------------------------- 10. bubble wand
wstick = cyl(0.016, 0.42, z0=0.1, m=mat("teal"), bevel=0.004)
ring = torus(0.07, 0.014, loc=(0, 0, 0.6), rot=(math.radians(90), 0, 0), m=mat("yellow"))
bubbles = [sph(r, loc=l, m=mat("sky", 0.05, alpha=0.35), seg=16, rings=10) for r, l in [(0.05, (0.06, -0.05, 0.72)), (0.032, (0.13, -0.02, 0.8)), (0.022, (0.04, -0.08, 0.84))]]
add("bubble_wand", grip(0.16) + [wstick, ring] + bubbles, 9)

# ---------------------------------------------------------------- 11. magnet glove
mitt = sph(0.1, loc=(0, 0, 0.12), scale=(1.0, 0.7, 1.25), m=mat("teal", 0.55))
mthumb = sph(0.04, loc=(0.085, -0.02, 0.07), scale=(1, 0.9, 1.4), m=mat("teal", 0.55))
mcuff = cyl(0.08, 0.06, z0=-0.03, m=mat("cream"), bevel=0.012)
arc = tube_path([(-0.06, -0.02, 0.26)] + [(0.06 * math.cos(math.pi - math.pi * k / 10), -0.02, 0.26 + 0.07 * math.sin(math.pi * k / 10)) for k in range(1, 10)] + [(0.06, -0.02, 0.26)], 0.024, m=mat("orange"))
poles = [cyl(0.025, 0.05, z0=0.21, m=mat("cream", 0.4), bevel=0.006, loc=(x, -0.02, 0)) for x in (-0.06, 0.06)]
add("magnet_glove", [mitt, mthumb, mcuff, arc] + poles, 10)

# ---------------------------------------------------------------- 12. leaf-blower fan
fbody = box((0.12, 0.16, 0.14), loc=(0, 0.02, 0.1), m=mat("yellow"), bevel=0.03)
motor = cyl(0.07, 0.08, z0=-0.04, m=mat("navylt"), bevel=0.015, loc=(0, 0.12, 0.1), rot=(math.radians(90), 0, 0))
nozzle = cyl(0.04, 0.36, z0=-0.18, r2=0.055, m=mat("orange"), bevel=0.0, loc=(0, -0.24, 0.12), rot=(math.radians(90), 0, 0))
lip = torus(0.055, 0.012, loc=(0, -0.42, 0.12), rot=(math.radians(90), 0, 0), m=mat("cream"))
handle = tube_path([(0, 0.06, 0.17), (0, 0.06, 0.26), (0, -0.04, 0.26), (0, -0.04, 0.17)], 0.018, m=mat("navy", 0.75))
grill = [torus(0.045 - 0.015 * k, 0.005, loc=(0, 0.165, 0.1), rot=(math.radians(90), 0, 0), m=mat("cream"), maj=16, mn=5) for k in range(2)]
add("leaf_blower", [fbody, motor, nozzle, lip, handle] + grill, 11)

# ---------------------------------------------------------------- projectiles (exported, not in the showcase)
PROJ = []
def proj(name, parts):
    ob, tris = make(name, parts); PROJ.append(ob)
proj("proj_balloon", [sph(0.09, loc=(0, 0, 0), scale=(1, 1, 1.15), m=mat("teal", 0.25, coat=0.4), seg=20, rings=12),
                      sph(0.02, loc=(0, 0, -0.105), m=mat("tealdk", 0.3))])
proj("proj_plunger", [cyl(0.014, 0.3, z0=-0.3, m=mat("cream"), bevel=0.004),
                      cyl(0.07, 0.06, z0=0.0, r2=0.025, m=mat("orange", 0.5), bevel=0.0, rot=(math.radians(180), 0, 0), loc=(0, 0, 0.06))])
proj("proj_bubble", [sph(0.22, m=mat("sky", 0.05, alpha=0.35), seg=24, rings=14)])
# ---------------------------------------------------------------- export
report = []
for ob, tris, k in TOYS:
    for o in bpy.context.selected_objects: o.select_set(False)
    ob.select_set(True); bpy.context.view_layer.objects.active = ob
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, ob.name + ".fbx"), use_selection=True, apply_scale_options="FBX_SCALE_UNITS",
                             axis_forward="-Z", axis_up="Y", object_types={"MESH"}, mesh_smooth_type="FACE")
    bpy.ops.export_scene.gltf(filepath=os.path.join(OUT, ob.name + ".glb"), use_selection=True, export_format="GLB")
    dims = ob.dimensions
    report.append(f"{ob.name}: {tris} tris, {dims.x:.2f} x {dims.y:.2f} x {dims.z:.2f} m")
# lay out for the showcase
for ob, tris, k in TOYS:
    ob.location = ((k % 6) * 0.55 - 1.375, 0, 0.12 + (1 - k // 6) * 1.0)
for ob in PROJ:
    for o in bpy.context.selected_objects: o.select_set(False)
    ob.select_set(True); bpy.context.view_layer.objects.active = ob
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, ob.name + ".fbx"), use_selection=True, apply_scale_options="FBX_SCALE_UNITS",
                             axis_forward="-Z", axis_up="Y", object_types={"MESH"}, mesh_smooth_type="FACE")
    ob.location = (5, 0, 0); ob.hide_render = True
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, "toys.blend"))
open(os.path.join(OUT, "toys_report.txt"), "w").write("\n".join(report) + "\n")
print("\n".join(report))
