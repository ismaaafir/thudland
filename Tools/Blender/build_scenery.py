"""Thudland maps: static scenery pieces from CC0 Kenney kits, repainted onto the shared material set, one FBX each.
Usage: python3 build_scenery.py -- <outdir>"""
import bpy, sys, os
from mathutils import Vector, Matrix
sys.path.insert(0, "/home/claude/thud")
import kitmat
OUT = sys.argv[sys.argv.index("--") + 1]; os.makedirs(OUT, exist_ok=True)
K = "/home/claude/dl/kenney"
NK = f"{K}/x_Nature_Kit_2.1/Models/GLTF format"
import glob
def nk(name):
    hits = glob.glob(f"{K}/x_Nature_Kit_2.1/**/{name}.glb", recursive=True)
    return hits[0] if hits else None
HO = f"{K}/x_kenney_holiday-kit/Models/GLB format"
SU = f"{K}/x_kenney_city-kit-suburban_2.0/Models/GLB format"
CA = f"{K}/x_kenney_car-kit_3.1/Models/GLB format"
PL = f"{K}/x_kenney_platformer-kit_4.1/Models/GLB format"

# name: (source path, largest side m, paint override)
P = {
    # shared nature
    "sc_tree_round": (nk("tree_default"), 4.2, {"sky": "leaf"}), "sc_tree_oak": (nk("tree_oak"), 4.8, {"sky": "leafdk"}), "sc_tree_fat": (nk("tree_fat"), 4.0, {"sky": "grass"}),
    "sc_bush": (nk("plant_bushLarge"), 1.6, {"sky": "leaf"}), "sc_bush_small": (nk("plant_bushSmall"), 0.9, {"sky": "grass"}),
    "sc_rock_large": (nk("rock_largeA"), 2.2, {"wood": "stone", "sky": "stonedk"}), "sc_rock_small": (nk("rock_smallA"), 0.8, {"wood": "stone", "sky": "stonedk"}), "sc_stump": (nk("stump_round"), 0.9, {}),
    "sc_flowers": (nk("flower_yellowA"), 0.5, {"sky": "leaf", "wood": "yellow"}), "sc_flowers_red": (nk("flower_redA"), 0.5, {"sky": "leaf", "wood": "blush"}),
    "sc_grass": (nk("grass_large"), 0.7, {"sky": "grass"}), "sc_log_stack": (nk("log_stackLarge"), 2.2, {}),
    # farm
    "sc_fence": (nk("fence_simple"), 2.0, {}), "sc_fence_gate": (nk("fence_gate"), 2.0, {}),
    "sc_corn": (nk("crops_cornStageD"), 1.8, {"sky": "leaf", "creamdk": "yellowdk"}), "sc_wheat": (nk("crops_wheatStageB"), 1.0, {"cream": "yellowdk", "snow": "yellow"}),
    "sc_pumpkin": (nk("crop_pumpkin"), 0.7, {"wood": "orange", "sky": "leaf"}), "sc_dirt_row": (nk("crops_dirtDoubleRow"), 2.0, {}),
    "sc_tractor": (f"{CA}/tractor.glb", 3.0, {"stonedk": "navy", "stone": "cream", "snow": "cream"}),
    "sc_tent": (nk("tent_detailedOpen"), 2.6, {}), "sc_campfire": (nk("campfire_stones"), 1.0, {"snow": "stone"}),
    # beach
    "sc_palm": (nk("tree_palmTall"), 6.0, {"sky": "leaf"}), "sc_palm_bend": (nk("tree_palmBend"), 5.5, {"sky": "leaf"}), "sc_palm_short": (nk("tree_palmShort"), 3.6, {"sky": "grass"}),
    # snow
    "sc_pine_snow_a": (f"{HO}/tree-snow-a.glb", 4.6, {"stone": "leafdk"}), "sc_pine_snow_b": (f"{HO}/tree-snow-b.glb", 3.8, {"stone": "leafdk"}),
    "sc_snowman": (f"{HO}/snowman-hat.glb", 1.8, {}), "sc_sled": (f"{HO}/sled.glb", 1.4, {}), "sc_lantern": (f"{HO}/lantern.glb", 1.2, {"stonedk": "navy"}),
    "sc_bench": (f"{HO}/bench.glb", 1.8, {"stone": "navylt", "stonedk": "navy"}), "sc_rocks_snow": (f"{HO}/rocks-large.glb", 1.6, {}),
    "sc_tree_decorated": (f"{HO}/tree-decorated-snow.glb", 4.0, {"stone": "leafdk"}),
    # town houses (suburban kit) — repainted per map at runtime in Unity via material swaps; base paint here
    "sc_house_a": (f"{SU}/building-type-a.glb", 7.0, {"stonedk": "cream", "leaf": "teal", "leafdk": "tealdk"}), "sc_house_b": (f"{SU}/building-type-c.glb", 7.0, {"stonedk": "creamdk", "leaf": "orange", "leafdk": "warm"}),
    "sc_house_c": (f"{SU}/building-type-h.glb", 7.0, {"stonedk": "cream", "leaf": "yellowdk", "leafdk": "yellow"}), "sc_house_d": (f"{SU}/building-type-m.glb", 7.0, {"stonedk": "creamdk", "leaf": "teal", "leafdk": "tealdk"}),
    "sc_planter": (f"{SU}/planter.glb", 1.4, {"stonedk": "creamdk"}), "sc_town_fence": (f"{SU}/fence-1x3.glb", 3.0, {}),
}

bpy.ops.wm.read_factory_settings(use_empty=True)
rep = []
for name, (src, size, ov) in P.items():
    if not src or not os.path.exists(src): rep.append(f"{name}: MISSING {src}"); continue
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
    s = size / max(ob.dimensions); ob.scale = (s, s, s); bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    pts = [ob.matrix_world @ Vector(c) for c in ob.bound_box]
    ctr = Vector((sum(p.x for p in pts) / 8, sum(p.y for p in pts) / 8, min(p.z for p in pts)))
    ob.data.transform(Matrix.Translation(-ctr)); ob.location = (0, 0, 0)
    md = ob.modifiers.new("tri", "TRIANGULATE")
    bpy.ops.export_scene.fbx(filepath=f"{OUT}/{name}.fbx", use_selection=True, apply_scale_options="FBX_SCALE_UNITS",
                             axis_forward="-Z", axis_up="Y", object_types={"MESH"}, use_mesh_modifiers=True)
    rep.append(f"{name}: {os.path.basename(src)} {len(ob.data.polygons)}f -> {counts}")
    bpy.data.objects.remove(ob)
print("\n".join(rep))
