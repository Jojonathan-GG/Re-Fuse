import bpy, sys, os, json

# Usage: blender -b --factory-startup --python export_fbx.py -- <blend> <out_fbx> <out_json>
argv = sys.argv
blend, out_fbx, out_json = argv[-3], argv[-2], argv[-1]

bpy.ops.wm.open_mainfile(filepath=blend)

# Make everything visible/selectable.
for o in bpy.context.scene.objects:
    o.hide_set(False)
    o.hide_viewport = False
    o.hide_render = False

# Convert text objects to mesh so poster/sign lettering survives export.
# (Some files have no active object context, so convert individually with a temp override.)
for o in list(bpy.context.scene.objects):
    if o.type == 'FONT':
        try:
            o.select_set(True)
            bpy.context.view_layer.objects.active = o
            bpy.ops.object.convert(target='MESH')
            o.select_set(False)
        except Exception as e:
            print("TEXT_CONVERT_FAIL", o.name, e)

# Select only meshes and empties; skip cameras, lights, armatures.
for o in bpy.context.scene.objects:
    o.select_set(False)
count = 0
for o in bpy.context.scene.objects:
    if o.type in {'MESH', 'EMPTY'}:
        o.select_set(True)
        count += 1

# Material colour manifest.
mats = {}
for m in bpy.data.materials:
    col = list(m.diffuse_color)
    try:
        if m.use_nodes:
            for n in m.node_tree.nodes:
                if n.type == 'BSDF_PRINCIPLED':
                    col = list(n.inputs['Base Color'].default_value)
                    break
    except Exception:
        pass
    mats[m.name] = [round(c, 5) for c in col]

with open(out_json, 'w', encoding='utf-8') as f:
    json.dump(mats, f, indent=1)

bpy.ops.export_scene.fbx(
    filepath=out_fbx,
    use_selection=True,
    object_types={'EMPTY', 'MESH'},
    use_mesh_modifiers=True,
    bake_anim=False,
    axis_forward='-Z',
    axis_up='Y',
    global_scale=1.0,
    apply_unit_scale=True,
)
print("EXPORTED", os.path.basename(out_fbx), "objects", count, "materials", len(mats))
