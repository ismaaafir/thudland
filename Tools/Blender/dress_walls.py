"""Puts framed windows on every bare wall of the houses, the barn and the beach hut, so no side of a building is blank.
Finds flat, empty wall patches by casting rays at each side. Reads and writes the scenery FBX in place (run once on
undressed files). Usage: python3 dress_walls.py -- <in dir> <out dir>"""
import bpy, importlib, math, os, sys
from mathutils import Vector, Matrix
sys.path.insert(0, "/home/claude/thud")
import kitmat
IN, OUT = sys.argv[sys.argv.index("--") + 1:][:2]; os.makedirs(OUT, exist_ok=True)
M = kitmat.mat
# piece: (wall material, window width, height, row centre heights, side kinds)
JOBS = {"sc_house_a": ("snow", 0.85, 0.95), "sc_house_b": ("snow", 0.85, 0.95), "sc_house_c": ("snow", 0.85, 0.95), "sc_house_d": ("snow", 0.85, 0.95),
        "sc_barn": ("blush", 1.0, 1.0), "sc_beach_hut": (None, 0.62, 0.62)}

def base(m): return m.name.split(".")[0].replace("K_", "") if m else ""

def box(size, loc, m, bevel=0.0):
    bpy.ops.mesh.primitive_cube_add(size=1, location=(0, 0, 0)); o = bpy.context.active_object
    o.data.transform(Matrix.Diagonal((*size, 1))); o.data.transform(Matrix.Translation(loc)); o.data.materials.append(m)
    if bevel:
        md = o.modifiers.new("b", "BEVEL"); md.width = bevel; md.segments = 2; bpy.ops.object.modifier_apply(modifier="b")
    return o

def ball(r, loc, m):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=r, location=(0, 0, 0)); o = bpy.context.active_object
    o.data.transform(Matrix.Translation(loc)); o.data.materials.append(m)
    for p in o.data.polygons: p.use_smooth = True
    return o

def window(w, h, kind):
    """Window in the XZ plane, centred on the origin, facing -Y."""
    f = 0.09; frame = M("cream"); p = []
    if kind == "sc_barn":
        p = [box((w, 0.07, h), (0, -0.03, 0), M("wooddk")), box((w + 0.2, 0.1, 0.13), (0, -0.05, h / 2), frame, 0.015), box((w + 0.2, 0.1, 0.13), (0, -0.05, -h / 2), frame, 0.015),
             box((0.13, 0.1, h), (-w / 2, -0.05, 0), frame, 0.015), box((0.13, 0.1, h), (w / 2, -0.05, 0), frame, 0.015)]
        for a in (1, -1):
            b = box((0.1, 0.05, math.hypot(w, h) - 0.1), (0, 0, 0), frame); b.data.transform(Matrix.Translation((0, -0.07, 0)) @ Matrix.Rotation(a * math.atan2(w, h), 4, "Y")); p.append(b)
        return p
    p = [box((w, 0.04, h), (0, -0.015, 0), M("sky")), box((w + f, 0.09, f), (0, -0.04, h / 2), frame, 0.015), box((f, 0.09, h), (-w / 2, -0.04, 0), frame, 0.015), box((f, 0.09, h), (w / 2, -0.04, 0), frame, 0.015),
         box((0.045, 0.05, h), (0, -0.04, 0), frame), box((w, 0.05, 0.045), (0, -0.04, 0), frame), box((w + 0.28, 0.2, 0.09), (0, -0.09, -h / 2), frame, 0.02)]
    if kind == "sc_beach_hut": return p
    for s in (-1, 1):       # shutters
        x = s * (w / 2 + 0.2); p.append(box((0.26, 0.06, h + 0.04), (x, -0.03, 0), M("navylt"), 0.015))
        for k in range(5): p.append(box((0.19, 0.035, 0.05), (x, -0.065, -h / 2 + (k + 0.6) * h / 5), M("navy")))
    p.append(box((w - 0.02, 0.2, 0.17), (0, -0.16, -h / 2 + 0.03), M("wood"), 0.02))       # flower box
    for k in range(5): p.append(ball(0.1, (-w * 0.38 + k * w * 0.19, -0.17, -h / 2 + 0.15), M("leaf")))
    for k in range(4): p.append(ball(0.055, (-w * 0.3 + k * w * 0.2, -0.24, -h / 2 + 0.21), M("orange" if k % 2 else "yellow")))
    return p

for name, (wall, w, h) in JOBS.items():
    bpy.ops.wm.read_factory_settings(use_empty=True); importlib.reload(kitmat); M = kitmat.mat      # the material cache dies with the file
    bpy.ops.import_scene.fbx(filepath=f"{IN}/{name}.fbx")
    ob = [o for o in bpy.context.scene.objects if o.type == "MESH"][0]
    bpy.ops.object.select_all(action="DESELECT"); ob.select_set(True); bpy.context.view_layer.objects.active = ob
    if ob.parent: ob.parent = None
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    if wall == "snow":       # the repaint left grey triangles in some white walls: make every upright grey patch wall again
        idx = {base(sl.material): i for i, sl in enumerate(ob.material_slots)}
        for f in ob.data.polygons:
            if base(ob.material_slots[f.material_index].material) in ("stone", "creamdk", "cream") and abs(f.normal.z) < 0.15 and f.area > 0.35 and f.center.z > 0.5: f.material_index = idx["snow"]
        ob.data.update(); bpy.context.view_layer.update()
    dg = bpy.context.evaluated_depsgraph_get(); ev = ob.evaluated_get(dg); me = ev.data
    lo = [min(v.co[i] for v in me.vertices) for i in range(3)]; hi = [max(v.co[i] for v in me.vertices) for i in range(3)]
    parts, log = [], []
    for side in range(4):
        ang = side * math.pi / 2; R = Matrix.Rotation(ang, 4, "Z")       # looking along R*(+Y) at the wall that faces R*(-Y)
        fwd = R @ Vector((0, 1, 0)); right = R @ Vector((1, 0, 0)); half = (hi[0] - lo[0] if side % 2 == 0 else hi[1] - lo[1]) / 2; mid = Vector(((lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2, 0))
        taken = []
        need_w = (w + (0.75 if name.startswith("sc_house") else 0.35)) / 2; need_h = h / 2 + 0.22
        def probe(u, z):
            ok, p, n, i = ev.ray_cast(mid + right * u + Vector((0, 0, z)) - fwd * 12, fwd)
            return (None if not ok else ((p - mid).dot(fwd), n.dot(fwd), base(ob.material_slots[me.polygons[i].material_index].material)))
        zs = [1.35, 1.6, 2.6, 2.9, 3.6, 4.2] if name != "sc_beach_hut" else [1.25]
        for z in zs:
            cand = []
            u = -half
            while u <= half:
                pts = [probe(u + a * need_w, z + b * need_h) for a in (-1, -0.5, 0, 0.5, 1) for b in (-1, -0.5, 0, 0.5, 1)]
                if all(q is not None for q in pts):
                    d = [q[0] for q in pts]
                    if max(d) - min(d) < 0.03 and all(q[1] < -0.97 for q in pts) and all((q[2] == wall) if wall else (q[2] in ("teal", "cream")) for q in pts): cand.append((u, d[12]))
                u += 0.05
            # spread over each free stretch: one in the middle, or two or three when there is room
            runs = []
            for c in cand:
                if runs and c[0] - runs[-1][-1][0] < 0.08 and abs(c[1] - runs[-1][-1][1]) < 0.03: runs[-1].append(c)
                else: runs.append([c])
            for run in runs:
                a, b = run[0][0], run[-1][0]; n = 1 + int((b - a) // (2 * need_w + 0.55)) if name != "sc_beach_hut" else 1; n = min(n, 3)
                for k in range(n):
                    uu = (a + b) / 2 if n == 1 else a + (b - a) * (k + 0.5) / n
                    if any(abs(uu - tu) < 2 * need_w and abs(z - tz) < 2 * need_h for tu, tz in taken): continue
                    taken.append((uu, z)); depth = run[len(run) // 2][1]
                    at = mid + right * uu + Vector((0, 0, z)) + fwd * depth
                    for q in window(w, h, name): q.data.transform(Matrix.Translation(at) @ R); parts.append(q)
        log.append(len(taken))
    if name == "sc_beach_hut":       # close the open gables under the roof
        for y in (-1.04, 1.04):
            me2 = bpy.data.meshes.new("g"); me2.from_pydata([(-1.08, y, 2.14), (1.08, y, 2.14), (0, y, 2.86), (-1.08, y * 0.93, 2.14), (1.08, y * 0.93, 2.14), (0, y * 0.93, 2.86)], [], [(0, 1, 2), (5, 4, 3), (0, 3, 4, 1), (1, 4, 5, 2), (2, 5, 3, 0)] if y < 0 else [(2, 1, 0), (3, 4, 5), (1, 4, 3, 0), (2, 5, 4, 1), (0, 3, 5, 2)])
            g = bpy.data.objects.new("g", me2); bpy.context.scene.collection.objects.link(g); me2.materials.append(M("teal")); parts.append(g)
    bpy.ops.object.select_all(action="DESELECT")
    for q in parts: q.select_set(True)
    ob.select_set(True); bpy.context.view_layer.objects.active = ob
    if parts: bpy.ops.object.join()
    ob.name = name; ob.data.name = name
    # joined materials keep the set names once
    md = ob.modifiers.new("tri", "TRIANGULATE")
    bpy.ops.export_scene.fbx(filepath=f"{OUT}/{name}.fbx", use_selection=True, apply_scale_options="FBX_SCALE_UNITS", axis_forward="-Z", axis_up="Y", object_types={"MESH"}, use_mesh_modifiers=True)
    print("DRESSED", name, "windows per side", log, "faces", len(ob.data.polygons))
