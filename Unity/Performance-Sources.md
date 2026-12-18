# Character surfaces and full-body movement

### What changed

Each of the 57 melee slots has a different source recording from the CMU Graphics Lab. Press C to toggle the capture contribution. Each strike uses the same take for the hips, chest, shoulders, head, elbows, hands, knees and feet. A return cut reflects lateral motion around the spine, preserving the planted leg and weapon hand. Contact constraints still determine where and when the weapon lands. Aim and release for ranged D attacks remain authored. Specials and finishers reuse that fighter's motion slots.

The earlier 13-clip auxiliary layer has been removed. There are still multiple takes by some of the same actors. This is retargeted capture, with movement such as a turn, lunge or check adapted to the fighter's weapon. The original subjects did not perform specific historical duels. No claim is made that the performers or motions are historically authentic.

### Boot motion and rifle contacts

The walking reference is the existing Navy SEAL Meshy rig, task 01a28501-f12e-7122-95b4-5fb8453e23f2. Run `node work/unity/tests/CheckBootRoll.cjs <walking.glb>` on the walking animation exported from that task. The 17 pitch samples use the right foot to toe vector over 23 to 79 percent of the clip. The solver subtracts the resting pitch and uses 28 percent of the excursion for a short fighting step, faded by ground clearance. The fighters share this pitch reference. Individual joint locations determine the placement of the boot, patella, elbow and wrist.

The SEAL uses two fitted glove surfaces in weapon space. The stock moves into a shoulder and sight constraint as the muzzle rises. Upper arm and forearm sections rotate around a solved elbow to meet the cuffs. The rifle aim, contact and recoil are still game animation.

### Source windows

Each entry gives the CMU take and the central frame in the 120 Hz BVH conversion, counted from zero including the reference frame. Source frames are aligned to the game's contact beat. Left-side motions can be reflected to match the wielding hand. R and L select the right and left hand. F and G select the right and left foot. The exact window lengths are in [BakeBodyPerformance.cjs](../work/unity/BakeBodyPerformance.cjs).

| Fighter | A | S | D |
| --- | --- | --- | --- |
| SPARTAN | `144_07` / 2069 L | `74_03` / 199 F | `144_17` / 1426 R |
| SAMURAI | `144_26` / 329 R | `144_05` / 802 F | `02_08` / 184 R |
| NAVY SEAL | `13_17` / 624 R | `135_04` / 813 F | Authored aim |
| VIKING | `144_08` / 1109 L | `74_04` / 171 F | `02_09` / 296 R |
| MONGOL ARCHER | `79_08` / 161 R | `74_05` / 161 F | Authored aim |
| CRUSADER | `14_01` / 3782 R | `74_06` / 181 F | `135_01` / 1131 R |
| ROMAN LEGIONARY | `144_27` / 194 R | `143_24` / 621 F | `76_01` / 769 L |
| ZULU WARRIOR | `14_02` / 2792 L | `141_14` / 259 F | `144_18` / 1446 R |
| RAJPUT | `13_18` / 937 L | `135_05` / 347 L | `144_28` / 1676 R |
| PERSIAN IMMORTAL | `17_10` / 237 R | `144_06` / 920 F | `144_24` / 372 R |
| AZTEC JAGUAR | `14_03` / 1734 L | `144_25` / 415 R | `86_04` / 5176 R |
| MĀORI WARRIOR | `80_10` / 181 R | `135_09` / 1317 R | `144_03` / 1755 R |
| MAMLUK | `15_13` / 3548 R | `56_06` / 427 L | `144_29` / 378 R |
| HIGHLANDER | `02_05` / 344 R | `124_07` / 480 R | `02_07` / 1474 R |
| MING GUARD | `111_19` / 186 R | `144_22` / 1645 L | `135_06` / 2341 R |
| JANISSARY | `113_13` / 222 R | `86_06` / 3506 F | `135_02` / 1152 R |
| MUSKETEER | `144_20` / 386 R | `144_12` / 2411 L | `144_11` / 3116 L |
| NUBIAN ARCHER | `144_13` / 234 L | `143_23` / 316 R | Authored aim |
| ONNA-BUGEISHA | `144_14` / 300 L | `144_09` / 1960 G | `144_04` / 2833 R |
| AGOJIE | `144_21` / 265 R | `144_10` / 955 G | `135_10` / 1348 R |

The data used in this project was obtained from [mocap.cs.cmu.edu](https://mocap.cs.cmu.edu/). The database was created with funding from NSF EIA-0196217.

Use the [Bruce Hahne BVH conversion](https://github.com/una-dinosauria/cmu-mocap/tree/09a07f54f3bbb58797325f009282d0b2048a2871/data). Keep the three-digit source directories. The game stores only game-specific, scale-normalized differences from the starting and ending pose, with the linear path removed. Each of the 57 windows has 33 samples and 35 channels. Three reserved aiming slots are empty. No raw BVH files are included.

### Geometry, shading and credits

HSRD-100 by Digital Reality Lab (www.digitalrealitylab.com), licensed under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). [Source revision and archive paths](https://huggingface.co/datasets/digitalrealitylab/HSRD-100/tree/d4d8029fd97e4823573555a5812743d21553693a/data). No endorsement is implied.

The scan registration uses upper and lower arms, thighs, calves and waist-to-clavicle cross sections from HSR0042-Body-045 and HSR0081-Body-074. Both LOD0 meshes have about one million triangles. The game reads a compact fit for each warrior at load time. The offline bake transfers the measured cross sections into the existing bind pose, scaled independently for each character. It retains relief on outer layers, uses smaller offsets beneath heavy fur and the Agojie's sash, welds texture seams and rotates normals with the surface. Both standard and refined 3D meshes receive this fit. The standalone GLBs, rig, source topology and wardrobe are unchanged. The 2D illustrations are unchanged.

The four additional depth and relief fields come from HSR0040-Body-074, HSR0042-Body-045, HSR0081-Body-074 and HSR0102-Body-073. A projection in eye-relative coordinates removes pose and lighting before blending the local shape and skin variation. Eye openings, lips, beard transitions and helmets have separate masks. Exposed body skin also uses a filtered patch from HSR0042. Raw scans, photographs and personal metadata are excluded from the repository.

The Samurai's four flared neck plates form a continuous surface under the rim of the kabuto. They add 7,680 triangles attached to the animated head. The old lower rim is tucked inside the flared plates. They are separate from the two shoulder guards. The body mesh report excludes these attachments.

The exposed faces use an adapted depth field, tangent detail and local color differences from **Infinite, 3D Head Scan by Lee Perry-Smith**, based on a work at www.triplegangers.com, released under [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/). See the [license reference](https://github.com/keijiro/InfiniteScan/blob/master/Assets/InfiniteScan/License.txt) and [source files in three.js r170](https://github.com/mrdoob/three.js/tree/r170/examples/models/gltf/LeePerrySmith). Credits are also included in the Windows player's StreamingAssets folder.

The bake projects the front shell, registers the eyes and samples relief from the scan UVs. The runtime fits the surface to individual landmark spacing, blends the depth and normals with the existing mesh, and tapers at the mouth, eye openings, beard or mask edges. The Aztec Jaguar mask is excluded from the scan fit. Existing full-body meshes, skeletons and facial identities remain in use. This earlier scan still contributes fine relief and a fraction of the overall shape.

### Weapon and guard performances

Each fighter has an independent Meshy Prime study for the primary weapon. The [prompts](../work/unity/WeaponPrompts.json) follow fighter ID order. Each 3.5 second request was animated on the corresponding biped rig. These are generated interpretations of the game's techniques. They have no historical or performer certification. The [study table](../work/unity/WeaponStudies.csv) reports the estimated action frame, peak smoothed movement in the source channels before blending and the SHA-256 value of each GLB. The algorithm removes whole-body heading changes before extracting relative motion. Rebuilding the exact study requires the original GLB. Running the game only requires the compact baked channels committed with the project.

The game uses the relative movement of the trunk, pelvis, elbows and knees. The animation clock aligns each study to the strike, then returns to the authored recovery. Absolute foot travel and the weapon's hand path stay under the game rig's control. A smaller contribution on the three ranged characters preserves aiming. The guard layer uses [20 separate CMU windows](../work/unity/GuardTakes.csv) in addition to the 57 melee sources. Guard windows were selected for balance and weight transfer. Their original recordings were made for general movement studies.

### Render surface

The high detail mesh divides each triangle of the animation cage into four. It samples the two licensed full-body scans in joint coordinates. Each side has independent shoulder, elbow, hip and knee frames. A ninth frame follows the torso. A continuity mask protects clothing, armor edges and joint ends. The mesh retains the game's original rig, outfit, texture coordinates and silhouette outside these regions. The core column counts vertices that receive the full radial projection. There can be zero on armored fighters. The result is a hybrid body surface, with two source anatomies shared across the roster.

### Reproducing the data

Use the repository root and the existing Node dependencies. For each HSRD identifier above, extract the matching -Scan-LOD0.zip under data/HSRxxxx/HSRxxxx-Body-xxx/scans into a shared directory. Keep the OBJ and the diffuse PNG together. For the facial bake, place `LeePerrySmith.glb`, `Map-COL.jpg` and `Infinite-Level_02_Tangent_SmoothUV.jpg` from r170 in one source directory. Omit `--check` to regenerate the corresponding asset.

```text
node work/unity/BakeShell.cjs <hsrd-directory> --check
node work/unity/BakeGuards.cjs <cmu-mocap/data> --check
node work/unity/BakeWeaponStudies.cjs <folder-of-Prime0.glb-through-Prime19.glb> --check
node work/unity/tests/CheckStudies.cjs
node work/unity/BakeScanFit.cjs <hsrd-directory> --check
node work/unity/BakePortraits.cjs <hsrd-directory> --check
node work/unity/tests/CheckScanFit.cjs
node work/unity/BakeFacialScan.cjs <scan-directory> --check
node work/unity/BakeBodyPerformance.cjs <cmu-mocap/data> --check
node work/unity/tests/CheckBodyPerformance.cjs
```

The last command works without external files. It checks the number of distinct windows, activity across landmarks, endpoint continuity, preserved ranged slots, dimensions and facial landmarks. The two visual comparison tools described in the [Unity guide](README.md) use native Unity renders. The videos are fixed-tick captures, independent of display frame rate.
