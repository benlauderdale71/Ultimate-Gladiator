# Character surfaces and full-body movement

### What changed

With capture enabled, each fighter draws movement from a distinct set of motion windows for A, S and melee D. The game still determines distances, strikes and contact timing. Specials and finishers reuse the fighter's motion windows. The performer contributes the transfer of weight, shoulder and hip turn, head motion, movement of the supporting arm, wrist travel, elbow direction, knee direction and raised foot movement. The supporting foot stays constrained to the floor. Two-handed grips remain coupled. C switches capture blending, including earlier capture layers, on or off.

These are retargeted references from a general movement library. A boxing transfer can drive a shield check and a reach can drive a thrust. The mappings are artistic approximations. Each row uses multiple takes, and several warriors draw on different parts of the same performance. The game has no new historical reenactment footage or individual actor sessions.

### Source windows

Each entry gives the CMU take and the central frame in the 120 Hz BVH conversion, counted from zero including the reference frame. Source frames are aligned to the game's contact beat. Left-side motions can be reflected to match the wielding hand. The exact side and window lengths are in [BakeBodyPerformance.cjs](../work/unity/BakeBodyPerformance.cjs).

| Fighter | A | S | D |
| --- | --- | --- | --- |
| Spartan | `144_07` · 2069 | `74_03` · 199 | `144_17` · 1426 |
| Samurai | `144_26` · 329 | `144_05` · 802 | `02_08` · 184 |
| Navy SEAL | `13_17` · 624 | `135_04` · 813 | Authored aim |
| Viking | `144_08` · 1109 | `74_04` · 171 | `02_09` · 296 |
| Mongol Archer | `79_08` · 161 | `74_05` · 161 | Authored aim |
| Crusader | `14_01` · 3782 | `74_06` · 181 | `02_08` · 487 |
| Roman Legionary | `144_27` · 194 | `143_24` · 621 | `02_05` · 527 |
| Zulu Warrior | `14_02` · 2792 | `141_14` · 259 | `144_18` · 1446 |
| Rajput | `13_18` · 937 | `144_07` · 157 | `02_07` · 1339 |
| Persian Immortal | `17_10` · 237 | `144_06` · 920 | `144_24` · 372 |
| Aztec Jaguar | `14_03` · 1734 | `144_25` · 415 | `02_09` · 553 |
| Māori Warrior | `80_10` · 181 | `13_18` · 2389 | `02_08` · 776 |
| Mamluk | `15_13` · 3548 | `14_02` · 3385 | `02_07` · 1433 |
| Highlander | `02_05` · 344 | `02_09` · 789 | `02_08` · 1098 |
| Ming Guard | `111_19` · 186 | `144_24` · 151 | `02_07` · 1631 |
| Janissary | `113_13` · 222 | `113_13` · 990 | `02_07` · 1906 |
| Musketeer | `144_20` · 386 | `144_18` · 2799 | `144_17` · 239 |
| Nubian Archer | `144_13` · 234 | `143_23` · 316 | Authored aim |
| Onna-Bugeisha | `144_14` · 300 | `144_09` · 1960 | `02_08` · 233 |
| Agojie | `144_21` · 265 | `144_10` · 955 | `02_07` · 1951 |

The data used in this project was obtained from [mocap.cs.cmu.edu](https://mocap.cs.cmu.edu/). The database was created with funding from NSF EIA-0196217.

Use the [Bruce Hahne BVH conversion](https://github.com/una-dinosauria/cmu-mocap/tree/09a07f54f3bbb58797325f009282d0b2048a2871/data). Keep the three-digit source directories. The game stores only game-specific, scale-normalized differences from the starting and ending pose, with the linear path removed. Each of the 57 windows has 33 samples and 35 channels. Three reserved aiming slots are empty. No raw BVH files are included.

### Geometry, shading and credits

The Samurai's four flared neck plates form a continuous surface under the rim of the kabuto. They add 7,680 triangles attached to the animated head. They are separate from the two shoulder guards. The body mesh report excludes these attachments.

The exposed faces use an adapted depth field, tangent detail and local color differences from **Infinite, 3D Head Scan by Lee Perry-Smith**, based on a work at www.triplegangers.com, released under [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/). See the [license reference](https://github.com/keijiro/InfiniteScan/blob/master/Assets/InfiniteScan/License.txt) and [source files in three.js r170](https://github.com/mrdoob/three.js/tree/r170/examples/models/gltf/LeePerrySmith). Credits are also included in the Windows player's StreamingAssets folder.

The bake projects the front shell, registers the eyes and samples relief from the scan UVs. The runtime fits the surface to individual landmark spacing, blends the depth and normals with the existing mesh, and tapers at the mouth, eye openings, beard or mask edges. The Aztec Jaguar mask is excluded from the scan fit. Existing full-body meshes, skeletons and facial identities remain in use. One reference head supplies detail to exposed areas.

### Reproducing the data

Use the repository root and the existing Node dependencies. For the facial bake, place `LeePerrySmith.glb`, `Map-COL.jpg` and `Infinite-Level_02_Tangent_SmoothUV.jpg` from r170 in one source directory. Omit `--check` to regenerate the corresponding asset.

```text
node work/unity/BakeFacialScan.cjs <scan-directory> --check
node work/unity/BakeBodyPerformance.cjs <cmu-mocap/data> --check
node work/unity/tests/CheckBodyPerformance.cjs
```

The last command works without external files. It checks the number of distinct windows, activity across landmarks, endpoint continuity, preserved ranged slots, dimensions and facial landmarks. The two visual comparison tools described in the [Unity guide](README.md) use native Unity renders. The videos are fixed-tick captures, independent of display frame rate.
