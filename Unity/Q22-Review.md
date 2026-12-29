# Gladiators · Q22 and Q22b Windows production review

**Decision — keep in development.** Q22b closes the original single-turn grip failures. The longer stress test still shows severe arm snaps. The target for each supported GPU is zero frames over 1/60 second in both modes.

Use `Play-Gladiators.cmd --check` from the repository root to identify and validate the current local Windows preview. Run `Play-Gladiators-Q22b.cmd` to play this build. The main launcher supports `--q22` and `--q21` for comparison with the preceding previews. The local Windows packages require the reserve texture set. The binaries are outside source control.

## Arm continuity

A full grip now checks clearance for the elbow, middle forearm, wrist and palm as the opponent turns. Q22b tests a longer turn of 14 degrees as well as the immediate 8.5-degree turn, falls back to the shorter prediction when necessary, and rechecks clearance when carrying an existing grip. The solver limits shoulder travel to 33 mm and preserves both bone lengths and the wrist flex bound. It retains the last-resort 92 mm search and can still fall back to a fresh pose. Every elbow or wrist change above 50 mm still counts as a failure, including fallback poses.

| Original signed single-step test | Transitions | Q21c flags | Q22b flags |
| --- | ---: | ---: | ---: |
| 0.5, 1, 2 and 4 degrees | 406,286 | 0 | 0 |
| 6 degrees | 96,992 | 234 | 0 |
| 8 degrees | 95,122 | 2,622 | 0 |
| Total | 598,400 | 2,856 | 0 |

All 52,886 fully weighted static purchases also passed. Across the static sample there were zero elbow or middle forearm proxy penetrations above 2 mm at full weight. These tests use capsule approximations.

The new 37-pose test carries a grip across both direction reversals. It sweeps three sizes, two body types, mirrored positions, both arms and different guard shapes. Its 8-degree setting turns the target approximately 46 degrees from center. It is intentionally more severe than a single step.

| Maximum step | Transitions | Elbow flags | Wrist flags | Peak elbow / wrist (mm) | Releases |
| --- | ---: | ---: | ---: | ---: | ---: |
| ±2° | 230,960 | 0 | 0 | 50.0 / 50.0 | 0 |
| ±4° | 221,264 | 0 | 0 | 50.0 / 50.0 | 0 |
| +6° | 104,464 | 60 | 68 | 567.5 / 430.5 | 0 |
| −6° | 104,464 | 48 | 50 | 552.0 / 398.8 | 0 |
| +8° | 98,840 | 230 | 240 | 566.6 / 390.9 | 12 |
| −8° | 98,840 | 224 | 228 | 544.3 / 417.1 | 12 |

The faster repeated turns produced 1,148 joint flags across 406,608 transitions. A transition can flag both joints. The large peak displacements remain a visible risk. The two 8-degree runs each had eight targets more than 25 mm away. These synthetic counts do not predict the failure frequency in live matches. Longer prediction trials of 18, 22 and 27 degrees traded some elbow improvements for more wrist failures. Those variants were excluded.

## Gameplay and rendering

- The command audit passed 201,395 checks. Across three ranges, all 6,384 moves started during 38,646 bouts, with 25 draws and no missing starts. In 168,300 simulated duels across 935 comparable matchups, no pairing reached an 80% win rate. These checks cover the shared combat logic. The Q22b motion run also passed 228 guard trajectories, 342 transfer paths and 114 timing profiles.
- Q22b passed the Windows menu, focus recovery, practice, input audit and eight pilot fights. Five complete fixtures logged 6,366 weapon and shield samples, zero deep intersections and zero shield crossings. The three recording checks covered 5,081 ticks and 66 contacts. The player now writes quick contact evidence to the test log directory.
- Mesh work is split into blocks of 256 vertices. Distant rigid hair uses three vertices per strand, flexible strands use five and close views retain seven. The mixed 30,000-strand fixture writes 110,000 vertices instead of 150,000. The revised shader input path avoids redundant normalization. The geometry, follicle, follow and highlight tests passed. These counts measure work removed, not a guaranteed FPS gain.
- The Sumo, garment, body continuity, leg path and 18 arena floor checks passed on the Q22 source. Dedicated performances for each fighter, cinematic facial detail, natural garment motion and fully dimensional backgrounds remain unfinished. The review still showed stylized features and stiff clothing on the Sumo.

## Recorded Windows exchanges

All 50 combat events in the four 300-frame captures matched the order and values from Q21c. Muay Thai versus Judo recorded 14 contacts, Sumo versus Shaolin Monk 13, Viking versus Samurai 11 and Navy SEAL versus Army Ranger 12.

The extended Sumo recording retained the first 300 frames of reported Sumo joint data and all 13 contacts from the short version. It logged 23 total contacts. The last occurred at zero-based frame 535. The rounded Sumo pose was unchanged for up to 52 consecutive steps and changed again at frame 899. No adjacent downsampled frames were identical. Peak Sumo arm reach was 100% and peak leg reach was 99% of modeled limb length. The telemetry covers both sides of the Sumo. It cannot rule out skin or clothing clipping on either fighter.

Run `RecordExchanges.ps1` to generate the silent, local `Sumo-Exchange.html` viewer beside the `LongSumo.frames` directory. Use the arrow keys or choose a contact to inspect its frame. The viewer reads 1280 × 720 pictures captured during a forced UHD render. Image readback makes this capture unsuitable for benchmarking.

## Texture recovery and Windows memory

- Q22 passed 114 full-texture roster renders and 20 original reference checks. During a second-upload interruption test, all 114 reached the end with the expected 94 reserve and 20 base texture sets. Only 107 deliberate interruptions occurred. Fighters 108 through 114 used the fallback before reaching the injected failure, so the run failed coverage.
- Two Q22b Direct3D 11 sweeps finished all 114 fighters. They failed full-quality verification with 4 and 58 reserve substitutions respectively. The first affected IDs were 47 through 50. Both runs logged zero exceptions. The lowest sampled available Windows commit was 1,822 MiB and 690 MiB respectively, below the existing 2,048 MiB threshold. The highest sampled private allocations for the player were 2,573 and 2,460 MiB. Available commit describes a system-wide allocation limit. It differs from available physical RAM and video memory.
- The verification tool now records process and system memory, reports fighter IDs on fallback and verifies texture paths per fighter. The full-texture threshold is unchanged. A deliberate managed interruption tests partial-upload cleanup. Driver failure and actual VRAM exhaustion remain unverified.
- The Q22b offline guide uses Q22's verified full-resolution character pictures, with earlier selector and arena references. It passed the 114-profile, 18-arena and 105-fighter simulation guide checks.

## 4K performance

The Windows player ran Direct3D 12 on one GTX 1080 Ti using forced 3840 × 2160 offscreen rendering, 2× MSAA and the motion preset. Rates measure game frames divided by elapsed time. Each roster pair used 96 frames. The 384-frame repeat and Simulation tests were separate runs. The computer was shared and host load varied. These are observations rather than a controlled estimate of the effect of any single code change.

| Full-texture test | Q21c FPS | Q21c late frames | Q22 FPS | Q22 late frames | Q22b FPS | Q22b late frames |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Arcade, all 57 pairs | 99.57 | 95 / 5,472 | 98.87 | 110 / 5,472 | Ineligible | Mixed quality |
| Viking vs. Crusader, 384 frames | 62.58 | 43 / 384 | No repeat | — | 62.23 | 80 / 384 |
| Viking vs. Samurai, 90 seconds of Simulation | 74.12 | 350 / 6,672 | 64.28 | 1,502 / 5,786 | 75.56 | 459 / 6,801 |

The Q22 roster had 56 of 57 pairs averaging at least 60 FPS and 47 pairs with no late frames. Viking versus Crusader averaged 56.07 FPS and missed 62 frames. The Q22b 96-frame sample for that pair averaged 61.60 FPS and missed 16 frames. Other rows in the Q22b sweep used reduced textures, invalidating the aggregate.

The initial Q21c, Q22 and Q22b Simulation traces all peaked at frame 87 in shot 6. Q22b spent 9.529 ms updating, 0.431 ms submitting and 44.148 ms waiting in that 54.108 ms frame. GPU timing returned zero valid samples. The wait cannot be attributed to a GPU bottleneck from these logs. The Q21c repeat peaked at a different frame. A second GPU model, actual display latency and a zero-miss run remain outstanding.

The controller replay passed 2,832 simulated two-disconnect sequences and five inactive scenarios. No physical XInput controller was detected, so real button timing, reconnect behavior and input latency still need a device.

## Reproducing the checks

Run in PowerShell 7 at the repository root with the project dependencies and Unity toolchain installed. The launcher checks the local player and the reserve pack. Use the same installed package for both hardware runs. Keep test evidence outside the build directory.

```powershell
$t = './work/unity/tests'
$v = @{Variant='QualityPreviewQ22b'; ExpectedBuild='QualityPreview / Q22b-28Dec'}
$b = './Unity/Builds/QualityPreviewQ22b'
./Play-Gladiators.cmd --check
node "$t/CheckLauncher.cjs" --installed
& "$t/CheckCommandMotion.ps1"
& "$t/CheckGripSweep.ps1"
& "$t/CheckGripSweep.ps1" -Stress
& "$t/CheckGripSweep.ps1" -Rolling
& "$t/VerifySession.ps1" @v -Complete
& "$t/RecordExchanges.ps1" -Variant $v.Variant
& "$t/VerifyPlayer.ps1" @v -RequireFaces
& "$t/VerifyPlayer.ps1" @v -CastOnly -RetryMaps -RequireFaces
node "$t/CheckPackageIdentity.cjs" capture $b $v.ExpectedBuild > before.json
& "$t/MeasureRoster.ps1" @v -Samples 384 -FromPair 6 -LastPair 6
& "$t/MeasurePlayer.ps1" -Variant $v.Variant -Api D3D12 -Pairs Viking -MotionUhd -DurationSeconds 90
& "$t/MeasureRoster.ps1" @v -Samples 96
node "$t/CheckPackageIdentity.cjs" capture $b $v.ExpectedBuild > after.json
node "$t/CheckPackageIdentity.cjs" compare before.json after.json
```

Run `CheckGripSweep.ps1 -Rolling -Stress` separately. It currently fails the 6- and 8-degree sustained turns. For comparison against a prior recording, add `-Reference <previous-tape-directory>` to RecordExchanges. Run `node work/unity/tests/CheckExchangeReview.cjs <capture-directory>` to test all viewer controls and event links. Pass `-Api D3D12` to VerifyPlayer for an additional API check. The normal Windows player default here was D3D11.

Use `node work/unity/tests/CheckPreviewEvidence.cjs before.json after.json <Arcade/player.log> <Simulation/Viking.log>` with the original logs and append a second group of four files from another GPU. A single GPU or any late frames return status 2. Invalid evidence, including a single pair using reduced textures, must be investigated separately. Logs and hashes can check package consistency but cannot independently authenticate physical hardware.
## Build identity and remaining qualification

Q22b used source commit `c1da52d`. Its 490 files matched before and after the timed runs. The package SHA-256 was `8c490618621ce09f80a5fde565967a33d8bc7a58bb1021319d098d4ed7b98a47`. Q22 used `8a9a83c` and its measured package SHA-256 was `36a5e6c4d249f70718cc5b339240f26ff6f820f231f8ce421bd5009628ace4d8`.

All 57 Q22b Arcade pairings completed. Only 14 had full textures on both fighters. The other 43 had one or more substitutions, affecting 76 distinct fighters across the run. The verifier rejected the sweep. Repeating it on an idle host with sufficient commit, followed by another GPU model on the identical package, is necessary for release qualification.

The additional Q22b Direct3D 12 upload-interruption run and full roster verification were held after Windows reported as little as 1,681 MiB of available commit with the test player closed. At that level the game can skip full uploads entirely. The Q22b reference model files matched the SHA-256 checks, but the separate 20-fighter reference rendering pass after the full roster could not run. Q22 completed that reference rendering pass. The Q22b guide and review viewer passed automated navigation tests. The viewer test used a simulated DOM.
