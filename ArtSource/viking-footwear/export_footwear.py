import bpy,bmesh,math,json,struct
from pathlib import Path
from mathutils import Vector
p=Path(__file__).parent
s=bpy.context.scene
foot=[o for o in s.objects if o.name.startswith(('Sole_','Calfskin_upper_','Leather_thong_','Thong_tail_'))]
assert len(foot)==16,len(foot)
# Replace shader with actual 4K portable maps, share normal/rough images across three materials.
images={}
def load(f,space):
 if f not in images:
  im=bpy.data.images.load(str(p/'LeatherMaps'/f));im.colorspace_settings.name=space;images[f]=im;im.pack()
 return images[f]
materials={}
for name,kind in [('Vegetable-tanned reddish calfskin','Upper'),('Dense vegetable-tanned cattle leather','Sole'),('Same-hide fastening thongs','Thongs')]:
 m=bpy.data.materials[name];m.use_nodes=True;n=m.node_tree.nodes;n.clear();l=m.node_tree.links
 out=n.new('ShaderNodeOutputMaterial');b=n.new('ShaderNodeBsdfPrincipled');l.new(b.outputs['BSDF'],out.inputs['Surface']);b.inputs['Metallic'].default_value=0;b.inputs['Specular IOR Level'].default_value=.27
 for file,space,target in [(kind+'_BaseColor.png','sRGB','Base Color'),('Leather_Roughness.png','Non-Color','Roughness'),('Leather_NormalGL.png','Non-Color','Normal')]:
  node=n.new('ShaderNodeTexImage');node.image=load(file,space)
  if target=='Normal':
   nn=n.new('ShaderNodeNormalMap');nn.inputs['Strength'].default_value=.85;l.new(node.outputs['Color'],nn.inputs['Color']);l.new(nn.outputs['Normal'],b.inputs[target])
  else:l.new(node.outputs['Color'],b.inputs[target])
 materials[kind]=m
rows=[]
# UV continuous wrap on original upper: seam moved to heel rather than toe/front.
def assign_original_uv(o):
 if o.type!='MESH':return False
 me=o.data;uv=me.uv_layers.new(name='PhysicalLeather128mm').data
 if o.name.startswith('Calfskin_upper'):
  N=96;R=len(me.vertices)//N;assert R==9
  circum=sum(sum((me.vertices[j*N+i].co-me.vertices[j*N+(i+1)%N].co).length for i in range(N)) for j in range(R))/R
  vs=[0.]
  for j in range(1,R):vs.append(vs[-1]+sum((me.vertices[j*N+i].co-me.vertices[(j-1)*N+i].co).length for i in range(N))/N)
  for f in me.polygons:
   raw=[((me.loops[k].vertex_index%N+N//2)%N)/N for k in f.loop_indices]
   if max(raw)-min(raw)>.5:raw=[u+1 if u<.5 else u for u in raw]
   for k,u in zip(f.loop_indices,raw):
    j=me.loops[k].vertex_index//N;uv[k].uv=(u*circum/.128,vs[j]/.128)
 elif o.name.startswith('Sole'):
  for f in me.polygons:
   for k in f.loop_indices:
    co=me.vertices[me.loops[k].vertex_index].co;uv[k].uv=(co.x/.128,co.y/.128)
 elif o.name.startswith('Leather_thong'):
  N=96;assert len(me.vertices)==(N+1)*2
  vs=[0.]
  for i in range(1,N+1):vs.append(vs[-1]+(me.vertices[2*i].co-me.vertices[2*(i-1)].co).length)
  for f in me.polygons:
   for k in f.loop_indices:
    i=me.loops[k].vertex_index;uv[k].uv=(vs[i//2]/.128,(i%2)*.006/.128)
 else:return False
 return True
for o in foot:
 physical=assign_original_uv(o)
 bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
 bpy.ops.object.convert(target='MESH');o=bpy.context.object
 # Join duplicate cap vertices created by curve-to-mesh, and recalculate closed shells.
 bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT')
 if o.name.startswith('Thong_tail'):bpy.ops.mesh.remove_doubles(threshold=.000002)
 bpy.ops.mesh.normals_make_consistent(inside=False)
 if not physical:bpy.ops.uv.smart_project(angle_limit=math.radians(68),island_margin=.025)
 bpy.ops.object.mode_set(mode='OBJECT')
 me=o.data;uv=me.uv_layers.active.data;scale=1.
 if not physical:
  area3=sum(f.area for f in me.polygons);area2=0.0
  for f in me.polygons:
   q=[uv[j].uv for j in f.loop_indices];area2+=abs(sum(q[j][0]*q[(j+1)%len(q)][1]-q[(j+1)%len(q)][0]*q[j][1] for j in range(len(q))))*.5
  scale=math.sqrt(area3/max(area2,1e-12))/.128
  for v in uv:v.uv*=scale
 bm=bmesh.new();bm.from_mesh(me);nonman=sum(not e.is_manifold for e in bm.edges);zero=sum(f.calc_area()<1e-11 for f in bm.faces)
 if nonman and o.name.startswith('Thong_tail'):
  # End-cap boundary loops are intentional from curve conversion; fill remaining loops and recalc.
  boundary=[e for e in bm.edges if e.is_boundary]
  if boundary:bmesh.ops.holes_fill(bm,edges=boundary,sides=0);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(me);me.update()
  nonman=sum(not e.is_manifold for e in bm.edges);zero=sum(f.calc_area()<1e-11 for f in bm.faces)
 bm.free();me.calc_loop_triangles()
 rows.append(dict(name=o.name,vertices=len(me.vertices),triangles=len(me.loop_triangles),nonmanifold_edges=nonman,zero_area_faces=zero,uv_scale=scale,uv_seam='heel wrap' if o.name.startswith('Calfskin_upper') else 'physical' if physical else 'smart'))
 assert zero==0 and nonman==0,(o.name,zero,nonman)
# Selection-only export excludes cameras, room, staging floor.
bpy.ops.object.select_all(action='DESELECT')
for o in foot:o.select_set(True)
bpy.ops.export_scene.gltf(filepath=str(p/'Hedeby_Type6_Footwear.glb'),export_format='GLB',use_selection=True,export_materials='EXPORT',export_apply=False)
f=p/'Hedeby_Type6_Footwear.glb'
with f.open('rb') as h:
 magic,ver,length=struct.unpack('<4sII',h.read(12));assert magic==b'glTF' and length==f.stat().st_size
 ln,typ=struct.unpack('<I4s',h.read(8));assert typ==b'JSON';d=json.loads(h.read(ln))
assert len(d['images'])>=5,(len(d['images']),d.get('images'))
assert len(d['meshes'])==len(foot)
(p/'Footwear_Validation.json').write_text(json.dumps(dict(meshes=rows,total_triangles=sum(x['triangles'] for x in rows),images=len(d['images']),glb_bytes=f.stat().st_size,staging_render_only=True),indent=2))
print(json.dumps(dict(total_triangles=sum(x['triangles'] for x in rows),nonmanifold=sum(x['nonmanifold_edges'] for x in rows),images=len(d['images']),glb_bytes=f.stat().st_size)),flush=True)
bpy.ops.wm.save_as_mainfile(filepath=str(p/'Hedeby_Footwear_Portable.blend'))
s.cycles.samples=32;s.render.filepath=str(p/'Hedeby_Portable_Preview.png');bpy.ops.render.render(write_still=True)
