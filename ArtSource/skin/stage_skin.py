import bpy,math,json
from mathutils import Vector
from pathlib import Path
p=Path(__file__).resolve().parent;d=p/'Skin_Detail_Unity'
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
# Source scale is unknown; these 60 mm material swatches use a declared artist test scale only.
def mat(name,tone):
 m=bpy.data.materials.new(name);m.use_nodes=True;n=m.node_tree.nodes;l=m.node_tree.links;b=n.get('Principled BSDF')
 b.inputs['Metallic'].default_value=0;b.inputs['IOR'].default_value=1.44;b.inputs['Specular IOR Level'].default_value=.35;b.inputs['Subsurface Weight'].default_value=.13;b.inputs['Subsurface Radius'].default_value=(1,.48,.24);b.inputs['Subsurface Scale'].default_value=.001
 normal=n.new('ShaderNodeTexImage');normal.image=bpy.data.images.load(str(d/'SkinDetail_NormalGL.png'));normal.image.colorspace_settings.name='Non-Color';normal.image.pack()
 nm=n.new('ShaderNodeNormalMap');nm.inputs['Strength'].default_value=.65;l.new(normal.outputs['Color'],nm.inputs['Color']);l.new(nm.outputs['Normal'],b.inputs['Normal'])
 rough=n.new('ShaderNodeTexImage');rough.image=bpy.data.images.load(str(d/'SkinDetail_Roughness.png'));rough.image.colorspace_settings.name='Non-Color';rough.image.pack();l.new(rough.outputs['Color'],b.inputs['Roughness'])
 alb=n.new('ShaderNodeTexImage');alb.image=bpy.data.images.load(str(d/'SkinDetail_NeutralAlbedo.png'));alb.image.colorspace_settings.name='Non-Color';alb.image.pack()
 mix=n.new('ShaderNodeMixRGB');mix.blend_type='MULTIPLY';mix.inputs[0].default_value=1;mix.inputs[1].default_value=(*[min(1,v*2) for v in tone],1);l.new(alb.outputs['Color'],mix.inputs[2]);l.new(mix.outputs['Color'],b.inputs['Base Color'])
 return m
def patch(name,x0,tone):
 verts=[];faces=[];nn=56
 for j in range(nn+1):
  v=j/nn
  for i in range(nn+1):
   u=i/nn;x=(u-.5)*.06;y=(v-.5)*.06
   z=.010*(1-(x/.043)**2-(y/.042)**2)+.002*math.sin(u*math.pi*2)*math.sin(v*math.pi)
   verts.append((x+x0,y,z))
 for j in range(nn):
  for i in range(nn):
   k=j*(nn+1)+i;faces.append((k,k+1,k+nn+2,k+nn+1))
 me=bpy.data.meshes.new(name);me.from_pydata(verts,[],faces);me.update();o=bpy.data.objects.new(name,me);bpy.context.collection.objects.link(o);o.data.materials.append(mat(name,tone));uv=me.uv_layers.new(name='DetailTile')
 for poly in me.polygons:
  poly.use_smooth=True
  for li in poly.loop_indices:
   k=me.loops[li].vertex_index;uv.data[li].uv=(k%(nn+1)/nn,k//(nn+1)/nn)
patch('Light',-.066,(.43,.22,.145))
patch('Medium',0,(.23,.105,.059))
patch('Deep',.066,(.060,.025,.011))
# Conservative lights to inspect normal and roughness detail rather than oversaturating.
bpy.ops.mesh.primitive_plane_add(size=1,location=(0,0,-.015));floor=bpy.context.object;fm=bpy.data.materials.new('Neutral backdrop');fm.diffuse_color=(.09,.09,.095,1);floor.data.materials.append(fm)
def aim(o,t):o.rotation_euler=(Vector(t)-o.location).to_track_quat('-Z','Y').to_euler()
def area(name,loc,e,size):
 bpy.ops.object.light_add(type='AREA',location=loc);o=bpy.context.object;o.name=name;o.data.energy=e;o.data.shape='DISK';o.data.size=size;aim(o,(0,0,0))
area('Diffuse softbox',(-.12,-.12,.18),.8,.16);area('Raking light',(.12,.04,.055),.42,.06)
bpy.ops.object.camera_add(location=(0,-.15,.21));cam=bpy.context.object;aim(cam,(0,0,0));cam.data.type='ORTHO';cam.data.clip_start=.002;cam.data.ortho_scale=.22
s=bpy.context.scene;s.camera=cam;s.render.engine='CYCLES';s.cycles.samples=32;s.cycles.use_denoising=False;s.render.resolution_x=1500;s.render.resolution_y=650;s.render.resolution_percentage=100;s.render.image_settings.file_format='PNG';s.world.color=(.10,.10,.10);s.view_settings.view_transform='AgX'
s.render.filepath=str(p/'Skin_Tones_Render.png');bpy.ops.wm.save_as_mainfile(filepath=str(p/'Skin_Detail_Staging.blend'));bpy.ops.render.render(write_still=True)
cam.location=(0,-.035,.085);aim(cam,(0,0,.005));cam.data.ortho_scale=.035;s.render.resolution_x=1200;s.render.resolution_y=1000;s.render.filepath=str(p/'Skin_Macro_Render.png');bpy.ops.render.render(write_still=True)
