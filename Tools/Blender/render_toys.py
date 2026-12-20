"""Contact sheet of the toy set under the style-bible light. Usage: python3 render_toys.py -- <toys.blend> <outdir> [res]"""
import bpy, math, sys, os
from mathutils import Vector
args = sys.argv[sys.argv.index("--") + 1:]
BLEND, OUT = args[0], args[1]; RES = int(args[2]) if len(args) > 2 else 360
os.makedirs(OUT, exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=BLEND)
sc = bpy.context.scene
def srgb2lin(c): return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4
def col(h): h = h.lstrip('#'); return tuple(srgb2lin(int(h[i:i+2], 16) / 255) for i in (0, 2, 4))
sc.render.engine = "CYCLES"; sc.cycles.device = "CPU"; sc.cycles.samples = int(os.environ.get("SPP", "24"))
sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4
sc.render.film_transparent = True; sc.render.threads_mode = "FIXED"; sc.render.threads = 2
sc.view_settings.view_transform = "Standard"; sc.view_settings.exposure = float(os.environ.get("EXPO", "-1.1"))
sc.render.resolution_x = sc.render.resolution_y = RES
sc.render.image_settings.file_format = "PNG"; sc.render.image_settings.color_mode = "RGBA"
w = bpy.data.worlds.new("Sky"); sc.world = w; w.use_nodes = True
bg = w.node_tree.nodes["Background"]; bg.inputs[0].default_value = (*col("#BFEAFF"), 1); bg.inputs[1].default_value = 0.55
toys = [o for o in bpy.data.objects if o.parent is None and (o.type == "MESH" or (o.type == "EMPTY" and o.children))]
for o in bpy.data.objects:
    if o.type == "MESH": o.hide_render = True
def show(o, v):
    o.hide_render = not v
    for c in o.children_recursive: c.hide_render = not v
def light(name, loc, tgt, p, c, s, shadow=True):
    ld = bpy.data.lights.new(name, "AREA"); ld.energy = p; ld.color = c; ld.size = s; ld.use_shadow = shadow
    ob = bpy.data.objects.new(name, ld); sc.collection.objects.link(ob); ob.location = loc
    ob.rotation_euler = (Vector(tgt) - Vector(loc)).to_track_quat("-Z", "Y").to_euler(); return ob
cd = bpy.data.cameras.new("Cam"); cd.lens = 50; cam = bpy.data.objects.new("Cam", cd); sc.collection.objects.link(cam); sc.camera = cam
L = []
for o in toys:
    show(o, True)
    o.location = (0, 0, 0); o.rotation_euler = (0, 0, math.radians(-25))
    bpy.context.view_layer.update()
    bb = [x.matrix_world @ Vector(c) for x in [o] + list(o.children_recursive) if x.type == "MESH" for c in x.bound_box]
    mn = Vector([min(v[i] for v in bb) for i in range(3)]); mx = Vector([max(v[i] for v in bb) for i in range(3)])
    ctr = (mn + mx) / 2; size = max((mx - mn).length, 0.2)
    for l in L: bpy.data.objects.remove(l)
    k = size / 1.0
    L = [light("Key", ctr + Vector((-1.9, -2.4, 2.5)) * k, ctr, 520 * k * k, (1.0, 0.92, 0.82), 1.6 * k),
         light("Fill", ctr + Vector((2.2, -2.0, 1.0)) * k, ctr, 110 * k * k, (0.95, 0.97, 1.0), 2.5 * k),
         light("Rim", ctr + Vector((1.5, 2.2, 2.3)) * k, ctr, 700 * k * k, (0.72, 0.9, 1.0), 1.0 * k, False)]
    d = size * float(os.environ.get("DIST", "1.55")); a, e = math.radians(float(os.environ.get("AZ", "20"))), math.radians(float(os.environ.get("EL", "14")))
    cam.location = ctr + Vector((d * math.sin(a) * math.cos(e), -d * math.cos(a) * math.cos(e), d * math.sin(e)))
    cam.rotation_euler = (ctr - cam.location).to_track_quat("-Z", "Y").to_euler()
    sc.render.filepath = f"{OUT}/{o.name}.png"; bpy.ops.render.render(write_still=True)
    show(o, False)
print("DONE", len(toys))
