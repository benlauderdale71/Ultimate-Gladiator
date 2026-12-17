# Gladiators: Bloodlines of War

## Open the project

1. In Unity Hub, add the folder containing `Assets`, `Packages` and `ProjectSettings`. Use Unity **6000.5.7f1**. The project uses the built-in render pipeline and legacy input.
2. Open **Assets → Scenes → Gladiators.unity**. The scene contains a BattleArena controller. The camera, lights, roster, gear and fighters are created when you enter Play Mode.
3. Press **Play** and focus the Game view. A 16:9 view at 1600 × 900 is the intended starting point. The Viking and Samurai are the default fighters.

| Screen | Controls |
|---|---|
| Roster | Left and Right change your fighter. Up and Down swap rows. Q cycles the CPU. J cycles four arenas. |
| Start | Enter starts a match. T starts practice with a full special meter. |
| Movement | Left and Right move, Up dashes, Down guards and Space jumps. |
| Combat | A and S are quick strikes. D uses the primary weapon. E uses a distance attack. F uses a full special meter. |
| Match | P pauses, R restarts and Esc returns to the roster. In practice, B toggles CPU guard. |

Try the Viking's **D S D** route at close range. Check the throwing axe with **E**, then use **F** in practice. Test with and without the training guard.

## Scope of the port

This is the first Unity implementation of the playable browser project. It contains 20 deformable fighter meshes, per-character weapons, four arena backdrops, roster selection, practice, computer opponents, health, armor, defense, combos, projectiles and meter-based specials. The 60 Hz simulation lives in `Assets/Scripts/Duel.cs`. The historical styles are game interpretations.

`Resources/Roster.json` comes from the browser game's combat profiles. Each model file stores the mesh, skin weights, 2K base color, 1K normals and 1K metallic/roughness data. The ten clips per fighter are sampled from the current game animations, including the existing motion-capture blend. Each clip has 20 poses and four attachment sockets for the hands, weapon and shield. The Unity view interpolates affine transforms and applies them on the CPU. The two extra toe helpers on the Ming Guard and Janissary follow the corresponding foot.

The backgrounds are image plates. The browser armory, complete lighting and cloth systems, original sound effects, gore, elaborate projectile models and the 3D arena props still need porting. The original full-resolution GLBs remain in the source project and are unnecessary for opening this Unity folder. No new performances were recorded.

## Validation and next checks

The five C# runtime scripts compiled against Unity 6000.5.7f1 assemblies. Headless tests matched 2,800 scripted damage, armor and energy outcomes with the browser simulation. A separate suite passed 1,287 checks, including 400 simulated matches. A second bake reproduced all 200 animation clips.

The editor licensing client did not connect during batch startup. Play Mode, actual shader compilation, Windows player builds, frame rate, hand placement, lighting and collision appearance still need in-editor testing. The included Windows ZIP for the browser-based edition is separate from this Unity project.

## Credits

The motion data was obtained from mocap.cs.cmu.edu. The database was created with funding from NSF EIA-0196217. Fighters and the original guardian lion were generated with Meshy. The original game uses Three.js to produce the captured pose transforms. The Unity project uses its own C# runtime. Project artwork and assets retain their respective rights and terms.
