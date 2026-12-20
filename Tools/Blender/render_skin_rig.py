# exec'd from build_hats.py: renders skin portraits with the style-bible light (warm key, cool rim, sky ambient)
import math
from mathutils import Vector, Euler
sc = bpy.context.scene
sc.render.engine = "CYCLES"; sc.cycles.device = "CPU"; sc.cycles.samples = 24; sc.cycles.use_denoising = True
sc.render.film_transparent = True; sc.render.threads_mode = "FIXED"; sc.render.threads = 2
sc.view_settings.view_transform = "Standard"; sc.view_settings.exposure = -1.1
sc.render.resolution_x = sc.render.resolution_y = 256
w = bpy.data.worlds.new("Sky"); sc.world = w; w.use_nodes = True
bg = w.node_tree.nodes["Background"]; bg.inputs[0].default_value = (*lin("#BFEAFF")[:3], 1); bg.inputs[1].default_value = 0.55
def area(name, loc, tgt, p, c, s, shadow=True):
    ld = bpy.data.lights.new(name, "AREA"); ld.energy = p; ld.color = c; ld.size = s; ld.use_shadow = shadow
    ob = bpy.data.objects.new(name, ld); sc.collection.objects.link(ob); ob.location = loc
    ob.rotation_euler = (Vector(tgt) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
area("Key", (-1.9, -2.4, 2.5), (0, 0, 0.9), 520, (1.0, 0.92, 0.82), 1.6)
area("Fill", (2.2, -2.0, 1.0), (0, 0, 0.8), 110, (0.95, 0.97, 1.0), 2.5)
area("Rim", (1.5, 2.2, 2.3), (0, 0, 1.0), 700, (0.72, 0.9, 1.0), 1.0, False)
O_ = bpy.data.objects
O_["UpperArm.L"].rotation_euler = Euler((0, math.radians(-48), 0)); O_["UpperArm.R"].rotation_euler = Euler((0, math.radians(48), 0))
cd = bpy.data.cameras.new("Cam"); cd.lens = 55
cam = bpy.data.objects.new("Cam", cd); sc.collection.objects.link(cam); sc.camera = cam
tgt = Vector((0, 0, 1.12)); a, e, d = math.radians(18), math.radians(6), 3.0
cam.location = tgt + Vector((d * math.sin(a) * math.cos(e), -d * math.cos(a) * math.cos(e), d * math.sin(e)))
cam.rotation_euler = (tgt - cam.location).to_track_quat("-Z", "Y").to_euler()
teal = bpy.data.materials["Thud_Teal"].node_tree.nodes["Principled BSDF"]; navy = bpy.data.materials["Thud_Navy"].node_tree.nodes["Principled BSDF"]
os.makedirs(f"{OUT}/skins", exist_ok=True)
for i, (n, h, s, b) in enumerate(SKINS):
    for hn, ob in HATS.items(): ob.hide_render = hn != h
    teal.inputs["Base Color"].default_value = lin(s); navy.inputs["Base Color"].default_value = lin(b)
    sc.render.filepath = f"{OUT}/skins/skin_{i:02d}.png"
    bpy.ops.render.render(write_still=True)
print("skins rendered", len(SKINS))
