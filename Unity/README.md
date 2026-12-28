# Gladiators: Bloodlines of War for Unity
### Windows controls and verification

#### Quality preview controls

- **W** runs 64 matched Arcade trials over several frames. **Esc** cancels while the count is moving. Repeating the same ordered pair uses the last result for this session. The replay is chosen by duration.
- **F5** runs one cinematic duel and **K** starts a first-to-two series. **F7** replays a completed simulation or series from its result screen using recorded contact decisions. The recording stays in memory until you leave or restart. Camera framing can vary. **F8** restarts with the same starting seed. **R** draws a fresh one. Reusing a seed recreates the opening conditions. Timing and contact on rendered bodies can still change outcomes.
- **F9** toggles a steady wide view during a simulation. It removes impact shake and automatic camera cuts. **P** opens the pause panel with the seed, per-fighter hit counts and total guards for the current round.
- In practice, pause with **P** and tap **Period** or click **Step one tick**. The panel collapses so both fighters remain visible. **B** changes the guard and **Minus** switches between normal and half speed, even while paused. **P** resumes. **F1** opens techniques. **Tab** changes the guide section.
- Use **=** for larger text. In the menus, guides and pause panels, hover over small labels for a magnified reading. Volume mute, blood level, selected roster quality and the steady-view preference survive normal exits. Check **I** for the active display mode and one-second frame statistics in a fight.
- Run work/unity/tests/VerifySession.ps1 -Complete after building. This checks countdown input at 30, 60, 120 and 144 simulated updates per second, pauses, key order, trial slicing, cancellation, result reuse, and rendered contact sequences. Use a separate hardware session for input delay and visibility.


For four sequential ten-minute 4K runs, run `work/unity/tests/MeasurePlayer.ps1 -Variant QualityPreview -Api D3D12 -DurationSeconds 600` from the repository root in PowerShell. Use `-Pairs Viking` to isolate the first matchup. The player creates fresh fights after each finish. Each log records minute markers and restart counts. Check timings.csv and the captured frames in Unity/Logs/FrameTest-*. Omit the duration for the standard three-mode comparison. Add `-Require60` to reject any late frames.

With Node available, the test now samples host CPU use for one second immediately before it launches each player. The timing CSV retains the original frame data and adds the preflight load and timer duration. A busy flag means at least 80% CPU usage or a one-second timer delayed beyond 1.25 seconds. Keep flagged runs as stress evidence. Repeat on a quiet PC before attributing slowdowns to a game change. Without counters the timing run still works and records the sample as unavailable.


Run `Builds/QualityPreview/Gladiators.exe` from the Unity folder. Check the QualityPreview ID above the right portrait against `Builds/QualityPreview/build.txt`. The file includes the UTC build time. Older preview folders are separate builds.

- At selection, press Space to open or close the quick start. In a duel Space jumps.
- Insert edits five optional keys from W, X, Y, Z, N, T, V or the top-row digits in order for left, right, guard, dash and jump. Use Enter to save or Delete to clear only this set. Arrow keys, Space and numpad controls stay available. Keys assigned to attacks are excluded. Controller axes use the separate StickHorizontal and StickVertical entries.
- Press / to search for a fighter or region. On wider screens the matching names appear beside the grid. Page Up and Page Down change groups of eight. Tab switches the active side. Enter assigns a typed result, and Escape closes search.
- At selection, press Home and enter six distinct keys for the two upper attacks, two lower attacks, distance and special. Press Enter to save, Backspace to correct, Esc to cancel or Delete to reset. Choose from ASDFEQJKL, semicolon, UIYZNTVXW and digits 0–9. Backslash switches between standard and alternate or saved keys.
- At the selector, press Y for an opponent with a close result in 64 mirrored arcade trials. It shows your win count. W runs the trial with a replay. This is a game estimate, and cinematic outcomes can differ. N cycles similar equipment. Q cycles any opponent. If no equivalent kit exists, the header flags the closest alternative. Weapon and armor rules stay active. Tab changes sides. Selecting the other side’s current fighter swaps the two assignments.
- At fighter selection, press End to assign ten distinct controller buttons in order. Follow the on-screen prompts for six attacks, back, pause, combo and jump. Enter saves, Backspace removes one entry, Esc cancels and Delete restores defaults. The left stick retains its axes.
- In a fighter profile, press = to change type size. Scroll long text with the wheel, the up and down arrows or the on-screen controls.
- With a controller, use the stick for selection or movement. Button 0 starts a fight, 4 switches sides, and 6 returns. During combat, buttons 0–5 are the six attacks in order, 7 pauses, 8 is the command modifier, 9 jumps, stick up dashes and down guards. Button numbering follows Unity’s joystick mapping. Hardware layouts vary.
- In Armory, Z cycles views. The head view starts with equipment hidden. W restores it independently. In practice, F1 opens single moves and Tab switches to linked attacks. Backquote toggles the compact footer. Equals changes text size.
- From the repo root run `./work/unity/tests/VerifyPlayer.ps1 -ExpectedBuild <short-commit>`. Each verification folder in Unity/Logs contains progress.json and player.log. Run the player with `-courtStill -courtStudy -screen-fullscreen 0` to capture selector, guide, gear and practice screens at 1280 × 720 under Checks.

## Windows beta

Use **Gladiators > Build quality preview** and launch `Builds/QualityPreview/Gladiators.exe`. Report the build stamp and preset on the selector. Run `work/unity/tests/VerifyPlayer.ps1` from the repository for cast and reference passes. Use MeasurePlayer.ps1 with -Variant QualityPreview -Api D3D12 -Samples 360 to compare the twelve benchmark scenes.

| Entry | Rules |
|---|---|
| Enter | Arcade, first to two |
| T | Practice. B toggles guard. Minus slows time. |
| V | Armory and motion preview |
| W | 64 Arcade matches and a replay |
| F5 | One free-floor duel |
| K | Free-floor series, first to two |

B changes the opening range for F5 and K. N cycles opponents with a matching weapon family and distance attack type, where available. It keeps the normal damage and armor rules. Use Q for unrestricted opponent cycling. Tab changes the active side for arrows, groups, numbers, search and left click. Use Shift+F5 for the fifth group. Choosing the other side's fighter exchanges roles. Slash opens search. Search by region or enter a fighter’s name in any word order. Accents are optional. Arrows cycle results, Page Up and Page Down move eight results, and Escape cancels. Left click always picks for the active side. Right click picks for the other side. The labels above the grid change when you press Tab.

Equals enlarges small text where space permits. Backquote toggles the compact footer and pins the selected move in practice. Backslash changes the six live combat keys from A S D F E Q to J K L semicolon U I. Roster shortcuts keep their standard keys. With alternate keys use Minus for slow practice and pause before using J or I. Use the selected attack layout for Shift codes too. Each key must follow within 27 simulation ticks.

Open the `Unity` folder in Hub with **6000.5.7f1**, open **Assets/Scenes/Gladiators.unity**, then press **Play**. The scene creates the fighters, cameras, lights, venue and interface at runtime. Give the Game tab focus. Double-click the tab for a larger view.

For the full-resolution Windows textures, clone the complete repository and keep `work/heroes9` alongside `Unity`. The scene can still use the optimized textures when those source files are unavailable. No web server, browser, npm dependencies or account sign-in is required to run the built game.

## Combat controls

Each fighter has four basic attacks, 52 additional techniques and 48 three-hit chains. Hold forward, back or Down with one of the first four attack buttons to reach 12 more techniques directly. A single held direction gives way to a two-tap motion. Tap Down during the first half of a regular melee attack to feint. To parry a regular strike, press Down on impact or up to two ticks before and hold through the hit. Hold back and press dash to retreat. The guide groups 14 moves per page in two columns of seven. Cover describes protection included in a move. None means no automatic guard. Press **L** at the roster or **F1** in a fight for the selected fighter’s moves. Use **Page Up / Page Down** to switch pages. Use the arrow keys or click to highlight a row. Press **Enter** from the roster guide to preview the action in the Armory. In practice, Enter queues it against the dummy. Esc closes the guide.

| Control | Action |
| --- | --- |
| A / S | Quick and committed upper-body attacks, including weapon and shield actions |
| D / F | Two lower-body actions, such as a check, kick, trip or knee |
| Hold Shift and tap three letters from A, S, D, F | Use the SHIFT column in the move list to perform one of 56 techniques. The same codes work facing either way. |
| Down / Up / Space | Guard, dash or jump |
| E | Distance attack or unarmed entry |
| Q | Special when the meter is full |
| T on the roster | Practice. B toggles dummy guard and L changes speed. |

For a direct technique, hold either Shift key and press each letter separately. Allow at most 27 ticks (0.45 seconds at normal speed) between presses. For example, Shift with A, S, D selects the Viking’s planted knee, the Samurai’s step kick or the Sumo wrestler’s inside foot stop. The first two letters do not launch an attack. Distance, disarm and recovery restrictions still apply. Release Shift to use the original commands or the three-hit routes shown in the move list.

**In** means toward the opponent. **Out** means away. For example, from the left, tap Down then Right then S. From the right, use Down then Left then S. Allow at most 15 simulation ticks between direction changes and 14 from the last direction to the attack. Tap twice by releasing between taps. Two attack keys within 18 ticks produce a follow-up. On confirmed contact, a later input also works while the strike is active. With directions and Shift released, start a chain with A, S or D and choose the next two attacks from A, S, D or F. Press Tab in the guide to review the 16 pages of three combinations each. The first action starts immediately. At normal speed, 60 ticks equal one second. A move can miss, be interrupted or encounter a guard. Listed power is a starting value before contact and armor adjustments.

The moves combine a fighter’s equipment, footwork and stance with shared captured tracks, timed limb targets and procedural corrections. The historical names, timings and outcomes are game interpretations. For a separate Windows build choose **Gladiators > Build combat preview**. This writes **Builds/CombatPreview/Gladiators.exe**.

For Q16, use **Gladiators > Build Q16 preview**. The Windows player is **Builds/QualityPreviewQ16/Gladiators.exe**. Start Q16 with **Play-Gladiators-Q16.cmd**. The regular launcher prefers Q13c when available pending performance investigation. Use `--q16 --check`, `--q15 --check`, `--q14 --check` or `--q13 --check` on the regular launcher to validate a specific version. To generate the offline guide from the same move data, run `work/unity/tests/CheckLive.ps1 --guide` followed by `node work/unity/MoveGuide.cjs` from the repository root. Supply a new output filename as the final argument for repeat builds.

## Simulation

Select both fighters, then choose a mode.

| Key | Mode | Result |
| --- | --- | --- |
| Enter | Arcade | Play the selected fighter. The first fighter to win two rounds takes the match. |
| W | Match trials | Run 32 paired seeds in both orientations under Arcade rules. Watch the upper median by duration in the selected orientation. The selection ignores who won. |
| F5 | Simulate | Watch one untimed cinematic duel with full equipment. |
| K | Series | Watch the first fighter to earn two round wins. A stoppage ends each earlier round. Both fighters return with fresh equipment, health and guard. Draws award no points. Only the deciding round keeps the lethal result. |
| B | Film range | Before F5 or K, cycle Open, Mid and Close. The starting separations are 510, 264 and 146 game units. Weapons, damage and reach stay the same. |

When testing melee against a distance fighter, start with **Close** and compare against **Open**. Each new film uses a fresh seed. Trials and films use different rules and neither gives a historical win probability.

P pauses, R starts a fresh simulation and Esc returns to selection. During Arcade or Simulation, F10 requests 3840 × 2160 with 4× multisampling and a 4096-pixel shadow map. Shift+F10 requests the same resolution with 2× multisampling and a 3072-pixel shadow map. Both retain full character maps. At selection, F10 still opens the Nations group. Actual output depends on the display and hardware. O cycles the normal quality presets.

F5 starts a perspective sequence. Auto 60 starts Simulation at window resolution with UHD materials and 4x MSAA. After two slow seconds it reduces shadows, lights, contact shading and multisampling, retaining full body maps. It restores the higher tier after sustained recovery. Explicit UHD and the timed verification runs have fixed quality. F12 switches between that setting and an internal 3840 × 2160 image. Select 4K UHD before starting the fight to use that target from the opening shot. The camera moves through establishing shots, shoulder views, high angles and tighter coverage before following the outcome. A dedicated decision loop evaluates reach, openings, fatigue, injuries, guard and armor, using shared attack data and animation tracks. The fighters can counter, link attacks and disengage. The profiles are estimates and the fight is fictional.

F5 and K use independent positions on a circular floor. Circling changes measured range, turning and the space left for a retreat. The visible poses and equipment determine whether a possible hit connects. The fighter's training, reach, agility, preferred guard, and the other fighter's movement influence which technique is attempted. A fighter can continue a successful attack while an opening lasts. Each follow-up is chosen at the next opportunity, with no preset arcade chain or damage bonus. W retains the Arcade rules for comparison.

Simulation selects from the same command set as Arcade. Guard, parry, shield, check, retreat, slip and clinch responses depend on the fighter and opening. A lost weapon stays on the floor, the disarmed fighter switches to empty-hand attacks, and a shield stays in use. A decisive hold requires prior control at close range. Penetrating hits can end a bout in one exchange or reduce mobility, attack strength and stamina. **H** controls visible injury detail. The persistent injuries, blood loss and single-hit lethality are limited to Simulation. They are gameplay estimates.

### Art used in the player

The selector contains 114 portraits. Runtime assets under Assets/Resources/Studio include skin detail, hair maps, cloth maps, fitted Viking footwear, hand measurements, a daylight environment and a Roman vault module. The unrigged hand supplied cross sections for the existing articulated grips. Red Amphitheatre and The Colosseum use the 3D gallery and daylight map during simulation. All 18 simulation venues have physical scenery around the combat space, a textured ground that receives cast shadows, and a projected distant horizon. Arcade retains its fixed camera and original sets.

### Cinematic choreography and sources

The F5 simulation uses weapon reach, counter opportunities, stance, fatigue and injury to choose attacks, enter or break range and make feints. The camera changes its coverage in response to the exchange. Each fighter has a position and facing on a bounded circular floor. Cinematic grappling uses paired tracks and procedural adjustments. The simulation does not model every wrestling hold.

Each fighter has a stance and timing profile plus three melee tracks and a defensive track. The 456 excerpts come from 56 recordings. Excerpts can overlap and the 20 underlying skeletons are shared. The movement is adapted to the existing grip and foot constraints. These are interpretations, not documentary performances by specialists in all 114 fighting traditions.

- [Arcade strike studies](../work/unity/StrikeStudies.csv) records source URLs, SHA-256 hashes, limb selection and 120 Hz frame windows for 52 movement windows from 27 trials by eight subjects. Data from the [CMU Graphics Lab Motion Capture Database](https://mocap.cs.cmu.edu/), supported by NSF EIA-0196217, via [Bruce Hahne's BVH conversion](https://github.com/una-dinosauria/cmu-mocap). Keep the original BVH files outside the repo. Run **node work/unity/BakeStrikeStudies.cjs path/to/flat/bvh --check** at the repository root to verify source identity and reproduce the 120,120-byte resource. Omit **--check** to regenerate from the same inputs. The game adapts short, shared motions to Arcade attacks and guard positions. Some trials also supply earlier animation layers. The segments do not constitute dedicated paired or per-style performances.
- [Paired pull and balance windows](../work/unity/PairedPulls.csv) lists both performers, frame boundaries and source hashes for twelve synchronized motion segments from the [CMU Graphics Lab Motion Capture Database](https://mocap.cs.cmu.edu/), supported by NSF #0196217. The new pivot, stumble and rising movements contribute weight transfer. They remain adaptations of general partner motion. Place the sixteen matching BVH files from the conversion listed below in a single directory. Run **node work/unity/BakePairedPull.cjs path/to/directory --check** to verify the captures.
- [Paired responses](../work/unity/PairedResponses.csv) identifies the two additional CMU recordings of subjects 22 and 23. Take 12 provides the weight shift of a stumble and catch. Take 17 provides resistance and separation during an arm contest. Four short windows drive the root, torso and elbow on both sides of a confirmed close contact. The existing rigs govern hand placement, weapons and throws. These are adapted interactions, not complete duel performances. Place 22_12.bvh, 23_12.bvh, 22_17.bvh and 23_17.bvh from the same CMU conversion in one directory. Use **node work/unity/BakePairedResponses.cjs path/to/directory --check** to verify the sample keys and source hashes. Omit --check to regenerate.
- [Motion index](../work/unity/CinemaTakes.csv) identifies each assignment, center frame at 120 Hz and active hand (R/L) or foot (F/G). Source material comes from the [CMU Graphics Lab](https://mocap.cs.cmu.edu/) via [Bruce Hahne's BVH conversion](https://github.com/una-dinosauria/cmu-mocap). From the repo root, use **node work/unity/BakeCinemaTakes.cjs path/to/data --check** to verify the derived channels. Omit --check to regenerate. The source recordings are not included.
- The six [Poly Haven](https://polyhaven.com/license) CC0 surfaces are [park sand](https://polyhaven.com/a/park_sand), [forest ground](https://polyhaven.com/a/forest_ground_04), [snow](https://polyhaven.com/a/snow_02), [cobblestone](https://polyhaven.com/a/grassy_cobblestone), [stone](https://polyhaven.com/a/stone_floor) and [planks](https://polyhaven.com/a/weathered_planks). Run **node work/unity/BakeDuelGround.cjs folder** with the 2K JPG diff, nor_gl and arm files together. The player loads a pair of packed maps for the current venue.
- Run **work/unity/tests/CheckLive.ps1** to exercise each distinct fighter pairing in the live decision model, including seeded replays. This headless check does not render the meshes. The dressed contact solver can change outcomes.

The baked resources are committed. To regenerate them, restore the ArtSource files with ArtSource/restore.py and run node work/unity/BakeStudio.cjs from the repository root with sharp and three installed. Use Gladiators > Build expanded roster for the Windows player.

## Fighter selection and capture

In Unity, **Gladiators > Photograph the roster** uses a studio camera to export each posed fighter without a weapon obscuring the face. Run `node work/unity/CourtAtlas.cjs` at the project root after capture to validate and pack all 114 files by publication ID. The generated portrait atlas and vector artwork are included under Resources.

The Windows `-courtStill` check needs a windowed player. It captures the final interface at the window size, with the underlying scene rendered at 3840 × 2160. The `-wardrobeStudy` run writes separate guard, strike and recovery measurements to `Checks/Wardrobe`. Use `-testRoster -uhdStills` for the complete pass. The diagnostic guard camera shows full bodies. The selection camera uses individual portrait heights.

## Expanded Windows roster

Select **Gladiators > Build expanded roster** to write **Builds/RosterPreview/Gladiators.exe**. The roster includes the 112 main entries and keeps the Nubian Spearman and Onna-bugeisha in Bonus. The English Billman occupies the former longbow slot. Internal publication numbers keep the roster order stable. The selection screen displays all 114 portraits in six rows. Hover to see a full name and region. Gold marks the player, blue marks the opponent. Choosing the other side’s current fighter exchanges the two.

Open **FieldGuide.html** alongside **Gladiators.exe** to review the roster offline. Choose **Nations** to filter the list to these 15 fighters. Select **Read full profile** for continuous reading or browse one chapter at a time. **Larger text** keeps the selected reading size when switching chapters. Enter name words in any order and press Enter to open the first result. Escape clears both filters in the search field. Select a fighter and choose **View poses** to see guard and attack images captured in the Windows game. The original 20 entries have **View fighter** for the standing view. Select **Match trials** to compare the results of repeated simulations. **Arenas** shows the 18 venues from the Windows run. Each uses a side-view backdrop with lights, ground treatment and atmospheric effects.

| On the selection screen | Action |
| --- | --- |
| / or Find | Highlight a name or region across the grid. Enter selects the first match for the active side. Tab switches sides. Esc clears the search. |
| Arrows | Move through the portrait grid |
| Tab | Switch the arrows and search between the player and the opponent |
| F1 through F10 (Shift+F5 for Martial Arts), or Page Up and Page Down | Jump to the first fighter of a group |
| L or X | Show moves or compare attributes |
| F12 | Toggle the 3840 × 2160 render target |
| Left click or right click | Choose for the active side or the other side. Tab switches them. |
| P | Read the selected fighter's profile |
| V | Open the Armory and preview individual attacks |
| J or comma | Next or previous arena. You can also click the arrows on the arena name. |
| T | Practice |
| W | Run 64 Arcade matches and watch a median-duration replay |
| B | Cycle the initial cinematic range |
| F5 | Simulate one duel |
| K | Simulate a first-to-two series |
| Enter | Fight the selected opponent |

In a profile use the bracket keys to switch fighters and the arrow keys to read chapters. O opens the main reference on supported history pages. B opens a second reference when available. In the Armory W toggles weapons. In combat P pauses.

**F10** jumps to the first Nations portrait. The Apache, Comanche and Lakota entries keep their original publication IDs. Cheyenne, Kiowa, Shawnee, Mohawk, Cherokee, Chickasaw, Seminole, Blackfeet, Crow, Pawnee, Osage and Nez Perce join them. All 15 are fictional individuals fighting on foot. The profiles distinguish the historical setting from each game loadout and explain the limits of modeling mounted or group tactics in a duel. Open either reading with **O** or **B** on the history pages. In the offline guide, choose **Nations** or search for a name such as Nimiipuu or Apsáalooke.

The original 20 fighters have 24 chapters each. The 15 Nations profiles have 18 each. The remaining 79 have ten chapters each, including an interpretation of judgment and experience. These shorter profiles cover less historical detail. The 1,540 chapters include game mechanics. Historical accounts and further reading are separate from the game's timing, stamina and strategy assumptions. Each matchup runs 32 seeds with the sides reversed once for each seed. Results describe the game rules. The replay runs inside the engine.

### Asset and gameplay checks

Run the following from the repository root. The PowerShell tests use the .NET SDK supplied with this Unity installation.

- After replacing a baked expansion mesh, run **node work/unity/BakeFieldLight.cjs** to regenerate the matching per-vertex exposure, fold and curvature data in **Assets/Resources/FieldLight**.
- **node work/unity/tests/CheckExpansionModels.cjs** checks the independent meshes, joint sequences, weights, textures, ground level and roster bindings.
- **./work/unity/tests/CheckCombatBook.ps1** checks repertoire, equipment and disarmed alternatives. **./work/unity/tests/CheckCommands.ps1** replays every combination from both sides at two distances.
- **./work/unity/tests/CheckExpansion.ps1** tests 114 profiles and preserves the old choreography benchmark of 570 original attack inputs and 6,441 rehearsal pairings. Set **FIELD_TRIALS=1** in the environment to regenerate the 64-match results and verify the selected replay outcomes.
- **node work/unity/FieldGuide.cjs** exports the offline HTML guide from those two test outputs. Supply a destination filename to override the default in outputs. To include current in-game portraits for all fighters, run the Windows executable with **-testRoster** first, then run **node work/unity/FieldGuide.cjs Unity/Builds/RosterPreview/FieldGuide.html Unity/Builds/RosterPreview/Checks**.
- **node work/unity/tests/CheckProfileCoverage.cjs** uses the full roster run and profile export to write **ProfileCoverage.csv**. The review columns distinguish editorial follow-up from keyword checks. A matching term cannot establish historical accuracy.
- **Gladiators > Check anatomy** renders a targeted sample of guard poses. Use the full Windows **-testRoster** for the complete set of guards, arena captures and motion checks. The tests can detect a reflected rig and extreme joint values. Examine the frames for finger contact, clothing intersections and awkward transitions.
- **node work/unity/tests/NationsContactSheet.cjs Unity/Builds/RosterPreview** assembles the 15 Windows guard captures and equipment labels into **Nations.jpg** after the full player test.
- Supply the verified cast folder after the menu capture folder to add face and full stance views. For example, run `node work/unity/FieldGuide.cjs Unity/Builds/QualityPreview/FieldGuide.html Unity/Builds/QualityPreview/Checks Unity/Logs/QualityPreviewCast-YYYYMMDD-HHMMSSfff` with your current run folder.
- For a practice edition, run `./work/unity/tests/CheckLive.ps1 --guide` and append `Unity/Logs/MoveGuide.json` to that export command. The practice section accepts your current six attack keys and shows single moves and three-hit chains separately. Validate it with `node work/unity/tests/CheckFieldGuide.cjs Unity/Builds/QualityPreview/FieldGuide.html --practice`.
- Run `node work/unity/tests/CheckLauncher.cjs --installed` on Windows to test the launcher against damaged fixtures and the real installation. Use `node work/CheckFolder.cjs` and `node work/CheckTouch.cjs --folder` with the local Chromium path in CHROME and playwright-core available to check the three browser editions.
- **node work/unity/tests/CheckFieldGuide.cjs** checks the Windows field guide data, chapter navigation, portrait uniqueness, stills, filtering and matchup controls using a minimal DOM.
- **Gladiators > Test replacement models** renders the independent additions in the editor. The game still checks the complete profile and matchup tables.
- **Gladiators > Test expanded roster** runs the Unity rendering checks. Review **Logs/Expansion** for contact, motion and garment issues before shipping.

The asset ledger in **work/unity/FieldModels.json** links the source GLBs and Meshy task IDs to each Unity resource. All 94 additions have separate meshes, skeleton data and material maps in **Assets/StreamingAssets/Expansion**. Keep the entire Gladiators_Data folder beside the executable. The game opens the files individually when the characters are selected. The replacement bodies still use donor animation data, with additional hand placement, footwork, strikes and cloth movement computed at runtime. The Snow Leopard fighter wears a padded training kit. The outfits are artistic reconstructions. The mesh test checks the bind pose. The roster test also checks 24 samples per action on each replacement for invalid geometry or joint transforms. These checks cannot establish visual accuracy. Inspect the rendered frames in motion as well.

## Hands, feet and the Spartan profile

Select **Spartan** as player one. Press **P** or click **Spartan profile** on the selection screen or in the Armory. Use the index, the arrow keys, or Page Up and Page Down to read. Escape or P closes the profile. During a match P still pauses the game. The first 18 chapters and the final arena chapter share their text with `Spartan-Profile.html`. That edition embeds Unity captures and includes the source links. Rebuild it with `node work/unity/SpartanProfile.cjs` from the repository root after filming the Spartan.

The rendered hand now rolls around a held grip while its binding turns with the sleeve. A free hand can bend in two axes. The SEAL has a separate rifle pose, and the Spartan has articulated fingers. The two-handed poses move both grips as a unit. The stance table in `PerformanceRig.cs` sets loaded foot headings by fighter. `Footwear.cs` fits the toe box and heel under load. These changes apply to the 3D performance rig. Earlier artwork and legacy models use their original poses.

**Gladiators > Check Hands And Feet** captures the guard, both hands and both feet for all 20 equipped fighters in `Logs/Contacts`. It adds a view with props hidden for the five shield bearers. Before changing the rig, keep the earlier run under `Logs/ContactsBefore`. Run `node work/unity/ContactReview.cjs` from the repository root for `Fighter-Review.html`. This comparison samples 30 ticks of guard after a 30-tick warmup. The angle in the project is an alignment estimate computed from the forearm and rendered hand. It cannot measure discomfort or guarantee clearance through a full fight. The player verification separately measures movement across attacks and locomotion.

## Spartan character study

In the current Windows build, choose the Spartan with equipment visible. The Unity version replaces the upper arms, elbow and forearm sections, exposed thighs and knees, leather shoulder caps and greaves. The new anatomy follows the resolved shoulder, elbow, palm, hip, knee and ankle. The original rig still supplies the pose. The head, helmet, some transition surfaces and sandals retain earlier geometry. Original and gear-hidden modes are useful for diagnosis and deliberately show the original surface.

**Gladiators > Check Spartan** renders ten stills to Unity/Logs/Spartan. **Gladiators > Film Spartan** also records a ten-second, 600-frame silent video with the same cameras and inputs. The first five seconds show the guard. The remaining frames show a duel. The capture uses fixed simulation steps and does not measure real-time frame rate. Preserve a previous complete capture with its Windows Verify.log in Unity/Logs/BeforeRosterHands before recording an update. Run `node work/unity/SpartanReview.cjs` from the repository root to package the comparison and the updated movie. The HTML runs offline and includes both takes. The earlier all-roster reviews do not contain this study.

The verification log reports SPARTAN_RIG for the rendered elbow, change in elbow displacement, cape offset from its resting pattern and hand displacement in millimetres. It samples both arms through 300 ticks after 60 warm-up ticks. READY still measures the driver. GRIP delta is the root mean square of second differences of the attack wrist positions in millimetres per frame squared at 60 Hz. GRIP peak measures the largest single-frame wrist displacement. The tests detect jumps, invalid geometry, timing and contact errors. They do not guarantee clearance between every pair of triangles.

**Gladiators > Check two-handed weapons** runs a fast check of the common weapon pivot for the Samurai, Crusader, Māori Warrior, Highlander and Onna-bugeisha. The test skips per-frame skinning. Use the full packaged Windows test for final comparisons. Once that test completes, rerun the review packager to include measurements from both Windows logs. The optional roster gallery uses the Kit images from Logs/HD.

For the new bakes, run these commands from the repository root with the source files described in Performance-Sources.md. Omit the final flag to regenerate the files. The game loads the baked resources directly.

```text
node work/unity/BakeSpartan.cjs Unity/Logs/Body18 --check
node work/unity/BakeSpartanGuard.cjs Unity/Logs/Prime0.glb --check
node work/unity/PackTailor.cjs --detail --check
```

The HD roster exporter also writes work/wardrobe10. Keep the browser's previous Spartan export until its renderer supports the Unity replacement geometry. Using the new triangle cuts without the new skin sections would create holes.

## Fitted wardrobe and guards

The 20 entries in `Assets/Resources/Patterns.json` index the fighters in roster order. They define cuts, panel counts, dyes and guard timing. `FieldDress.cs` fits the panels to the live body with six weighted anchors per sample. The original scan supplies the animation and the panel anchors. The dressed meshes omit triangles underneath closed linings and belts, keeping the exposed clothing, shoulder joints and seam margins. Hiding the gear restores the uncut surface for inspection. `ArmDress.cs` fits the separate cuffs to measured forearm sections. The SEAL uses his existing close-fitting sleeve for the rifle action to preserve the handguard clearance. `GuardPerformance.cs` drives individual guard gestures, elbow direction and grip tracking. `Mantle.cs` simulates five capes with pinned shoulders, warp, weft and diagonal constraints. Its contact solver projects cloth away from the back, thighs, shins and ground. The HD renderer also omits covered faces below the new footwear, under the cuffs and behind the continuous upper sections of the skirt. It keeps the source vertices as controls for skinning and for undressed inspection.

The pre-fight solver filters the entire repeating pose, including sleeve sections, around the loop seam. The original tracks remain available for reference checks. `READY` in the verification log reports the largest elbow displacement between consecutive 60 Hz samples before and after filtering, followed by the elbow, change in displacement and hand readings with guard gestures active. These tests cover both sides of the body and both idle distances. The selection screen recording uses the standby actor, including the second fighter’s phase offset.

`StrikePerformance.cs` defines individual body movements for checks, secondary attacks, weapon attacks and releases. Each attack starts from the constraint-only tracks. The old shared attack capture is bypassed during play. Independent recordings supply the body and step motion, with weapon studies and individually authored trajectories controlling releases. Finishers and specials can still draw on their own fighter’s normal moves. After editing the arm cuts or attack keys, rebuild the browser release so the browser uses the same numbers.

The Windows game uses six Poly Haven CC0 texture sets. [Rough Linen](https://polyhaven.com/a/rough_linen), [Poly Wool Herringbone](https://polyhaven.com/a/poly_wool_herringbone), [Cotton Jersey](https://polyhaven.com/a/cotton_jersey) and [Quatrefoil Jacquard Fabric](https://polyhaven.com/a/quatrefoil_jacquard_fabric) are by colormass and Rico Cilliers. [Brown Leather](https://polyhaven.com/a/brown_leather) is by Rob Tuytel. [Rusty Metal 04](https://polyhaven.com/a/rusty_metal_04) by Amal Kumar supplies relief and surface wear. The palette is authored separately. See the [asset license](https://polyhaven.com/license).

Build the texture array with `node work/unity/PackTailor.cjs` from the repo root. Use `--check` to verify the packed bytes. **Gladiators > Compare stage matchups** exports the fitted patterns to `work/wardrobe10` for the browser game before recording. Run `node work/release10.cjs` after changing the patterns and re-exporting. The browser uses smaller maps and a lighter garment solver. The guard film contains five seconds per pair at 30 fps. The attack and footwork films run at 60 fps. After an attack-only change, use **Gladiators > Retake strikes** in the same review session. This retains the last completed guard and footwork recordings. The review supports close-ups, slow motion and individual frame stepping.

To compare two Windows verification runs, save the first player log before rerunning verification, then run `node work/unity/CompareMovement.cjs first.log second.log`. The wrist column uses the RMS change in the two hand sockets’ frame-to-frame displacements in millimeters. The peak is the largest single displacement. Both are sampled at 60 Hz during seven scripted actions per fighter before the final SEAL weapon-specific adjustments. Use the figures alongside the footage. Fast intentional cuts can also give high readings. The script reports wrist changes only when both logs contain wrist measurements and checks the source motion for consistency. For tests of deliberately retimed sequences add `--retimed`. This compares both the timing and the grip solver together.

## HD roster review

In Play mode, choose **Gladiators > Review standing and walking** from the Unity Editor. The review loads each fighter on a separate stage, samples a ready pose and 16 points in one walk cycle, and saves joint readings and selected reference frames under `Logs/Posture-*`. The selector stays available, though loading the 4K maps can briefly slow the editor.

Use **Number** to match a fighter to `WarriorPosture`. **Slot** follows roster loading order. **Flexion** is the knee angle in degrees from straight. **Forward** is the horizontal component, in metres, of the knee offset from the hip-to-ankle line. A negative value flags a possible reverse bend. Inspect the rendered frame as well, particularly around loose clothing. **Valid** checks the expanded rigs for missing surfaces, hand alignment and out-of-range geometry. It does not check weapon contact.

The profiles control stance width, stagger, knee bend, torso turn, lean, guard and walking rhythm. They are authored animation targets layered on shared performances. The original and expansion rigs use different skinning paths. Keep cases in `FieldMaterials.FitPortrait` keyed to publication numbers when fitting new face or garment details.

Press **F12** on the roster or during Arcade to switch between 4K UHD and Auto. In Simulation the same key switches between 4K UHD and Native. **O** cycles Auto, Ultra, 4K UHD and Performance. **I** shows the render size and measured frame rate. **F11** switches to fullscreen. Use **V** for the Armory and **Z** to cycle the camera.

4K UHD renders the 3D scene into a 3840 × 2160 target with up to four MSAA samples per pixel and a 4096 shadow map. The desktop or Game tab determines how many pixels you see. A smaller window gets a downsampled scene and the interface stays at display resolution. The renderer uses the existing artist maps. It computes fine weave, skin grain, metal polish and contact shading at render time. The arena plates still have less than 4K source resolution. If the GPU cannot allocate the render target, the game selects Ultra.

Each fighter has an individual face profile scaled around the eyes. Brow, cheek, nose, jaw and chin adjustments follow the head through animation. The Jaguar mask keeps its original silhouette. Visible hair and fur use groups of spring-driven strands. Cloth follows a grid with different weights per outfit, plus collision constraints near the legs.

Nineteen fighters wear replacement boots, split-toe shoes or sandals. The Zulu fighter retains bare feet. The 3D fighters fit a separate heel, forefoot and arch to each foot. Boot fronts flex during low steps. Foot contact drives weight shifts and touchdown compression, while the trunk and arms use damped motion. Clip transitions carry the outgoing rotation of the bones, hands and weapon sockets, then decay to the incoming performance. Combat still runs at 60 simulation ticks per second. The solver follows the toe direction as the knee bends and fades small ground corrections out below the calf. Woven cloth, cuffs, metal wear, boot welts and sandal edges use the model's rest coordinates so they stay on the outfit during attacks. The illustrated poses are unchanged.

After a change to `work/v10lasts.js` or the bind meshes, run `node work/unity/BakeFootwear.cjs` at the repository root. Use `--check` to verify the generated data against `Lasts.bytes`. Refresh the assets in Unity before building.

Use **Gladiators > Review HD roster** in the Unity editor to capture all fighters under `Logs/HD` and measure garment motion, projected foot width and floor penetration in six animation tracks. For comparison, save a prior run's Kit, Profile and Carbine JPEGs in `Unity/Logs/BeforeHD` before capturing again. From the repository root run `node work/unity/ReviewKit.cjs --hd Unity/Logs/BeforeHD` after the review completes. Open `Unity/Warrior-HD-Review.html` for the full figure, reverse angle, profile and lower-body comparisons. The standalone review uses embedded Unity renders. To include the match footage, also run **Gladiators > Compare stage matchups** after the HD review and append `--arena` to the review command. The playback button jumps to the selected fighter's matchup. Use **Loop matchup** and the playback speed selector to examine weight shifts and recovery. The editor writes a timestamped `StageStudy-YYYYMMDD-HHMMSS.mp4` to Logs. To switch between recordings at the same point in a matchup, save the prior video as `StageStudy.mp4` in the comparison folder with its stills.

### Fighter movement and cloth

`Assets/Resources/MovementStyles.json` supplies one profile per roster ID to Unity and the browser release. The profile changes stance, weight transfer, foot clearance, shoulder rotation, airborne leg positions and recovery. The attack clock and damage rules remain in the combat simulation. Movement is an interpretation of the [equipment references](Weapon-References.md) using [shared performance sources](Performance-Sources.md). The Unity garment solver uses separate front and rear grids with pinned waist rows. The browser uses lighter spring and edge constraints.

The HD check also steps each fighter through a moving start, jump and landing and checks the pose and garment constraints on every tick. The stage recorder writes a second 60 fps movie named `Footwork-StageStudy-YYYYMMDD-HHMMSS.mp4`. Choose **Walk, jump and land** in the review to see both fighters move. Use **Attacks and guard** to compare with the previous reel. Each clip has single-frame controls. The original pose comparison in the packaged player clears the live guard before sampling its unmodified reference track.

### Checking motion continuity

To add per-fighter measurements to the HD viewer, save the preceding Windows log as `Verify.log` in the comparison folder. Add `--measure` after verifying the new Windows player. The wrist readings combine both hands over all seven sampled actions. Use `--retimed` with CompareMovement when the source solver or sampling changed.

Keep the completed `GladiatorsVerification.log` from one Windows build before running the next player check. From the repository root, run `node work/unity/CompareMovement.cjs path/to/prior.log` to compare both builds across the same seven attack tracks. The head metric is the root mean square of the second position difference in millimetres at 60 Hz. Lower values indicate fewer sharp changes in head movement, although intentional changes in speed contribute too. Slide measures average horizontal foot travel in millimetres per sampled interval with the foot near the ground. Neither metric measures frame rate.

For the attack and wardrobe refit, compare against the immediate pre-refit log with `node work/unity/CompareMovement.cjs Unity/Logs/BeforeRefit/Verify.log --retimed --check-refit`. The timing flag allows different input poses for the same seven actions. The refit check requires all 20 fighters to show lower wrist and head second differences, a smaller largest single-frame wrist movement, unchanged pre-fight guard samples and more covered triangles omitted from the dressed mesh. The triangle counts measure hidden geometry. Check the rendered movements for visible intersections and gaps.

## Controls

| Screen | Input | Action |
| --- | --- | --- |
| Roster | Arrows, Page Up/Down, left click | Select for the active side. Page keys switch groups. |
| Roster | Q | Cycle opponents. |
| Roster | Tab, right click | Tab switches sides. Right click assigns the side opposite the active one. |
| Roster | X, V | Compare attributes and range, inspect the selected fighter. |
| Roster or Armory | Enter, T | Start a first-to-two CPU match or practice. |
| Armory | Drag, Z or mouse wheel, N | Rotate, change zoom, cycle lighting. |
| Armory | U, K, R | Change detailed/classic model, pose or move repeat. |
| Armory | Y, B | Preview signature attacks. F1 opens the complete list. |
| Armory | L, W | Cycle slow, quarter and full playback speed. Hide or show weapons and shields. |
| Armory or fight | A, S, D, F, E, Q | Preview or perform the two upper and two lower attacks, distance action and special. |
| Fight | Left, Right, Up, Down, Space | Move, dash, guard, jump. |
| Fight | Down then In then A | Enter with the fighter’s advancing upper action. |
| Fight | In then Out then S | Use the fighter’s retreating counter. |
| Practice | B, L, R | Toggle guard, half speed or reset the drill. |
| Match | P, Esc, R | Pause, return to selection, restart. Enter also rematches after the final result. |
| Roster, paused match or practice | J or comma | Cycle the 18 venues in either direction. |
| Display | G, C, O, I | Switch 3D/illustrated, toggle capture blending, choose quality or show frame and texture information. |
| General | H, M, F11 | Cycle gore/blood/clean, toggle audio, change full screen in the player. |

Start with **T** and try **Down, In, S**, then **E** and **Q**. The readout shows the hit location, health lost, damage absorbed and armor wear. The practice partner recovers between exchanges.

## Arena and silhouette review

The four sets use new generated background paintings and a fixed orthographic projection. The Jade Gate retains its mesh guardians. The other backgrounds incorporate the major props directly. Rain and reflections, windblown petals, flames, the northern lights and airborne dust use the arena clock. The camera does not follow the fighters. A raised weapon may still cross the edge of the frame in an extended attack.

Each fighter has an individual art-directed stature and a four-region profile for the chest, waist, upper arms and thighs. The fit adjusts the original scan-refined mesh in bind space. Rig contacts and combat timing continue to use the authored anchors. The classic and illustrated modes omit these body changes. The Spartan, Crusader, Persian Immortal, Mamluk and Highlander also have shoulder-pinned mantles with spring-driven folds. These are a visual approximation. Fabric can cross other geometry, particularly in spins or falls.

For a repeatable review, open the Gladiators scene outside Play mode and select **Gladiators > Compare stage matchups**. It records 10 pairs of fighters at 1600 x 900, with identical practice inputs for each pair, no HUD and one simulation tick per encoded frame. The 18-second movie and 30 ready, strike and guard stills appear in Unity/Logs. Save the prior build's stills to a different directory before recording again. Run the following commands from the repository root with sharp installed.

```sh
node work/unity/tests/CheckStages.cjs
node work/unity/CompareStages.cjs Unity/Logs/Before21
```

Open **Bloodlines-Comparison.html** to select a pair and compare the previous and updated views at the same tick. **Bloodlines-Arenas.jpg** shows the first four pairs side by side. **StageStudy.mp4** shows all ten. The comparison includes changes to camera framing and fighter scale. It cannot isolate those effects from changes to the mesh.

## Navy SEAL

The default 3D model wears coastal camouflage, helmet optics, a plate carrier with retention straps, a radio, a field pack and a utility belt. The belt tracks the hips separately from the carrier. The antenna and pouches react to changes in torso speed with damped secondary motion. The knife and right glove share a grip aligned with the forearm. The stance narrows under load and the toe angle follows the foot during a kick. Press **D** for a knife cut, **E** to fire a single round, or **F** for five close strikes. The rifle stays in both hands through recoil. The fighter returns to his knife after recovery. The illustrated sprites are from the earlier release.

| Knife guard | Rifle shot |
| --- | --- |
| ![SEAL in guard](SEAL-Guard.jpg) | ![SEAL at the release frame](SEAL-Rifle.jpg) |

## Equipment and clothing review

Use **Gladiators > Verify arena and fighters** in the editor and run `node work/unity/ReviewKit.cjs` at the repository root after a clean run. Open `Unity/Logs/Warrior-Equipment-Review.html`. With an optional directory of previous captures, e.g. `node work/unity/ReviewKit.cjs Unity/Logs/Before21`, the viewer opens on the SEAL's aim with both builds side by side. Click the comparison button to switch between paired views and the current build. Without a comparison folder it starts with the SEAL making a knife cut and shouldering the rifle. **Aim** shows both hands. Use **Full stance** for the feet and equipment, or **Portrait** for the face. Click a frame to enlarge it.

**Gladiators > Verify SEAL loadout** checks the weapon swap across seven attack tracks and checks the wrist targets and sleeve clearance during rifle fire. The full roster test exercises a step, reversal and stop on all 20 fighters and measures the stability of the cloth grid and its pinned edge. The solver deforms the existing garment surface. Thin layers, rigid armor and moving weapons can still intersect outside the tested contacts.

## Reviewing movement

[Weapon references and interpretation by fighter](Weapon-References.md)

### Comparing the two builds

[Scan, performance sources and per-fighter assignments](Performance-Sources.md) cover the new game-specific movement data, scanned facial relief and neck guard. Full-body movement blending is on by default. Unity applies the registered body shapes to both 3D quality levels at load time. Original GLBs remain available.

The interactive mesh viewer loads the subdivided Unity bind poses saved as Shell-N.bin by the editor verification run. The slider isolates the final projection, with displacement colors for inspection. The export rounds coordinates to 0.1 mm and displacements to 0.125 mm. It opens on the Samurai's reverse angle. Use **Studio**, **Reverse** and **Warm light** to compare the same angle in both builds. Slide the divider left for the new geometry. To generate the viewer, save the previous run's `Editor.log`, portraits and both profiles for all 20 warriors in a separate directory and follow the motion measurement instructions below.

For synchronized combo review, save the previous ten `Routes-N.mp4` files before recording. After recording the new ten, run `node work/unity/CompareCombos.cjs <previous-chapter-folder>` at the repository root. Open `Unity/Logs/Individual-Motion-Review.html` in a browser with H.264 support. Use the grip or footwork zoom for matching close-ups. Select one of the 40 routes, scrub the 96 ticks, or play it at quarter, half or full speed. The viewer embeds the local video files. Pause to compare exact frames as two playing video streams can drift.

### Combo recordings

**Gladiators > Record combo sequences** records both routes for each of the 20 warriors. The editor simulates attack buttons against a neutral practice opponent at a starting separation of 1.10 game units. The recorder checks each hit count and finisher, uses a fixed close camera, and writes a silent 64-second MP4 and ten chapters under Unity/Logs. Each chapter includes both routes for two warriors in roster order. The camera in a playable match still frames the entire lane. From the repository root, run `node work/unity/tests/CheckComboReplay.cjs` after recording to check the input order, hits, finishers, chapter durations and frame counts against the roster and editor log.

| Chapter | Fighters | Chapter | Fighters |
| --- | --- | --- | --- |
| [01](Routes-1.mp4) | Spartan and Samurai | [06](Routes-6.mp4) | Aztec Jaguar and Maori Warrior |
| [02](Routes-2.mp4) | Navy SEAL and Viking | [07](Routes-7.mp4) | Mamluk and Highlander |
| [03](Routes-3.mp4) | Mongol Archer and Crusader | [08](Routes-8.mp4) | Ming Guard and Janissary |
| [04](Routes-4.mp4) | Roman Legionary and Zulu Warrior | [09](Routes-9.mp4) | Musketeer and Nubian Archer |
| [05](Routes-5.mp4) | Rajput and Persian Immortal | [10](Routes-10.mp4) | Onna-Bugeisha and Agojie |

### Earlier technique footage (PR 5)

Watch each roster group in order. These are 60 Hz Unity renders of four practice matchups per clip.

[Spartan to Viking](Roster-1.mp4) · [Mongol to Zulu](Roster-2.mp4) · [Rajput to Māori](Roster-3.mp4) · [Mamluk to Janissary](Roster-4.mp4) · [Musketeer to Agojie](Roster-5.mp4)

[Compare the previous and current portrait renders](Unity-Comparison.jpg) · [See four close-ups](Warrior-Closeups.jpg) · [Inspect four frames per warrior](Warrior-Motions.jpg) · [Watch the Viking and Samurai](Combat.mp4)

Choose **Gladiators > Record all 20 techniques** outside Play mode. The scene renders the left fighter’s D and F inputs in practice, changing pairings every 2.2 seconds. The silent 44-second MP4 and five 8.8-second chapters appear in Unity/Logs. Each encoded frame advances one simulation tick. This records the animation timeline independently of real-time rendering performance. In a graphics-enabled batch editor, use CombatBatch.RecordRoster without -quit. The four columns on the frame sheet show seven ticks after D, the scheduled D strike, 22 ticks after D and the first scheduled F beat. A ranged release can precede impact.

These are arcade interpretations. The detailed rigs share capture data and add individual guards, close attacks, weapon handling, movement and recovery. Specials are fictional. Use **V** on the roster, then **R** and **L** to loop a technique and change speed. Use **T** to see it against another fighter. Classic and illustrated modes omit the extra joint corrections.

| Start | Left fighter | A / S / D | Motion to look for |
| --- | --- | --- | --- |
| 0.0 s | SPARTAN | Shield / Boot / Spear | Keep the shield up through the spear extension, then draw back behind it. |
| 2.2 s | SAMURAI | Check / Kick / Katana | Lift the katana with both hands, cut down through center and recover high. |
| 4.4 s | NAVY SEAL | Check / Kick / Knife | D cuts at close range. E shoulders the assault rifle for one shot. F chains five cuts. |
| 6.6 s | VIKING | Shield / Boot / Axe | Carry the axe outside the shield, then let the head drop past the hip. |
| 8.8 s | MONGOL ARCHER | Check / Kick / Bow | Shift off line during the draw and release several arrows in succession. |
| 11.0 s | CRUSADER | Bump / Kick / Sword | Load the two-handed sword on a diagonal and check the return. |
| 13.2 s | ROMAN LEGIONARY | Bash / Knee / Gladius | Advance behind the scutum and retract the gladius quickly after the thrust. |
| 15.4 s | ZULU WARRIOR | Bash / Knee / Spear | Lead with the shield before driving the short spear upward. |
| 17.6 s | RAJPUT | Feint / Bash / Talwar | Circle the talwar through the draw cut and lift the buckler on recovery. |
| 19.8 s | PERSIAN IMMORTAL | Check / Kick / Spear | Extend the spear over the lead leg and retrieve it along the same line. |
| 22.0 s | AZTEC JAGUAR | Bump / Reach / Club | Drop low under the weight of the club and follow through past contact. |
| 24.2 s | MĀORI WARRIOR | Tap / Punch / Taiaha | Alternate the taiaha line across successive beats with both hands linked. |
| 26.4 s | MAMLUK | Check / Punch / Saber | Bring the saber back across the body while pulling the weight away. |
| 28.6 s | HIGHLANDER | Bump / Swing / Blade | Take a longer load and let the heavy blade rise more slowly on recovery. |
| 30.8 s | MING GUARD | Check / Reach / Dao | Turn across the line to deflect, then redirect the dao on the return. |
| 33.0 s | JANISSARY | Tap / Kick / Blade | Cut upward from a compact guard and carry the body forward. |
| 35.2 s | MUSKETEER | Feint / Step / Rapier | Extend the rapier point before the torso with the free hand held back. |
| 37.4 s | NUBIAN ARCHER | Check / Punch / Bow | Hold a steadier draw through the single heavy arrow release. |
| 39.6 s | ONNA-BUGEISHA | Tap / Kick / Sweep | Start the naginata low and turn the shoulders through a wide return. |
| 41.8 s | AGOJIE | Tap / Kick / Blade | Rebound into the next short cut and change the line on alternating beats. |

The two directional attacks require 12 guard, a grounded fighter and a fresh attack. They take longer to start and recover. Releasing the direction after pressing the attack keeps the chosen move in the buffer. Normal combos keep their existing follow-ups. The pull counter moves through real game space, so the edge of the arena limits the retreat.

[Axe swing comparison](AxeStudy.gif) shows the recorded Viking mesh on the left and an offline reconstruction of the new pitch and weight transfer on the right. Both use the original textured geometry and the same swing clock, with a pause between loops. The study uses simplified props, lighting and skinning. It omits Unity's live cloth, foot solver, spring motion, damage effects and shaders.

For a gameplay capture, use **Gladiators > Record motion study** outside Play mode. This renders a silent ten-second MP4 in `Unity/Logs` at 60 frames per second. It exercises movement, a weapon strike, both directional attacks and a special with the Viking and Samurai in turn. Inspect the knees, weight transfer, glove sockets and recovery in motion. Run **Gladiators > Verify arena and fighters** separately for all twenty characters. The recorder also saves eight JPEG frames per take for contact inspection. The roster and strike sheets below were rendered by Unity.

The surface bake now includes a signed curvature channel for the material shader and the tessellated mesh. Run `node work/unity/BakeRidges.cjs` after changing the geometry. Run it with `--check` to compare the current meshes with the committed data.

## Build and verify

Use **Gladiators > Build Windows x64** with Windows IL2CPP support, the Visual Studio C++ tools and a Windows SDK. The editor exports to `Unity/Builds/Windows/Gladiators.exe`. Keep the accompanying data folder, DLLs and D3D12 folder with the executable. Exclude the Unity backup folder when distributing the build. Build output and editor caches are ignored by Git.

From the repository root on Windows, run the following checks.

```powershell
node work/unity/tests/CheckBodyPerformance.cjs
node work/unity/tests/CheckScanFit.cjs
node work/unity/tests/CheckStudies.cjs
.\work\unity\tests\Run.ps1
.\work\unity\tests\VerifyPlayer.ps1
```

The first two commands check the baked motion, body fits, UV seams and facial data. Run.ps1 compares 5,600 outcomes with the original combat engine (20 attackers × 20 opponents × 7 attack routes × 2 defenses). It checks health, armor, energy and remaining guard against both open and guarding opponents. The suite checks contact metadata across 14,100 contacts, including 2,800 ranged hits and 5,780 blocks. It also runs 1,347 assertions, including all 400 ordered CPU matchups. It needs Node.js and the .NET Framework compiler. VerifyPlayer.ps1 checks the packaged GLBs by SHA-256, then starts the built player with a graphics device and the optional `-gladiatorsVerify` switch. It exercises the shaders, 20 fighters, both motion sets, 16 illustrated poses per fighter, special contacts and first-to-two scoring. Its log is in `Unity/Logs/GladiatorsVerification.log`.

The runtime uses the built-in render pipeline, legacy input, fixed 60 Hz combat and a native C# presentation layer. Auto uses full maps on GPUs reporting at least 3,500 MB. Ultra requests full maps and 8x MSAA. Both Ultra and full-quality Auto run two garment constraint passes. Performance uses optimized maps and reduces shadows, weather and postprocessing. Hardware support and desktop size can limit the requested settings.

## Paired combat regression checks

Run these Windows tests from the repository root.

```powershell
./work/unity/tests/CheckCommands.ps1
./work/unity/tests/CheckCommandMotion.ps1
./work/unity/tests/CheckDeliveryContact.ps1
./work/unity/tests/CheckSetFloor.ps1
./work/unity/tests/CheckFilmSteps.ps1
./work/unity/tests/CheckPairedGrip.ps1
./work/unity/tests/CheckDrape.ps1
./work/unity/tests/CheckFaceRelief.ps1 -Stress
./work/unity/tests/CheckLive.ps1 --mirrored
./work/unity/tests/CheckLive.ps1 --mirrored --mid
./work/unity/tests/CheckLive.ps1 --mirrored --close
```

CheckPairedGrip compares the previous first-order blend with the current solver using 342 interrupted sequences at each sample rate. Compare peak third differences within one rate. The fixture uses neutral agility and scripted interruptions to isolate chest motion. It also verifies the weapon timing, paired response samples, grip clearance and retained hand contact. CheckFilmSteps counts planted-foot movement over 1 mm. Neither test measures how a complete fight looks.

For a roster check from the idle selector in Editor Play mode, put `castall` in `Unity/Logs/Review.once`. Wait for `CAST_END`. Inspect the five contact sheets in the reported directory. The automated checks can detect empty images and shader failures, while visual inspection is needed for fit, pose and likeness.

The mirrored runs use the same seed and swap each of 6,441 pairs. They test the numerical decision and damage model. They do not run the fitted contact geometry used during play. With the Unity editor in Play at the fighter roster, place `seriescheck` in `Unity/Logs/Review.once` for the K and F5 integration check. Wait for `SERIES_END complete=True errors=0` before the next review. A separate `sumostudy` request produces the Sumo and Monk Arcade sequence, contact frame numbers and two high-resolution portraits. The opponent in this sequence is a passive test partner. Keep scripts unchanged until `SUMO_END`.

The optional Windows player performance check accepts `-Pairs Viking,Monk,Sumo,Seal`. It renders to an offscreen buffer. Check the slow frames and image files before describing any preset as 60 fps.

## Source and visual checks

The converted content is checked in. To regenerate it from the Windows and browser sources, use `npm ci`, `npm run build` and `npm run bake:unity`. The conversion checks the motion tracks against the assembled game. `node work/unity/BakePerformance.cjs --check` rebuilds and compares the packed 60 Hz performance tracks in memory. `BakeMotion.cjs` provides the shared Windows harness and the legacy reference clips.

Each fighter has 15 authored and 15 capture-blended tracks sampled at the simulation rate. They include dedicated dash, defeat, both combo finishers and distance stance. During rendering, cubic interpolation follows the combat clock and actual travel controls the footwork cycle. The runtime applies elbow and knee contouring, tabard gathering, facial motion and, on six fighters, individual hair or fur guides. Use **V** and **Z** twice to inspect a face, **K** to cycle stances and **R** to repeat a strike. **O** cycles graphics quality.

The rig retains outgoing motion during changes of pose. Each attack has a continuous acceleration curve between its authored strike frames. Verify arena and fighters samples these curves at one eighth of a tick for the seven attack tracks in each motion set. It checks for forward progress, fixed contacts and an exact end frame.

### Weapon grip checks

Open `GripReview.html` beside `Gladiators.exe` for 19 fighters, including Sumo and Taekwondo. Use the arrows to change fighters. Compare **Earlier guard** and **Updated guard** at the same output size, then choose **4K guard** and **Detail** for a close view. **Actual pixels** maps each source pixel to a display pixel. Drag to pan. Keep the viewer beside its `Checks` directory. The earlier frames show the previous Windows guards, including the two martial artists before the garment repairs. The attack and distance frames are samples from the Armory camera.

- Run the Windows player with `-batchmode -screen-width 1440 -screen-height 810 -testRoster -uhdStills` for the full sweep. Keep graphics enabled. Use `-gripStudy` by itself for the smaller diagnostic set in `Checks/GripStudy`.
- Run `node work/unity/tests/CheckWeaponFit.cjs Unity/Builds/RosterPreview --uhd` from the repository root. This checks all 114 menu files, rejects missing samples from any armed fighter, and checks 17 full-resolution scene renders for size, blank frames and missing shaders.
- To regenerate this comparison after a run, keep the earlier menu images in `Checks/Earlier`. Run `node work/unity/GripReview.cjs` and `node work/unity/tests/CheckGripReview.cjs` from the repository root.
- `Checks/Contact.csv` records each fighter's number, occupied hand samples, tested hand vertices, deepest hand and arm intersections in millimetres, corresponding clips and largest nearest-pad gap. Distance uses the finite handle in fighter space. The hand check includes trigger and support positions. Clips 4–7 cover A, S, D and E. Clips 8, 12 and 13 cover the remaining poses. An unarmed row has no held weapon samples.
- The check uses posed vertices and a handle model. It cannot certify every surface between vertices or between sampled times. Crossguards, blade edges, costume layers and contact with an opponent still need visual inspection.

### Movement and contact

The detailed rig blends orientation separately from stretch around each bone’s weighted centre. Combo links accelerate between fixed hit ticks. The incoming hand path depends on the previous cut, check or repeated attack. A blocked projectile leaves the shooter’s wrist alone. The direction of a cut, hit location, armor and shield change how the defender turns or folds. Capture mode also blends movement from performed strikes into these tracks. During chained attacks the next clip picks up partway through its preparation and rejoins the authored trajectory at first contact. The foot solver stores a world-space plant along both floor axes and uses a short raised step when it runs out of reach.

### Performance sources

[Source recordings and reproduction steps](Performance-Sources.md) describe 57 melee recordings, 20 additional defensive recordings and 20 Meshy Prime weapon studies. In capture mode, hold Down to see a defensive weight transfer or press D to use the primary weapon. The generated clips inform weight, shoulder, hip and joint motion. The existing hand targets and floor contacts retain control of the weapon and feet. Scan surfaces are stored separately from motion.

Detailed warriors shift their weight during anticipation and follow-through. The chest and neck respond separately to a hit, while a low hit lowers the upper body. The same upper-body transform drives the grip sockets. Low kicks pivot from the hip toward the leg hit zone. The simulation still owns reach, health, hit ticks and movement. The render pass waits for both poses before positioning the effects at the face, torso, leading knee, shield or hand. Foot contact shadows follow the lowest points of each boot. The illustrated and classic modes retain their original animation.

[View the first special contact for each warrior](Strikes.jpg). The editor captures these frames in roster order, four per row, during **Gladiators > Verify arena and fighters**. The check compares reaction displacement at two update rates, tests that a frozen pose stays still, and checks that the rig settles after a block. It also checks the rendered contact poses and the foot positions.

### Warrior surfaces

The Samurai and Onna-Bugeisha now have three overlapping lacquered plates on each shoulder. Their control points follow nearby deformed vertices on a shared surface. The two guards add 5,760 triangles per fighter outside the main character mesh totals. Crease-aware smoothing treats coincident facial texture seams as a single surface and preserves steep edges. The Onna-Bugeisha and Agojie also receive local nose and jaw adjustments. The source GLBs are unchanged.

Each original rig has a per-vertex field in Desktop/Visibility.bytes. Run `node work/unity/BakeVisibility.cjs` after changing vertex order, positions or normals. Add `--check` for a deterministic comparison. The bake samples 96 directions and estimates local curvature at two scales. At runtime the vertex shader transports the direction of occlusion with the rig. The tessellated pass displaces mesh folds and picks local detail from the source textures, tapering the displacement at UV seams. In lower quality settings the same field affects shading without tessellation.

WeaponPath.cs adds four control points for each fighter to the existing captured tracks. The guard, preparation, arrival and follow-through drive the hand sockets. A two-link correction moves the elbows with the wrist offsets. The shield hand has its own lead on a bash. The two archers use different limb deflections, with the bowstring endpoints following the nocks. Timing still comes from Duel.cs. Verification checks rig bounds, head continuity and weapon travel. It does not certify historical form or prove edge contact at every distance.

Dyes.cginc filters by hue, anatomical region and surface type to keep costume accents off exposed skin. The material blends cool fill, ground bounce and grazing highlights. After changing facial hair guides, regenerate with `node work/unity/BakeGroom.cjs` and verify with `--check`.

After changing source geometry, run **Gladiators > Bake warrior surfaces** in Edit mode. The editor casts 48 visibility rays and eight thickness probes at each vertex of each detailed warrior. Keep the resulting `Anatomy*.bytes` files with their corresponding models. The two channels provide short-range occlusion, sheltered metal, and backlighting on thin skin. This calculation runs only during authoring.

[Mesh counts and combo measurements](Mesh-Checks.csv) list the triangle counts before GPU tessellation, added vertices, small closed facial loops and the largest single-frame change in head position on each route preview. Motion values are in fighter space. The hit counts come from separate simulated practice exchanges. The projection check compares the signed area of each nondegenerate affected triangle with the unprojected patch in the welded bind pose. It attenuates local offsets below 18% of the original projected area. This check cannot exclude collisions in animated poses. Guard and weapon columns record accumulated joint offsets sampled at 60 Hz. They test that each movement contributes to the pose.

Ultra and full-quality Auto subdivide the entire visible mesh. Together the 20 characters use 2,087,548 triangles before GPU tessellation, including seven patched boundary loops. The original 521,874 triangles serve as the animation cage and fallback. The new mesh uses two HSRD body scans with separate registration for each fighter. The shoulder, elbow, knee, ankle and chest fits fade into the garments and around joint ends. The refined surface adds relief to exposed facial areas, attaches the hair roots to the corrected surface and tucks the sleeve into the cuff. At sustained low frame rates Auto can drop to the base mesh during a match. Press **O** to choose Ultra for inspection. The rear view still shows uneven edges on the Samurai's shoulder plate. The Onna-Bugeisha has a light seam under the chin. The revised cuff covers the sleeve intrusion in her studio pose, but the extreme wrist angles still need visual checks.

On compatible GPUs, Ultra and full-quality Auto use screen-space adaptive tessellation. Subdivision follows the projected edge length, up to three segments in combat, five around the knees and feet, and seven in the Armory. Eye spacing sets the scale of the brow ridge, lids, cheek and nasal relief on the animated mesh. The Jaguar mask keeps its original contours. Seam vertices stay fixed. Performance uses the base geometry and omits the additional near-field shadows and fine texture samples.

Four 768 × 768 seamless maps encode surface slopes in red and green, pigment in blue and roughness in alpha. The fabric map uses different scales for fine weaves, heavy wool and common cloth. The metal map includes abrasion, hammer strikes and local polish. The renderer projects each map in the rig’s rest coordinates so the surface follows a moving fighter. Leather selection uses the source colour and material properties, so some warm brown fabrics can also show grain. The hair bake samples facial regions in the original UV layout and distributes scalp guides by triangle area. It adds 80,957 tapered guides across 16 warriors alongside the six original hair and fur sets. Some fighters use both. Painted features and the original GLBs remain part of the result.

Rebuild the detail maps and hair guides from the repository root using Node and sharp. Use `--check` to compare the saved assets without rewriting them.

```powershell
node work/unity/BakeFinish.cjs --check
node work/unity/BakeGroom.cjs --check
node work/unity/BakeSurface.cjs --check
node work/unity/BakeRidges.cjs --check
```

The editor also exports 768-pixel close-ups for every fighter under `Unity/Logs`. Press **O** to cycle to Ultra, **V** for the Armory, **Z** to zoom in and **N** to compare light setups.

[View the 20-warrior studio render](Warriors.jpg)

### Motion measurements

[Per-fighter results](Motion-Checks.csv) compare the PR 10 game (02c7f13) with this version. Both runs use the same set of seven attack tracks sampled at 60 Hz. For each warrior the verification scene advances seven attack tracks (A, S, D, E, F and both combo finishers). It tracks the RMS second difference of the head position, mean absolute horizontal travel of each sole while both successive samples are within 22 mm of the floor, and accumulated weapon tip travel. The final two columns give the number of low-foot pairs. Lower head and foot numbers can indicate smoother motion. They can also reflect deliberate changes in stance, speed or time in contact with the floor.

All 40 Armory previews showed smaller peak head travel per frame than PR 10. The mean peak fell from 55.38 to 47.37 mm at 60 Hz. The Persian Immortal D-A-D changed from 63.66 to 50.67 mm, the Mamluk D-D-A-S from 52.86 to 44.48 mm and the Agojie D-A-A from 52.79 to 44.49 mm. The paired viewer opens on D-A-D and provides buttons for all three.

Across the separate seven-track samples, the mean head second difference fell from 11.60 to 11.31 mm. Five fighters had increases, with the largest increase on the Onna-Bugeisha. Mean low-foot travel changed from 0.0648 to 0.0622 mm per measured pair. Eight fighters had small increases, at most 0.022 mm. The values are local-space measurements of fixed-time poses. They do not measure display performance, world-space skating or historical accuracy.

To reproduce the interactive report, keep the earlier verification log and all 20 original `Portrait-N.jpg` images and their `Profile-N--1.jpg` and `Profile-N-1.jpg` pairs in a separate folder. Use the same verification routine in both builds. Run `node work/unity/CompareMotion.cjs <earlier-folder>` from the repo root after the second verification. The tool reads `Unity/Logs/Editor.log` and saves `BodyFit-Review.html`, `Mesh-Checks.csv` and `Motion-Checks.csv` under `Unity/Logs`.

During a fight, the hips follow the projected stride phase. A moving head and chest share the correction for sudden changes of direction. The sole carries the plant until lift-off or the reach limit, when a short step releases the lock. Blocks and parries use separate hand compression and weapon deflection responses.

| Row | Left | Second | Center | Fourth | Right |
| --- | --- | --- | --- | --- | --- |
| 1 | Spartan | Samurai | Navy SEAL | Viking | Mongol Archer |
| 2 | Crusader | Roman Legionary | Zulu Warrior | Rajput | Persian Immortal |
| 3 | Aztec Jaguar | Māori Warrior | Mamluk | Highlander | Ming Guard |
| 4 | Janissary | Musketeer | Nubian Archer | Onna-Bugeisha | Agojie |

The editor also saves two extra lighting angles per warrior as `Profile-N--1.jpg` and `Profile-N-1.jpg`. The editor verification pass renders a 5 by 4 contact sheet to `Unity/Logs/Warriors.jpg` in roster order. It uses the detailed models, studio lighting, and the Armory face angles with hand-held gear hidden.

The stage, guardian statues, flames, precipitation volume and floor use fixed world coordinates. The combat camera stays fixed at a given aspect ratio during movement, strikes, knockouts and jumps. Fighter spacing uses the Windows projection at 197 drawing units per metre. Footwork and footfall sounds follow projected travel. Distant wings mirror the painted scenery. The player verification run checks all 1,200 fighter, motion, model and clip combinations at mid-clip, periodic endpoints, all 40 combo timelines and arena transforms through attacks, jumps and full separation.

To compare the 3D fighters to the original game, run `node work/unity/BakePerformance.cjs --reference` at the repository root. This takes independent samples of the final Windows mesh under `Unity/Logs/WindowsReference`. In the Gladiators scene, choose **Gladiators > Verify arena and fighters** outside Play mode. With the reference directory present, this checks every thirteenth vertex at 11 poses per fighter. The tolerance is 10 mm RMS per pose on the decoded source poses, before the new physique, boot, rifle and garment corrections. The final equipped poses are captured separately. Check the editor log for `GLADIATORS_VERIFY_START reference=True` and `GLADIATORS_VERIFY_COMPLETE errors=0`. The same comparison runs in player verification if the reference directory is present. These samples do not assess every transition, texture, or frame.

The portrait shader uses measured eye landmarks for gaze displacement, light reflections and under-eye shading. It also modulates the appearance of cloth under compression. The fighter shader includes a generated translation of the Windows lighting, material, skin, eyelid and damage functions. Run `node work/unity/BakeSurface.cjs` to regenerate it or append `--check` to check for drift.

The desktop material cues are rendered from the original sound generator at 48 kHz. Original fighter texture channels stream from the packaged models. The game implements its own lighting, gear, cloth deformation, collision clearance, effects and HUD in Unity. These can differ visually from the WebGL version. The automated checks measure content loading and gameplay behavior. Inspect silhouettes, weapon contact, skinning, frame rate and effects in motion for final art review.

## Credits

Motion data came from mocap.cs.cmu.edu. The database was created with funding from NSF EIA-0196217. Meshy generated the fighters and original guardian lion. The conversion tools use Three.js. The title font is Marcellus SC by Brian J. Bonislawsky DBA Astigmatic, distributed under the [SIL Open Font License](MarcellusSC-OFL.txt). Project artwork and assets retain their respective rights and terms.

## Q15 defensive timing and grip clearance

Hold guard first. Tap Dash to slip a high or mid strike. Add Forward to break a throw or lock, or Back to withdraw the lead foot from a low strike or sweep. Each option spends 20 guard and leaves the fighter exposed on a wrong read. Contact on ticks 2 through 7 of the action grants a brief counter opportunity. Projectiles, disarms, specials and finishers beat all three. An ordinary guard tap still attempts a parry. The direction is relative to the opponent at input time.

Use `CheckCombatFlow.ps1 -Cadence` to exercise these windows and `CheckPairedGrip.ps1` to compare grip placement with shoulder travel and elbow correction. Set `GRIP_EXTENDED=1` to exercise seven size scales. The test tracks elbow and mid-forearm proximity separately from wrist placement. It uses proxy geometry.

The performance preset uses a depth pass and relief on the existing character vertices for supported fighters. This choice stays fixed through camera cuts. The maximum-detail preset retains curved patches. Measure both visual quality and frame delivery on target hardware.

## Q13 contact and rendering

Arcade plays synchronized weight responses on contact. New attacks fade the response by the strike frame. The two character shaders share form and material lighting. The motion preset also limits projected subdivision away from close shots.

From the repository root, run `node work/unity/BakePairedResponses.cjs <bvh-directory> --check` with the paired CMU takes listed in `work/unity/PairedResponses.csv`. The processed curves ship in the player. The raw takes are unnecessary for play. Run `work/unity/tests/CheckPairedGrip.ps1` to check selection, continuity and grip clearance. Motion data from the [CMU Graphics Lab](https://mocap.cs.cmu.edu/), created with funding from NSF EIA-0196217. The body responses are adaptations of shared two-person recordings.

For a scripted exchange run the player with `-frameTest -testThai -force-d3d12 -motionUhd -arcadeUhd -exchangeTape -frameCountTest 300 -logFile C:\Temp\Thai.log`. Use a fresh log path with a writable parent. The sibling `Thai.frames` directory receives one 1280 × 720 JPEG per tick from the 4K render. Other pair flags include `-testSumo`, `-testViking` and `-testSeal`. Use MeasureRoster separately for timing. JPEG readback is excluded from performance reports. To validate a complete four-pair recording, run `node work/unity/tests/CheckExchangeTape.cjs <capture-directory> [previous-directory]`. The optional directory checks attack order and results across builds.
