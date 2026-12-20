"""Thudland 1.0 vehicles from CC0 Kenney kits, repainted onto the shared material set.
go_kart     <- Car Kit 3.1 kart-oopi (driver mesh removed)
monster_truck <- Toy Car Kit vehicle-monster-truck
rocket_cart <- Car Kit 3.1 kart-oozi (driver removed) + procedural rocket booster
Each vehicle keeps body + 4 wheels as separate meshes (Unity spins the wheels), origin on the ground
under the body centre, +Y forward in Blender (-Z forward in the FBX). Exports FBX + GLB + one .blend.
Usage: python3 build_vehicles.py -- <outdir>"""
import bpy, math, sys, os
from mathutils import Vector, Euler
sys.path.insert(0, "/home/claude/thud")
import kitmat

OUT = sys.argv[sys.argv.index("--") + 1]
os.makedirs(OUT, exist_ok=True)
K = "/home/claude/dl/kenney"
CAR = f"{K}/x_kenney_car-kit_3.1/Models/GLB format"
TOY = f"{K}/x_kenney_toy-car-kit/Models/GLB format"

# set colour found by kitmat.nearest -> paint wanted (per vehicle, per part kind)
PAINT = {
    "go_kart": {"body": {"snow": "teal", "cream": "teal", "stone": "tealdk", "navy": "navy", "navylt": "navylt", "stonedk": "navy",
                         "yellow": "yellow", "yellowdk": "yellowdk", "warm": "orange", "leafdk": "navy"},
                "wheel": {"stonedk": "navy", "navy": "navy", "stone": "cream", "snow": "cream"}},
    "monster_truck": {"body": {"navylt": "orange", "navy": "warm", "stonedk": "navy", "stone": "cream", "snow": "cream", "sky": "sky"},
                      "wheel": {"stonedk": "navy", "navylt": "navylt", "navy": "navy", "stone": "yellow", "snow": "cream"}},
    "rocket_cart": {"body": {"snow": "yellow", "cream": "yellow", "creamdk": "yellowdk", "stone": "yellowdk", "wood": "orange", "navy": "navy", "navylt": "navylt", "stonedk": "navy",
                             "yellow": "orange", "yellowdk": "warm", "warm": "orange", "leafdk": "navy", "blush": "blush"},
                    "wheel": {"stonedk": "navy", "navy": "navy", "stone": "cream", "snow": "cream"}},
}
LENGTH = {"go_kart": 1.7, "monster_truck": 2.4, "rocket_cart": 1.8}

bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene

def load(path, name):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=path)
    new = [o for o in bpy.data.objects if o not in before]
    for o in new:                                           # drop the kit's driver character
        if o.type == "MESH" and o.name.startswith("character"):
            bpy.data.objects.remove(o)
    new = [o for o in bpy.data.objects if o not in before]
    meshes = [o for o in new if o.type == "MESH"]
    for o in meshes:
        mw = o.matrix_world.copy(); o.parent = None; o.matrix_world = mw
    for o in new:
        if o.type != "MESH": bpy.data.objects.remove(o)
    body = [o for o in meshes if not o.name.startswith("wheel")]
    wheels = [o for o in meshes if o.name.startswith("wheel")]
    bpy.ops.object.select_all(action="DESELECT")
    for o in body: o.select_set(True)
    bpy.context.view_layer.objects.active = body[0]
    if len(body) > 1: bpy.ops.object.join()
    b = bpy.context.active_object; b.name = name
    for o in meshes: o.select_set(True)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    return b, wheels

def paint(name, b, wheels):
    rep = {"body": kitmat.remap(b, override=PAINT[name]["body"])}
    for w in wheels: rep[w.name] = kitmat.remap(w, override=PAINT[name]["wheel"])
    return rep

def normalise(name, b, wheels):
    parts = [b] + wheels
    bpy.context.view_layer.update()
    pts = [o.matrix_world @ Vector(c) for o in parts for c in o.bound_box]
    mn = Vector([min(p[i] for p in pts) for i in range(3)]); mx = Vector([max(p[i] for p in pts) for i in range(3)])
    s = LENGTH[name] / max(mx.x - mn.x, mx.y - mn.y)
    ctr = Vector(((mn.x + mx.x) / 2, (mn.y + mx.y) / 2, mn.z))
    for o in parts:
        o.matrix_world = Matrix_scale(s) @ Matrix_translate(-ctr) @ o.matrix_world
    bpy.ops.object.select_all(action="DESELECT")
    for o in parts: o.select_set(True)
    bpy.context.view_layer.objects.active = b
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    for w in wheels:                                         # wheel origin at its own centre (spin axis)
        bpy.ops.object.select_all(action="DESELECT"); w.select_set(True); bpy.context.view_layer.objects.active = w
        bpy.ops.object.origin_set(type="ORIGIN_GEOMETRY", center="BOUNDS")
        w.name = f"{name}_{w.name.split('.')[0]}"
        w.parent = b; w.matrix_parent_inverse = b.matrix_world.inverted()
    for o in parts:
        md = o.modifiers.new("bev", "BEVEL"); md.width = 0.01; md.segments = 2; md.limit_method = "ANGLE"
    return mx - mn

from mathutils import Matrix
def Matrix_scale(s): return Matrix.Scale(s, 4)
def Matrix_translate(v): return Matrix.Translation(v)

def rocket(b):
    """booster strapped behind the seat: orange tube, cream nose, yellow fins, blush flame cone."""
    bpy.context.view_layer.update()
    pts = [b.matrix_world @ Vector(c) for c in b.bound_box]
    ymax = max(p.y for p in pts); zmax = max(p.z for p in pts)
    parts = []
    def add(op, m, **kw):
        op(**kw); o = bpy.context.active_object; o.data.materials.append(kitmat.mat(m))
        for p in o.data.polygons: p.use_smooth = True
        parts.append(o); return o
    y0 = ymax - 0.42; z0 = zmax * 0.78 + 0.08
    fwd, back = (math.radians(90), 0, 0), (math.radians(-90), 0, 0)      # cone tip toward -Y (front) / +Y (rear)
    add(bpy.ops.mesh.primitive_cylinder_add, "orange", radius=0.17, depth=0.75, location=(0, y0, z0), rotation=fwd, vertices=24)
    add(bpy.ops.mesh.primitive_cone_add, "cream", radius1=0.17, radius2=0.0, depth=0.3, location=(0, y0 - 0.52, z0), rotation=fwd, vertices=24)
    add(bpy.ops.mesh.primitive_cone_add, "navylt", radius1=0.13, radius2=0.17, depth=0.12, location=(0, y0 + 0.43, z0), rotation=back, vertices=24)
    add(bpy.ops.mesh.primitive_cone_add, "yellow", radius1=0.12, radius2=0.02, depth=0.32, location=(0, y0 + 0.65, z0), rotation=back, vertices=20)
    add(bpy.ops.mesh.primitive_cylinder_add, "navy", radius=0.05, depth=z0 - zmax * 0.55, location=(0, y0, (z0 + zmax * 0.55) / 2), vertices=12)
    for a in (0, 120, 240):
        r = math.radians(a)
        f = add(bpy.ops.mesh.primitive_cube_add, "yellow", size=1, location=(0.2 * math.sin(r), y0 + 0.24, z0 + 0.2 * math.cos(r)))
        f.scale = (0.03, 0.22, 0.14); f.rotation_euler = (0, -r, 0)
    for o in parts:
        md = o.modifiers.new("bev", "BEVEL"); md.width = 0.02; md.segments = 3
    bpy.ops.object.select_all(action="DESELECT")
    for o in parts: o.select_set(True)
    b.select_set(True); bpy.context.view_layer.objects.active = b
    bpy.ops.object.join()

SRC = {"go_kart": f"{CAR}/kart-oopi.glb", "monster_truck": f"{TOY}/vehicle-monster-truck.glb", "rocket_cart": f"{CAR}/kart-oozi.glb"}
report, layout = [], {"go_kart": -3.0, "monster_truck": 0.0, "rocket_cart": 3.0}
for name, path in SRC.items():
    b, wheels = load(path, name)
    rep = paint(name, b, wheels)
    dims = normalise(name, b, wheels)
    if name == "rocket_cart": rocket(b)
    report.append(f"{name}: {dims.x:.2f} x {dims.y:.2f} x {dims.z:.2f} m, parts {1 + len(wheels)}, paint {rep}")
    bpy.ops.object.select_all(action="DESELECT")
    b.select_set(True)
    for w in b.children: w.select_set(True)
    bpy.context.view_layer.objects.active = b
    bpy.ops.export_scene.fbx(filepath=f"{OUT}/{name}.fbx", use_selection=True, apply_scale_options="FBX_SCALE_UNITS",
                             axis_forward="-Z", axis_up="Y", object_types={"MESH"}, use_mesh_modifiers=True)
    bpy.ops.export_scene.gltf(filepath=f"{OUT}/{name}.glb", use_selection=True, export_format="GLB", export_apply=True)
    b.location.x = layout[name]
bpy.ops.wm.save_as_mainfile(filepath=f"{OUT}/vehicles.blend")
open(f"{OUT}/vehicles_report.txt", "w").write("\n".join(report) + "\n")
print("\n".join(report))
