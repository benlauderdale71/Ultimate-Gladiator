import bpy,os,json
from pathlib import Path
p=Path(__file__).resolve().parent
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
bpy.ops.wm.stl_import(filepath=str(p/'Hand_Dan_Ulrich_CC0.stl'))
for o in bpy.context.selected_objects:
 print(o.name,len(o.data.vertices),len(o.data.polygons),tuple(o.dimensions),[tuple(v) for v in o.bound_box],flush=True)
bpy.ops.wm.save_as_mainfile(filepath=str(p/'Hand_High_Source.blend'))
