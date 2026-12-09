import bpy, sys
bpy.ops.wm.open_mainfile(filepath=sys.argv[-1])
keys=["screw_cover","screw_panel","bottom","battery","panel","ram","dust","cover","case","lid"]
for o in bpy.context.scene.objects:
    n=o.name
    ln=n.lower()
    if any(k in ln for k in keys):
        b=o.matrix_world.translation
        d=o.dimensions
        print("OBJ", n, o.type, "loc=(%.3f,%.3f,%.3f)"%(b.x,b.y,b.z), "dim=(%.3f,%.3f,%.3f)"%(d.x,d.y,d.z))
