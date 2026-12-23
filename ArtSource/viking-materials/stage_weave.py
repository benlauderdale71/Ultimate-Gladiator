import bpy,math
from pathlib import Path
from mathutils import Vector
p=Path(__file__).parent
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
def mat(name):
 m=bpy.data.materials.new(name);m.use_nodes=True;n=m.node_tree.nodes;l=m.node_tree.links;b=n.get('Principled BSDF')
 b.inputs['Sheen Weight'].default_value=.16 if 'Linen' in name else .35
 b.inputs['Sheen Roughness'].default_value=.65
 for file,space,target in [('BaseColor.png','sRGB','Base Color'),('Roughness.png','Non-Color','Roughness'),('NormalGL.png','Non-Color','Normal')]:
  t=n.new('ShaderNodeTexImage');t.image=bpy.data.images.load(str(p/name/file));t.image.colorspace_settings.name=space;t.image.pack()
  if target=='Normal':
   nn=n.new('ShaderNodeNormalMap');nn.inputs['Strength'].default_value=.8;l.new(t.outputs['Color'],nn.inputs['Color']);l.new(nn.outputs['Normal'],b.inputs[target])
  else:l.new(t.outputs['Color'],b.inputs[target])
 return m
def cloth(name,x0):
 nn=100;vertices=[];faces=[]
 for j in range(nn+1):
  v=j/nn;y=(v-.5)*.38
  for i in range(nn+1):
   u=i/nn;x=(u-.5)*.38
   z=.014+.027*math.sin(2*math.pi*(u*1.20+v*.15))+.011*math.sin(2*math.pi*(u*2.25-v*.35))
   z+=.009*math.sin(v*math.pi)*math.cos(u*math.pi*3)
   vertices.append((x+x0,y,z))
 for j in range(nn):
  for i in range(nn):
   k=j*(nn+1)+i;faces.append((k,k+1,k+nn+2,k+nn+1))
 mesh=bpy.data.meshes.new(name);mesh.from_pydata(vertices,[],faces);mesh.update()
 obj=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(obj)
 uv=mesh.uv_layers.new(name='Physical128mmTile')
 for poly in mesh.polygons:
  poly.use_smooth=True
  for li in poly.loop_indices:
   k=mesh.loops[li].vertex_index;i=k%(nn+1);j=k//(nn+1)
   uv.data[li].uv=(i/nn*.38/.128,j/nn*.38/.128)
 obj.data.materials.append(mat(name));sol=obj.modifiers.new('Cloth thickness','SOLIDIFY');sol.thickness=.0008
 return obj
cloth('Linen_Tabby_Unbleached',-.205);cloth('Wool_Twill_Natural_Brown',.205)
# neutral background and large softboxes, not fake albedo lighting
bpy.ops.mesh.primitive_plane_add(size=4,location=(0,0,-.06));floor=bpy.context.object
fm=bpy.data.materials.new('Neutral studio');fm.diffuse_color=(.10,.105,.11,1);floor.data.materials.append(fm)
def aim(o,target):o.rotation_euler=(Vector(target)-o.location).to_track_quat('-Z','Y').to_euler()
def area(name,loc,w,size):
 bpy.ops.object.light_add(type='AREA',location=loc);o=bpy.context.object;o.name=name;o.data.energy=w;o.data.shape='DISK';o.data.size=size;aim(o,(0,0,0))
area('Broad daylight',(-.5,-.3,.7),14,.7);area('Raking light',(.6,.3,.35),9,.45)
bpy.ops.object.camera_add(location=(0,-.65,.82));cam=bpy.context.object;aim(cam,(0,0,0));cam.data.type='ORTHO';cam.data.ortho_scale=.91
s=bpy.context.scene;s.camera=cam;s.render.engine='CYCLES';s.cycles.samples=40;s.cycles.use_denoising=False;s.render.resolution_x=1440;s.render.resolution_y=1000;s.render.resolution_percentage=100;s.render.image_settings.file_format='PNG';s.render.filepath=str(p/'Textile_Swatches.png')
s.world.color=(.08,.08,.08);s.view_settings.view_transform='AgX'
bpy.ops.wm.save_as_mainfile(filepath=str(p/'Viking_Textile_Material_Staging.blend'))
bpy.ops.render.render(write_still=True)
cam.location=(-.205,-.19,.22);aim(cam,(-.205,0,.015));cam.data.ortho_scale=.15
s.render.resolution_x=1000;s.render.resolution_y=800;s.render.filepath=str(p/'Linen_Macro.png');bpy.ops.render.render(write_still=True)
cam.location=(.205,-.19,.22);aim(cam,(.205,0,.015));s.render.filepath=str(p/'Wool_Macro.png');bpy.ops.render.render(write_still=True)
