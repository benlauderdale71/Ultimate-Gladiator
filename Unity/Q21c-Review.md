# Windows Q21c production review

28 December 2026 • Development preview • Production approval pending

Run `Play-Gladiators.cmd --check` to identify the installed build and check all 114 fighter packages. Run `Play-Gladiators.cmd` for the current preview or `Play-Gladiators.cmd --q20` to roll back to the latest installed Q20. The offline guide covers all 114 profiles. The simulation sample index covers 105 fighters. The source build uses Unity 6000.5.7f1 and the generated reserve map pack. The Windows player is a local build.

## Fast sleeve turns

The gripper tracks its previous wrist, elbow and palm offset. A tight two-link solve permits up to 33 mm of shoulder travel, retaining reach, flex and collision constraints. For large sleeve movements, a final attempt accepts up to 92 mm of travel before falling back to a fresh pose. This can still be visible. All measurements count every joint movement above **50 mm** as a flag, including those from the final attempt. One transition may flag both joints.

| Signed guard step | Transitions | Q20d elbow / wrist flags | Q21c elbow / wrist flags |
| --- | ---: | ---: | ---: |
| +2° | 50,774 | 14 / 4 | 0 / 0 |
| −2° | 50,754 | 12 / 4 | 0 / 0 |
| +4° | 49,614 | 110 / 60 | 0 / 0 |
| −4° | 49,470 | 134 / 84 | 0 / 0 |
| +6° | 48,512 | 1,689 / 1,976 | 28 / 56 |
| −6° | 48,480 | 1,726 / 2,042 | 60 / 90 |
| +8° | 47,526 | 9,449 / 13,148 | 356 / 1,040 |
| −8° | 47,596 | 9,276 / 13,305 | 366 / 860 |

The ordinary sweep adds both signs at 0.5° and 1°, for 406,286 transitions through 4° with zero flags. The harder sweep still fails with 2,856 flags across 192,114 transitions, down 94.6% from 52,611. Peak remaining elbow displacement was 422.8 mm. These are synthetic pose pairs. They do not measure the incidence of popping in live matches. All 52,886 fully weighted static grips cleared the elbow and mid-forearm proxies.

## Character and arena work

- The 114 check and 114 cover trajectories were distinct in the sampled paths. All 54,948 displacement and endpoint samples passed. Existing shared recordings still drive the body. No additional performances were recorded.
- Compared with Q20d, 68,180 vertices on 93 fitted bodies changed by more than 0.1 mm, including 23,825 head vertices. No inverted faces, shifted eye vertices or opened UV seams were measured in the sculpt check.
- On the Sumo model, opposite-side belt motion fell from 0.146 and 0.158 mm to 0.098 and 0.106 mm at 13.61 mm of loaded-side lift. The ankle test passed 33 pitched poses over 110,781 triangle samples. These measurements do not establish visual approval. In the median face proof, only 45 of 129,600 pixels changed by more than 10 intensity levels averaged over RGB. JPEG compression can affect this comparison.
- The 18 cinematic sets gained 27,220 triangles across lanterns, urns, wild grasses and connecting ropes. The floor contact and lighting checks passed in every layout. Background plates remain in use.
- Wide hair uses five uploaded position and direction entries per strand, down from seven, reducing animated hair upload bytes by 28.6%. Stiff tufts use one triangle and flexible locks retain three. Separate static mesh storage increases resident geometry. Full-resolution close views keep the seven-vertex groom.

## Windows acceptance

Q21c passed the menu, input audit, eight pilots, recording checks and all 20 reference fighters. Five complete fixtures produced 6,366 weapon and shield samples with no crossings or negative gaps. Four 300-frame Windows exchanges matched all 50 ordered Q20d combat events. The Sumo exchange tracked both sides through 300 frames with peak modeled leg reach of 96% and arm reach of 99%.

All 114 fighters passed with full textures. A separate Windows run interrupted each fighter’s second high-resolution upload with a managed allocation error. Every fighter recovered. All 94 expansion fighters used the complete reserve set, and the 20 originals reverted to base textures. This does not reproduce a driver failure or exhausted VRAM.

The command suite passed 201,395 assertions. The three-range audit completed 38,646 bouts with all 6,384 moves started, no missing starts, no single-damage bouts and 25 draws. The balance test ran 168,300 duels across 935 comparable matchups. The controller replay passed 2,832 simulated disconnect sequences plus five inactive cases. A physical pad was unavailable.

## 4K frame pacing

All runs used forced 3840 × 2160 offscreen rendering, 2× MSAA, the motion preset, full textures and Direct3D 12 on one GTX 1080 Ti. Arcade FPS below equals frames divided by total timed seconds, calculated from the 57 equally sized trace rows. The deadline is 1/60 second. The older Q11e player was left open.

| Run | Q20d FPS | Q20d late | Q21c FPS | Q21c late |
| --- | ---: | ---: | ---: | ---: |
| Arcade sweep | 99.25 | 89 / 5,472 | 99.57 | 95 / 5,472 |
| Simulation, 90 s | 68.25 | 477 / 6,143 | 74.12 | 350 / 6,672 |
| Simulation repeat, 90 s | 72.68 | 517 / 6541 | 76.02 | 288 / 6842 |
| Viking / Crusader repeat | 60.93 | 124 / 384 | 62.58 | 43 / 384 |
| Lakota / Māori repeat | 72.71 | 2 / 384 | 73.90 | 0 / 384 |

All 57 Q21c pairs averaged 60 FPS or better, up from 56. Zero-miss pairs declined from 52 to 43. Only 17 pairs had a higher average, and two pairs accounted for 72 of 95 late frames. Pre-test CPU samples were 37.2% and 45.2% for the two roster sweeps. These are variable single-machine results. Neither build passes the zero-miss release gate. The comparison uses the archived Q20d sweep and first Simulation run, followed by new same-session repeats of both builds.

The tested Q21c package SHA-256 was `dcf0e5194a0dcf6d1cf8844747930334df3f83d9acf11352bf28b8ae923c2586`. All 489 original files matched on recapture after archiving 17 generated contact-test outputs from the player’s Logs folder. The offline HTML guide was added after measurement. Capture a fresh manifest before transferring a package with the guide.

## Reproduction

From the repository root, run these commands in PowerShell 7 with the Unity toolchain installed. Run the stress command separately. It currently returns a failure. The hardware report returns status 2 for valid evidence with missed deadlines or a single GPU model. Use a fresh output directory outside the player package.

```powershell
$t = './work/unity/tests'
$v = @{Variant='QualityPreviewQ21c'; ExpectedBuild='QualityPreview / Q21c-28Dec'}
$build = './Unity/Builds/QualityPreviewQ21c'
& "$t/CheckGripSweep.ps1"
& "$t/CheckCommandMotion.ps1"
& "$t/CheckRikishi.ps1"
& "$t/CheckSetFloor.ps1"
& "$t/VerifyPlayer.ps1" @v -RequireFaces
& "$t/VerifyPlayer.ps1" @v -RequireFaces -CastOnly -RetryMaps
& "$t/VerifySession.ps1" @v -Complete
node "$t/CheckPackageIdentity.cjs" capture $build $v.ExpectedBuild > before.json
& "$t/MeasureRoster.ps1" @v -Samples 96
& "$t/MeasurePlayer.ps1" -Variant $v.Variant -Api D3D12 -Pairs Viking -MotionUhd -DurationSeconds 90
node "$t/CheckPackageIdentity.cjs" capture $build $v.ExpectedBuild > after.json
```

Run `pwsh -File work/unity/tests/CheckGripSweep.ps1 -Stress` for the signed six- and eight-degree cases. Supply the two manifests and original log paths printed by the two timing commands to `node work/unity/tests/CheckPreviewEvidence.cjs before.json after.json <Arcade/player.log> <Simulation/Viking.log>`. Append a second group of four paths for another GPU. Use an identical copy of the same package for both PCs. These checks verify supplied manifests, render identity and build directory consistency. They cannot independently authenticate a recording or prove physical display latency.
