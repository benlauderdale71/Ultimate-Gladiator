import bpy,math,hashlib,json
from pathlib import Path
from mathutils import Vector
p=Path(__file__).resolve().parent
hdr=p/'qwantani_noon_puresky_4k.hdr'
assert hashlib.md5(hdr.read_bytes()).hexdigest()=='bc1b8591bb17f5e3896729ff92b2e74d'
bpy.ops.wm.open_mainfile(filepath=str(p.parent/'roman-scans'/'Roman_Arena_Scanned_Materials_Staging.blend'))
s=bpy.context.scene
def triangle_count():
 a=[o for o in s.objects if o.type=='MESH' and not o.hide_render]
 for o in a:o.data.calc_loop_triangles()
 return len(a),sum(len(o.data.loop_triangles) for o in a)
before=triangle_count();assert before==(87,291280),before
for obj in list(s.objects):
 if obj.type in ('LIGHT','CAMERA'):bpy.data.objects.remove(obj,do_unlink=True)
bpy.ops.object.camera_add(location=(-7,-6,2.8));camera=bpy.context.object;camera.data.lens=25;camera.rotation_euler=(Vector((6,7,5))-camera.location).to_track_quat('-Z','Y').to_euler();s.camera=camera
w=bpy.data.worlds.new('Photographic pure-sky midday illumination');s.world=w;w.use_nodes=True;nt=w.node_tree
bg=nt.nodes.get('Background');env=nt.nodes.new('ShaderNodeTexEnvironment');env.image=bpy.data.images.load(str(hdr));assert tuple(env.image.size)==(4096,2048)
coord=nt.nodes.new('ShaderNodeTexCoord');mapping=nt.nodes.new('ShaderNodeMapping');mapping.inputs['Rotation'].default_value[2]=math.radians(48);nt.links.new(coord.outputs['Generated'],mapping.inputs['Vector']);nt.links.new(mapping.outputs['Vector'],env.inputs['Vector']);nt.links.new(env.outputs['Color'],bg.inputs['Color']);bg.inputs['Strength'].default_value=1.0
env.image.pack()
s.render.engine='CYCLES';s.cycles.samples=128;s.cycles.use_denoising=False;s.view_settings.view_transform='AgX';s.view_settings.exposure=-.9
s.render.resolution_x=1280;s.render.resolution_y=720;s.render.resolution_percentage=100;s.render.image_settings.file_format='PNG';s.render.filepath=str(p/'Pure_Sky_Preview.png')
assert triangle_count()==before
bpy.ops.wm.save_as_mainfile(filepath=str(p/'Roman_Arena_Pure_Sky_Staging.blend'))
print('VERIFIED mesh unchanged; photograph 4096x2048, HDR checksum matches, no synthetic sun/double-lighting',flush=True)
(p/'Lighting_Validation.json').write_text(json.dumps({'mesh_objects':before[0],'rendered_triangles':before[1],'hdri_dimensions':[4096,2048],'source':'https://polyhaven.com/a/qwantani_noon_puresky','license':'CC0','source_md5':'bc1b8591bb17f5e3896729ff92b2e74d','source_sha256':hashlib.file_digest(hdr.open('rb'),'sha256').hexdigest(),'rotation_deg':48,'world_strength':1,'exposure_ev':-.9,'synthetic_sun_count':0,'unity_integration_verified':False},indent=2))
bpy.ops.render.render(write_still=True)
