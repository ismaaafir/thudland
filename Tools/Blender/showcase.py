"""M1 showcase: hero + toys + CC0 kit vehicles/props on the shared material set, style-bible light.
Usage: python3 showcase.py -- <outdir> [res]   (env SPP, EXPO)"""
import bpy, math, sys, os
from mathutils import Vector, Euler
sys.path.insert(0, "/home/claude/thud")
import kitmat

args = sys.argv[sys.argv.index("--") + 1:]
OUT = args[0]; RES = int(args[1]) if len(args) > 1 else 1200
os.makedirs(OUT, exist_ok=True)
K = "/home/claude/dl/kenney"
GLB = {
    "crate": f"{K}/x_kenney_platformer-kit_4.1/Models/GLB format/crate.glb",
    "spring": f"{K}/x_kenney_platformer-kit_4.1/Models/GLB format/spring.glb",
    "barrel": f"{K}/x_kenney_platformer-kit_4.1/Models/GLB format/barrel.glb",
    "tree": f"{K}/x_kenney_platformer-kit_4.1/Models/GLB format/tree.glb",
    "ramp": f"{K}/x_kenney_minigolf-kit_0/Models/GLB format/ramp-large.glb",
    "present": f"{K}/x_kenney_holiday-kit/Models/GLB format/present-a-round.glb",
}
# target longest-side sizes in metres (hero is ~1.4 m)
SIZE = {"kart": 1.7, "truck": 2.3, "crate": 0.6, "spring": 0.7, "barrel": 0.75, "tree": 2.6, "ramp": 2.2, "present": 0.5}

bpy.ops.wm.open_mainfile(filepath="/home/claude/thud/out/thud.blend")
sc = bpy.context.scene
O = bpy.data.objects

def import_glb(key):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=GLB[key])
    new = [o for o in bpy.data.objects if o not in before]
    others = [o.name for o in new if o.type != "MESH"]
    meshes = [o for o in new if o.type == "MESH"]
    for o in meshes:                                   # bake hierarchy transforms, then join
        o.select_set(False)
    bpy.ops.object.select_all(action="DESELECT")
    for o in meshes: o.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    for o in meshes:
        mw = o.matrix_world.copy(); o.parent = None; o.matrix_world = mw
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    if len(meshes) > 1: bpy.ops.object.join()
    ob = bpy.context.active_object; ob.name = key
    for n in others:
        if n in bpy.data.objects: bpy.data.objects.remove(bpy.data.objects[n])
    counts = kitmat.remap(ob)
    d = max(ob.dimensions); s = SIZE[key] / d; ob.scale = (s, s, s)
    bpy.ops.object.transform_apply(scale=True)
    bb = [ob.matrix_world @ Vector(c) for c in ob.bound_box]
    ob.location.z -= min(v.z for v in bb)
    for p in ob.data.polygons: p.use_smooth = False
    md = ob.modifiers.new("bev", "BEVEL"); md.width = 0.012; md.segments = 2; md.limit_method = "ANGLE"
    print("KIT", key, counts)
    return ob

kit = {k: import_glb(k) for k in GLB}

def append_all(path):
    with bpy.data.libraries.load(path) as (src, dst):
        dst.objects = [n for n in src.objects]
    got = {}
    for o in dst.objects:
        if o: sc.collection.objects.link(o); got[o.name] = o
    return got
veh = append_all("/home/claude/thud/out/vehicles/vehicles.blend")
ani = append_all("/home/claude/thud/out/animals/animals.blend")
kit["truck"], kit["kart"], kit["rocket"] = veh["monster_truck"], veh["go_kart"], veh["rocket_cart"]
# toys from toys.blend
with bpy.data.libraries.load("/home/claude/thud/out/toys/toys.blend") as (src, dst):
    dst.objects = [n for n in src.objects]
toys = {}
for o in dst.objects:
    if o and o.type == "MESH":
        sc.collection.objects.link(o); toys[o.name] = o

# ---- layout (hero at origin facing -Y, camera front-left)
def place(o, x, y, z=None, rz=0, rx=0, ry=0):
    o.location.x, o.location.y = x, y
    if z is not None: o.location.z = z
    o.rotation_euler = Euler((math.radians(rx), math.radians(ry), math.radians(rz)))

O["UpperArm.L"].rotation_euler = Euler((math.radians(-20), math.radians(-150), 0))   # cheer pose
O["UpperArm.R"].rotation_euler = Euler((math.radians(10), math.radians(60), 0))
O["LowerArm.L"].rotation_euler = Euler((math.radians(-30), 0, 0))
O["Head"].rotation_euler = Euler((math.radians(-6), math.radians(8), math.radians(-12)))
O["Thud"].rotation_euler = Euler((0, 0, math.radians(-12)))

place(kit["truck"], 3.0, 2.2, rz=-150)
place(kit["kart"], -2.3, 1.0, rz=35)
place(kit["rocket"], -3.6, 2.8, rz=60)
place(ani["Bull"], 1.6, 3.4, rz=200)
place(ani["Goat"], -1.1, 2.6, rz=150)
place(ani["Ostrich"], 4.4, 0.4, rz=-120)
place(kit["ramp"], -0.2, 4.8, rz=180)
place(kit["tree"], -4.6, 5.2)
place(kit["crate"], 1.15, -0.2, rz=20)
place(kit["barrel"], -1.0, -0.6, rz=0)
place(kit["spring"], -0.3, 1.9)
place(kit["present"], 1.6, -1.0, rz=30)
place(kit["crate"].copy(), 0, 0) if False else None
# toys lying around the hero
lay = [("foam_bat", 0.55, -0.9, 90, 0, 70), ("toy_hammer", -0.6, -1.25, 90, 0, -40), ("party_bomb", 0.15, -1.55, 0, 0, 0),
       ("chicken_flail", 1.1, -1.55, 90, 0, 120), ("plunger_launcher", -1.5, -1.5, 90, 0, 20), ("spring_glove", -1.7, 0.2, 90, 0, -80),
       ("bubble_wand", 1.9, 0.3, 90, 0, 150), ("pillow_mace", -0.9, 0.9, 90, 0, 10)]
for n, x, y, rx, ry, rz in lay:
    o = toys[n]; o.location = (x, y, 0); o.rotation_euler = Euler((math.radians(rx), math.radians(ry), math.radians(rz)))
    bpy.context.view_layer.update()
    bb = [o.matrix_world @ Vector(c) for c in o.bound_box]; o.location.z -= min(v.z for v in bb)
for n in toys:
    if n not in [l[0] for l in lay]: toys[n].hide_render = True

# ---- ground: soft foam play mat (creamdk) with sky ambient
bpy.ops.mesh.primitive_plane_add(size=40, location=(0, 0, 0))
g = bpy.context.active_object; g.data.materials.append(kitmat.mat("creamdk"))
bpy.ops.mesh.primitive_cylinder_add(radius=4.6, depth=0.04, location=(0, 1.4, 0.02), vertices=64)
pad = bpy.context.active_object; pad.data.materials.append(kitmat.mat("sky"))

# ---- render + light rig (style bible)
sc.render.engine = "CYCLES"; sc.cycles.device = "CPU"; sc.cycles.samples = int(os.environ.get("SPP", "48"))
sc.cycles.use_denoising = True; sc.cycles.max_bounces = 5
sc.render.threads_mode = "FIXED"; sc.render.threads = 2
sc.view_settings.view_transform = "Standard"; sc.view_settings.exposure = float(os.environ.get("EXPO", "-1.7"))
sc.render.resolution_x = RES; sc.render.resolution_y = int(RES * 0.5625)
w = bpy.data.worlds.new("Sky"); sc.world = w; w.use_nodes = True
bg = w.node_tree.nodes["Background"]; bg.inputs[0].default_value = (*kitmat.hex2lin("#BFEAFF"), 1); bg.inputs[1].default_value = 0.6
def area(name, loc, tgt, p, c, s, shadow=True):
    ld = bpy.data.lights.new(name, "AREA"); ld.energy = p; ld.color = c; ld.size = s; ld.use_shadow = shadow
    ob = bpy.data.objects.new(name, ld); sc.collection.objects.link(ob); ob.location = loc
    ob.rotation_euler = (Vector(tgt) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
area("Key", (-5, -6, 7), (0, 0.5, 0.5), 3800, (1.0, 0.92, 0.82), 4)
area("Fill", (6, -5, 3), (0, 0.5, 0.5), 700, (0.95, 0.97, 1.0), 6)
area("Rim", (4, 6, 6), (0, 0.5, 1), 2600, (0.72, 0.9, 1.0), 3, False)
cd = bpy.data.cameras.new("Cam"); cd.lens = 32
cam = bpy.data.objects.new("Cam", cd); sc.collection.objects.link(cam); sc.camera = cam
cam.location = (-2.6, -8.6, 3.6); tgt = Vector((0.2, 1.4, 0.7))
cam.rotation_euler = (tgt - cam.location).to_track_quat("-Z", "Y").to_euler()
sc.render.filepath = f"{OUT}/showcase.png"
bpy.ops.render.render(write_still=True)
bpy.ops.wm.save_as_mainfile(filepath=f"{OUT}/showcase.blend")
print("RENDERED")
