# Gladiators Q24 Windows review

29 December 2026 · Unity 6000.5.7f1 · QualityPreview / Q24-29Dec

**Hold production release.** This is a local Windows test build. A severe hand or arm jump is still possible when a held guard reverses quickly. The thresholds below are unchanged from [Q23](Q23-Review.md).

## Grappling

The solver projects the opponent’s forearm into a plane of height and distance from the pelvis. It uses that estimate of the space occupied during a turn to steer the elbow, forearm midpoint and wrist before they get trapped. The influence fades on oblique entry and against a high guard with limited space. The final pose still has to pass the original capsule tests, 33 mm shoulder limit, segment lengths, wrist flexion and purchase constraints.

| Test | Transitions | Elbow > 50 mm | Wrist > 50 mm | Q23 affected | Q24 affected |
| --- | ---: | ---: | ---: | ---: | ---: |
| Single steps in both directions, 0.5° through 8° | 598,400 | 0 | 0 | 0 | 0 |
| Sustained turns in both directions, 2° and 4° | 452,224 | 0 | 0 | 0 | 0 |
| Sustained +6° | 104,464 | 50 | 60 | 70 | 60 |
| Sustained −6° | 104,464 | 34 | 42 | 52 | 42 |
| Sustained +8° | 98,844 | 148 | 172 | 254 | 176 |
| Sustained −8° | 98,844 | 156 | 172 | 254 | 180 |

The fast cases fell from 630 to 458 affected transitions out of 406,616, a 27.3% reduction. Counting both joints separately gives 834 flags, down from 1,148. Of the 458 affected frames, 308 used a fresh pose and 150 carried a grip. The worst changes remained 567.5 mm at the elbow and 430.5 mm at the wrist. All four fast repeated-turn tests still fail. They recorded zero final grip overlaps above 2 mm, gaps above 25 mm or releases. These measurements use synthetic skeletons and collision proxies. They do not guarantee clean cloth or contact on every rendered frame.

The paired test and sweep now use separate compiler output directories per process. A first concurrent run collided on Test.dll. The table uses the subsequent isolated runs.

## Character rendering

Both fighter pipelines now distinguish directional sky and ground lighting, cloth grain, occluded folds, polished metal and skin. The shared head shading adds shape around the lower orbit, cheek hollow, nose and lips. These changes use existing meshes and material maps. The Sumo’s shoulder silhouette, clothing boundaries and some facial proportions still look synthetic.

Two earlier build attempts reported success despite an orphaned material sampler in the distant fighter pass. All distant variants now bind the grain texture directly. The final Unity build log passed with zero shader errors and 13 warnings about potential uninitialized values in skinReturn, material13, wounds10 and relief9. The separate Direct3D shader suite passed 20 checks. The new build-log test rejected both failed builds.

With competing workloads, Windows commit headroom fell below the 3 GiB recovery threshold. The first recovery test failed to restore 49 fighters immediately, and the following normal load selected base maps on its first fighter. The isolated rerun restored all 114 after a simulated failed texture upload and rejected six corrupted evidence logs. Under persistent memory pressure the game can still use lower resolution maps. The thresholds were retained.

## Gameplay and geometry

- All 6,384 moves started in 38,646 audit bouts. A separate 168,300-duel test covered 935 comparable pairings. None had a win rate of 80% or greater. All 3,648 delayed inputs linked.
- Tests passed for body continuity, contact, drape, leg motion, fitted surfaces, facial relief, the skin palette and stroke paths. The 93 non-Sumo expansion models recorded zero inversions, shifted eye vertices or separated UV seams. Separate Sumo, Imperial Guard and monk tests passed.
- Controller replay passed 2,832 simulated disconnect sequences plus five inactive cases. No physical controller was attached. Hardware input latency remains untested.

## Render evidence and pacing

All 114 normal-load portraits and all 114 standing views changed versus Q23. At 480 by 270 the mean absolute channel changes were 0.454 and 0.108 on the 0 to 255 scale, respectively. This is a subtle change. Pixel differences cannot measure perceived realism. Use CompareCastLighting.cjs with two full-quality cast directories, Q23, Q24 and a new HTML filename to inspect them.

The base rigs now solve steel clearance before their scheduled paired skinning work. The final contact audit and pinned recheck remain. The timing probe splits the post-submit wait at LateUpdate and the next Update. This interval includes scheduling, engine work and graphics waits.

The GTX 1080 Ti ran 57 pairs at 3840 by 2160 with full maps and two samples per pixel. The 5,472 frames averaged 104.54 FPS. 50 pairs had no late frames, with 69 late frames across the roster versus 14 on Q23. Pair 6 ran at 94.82 FPS with one late frame in 384.

The first 90-second Viking and Samurai run averaged 54.24 FPS with 2,488 late frames out of 4,883. Frame 87 took 95.200 ms, including 76.255 ms between LateUpdate and Update. The worst frame, 166, took 4,199.849 ms with 4,186.098 ms after submission. The isolated verification and package identity passed. The pacing and second GPU requirements failed.

Evidence folders are RosterFrames-Arcade-20261229-111526156 and FrameTest-20261229-112049952. Use the [Q23 reproduction commands](Q23-Review.md) with Q24 substituted for Q23 and run CheckUnityBuild.cjs on the latest editor log before player tests.
