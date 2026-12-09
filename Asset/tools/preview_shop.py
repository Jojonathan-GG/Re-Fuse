import bpy, sys, math
from mathutils import Vector
bpy.ops.wm.open_mainfile(filepath=sys.argv[-1])
# Unity->Blender: (x,y,z)->(x,-z,y)
cam_pos = Vector((0.0, -2.05, 1.82))
target = Vector((0.0, 0.20, 1.16))
direction = target - cam_pos
rot = direction.to_track_quat('-Z','Y')
cam_data = bpy.data.cameras.new('ShopCam')
cam = bpy.data.objects.new('ShopCam', cam_data)
bpy.context.scene.collection.objects.link(cam)
cam.location = cam_pos
cam.rotation_euler = rot.to_euler()
cam_data.lens_unit = 'FOV'
cam_data.angle_y = math.radians(42)
cam_data.sensor_fit = 'VERTICAL'
bpy.context.scene.camera = cam
# lights
for name,loc,energy,size in [("Key",(-1.0,-1.0,2.5),900,2.0),("Fill",(1.6,-0.8,1.5),400,2.0),("Lamp",(0.66,-0.08,1.32),90,0.3)]:
    d=bpy.data.lights.new(name,'AREA'); d.energy=energy; d.size=size
    o=bpy.data.objects.new(name,d); bpy.context.scene.collection.objects.link(o); o.location=Vector(loc)
    o.rotation_euler=(math.radians(50),0,math.radians(20))
sc=bpy.context.scene
sc.render.engine='BLENDER_EEVEE_NEXT'
sc.render.resolution_x=1600; sc.render.resolution_y=900; sc.render.resolution_percentage=100
sc.render.image_settings.file_format='PNG'
sc.render.filepath=sys.argv[-2]
sc.world.color=(0.05,0.04,0.03)
bpy.ops.render.render(write_still=True)
print("RENDERED",sys.argv[-2])
