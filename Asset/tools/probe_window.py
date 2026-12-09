import bpy, sys
from mathutils import Vector
bpy.ops.wm.open_mainfile(filepath=sys.argv[-1])
dg=bpy.context.evaluated_depsgraph_get()
def wb(o):
    mn=Vector((1e9,1e9,1e9)); mx=Vector((-1e9,-1e9,-1e9))
    oe=o.evaluated_get(dg)
    for c in oe.bound_box:
        w=oe.matrix_world @ Vector(c)
        mn.x=min(mn.x,w.x); mn.y=min(mn.y,w.y); mn.z=min(mn.z,w.z)
        mx.x=max(mx.x,w.x); mx.y=max(mx.y,w.y); mx.z=max(mx.z,w.z)
    return mn,mx
keys=["back","window","frame","wall","shutter","blind","slat","roll","cord","laptop_service","cutting_mat"]
for o in sorted(bpy.context.scene.objects, key=lambda x:x.name):
    n=o.name.lower()
    if not any(k in n for k in keys): continue
    if o.type!='MESH': 
        print("EMPTY %s loc=(%.3f,%.3f,%.3f)"%(o.name,o.matrix_world.translation.x,o.matrix_world.translation.y,o.matrix_world.translation.z)); continue
    mn,mx=wb(o)
    print("MESH %-32s min=(%.3f,%.3f,%.3f) max=(%.3f,%.3f,%.3f) dim=(%.3f,%.3f,%.3f)"%(o.name,mn.x,mn.y,mn.z,mx.x,mx.y,mx.z,mx.x-mn.x,mx.y-mn.y,mx.z-mn.z))
