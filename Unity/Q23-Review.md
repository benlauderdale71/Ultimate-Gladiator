# Gladiators Q23 Windows review

29 December 2026 | QualityPreview / Q23-29Dec | Unity 6000.5.7f1

**Release decision — hold.** Fast repeated turns can still snap a gripping arm. A smooth average frame rate cannot establish compliance with the 60 Hz deadline on every frame. Controller and additional GPU coverage also remain open.

## Grip continuity

The shoulder starts assisting 16 mm sooner near full extension. The 33 mm limit, two segment lengths, wrist flexion and collision constraints stay in force. The tests count a joint change above 50 mm as a failure. Both joints can fail on the same transition.

| Synthetic fixture | Transitions | Elbow flags | Wrist flags | Affected transitions |
| --- | ---: | ---: | ---: | ---: |
| Single turns in both directions, 0.5 to 8 degrees | 598,400 | 0 | 0 | 0 |
| Repeated turns in both directions, 2 and 4 degrees | 452,224 | 0 | 0 | 0 |
| Repeated +6 degrees | 104,464 | 60 | 68 | 70 |
| Repeated -6 degrees | 104,464 | 48 | 50 | 52 |
| Repeated +8 degrees | 98,844 | 230 | 240 | 254 |
| Repeated -8 degrees | 98,844 | 224 | 228 | 254 |

All 52,886 fully weighted static grips seated. In the four fastest repeated sweeps the Q22b counts of 24 releases and 16 targets over 25 mm away fell to zero. This retained eight additional measurable transitions. No final overlap above 2 mm was recorded in the tested grip proxies. These checks do not measure every triangle of the clothing.

The 1,148 joint flags remained. Of 630 affected transitions out of 406,616, the solver switched to a fresh pose on 400 and carried the previous grip on 230. The worst elbow change was 567.5 mm and the worst wrist change was 430.5 mm. These synthetic stress cases do not measure frequency during gameplay. Stronger avoidance of the opposing forearm improved some high-speed cases but introduced single-turn or slower-turn failures, so those variants were discarded.

## Runtime changes and source checks

- Mesh workers claim disjoint blocks dynamically. Cloth processing caches rest-state quantities. The 20-rig skinning comparison checked 5,351,988 positions and normals with maximum error 1.94e-7. Fitted surfaces passed 391,851 posed normal comparisons.
- Texture recovery runs at a round boundary when memory allows. Original models keep their base maps until all three replacements arrive. Expansion models stage the full set before releasing the reserve. Windows must report at least 2,048 MiB of available physical memory, 3,072 MiB of available commit and more than 1,024 MiB of estimated graphics texture headroom when the GPU budget is known. This estimate excludes other applications' GPU allocations.
- All 6,384 commands started in 38,646 audit bouts. The input test passed 201,395 checks. The balance sample covered 168,300 duels across 935 comparable pairs, with no observed win rate at or above 80%. This does not establish historical accuracy.
- The garment test covered 1,404 frames at four rates. The Sumo hand check covered 86,332 triangles across five grips with no inversions. The leg test covered 110,208 target samples. Scripted input passed 2,832 double-disconnect sequences. No XInput device was connected.

## Windows texture evidence

Both Q23 runs used Direct3D 12. The normal path verified 114 fighters without a substitution. In a separate run the player stopped the second upload after the first map loaded on each fighter. It verified a playable fallback on the 20 original and 94 expansion models, restored full maps on all 114 and completed their combat checks with zero errors. This exercises a controlled interruption under available memory. Sustained exhaustion of Windows commit and repeated recovery during human-controlled rematches still require testing.

The evidence checker matched the ordered fault, fallback and recovery events against each packaged fighter file. Six altered traces were rejected. The launcher passed installed and incomplete-package tests.

Of 228 decoded 480 by 270 clean-load captures, 109 faces and 91 stances matched the corresponding Q22b images exactly. The largest mean absolute RGB error for any image was 0.00492 or less on a 0 to 255 scale. No pixel differed by more than 16 in any channel. These are small verification images. They do not establish 4K art quality.

The recovery path advances the presentation clock during uploads. Recovered and clean-load captures differed by an average of 6.52 levels for faces and 0.69 for stances. A Viking spot check showed a framing difference. Recovery results rely on the bound-map and pose checks, with no claim of identical restored frames.

The separate Windows reference-model pass completed with zero errors. The Q23 field guide includes current face and stance captures and earlier Q16 selector, arena and move references. The automated guide check passed 114 unique profiles, 18 distinct arenas and a 105-fighter simulation subset. It does not provide 114 independent motion-capture performances.

## Frame pacing

The tests render 3840 by 2160 offscreen on the GTX 1080 Ti using Direct3D 12 and 2x MSAA. They exclude display wait and do not measure actual controller-to-screen latency. For the same 384-frame Viking versus Crusader encounter, both builds logged 11 contacts with full textures.

| Metric | Q22b | Q23 |
| --- | ---: | ---: |
| Average FPS | 62.23 | 63.76 |
| Frames above 1/60 second | 80 | 5 |
| 95th percentile, ms | 18.06 | 16.54 |
| Worst frame, ms | 24.47 | 16.85 |
| Model processing, ms per frame | 8.68 | 7.21 |

The 93.75% reduction in late frames applies to this encounter only. The runs took place under different memory and scheduling conditions. This is an observed difference, not a controlled estimate of the code change alone. The timing probe returned no direct GPU samples for the encounter.

| Q23 run | Frames | Average FPS | Late frames | Worst ms |
| --- | ---: | ---: | ---: | ---: |
| 57 Arcade pairs at 96 frames each | 5,472 | 102.21 | 14 | 19.15 |
| 90.002 seconds of Viking versus Samurai Simulation | 6,866 | 76.29 | 215 | 53.13 |

All 57 pairs averaged at least 60 FPS using full maps. The aggregate uses elapsed time across the pairs. Three pairs missed deadlines. Fighters 33/34 had nine late frames, 13/14 had four, and 43/44 had one. Q22b had 43 pairs with texture substitutions, so its aggregate cannot be used for a like-for-like comparison.

Simulation had a 15.85 ms 95th percentile. The Q22b run had 459 late frames out of 6,801 and a 54.11 ms worst frame. Both peaks occurred at frame 87 of the measured interval. A repeat of simulation seed 7139 in the combat engine showed a blocked Viking strike with zero damage, no wound and no disarm on the first contact. The Q23 timing window showed the following.

| Frame | Total ms | Contact and staging ms | Wait after submission ms | Cumulative hits |
| ---: | ---: | ---: | ---: | ---: |
| 84 | 20.319 | 10.720 | 2.335 | 0 |
| 85 | 21.132 | 10.865 | 2.755 | 0 |
| 86 | 14.712 | 4.501 | 2.815 | 0 |
| 87 | 53.132 | 0.114 | 44.330 | 1 |
| 88 | 10.015 | 0.030 | 2.507 | 1 |

The shot and garbage collection counter remained unchanged in the window. The peak includes 8.434 ms of update and 0.367 ms of submission. The remaining wait includes engine scheduling and presentation. FrameTimingManager provided zero GPU timing samples, so the cause of the wait remains unresolved. The validation script rejects missing frames, inconsistent counters or contradictory peak timing.

The package hash was unchanged across the benchmark runs. The release evidence check still fails because there are late frames and only one GPU model was tested. The measured package SHA-256 is `39da8d157066f5d304a5f93a34d2d589ea295a07804283f6f2443d2b1b248852`.

## Session and contact checks

The installed player passed menu navigation, practice, pause, focus recovery, the control audit and eight pilot scenarios. Five complete duels finished with no recorded deep intersection or shield crossing in 6,366 weapon and shield samples. The largest contact gap reported was 5 mm. These samples do not cover every combination of fighters. Single-duel and three-round replay checks passed.

Four 300-frame exchanges matched the reference contact checks with 50 contacts in total. The longer Sumo versus Shaolin Monk run contained 23 contacts in 900 frames, including ten beyond the short version. The offline viewer passed a simulated DOM check for all 900 frames and 23 contact links. Keep the viewer in its exchange folder beside its frames. These are scripted exchanges, not additional human motion recordings.

## Reproduction

Build from the Unity menu using **Gladiators > Build Q23 preview** after generating the reserve maps as described in the project README. Run the checks below from the project root in PowerShell. The high-speed repeated sweep is intentionally last because it currently returns failure. Each sweep compiles once and runs its cases in separate processes.

```powershell
$t = 'work/unity/tests'
$v = @{ Variant='QualityPreviewQ23'; ExpectedBuild='QualityPreview / Q23-29Dec' }
& ./Play-Gladiators-Q23.cmd --check
& "$t/VerifyPlayer.ps1" @v -Api D3D12 -CastOnly -RetryMaps -RestoreMaps -RequireFaces
& "$t/VerifyPlayer.ps1" @v -Api D3D12 -RequireFaces
& "$t/VerifySession.ps1" @v -Complete
& "$t/RecordExchanges.ps1" -Variant $v.Variant
& "$t/CheckGripSweep.ps1"
& "$t/CheckGripSweep.ps1" -Stress
& "$t/CheckGripSweep.ps1" -Rolling
& "$t/CheckGripSweep.ps1" -Rolling -Stress
```

Use the interrupted run's player log with `CheckRecoveryEvidence.ps1 -Build <package> -PlayerLog <log>`. Run `node work/unity/tests/CompareRecoveredFrames.cjs <clean-cast-folder> <restored-cast-folder> [previous-clean-cast-folder]` for decoded pixel comparisons.

For timing, wait for other test processes to finish. Capture the build manifest before and after both measurements and qualify the resulting traces with `CheckPreviewEvidence.cjs`. A successful measurement means the run completed. The evidence check separately enforces the deadline and multiple GPU models.

```powershell
$build = "Unity/Builds/$($v.Variant)"
node "$t/CheckPackageIdentity.cjs" capture $build $v.ExpectedBuild > Unity/Logs/Q23-before.json
& "$t/MeasureRoster.ps1" @v -Samples 384 -FromPair 6 -LastPair 6
& "$t/MeasureRoster.ps1" @v -Samples 96
& "$t/MeasurePlayer.ps1" -Variant $v.Variant -Api D3D12 -Pairs Viking -MotionUhd -DurationSeconds 90
node "$t/CheckPackageIdentity.cjs" capture $build $v.ExpectedBuild > Unity/Logs/Q23-after.json
```

Use the 57-pair player.log and the Simulation Viking.log with the manifests. Repeat all four evidence inputs for each additional hardware configuration. The review run used RosterFrames-Arcade-20261229-100239535 and FrameTest-20261229-100749463. Local build outputs and raw logs are excluded from version control.
