import bpy, sys, math
from mathutils import Vector, Euler
src, out, kind = sys.argv[-3], sys.argv[-2], sys.argv[-1]
bpy.ops.wm.open_mainfile(filepath=src)
root_empty = bpy.data.objects.new("BenchRoot", None)
bpy.context.scene.collection.objects.link(root_empty)
for o in list(bpy.context.scene.objects):
    if o.parent is None and o is not root_empty:
        o.parent = root_empty
        o.matrix_parent_inverse.identity()

if kind == "laptop":
    root_empty.location = Vector((0.0, -0.179, 0.830))
    root_empty.rotation_euler = Euler((math.radians(180),0,0),'XYZ')
    cam_pos = Vector((0.0, -0.80, 1.315))
    target = Vector((0.0, -0.20, 0.825))
else:
    root_empty.location = Vector((-0.2265, -0.1795, 0.863))
    root_empty.rotation_euler = Euler((0,math.radians(90),0),'XYZ')
    cam_pos = Vector((0.0, -1.10, 1.665))
    target = Vector((0.0, -0.20, 0.915))

direction = target - cam_pos
rot = direction.to_track_quat('-Z','Y')
cam_data = bpy.data.cameras.new('BenchCam')
cam = bpy.data.objects.new('BenchCam', cam_data)
bpy.context.scene.collection.objects.link(cam)
cam.location = cam_pos
cam.rotation_euler = rot.to_euler()
cam_data.lens_unit='FOV'; cam_data.angle_y=math.radians(40); cam_data.sensor_fit='VERTICAL'
bpy.context.scene.camera=cam
for name,loc,energy,size in [("Key",(0.6,-1.2,2.6),700,2.0),("Fill",(-1.2,-0.6,1.8),350,2.0),("Top",(0,0,2.8),250,3.0)]:
    d=bpy.data.lights.new(name,'AREA'); d.energy=energy; d.size=size
    o=bpy.data.objects.new(name,d); bpy.context.scene.collection.objects.link(o); o.location=Vector(loc)
    o.rotation_euler=(math.radians(35),0,math.radians(15))
sc=bpy.context.scene
sc.render.engine='BLENDER_EEVEE_NEXT'
sc.render.resolution_x=1600; sc.render.resolution_y=900; sc.render.resolution_percentage=100
sc.render.image_settings.file_format='PNG'; sc.render.filepath=out
sc.world.color=(0.03,0.03,0.03)
bpy.ops.render.render(write_still=True)
print("RENDERED",out)
