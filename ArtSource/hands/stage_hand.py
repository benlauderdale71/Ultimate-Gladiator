import bpy,math,bmesh,json,random
from mathutils import Vector
from pathlib import Path
p=Path(__file__).resolve().parent
obj=next(o for o in bpy.context.scene.objects if o.type=='MESH');bpy.context.view_layer.objects.active=obj
# Source is already meter-scale. Center the public-domain sculpt for preview, keep precise original scale.
bb=[Vector(v) for v in obj.bound_box];center=sum(bb,Vector())/8
for v in obj.data.vertices:v.co-=center
obj.name='Dan Ulrich anatomical hand - 48k triangle LOD'
obj.data.update()
mod=obj.modifiers.new('Silhouette-preserving decimation','DECIMATE');mod.ratio=48000/len(obj.data.polygons)
bpy.ops.object.modifier_apply(modifier=mod.name)
for poly in obj.data.polygons:poly.use_smooth=True
bm=bmesh.new();bm.from_mesh(obj.data)
report={'source_triangles':1688576,'lod_triangles':len(bm.faces),'vertices':len(bm.verts),'nonmanifold_edges':sum(not e.is_manifold for e in bm.edges),'degenerate_faces':sum(f.calc_area()<1e-12 for f in bm.faces),'source_dimensions_m':[0.1508938074,0.065129824,0.2830280066],'lod_dimensions_m':list(obj.dimensions),'license':'CC0 1.0','source_sha1':'65eec629fb595c16fb0e455ea53ea0dc42d202ab'}
bm.free();assert 40000<report['lod_triangles']<52000
(p/'Hand_Validation.json').write_text(json.dumps(report,indent=2));print(report,flush=True)
# Sculpt has no UVs, skinning or textures. Neutral material is visual test only.
mat=bpy.data.materials.new('Neutral dermatological clay');mat.use_nodes=True
node=mat.node_tree.nodes.get('Principled BSDF')
node.inputs['Base Color'].default_value=(.42,.26,.17,1)
node.inputs['Roughness'].default_value=.56
node.inputs['Subsurface Weight'].default_value=.04
obj.data.materials.append(mat)
bpy.ops.object.select_all(action='DESELECT');obj.select_set(True)
bpy.context.view_layer.objects.active=obj
bpy.ops.export_scene.gltf(filepath=str(p/'Anatomical_Hand_Candidate_48k.glb'),export_format='GLB',use_selection=True,export_animations=False)
# render front and side with two neutral area lights
def aim(o,t):o.rotation_euler=(Vector(t)-o.location).to_track_quat('-Z','Y').to_euler()
def area(name,loc,e,size):
 bpy.ops.object.light_add(type='AREA',location=loc);o=bpy.context.object;o.name=name;o.data.energy=e;o.data.shape='DISK';o.data.size=size;aim(o,(0,0,0))
area('Soft key',(-.25,-.25,.27),2.8,.25);area('Soft fill',(.3,-.15,-.05),1.8,.22);area('Rim',(.05,.2,.25),2.5,.18)
bpy.ops.object.camera_add(location=(0,-.6,.025));cam=bpy.context.object;aim(cam,(0,0,0));cam.data.type='ORTHO';cam.data.ortho_scale=.39
s=bpy.context.scene;s.camera=cam;s.render.engine='CYCLES';s.cycles.samples=32;s.cycles.use_denoising=False;s.render.resolution_x=1000;s.render.resolution_y=1200;s.render.resolution_percentage=100;s.render.image_settings.file_format='PNG';s.world.color=(.10,.10,.10);s.view_settings.view_transform='AgX';s.render.film_transparent=False
s.render.filepath=str(p/'Hand_Front.png');bpy.ops.wm.save_as_mainfile(filepath=str(p/'Anatomical_Hand_Candidate_48k.blend'));bpy.ops.render.render(write_still=True)
cam.location=(.34,-.38,.13);aim(cam,(0,0,0));s.render.filepath=str(p/'Hand_ThreeQuarter.png');bpy.ops.render.render(write_still=True)
