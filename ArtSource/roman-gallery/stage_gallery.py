import bpy,math,json
from pathlib import Path
from mathutils import Vector
p=Path(__file__).resolve().parent
bpy.ops.wm.open_mainfile(filepath=str(p.parent/'roman-lighting'/'Roman_Arena_Pure_Sky_Staging.blend'))
s=bpy.context.scene
before=[o for o in s.objects if o.type=='MESH' and not o.hide_render]
def tri(o):o.data.calc_loop_triangles();return len(o.data.loop_triangles)
before_count=len(before);before_tri=sum(tri(o) for o in before)
assert (before_count,before_tri)==(87,291280)
arches=sorted([o for o in before if o.name.startswith('Arcade_')],key=lambda x:x.name)
assert len(arches)==20
stone=bpy.data.materials['Poly Haven CC0 scan: rock_08']
mortar=bpy.data.materials.new('Gallery lime mortar');mortar.diffuse_color=(.25,.205,.155,1);mortar.use_nodes=True;bs=mortar.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=(.25,.205,.155,1);bs.inputs['Roughness'].default_value=.92
verts=[];faces=[];mats=[];uvs=[]
def face(coords,mat=0,uv=None):
 i=len(verts);verts.extend(coords);faces.append(tuple(range(i,i+len(coords))));mats.append(mat)
 if uv is None:
  v0=Vector(coords[0]);v1=Vector(coords[1]);v2=Vector(coords[-1]);u=(v1-v0).normalized();n=(v1-v0).cross(v2-v0).normalized();v=n.cross(u)
  uv=[((Vector(q)-v0).dot(u), (Vector(q)-v0).dot(v)) for q in coords]
 uvs.append(uv)
def block(x0,x1,y0,y1,z0,z1,mat=0):
 a,b,c,d,e,f,g,h=[(x,y,z) for x,y,z in [(x0,y0,z0),(x1,y0,z0),(x1,y1,z0),(x0,y1,z0),(x0,y0,z1),(x1,y0,z1),(x1,y1,z1),(x0,y1,z1)]]
 for f0 in [(a,d,c,b),(e,f,g,h),(a,b,f,e),(b,c,g,f),(c,d,h,g),(d,a,e,h)]:face(f0,mat)
# Doors sit at z 2.35 world; module is in arch-local coordinates; +Y is radially outward.
# Keep all new mesh points just behind existing arch face, including a 4cm joint overlap.
for side in [-1,1]:
 # backing wall for mortar within six courses; masonry blocks on inner face
 x0,x1=(1.22,1.52) if side==1 else (-1.52,-1.22)
 block(x0,x1,.55,3.40,.02,2.45,1)
 for row in range(6):
  z0=.03+row*.40;z1=min(2.45,z0+.382)
  yy=.60-(.23 if row%2 else 0)
  while yy<3.4:
   y0=max(.60,yy)+.009;y1=min(3.4,yy+.62)-.009
   if y1>y0:block(x0-.035 if side==1 else x0,x1 if side==1 else x1+.035,y0,y1,z0,z1)
   yy+=.62
# Segmental barrel vaults, thickness .24 m; stone courses visible along tunnel
spring=2.45;r=1.19;ro=1.43
# Continuous mortar shell closes tiny light gaps between individual stone segments.
for k in range(36):
 a0=k*math.pi/36;a1=(k+1)*math.pi/36
 def shell(rad,a,y): return (rad*math.cos(a),y,spring+rad*math.sin(a))
 va,vb,vc,vd=shell(1.27,a0,.55),shell(1.27,a1,.55),shell(1.27,a1,3.40),shell(1.27,a0,3.40)
 ea,eb,ec,ed=shell(1.46,a0,.55),shell(1.46,a1,.55),shell(1.46,a1,3.40),shell(1.46,a0,3.40)
 for f0 in [(va,vd,vc,vb),(ea,eb,ec,ed),(va,vb,eb,ea),(vd,ed,ec,vc)]:face(f0,1)
for k in range(12):
 a0=k*math.pi/12+.008;a1=(k+1)*math.pi/12-.008
 for j in range(5):
  y0=.595+j*.56+.008;y1=.595+(j+1)*.56-.008
  def q(rad,a,y):return (rad*math.cos(a),y,spring+rad*math.sin(a))
  va,vb,vc,vd=q(r,a0,y0),q(r,a1,y0),q(r,a1,y1),q(r,a0,y1)
  ea,eb,ec,ed=q(ro,a0,y0),q(ro,a1,y0),q(ro,a1,y1),q(ro,a0,y1)
  for f0 in [(va,vd,vc,vb),(ea,eb,ec,ed),(va,vb,eb,ea),(vd,ed,ec,vc),(va,ea,ed,vd),(vb,vc,ec,eb)]:face(f0)
# Floor pavers; near floor remains behind arch plane and outside the fighting bowl.
block(-1.22,1.22,.595,4.30,-.15,.02,1)
for i in range(4):
 for j in range(7):
  x0=-1.20+i*.60+.01;x1=x0+.58;y0=.60+j*.525+.01;y1=y0+.505
  block(x0,x1,y0,y1,.02,.07)
# Outer gallery wall at rear, limited to 2.7 m width: side connections left open.
block(-3.12,3.12,4.08,4.38,.02,3.95,1)
for row in range(10):
 z0=.03+row*.39;z1=z0+.37
 x=-3.12-(.31 if row%2 else 0)
 while x<3.12:
  x0=max(x,-3.12)+.01;x1=min(x+.65,3.12)-.01
  if x1>x0:block(x0,x1,4.04,4.34,z0,z1)
  x+=.65
mesh=bpy.data.meshes.new('Radial barrel-vault gallery module');mesh.from_pydata(verts,[],faces);mesh.update();mesh.materials.append(stone);mesh.materials.append(mortar)
uv=mesh.uv_layers.new(name='UVMap')
for poly,mat,coords in zip(mesh.polygons,mats,uvs):
 poly.material_index=mat
 for i,uvco in zip(poly.loop_indices,coords):uv.data[i].uv=uvco
assert mesh.validate()==False
mesh.calc_loop_triangles();assert all(p.area>1e-8 for p in mesh.polygons)
assert min(v.co.y for v in mesh.vertices)>=.549
collection=bpy.data.collections.new('Roman radial vaulted gallery staging');s.collection.children.link(collection)
for a in arches:
 o=bpy.data.objects.new('Vaulted_Gallery_'+a.name[-2:],mesh);collection.objects.link(o);o.matrix_world=a.matrix_world.copy()
 # No intrusion into original arena beyond original arcade plane.
 assert all((o.matrix_world@v.co).xy.length>15.1 for v in mesh.vertices)
after=[o for o in s.objects if o.type=='MESH' and not o.hide_render]
assert sum(tri(o) for o in before)==before_tri and len(after)==before_count+20
assert len({o.data.name for o in collection.objects})==1
s.cycles.samples=48;s.cycles.use_denoising=False;s.render.filepath=str(p/'Gallery_Preview.png')
bpy.ops.wm.save_as_mainfile(filepath=str(p/'Roman_Arena_Gallery_Staging.blend'))
(p/'Gallery_Validation.json').write_text(json.dumps({'original_mesh_objects':before_count,'original_triangles':before_tri,'new_instances':20,'unique_new_meshes':1,'module_triangles':len(mesh.loop_triangles),'new_render_triangles':20*len(mesh.loop_triangles),'total_render_triangles':sum(tri(o) for o in after),'minimum_local_outward_depth':min(v.co.y for v in mesh.vertices),'all_geometry_outside_combat_area':True,'historical_reference':'https://www.nimes.fr/que-faire-a-nimes/patrimoine/les-monuments-romains/les-arenes-de-nimes','native_unity_integration_verified':False},indent=2))
print('VERIFIED module',len(mesh.loop_triangles),'triangles; 20 instances; original geometry unchanged',flush=True)
bpy.ops.render.render(write_still=True)
