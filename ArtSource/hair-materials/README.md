# Gladiators: Bloodlines of War — hair card material staging
Original dark-brown procedural hair atlas. These are neutral material/geometry swatches, not a hairstyle or a replacement for a specific fighter. Use only after evaluating the current project's skinned mesh, hairstyles and render pipeline. No third-party assets or paid generation used.
 
- Hair_Atlas_DarkBrown_RGBA.png: 4096×4096 straight alpha, sRGB color. Four U regions (0–.25, .25–.5, .5–.75, .75–1) contain dense body, accent, swept wisp, and flyaway groups. Root is image bottom / UV V=0; tip is image top / V=1. 877 individually varied strand paths.
- Hair_Atlas_Roughness.png: 4096×4096 linear roughness; invert to Unity smoothness if using a standard metallic/smoothness texture. Dielectric hair; do not set metallic.
- Hair_Atlas_Tangent_RGB.png: 4096×4096 linear encoded direction; R=0.5+0.5*du, G=0.5+0.5*dv, B=0.5. It is NOT a normal map. Use only with an appropriate anisotropic hair shader after validating tangent conventions, otherwise omit.
- Hair_Card_Staging.blend: editable demonstration featuring two layered tresses, 48 subdivided cards (7,680 triangles), packed color and roughness images and two-sided render. All units in meters. Not rigged or bound to a head. 
- Hair_Card_Swatches.glb: portable 7,680-triangle transparent mesh with 2 embedded maps, glTF 2.0; optional specular, anisotropy and IOR extensions require importer support. Raw source maps remain available.
- Hair_Tress_Render.png: actual Blender material preview (not a game screenshot).
- Validation.json: verified image dimensions, coverage and group regions.
- generate_hair.py / stage_hair.py / export_hair.py: editable regeneration sources.

Unity integration checklist: import RGBA as sRGB with Alpha Is Transparency; import directional and roughness textures as linear data. Test mip coverage and clipping threshold with existing renderer at gameplay distance and at portrait distance. Keep opaque scalp base mesh; dense root cards first, accent/flyaways last. Avoid hard front-facing planes and alpha sorting artifacts. Profile overdraw with several fighters visible at native 4K. Do not share this swatch's orientation/layout as a hair style across distinct fighters. Align cards to researched hairstyle silhouette and existing head/helmet rig; test movement, headgear collision, LODs, and close-up from multiple angles before merging. No current Unity checkout accessible in this stage, so no claim of in-game improvement.
