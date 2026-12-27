# Windows combat preview

Use **Gladiators > Build quality preview** in the main Unity project. Run `Builds/QualityPreview/Gladiators.exe` with its data folder beside it. The ordinary Windows launch lets Unity choose the graphics API. The GTX 1080 Ti test system chose Direct3D 12. Forcing Direct3D 11 made the Viking pairing substantially slower during development.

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
