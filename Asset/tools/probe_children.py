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
for rootname in ["Side_Panel_L","Bottom_Cover","Battery","RAM_1","RAM_2"]:
    root=bpy.data.objects.get(rootname)
    if not root: continue
    print("---",rootname,"---")
    for o in [root]+list(root.children_recursive):
        if o.type!='MESH': 
            print("  empty",o.name,"loc",tuple(round(v,3) for v in o.matrix_world.translation)); continue
        mn,mx=wb(o)
        print("  mesh %-32s min=(%.3f,%.3f,%.3f) max=(%.3f,%.3f,%.3f)"%(o.name,mn.x,mn.y,mn.z,mx.x,mx.y,mx.z))
