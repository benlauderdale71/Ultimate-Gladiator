# Gladiators: Bloodlines of War for Unity

Open the `Unity` folder in Hub with **6000.5.7f1**, open **Assets/Scenes/Gladiators.unity**, then press **Play**. The scene creates the fighters, cameras, lights, venue and interface at runtime. Give the Game tab focus. Double-click the tab for a larger view.

For the full-resolution Windows textures, clone the complete repository and keep `work/heroes9` alongside `Unity`. The scene can still use the optimized textures when those source files are unavailable. No web server, browser, npm dependencies or account sign-in is required to run the built game.

## Simulation

Select both fighters and click Simulation or press F5 on the roster. Enter starts Arcade. Simulation uses one untimed life per fighter. P pauses, R starts a fresh simulation and Esc returns to selection. In the desktop player F10 requests 3840 × 2160 fullscreen with high quality. Actual output depends on the display and hardware. O cycles the normal quality presets.

Both controllers use the same combat rules. Skill, accumulated exertion and injury affect decision timing. Each controller weighs weapon reach, attack speed, guard condition, visible threats and armor. A simultaneous lethal exchange can kill both. The profiles are game estimates and the fight is a fictional reconstruction. The camera uses the existing arena and character assets.

## Controls

| Screen | Input | Action |
| --- | --- | --- |
| Roster | Arrows, 1–0, Page Up/Down, left click | Select a fighter. Page keys shift ten places. |
| Roster | Q, right click | Pick the opponent. |
| Roster | X, V | Compare attributes and range, inspect the selected fighter. |
| Roster or Armory | Enter, T | Start a first-to-two CPU match or practice. |
| Armory | Drag, Z or mouse wheel, N | Rotate, change zoom, cycle lighting. |
| Armory | U, K, R | Change detailed/classic model, pose or move repeat. |
| Armory | Y, B | Preview either full combo. The highlighted key shows the current strike. |
| Armory | L, W | Cycle slow, quarter and full playback speed. Hide or show weapons and shields. |
| Armory or fight | A, S, D, E, F | Preview or perform two close attacks, main weapon, distance attack and special. |
| Fight | Left, Right, Up, Down, Space | Move, dash, guard, jump. |
| Fight | Right + A | Driving check. Step forward to close the gap and push the opponent back. |
| Fight | Left + S | Pull counter. Retreat briefly and return with the second attack. Hits during recovery get a damage bonus. |
| Practice | B, L, R | Toggle guard, half speed or reset the drill. |
| Match | P, Esc, R | Pause, return to selection, restart. Enter also rematches after the final result. |
| Roster, paused match or practice | J | Cycle the four venues. |
| Display | G, C, O, I | Switch 3D/illustrated, toggle capture blending, choose quality or show frame and texture information. |
| General | H, M, F11 | Cycle gore/blood/clean, toggle audio, change full screen in the player. |

Start with **T** and try the Viking's **D S D** sequence, then **E** and **F**. The readout shows the hit location, health lost, damage absorbed and armor wear. The practice partner recovers between exchanges. [All fighters and combo routes](../Fighters.md).

## Arena and silhouette review

The four sets use new generated background paintings and a fixed orthographic projection. The Jade Gate retains its mesh guardians. The other backgrounds incorporate the major props directly. Rain and reflections, windblown petals, flames, the northern lights and airborne dust use the arena clock. The camera does not follow the fighters. A raised weapon may still cross the edge of the frame in an extended attack.

Each fighter has an individual art-directed stature and a four-region profile for the chest, waist, upper arms and thighs. The fit adjusts the original scan-refined mesh in bind space. Rig contacts and combat timing continue to use the authored anchors. The classic and illustrated modes omit these body changes. The Spartan, Crusader, Persian Immortal, Mamluk and Highlander also have shoulder-pinned mantles with spring-driven folds. These are a visual approximation. Fabric can cross other geometry, particularly in spins or falls.

For a repeatable review, open the Gladiators scene outside Play mode and select **Gladiators > Compare stage matchups**. It records 10 pairs of fighters at 1600 x 900, with identical practice inputs for each pair, no HUD and one simulation tick per encoded frame. The 18-second movie and 30 ready, strike and guard stills appear in Unity/Logs. Save the prior build's stills to a different directory before recording again. Run the following commands from the repository root with sharp installed.

```sh
node work/unity/tests/CheckStages.cjs
node work/unity/CompareStages.cjs Unity/Logs/Before21
```

Open **Bloodlines-Comparison.html** to select a pair and compare the previous and updated views at the same tick. **Bloodlines-Arenas.jpg** shows the first four pairs side by side. **StageStudy.mp4** shows all ten. The comparison includes changes to camera framing and fighter scale. It cannot isolate those effects from changes to the mesh.

## Equipment and clothing review

Use **Gladiators > Verify arena and fighters** in the editor and run `node work/unity/ReviewKit.cjs` at the repository root after a clean run. Open `Unity/Logs/Warrior-Equipment-Review.html`. With an optional directory of previous captures, e.g. `node work/unity/ReviewKit.cjs Unity/Logs/Before21`, the viewer opens on the SEAL's aim with both builds side by side. Click the comparison button to switch between paired views and the current build. Without a comparison folder it starts with the SEAL at low ready and raising the carbine. **Aim** shows both hands. Use **Full stance** for the feet and equipment, or **Portrait** for the face. Click a frame to enlarge it.

Verification checks the SEAL's wrist targets and tests rendered wrist vertices against the handguard during seven attack tracks. It exercises a step, reversal and stop on all 20 fighters and measures the stability of the cloth grid and its pinned edge. The solver deforms the existing garment surface. Thin layers, rigid armor and moving weapons can still intersect outside the tested contacts.

## Reviewing movement

[Weapon references and interpretation by fighter](Weapon-References.md)

### Comparing the two builds

[Scan, performance sources and per-fighter assignments](Performance-Sources.md) cover the new game-specific movement data, scanned facial relief and neck guard. Full-body movement blending is on by default. Unity applies the registered body shapes to both 3D quality levels at load time. Original GLBs remain available.

The interactive mesh viewer loads the subdivided Unity bind poses saved as Shell-N.bin by the editor verification run. The slider isolates the final projection, with displacement colors for inspection. The export rounds coordinates to 0.1 mm and displacements to 0.125 mm. It opens on the Samurai's reverse angle. Use **Studio**, **Reverse** and **Warm light** to compare the same angle in both builds. Slide the divider left for the new geometry. To generate the viewer, save the previous run's `Editor.log`, portraits and both profiles for all 20 warriors in a separate directory and follow the motion measurement instructions below.

For synchronized combo review, save the previous ten `Routes-N.mp4` files before recording. After recording the new ten, run `node work/unity/CompareCombos.cjs <previous-chapter-folder>` at the repository root. Open `Unity/Logs/Individual-Motion-Review.html` in a browser with H.264 support. Use the grip or footwork zoom for matching close-ups. Select one of the 40 routes, scrub the 96 ticks, or play it at quarter, half or full speed. The viewer embeds the local video files. Pause to compare exact frames as two playing video streams can drift.

### Combo recordings

**Gladiators > Record combo sequences** records both routes for each of the 20 warriors. The editor simulates attack buttons against a neutral practice opponent at a starting separation of 1.10 game units. The recorder checks each hit count and finisher, uses a fixed close camera, and writes a silent 64-second MP4 and ten chapters under Unity/Logs. Each chapter includes both routes for two warriors in roster order. The camera in a playable match still frames the entire lane. From the repository root, run `node work/unity/tests/CheckComboReplay.cjs` after recording to check the input order, hits, finishers, chapter durations and frame counts against the roster and editor log.

| Chapter | Fighters | Chapter | Fighters |
| --- | --- | --- | --- |
| [01](Routes-1.mp4) | Spartan and Samurai | [06](Routes-6.mp4) | Aztec Jaguar and Maori Warrior |
| [02](Routes-2.mp4) | Navy SEAL and Viking | [07](Routes-7.mp4) | Mamluk and Highlander |
| [03](Routes-3.mp4) | Mongol Archer and Crusader | [08](Routes-8.mp4) | Ming Guard and Janissary |
| [04](Routes-4.mp4) | Roman Legionary and Zulu Warrior | [09](Routes-9.mp4) | Musketeer and Nubian Archer |
| [05](Routes-5.mp4) | Rajput and Persian Immortal | [10](Routes-10.mp4) | Onna-Bugeisha and Agojie |

### Earlier technique footage (PR 5)

Watch each roster group in order. These are 60 Hz Unity renders of four practice matchups per clip.

[Spartan to Viking](Roster-1.mp4) · [Mongol to Zulu](Roster-2.mp4) · [Rajput to Māori](Roster-3.mp4) · [Mamluk to Janissary](Roster-4.mp4) · [Musketeer to Agojie](Roster-5.mp4)

[Compare the previous and current portrait renders](Unity-Comparison.jpg) · [See four close-ups](Warrior-Closeups.jpg) · [Inspect four frames per warrior](Warrior-Motions.jpg) · [Watch the Viking and Samurai](Combat.mp4)

Choose **Gladiators > Record all 20 techniques** outside Play mode. The scene renders the left fighter’s D and F inputs in practice, changing pairings every 2.2 seconds. The silent 44-second MP4 and five 8.8-second chapters appear in Unity/Logs. Each encoded frame advances one simulation tick. This records the animation timeline independently of real-time rendering performance. In a graphics-enabled batch editor, use CombatBatch.RecordRoster without -quit. The four columns on the frame sheet show seven ticks after D, the scheduled D strike, 22 ticks after D and the first scheduled F beat. A ranged release can precede impact.

These are arcade interpretations. The detailed rigs share capture data and add individual guards, close attacks, weapon handling, movement and recovery. Specials are fictional. Use **V** on the roster, then **R** and **L** to loop a technique and change speed. Use **T** to see it against another fighter. Classic and illustrated modes omit the extra joint corrections.

| Start | Left fighter | A / S / D | Motion to look for |
| --- | --- | --- | --- |
| 0.0 s | SPARTAN | Shield / Boot / Spear | Keep the shield up through the spear extension, then draw back behind it. |
| 2.2 s | SAMURAI | Check / Kick / Katana | Lift the katana with both hands, cut down through center and recover high. |
| 4.4 s | NAVY SEAL | Check / Kick / Carbine | Stay compact and let each shot move the shoulder before the sights settle. |
| 6.6 s | VIKING | Shield / Boot / Axe | Carry the axe outside the shield, then let the head drop past the hip. |
| 8.8 s | MONGOL ARCHER | Check / Kick / Bow | Shift off line during the draw and release several arrows in succession. |
| 11.0 s | CRUSADER | Bump / Kick / Sword | Load the two-handed sword on a diagonal and check the return. |
| 13.2 s | ROMAN LEGIONARY | Bash / Knee / Gladius | Advance behind the scutum and retract the gladius quickly after the thrust. |
| 15.4 s | ZULU WARRIOR | Bash / Knee / Spear | Lead with the shield before driving the short spear upward. |
| 17.6 s | RAJPUT | Feint / Bash / Talwar | Circle the talwar through the draw cut and lift the buckler on recovery. |
| 19.8 s | PERSIAN IMMORTAL | Check / Kick / Spear | Extend the spear over the lead leg and retrieve it along the same line. |
| 22.0 s | AZTEC JAGUAR | Bump / Reach / Club | Drop low under the weight of the club and follow through past contact. |
| 24.2 s | MĀORI WARRIOR | Tap / Punch / Taiaha | Alternate the taiaha line across successive beats with both hands linked. |
| 26.4 s | MAMLUK | Check / Punch / Saber | Bring the saber back across the body while pulling the weight away. |
| 28.6 s | HIGHLANDER | Bump / Swing / Blade | Take a longer load and let the heavy blade rise more slowly on recovery. |
| 30.8 s | MING GUARD | Check / Reach / Dao | Turn across the line to deflect, then redirect the dao on the return. |
| 33.0 s | JANISSARY | Tap / Kick / Blade | Cut upward from a compact guard and carry the body forward. |
| 35.2 s | MUSKETEER | Feint / Step / Rapier | Extend the rapier point before the torso with the free hand held back. |
| 37.4 s | NUBIAN ARCHER | Check / Punch / Bow | Hold a steadier draw through the single heavy arrow release. |
| 39.6 s | ONNA-BUGEISHA | Tap / Kick / Sweep | Start the naginata low and turn the shoulders through a wide return. |
| 41.8 s | AGOJIE | Tap / Kick / Blade | Rebound into the next short cut and change the line on alternating beats. |

The two directional attacks require 12 guard, a grounded fighter and a fresh attack. They take longer to start and recover. Releasing the direction after pressing the attack keeps the chosen move in the buffer. Normal combos keep their existing follow-ups. The pull counter moves through real game space, so the edge of the arena limits the retreat.

[Axe swing comparison](AxeStudy.gif) shows the recorded Viking mesh on the left and an offline reconstruction of the new pitch and weight transfer on the right. Both use the original textured geometry and the same swing clock, with a pause between loops. The study uses simplified props, lighting and skinning. It omits Unity's live cloth, foot solver, spring motion, damage effects and shaders.

For a gameplay capture, use **Gladiators > Record motion study** outside Play mode. This renders a silent ten-second MP4 in `Unity/Logs` at 60 frames per second. It exercises movement, a weapon strike, both directional attacks and a special with the Viking and Samurai in turn. Inspect the knees, weight transfer, glove sockets and recovery in motion. Run **Gladiators > Verify arena and fighters** separately for all twenty characters. The recorder also saves eight JPEG frames per take for contact inspection. The roster and strike sheets below were rendered by Unity.

The surface bake now includes a signed curvature channel for the material shader and the tessellated mesh. Run `node work/unity/BakeRidges.cjs` after changing the geometry. Run it with `--check` to compare the current meshes with the committed data.

## Build and verify

Use **Gladiators > Build Windows x64** with Windows IL2CPP support, the Visual Studio C++ tools and a Windows SDK. The editor exports to `Unity/Builds/Windows/Gladiators.exe`. Keep the accompanying data folder, DLLs and D3D12 folder with the executable. Exclude the Unity backup folder when distributing the build. Build output and editor caches are ignored by Git.

From the repository root on Windows, run the following checks.

```powershell
node work/unity/tests/CheckBodyPerformance.cjs
node work/unity/tests/CheckScanFit.cjs
node work/unity/tests/CheckStudies.cjs
.\work\unity\tests\Run.ps1
.\work\unity\tests\VerifyPlayer.ps1
```

The first two commands check the baked motion, body fits, UV seams and facial data. Run.ps1 compares 5,600 outcomes with the original combat engine (20 attackers × 20 opponents × 7 attack routes × 2 defenses). It checks health, armor, energy and remaining guard against both open and guarding opponents. The suite checks contact metadata across 14,100 contacts, including 2,800 ranged hits and 5,780 blocks. It also runs 1,347 assertions, including all 400 ordered CPU matchups. It needs Node.js and the .NET Framework compiler. VerifyPlayer.ps1 checks the packaged GLBs by SHA-256, then starts the built player with a graphics device and the optional `-gladiatorsVerify` switch. It exercises the shaders, 20 fighters, both motion sets, 16 illustrated poses per fighter, special contacts and first-to-two scoring. Its log is in `Unity/Logs/GladiatorsVerification.log`.

The runtime uses the built-in render pipeline, legacy input, fixed 60 Hz combat and a native C# presentation layer. Auto uses full maps on GPUs reporting at least 3,500 MB. Ultra requests full maps and 8x MSAA. Both Ultra and full-quality Auto run two garment constraint passes. Performance uses optimized maps and reduces shadows, weather and postprocessing. Hardware support and desktop size can limit the requested settings.

## Source and visual checks

The converted content is checked in. To regenerate it from the Windows and browser sources, use `npm ci`, `npm run build` and `npm run bake:unity`. The conversion checks the motion tracks against the assembled game. `node work/unity/BakePerformance.cjs --check` rebuilds and compares the packed 60 Hz performance tracks in memory. `BakeMotion.cjs` provides the shared Windows harness and the legacy reference clips.

Each fighter has 15 authored and 15 capture-blended tracks sampled at the simulation rate. They include dedicated dash, defeat, both combo finishers and distance stance. During rendering, cubic interpolation follows the combat clock and actual travel controls the footwork cycle. The runtime applies elbow and knee contouring, tabard gathering, facial motion and, on six fighters, individual hair or fur guides. Use **V** and **Z** twice to inspect a face, **K** to cycle stances and **R** to repeat a strike. **O** cycles graphics quality.

The rig retains outgoing motion during changes of pose. Each attack has a continuous acceleration curve between its authored strike frames. Verify arena and fighters samples these curves at one eighth of a tick for the seven attack tracks in each motion set. It checks for forward progress, fixed contacts and an exact end frame.

### Movement and contact

The detailed rig blends orientation separately from stretch around each bone’s weighted centre. Combo links accelerate between fixed hit ticks. The incoming hand path depends on the previous cut, check or repeated attack. A blocked projectile leaves the shooter’s wrist alone. The direction of a cut, hit location, armor and shield change how the defender turns or folds. Capture mode also blends movement from performed strikes into these tracks. During chained attacks the next clip picks up partway through its preparation and rejoins the authored trajectory at first contact. The foot solver stores a world-space plant along both floor axes and uses a short raised step when it runs out of reach.

### Performance sources

[Source recordings and reproduction steps](Performance-Sources.md) describe 57 melee recordings, 20 additional defensive recordings and 20 Meshy Prime weapon studies. In capture mode, hold Down to see a defensive weight transfer or press D to use the primary weapon. The generated clips inform weight, shoulder, hip and joint motion. The existing hand targets and floor contacts retain control of the weapon and feet. Scan surfaces are stored separately from motion.

Detailed warriors shift their weight during anticipation and follow-through. The chest and neck respond separately to a hit, while a low hit lowers the upper body. The same upper-body transform drives the grip sockets. Low kicks pivot from the hip toward the leg hit zone. The simulation still owns reach, health, hit ticks and movement. The render pass waits for both poses before positioning the effects at the face, torso, leading knee, shield or hand. Foot contact shadows follow the lowest points of each boot. The illustrated and classic modes retain their original animation.

[View the first special contact for each warrior](Strikes.jpg). The editor captures these frames in roster order, four per row, during **Gladiators > Verify arena and fighters**. The check compares reaction displacement at two update rates, tests that a frozen pose stays still, and checks that the rig settles after a block. It also checks the rendered contact poses and the foot positions.

### Warrior surfaces

The Samurai and Onna-Bugeisha now have three overlapping lacquered plates on each shoulder. Their control points follow nearby deformed vertices on a shared surface. The two guards add 5,760 triangles per fighter outside the main character mesh totals. Crease-aware smoothing treats coincident facial texture seams as a single surface and preserves steep edges. The Onna-Bugeisha and Agojie also receive local nose and jaw adjustments. The source GLBs are unchanged.

Each original rig has a per-vertex field in Desktop/Visibility.bytes. Run `node work/unity/BakeVisibility.cjs` after changing vertex order, positions or normals. Add `--check` for a deterministic comparison. The bake samples 96 directions and estimates local curvature at two scales. At runtime the vertex shader transports the direction of occlusion with the rig. The tessellated pass displaces mesh folds and picks local detail from the source textures, tapering the displacement at UV seams. In lower quality settings the same field affects shading without tessellation.

WeaponPath.cs adds four control points for each fighter to the existing captured tracks. The guard, preparation, arrival and follow-through drive the hand sockets. A two-link correction moves the elbows with the wrist offsets. The shield hand has its own lead on a bash. The two archers use different limb deflections, with the bowstring endpoints following the nocks. Timing still comes from Duel.cs. Verification checks rig bounds, head continuity and weapon travel. It does not certify historical form or prove edge contact at every distance.

Dyes.cginc filters by hue, anatomical region and surface type to keep costume accents off exposed skin. The material blends cool fill, ground bounce and grazing highlights. After changing facial hair guides, regenerate with `node work/unity/BakeGroom.cjs` and verify with `--check`.

After changing source geometry, run **Gladiators > Bake warrior surfaces** in Edit mode. The editor casts 48 visibility rays and eight thickness probes at each vertex of each detailed warrior. Keep the resulting `Anatomy*.bytes` files with their corresponding models. The two channels provide short-range occlusion, sheltered metal, and backlighting on thin skin. This calculation runs only during authoring.

[Mesh counts and combo measurements](Mesh-Checks.csv) list the triangle counts before GPU tessellation, added vertices, small closed facial loops and the largest single-frame change in head position on each route preview. Motion values are in fighter space. The hit counts come from separate simulated practice exchanges. The projection check compares the signed area of each nondegenerate affected triangle with the unprojected patch in the welded bind pose. It attenuates local offsets below 18% of the original projected area. This check cannot exclude collisions in animated poses. Guard and weapon columns record accumulated joint offsets sampled at 60 Hz. They test that each movement contributes to the pose.

Ultra and full-quality Auto subdivide the entire visible mesh. Together the 20 characters use 2,087,548 triangles before GPU tessellation, including seven patched boundary loops. The original 521,874 triangles serve as the animation cage and fallback. The new mesh uses two HSRD body scans with separate registration for each fighter. The shoulder, elbow, knee, ankle and chest fits fade into the garments and around joint ends. The refined surface adds relief to exposed facial areas, attaches the hair roots to the corrected surface and tucks the sleeve into the cuff. At sustained low frame rates Auto can drop to the base mesh during a match. Press **O** to choose Ultra for inspection. The rear view still shows uneven edges on the Samurai's shoulder plate. The Onna-Bugeisha has a light seam under the chin. The revised cuff covers the sleeve intrusion in her studio pose, but the extreme wrist angles still need visual checks.

On compatible GPUs, Ultra and full-quality Auto use screen-space adaptive tessellation. Subdivision follows the projected edge length, up to three segments in combat and seven in the Armory. Eye spacing sets the scale of the brow ridge, lids, cheek and nasal relief on the animated mesh. The Jaguar mask keeps its original contours. Seam vertices stay fixed. Performance uses the base geometry and omits the additional near-field shadows and fine texture samples.

Four 768 × 768 seamless maps encode surface slopes in red and green, pigment in blue and roughness in alpha. The fabric map uses different scales for fine weaves, heavy wool and common cloth. The metal map includes abrasion, hammer strikes and local polish. The renderer projects each map in the rig’s rest coordinates so the surface follows a moving fighter. Leather selection uses the source colour and material properties, so some warm brown fabrics can also show grain. The hair bake samples facial regions in the original UV layout and distributes scalp guides by triangle area. It adds 80,957 tapered guides across 16 warriors alongside the six original hair and fur sets. Some fighters use both. Painted features and the original GLBs remain part of the result.

Rebuild the detail maps and hair guides from the repository root using Node and sharp. Use `--check` to compare the saved assets without rewriting them.

```powershell
node work/unity/BakeFinish.cjs --check
node work/unity/BakeGroom.cjs --check
node work/unity/BakeSurface.cjs --check
node work/unity/BakeRidges.cjs --check
```

The editor also exports 768-pixel close-ups for every fighter under `Unity/Logs`. Press **O** to cycle to Ultra, **V** for the Armory, **Z** to zoom in and **N** to compare light setups.

[View the 20-warrior studio render](Warriors.jpg)

### Motion measurements

[Per-fighter results](Motion-Checks.csv) compare the PR 10 game (02c7f13) with this version. Both runs use the same set of seven attack tracks sampled at 60 Hz. For each warrior the verification scene advances seven attack tracks (A, S, D, E, F and both combo finishers). It tracks the RMS second difference of the head position, mean absolute horizontal travel of each sole while both successive samples are within 22 mm of the floor, and accumulated weapon tip travel. The final two columns give the number of low-foot pairs. Lower head and foot numbers can indicate smoother motion. They can also reflect deliberate changes in stance, speed or time in contact with the floor.

All 40 Armory previews showed smaller peak head travel per frame than PR 10. The mean peak fell from 55.38 to 47.37 mm at 60 Hz. The Persian Immortal D-A-D changed from 63.66 to 50.67 mm, the Mamluk D-D-A-S from 52.86 to 44.48 mm and the Agojie D-A-A from 52.79 to 44.49 mm. The paired viewer opens on D-A-D and provides buttons for all three.

Across the separate seven-track samples, the mean head second difference fell from 11.60 to 11.31 mm. Five fighters had increases, with the largest increase on the Onna-Bugeisha. Mean low-foot travel changed from 0.0648 to 0.0622 mm per measured pair. Eight fighters had small increases, at most 0.022 mm. The values are local-space measurements of fixed-time poses. They do not measure display performance, world-space skating or historical accuracy.

To reproduce the interactive report, keep the earlier verification log and all 20 original `Portrait-N.jpg` images and their `Profile-N--1.jpg` and `Profile-N-1.jpg` pairs in a separate folder. Use the same verification routine in both builds. Run `node work/unity/CompareMotion.cjs <earlier-folder>` from the repo root after the second verification. The tool reads `Unity/Logs/Editor.log` and saves `BodyFit-Review.html`, `Mesh-Checks.csv` and `Motion-Checks.csv` under `Unity/Logs`.

During a fight, the hips follow the projected stride phase. A moving head and chest share the correction for sudden changes of direction. The sole carries the plant until lift-off or the reach limit, when a short step releases the lock. Blocks and parries use separate hand compression and weapon deflection responses.

| Row | Left | Second | Center | Fourth | Right |
| --- | --- | --- | --- | --- | --- |
| 1 | Spartan | Samurai | Navy SEAL | Viking | Mongol Archer |
| 2 | Crusader | Roman Legionary | Zulu Warrior | Rajput | Persian Immortal |
| 3 | Aztec Jaguar | Māori Warrior | Mamluk | Highlander | Ming Guard |
| 4 | Janissary | Musketeer | Nubian Archer | Onna-Bugeisha | Agojie |

The editor also saves two extra lighting angles per warrior as `Profile-N--1.jpg` and `Profile-N-1.jpg`. The editor verification pass renders a 5 by 4 contact sheet to `Unity/Logs/Warriors.jpg` in roster order. It uses the detailed models, studio lighting, and the Armory face angles with hand-held gear hidden.

The stage, guardian statues, flames, precipitation volume and floor use fixed world coordinates. The combat camera stays fixed at a given aspect ratio during movement, strikes, knockouts and jumps. Fighter spacing uses the Windows projection at 197 drawing units per metre. Footwork and footfall sounds follow projected travel. Distant wings mirror the painted scenery. The player verification run checks all 1,200 fighter, motion, model and clip combinations at mid-clip, periodic endpoints, all 40 combo timelines and arena transforms through attacks, jumps and full separation.

To compare the 3D fighters to the original game, run `node work/unity/BakePerformance.cjs --reference` at the repository root. This takes independent samples of the final Windows mesh under `Unity/Logs/WindowsReference`. In the Gladiators scene, choose **Gladiators > Verify arena and fighters** outside Play mode. With the reference directory present, this checks every thirteenth vertex at 11 poses per fighter. The tolerance is 10 mm RMS per pose on the decoded source poses, before the new physique, boot, rifle and garment corrections. The final equipped poses are captured separately. Check the editor log for `GLADIATORS_VERIFY_START reference=True` and `GLADIATORS_VERIFY_COMPLETE errors=0`. The same comparison runs in player verification if the reference directory is present. These samples do not assess every transition, texture, or frame.

The portrait shader uses measured eye landmarks for gaze displacement, light reflections and under-eye shading. It also modulates the appearance of cloth under compression. The fighter shader includes a generated translation of the Windows lighting, material, skin, eyelid and damage functions. Run `node work/unity/BakeSurface.cjs` to regenerate it or append `--check` to check for drift.

The desktop material cues are rendered from the original sound generator at 48 kHz. Original fighter texture channels stream from the packaged models. The game implements its own lighting, gear, cloth deformation, collision clearance, effects and HUD in Unity. These can differ visually from the WebGL version. The automated checks measure content loading and gameplay behavior. Inspect silhouettes, weapon contact, skinning, frame rate and effects in motion for final art review.

## Credits

Motion data came from mocap.cs.cmu.edu. The database was created with funding from NSF EIA-0196217. Meshy generated the fighters and original guardian lion. The conversion tools use Three.js. The title font is Marcellus SC by Brian J. Bonislawsky DBA Astigmatic, distributed under the [SIL Open Font License](MarcellusSC-OFL.txt). Project artwork and assets retain their respective rights and terms.
