import bpy, sys
bpy.ops.wm.open_mainfile(filepath=sys.argv[-1])
seen={}
for o in bpy.context.scene.objects:
    if o.type!='MESH': continue
    n=o.name.lower()
    if not any(k in n for k in ["shutter","wall","back_lower","wall_top","wall_left","wall_right"]): continue
    for s in o.material_slots:
        m=s.material
        if not m: continue
        c=m.diffuse_color
        key=(m.name, tuple(round(v,4) for v in c))
        if key not in seen:
            seen[key]=[]
        seen[key].append(o.name)
for (name,c),objs in seen.items():
    print("MAT %s color=%s objs=%s"%(name,c,",".join(objs[:5])))
