# Windows combat preview

## Q20d Windows development preview, December 28

From the repository root with the large model files installed, run `node work/unity/BuildReserveMaps.cjs` before building. Choose **Gladiators > Build Q20d preview**. The build goes to `Unity/Builds/QualityPreviewQ20d`. Run `Play-Gladiators.cmd --check` to read the actual installed stamp, check the player files and look for missing or empty models and the 94 reserve packs. The launcher uses the latest installed stamp. Use `--q19 --check` or `--q18 --check` to compare versions. The selector still provides both modes. F5 starts a cinematic match. Assets, generated guides and Windows player binaries remain local.

### Changes in this preview

- The paired solver can move a grip around the end of an obstructing sleeve. A rescue candidate can be up to 400 mm at the wrist and 500 mm at the elbow from a rejected pose. For an established grip, the solver follows the previous contact, tries nearby wrist positions, then tries anchoring the elbow first near full extension. The previous-pose correction only accepts a step at or below 50 mm. When that fails the independent pose can still jump. Hand contact, forearm clearance, and temporal continuity are separate checks.
- The original 78,400-target sweep yielded 52,886 fully seated grips and zero elbow and mid-forearm proxy penetrations over 2 mm. The 216 mirrored motion passes are synthetic combinations. The same test now supports both directions and selectable angular steps.
- In Arcade the 114 profiles each have three individual stance paths. Simulation retains the paired root track and individual cinematic timing. The tests compared 342 different paths over 82,422 points with the impact window protected. These paths are layered over the existing library of 52 recorded segments. No dedicated historical recordings were added.
- Fitted facial and body contours changed on 93 expansion models. A comparison against Q19b found 138,081 vertex changes over 0.1 mm, including 40,929 in the head, with no new seam splits, inversions or shifted eye anchors. Sumo has separate heel, sleeve and compression changes. Tests exercised 33 foot pitches, 110,781 foot triangles and 1,207 bent arm triangles. These measurements cannot certify likeness or visual quality.
- Eighteen cinematic sets received 130,800 additional skyline triangles in total, baked into the respective set meshes. CheckSetFloor checks triangle area and floor clearance. Distant background layers remain.
- Motion rendering uses fewer interior shadow lookups and limits grazing-angle sampling at wide distance. A wide hair strip uses three triangles instead of five. All roots and tips remain. Close shots retain the original strips. Skinning reuses torso weights and avoids unused glove transforms. The cloth solver skips redundant interpolation within a single sheet.
- On Windows, the loader can request the reserve pack for 94 fighters and keep the original 20 on their base maps. It checks for less than 1,536 MiB of available physical RAM or 2,048 MiB of available commit, or Unity texture use within 768 MiB of reported GPU memory. This is an estimate. Other applications, driver allocations and non-texture resources can reduce the actual budget. The forced fallback case does not reproduce an out-of-memory crash.

### Reproduction

Run the following from the repository root in PowerShell 7. A marker named Unity/Logs/<variant>.cancel stops a superseded preview before the test requests the shared player lock. Remove it to resume. A `<variant>.cancel` marker in an explicitly supplied VerifyPlayer log directory cancels a queued obsolete verification with an error. Use a separate evidence directory for each preview.

```powershell
$t = './work/unity/tests'
$v = @{ Variant='QualityPreviewQ20d'; ExpectedBuild='QualityPreview / Q20d-28Dec' }
node "$t/CheckLauncher.cjs" --installed
& "$t/CheckCommandMotion.ps1"
& "$t/CheckRikishi.ps1"
& "$t/CheckSetFloor.ps1"
& "$t/CheckPadReplay.ps1"
$env:GRIP_EXTENDED='1'
try {
    & "$t/CheckPairedGrip.ps1"
    $env:GRIP_CONTINUITY='1'
    foreach($angle in '0.5','-0.5','1','-1') {
        $env:GRIP_DEGREES=$angle
        & "$t/CheckPairedGrip.ps1"
    }
} finally {
    Remove-Item Env:GRIP_EXTENDED,Env:GRIP_CONTINUITY,Env:GRIP_DEGREES -ErrorAction SilentlyContinue
}
& "$t/VerifySession.ps1" @v -Complete
& "$t/VerifyPlayer.ps1" @v -RequireFaces
& "$t/VerifyPlayer.ps1" @v -RequireFaces -ReserveMaps -CastOnly
& "$t/MeasureRoster.ps1" @v -Samples 96
& "$t/MeasurePlayer.ps1" -Variant $v.Variant -Api D3D12 -Pairs Viking -MotionUhd -DurationSeconds 90
```

The scripted controller replay exercises the production detection, neutral-stick and suspension code against simulated states, with stubs for the device list, clock and other engine dependencies. It covers 2,832 two-disconnect sequences and five inactive cases. It does not measure physical XInput latency or driver behavior.

Run `node work/unity/tests/Check4KPacing.cjs <roster/player.log> <simulation/Viking.log>` on the corresponding native offscreen runs. For multiple PCs, use `node work/unity/tests/CheckHardware.cjs <arcade1> <simulation1> <arcade2> <simulation2>` with the same installed version. Supply log files, not folders. The checker rejects inconsistent renderer, API, engine or build folder within a pair and counts repeat GPU models once. Verify matching build stamps separately. Exit 2 means valid evidence with missed deadlines or insufficient hardware coverage. Hardware comparisons still need a second physical GPU.

### Grip stress tests

| Guard step | Transitions | Q20b elbow + wrist flags | Q20d elbow + wrist flags | Q20d peak joint shift |
| --- | ---: | ---: | ---: | ---: |
| +0.5 degrees | 51,530 | 0 | 0 | 34.5 mm |
| -0.5 degrees | 51,562 | 4 | 0 | 38.3 mm |
| +1 degree | 51,280 | 20 | 0 | 48.7 mm |
| -1 degree | 51,302 | 20 | 0 | 43.0 mm |
| +2 degrees | 50,774 | 114 | 18 | 318.9 mm |
| -2 degrees | 50,754 | 134 | 16 | 313.8 mm |
| +4 degrees | 49,614 | 1,834 | 170 | 440.9 mm |
| -4 degrees | 49,470 | 1,962 | 218 | 442.8 mm |

The grip solver was unchanged between Q20c and Q20d. The four two-degree and four-degree runs **fail** the strict continuity check. Reproduce each separately with GRIP_EXTENDED and GRIP_CONTINUITY set to 1 and GRIP_DEGREES set to the signed step. The test counts elbow and wrist shifts over 50 mm independently. It found no elbow or forearm proxy penetrations over 2 mm in these cases. Larger jumps require further work.

### Complete replay regression

The initial Q20 and Q20b builds layered the Arcade transfer over Simulation's cinematic movement. With the same five seeds, both produced two negative body gaps at tick 1,631 of Viking versus Samurai (13.698 and 29.543 mm) and a negative shield gap at tick 1,637 of Assyrian Warrior versus Varangian Guard (63.240 mm). The short captures did not reach these failures.

Q20d applies the new stance paths in Arcade. Simulation uses its previous paired movement. Fight lengths changed when this was corrected. The five complete fights produced 6,366 weapon samples with zero negative gaps or shield crossings. The entire clearance CSV matched Q19b byte-for-byte. This restores the baseline for those seeds. It does not cover arbitrary weapon trajectories.

### Windows player results, December 28

The Q20d player passed the standard 114-fighter cast run with all original maps, all 20 reference regressions, and the forced low-memory cast run with 20 base sets and 94 reserve sets. All 114 face and full-guard pairs were verified in each run. The control audit covered 16 assignments and 128 armory views. The player passed practice, focus recovery, eight pilot matchups, the complete contacts check and three recording replays. Four 300-frame Arcade captures preserved the order of all 50 reference contact events. The video export is separate from the timing runs.

The benchmark used Direct3D 12 on one GTX 1080 Ti, driver 32.0.15.6094, and an i9-9900K. It drew offscreen at 3840 × 2160 with full maps and 2x MSAA. Starting CPU load is a one-second sample for each run. The sweep used 96 frames per pairing. Aggregate FPS uses the harmonic mean of the 57 reported rates. Simulation ran Viking versus Samurai for 90 seconds.

| Build | Starting CPU, Arcade / Simulation | Arcade FPS | Late of 5,472 | Pairs at 60+ | No late frames | Simulation FPS | Simulation late |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Q19b | 19.9% / 21.5% | 99.17 | 82 | 56 | 53 | 73.67 | 231 / 6,631 |
| Q20 | 83.8% / 100% | 99.49 | 75 | 56 | 50 | 49.94 | 2,777 / 4,496 |
| Q20b | 65.1% / 56% | 90.73 | 288 | 55 | 42 | 65.25 | 1,120 / 5,873 |
| Q20d | 37.2% / 30.8% | 99.25 | 89 | 56 | 52 | 68.25 | 477 / 6,143 |

Q20 had a 2.49 second Simulation stall on a saturated host. Encoding overlapped part of Q20b Simulation. These are separate load conditions. Q20d missed 84 of 96 deadlines for Viking versus Crusader in the sweep. The strict pacing gate remains open.

A consecutive comparison ran Q19b first for each test, then Q20d. No second GPU was available. The small differences do not establish a throughput gain.

| Match | Q19b FPS | Q20d FPS | Q19b late | Q20d late | P95 ms, Q19b / Q20d |
| --- | ---: | ---: | ---: | ---: | --- |
| Simulation, Viking / Samurai | 74.82 | 74.99 | 267 / 6,735 | 249 / 6,750 | 16.11 / 15.98 |
| Arcade, Viking / Crusader | 61.58 | 61.58 | 90 / 360 | 86 / 360 | 17.08 / 17.14 |
| Arcade, Nubian / Onna-Bugeisha | 63.65 | 63.68 | 2 / 360 | 4 / 360 | 16.35 / 16.33 |

For the last two comparisons use MeasureRoster with `-FromPair 6 -LastPair 6 -Samples 360` or `-FromPair 50 -LastPair 50 -Samples 360`. Change both the expected stamp and the variant for an earlier build.

## Q19b Windows preview

Run `node work/unity/BuildReserveMaps.cjs` once from the repository root with the original expansion assets installed and after changing those assets. This creates 94 smaller texture sets in Unity's local Library directory. In Unity choose **Gladiators > Build Q19b preview**. The Windows player goes to `Builds/QualityPreviewQ19b`. The default launcher looks for the newest installed build stamp. Verify it with `Play-Gladiators.cmd --check`. Use `--q18` to compare with Q18.

### Changes and limits

- The movement bank retains the same 52 source segments. All 114 choreography profiles now adjust the preparation and recovery phases of recorded melee transfers separately. This is retiming of shared recordings. Individual historical recordings remain outstanding.
- The two-link arm solver can find a second contact around an obstructed sleeve. During a settled grip the arm can stay on the moving sleeve if the wrist, forearm, elbow and palm still clear the opponent. It discards prior state on releases, partner changes and long time steps. The safety check preserves bone lengths and wrist flex. Hard guards can still produce abrupt changes.
- Arcade and distant cinematic shots share the wide mesh. Camera cuts 1, 2 and 5 retain the original detail. Stride weights are bound once, the drape grid is sampled across disjoint ranges and both cuffs reuse a per-frame rotation table.
- Windows requests the reserve set when available physical memory falls below 1536 MiB or available commit falls below 2048 MiB at portrait load. This affects the 94 expansion models. The reserve pack uses 2048, 2048 and 1024 square textures, reducing texel count by 75%. The guard does not predict GPU allocation failures or recover from every memory condition. A reserve pass cannot certify full-map rendering.
- Additional geometry covers the perimeter of 18 cinematic sets. Distant scenery still includes photographic layers. The fit pass adjusts the facial surface and upper body on 93 models. Six cropped hairstyles use the new comb direction. Sumo has separate elbow, ankle and garment tuning.

### Reproducing the checks

From the repository root use the following commands in PowerShell. Run the Windows player checks sequentially.

```powershell
$t = 'work/unity/tests'
$v = @{Variant='QualityPreviewQ19b'; ExpectedBuild='QualityPreview / Q19b-28Dec'}
node "$t/CheckLauncher.cjs" --installed
& ./$t/CheckCommandMotion.ps1
& ./$t/CheckSetFloor.ps1
& ./$t/CheckFieldSculpt.ps1
& ./$t/CheckRikishi.ps1
$env:GRIP_EXTENDED='1'
$env:GRIP_CONTINUITY='0'
& ./$t/CheckPairedGrip.ps1
$env:GRIP_CONTINUITY='1'
& ./$t/CheckPairedGrip.ps1
& ./$t/VerifyPlayer.ps1 @v -RequireFaces
& ./$t/VerifyPlayer.ps1 @v -CastOnly -RequireFaces -ReserveMaps
& ./$t/VerifySession.ps1 @v -Complete
& ./$t/MeasureRoster.ps1 @v -Samples 96 -Require60
& ./$t/MeasurePlayer.ps1 -Variant QualityPreviewQ19b -Api D3D12 -Pairs Viking -MotionUhd -DurationSeconds 90 -Require60
```

The half-degree test holds the initial contact and rotates the opposing guard by half a degree. It counts motions greater than 50 mm separately for elbow and wrist. These are synthetic transitions, not observations of every rendered frame. For a baseline pass both prior source files with `-ReferenceView` and `-ReferenceBody`. The previous solver fails the stricter release test. The optional `-CompareSource` on CheckFieldSculpt.ps1 accepts a prior FieldSculpt.cs.

## Q18 checkpoint

Use **Play-Gladiators-Q18.cmd** for this preview. The Q17b and Q13c builds remain available. From PowerShell at the repo root, run the Q17b verification commands below with variant `QualityPreviewQ18` and stamp `QualityPreview / Q18-28Dec`. A Q18 run must use its own build stamp and a fresh output folder. Use the same presets as Q17b for comparisons.

- **Movement.** The new strike library contains 52 segments including 50 mapped to attacks. The tests match 3,288 upper and 2,688 lower commands, excluding 408 ranged slots. Each slot is a route into a shared motion library, not a unique new clip. Swordplay and punch windows contribute to weight transfer and approach. Weapons and paired work retain their separate wrist, foot and timing constraints. Original BVH files stay outside Git. See the source manifests in the [project notes](README.md).
- **Two-person actions.** The paired bank now holds twelve dual-role excerpts, with four extra windows from resisted pulls. Nine grip families, both roles and twelve sources give 216 mirrored tests. The solver tries additional wrist directions against blocked sleeves and keeps the palm angle and bone lengths bounded. It permits more elbow swivel for the rescue pass. In 52,886 fully weighted trials the elbow count moved from 174 to 166 and the forearm count from 176 to 174. No final palm overlap over 2 mm or grip gap over 25 mm remained. Inspect rapid transitions for visible arm snaps.
- **Character fit.** The Sumo gets a revised belt profile, lower abdominal volume and shoulder contours. Profile-dependent temple, chin and jaw offsets run on the 93 fitted meshes. Existing expressions, hair and costume assets remain shared. Geometry tests found no inverted triangles, shifted eye anchors or opened seams in that set.
- **Rendering.** Distant film cuts 4 and 6 reuse the reduced mesh in motion mode. The perspective material remains active. Q18 reduces the interior contact kernel to six radial samples in motion mode and five orthographic light-ray samples. Image edges and the maximum-quality preset retain full sampling. Arena bounce is tinted by venue, and penumbra direction follows the key light on the cinematic floor. The analytic half-plane tests in `node work/unity/tests/CheckMotionShadow.cjs` report normalized mean and worst differences against full sampling. Contact shading is approximate and requires visual inspection at narrow silhouettes.

### Q18 measured results

Run `node work/unity/tests/Check4KPacing.cjs <Arcade-player.log> <Simulation-Viking.log>` from the repository root with the complete 57-pair roster trace and a 90-second or longer Viking versus Samurai trace from the same build and host. Use the 4K motion preset for both. The command validates full maps, 2x MSAA, the native draw size, fighter IDs and sample counts. Exit 1 rejects incomplete or incompatible evidence. Exit 2 identifies valid tests with missed deadlines and prints affected pairs and the dominant stage of their worst frame. Exit 0 covers only the sampled offscreen frames. Display presentation and other hardware need separate checks.

The i9-9900K and GTX 1080 Ti Arcade sweep produced 99.2 aggregate FPS, 56 of 57 pairs averaging at least 60 FPS, 49 meeting every sampled deadline and 133 late frames in 5,472. A quieter host contributed to the result. The Q17b reference started at 47.4% CPU utilization, Q18 at 20%. In the new same-day 360-frame runs, Viking versus Crusader missed 234 then 181 deadlines, Nubian Spearman versus Onna-Bugeisha missed 98 then 156 and Spartan versus Athenian Hoplite missed 15 then 7. The Q17b runs came first. CPU preflight load for the Nubian runs was 25.1% then 55.1%.

In the 90-second 4K motion Simulation test, Viking versus Samurai averaged 68.17 FPS with 957 of 6,136 intervals over budget, three restarts, a 20.98 ms 95th percentile and an 85.30 ms maximum. Unity reported zero usable GPU timing samples. Do not treat a zero return as measured GPU duration. The camera renders a native offscreen frame, excluding display sync and input latency.

The isolated motion test compares the live recording with zeroed channels using the same command, authored solver and older fighter takes. It detected a change in the chest transfer target for every melee command across 19 sample phases. Peak per-command differences ranged from 1.953 to 36.121 mm. This is evidence that data contributes, not a score for subjective smoothness. All 408 ranged commands were excluded. The paired keys and strike bank were regenerated and checked against the source recordings.

## Q17b checkpoint

Use Shift + F10 in combat for the 4K motion preset, F10 for maximum quality, I for statistics and F5 for Simulation. The comparison build uses Q16's menu, arenas and move-card references in the field guide with fresh Q17b stance and face captures. Run the launcher with `--check` to check the player files without starting the game.

- **Human motion.** The [strike manifest](../work/unity/StrikeStudies.csv) covers 20 windows from ten 120 Hz trials. The command test found 612 upper and 411 lower assignments across 114 fighters. These are 1,023 of 6,384 normal command slots. Eighteen tracks feed attacks and two additional tracks support guard transitions. Weapons, range, special actions and contact timing retain their own rules. Arcade changes approach and recovery. Simulation retains its previously synchronized pair movement.
- **Contact.** The first Q17 build showed two blade penetrations in Viking against Samurai. The final test includes 7.743 mm and 12.206 mm synthetic regressions, bounded exit corrections and a five-fight check with 6,366 measured samples. No weapon overlap or shield crossing remained in those samples. In the independent grip suite, elbow and mid-forearm flags fell from 178 each to 174 and 176 in 52,886 fully weighted placements. The two counts can overlap. This remains open.
- **Anatomy and light.** The Sumo uses a revised waist, ankle contours and a shin-driven foot pivot. Another 93 fitted models have cheek, eyelid and nose relief following their own face profiles. The geometry tests found no reversed triangles, displaced eye anchors or split seams. The fill and rim lights track the key direction. Hair, deep folds and arena depth still need production artwork.
- **Rendering.** Wide Arcade shots reduce selected curved-edge subdivisions. Shared UV edges keep consistent decisions, with extra detail retained around the face, hands, long curves and partial garment cuts. The 128 topology tests check winding and area. Close views retain full geometry. The player reports geometry counts and time spent in individual character stages. Zero GPU samples means unavailable. The render study measures CPU and GPU wall time together, including readback.
- **Reliability.** A full cast run overlapped other tests and failed at fighter 91 on a 64 MiB texture allocation. The isolated run passed all 114. The Windows verification and timing scripts now use one shared mutex to prevent concurrent player tests. This only coordinates these scripts. Low-memory and multi-process stress remain open. Run video capture and rendering studies separately.

For per-command traceability set `$env:GLADIATORS_TRACE_STUDIES='1'` before running `work/unity/tests/CheckCommandMotion.ps1`. STUDY rows report publication number, zero-based command slot, capture track, hit tick and recovery ticks. On NVIDIA systems use `node work/unity/tests/MeasureNvidia.cjs 120 > gpu.csv` to record half-second board samples for two minutes. The result includes other applications and loading time. It does not measure individual frame costs.

From the repository root, use these commands on a Windows test PC with the preview installed.

```powershell
$t = 'work/unity/tests'
$version = @{Variant='QualityPreviewQ17b'; ExpectedBuild='QualityPreview / Q17b-28Dec'}
& ./$t/VerifyPlayer.ps1 @version -RequireFaces
& ./$t/VerifySession.ps1 @version -Complete
& ./$t/MeasureRoster.ps1 @version -Samples 96 -Require60
& ./$t/MeasurePlayer.ps1 -Variant QualityPreviewQ17b -Api D3D12 -Pairs Viking -MotionUhd -DurationSeconds 90 -Require60
& ./$t/CheckPhysicalPad.ps1 -Port 0 -Seconds 60 -RequireReconnect -RequirePass
```

The timing commands with `-Require60` fail if any frame misses its deadline. Inspect the saved traces with `node work/unity/tests/CheckFramePeaks.cjs path/to/player.log`. Run the controller probe with a physical pad and follow the prompts. A missing device fails the required test. Raw XInput hardware evidence must be supplemented by an in-game focus, remapping and reconnect test.

### Measured on December 28

On an i9-9900K and GTX 1080 Ti the Direct3D 12 Arcade sweep rendered 96 frames per pair at 3840 × 2160 with 2× MSAA and full maps. The test uses an offscreen draw with a proof image. These measurements exclude controller latency and display synchronization.

| Build | Mean at least 60 FPS | All frames on time | Late / 5,472 | Aggregate FPS |
| --- | --- | --- | --- | --- |
| Q16 reference | 54 / 57 | 42 / 57 | 310 | 90.2 |
| Q17b | 51 / 57 | 39 / 57 | 514 | 81.9 |

Keep the release on hold. The wide mesh removed more than half of the extra subdivisions on Viking and Crusader, but the measured sweep regressed. In a 360-frame comparison Viking and Crusader went from 49.51 to 39.59 FPS and from 53.43 to 53.10 FPS on a second run. Nubian Spearman and Onna-Bugeisha went from 49.84 to 54.29 and then from 54.63 to 58.78. Run order was reversed on the second pass. CPU load changed across runs. These results do not establish a general speedup.

In 360-frame retests of all six pairs below 60, Highlander, Ming Guard and Aztec Jaguar pairings each met every deadline. Spartan averaged 69.98 FPS but missed 74 deadlines. The 90-second Viking versus Samurai Simulation test ran at 11.44 FPS after 100% preflight CPU utilization. It averaged 59.03 FPS on a second run after a 40% preflight reading, with 1,199 late frames out of 5,313 and three restarts. Preflight measures the host before launch, not exclusive game usage.

Full 4K held draws with shadows and 2× MSAA took 16.74 and 18.06 ms for Viking and Crusader. Disabling contact detail in the render study measured 13.42 ms. Profile that shader first, then repeat with alternating settings across poses. The shipping preview keeps contact detail on. Unity returned zero valid hardware timings. Across 1,193 NVIDIA board readings beginning partway through the sweep and continuing through the first repeat series, 175 reached at least 95% utilization, with maxima of 65 °C and 8,900 MiB. This includes loads and activity from other programs.

## Q16 controls and performance checks

The Q16 preview includes a new defensive shortcut. Hold the stick down first, hold Combo and tap Jump. Angle down and away to avoid a low attack, or down and toward the opponent to break a grab. The shortcut uses mapped buttons. The keyboard still uses Down, then Up. On focus return, release the stick to neutral. Losing the last detected controller during active gamepad combat pauses the match. Automated tests inject button states and device counts. A physical disconnect, reconnect and input-to-display latency test are still needed.

The performance preset uses the regular color, normal and material maps plus a shorter shading path for the original rigs in Arcade. It omits some close-range procedural surface detail. Film and maximum detail retain the previous material path. Only the 2x MSAA performance preset is timed below.

On the GTX 1080 Ti and i9-9900K, Q16 averaged 60 FPS or above for 54/57 pairs in the short Arcade sweep. Only 42/57 pairs kept all 96 frames within budget. There were 310 late frames out of 5,472 compared with 232 for the Q15 reference. Preflight CPU load was 65.6% versus 27.6%. A new Q15 sweep overlapped Unity compilation and is retained separately as a stress sample. The background workload was not controlled.

| 360-frame Arcade tests | FPS | Late frames | Preflight CPU |
| --- | ---: | ---: | ---: |
| Viking and Crusader | 52.90 | 321 | 49.3% |
| Lakota and Maori | 54.08 | 342 | 50.5% |
| Spartan and Hoplite, Q15 first | 57.88 | 245 | 53.4% |
| Spartan and Hoplite, Q16 second | 70.76 | 45 | 50.6% |
| Spartan and Hoplite, Q16 first | 54.97 | 272 | 62.8% |
| Spartan and Hoplite, Q15 second | 68.48 | 67 | 46.2% |

The Spartan's first 96-frame sample reached just 41.11 FPS. Do not extrapolate 360-frame results to long sessions. The 20-second cinematic runs averaged 58.22, 62.13 and 83.76 FPS for Spartan, Viking and Sumo respectively, all lower than the Q15 reference. Viking versus Samurai completed three restarts in 90 seconds, averaging 59.33 FPS, with 1,932 late frames of 5,340. Its longest interval measured 66.65 ms. Until the high frame times are resolved, keep the Q13c launch preference and profile the main thread, GPU and renderer together before removing more surface detail.

From the repository root, run the samples one at a time. The partial sweeps use zero-based pair indices. Compare logs under similar background load and preserve the preflight JSON. The game renders offscreen and includes waits between frames. Display synchronization and controller input latency are outside the measurement.

```powershell
./work/unity/tests/MeasureRoster.ps1 -Variant QualityPreviewQ16 -Samples 96
./work/unity/tests/MeasureRoster.ps1 -Variant QualityPreviewQ16 -Samples 360 -FromPair 6 -LastPair 6
./work/unity/tests/MeasureRoster.ps1 -Variant QualityPreviewQ16 -Samples 360 -FromPair 50 -LastPair 50
./work/unity/tests/MeasurePlayer.ps1 -Variant QualityPreviewQ16 -Api D3D12 -Pairs Spartan -MotionUhd -ArcadeUhd -Samples 360
./work/unity/tests/MeasurePlayer.ps1 -Variant QualityPreviewQ16 -Api D3D12 -Pairs Spartan,Viking,Sumo -MotionUhd -DurationSeconds 20
./work/unity/tests/MeasurePlayer.ps1 -Variant QualityPreviewQ16 -Api D3D12 -Pairs Viking -MotionUhd -DurationSeconds 90
```

Across 55,562 same-clip pairs, 448 command-only trajectories stayed within 3 cm translation, 8 degrees of yaw and 6 degrees of tilt throughout the sampled path, down from 1,766. These are relative offsets before inverse kinematics and filtering. They do not measure perceived quality. All 29,880 protected samples retained zero additional displacement. The seven-scale grip test measured 178 elbow and 178 mid-forearm flags in 52,886 fully weighted targets. The proxies can both flag the same arm. Repeat with `GRIP_EXTENDED=1` and `CheckPairedGrip.ps1`.

## Q15 diagnostics

Run the tests below with `-Variant QualityPreviewQ15` and keep the untrimmed logs. `FRAME_PEAK` records the longest sample, camera angle index, timestamps around the main update and draw submission, time until the coroutine resumes, and the number of intervals over 100 ms. The yield includes operating system scheduling and synchronization. It is not a GPU timer. `POSE_COST` measures each original rig's mesh, anatomy and garment stages in milliseconds per frame. Jobs overlap, so adding these per-character counters can double count time. Replaced donor rigs bypass these counters.

Run `work/unity/tests/CheckFittedSurface.ps1` for a serial comparison with 1, 2 and 4 workers. The reference uses the same triangle order, area weights and separate UV islands. The animated buffers are rebuilt on each pose.

## Q15 release checks

Keep the Q13c default. Q15 uses the motion material throughout the performance preset, including close-ups. The maximum-detail preset still provides the denser surface. The timed tests here cover the 2x MSAA performance path on the i9-9900K and GTX 1080 Ti. They use full maps, Direct3D 12 and an offscreen 3840 x 2160 target. Display synchronization and input latency are outside this measurement.

| Arcade test | Q14 | Q15 |
| --- | ---: | ---: |
| Pairs averaging at least 60 FPS | 54/57 | 55/57 |
| Pairs without a late frame | 47/57 | 46/57 |
| Frames above 1/60 second | 292/5472 | 232/5472 |
| CPU utilization before sweep | 62.8% | 27.6% |
| Spartan 360-frame retest FPS | 57.61 | 67.42 |
| Spartan 360-frame retest late frames | 301 | 92 |
| Spartan 360-frame retest model time | 14.53 ms | 11.84 ms |
| Spartan 360-frame retest worst frame | 29.56 ms | 32.87 ms |

The preflight CPU load differed between runs, including 36.7% and 29.2% in the Spartan retest. Short samples cannot establish sustained improvement. Viking versus Crusader and Lakota versus Maori missed 96/96 each. More than half of each worst frame elapsed after submission. Profile the render thread, GPU and scheduler together. The Nubian Spearman versus Onna-Bugeisha update took 14.37 ms of its 21.43 ms peak.

The 20-second simulations averaged 61.37 FPS for Spartan versus Athenian Hoplite, 69.32 for Viking versus Samurai and 84.51 for Sumo versus Shaolin Monk. They missed 406/1228, 138/1387 and 91/1691 deadlines respectively. The four Viking trials peaked at 64.09, 35.04, 34.04 and 35.72 ms. A 90-second run completed three restarts at 66.75 FPS. It missed 1,006 of 6,009 deadlines, peaked at 68.72 ms and recorded no frames above 100 ms. An older game window was open on the same machine. The tests did not isolate background GPU use or determine the cause of the Q14 stalls.

Run from the repository root and pass the resulting player log to the diagnostic check. It accepts additional logs as arguments. A majority label means the stage took more than half the peak interval. A zero pose breakdown can mean the rig bypassed instrumentation.

```powershell
./work/unity/tests/MeasureRoster.ps1 -Variant QualityPreviewQ15 -Samples 96
./work/unity/tests/MeasurePlayer.ps1 -Variant QualityPreviewQ15 -Api D3D12 -Pairs Spartan -MotionUhd -ArcadeUhd -Samples 360
./work/unity/tests/MeasurePlayer.ps1 -Variant QualityPreviewQ15 -Api D3D12 -Pairs Viking -MotionUhd -DurationSeconds 90
$run = Get-ChildItem Unity/Logs/RosterFrames-Arcade-* -Directory | Sort-Object Name | Select-Object -Last 1
node work/unity/tests/CheckFramePeaks.cjs "$($run.FullName)/player.log"
```

## Q14 release checks

On the GTX 1080 Ti and i9-9900K, Q14 improved the estimated aggregate rate across 57 short Arcade samples from 91.1 to 93.4 FPS. Late frames fell from 439 to 292 out of 5,472. Fully on-time pairs fell from 49 to 47. The three slowest pairs were Spartan and Athenian Hoplite, Viking and Crusader, and Nubian Spearman and Onna-Bugeisha. Preflight utilization varied. Keep individual timings and host data with the results.

From the repository root, run these PowerShell commands serially. Leave the machine free of other graphics tests. Repeat the two player tests with `QualityPreviewQ13` for comparison.

```powershell
./work/unity/tests/MeasureRoster.ps1 -Variant QualityPreviewQ14 -Samples 96
./work/unity/tests/MeasurePlayer.ps1 -Variant QualityPreviewQ14 -Api D3D12 -Pairs Spartan -MotionUhd -ArcadeUhd -Samples 360
./work/unity/tests/MeasurePlayer.ps1 -Variant QualityPreviewQ14 -Api D3D12 -Pairs Viking -MotionUhd -DurationSeconds 20
```

The 360-frame Spartan Arcade retest went from 59.17 to 53.02 FPS. The two runs used 2x MSAA at 3840 x 2160. The Q14 model update alone took 15.82 ms on average. In three 20-second Q14 Viking versus Samurai simulations, the slowest frames lasted 2428.62, 2493.11 and 176.87 ms. Two follow-up Q13c controls peaked at 99.44 and 150.76 ms. The logs do not establish the cause. Capture the render thread, GPU, asset loads and main thread during the stall before promoting this preview.

## What to try

- Press **Enter** for Arcade or **F5** for Simulation. **I** shows the render resolution and the measured frame rate over the last half second. **L** on the roster and **F1** during combat open the fighter’s move list.
- With Auto selected, F5 draws at the current display or window size using the high-detail shaders, full maps, 4× multisampling and the 4096 shadow map. Press **F12** in Simulation to switch between Native and a 3840 × 2160 scene. Native avoids supersampling a smaller display. A supersampled image can still resolve finer edges. Selecting UHD on the roster first keeps the UHD target on entry.
- In the separate Jade Gate HDRP project, the recorder samples one pose per frame at 3840 × 2160 and 60 fps. Offline recording takes as long as each draw needs. The resulting frame rate measures the file’s playback cadence.
- The Samurai wears a red lacquer faceplate with gilt teeth, fangs, cheek plates and a raised brow. It is attached to the moving head. The roster picture remains the art reference. The in-game view depends on lighting, lens and pose.
- For a reproducible disarm in Jade Gate use cast **49,17,5211**. The Monk’s empty-hand release reaches the Samurai’s grip on combat tick 173. The katana comes free about five seconds into the take and lands on the paving. The result depends on the fighters and seed. The test does not insert a forced release.

## Movement and combat checks

The 114 fighters each have four basics and 52 combinations. A shared capture library is combined with authored weight transfer, footwork, arm paths, defense, recovery and grip constraints. This is procedural variation on captured performances. There are no claims of 6,384 separate recordings or historically validated outcome probabilities.

| Test | Observation |
| --- | --- |
| Combat book | 6,384 actions including 5,928 combinations, 2,688 lower attacks and 4,830 available defense choices |
| Command trajectories | 56,174 comparisons of commands with a shared clip. No tested pair stayed within 5 mm throughout. All 38,304 protected timing samples passed. |
| Lower attack targets | Compared with 46c79c0, mean peak step distance fell 51.1% across 2,688 commands. Mean peak third difference (a measure of abrupt motion) fell 60.3%, or 53.4% when the reference foot plant was included. These are ankle target paths, before final skin and cloth. |
| Shield fittings | All 26 shield users passed in 156 poses. The maximum measured grip and strap offsets were 0.002 mm and 0.001 mm. These check attachment points, not every possible weapon path. |
| Roster checks | 1,368 valid leg samples for 114 fighters. The build-stage placeholder detector found no flat cyan or magenta regions in 48 fitting images and 6 Windows test frames. |
| Headless matchups | 6,441 pairs, 113 repeated outcomes matched, 0 stalls, 6 draws. All 56 command slots appeared and 6,130 distinct fighter actions started. |
| Headless outcomes | 537 disarms, 22 finishing holds and 9,625 wounds. These results test logic without the rendered collision pass. |
| Monk robe | Eight synthetic poses. Summed vertex penetration above 2 mm fell from 24.468 m to 7.712 m, a 68.5% reduction. The sum covers many vertices and does not describe a single overlap distance. |
| Packaged Windows verification | All 114 profiles and the 20 detailed rig checks passed. Spartan hand-axis error fell from 0.66° to 0.03°. Worst Viking pose RMS fell from 14.100 mm to 5.521 mm using unchanged Windows reference samples. |
| Skinning | 445,999 source vertices grouped into 176,954 common transforms. Maximum discrepancy 1.94 × 10⁻⁷ across 5,351,988 position and normal comparisons. |
| Contact math | 230,400 comparisons across 38,400 cases. The 67,200-query Mono timing sample took 181.82 ms versus 616.23 ms on the reference implementation. |

Run the PowerShell checks under `work/unity/tests` from the repository root. The relevant scripts are `CheckCombatBook.ps1`, `CheckCommandMotion.ps1`, `CheckLive.ps1`, `CheckMonkRobe.ps1`, `CheckSkinPalette.ps1` and `CheckContactMath.ps1`.

## Frame timing

Run these commands separately from the repository root in PowerShell. The default four matchups produce three modes and 12 proof frames in `Unity/Logs/FrameTest-*`. The default Arcade size is 1920 × 1080. Supply `-ArcadeUhd` for the 3840 × 2160 Arcade pass. `-MotionUhd` selects the Shift+F10 setting for fixed 4K passes. The display-size reference stays at 4×.

```powershell
./work/unity/tests/MeasurePlayer.ps1 -Variant QualityPreview -Api D3D12 -ArcadeUhd -MotionUhd
./work/unity/tests/MeasurePlayer.ps1 -Variant QualityPreview -Api D3D12 -ArcadeUhd
./work/unity/tests/MeasureRoster.ps1 -Samples 96
./work/unity/tests/MeasureRoster.ps1 -Samples 96 -Simulation
./work/unity/tests/MeasurePlayer.ps1 -Variant QualityPreview -Api D3D12 -MotionUhd -Pairs Viking -DurationSeconds 600
```

`MeasureRoster.ps1` runs 57 adjacent publication-number pairings and checks dimensions, full maps, antialiasing, API and per-pair images. Proofs are reduced after timing. `-FromPair` resumes from a zero-based index in a new folder. Keep partial traces separate. Use `-Require60` to flag samples slower than 16.67 ms after writing the evidence. Folder names begin with `Unity/Logs/RosterFrames-`. A slow pair needs a second test with a common opponent before attributing the cost to one character.

The default MeasurePlayer run uses 240 timed frames per result after loading full textures and warming up the camera. The input tape advances one combat tick per render. The standalone test forces the camera to render and resolve into a texture even when the window is hidden, then reads a proof image outside the timing interval. The test disables display synchronization. It measures rendered throughput without monitor presentation or interactive UI load. Full-screen play, longer fights, more complex sets and other software using the GPU can change the result. A 60 fps average can include frames that take longer than 16.67 ms.

### Packaged player sample, 23 December 2026

Core i9-9900K and GeForce GTX 1080 Ti, standalone Windows x64, Direct3D 12. Both opponents face the Samurai. The six cases use full maps and 4× MSAA. Late frames exceed 16.67 ms. These samples do not establish a sustained minimum.

| Opponent | Mode | Render size | Average FPS | Median ms | 95th percentile ms | Worst ms | Late / 240 |
| --- | --- | --- | ---: | ---: | ---: | ---: | ---: |
| Viking | Arcade | 1920 × 1080 | 61.93 | 15.41 | 20.08 | 28.90 | 65 |
| Viking | Simulation | 1920 × 1080 | 57.38 | 16.13 | 25.07 | 42.17 | 86 |
| Viking | Simulation | 3840 × 2160 | 40.93 | 24.48 | 26.40 | 36.87 | 238 |
| Shaolin Monk | Arcade | 1920 × 1080 | 72.38 | 13.54 | 15.77 | 20.45 | 5 |
| Shaolin Monk | Simulation | 1920 × 1080 | 71.02 | 13.58 | 17.85 | 21.66 | 19 |
| Shaolin Monk | Simulation | 3840 × 2160 | 65.51 | 15.08 | 19.20 | 58.77 | 35 |

### Jade Gate recording checks

The silent H.264 captures are 3840 × 2160 at 60 frames per second. The disarm excerpt has 475 frames. The 4,409-frame Viking vs Samurai fight uses cast 13,17,7139. The Samurai wins after 71 exchanges. The 28 saved stills yielded two cyan detector flags on the teal roof at the upper right in frames 180 and 192. Neither region covered a fighter. The detector remains sensitive enough to flag these small blocks.

The full take predates the last swept-path correction below. The hilt, middle and tip check reported 8,158 traces, zero sword-through-shield crossings and 2.0 mm maximum overlap. A separate check of dressed geometry across 4,279 poses found 11.9 mm maximum weapon-to-body overlap, 0.9 mm steel-to-steel, 0.2 mm sword-to-shield and 0.8 mm axe-to-own-shield. Those tests measure individual poses. A check between poses also detected a 416.6 mm residual between opposing weapons. This measures how far a point travelled along the original contact normal past its allowed end position. It does not describe the visible intersection depth in any one image.

The two saved files also passed complete FFmpeg decodes and an automated scan of all 4,884 frames at 640 × 360. No uniform cyan or magenta block measuring at least 16 × 8 pixels at that scale was detected. This check is aimed at blank silhouettes. Small or brief defects may still be visible in live play. To repeat it with FFmpeg on PATH, run `node work/unity/tests/CheckCostumeFrames.cjs MOVIE1.mp4 MOVIE2.mp4`. To check the streams individually, run `pwsh -File CinemaHDRP/Tests/CheckTake.ps1 -Movie MOVIE.mp4 -Silent`.

The Windows player was verified with GameAssembly.dll SHA-256 `9F62B0575BA4571B9CC6598C42CD10A17E31EC495474817D2CEE944A8CAD0D35`. The separate Jade Gate project has an additional solver specific to Viking on the left and Samurai on the right. `CheckJadeSteel.ps1` passed 754 isolated geometry cases. `CheckJade.ps1` finished 400 logic-only seeds and eight exact replays. Neither check substitutes for the full dressed contact replay.

### Final contact replay

The final solver tests candidate arcs about the grip and short wrist rolls against the moving shield, dressed body envelopes and previous weapon positions. Pulling the axe back whenever it passed the rim caused a 45.8 mm own-shield overlap during development. That version was discarded. The extra pass now runs on unresolved opposing contact, body intrusion or an actual own-shield overlap at the current pose.

The full `ReplayTest.once` run with the same cast and seed finished in 2,924 ticks including the end hold. The Viking won this time. Deflections affect contact decisions, so the replay diverges from the saved movie. Comparing maxima across these two fights is useful for diagnosing the solver, but is not a controlled measurement of the same motions.

| Measure | Saved movie | Final replay |
| --- | ---: | ---: |
| Weapon traces | 8,158 | 5,188 |
| Sword crossings through shield | 0 | 0 |
| Dressed poses tested | 4,279 | 2,796 |
| Body to body | 0.0 mm | 1.7 mm |
| Body to shield | 2.0 mm | 2.0 mm |
| Weapon to body | 11.9 mm | 27.9 mm |
| Opposing steel | 0.9 mm | 0.7 mm |
| Sword to shield | 0.2 mm | 0.0 mm |
| Axe to own shield | 0.8 mm | 0.8 mm |
| Opposing sweep residual | 416.6 mm | 2.1 mm |
| Own-shield sweep residual | Untracked | 258.0 mm |
| Poses with over 20 mm intrusion | 0 | 1 |
| End hold overlap | 0.0 mm | 0.0 mm |

The strict 5 mm check still flags the weapon-to-body maximum and the own-shield sweep. Near the rim, motion beyond the original contact plane can include travel past the edge. The residual alone cannot distinguish a rim escape from tunnelling. The sampled 0.8 mm result does not establish clearance throughout the swing. A separate trial of short straight wrist translations failed to clear the worst body contact and was removed. No engine warnings were logged for the final replay.

## Fighter likeness and Sumo motion review

The 114 selector tiles are the visual references. The Sumo refit changes the shape of the moving mesh after recording the face and cloth coordinates. The revised head, neck, arms, waist, knees and ankles still use the existing skeleton. A wider back yoke and a higher front neckline keep the indigo top clear of the chest fold. The Imperial Guard has separate hand pivots and weights for the joined fingers on his scan.

To reproduce the comparison, use the Unity editor with the roster open. Place one request at a time in `Unity/Logs/Review.once`. Wait for the completion line in the editor log after each request.

- `proof:all` writes a face, a full guard and two stance measurements for each fighter in the new `Posture-*` directory. The full guard retains weapons. Four close-ups hide equipment to expose the face. The Sumo set also includes four other camera angles. To retake just a few fighters, use a comma-separated list such as `proof:8,10,16,21,48,51,54,113`.
- `sumostudy` records the Sumo against the Monk at Jade Gate. Each numbered frame corresponds to one combat tick, including hit stops. Check `routes.csv` in the resulting `SumoCombos-*` folder for contact times and completion. The two 3840 by 2160 stills use a closer camera. The 1920 by 1080 sequence is an offline recording and does not measure live frame rate.

From the repository root, run `work/unity/tests/CheckLive.ps1 --guide` and then `node work/unity/LikenessGallery.cjs <earlier-proof> <current-proof> <new-file.html> [retake-folder ...]`. Supply complete sets for both builds. For each retaken fighter the last matching folder replaces all current views together. Open the resulting file in a browser to compare faces, guards and move lists. For a separate performance test of the built player use `work/unity/tests/MeasurePlayer.ps1`.
