import bpy, sys, os
sys.path.insert(0, "/home/claude/thud")
import fbx_hier
from mathutils import Vector, Matrix
OUT = "/home/claude/thud/out/hier"; os.makedirs(OUT, exist_ok=True)
def snap(objs, base=Vector((0, 0, 0))):
    d = {}
    for o in objs:
        if o.type != "MESH": continue
        vs = [o.matrix_world @ v.co - base for v in o.data.vertices]
        d[o.name] = (o.matrix_world.translation - base, Vector([min(v[i] for v in vs) for i in range(3)]), Vector([max(v[i] for v in vs) for i in range(3)]), len(vs), o.parent.name if o.parent else None, tuple(m.name for m in o.data.materials))
    return d
def check(name, src, path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=path)
    got = snap(bpy.data.objects); worst = 0
    assert set(got) == set(src), (set(src) ^ set(got))
    for k in src:
        for a, b in zip(src[k][:3], got[k][:3]): worst = max(worst, (a - b).length)
        assert src[k][4] == got[k][4], (k, src[k][4], got[k][4])
        assert src[k][5] == got[k][5], (k, src[k][5], got[k][5])
    print(f"CHECK {name}: {len(src)} parts, worst offset {worst*1000:.2f} mm")
bpy.ops.wm.open_mainfile(filepath="/home/claude/thud/out/thud.blend")
r = bpy.data.objects["Thud"]; src = snap([r] + list(r.children_recursive))
fbx_hier.export(r, f"{OUT}/thud.fbx", path_mode="COPY", embed_textures=False)
after = snap([r] + list(r.children_recursive)); assert all((after[k][1] - src[k][1]).length < 1e-6 for k in src), "restore"
check("thud", src, f"{OUT}/thud.fbx")
for a in ("Bull", "Goat", "Ostrich"):
    bpy.ops.wm.open_mainfile(filepath="/home/claude/thud/out/animals/animals.blend")
    r = bpy.data.objects[a]; r.location = (0, 0, 0); bpy.context.view_layer.update()
    src = snap([r] + list(r.children_recursive))
    fbx_hier.export(r, f"{OUT}/{a.lower()}.fbx"); check(a.lower(), src, f"{OUT}/{a.lower()}.fbx")
