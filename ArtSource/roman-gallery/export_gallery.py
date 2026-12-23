import bpy,struct,json
from pathlib import Path
p=Path(__file__).resolve().parent
bpy.ops.wm.open_mainfile(filepath=str(p/'Roman_Arena_Gallery_Staging.blend'))
bpy.ops.object.select_all(action='DESELECT')
objs=list(bpy.data.collections['Roman radial vaulted gallery staging'].objects)
assert len(objs)==20 and len({o.data.name for o in objs})==1
for o in objs:o.select_set(True)
bpy.context.view_layer.objects.active=objs[0]
bpy.ops.export_scene.gltf(filepath=str(p/'Roman_Arena_Gallery_Addon.glb'),export_format='GLB',use_selection=True,export_apply=False,export_materials='EXPORT',export_texcoords=True,export_normals=True,export_image_format='AUTO')
b=(p/'Roman_Arena_Gallery_Addon.glb').read_bytes()
magic,version,size=struct.unpack('<4sII',b[:12]);assert magic==b'glTF' and size==len(b) and version==2
size0,tag=struct.unpack('<I4s',b[12:20]);assert tag==b'JSON'
j=json.loads(b[20:20+size0]); assert len([n for n in j['nodes'] if 'mesh' in n])==20 and len(j['meshes'])==1
assert all(x.get('uri') is None for x in j.get('images',[]))
v=json.loads((p/'Gallery_Validation.json').read_text());v.update({'glb_nodes':len(j['nodes']),'glb_meshes':len(j['meshes']),'glb_embedded_images':len(j.get('images',[])),'glb_bytes':len(b)});(p/'Gallery_Validation.json').write_text(json.dumps(v,indent=2)); print(v,flush=True)
