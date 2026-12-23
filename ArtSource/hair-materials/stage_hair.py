import bpy,math,random
from mathutils import Vector
from pathlib import Path
p=Path(__file__).resolve().parent
random.seed(587)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
mat=bpy.data.materials.new('Dark Brown Hair | Root to Tip');mat.use_nodes=True
n=mat.node_tree.nodes;l=mat.node_tree.links;b=n.get('Principled BSDF')
b.inputs['Anisotropic'].default_value=.72
b.inputs['Anisotropic Rotation'].default_value=.25
b.inputs['Specular IOR Level'].default_value=.22
b.inputs['IOR'].default_value=1.54
for file,space,target in [('Hair_Atlas_DarkBrown_RGBA.png','sRGB','Base Color'),('Hair_Atlas_Roughness.png','Non-Color','Roughness')]:
    tx=n.new('ShaderNodeTexImage');tx.image=bpy.data.images.load(str(p/file));tx.image.colorspace_settings.name=space;tx.image.pack()
    l.new(tx.outputs['Color'],b.inputs[target])
    if target=='Base Color':
      tx.image.alpha_mode='STRAIGHT';l.new(tx.outputs['Alpha'],b.inputs['Alpha'])
# Two layered tresses, different shaping; this is deliberately a neutral material swatch, not hairstyle replacement.
verts=[];faces=[];uvcoords=[]
for cx,sw in [(-.067,1),(.067,-1)]:
  for i in range(24):
    card=0 if i<12 else 1 if i<19 else 2 if i<23 else 3
    x0=cx+random.uniform(-.021,.021);y0=-.018+i*.0017;len0=random.uniform(.141,.190);root_z=.19+random.uniform(-.005,.006)
    angle=random.uniform(-.07,.07);width=random.uniform(.021,.037) if card<2 else random.uniform(.013,.025)
    twist=random.uniform(-.08,.08);phase=random.uniform(0,math.pi*2)
    start=len(verts)
    for j in range(21):
      v=j/20
      for k in range(5):
        u=k/4
        a=angle+twist*v
        x=x0+sw*(.025*v*v+.004*math.sin(v*3.4+phase)*v)+(u-.5)*width*math.cos(a)
        y=y0+.004*v*v+.0011*math.sin(math.pi*u)+(u-.5)*width*math.sin(a)
        z=root_z-len0*v
        verts.append((x,y,z))
        uvcoords.append(((card+u)/4,v)) # image bottom is root, glTF importer receives standard UV.
    for j in range(20):
      for k in range(4):
        q=start+j*5+k;faces.append((q,q+1,q+6,q+5))
mesh=bpy.data.meshes.new('Tress card swatches');mesh.from_pydata(verts,[],faces);mesh.update()
obj=bpy.data.objects.new('Two layered hair swatches',mesh);bpy.context.collection.objects.link(obj);obj.data.materials.append(mat)
uv=mesh.uv_layers.new(name='HairAtlas')
for poly in mesh.polygons:
  poly.use_smooth=True
  for li in poly.loop_indices:uv.data[li].uv=uvcoords[mesh.loops[li].vertex_index]
# backdrop
bpy.ops.mesh.primitive_plane_add(size=2,location=(0,.065,.09),rotation=(math.pi/2,0,0))
floor=bpy.context.object;bg=bpy.data.materials.new('Studio Charcoal');bg.diffuse_color=(.10,.105,.115,1);floor.data.materials.append(bg)
def aim(o,target):o.rotation_euler=(Vector(target)-o.location).to_track_quat('-Z','Y').to_euler()
def area(name,loc,e,size):
  bpy.ops.object.light_add(type='AREA',location=loc);o=bpy.context.object;o.name=name;o.data.energy=e;o.data.shape='DISK';o.data.size=size;aim(o,(0,0,.1))
area('Key',(-.24,-.18,.32),3.5,.25);area('Raking fill',(.22,-.06,.25),2.2,.16);area('Soft rim',(.17,.04,.3),2.0,.11)
bpy.ops.object.camera_add(location=(.035,-.55,.135));cam=bpy.context.object;aim(cam,(0,0,.09));cam.data.type='ORTHO';cam.data.ortho_scale=.31
s=bpy.context.scene;s.camera=cam;s.render.engine='CYCLES';s.cycles.samples=48;s.cycles.use_denoising=False;s.cycles.transparent_max_bounces=64;s.render.resolution_x=1200;s.render.resolution_y=950;s.render.resolution_percentage=100;s.render.image_settings.file_format='PNG';s.render.filepath=str(p/'Hair_Tress_Render.png');s.world.color=(.08,.08,.08);s.view_settings.view_transform='AgX'
bpy.ops.wm.save_as_mainfile(filepath=str(p/'Hair_Card_Staging.blend'))
bpy.ops.render.render(write_still=True)
print('Card geometry',len(verts),len(faces),len(faces)*2)
