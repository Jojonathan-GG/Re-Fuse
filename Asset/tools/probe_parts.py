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
for name in ["Side_Panel_L","Screw_panel_01","Screw_panel_02","RAM_1","RAM_2","PC_Root","Case","Chassis","Frame","Bottom_Cover","Battery"]:
    o=bpy.data.objects.get(name)
    if not o: continue
    mn,mx=wb(o)
    print("%s type=%s loc=(%.3f,%.3f,%.3f) min=(%.3f,%.3f,%.3f) max=(%.3f,%.3f,%.3f)"%(name,o.type,o.matrix_world.translation.x,o.matrix_world.translation.y,o.matrix_world.translation.z,mn.x,mn.y,mn.z,mx.x,mx.y,mx.z))
