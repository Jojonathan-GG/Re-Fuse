import bpy, sys
bpy.ops.wm.open_mainfile(filepath=sys.argv[-1])
def show(name):
    o=bpy.data.objects.get(name)
    if not o: print("MISS",name); return
    print("NODE",name,"parent=",o.parent.name if o.parent else None,"children=",[c.name for c in o.children][:12])
for n in ["Cover_Plate","Cover_Lip","Bottom_Cover","Battery_Pack","Battery","RAM_PCB","RAM_1","RAM_2","Screw_cover_01","Top_Case","Screw_panel_01","Side_Panel_L","Panel_Glass","Panel_Frame_T","Case_Frame"]:
    show(n)
