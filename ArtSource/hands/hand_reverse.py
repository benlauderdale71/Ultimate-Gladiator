import bpy
from mathutils import Vector
from pathlib import Path
p=Path(__file__).resolve().parent;s=bpy.context.scene
cam=s.camera;cam.location=(0,.6,.025);cam.rotation_euler=(Vector((0,0,0))-cam.location).to_track_quat('-Z','Y').to_euler()
for o in s.objects:
 if o.type=='LIGHT':
  o.location.y=-o.location.y;o.rotation_euler=(Vector((0,0,0))-o.location).to_track_quat('-Z','Y').to_euler()
s.render.filepath=str(p/'Hand_Reverse.png');bpy.ops.render.render(write_still=True)
