import bpy, sys
bpy.ops.wm.open_mainfile(filepath=sys.argv[-1])
for n in ["Shutter_Blind","Curtain","Window","WindowFrame","Desk_Top","Cutting_Mat","Cash_Register","Retro_PC"]:
    o=bpy.data.objects.get(n)
    if not o:
        print("MISS",n); continue
    b=o.matrix_world.translation; d=o.dimensions
    print("OBJ",n,o.type,"loc=(%.3f,%.3f,%.3f)"%(b.x,b.y,b.z),"dim=(%.3f,%.3f,%.3f)"%(d.x,d.y,d.z))
    for slot in getattr(o,"material_slots",[]):
        m=slot.material
        if m:
            print("  MAT",m.name,tuple(round(v,3) for v in m.diffuse_color))
