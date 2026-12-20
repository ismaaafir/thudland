"""CC0 kit props repainted onto the shared material set (kitmat), bevelled, exported one FBX each.
Usage: python3 build_props.py -- <outdir>"""
import bpy, sys, os
from mathutils import Vector
sys.path.insert(0, "/home/claude/thud")
import kitmat
OUT = sys.argv[sys.argv.index("--") + 1]; os.makedirs(OUT, exist_ok=True)
K = "/home/claude/dl/kenney"
PL, MG, HO = f"{K}/x_kenney_platformer-kit_4.1/Models/GLB format", f"{K}/x_kenney_minigolf-kit_0/Models/GLB format", f"{K}/x_kenney_holiday-kit/Models/GLB format"
# name: (source glb, longest side in metres, paint override)
PROPS = {
    "crate": (f"{PL}/crate.glb", 0.6, {}), "barrel": (f"{PL}/barrel.glb", 0.75, {}),
    "trampoline": (f"{PL}/spring.glb", 0.9, {"blush": "teal", "stone": "cream", "stonedk": "navy"}),
    "tree": (f"{PL}/tree.glb", 2.6, {}), "tree_pine_snow": (f"{PL}/tree-pine-snow.glb", 2.6, {"stone": "leafdk"}),
    "present": (f"{HO}/present-a-round.glb", 0.5, {"blush": "orange", "stone": "teal", "snow": "tealdk"}),
}
bpy.ops.wm.read_factory_settings(use_empty=True)
rep = []
for name, (src, size, ov) in PROPS.items():
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=src)
    new = [o for o in bpy.data.objects if o not in before]
    meshes = [o for o in new if o.type == "MESH"]; others = [o.name for o in new if o.type != "MESH"]
    for o in meshes:
        mw = o.matrix_world.copy(); o.parent = None; o.matrix_world = mw
    for n in others: bpy.data.objects.remove(bpy.data.objects[n])
    bpy.ops.object.select_all(action="DESELECT")
    for o in meshes: o.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    if len(meshes) > 1: bpy.ops.object.join()
    ob = bpy.context.active_object; ob.name = name; ob.data.name = name
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    counts = kitmat.remap(ob, override=ov)
    s = size / max(ob.dimensions); ob.scale = (s, s, s); bpy.ops.object.transform_apply(scale=True)
    pts = [ob.matrix_world @ Vector(c) for c in ob.bound_box]
    ctr = Vector((sum(p.x for p in pts) / 8, sum(p.y for p in pts) / 8, min(p.z for p in pts)))
    ob.data.transform(__import__("mathutils").Matrix.Translation(-ctr)); ob.location = (0, 0, 0)
    if name != "ramp":   # bevel on the ramp's large n-gons made self-intersecting polygons in Unity
        md = ob.modifiers.new("bev", "BEVEL"); md.width = 0.01; md.segments = 2; md.limit_method = "ANGLE"
    md = ob.modifiers.new("tri", "TRIANGULATE")
    bpy.ops.export_scene.fbx(filepath=f"{OUT}/{name}.fbx", use_selection=True, apply_scale_options="FBX_SCALE_UNITS",
                             axis_forward="-Z", axis_up="Y", object_types={"MESH"}, use_mesh_modifiers=True)
    rep.append(f"{name}: {os.path.basename(src)} -> {counts}")
    ob.select_set(False); ob.location.x = len(rep) * 3.0
bpy.ops.wm.save_as_mainfile(filepath=f"{OUT}/props.blend")
print("\n".join(rep))
