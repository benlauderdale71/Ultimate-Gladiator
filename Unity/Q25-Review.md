# Gladiators Q25 Windows review

29 December 2026 · Unity 6000.5.7f1 · QualityPreview / Q25-29Dec

**Hold release.** This local Windows preview still fails sustained fast grappling turns. The 70% visual target for every fighter remains unverified. [Q24](Q24-Review.md) records the preceding build and [Q23](Q23-Review.md) records the 630-transition baseline.

## Sustained grappling

Counts refer to transitions between fully seated grips on synthetic moving guards. An elbow and wrist jumping in one transition count once in the affected columns. The limit remains 50 mm per joint per step.

| Guard rotation | Transitions | Q23 affected | Q24 affected | Q25 affected | Q25 elbow | Q25 wrist | Q25 peak elbow / wrist in mm |
|---|---:|---:|---:|---:|---:|---:|---:|
| +6° | 104,464 | 70 | 60 | 48 | 40 | 48 | 503.6 / 405.8 |
| −6° | 104,464 | 52 | 42 | 38 | 32 | 38 | 503.9 / 382.5 |
| +8° | 98,844 | 254 | 176 | 158 | 120 | 154 | 516.9 / 363.7 |
| −8° | 98,844 | 254 | 180 | 176 | 134 | 174 | 515.4 / 393.5 |
| Total | 406,616 | 630 | 458 | 420 | 326 | 414 | 516.9 / 405.8 |

The solver now leaves more space around large, bent guards. If the previous approach is trapped and the next pose would jump over 35 cm, it also searches from the new side of the guard. It still enforces bone lengths, wrist flexion, capsule clearance, grip distance and the 33 mm shoulder allowance. Across these four runs the final seated poses had no overlaps over 2 mm, distant holds or releases.

An independent detailed rerun reproduced all 420 jumps. Of these, 380 occurred on carried poses and 40 on fresh poses. 250 exceeded 20 cm at one or both joints. Phases 20 through 22 account for 262 events. These controlled fixtures do not predict a live match failure rate. The [case list](Logs/Q25-Grip-Reproduction.csv) records the step, guard dimensions, stance, phase, joint travel and previous-pose clearances. Distances in the case list are in millimeters. E, M, W and P describe the previous elbow, forearm midpoint, wrist and palm against the new guard. D is the previous palm's signed distance from the sleeve.

Single turns from 0.5° to 8° in both directions passed 598,400 transitions. Repeated ±2° and ±4° passed 452,224. All 216 mirrored paired motion passes ran.

## Character rendering

The shared Windows shaders now separate skin pigment and pore relief, cloth weave and raised threads, metal scuffing and oxidized recesses. Roughness changes near cuffs and boots. The portrait pass uses local contrast at two scales. Distance filtering suppresses unresolved detail. This pass retains the existing geometry, texture sources and rigs. The Samurai helmet and mask still have visibly stylized trim, and the Sumo silhouette still has angular transitions.

Use the [roster comparison](Logs/Gladiators-Q25-Lighting.html) to choose a fighter, switch between the portrait and full body, and select Inspect HD. Click the area of interest to see it at native size. Only the new build has the additional 1920 × 1080 captures. Both versions use the same 480 × 270 capture size for comparisons. The field guide uses the new player proofs, with older Q16 reference art for selectors, arenas and pose cards.

## Combat checks

- 201,395 command checks passed, including 25,536 command executions. All 3,648 delayed chains linked.
- 38,646 bouts exercised all 6,384 move starts across three distances. There were 25 draws and zero missing starts.
- 168,300 seeded duels across 935 comparable pairs produced zero pairings with a win rate of at least 80% for one fighter. This measures the tested pair set only.
- 228 guard trajectories, 342 transfer paths and 114 recorded timing profiles passed. The input test passed 2,832 simulated double disconnect sequences and five inactive cases. No physical controller was connected.

## Visual evidence

All 114 fighters completed the full-map cast run with zero verification errors. All 228 HD captures were unique. The viewer test compared every one of its 684 image bindings with the original player JPEGs, including both cameras, and exercised navigation and zoom.

| View | Fine contrast | Edge contrast | Chroma |
|---|---:|---:|---:|
| Portrait | +15.44% · 114 increased | +8.63% · 114 increased | +7.73% · 114 increased |
| Full body | +4.45% · 113 increased | +3.55% · 114 increased | +1.95% · 111 increased |

Values are average per-fighter percentage changes from Q24. Fine contrast uses the intensity difference from the four adjacent pixels. Edge contrast uses a four-pixel luminance gradient. Chroma uses the per-pixel RGB channel range. No measured increase reached 70%. Whole-frame measurements include the background and can move with poses, lighting, JPEG noise or sharpening. None of the three measures directly scores realism or likeness.

## Build checks

Unity completed the Windows build with no shader errors. The compiler reported 13 shader warnings about potentially uninitialized values. The launcher passed installed-package and damaged-fixture checks. Twelve Node tests passed, with the non-Windows symbolic link test skipped on this machine.

The first forced recovery test loaded all 114 fighters but did not restore full textures for numbers 42–45 and 75. Available Windows commit dropped to 1.75 GiB during that run, below the 3 GiB recovery requirement. The extra recovery margin protects the player while it still holds reserve maps. The test retained the original memory safeguards.

The isolated repeat recovered all 114 interrupted second uploads with zero errors. The first 20 used base maps and the remaining 94 used reserve maps before returning to full textures. All 114 texture paths matched, and the verifier rejected six deliberately damaged traces. Recovered versus ordinary captures differed by a mean 7.13 channel levels out of 255 in portraits and 0.72 in full-body shots. The largest portrait difference was fighter 110, whose head and hand are in different positions. Pose timing prevents a pixel-exact comparison. Recovery under sustained memory pressure is still unproven.

## 4K rendering and frame timing

Measurements used one GTX 1080 Ti and an i9-9900K, rendering 3840 × 2160 with full maps and 2× MSAA. The physical display was 1920 × 1080. Package hashes matched before and after timing. These are forced rendering measurements, without a direct GPU timestamp sample. The 60 FPS deadline is 16.67 ms per frame. Qualification requires a second GPU model and all frames on time.

| Test | Q23 | Q24 | Q25 |
|---|---:|---:|---:|
| Arcade roster, 57 pairs × 96 frames | 102.21 FPS | 104.54 FPS | 107.64 FPS |
| Arcade pairs with no late frames | 54 | 50 | 54 |
| Arcade late frames out of 5,472 | 14 | 69 | 18 |
| Viking / Crusader, 384 frames | 63.76 FPS | 94.82 FPS | 94.70 FPS |
| Viking / Crusader late frames | 5 | 1 | 0 |
| Viking / Samurai, 90-second simulation | 76.29 FPS | 54.24 FPS | 87.95 FPS |
| Simulation late / total frames | 215 / 6,866 | 2,488 / 4,883 | 220 / 7,916 |
| Simulation first hit, frame 87 | 53.132 ms | 95.2 ms | 72.854 ms |
| Simulation worst frame | 53.132 ms | 4,199.849 ms | 115.547 ms |

All 57 Arcade pairs averaged at least 60 FPS. The short runs still missed deadlines on pairs 13/14 (9 frames), 101/102 (7) and 33/34 (2). The longer 13/14 test peaked at 16.19 ms. The discrepancy between repeated pair tests illustrates why a single clean run cannot clear this gate.

For simulation, Q25 draws both shader distance variants with the actual fighters, lights and multisampling during setup. This shifts some work into startup. The particle mesh also reuses buffers for weather and impacts. The Q24 multi-second camera stall did not recur during the 90-second Q25 run. Frame 87 contained 62.215 ms between LateUpdate and the next Update. The slowest frame, 6,099, included 79.303 ms of update time and 35.705 ms of waiting. Three frames exceeded 100 ms. The 95th percentile was 15.90 ms and the 99th percentile was 21.30 ms. The cause of the remaining pauses is unresolved.

Local timing evidence is in [the 384-frame test](Logs/RosterFrames-Arcade-20261229-120110007/player.log), [the full roster run](Logs/RosterFrames-Arcade-20261229-120128962/player.log) and [the simulation trace](Logs/FrameTest-20261229-120630029/Viking.log). The package digest was `244aa8c5db175378b972ff941e2aa5a1a2aa1209fcd5b9dce1642451d18ef482`.

### Independent 22-second openings

| Graphics API | Q24 peak | Q25 peak | Q25 frame 87 | Q25 FPS | Q25 late frames |
|---|---:|---:|---:|---:|---:|
| [Direct3D 12](Logs/FrameTest-20261229-121428862/Viking.log) | 2,652.075 ms | 58.806 ms | 58.806 ms | 90.63 | 44 / 1,994 |
| [Direct3D 11](Logs/FrameTest-20261229-121507411/Viking.log) | 1,160.710 ms | 257.223 ms | 22.332 ms | 52.31 | 271 / 1,151 |

The multi-second pause did not recur in either opening. Direct3D 11 still had 20 frames over 100 ms. First impact remains above budget on both APIs.

## Live play and replay

Player session, control audit, AI pilot, recording and contact checks passed. The Viking / Samurai pairing in both orders, Assyrian Warrior / Varangian Guard, Revolutionary Soldier / Sumo Wrestler and Nubian Spearman / Onna-Bugeisha produced 5,786 contact samples with zero logged crossings, overlaps or untraced tails. This checks live contacts, separately from the rapid guard-turn stress test.

Four 300-frame captures covered Muay Thai / Judo Master, Sumo Wrestler / Shaolin Monk, Viking / Samurai and Navy SEAL / Army Ranger. The [longer Sumo exchange](Logs/Exchanges-20261229-121127095/Sumo-Exchange.html) has 900 frames and 23 working contact links. Keep its neighboring frame files in place when opening the review.

## Reproduction

Run from the repository root using PowerShell. Build Q25 in the Windows Unity editor after generating the reserve maps. The launcher selects the newest installed preview. Run each measurement separately and retain the original logs. The last grip command is expected to report a failure until the remaining jumps are resolved.

~~~powershell
$t = 'work/unity/tests'
$v = @{ Variant = 'QualityPreviewQ25'; ExpectedBuild = 'QualityPreview / Q25-29Dec' }
node "$t/CheckUnityBuild.cjs" Unity/Logs/Editor.log Q25
node "$t/CheckLauncher.cjs" --installed
node --test @(Get-ChildItem $t -Filter '*.test.cjs' | ForEach-Object FullName)
& "$t/VerifyPlayer.ps1" @v -Api D3D12 -RequireFaces -DetailedProof
& "$t/VerifyPlayer.ps1" @v -Api D3D12 -RequireFaces -CastOnly -RetryMaps -RestoreMaps
& "$t/VerifySession.ps1" @v -Complete
& "$t/MeasureRoster.ps1" @v -Samples 384 -FromPair 6 -LastPair 6
& "$t/MeasureRoster.ps1" @v -Samples 96
& "$t/MeasurePlayer.ps1" -Variant $v.Variant -Api D3D12 -Pairs Viking -MotionUhd -DurationSeconds 90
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

The local build, captures and logs stay outside Git. To recreate the comparison, run CompareCastLighting.cjs with the Q24 and Q25 full-quality cast directories, the two build tags and a new output HTML path. Run CheckCastLighting.cjs with that output path and the two directories in the same order.
