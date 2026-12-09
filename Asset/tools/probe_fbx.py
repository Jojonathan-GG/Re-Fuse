import bpy, sys
from mathutils import Vector
path=sys.argv[-1]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=path)
objs=[o for o in bpy.context.scene.objects if o.type=='MESH']
mn=Vector((1e9,1e9,1e9)); mx=Vector((-1e9,-1e9,-1e9))
for o in objs:
    for c in o.bound_box:
        w=o.matrix_world @ Vector(c)
        mn.x=min(mn.x,w.x); mn.y=min(mn.y,w.y); mn.z=min(mn.z,w.z)
        mx.x=max(mx.x,w.x); mx.y=max(mx.y,w.y); mx.z=max(mx.z,w.z)
print("FBX_BOUNDS min=(%.3f,%.3f,%.3f) max=(%.3f,%.3f,%.3f) size=(%.3f,%.3f,%.3f)"%(mn.x,mn.y,mn.z,mx.x,mx.y,mx.z,mx.x-mn.x,mx.y-mn.y,mx.z-mn.z))
names=[o.name for o in bpy.context.scene.objects]
print("COUNT",len(names))
for n in sorted(names):
    if any(k in n for k in ["Screw","Cover","Battery","RAM","Dust","Side_Panel","Laptop","PC","Cutting","Register","Retro","Shutter","Window"]):
        print("NODE",n)
