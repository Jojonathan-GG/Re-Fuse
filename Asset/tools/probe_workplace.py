import bpy, sys
bpy.ops.wm.open_mainfile(filepath=sys.argv[-1])
objs=[o for o in bpy.context.scene.objects]
print("TOTAL", len(objs))
keys=["cut","mat","retro","pc","computer","shutter","blind","cash","register","box","delivery","window","curtain","lamp","light","desk","table","door","shelf","shel","wall","floor"]
for o in objs:
    n=o.name.lower()
    if any(k in n for k in keys):
        try:
            b=o.matrix_world.translation
            d=o.dimensions
            print("OBJ", o.name, o.type, "loc=(%.3f,%.3f,%.3f)"%(b.x,b.y,b.z), "dim=(%.3f,%.3f,%.3f)"%(d.x,d.y,d.z))
        except Exception as e:
            print("OBJ", o.name, o.type, "ERR", e)
