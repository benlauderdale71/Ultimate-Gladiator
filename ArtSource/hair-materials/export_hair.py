import bpy, json, struct
from pathlib import Path
p=Path(__file__).resolve().parent
bpy.ops.object.select_all(action='DESELECT')
o=bpy.data.objects['Two layered hair swatches']
o.select_set(True);bpy.context.view_layer.objects.active=o
# Export as a portable mesh and transparent material. Gloss direction remains available separately.
bpy.ops.export_scene.gltf(filepath=str(p/'Hair_Card_Swatches.glb'),export_format='GLB',use_selection=True,export_materials='EXPORT',export_animations=False)
with open(p/'Hair_Card_Swatches.glb','rb') as f:
    magic,ver,total=struct.unpack('<4sII',f.read(12)); n,typ=struct.unpack('<I4s',f.read(8)); gltf=json.loads(f.read(n))
assert magic==b'glTF' and ver==2 and total==(p/'Hair_Card_Swatches.glb').stat().st_size
assert len(gltf['meshes'])==1 and len(gltf['materials'])==1
assert len(gltf['images'])>=1 and all('bufferView' in i for i in gltf['images'])
assert gltf['materials'][0].get('alphaMode') in ['MASK','BLEND']
assert sum(gltf['accessors'][g['indices']]['count'] for g in gltf['meshes'][0]['primitives'])==7680*3
report=json.loads((p/'Validation.json').read_text());report['portable_glb']={'bytes':total,'triangles':7680,'embedded_images':len(gltf['images']),'alpha':gltf['materials'][0]['alphaMode'],'extensions':gltf.get('extensionsUsed',[])};(p/'Validation.json').write_text(json.dumps(report,indent=2))
print(report['portable_glb'])
