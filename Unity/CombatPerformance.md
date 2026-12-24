# Windows combat preview

Use **Gladiators > Build combat preview** in the main Unity project. Run `Builds/CombatPreview/Gladiators.exe` with its data folder beside it. The ordinary Windows launch lets Unity choose the graphics API. The GTX 1080 Ti test system chose Direct3D 12. Forcing Direct3D 11 made the Viking pairing substantially slower during development.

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

Run `./work/unity/tests/MeasurePlayer.ps1` in PowerShell. It tests two matchups in the installed preview. It saves logs, timing data and six rendered frames under `Unity/Logs/FrameTest-*`. The optional `-Require60` check fails if any sampled interval exceeds 16.67 ms. The optional `-Api D3D11` and `-Api D3D12` arguments allow controlled comparisons.

Each result uses 240 timed frames after loading full textures and warming up the camera. The input tape advances one combat tick per render. The standalone test forces the camera to render and resolve into a texture even when the window is hidden, then reads a proof image outside the timing interval. The test disables display synchronization. It measures rendered throughput without monitor presentation or interactive UI load. Full-screen play, longer fights, more complex sets and other software using the GPU can change the result. A 60 fps average can include frames that take longer than 16.67 ms.
