import bpy, sys
bpy.ops.wm.open_mainfile(filepath=sys.argv[-1])
for name in ["wall","wood","Shutter_Slat","pink","peach","floor"]:
    m=bpy.data.materials.get(name)
    if not m:
        print("MISS",name); continue
    print("MAT",name,"diffuse",tuple(round(v,4) for v in m.diffuse_color),"use_nodes",m.use_nodes)
    if m.use_nodes:
        for n in m.node_tree.nodes:
            if n.type=="BSDF_PRINCIPLED":
                for inp in ["Base Color","Roughness","Metallic"]:
                    s=n.inputs.get(inp)
                    if s: print("  ",inp,tuple(round(v,4) for v in s.default_value) if hasattr(s.default_value,"__len__") else round(s.default_value,4))
