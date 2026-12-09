import bpy, sys
from mathutils import Vector
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=sys.argv[-1])
objs=[o for o in bpy.context.scene.objects if o.type=="MESH"]
mn=Vector((1e9,1e9,1e9)); mx=Vector((-1e9,-1e9,-1e9))
for o in objs:
    for c in o.bound_box:
        w=o.matrix_world @ Vector(c)
        mn.x=min(mn.x,w.x); mn.y=min(mn.y,w.y); mn.z=min(mn.z,w.z)
        mx.x=max(mx.x,w.x); mx.y=max(mx.y,w.y); mx.z=max(mx.z,w.z)
print("BOUNDS blender min=(%.3f,%.3f,%.3f) max=(%.3f,%.3f,%.3f) size=(%.3f,%.3f,%.3f)"%(mn.x,mn.y,mn.z,mx.x,mx.y,mx.z,mx.x-mn.x,mx.y-mn.y,mx.z-mn.z))
print("UNITY min=(%.3f,%.3f,%.3f) max=(%.3f,%.3f,%.3f) size=(%.3f,%.3f,%.3f)"%(mn.x,mn.z,-mx.y,mx.x,mx.z,-mn.y,mx.x-mn.x,mx.z-mn.z,mx.y-mn.y))
for n in ["Side_Panel_L","Screw_panel_01","Screw_panel_02","RAM_1","RAM_2"]:
    o=bpy.data.objects.get(n)
    if o:
        print("NODE",n,"type",o.type,"world",tuple(round(v,3) for v in o.matrix_world.translation))
