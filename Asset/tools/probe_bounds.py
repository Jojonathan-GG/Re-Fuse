import bpy, sys
from mathutils import Vector
bpy.ops.wm.open_mainfile(filepath=sys.argv[-1])
dg=bpy.context.evaluated_depsgraph_get()
def bounds(objs):
    mn=Vector((1e9,1e9,1e9)); mx=Vector((-1e9,-1e9,-1e9))
    for o in objs:
        if o.type!='MESH': continue
        oe=o.evaluated_get(dg)
        for c in oe.bound_box:
            w=oe.matrix_world @ Vector(c)
            mn.x=min(mn.x,w.x); mn.y=min(mn.y,w.y); mn.z=min(mn.z,w.z)
            mx.x=max(mx.x,w.x); mx.y=max(mx.y,w.y); mx.z=max(mx.z,w.z)
    return mn,mx
allm=[o for o in bpy.context.scene.objects if o.type=='MESH']
mn,mx=bounds(allm)
print("SCENE_BLENDER min=(%.3f,%.3f,%.3f) max=(%.3f,%.3f,%.3f)"%(mn.x,mn.y,mn.z,mx.x,mx.y,mx.z))
# Unity mapping x,z,-y
print("SCENE_UNITY min=(%.3f,%.3f,%.3f) max=(%.3f,%.3f,%.3f)"%(mn.x,mn.z,-mx.y,mx.x,mx.z,-mn.y))
for name in ["Laptop_Root","Bottom_Cover","Battery","RAM_1","RAM_2","Top_Case","Monitor","PC_Root","Side_Panel_L","Screw_panel_01"]:
    o=bpy.data.objects.get(name)
    if not o: continue
    if o.type=='MESH':
        mn,mx=bounds([o]); print("MESH %s blender_min=(%.3f,%.3f,%.3f) blender_max=(%.3f,%.3f,%.3f) unity_min=(%.3f,%.3f,%.3f) unity_max=(%.3f,%.3f,%.3f)"%(name,mn.x,mn.y,mn.z,mx.x,mx.y,mx.z,mn.x,mn.z,-mx.y,mx.x,mx.z,-mn.y))
    else:
        b=o.matrix_world.translation
        print("NODE %s loc=(%.3f,%.3f,%.3f)"%(name,b.x,b.y,b.z))
