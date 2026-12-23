# Character surfaces and full-body movement

### What changed

The 57 nonempty melee slots below each have a different recording from the CMU Graphics Lab. They supply the residual movement of the hips, chest, shoulders, elbows, knees and feet. Press C to toggle the performance layer. Every playable attack starts from the second baked track bank, which uses weapon and foot constraints without the shared capture layer. The older bank remains in the files for comparison with the original geometry fixtures. Both banks retain the original rig and common inverse kinematics code.

The three reserved D slots use fighter-specific choreography and weapon studies. The SEAL uses D for his knife and E for his rifle. Individual release keys drive E. Specials and finishers reuse movements within the same fighter. The browser build converts the individual sample windows to 29 channels at release time via WebStrikes.cjs. Its three reserved slots and 20 release curves are derived from weapon studies and authored poses.

The source windows are existing recordings. There are still multiple takes by some of the same actors. This is retargeted capture, with movement such as a turn, lunge or check adapted to the fighter's weapon. The original subjects did not perform specific historical duels. No claim is made that the performers or motions are historically authentic.

### Boot motion and rifle contacts

The walking reference is the existing Navy SEAL Meshy rig, task 01a28501-f12e-7122-95b4-5fb8453e23f2. Run `node work/unity/tests/CheckBootRoll.cjs <walking.glb>` on the walking animation exported from that task. The 17 pitch samples use the right foot to toe vector over 23 to 79 percent of the clip. The solver subtracts the resting pitch and uses 28 percent of the excursion for a short fighting step, faded by ground clearance. The fighters share this pitch reference. Individual joint locations determine the placement of the boot, patella, elbow and wrist.

The SEAL carries a combat knife in a single-hand guard. Only E switches to two fitted rifle gloves in weapon space. The stock moves into a shoulder and sight constraint as the muzzle rises. Upper arm and forearm sections rotate around a solved elbow to meet the cuffs. The rifle aim, contact and recoil are still game animation.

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

The Spartan portrait also uses the scan geometry and [lambertian image](https://github.com/keijiro/InfiniteScan/blob/master/Assets/InfiniteScan/Textures/lambertian.jpg). Game adaptations include remeshing, reshaping the eye sockets, removing covered portions, fitting new eyes, hair and helmet, and changing the color and lighting response. See the full attribution in StreamingAssets/InfiniteScan-License.txt.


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

## Spartan study and equipment surfaces

The previous 2048 x 2048 skin chart and three sets of radial measurements were adapted from the Digital Reality Lab HSR0042-Body-045 LOD0 scan cited above. The bake projects the arm and leg regions, rejects outliers, fills gaps, removes broad illumination variation and stores the residual texture and shape. Use the same HSRD directory as ScanFields.cjs. This earlier radial bake is superseded by the articulated limbs below.

The 144-sample guard reuses the Spartan's Meshy Prime study (Prime0.glb). Preparation and recovery samples drive five looping vector tracks. The strike is excluded. The guard also uses authored shoulder rotation, weight transfer and grip adjustments. This is a generated motion study with procedural editing.

The detailed material array uses [Metal Plate 02](https://polyhaven.com/a/metal_plate_02), [Oak Veneer 02](https://polyhaven.com/a/oak_veneer_02), [Brown Leather](https://polyhaven.com/a/brown_leather) and [Poly Wool Herringbone](https://polyhaven.com/a/poly_wool_herringbone) from Poly Haven under CC0. Each 2048 x 2048 layer combines two components of the OpenGL normal map, normalized diffuse luminance and roughness. The game adds metal wear, edging, stitching, dyes and wood grain in the shaders.

### Spartan head, rig and playback

The equipped Spartan uses five shared head meshes from `Hoplite.bytes`. The head and crest follow the animated skeleton. The face uses a cropped scan, fitted eyelids, separately rendered eyes and generated facial hair. The limbs, greaves, neck, sandals and mantle are separate animated surfaces. The underlying source mesh still supplies pose landmarks. The alternative display modes retain their own surfaces.

The equipped breastplate uses rigid sections in a shoulder and pelvis frame. The collar follows its upper outside seam. The skirt has a pleated cloth lining and two staggered rows of 21 leather strips with separate spring, twist and thickness controls. Each strip carries six flexible segments. The airflow and leg colliders drive the cape, which is pinned along the rear of the cowl. These are real-time approximations. The strips follow the cloth support and can still overlap under compression. The toe beds follow the shoe surface as it flexes.

The Spartan holds his rendered pose on zero-time impact frames. His wrist and elbow retain velocity through transitions. A separate rotation limit at takeoff turns the shaft and gripping hand around the same pivot and releases on attack. This changes the presentation without changing simulation ticks, damage windows or hit boxes.

To reproduce the portrait, place `LeePerrySmith.glb` and `Infinite-Level_02_Tangent_SmoothUV.jpg` from three.js r170 alongside `lambertian.jpg` from InfiniteScan in one scan directory. The source and attribution links are above. Run the following from the repository root. Omit `--check` to rebuild the packed asset.

```sh
node work/unity/BakeHoplite.cjs <scan-directory> --check
```

The shield strike, kick, thrust and throw have separate authored anticipation, extension and recovery curves. They use the existing animation clips and calibrated footwork. Spear actions retain measured pelvic transfer from the Spartan weapon study. Both hands have independent filters and the shield mount follows the palm.

In Unity, use **Gladiators > Check Spartan** for stills and movement tests. **Film Spartan** also records a fixed-step ten-second clip. **Measure Spartan** only checks the guard and attack tracks. It replaces the measurement file, so finish with a full recording before packaging a comparison.

The editor writes positions in tenths of a millimeter in fighter-local space to `Unity/Logs/Spartan/HopliteFit.csv`. Track -1 follows the Armory, -2 the five-second fight, 0 the guard and the other tracks the seven attack tests. The combat measurements exclude warm-up frames. The support widths are distances between opposite points of the support chart, excluding surface decoration. A held sample has both shoulders in the same local positions as the previous frame.

### Articulated Spartan

The equipped Spartan uses the MakeHuman base mesh, muscular targets, default skeleton and skin weights for his exposed arms and legs. The model and targets in `work/unity/human` retain their original source headers. The 2048 by 2048 diffuse chart is the middle-aged light-skinned male skin from the MakeHuman CC0 system asset pack. The fitted character uses these source assets under CC0.

- [MakeHuman geometry, targets and skeleton](https://github.com/makehumancommunity/makehuman/tree/master/makehuman/data)
- [MakeHuman system assets](https://files.makehumancommunity.org/asset_packs/makehuman_system_assets/makehuman_system_assets_cc0.zip)

Run `node work/unity/BakeAthlete.cjs` to bake the limbs and skin chart. Add `--check` to compare the generated data to the Unity resources without writing them. The bake checks the topology for open cuts outside the upper arms and thighs. It retains the original UV islands while subdividing and normalizing up to four joint weights per vertex.

The runtime uses 27 weighted joints per side. The existing combat clips still control the shoulders, hips and weapon timing. A continuous weighted surface runs across the elbow and wrist and over all five digits. The grip shifts around the shaft during extension and each finger opens during the throw. Skin contact uses a cylindrical approximation of the wrapping. The leather straps follow a sampled instep profile. The skirt strips and mantle use the measured shape of the thighs with simplified contact volumes. Fast movement and overlapping layers can still cause clipping.

The legacy hand shader, hand geometry and radial limb fields are retained in `work/unity/legacy` outside Unity Resources. The old bake tools point to that directory.

The wrist angle now compares the elbow-to-wrist vector with the wrist-to-middle-knuckle vector. The earlier control pointed at the center of the shaft and cannot supply a comparable measurement. The study includes the previous Armory angle, a side view and close-ups during extension. The player also reports the direction of the heel and toe from the deformed shoe, or the sole of the barefoot fighter.

Keep the previous clip, stills and pose data in `Unity/Logs/SpartanBeforeSkeleton`, with the corresponding player log named `Verify.log`. Use **Gladiators > Film Spartan**, then **Gladiators > Build Windows x64**. Run `work/unity/tests/VerifyPlayer.ps1` followed by `node work/unity/SpartanReview.cjs` from the repository root. Verify the packaged player comparison with `node work/unity/SpartanReview.cjs --check`. The main recording uses 60 samples per second. The attack reel plays at half speed.
