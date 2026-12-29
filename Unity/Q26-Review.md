# Gladiators Q26 Windows review

29 December 2026 · Unity 6000.5.7f1 · QualityPreview / Q26-29Dec · Local Windows preview

**Hold production release.** The remaining jumps are visible at fighting distance. The request for at least 70% more photorealism on each fighter remains unverified. The reference for this pass is [Q25](Q25-Review.md).

## Grappling

An affected transition has an elbow or wrist moving more than 50 mm while the grip is seated. Both joints jumping on the same transition count once. The solver now prefers the outside of a tall guard when the elbow rises. It reduces that preference if a thick sleeve fills the available space. On very large displacements it tries two additional, closer approaches before accepting a more distant pose.

| Repeated rotation | Transitions | Q25 affected | Q26 affected | Elbow flags | Wrist flags | Peak elbow / wrist in mm |
|---|---:|---:|---:|---:|---:|---:|
| +6° | 104,464 | 48 | 42 | 40 | 42 | 465.2 / 396.9 |
| −6° | 104,464 | 38 | 32 | 26 | 32 | 468.5 / 356.1 |
| +8° | 98,844 | 158 | 154 | 122 | 150 | 421.8 / 377.2 |
| −8° | 98,844 | 176 | 166 | 140 | 164 | 420.6 / 393.5 |
| Total | 406,616 | 420 | 394 | 328 | 388 | 468.5 / 396.9 |

The affected count fell 6.2% from Q25 and 37.5% from Q23's 630. The elbow count alone rose by two. Of the remaining events, 360 involved a carried grip and 34 a fresh pose. The [individual failures](Logs/Q26-Grip-Reproduction.csv) include every signed step, stance, phase and joint displacement. Both directions and both mirror configurations remain in the data.

| Joint movement | Q25 transitions | Q26 transitions |
|---|---:|---:|
| Over 50 mm | 420 | 394 |
| Over 100 mm | 266 | 266 |
| Over 200 mm | 250 | 256 |
| Over 300 mm | 238 | 224 |
| Over 400 mm | 186 | 56 |
| Over 500 mm | 10 | 0 |

Of the 394 failures, 222 fall in phases 20 to 22 of the 36-step cycle. The largest elbow jump occurs on the negative six-degree sweep at phase 6, scale 1.16, heavy sleeve, side 1, lean 0, elevation -2 and flex 3. Both mirrors exhibit the problem. The grip anchor moved just 29.34 mm during that step.

A candidate with 384 fast-turn failures introduced two failures at +4° on the same thick-sleeve pose in opposite mirror configurations. It was discarded. The final solver passed all 598,400 individual steps and 452,224 repeated ±2° and ±4° steps. The four faster sweeps retained zero final seated overlaps over 2 mm, zero distant holds, zero releases and a 33 mm maximum shoulder assist. These are controlled tests on synthetic body and guard variations. They cannot establish a failure rate for live play.

## Character surfaces

- The 94 expansion fighters gained edge-based subdivision beyond the head. New vertices follow the posed limb normals. Coincident seams stay pinned, and thin pieces and long, disconnected spans are excluded. Added body triangle counts are measured before garment-specific cuts.
- The original 20 use an existing full-body subdivision path. This pass revises curvature limits, limits inward pinching and increases close-camera relief with finer tessellation. The motion and close cameras now use matching base relief heights.
- Shared shading adds filtered cloth fibers, varying roughness, skin pigment and pore variation, brushed reflections, edge wear and color separation. The underlying scans, silhouettes and rigs still limit likeness.
- The facial stress run checked 77 expressive heads, 14,063,230 normal comparisons and 37,121 matching UV duplicates. It found no reversed triangles in the tested faces. Five Sumo grip tests checked 86,332 hand triangles with zero added seam gap or inversion.

## Build and combat checks

The standalone Direct3D compiler passed 20 shader checks. The initial Unity shader compilation emitted 13 warnings and no errors. The final incremental build reused those shaders. Sixteen Node tests passed and one non-Windows symlink test was skipped.

The wider source suite included 201,395 command checks, 38,646 simulated bouts covering all 6,384 move starts and 168,300 seeded duels over 935 comparable pairings. No tested pairing reached an 80% win rate. These tests first ran on the build candidate. The final sleeve change was followed by the signed grip checks, paired contact, command motion and combat cadence checks. The physical controller check found no connected device.

## Low-memory behavior

The recovery run interrupted the second texture upload on every fighter. All 20 original models stayed on base textures and the other 94 used their reserve set. The check temporarily capped available commit at 2 GiB, without allocating away Windows memory or overriding a lower real reading. All 114 retained a valid pose and refused a premature restore. After lifting the cap and checking real headroom, all 114 returned to full maps. Seven deliberately damaged logs failed validation.

This does not clear sustained memory pressure. In the first interrupted run there was insufficient headroom to restore fighters 17, 55, 56 and 61. Testing stopped at fighter 62 with less than 1 GiB of commit available. The clean, idle project editor was closed to reclaim memory. The second run stopped after a sudden host memory drop near fighter 3. The isolated recovery run passed. The first normal cast run then detected reserve textures on Crow Warrior (111) as available commit fell to about 1.5 GiB. That capture was excluded from full-quality comparisons. In play, restoration waits for a safe round boundary.

## Frame timing

The renderer now submits the injury materials and spray layout to an offscreen target during simulation setup. It clears the temporary geometry before showing the arena. The timing check finds the first increase from zero hits and inspects two frames on either side of it. The three runs below all recorded first contact at frame 87. The wait between callbacks includes presentation and scheduling. It is not an isolated GPU measurement.

The tests used a GTX 1080 Ti, an i9-9900K, a 3840 x 2160 render target, full maps and 2x MSAA in a 1920 x 1080 window. Frame deadlines are 16.67 ms. These are timed renders, not monitor latency measurements.

| Viking vs Samurai | First hit Q25 / Q26 ms | Q26 worst ms | Q26 FPS | Q26 late / frames |
|---|---:|---:|---:|---:|
| D3D12 90 seconds | 72.854 / 17.126 | 45.450 | 82.02 | 615 / 7,383 |
| D3D12 22 seconds | 58.806 / 12.466 | 25.04 | 86.33 | 112 / 1,900 |
| D3D11 22 seconds | 22.332 / 12.173 | 286.45 | 47.76 | 328 / 1,054 |

The D3D12 long run showed a drop in the first-hit wait between callbacks from 62.215 to 3.847 ms. Two frames of the five around the hit missed budget, versus zero in both short repeats. The maximum frame in that long run fell from 115.547 to 45.450 ms, but late frames rose from 220/7,916 to 615/7,383. D3D11 still stalled outside the first contact.

The first Q26 Arcade sweep averaged 73.69 FPS over 5,472 frames. All 57 pairs rendered at full quality. Of those, 54 averaged at least 60 FPS and 23 met every deadline. There were 419 late frames compared with 18 on Q25. CPU use sampled immediately before the sweeps was 62.5% for Q26 and 14.9% for Q25. Pair 13/14 alone took 124 late frames in a separate 384-frame run with CPU usage at 74.7% before launch. Host load limits what we can attribute to code. The hashes before and after the first benchmark matched. The separate HTML guide was still pending during that benchmark.

## Visual comparison

The [HD comparison](Logs/Gladiators-Q26-Detail.html) uses the original files from the successful full-quality rerun and Q25. Keep the adjacent Gladiators-Q26-Detail-frames directory beside the HTML. The [per-fighter measurements](Logs/Gladiators-Q26-Detail.csv) have one row for each fighter and view. All 456 image bindings, the 228 comparisons, zoom, slider, keyboard and build switches passed. Seven deliberately damaged sets of cast evidence were rejected. The rerun passed all 114 full-resolution texture checks and the separate 20-model verification. The rebuilt guide uses those Q26 portrait and stance thumbnails, the prior banner and Q16 arena, selector and pose references. It includes 114 profiles and simulation guide data for 105.

| Average change from Q25 | Portrait | Full body |
|---|---:|---:|
| Fine contrast | +17.31% | +4.13% |
| Edge contrast | +9.26% | +1.18% |
| Chroma | +7.66% | +2.07% |
| Clipped pixel percentage before / after | 0.0018 / 0.0022 | 0.0063 / 0.0063 |

These are arithmetic means of fighter-level changes in 1920 x 1080 frames. Fine contrast uses the absolute difference between each pixel's luminance and its four immediate neighbors' mean. Edge contrast uses the four-pixel luminance gradient. Chroma uses RGB channel range. Scene content, pose changes and compression affect all three. A clipped pixel has at least one channel at 255. None of the 228 comparisons reached +70% on any of those three image metrics. No validated conversion to a realism percentage exists here.

Portrait measurements increased on all 114. Full-body edge contrast increased on 112. Spartan's full-body fine contrast increased by only 0.002%, and Sumo's edge contrast fell by 0.045%. The Sumo shoulder contour and hairline remain angular. Viking's beard still reads as large sculpted shapes, and Samurai's armor trim has limited physical depth. The average pre-cut triangle increase for the expansion bodies was 98.78% (60.97% to 173.09%). Of the 94, 90 exceeded +70% in that count. Varangian Guard, Judo Master, Brazilian Jiu-Jitsu and Japanese Imperial Soldier were below. Sumo grew from 41,860 to 78,882 triangles. No density gain is claimed for the other 20.

The recovery comparison showed an average absolute channel difference of 8.17/255 in portraits and 0.82/255 in stances. Pose and framing differ, particularly on the largest portrait difference (fighter 110). The restored set was judged by map coverage and valid poses, without assuming pixel equality.

## Live sessions and additional tests

The final source rerun completed 28 scripts. The controller probe reported no physical device. Simulated input checks covered 2,832 two-disconnect sequences plus five inactive cases. The 93 fitted non-Sumo expansion meshes showed zero inversions, shifted eye vertices or opened seams in 486,190 duplicate-UV checks. Forty synthetic Monk robe cases stayed below 2 mm with a peak of 1.45 mm. The 114 performers passed 1,026 pairwise hand-path checks, with no repeats within 5 mm.

The standalone session passed focus recovery, controls, pilots and recording. Across 5,786 live contact samples, there were no recorded crossings, overlaps or missing tails. The matchups were Viking vs Samurai in both orders, Assyrian Warrior vs Varangian Guard, Revolutionary Soldier vs Sumo Wrestler, and Nubian Spearman vs Onna-Bugeisha. These samples do not cover every fast-turn pose.

Four 300-frame sequences cover Muay Thai vs Judo Master, Sumo Wrestler vs Shaolin Monk, Viking vs Samurai and Navy SEAL vs Army Ranger. The [long Sumo exchange](Logs/Exchanges-20261229-133018156/Sumo-Exchange.html) passed navigation for 900 frames and 23 contact links. Keep its frame directories in place. The installed launcher and its missing or damaged package checks passed.

## Repeat measurements

Each repeat used the same two fighters (13 and 14), 384 measured frames, full resolution, and 11 hits. The run order was reversed for the second comparison. This is a small sample with variable load.

| Run | Pre-launch CPU | FPS | Late | Worst ms |
|---|---:|---:|---:|---:|
| Q25 first | 47.3% | 55.18 | 105 | 253.79 |
| Q26 first | 31.3% | 58.32 | 156 | 49.05 |
| Q26 second | 38.5% | 68.23 | 41 | 132.48 |
| Q25 second | 57.0% | 82.38 | 12 | 19.12 |

The two Q26 runs missed 197 of 768 deadlines compared with 117 on Q25. A faster first impact does not address sustained pacing.

## Installed package and production decision

The [second full benchmark](Logs/Hardware-20261229-134443721/result.json) included the finished field guide. All 491 files matched before and after. The single available physical GPU was the GTX 1080 Ti. No second hardware result can be inferred from changing APIs.

| Final Q26 run | FPS | Late / total | Additional findings |
|---|---:|---:|---|
| 4K Arcade | 77.07 | 333 / 5,472 | 31 of 57 pairs met every deadline. Pairs 37/38, 91/92 and 99/100 averaged below 60 FPS. |
| 4K Simulation, 90.018 s | 45.20 | 2,788 / 4,069 | 38.11 ms at the 95th percentile and 335.287 ms worst. |

First contact took 12.177 ms with no misses in the surrounding five frames. The largest stall occurred later, on frame 3,087, with 197.670 ms in update and 134.509 ms waiting. Model work averaged 15.15 ms versus 8.17 ms on the first Q26 long run. CPU use before the two final measurements was 27.3% and 56.5%, respectively. Unity returned no GPU timer samples. These traces establish a pacing failure but do not isolate the cause. Retain Q25 for comparison. Hold release until the solver, pacing, visual quality and multi-GPU checks clear.

## Reproduction

Use PowerShell from the repository root. Build the reserve maps and the Q26 Windows player as described in the README. Keep original logs and do not run competing benchmarks. Verification and performance acceptance have different outcomes. The rapid-turn test should fail on this revision. The hardware script requires two distinct GPU models and no missed frames to clear its gate.

~~~powershell
$t = 'work/unity/tests'
$v = @{Variant='QualityPreviewQ26'; ExpectedBuild='QualityPreview / Q26-29Dec'}
node "$t/CheckUnityBuild.cjs" Unity/Logs/Editor.log Q26
node "$t/CheckLauncher.cjs" --installed
node --test @(Get-ChildItem $t -Filter '*.test.cjs' | ForEach-Object FullName)
& "$t/CheckCinemaShaders.ps1"
& "$t/CheckFaceRelief.ps1" -Stress
& "$t/CheckFieldSculpt.ps1"
& "$t/CheckCombatFlow.ps1" -Cadence
& "$t/VerifyPlayer.ps1" @v -Api D3D12 -RequireFaces -CastOnly -RetryMaps -RestoreMaps
& "$t/VerifyPlayer.ps1" @v -Api D3D12 -RequireFaces -DetailedProof
& "$t/VerifySession.ps1" @v -Complete
& "$t/MeasureRoster.ps1" @v -Samples 384 -FromPair 6 -LastPair 6
foreach ($api in 'D3D12','D3D11') {
    & "$t/MeasurePlayer.ps1" -Variant $v.Variant -Api $api -Pairs Viking -MotionUhd -DurationSeconds 22
}
& "$t/CheckGripSweep.ps1"
& "$t/CheckGripSweep.ps1" -Stress
& "$t/CheckGripSweep.ps1" -Rolling
$previous = $env:GRIP_DETAIL
try {
    $env:GRIP_DETAIL = '1'
    & "$t/CheckGripSweep.ps1" -Rolling -Stress
} finally {
    $env:GRIP_DETAIL = $previous
}
~~~

To recreate the exact failure list, capture the last command's full detailed output and pass a new CSV path followed by that log to ExportGripJumps.cjs. It also accepts four per-angle logs. The 394-row CSV matched the original export byte for byte.

For visual comparisons, run CompareCastHD.cjs with the Q25 and Q26 full-quality cast directories, the two tags Q25 and Q26, and a new HTML output filename. Run CheckCastHD.cjs with that output and the same two directories. The matching MoveGuide.json must be in Unity/Logs.

For hardware qualification, run MeasurePreviewHost.ps1 on one machine. It records package hashes, the full 57-pair sweep and 90-second simulation into a new Hardware directory under Unity/Logs. Copy that evidence and the identical installed build to the next PC. Run the same script there with -OtherRuns pointing to the first evidence directory. It checks the build, engine and graphics API and counts repeated traces from the same GPU model only once. Reusing this machine's traces twice returned one model and failed the gate as intended.
