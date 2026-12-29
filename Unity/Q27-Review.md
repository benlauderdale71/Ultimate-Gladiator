# Gladiators Q27c Windows review

29 December 2026 | Unity 6000.5.7f1 | Local Windows preview | Baseline [Q26](Q26-Review.md)

**Hold production release.** The original 420 grappling jumps and eight newly discovered failures cleared the expanded tests. All three Q27c Direct3D 12 runs met the frame deadline at first contact. Frame pacing elsewhere, Direct3D 11 performance, physical low-memory and second-GPU validation, and the 70% visual target remain open.

[Compare all 114 fighters](Logs/Gladiators-Q27c-Detail.html) · [Inspect the Sumo exchange](Logs/Exchanges-20261229-163510084/Sumo-Exchange.html)

## Grappling

When broad shoulders pitch forward over a nearly horizontal forearm, the hand enters from above to leave room for the return swing. Otherwise the arm starts under a rising guard or over a straight descending guard. The solver searches the sleeve for a two-link solution and checks the elbow, forearm, wrist, palm, reach and wrist angle. When a hand becomes pinched between two capsules, the solver tries eight directions from two elbow positions. Those retries retain the 50 mm motion limit. A sufficiently extreme pose can still take the existing fallback, which the test continues to count as a jump when it exceeds the limit.

An affected transition counts once if either elbow or wrist moves over 50 mm while seated. No thresholds were relaxed or poses excluded. A candidate that cleared the fast test but introduced two mirrored failures at +4 degrees was rejected. The final approach accounts for sleeve thickness relative to fighter size.

| Signed repeated turn | Transitions | Q26 affected | Q27 affected |
|---|---:|---:|---:|
| +2 and -2 degrees | 230,960 | 0 | 0 |
| +4 and -4 degrees | 221,264 | 0 | 0 |
| +6 degrees | 104,464 | 42 | 0 |
| -6 degrees | 104,464 | 32 | 0 |
| +8 degrees | 98,844 | 154 | 0 |
| -8 degrees | 98,844 | 166 | 0 |
| Total | 858,840 | 394 | 0 |

All eight repeated sweeps retained zero final overlaps over 2 mm, zero distant holds, zero releases and a 33 mm maximum shoulder adjustment. The twelve independent steps from half a degree through eight degrees in both directions covered another 598,400 transitions with zero flagged jumps. The original suite covered 1,457,240 transitions. This is a synthetic set of guards, stances and body dimensions. It cannot establish zero jumps in every fight.

### Wider coverage

The original stress count was 420 on Q25 and 394 on Q26. After Q27 cleared those tests, eight additional turn directions exposed eight failures at seven degrees. Q27b and Q27c include the correction for a forward lean. It cleared both the original and the additional tests.

| Additional signed turns | Transitions | Q27 affected | Q27b affected |
|---|---:|---:|---:|
| +1 and -1 degrees | 234,112 | 0 | 0 |
| +3 and -3 degrees | 227,000 | 0 | 0 |
| +5 and -5 degrees | 215,424 | 0 | 0 |
| +7 degrees | 101,420 | 6 | 0 |
| -7 degrees | 101,420 | 2 | 0 |
| Total | 879,376 | 8 | 0 |

Across [28 signed cases](Logs/Q27b-Grip.csv), the final solver passed 2,336,616 transitions. All cases finished with no seated gaps over 25 mm, overlaps over 2 mm or lost grips. The largest motions rounded to the 50 mm bound. The runner now pins both the seated counts and measured transitions for each of the 16 sustained turns. Each signed step runs in its own .NET process against Unity's managed assemblies.

## Mesh and rendering changes

- On the 94 expansion models, the body mesh now resolves shorter edges around shoulders, hands, legs and footwear. Curved midpoints use more relief on convex surfaces and less in concave folds. UV seams stay pinned. On the original 20, the arc of short convex edges changes and the distant mesh retains more curved splits.
- Shared shading varies skin pigmentation, surface relief, cloth and leather response, reflected light and metallic wear. Sampling follows the fighter in the bind pose and fades high spatial frequencies at distance.
- The pose worker and its caller can claim a queued range exactly once. The caller can process work still waiting for a thread. The fighter waits for every running range before upload. The expansion mesh also distributes the additional midpoints across workers after the grip adjustments.
- The worker test passed 4,096 alternating partitions, propagated a worker failure and successfully ran the next job. Across 20 rigs and 5,351,988 position and normal checks, maximum numerical error was below 0.0000002. The 77-head stress run covered 14,063,230 normal comparisons and 37,121 matching UV duplicates. The separate field fit checks on 93 non-Sumo expansion bodies found zero inversions and zero split UV seams in 486,190 comparisons.

## Automated checks

The source suite completed all 28 scripts, including 201,395 command checks, 38,646 bouts with all 6,384 moves started and 168,300 seeded balance trials. The controller probe found no physical device. The simulated controller harness is separate from physical latency testing. The standalone shader compiler completed 20 checks. The Node tests recorded 17 passes and one platform-specific skip.

## Intermediate Windows runs

The initial Q27 Windows run is preserved separately. It used Direct3D 12 on a GTX 1080 Ti at 3840 by 2160 with 2x MSAA and full maps. All 57 Arcade pairings averaged at least 60 FPS, with 55 late frames out of 5,472. The 90-second Viking and Samurai simulation averaged 86.59 FPS with 275 late frames out of 7,794. The first contact took 15.605 ms and two frames in the contact window missed the deadline. The worst frame in the run took 37.208 ms. The 22-second Direct3D 11 repeat took 88.478 ms at first contact, including 79.351 ms between Unity updates.

That build passed the 114-fighter cast, map recovery, session, recording and review checks. The [Q27 image comparison](Logs/Gladiators-Q27-Detail.html) against Q26 showed +1.78% portrait fine contrast and +0.53% body fine contrast on average. The body mesh had 15.85% more triangles on average for the 94 expansion fighters. These results preceded the final curvature shading, changes to the preferred graphics API and forward-lean correction.

Q27b prioritizes Direct3D 12 when supported. The launcher accepts --dx11 and --dx12 to force a particular backend. The shared lighting pass uses the change in camera-space surface normal relative to the pixel footprint to distinguish ridges from grooves. It suppresses the effect on steep silhouettes and sharp normal discontinuities. Shaded cloth gets a fill light tinted by the underlying material. The lighting patch now regenerates WindowsSurface.cginc including the previous indirect-light and fabric changes.

Q27b passed 57 of 57 Arcade averages with 3 late frames out of 5,472. The long simulation reached 94.45 FPS with 177 late frames out of 8,501 and an 11.815 ms first impact. The Q27b texture-upload, controls and recording suites passed. However, [the Q27b comparison](Logs/Gladiators-Q27b-Detail.html) showed that brightening shadows with an additive fill reduced average fine contrast by 3.64% in portraits and 1.05% in body shots relative to Q26. Q27c replaces that fill with proportional lighting and directional surface relief. The grip code is identical in Q27b and Q27c.

## Q27c visual results

The [interactive comparison](Logs/Gladiators-Q27c-Detail.html) preserves 456 original HD images of all 114 fighters across both builds. It supports a sliding split, version toggles, actual size and five area shortcuts per fighter. Keep the companion frame directory beside the HTML. The camera captures use 1920 by 1080 pixels. The [camera results](Logs/Gladiators-Q27c-Detail.csv) include all 228 pairs and the [area results](Logs/Gladiators-Q27c-Detail-areas.csv) include 570 crops.

| Q27c relative to Q26 | Fine contrast | Edge contrast | Chroma | Fighters with higher fine contrast |
|---|---:|---:|---:|---:|
| Portrait | +3.73% | +9.37% | +7.09% | 109 |
| Full body | +1.05% | +1.32% | +2.46% | 109 |
| Head and helmet | +1.37% | +1.31% | +2.32% | 104 |
| Arms and chest | +2.50% | +3.08% | +7.46% | 110 |
| Waist and gear | +3.06% | +4.45% | +5.96% | 109 |
| Legs | +3.20% | +4.68% | +7.55% | 107 |
| Footwear | +1.43% | +1.66% | +3.84% | 105 |

Each percentage averages the per-fighter change. Fine contrast compares luminance with the four adjacent pixels. Edge contrast uses a four-pixel gradient. Chroma measures the range of RGB channels. The two camera views include the background. The five area comparisons use fixed horizontal bands 640 pixels wide across the middle of both stance frames. Poses, silhouettes, camera framing and JPEG encoding can affect the results. Clipped pixels averaged 0.0034% for the new portraits and 0.0064% for stances.

None of the 228 whole-image comparisons reached +70% on any of those measures. Six fighters had lower fine contrast in at least one view. They were Spartan, Athenian Hoplite, Roman Gladiator, Macedonian Phalangite, Carthaginian Warrior and Winged Hussar. The largest portrait decrease was 3.79% on Roman Gladiator. The largest body decrease was 0.98% on Carthaginian Warrior. The Sumo shoulder still shows a sharp contour and the SEAL vest appears rigid. The lighting pass does not replace the underlying sculpts or clothing rigs.

Expansion body triangle counts increased between 9.93% and 29.07%, averaging 15.85%. These are measured on the generated meshes before garment cuts, comparing the actual outputs from each build. The original 20 use different mesh logic and are excluded from that statistic. The 70% per-fighter target remains open. No calibrated photorealism score is available.

## Q27c frame timing

On an i9-9900K with a GTX 1080 Ti, the [hardware run](Logs/Hardware-20261229-161806127/result.json) matched all 491 package files before and after measurement. Full textures and 2x MSAA were active at 3840 by 2160. These are offscreen render timings, excluding physical input and display latency. The build completed with zero errors and 13 warnings about possible uninitialized values on early shader returns. The flagged branches in material13, skinReturn, relief9 and wounds10 return explicit values. The warnings remain open for review on other hardware.

| Run | Mean FPS | Late / measured | First hit | Worst frame |
|---|---:|---:|---:|---:|
| Q26 Arcade, 57 pairs | 77.07 | 333 / 5,472 | — | — |
| Q27c Arcade, 57 pairs | 83.70 | 3 / 5,472 | — | — |
| Q26 D3D12, 90 s | 45.20 | 2,788 / 4,069 | 12.18 ms | 335.29 ms |
| Q27c D3D12, 90 s | 93.35 | 227 / 8,402 | 11.60 ms | 28.54 ms |
| Q27c D3D12, 22 s | 88.78 | 119 / 1,954 | 11.20 ms | 44.27 ms |
| Q27c automatic D3D12, 90 s | 89.44 | 300 / 8,050 | 11.02 ms | 31.94 ms |
| Q27c D3D11, 22 s | 38.07 | 640 / 838 | 28.64 ms | 228.79 ms |

All 57 Arcade pairs averaged at least 60 FPS, and 54 met every deadline. The slowest average was 71.43 FPS. All three Direct3D 12 simulations met the first contact deadline throughout the measured impact window. With no graphics override the player chose Direct3D 12 level 12.1. Its worst frame occurred at frame 2,449. The slowest frame in the forced 90-second run occurred at frame 7,641, with 25.23 ms in update. The D3D11 first contact included an 18.81 ms wait between updates. No GPU timestamps were returned. The CPU and driver contributions cannot be fully separated. The previous Q26 long run was unusually slow, with an earlier run at 82.02 FPS. Host load varied, so a direct ratio would overstate the certainty of the gain.

## Recovery and playback

All 114 full-quality fighters loaded with matching texture paths. In a separate stress run, the test interrupted a second texture upload on every fighter, kept the fallback active under simulated pressure, and allowed full textures to return after pressure cleared. Twenty original fighters used base maps. The 94 expansion fighters used reserve maps. All 114 restored their full texture paths. Seven damaged traces were rejected. This fault injection did not exhaust physical RAM or GPU memory. Image differences after recovery averaged 8.43/255 in portraits and 0.83/255 in stances. Pose and framing differed, so the evidence establishes asset restoration without establishing pixel equality.

Session, AI, controls and recording tests passed. Five complete contact traces covered 5,786 samples with zero recorded crossings, overlaps or untraced tails. Four 300-frame exchanges and a 900-frame Sumo sequence completed. The review controls passed all 23 contact links. The rebuilt guide includes 114 profiles, 114 unique portraits, 176 attack images and 18 arenas. Some selector, environment and pose references in the guide come from earlier builds. The HD comparison uses the two named player builds only.

Only one physical GPU model was available. Direct3D 11 and 12 on this machine count as one device. The acceptance test requires another model running the identical package and zero missed deadlines. No physical controller was available.

## Reproduction

Use PowerShell from the repository root. Build the reserve maps and Q27c Windows player with the README instructions. For the native performance tests, run one player at a time. The hardware acceptance script reports a failure when a run misses the frame deadline or lacks a second GPU model.

~~~powershell
$t = "work/unity/tests"
$v = @{Variant="QualityPreviewQ27c"; ExpectedBuild="QualityPreview / Q27c-29Dec"}
node work/unity/BakeSurface.cjs --check
node "$t/CheckUnityBuild.cjs" Unity/Logs/Editor.log Q27c
& "$t/CheckCinemaShaders.ps1"
& "$t/CheckSkinPalette.ps1"
& "$t/CheckFaceRelief.ps1" -Stress
& "$t/CheckFieldSculpt.ps1"
& "$t/CheckGripSweep.ps1"
& "$t/CheckGripSweep.ps1" -Stress
& "$t/CheckGripSweep.ps1" -Rolling
& "$t/CheckGripSweep.ps1" -Rolling -Stress
& "$t/CheckGripSweep.ps1" -Rolling -Intermediate
& "$t/CheckGripSweep.ps1" -Rolling -Stress -Intermediate
& "$t/VerifyPlayer.ps1" @v -Api D3D12 -RequireFaces -DetailedProof
& "$t/VerifyPlayer.ps1" @v -Api D3D12 -RequireFaces -CastOnly -RetryMaps -RestoreMaps
& "$t/VerifySession.ps1" @v -Complete
foreach ($api in "D3D12","D3D11") {
    & "$t/MeasurePlayer.ps1" -Variant $v.Variant -Api $api -Pairs Viking -MotionUhd -DurationSeconds 22
}
& "$t/MeasurePreviewHost.ps1"
~~~

For visual review, pass the Q26 and Q27c full-quality cast directories to CompareCastHD.cjs, followed by the tags Q26 and Q27c and a new HTML destination. Run CheckCastHD.cjs with that destination and the same two directories. Keep the matching MoveGuide.json in Unity/Logs and the generated frame folder beside the HTML.

For another GPU, copy the identical build and the hardware evidence directory to a Windows machine with a different GPU model. Use MeasurePreviewHost.ps1 with -OtherRuns pointing at that directory. The checker compares package hashes, the rendering API and model identifiers.
