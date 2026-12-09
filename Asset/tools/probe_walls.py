import bpy, sys
bpy.ops.wm.open_mainfile(filepath=sys.argv[-1])
for o in sorted(bpy.context.scene.objects, key=lambda x:x.name):
    if o.type not in {"MESH","EMPTY"}: continue
    n=o.name.lower()
    if any(k in n for k in ["wall","floor","ceiling","window","door","front","back","side","frame","room"]):
        b=o.matrix_world.translation
        d=o.dimensions
        print("OBJ %s type=%s loc=(%.2f,%.2f,%.2f) dim=(%.2f,%.2f,%.2f)"%(o.name,o.type,b.x,b.y,b.z,d.x,d.y,d.z))
