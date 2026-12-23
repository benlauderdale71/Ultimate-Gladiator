import bpy,bmesh,json
from pathlib import Path
from mathutils import Vector
p=Path(__file__).resolve().parent
source=next(o for o in bpy.context.scene.objects if o.type=='MESH')
mirror=source.copy();mirror.data=source.data.copy();bpy.context.collection.objects.link(mirror);mirror.name='Anatomical hand - mirrored counterpart'
for v in mirror.data.vertices:v.co.x=-v.co.x
bm=bmesh.new();bm.from_mesh(mirror.data);bmesh.ops.reverse_faces(bm,faces=list(bm.faces));bm.normal_update()
assert len(bm.faces)==48000 and all(e.is_manifold for e in bm.edges)
assert all(f.calc_area()>1e-12 for f in bm.faces)
bm.to_mesh(mirror.data);bm.free();mirror.data.update()
bpy.ops.object.select_all(action='DESELECT');mirror.select_set(True);bpy.context.view_layer.objects.active=mirror
bpy.ops.export_scene.gltf(filepath=str(p/'Anatomical_Hand_Mirrored_48k.glb'),export_format='GLB',use_selection=True,export_animations=False)
d=json.loads((p/'Hand_Validation.json').read_text());d['mirrored_counterpart']={'triangles':48000,'nonmanifold_edges':0,'degenerate_faces':0,'negative_scale_applied':False,'normals_reversed_after_mirror':True,'dimensions_m':list(mirror.dimensions)}
(p/'Hand_Validation.json').write_text(json.dumps(d,indent=2))
