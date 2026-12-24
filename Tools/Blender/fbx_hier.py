"""FBX export for models whose parts are parented to other parts (Thud, the animals).

Blender's `bake_space_transform` only converts the first parented level correctly: deeper parts are rotated again for
every level, so heads and limbs land in the wrong place. Here the Z-up to Y-up conversion is done by hand (mesh data and
every local matrix), the root is pre-rotated so the exporter's own axis conversion cancels out, and nothing is baked.
Result in Unity: every node has identity rotation, Y up, front along the same axis as the flat models."""
import bpy, math
from mathutils import Matrix

C = Matrix.Rotation(math.radians(-90), 4, "X")      # Blender Z-up -> Y-up (front -Y -> +Z)

def export(root, path, scale_options="FBX_SCALE_ALL", **kw):
    obs = [root] + list(root.children_recursive)
    keep_sel = [o for o in bpy.context.selected_objects]
    saved = {o: (o.matrix_basis.copy(), o.matrix_parent_inverse.copy(), o.data) for o in obs}
    bpy.context.view_layer.update()
    local = {o: (o.parent.matrix_world.inverted() @ o.matrix_world if o.parent else o.matrix_world.copy()) for o in obs}
    try:
        for o in obs:
            if o.type == "MESH":
                o.data = o.data.copy(); o.data.transform(C); o.data.update()
            o.matrix_parent_inverse = Matrix.Identity(4)
            o.matrix_basis = C.inverted() if o is root else C @ local[o] @ C.inverted()
        bpy.context.view_layer.update()
        bpy.ops.object.select_all(action="DESELECT")
        for o in obs: o.select_set(True)
        bpy.context.view_layer.objects.active = root
        bpy.ops.export_scene.fbx(filepath=path, use_selection=True, apply_scale_options=scale_options,
                                 axis_forward="-Z", axis_up="Y", bake_space_transform=False, mesh_smooth_type="FACE", **kw)
    finally:
        for o, (b, pi, d) in saved.items():
            if o.type == "MESH":
                tmp = o.data; o.data = d; bpy.data.meshes.remove(tmp)
            o.matrix_basis = b; o.matrix_parent_inverse = pi
        bpy.context.view_layer.update()
        bpy.ops.object.select_all(action="DESELECT")
        for o in keep_sel: o.select_set(True)
