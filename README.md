# Gladiators: Bloodlines of War

Use **Play-Gladiators.cmd** in this folder to open the current local Windows quality preview. It checks the edition, player files and all 114 fighter files before launch. Run `Play-Gladiators.cmd --check` to check the installation without opening a window or `Play-Gladiators.cmd --guide` to read the companion guide offline. Press **Space** at selection for help, **Y** for an opponent selected by trial results, **N** for similar equipment or **T** for practice.

In Arcade, hold **Guard** first and then tap **Dash** to slip a normal upper or mid strike. Add **Forward** toward the opponent with Dash to break a throw or lock instead. Each attempt costs 20 guard. Time the read just before contact and answer with an attack. Hold **Back** and tap Dash while guarding to pull the lead leg clear of a sweep or low strike. Attacks are classified by target height, including high kicks.

On a gamepad, hold the stick down, hold **Combo** and tap **Jump**. Keep the stick centered horizontally for a slip, angle away for a low strike or toward the opponent for a throw. Release the stick to neutral after focus returns. If the last detected controller disconnects during active gamepad play, the game pauses. Reconnect and press Pause, or resume with **P** on the keyboard.

During an Arcade or Simulation fight, **Shift + F10** requests a 3840 × 2160 scene with 2× multisampling and a 3072-pixel shadow map. **F10** during a fight requests the same scene size with 4× multisampling and a 4096-pixel shadow map. Press **I** to check frame delivery. Use `Play-Gladiators.cmd --dx12` for the Direct3D 12 test configuration. **Ctrl + arrows** moves the label magnifier in a menu, guide or pause panel.

The [Unity project](Unity/README.md) has 112 main fighters and two bonus fighters. Generate the low-memory texture pack with `node work/unity/BuildReserveMaps.cjs` before building. Use **Gladiators > Build Q27c preview** in Unity, then launch **Play-Gladiators.cmd**. The launcher chooses Q27c first, then Q27b, Q27, Q26, Q25, Q24, Q23, Q22b, Q22, Q21c, Q20d, Q20c, Q20b, Q20, Q19b, Q19, Q18, Q17b and earlier builds in descending order. Use `--q27b`, `--q27`, `--q26`, `--q25`, `--q24`, `--q23`, `--q22b`, `--q22`, `--q21`, `--q20`, `--q18` or `--q13` to compare a previous preview. Q27c prefers Direct3D 12. Use `--dx11` to force the compatibility backend. Windows, CombatPreview and RosterPreview are older builds. See [performance tests and controls](Unity/CombatPerformance.md) for native display rendering and 4K/60 capture. On the selection screen press **F10** for all 15 Nations fighters, **P** for the fighter guide or **W** to simulate a pairing and watch a replay. **F5** runs one cinematic duel. **K** runs a cinematic series until one fighter wins twice. **B** cycles the starting range for both modes. Use **Shift+F5** for the Martial Arts group.

On Windows, **F5** starts a cinematic duel and **K** starts a first-to-two series. At the result, **F7** watches the fight again with its recorded contacts. **F8** runs a new simulation from the same seed. **T** opens practice. Press **P** then **Period** to inspect a move one tick at a time.

In the Unity game, **L** on the roster or **F1** during play opens the [move guide](Unity/README.md#combat-controls). **A / S** are upper-body attacks, **D / F** lower-body actions, **E** a distance attack or entry and **Q** the charged special. Each fighter has 56 single techniques. Four buttons and three modifiers make 16 available immediately. In practice press **F1**, then **Tab** to browse all 48 three-hit combinations. **Page Up / Page Down** change pages and **Enter** queues the selected chain against the dummy.

| During a Windows fight | Action |
| --- | --- |
| A, S, D, F | Use an attack alone, or hold forward, back or Down to change the four choices. |
| A, S or D followed by two attack buttons | Try any of 48 strings. Both opening strikes must land to earn the third. Keep directions and Shift released. |
| Down during the first half of an ordinary melee startup | Feint into guard. Costs 16 guard points, with 30 ticks between feints. |
| Press Down on impact or up to two ticks before it and hold through contact | Deflect a regular strike with at least 12 guard and no cooldown. Projectiles, throws and specials bypass this new timing window. |
| Back + Up | Retreat. Press A, S, D or F during the second half of a dash to exit into a strike. |
| Shift + three-key code | Perform a single move directly. Two directional taps still take priority over one held direction. |

For source verification, run `work/unity/tests/CheckCombatFlow.ps1 -Cadence`, then `CheckCommands.ps1`. For the staged build use `-Variant QualityPreviewQ27c` with VerifyPlayer, VerifySession, MeasureRoster and MeasurePlayer.

For the 20-fighter browser game, `node work/release10.cjs folder` builds **outputs/Gladiators-Folder/index.html**. Keep the **fighters** directory alongside it. This edition opens the roster first and loads detailed models and clothing when you enter a 3D view. A missing pack leaves the classic model playable. For a single file, run `node work/release10.cjs all` for Detailed or `node work/release10.cjs classic` for Classic.

The seven [art source packages](ArtPackages/README.md) are preserved separately from the active player assets.

## Browser edition v0.10

In browser practice, press **P** and then **Period** or tap **Step** while paused. Toggle blocking or half speed before resuming.

In this browser demo, **F or Q** activates the charged special during play. **Q** changes opponents on the roster. In the 114-fighter Windows game, **F** is a lower attack and **Q** activates the special. A deliberate pause keeps your queued combo. Leaving the tab pauses play and clears held controls and unsent strikes. Resume with **P** or the touch button. Graphics quality, sound and blood effects are remembered when the browser permits local storage.

The browser edition contains 20 fighters. On a phone, choose the two fighters with the lists below the stage. In landscape, hold a direction with one thumb and tap an attack with the other. Touch controls support practice, fighting, pause, rematch and the Armory. Some options still use the on-screen HUD. For the smaller offline package, run `node work/release10.cjs classic` and open `outputs/Gladiators-Classic.html`. Classic omits the optional detailed map packs.

**From a fresh clone**, run `node work/release10.cjs` at the repository root. Open [the generated HTML](#build-the-browser-game) locally in Chrome or Edge. The build needs Node.js and the files in this repository. It runs offline without installing npm packages.

## Unity

See the [Q27 Windows test results](Unity/Q27-Review.md) for the grappling tests, frame pacing and reproduction commands.

Open the [Unity project](Unity/README.md) subfolder in Unity Hub with 6000.5.7f1. Open `Assets/Scenes/Gladiators.unity` and enter Play Mode. The scene builds its camera and characters at runtime. The C# game includes CPU matches, practice, the Armory, 114 selectable fighters, 18 venues and Windows texture streaming. Choose **Gladiators > Build Windows x64** to make a native player. Keep the original models in `work/heroes9` alongside the Unity project for full-resolution maps.

The Unity assets are checked in. To regenerate them from the original models and current gameplay code, install the optional npm dependencies and run `npm run build` followed by `npm run bake:unity`. Use `node work/unity/BakeMotion.cjs --check` to compare baked poses with a fresh simulation. On Windows, `./work/unity/tests/Run.ps1` compares the browser engine with the C# port using Node.js and the .NET Framework C# compiler.

The source archive can be used without the separate two original-model archives for Unity and the browser build. For Windows texture regeneration and model edits, extract both model archives alongside it so their `work/heroes9` and `work/arena8` paths merge with the source tree.

## Play

Open the standalone game in a desktop browser with WebGL and hardware acceleration. A downloaded copy runs offline. The playable HTML includes its models, maps, arenas, effects and sounds. The Windows release contains a separate set of high-fidelity maps. Neither version needs the original GLB archives for play.

Press **V** on the selection screen to inspect the selected fighter. The Viking is selected on first load. Press **Z** for the armor and again for the face. Drag to rotate, press **N** to compare lighting, and press **U** to compare the detailed and classic models. Switching versions changes appearance only. The first time a detailed model is selected, its classic counterpart can appear briefly while the larger maps decode.

| Screen | Keys | Action |
|---|---|---|
| Roster | Arrows or click | Choose a fighter |
| Roster | Q or right-click | Choose an opponent |
| Roster | X | Compare armor, attributes and distance weapons |
| Roster | Enter or T | Start a CPU match or practice |
| Roster or practice | J | Change arena |
| Armory | V / Z / N / U | Return to roster, change zoom, change lighting, switch the selected model |
| Armory | A / S / D / E / F | Preview moves |
| Armory | K / R / C | Change pose, repeat a move, toggle capture blending |
| Fight | Left / Right / Up / Down | Move left, move right, dash, guard |
| Fight | Space | Jump |
| Fight | A / S / D | Close attacks with the main weapon on D |
| Fight | E | Distance attack |
| Fight | F or Q | Charged special |
| Fight | P / Esc | Pause or return to the roster |
| Practice | B / L / R | Toggle guard, toggle half speed or reset |
| General | O | Cycle Auto, Ultra and Performance |
| General | H / G / M | Cycle blood effects, switch 3D and illustrated fighters, toggle sound |

For a quick combat test, start practice with **T**, tap **E** to throw the secondary axe, close the gap and try **D S D** in rhythm. See [the fighter guide](Fighters.md) for all fighters and routes.

## Visual settings and playtesting

Start with **O** on Auto for normal play. Ultra targets 2560 × 1440 and is useful for inspecting the Armory. Performance uses 1280 × 720. **H** cycles through Gore, Blood and Clean. Gore is the default. In practice, **L** slows attacks to half speed. Use it to check the weapon edge, elbow and planted foot through the complete motion. Turn on guard with **B** to compare a block with a direct hit.

## Build the browser game

Use a current Node.js installation. Run these commands at the repository root.

```sh
node work/release10.cjs
node work/qa10.cjs --require-full --no-decode --no3d
node work/qa10.cjs --require-full --no-decode --heroes-only --quick
```

The first command creates `outputs/Gladiators-Bloodlines-of-War-v0.10.html`. This is a large single file that includes the game and its assets. Open the saved copy in a desktop browser. GitHub’s preview cannot run it. The last two commands test the assembled game with a simulated browser and exercise movement of all 20 models. They skip image decoding. Play on the target GPU to verify rendering and performance.

## Build the Windows release

Use Windows x64 with .NET Framework 4.8, a compatible Microsoft WebView2 .NET Framework SDK, Node.js with npm and Python 3.8 or later. From the repository root in PowerShell, set `$sdk` to the folder containing `Microsoft.Web.WebView2.Core.dll`. The build script also has a default Visual Studio 18 Community location.

```powershell
npm install
node work/ten/textures.cjs --pc
$env:PC10 = "1"
try { node work/release10.cjs } finally { Remove-Item Env:PC10 }
& .\work\ten\windows\build.ps1 -Sdk $sdk
python work/ten/package.py
```

The resulting `outputs/Gladiators-Bloodlines-of-War-v0.10-Windows-x64.zip` includes the launcher, optional installer, game page, 60 high-resolution textures and licenses. Extract the whole archive, then run `Gladiators - Bloodlines of War.exe`. See [Windows instructions](work/ten/windows/Windows.txt) for local browser fallback, runtime and removal details. The Windows executables are unsigned. Microsoft components are excluded.

## Editing the game

| Files | Purpose |
|---|---|
| `work/v10.html`, `work/v10*.js` and `work/v10material.glsl` | Title, menus, combat, effects, capture curves, rendering and shaders. Assembly order lives in `work/release10.cjs`. |
| `work/base9.html` and `work/art/` | The build reads 41 prepared image plates and Three.js from the base file. The 33 original PNGs are editable source artwork. Changing them requires updating the corresponding prepared plates. |
| `work/heroes9/` | Twenty rigged GLBs plus the converted mesh and skeleton JSON files used for play. The Samurai and Viking use named GLBs at IDs 1 and 3. Other filenames use the fighter’s zero-based ID. |
| `work/ten/maps/` and `work/matter9/` | Sixty optimized browser textures and the shared surface atlas. |
| `work/arena8/` | Original guardian lion GLB and the two baked geometry buffers. |
| `work/capture7/` and `work/move8/` | Source URLs and checksums for the motion data adapted in `work/v10capture.js`. |

For optional edits, run `npm install` once. Run `node work/heroes9/process.cjs 3` to regenerate the Viking’s rig and browser maps or `node work/ten/textures.cjs --pc 3` to replace its desktop textures. Omit the numeric IDs to regenerate all fighters. The texture converter accepts `--browser` for browser-only output. Run `node work/matter9/design.cjs` to recreate the surface atlas. These steps overwrite the corresponding generated inputs. Rebuild the relevant game version afterward.

## Local release checks

Build the detailed and Classic files with `node work/release10.cjs all` and `node work/release10.cjs classic`. Run `node work/qa10.cjs outputs/Gladiators-Bloodlines-of-War-v0.10.html` for the browser regression checks.

For an optional phone layout and input check, make `playwright-core` available on the Node module path and set `CHROME` to a local Chrome executable. Run `node work/CheckTouch.cjs` from the repository root. It exercises both offline editions with six emulated screens and two simultaneous touch points. Test physical phones separately.

On Windows, run `work/unity/tests/CheckRivalTable.ps1` after changes to Arcade logic. After building QualityPreview run `work/unity/tests/VerifyPlayer.ps1 -RequireFaces` to check the cast and reference fighters. Keep the current run's progress file and player log with its face and body images. The verification rejects incomplete, stale and truncated proof sets.

## Scope and credits

The 20 existing Meshy Smart Topology bodies retain their own UVs, color and surface detail. The Windows edition uses the source JPEG color, losslessly encoded 4K normals and original packed material channels. The single file uses smaller WebP encodings. Both run the same WebGL 2 scenes and combat engine. The runtime adds joint corrections, material detail, eyes and face accents, grip shapes, articulated weapons and secondary motion.

Fighter-specific authored movement, foot placement and inverse kinematics work alongside adapted motion capture. This is a game interpretation of historical styles. No new actor recordings were made for this release. Extreme poses may still stretch long garments or produce brief weapon or armor contact. The gore setting adds wound effects, moving droplets, clots, floor marks and weapon staining. It does not simulate anatomical dismemberment.

## Acknowledgments

The motion data was obtained from mocap.cs.cmu.edu. The database was created with funding from NSF EIA-0196217. The classic face materials adapt MakeHuman Community CC0 Skins 01 and 02 by MargaretToigo, Mindfront, rehmanpolanski, callharvey3d, OnlyTheGhosts and CutOff3D. Meshy generated the fighter source models and guardian lion. Environment plates were made for this project. The bundled Three.js runtime retains its original license notice.
