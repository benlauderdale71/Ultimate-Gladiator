import bpy,math,json
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from pathlib import Path
p=Path(__file__).parent
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
def leather(name,c0,c1,rough):
 m=bpy.data.materials.new(name);m.use_nodes=True;n=m.node_tree.nodes;l=m.node_tree.links;b=n.get('Principled BSDF');b.inputs['Roughness'].default_value=rough;b.inputs['Specular IOR Level'].default_value=.27
 tex=n.new('ShaderNodeTexCoord')
 noise=n.new('ShaderNodeTexNoise');noise.inputs['Scale'].default_value=32;noise.inputs['Detail'].default_value=4;noise.inputs['Roughness'].default_value=.8;l.new(tex.outputs['Object'],noise.inputs['Vector'])
 ramp=n.new('ShaderNodeValToRGB');ramp.color_ramp.elements[0].position=.1;ramp.color_ramp.elements[0].color=(*c0,1);ramp.color_ramp.elements[1].position=.9;ramp.color_ramp.elements[1].color=(*c1,1);l.new(noise.outputs['Fac'],ramp.inputs['Fac']);l.new(ramp.outputs['Color'],b.inputs['Base Color'])
 grain=n.new('ShaderNodeTexVoronoi');grain.inputs['Scale'].default_value=1350;l.new(tex.outputs['Object'],grain.inputs['Vector'])
 bump=n.new('ShaderNodeBump');bump.inputs['Strength'].default_value=.32;bump.inputs['Distance'].default_value=.00040;l.new(grain.outputs['Distance'],bump.inputs['Height']);l.new(bump.outputs['Normal'],b.inputs['Normal'])
 return m
upper=leather('Vegetable-tanned reddish calfskin',(.07,.023,.011),(.27,.085,.043),.68)
sole=leather('Dense vegetable-tanned cattle leather',(.032,.012,.006),(.13,.048,.019),.83)
lace=leather('Same-hide fastening thongs',(.045,.014,.008),(.16,.045,.023),.78)
N=96
def foot(th,sgn):
 # Y toe forward, heel behind; broad forefoot, narrow heel, asymmetric big toe.
 ct=math.cos(th);st=math.sin(th)
 y=.025+.145*math.copysign(abs(ct)**(.62 if ct>0 else 1.0),ct)
 x=math.copysign(abs(st)**(.68 if ct>0 else 1.0),st)*(.040+.015*math.exp(-((y-.095)/.07)**2)-.009*math.exp(-((y+.08)/.035)**2))
 x += sgn*(.010*math.exp(-((y-.135)/.055)**2)-.004*math.exp(-((y+.045)/.045)**2))
 return x,y
def make_mesh(name,verts,faces,mat):
 mesh=bpy.data.meshes.new(name);mesh.from_pydata(verts,[],faces);mesh.update();o=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(o);o.data.materials.append(mat)
 for f in mesh.polygons:f.use_smooth=True
 return o
def boot(sgn,x0):
 # 4.5mm separate sole; foot-specific contour and near-flat heel.
 v=[];faces=[]
 for z in [0,.0045]:
  for i in range(N):
   t=2*math.pi*i/N;x,y=foot(t,sgn);v.append((x+x0,y,z+.004*max(0,math.cos(t))**5))
 for i in range(N):j=(i+1)%N;faces.append((i,j,N+j,N+i))
 faces.extend([tuple(reversed(range(N))),tuple(range(N,2*N))]);faces=[tuple(reversed(f)) for f in faces];o=make_mesh('Sole_'+str(sgn),v,faces,sole)
 bevel=o.modifiers.new('Turn-sewn soft edge','BEVEL');bevel.width=.001;bevel.segments=3
 # Lofts between anatomy-shaped sole, front toe volume and ankle collar.
 rings=[(0,0),(0.018,.02),(.036,.10),(.057,.25),(.082,.53),(.103,.83),(.124,1),(.151,1),(.170,1)]
 v=[];faces=[]
 for j,(z,k) in enumerate(rings):
  for i in range(N):
   t=2*math.pi*i/N;fx,fy=foot(t,sgn);ax=.044*math.sin(t);ay=-.070+.047*math.cos(t)
   # Keep foot broad until the instep, then close around ankle.
   x=fx*(1-k)+ax*k;y=fy*(1-k)+ay*k
   fold=math.sin(t*8+j*1.4)*.0014*math.sin(j/(len(rings)-1)*math.pi)+.0007*math.sin(t*13-j)
   x+=fold*math.sin(t);y+=fold*math.cos(t)
   # Asymmetric toe spring and soft collar slight irregularity.
   zz=z+.0045+.004*max(0,math.cos(t))**5*(1-k)+.0018*math.sin(t*3+.4)*k
   v.append((x+x0,y,zz))
 for j in range(len(rings)-1):
  for i in range(N):
   a=j*N+i;b=j*N+(i+1)%N;faces.append((a,b,b+N,a+N))
 o=make_mesh('Calfskin_upper_'+str(sgn),v,faces,upper)
 # Face orientation from winding; use recalc outside.
 bpy.context.view_layer.objects.active=o;o.select_set(True);bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT');o.select_set(False)
 mod=o.modifiers.new('Leather wall thickness','SOLIDIFY');mod.thickness=.0018;mod.offset=-1
 sub=o.modifiers.new('Smooth natural folds','SUBSURF');sub.levels=1;sub.render_levels=1
 # Follow actual upper loft, with leather thickness and small clearance.
 bpy.context.view_layer.update()
 bvh=BVHTree.FromObject(o,bpy.context.evaluated_depsgraph_get())
 def surface(t,z):
  direction=Vector((math.sin(t),math.cos(t),0));center=Vector((x0,-.070,z))
  hit,normal,idx,dist=bvh.ray_cast(center+direction*.45,-direction,.5)
  assert hit is not None,(sgn,t,z)
  if normal.dot(direction)<0:normal=-normal
  result=hit+normal*.0025
  return tuple(result)
 for band,z in enumerate([.119,.146]):
  vv=[];ff=[]
  for i in range(N+1):
   t=2*math.pi*i/N
   for a in [-.003,.003]:vv.append(surface(t,z+a+.0008*math.sin(t*2+band)))
  for i in range(N):ff.append((2*i,2*i+1,2*i+3,2*i+2))
  oo=make_mesh('Leather_thong_'+str(sgn)+'_'+str(band),vv,ff,lace);mod=oo.modifiers.new('Leather thickness','SOLIDIFY');mod.thickness=.0013
  def thong_curve(points,name):
   cr=bpy.data.curves.new(name,'CURVE');cr.dimensions='3D';cr.bevel_depth=.0023;cr.bevel_resolution=3;cr.use_fill_caps=True
   sp=cr.splines.new('POLY');sp.points.add(len(points)-1)
   for pt,pos in zip(sp.points,points):pt.co=(*pos,1)
   ob=bpy.data.objects.new(name,cr);bpy.context.collection.objects.link(ob);ob.data.materials.append(lace)
  # Both leather ends emerge from the wrap knot and drape against the upper.
  theta=sgn*.33
  for phase,direction in [(0,1),(1,-1)]:
   pts=[]
   for a in range(25):
    u=a/24;off=direction*(.25*math.sin(math.pi*u)+.20*u)
    px,py,pz=surface(theta+off,z-.021*u+.003*math.sin(math.pi*u))
    pts.append((px,py+.002*math.sin(math.pi*u),pz))
   thong_curve(pts,'Thong_tail_'+str(phase))

boot(1,-.088);boot(-1,.088)
# Studio
bpy.ops.mesh.primitive_plane_add(size=3,location=(0,0,-.002));floor=bpy.context.object;m=bpy.data.materials.new('Stone grey studio');m.diffuse_color=(.065,.075,.08,1);floor.data.materials.append(m)
def aim(o,at):o.rotation_euler=(Vector(at)-o.location).to_track_quat('-Z','Y').to_euler()
def light(loc,e,size):
 bpy.ops.object.light_add(type='AREA',location=loc);o=bpy.context.object;o.data.energy=e;o.data.size=size;aim(o,(0,0,.06))
light((-.4,.35,.55),19,.45);light((.5,-.2,.35),11,.35)
bpy.ops.object.camera_add(location=(.52,.62,.45));cam=bpy.context.object;aim(cam,(0,.018,.076));cam.data.type='ORTHO';cam.data.ortho_scale=.48
s=bpy.context.scene;s.camera=cam;s.render.engine='CYCLES';s.cycles.samples=48;s.cycles.use_denoising=False;s.world.color=(.08,.08,.08);s.view_settings.view_transform='AgX';s.render.resolution_x=1280;s.render.resolution_y=960;s.render.resolution_percentage=100;s.render.filepath=str(p/'Hedeby_Boots_Preview.png')
bpy.ops.wm.save_as_mainfile(filepath=str(p/'Hedeby_Type6_Footwear_Staging.blend'));bpy.ops.render.render(write_still=True)
cam.location=(0,.1,.72);aim(cam,(0,.025,.06));cam.data.ortho_scale=.44;s.render.filepath=str(p/'Hedeby_Boots_Top.png');bpy.ops.render.render(write_still=True)
