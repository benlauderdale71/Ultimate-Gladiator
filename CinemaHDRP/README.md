# Jade Gate

Choose any two of 114 fighters for the Jade Gate courtyard. Viking on the left and Samurai on the right is the default pairing. This order uses the dedicated choreography and swept contact model. Other matchups, including the reverse order, use the cinematic simulation and fitted guard, weapon and body checks. Arcade and the 18-venue simulation remain in the separate Unity project. The courtyard builds with JADE_HDRP on the cinema branch.

## Run the duel

1. Use Windows, Unity Hub, Unity 6000.5.7f1 with the HD template and a full checkout including work/heroes9 and Unity/Assets. From the repository root run `pwsh -File .\CinemaHDRP\Prepare.ps1`. Use -UnityEditor with the path to Unity.exe if installed elsewhere. The script stages the 20 original models, 94 expansion models, scene and shared scripts. Run it again after changing shared files. Edit the originals because Assets/Shared is generated.
2. Add CinemaHDRP from disk in Unity Hub. Allow the initial HDRP import to finish. Use **Gladiators > Open Jade Gate** if a different scene is open. Enter Play and focus the Game view.
3. **F2** opens all 114 portraits on one screen. Click the side to change or press **Tab**. A portrait fills that side and switches the cursor to the other. Right-click always sets the right fighter. Search by name or origin and press **Enter** to pick the first match. With a clear filter, **Enter** starts a fight between two different selections. **Escape** or **F2** closes the panel. To select fighters at launch, pass a pair of publication numbers such as `-jadePair 14,71`.
4. **F5** repeats the seed. **R** starts another fight. **Space** holds the action. **F8** takes a 3840 × 2160 still. Use **Gladiators > Record Jade Gate in UHD** from Edit mode or **F9** in Play to start a 30 fps H.264 MP4 with 48 kHz stereo in Recordings/. Keep the Game view visible. F9 cancels an active take. The live preview uses the viewport resolution. The encoder uses its own native UHD target with dynamic resolution disabled.
5. For a standalone build use **Gladiators > Build Jade Gate Windows x64**. Install matching Windows Build Support, the compiler and SDK for the selected backend if needed. Escape exits the player when the selector is closed. The recorder uses the Editor media API.

## Roster verification

Run the commands below from the repository root. Generated footage, diagnostics and CSVs stay in the local projects' ignored Logs and Recordings folders. Run one review at a time in each editor.

* `pwsh -File work/unity/tests/CheckExpansion.ps1` exercises all 6,441 unordered pairings in the combat model. This does not render them.
* `node work/unity/tests/CheckCastTakes.cjs` verifies the mapping from publication numbers and saved slots to 456 excerpts of 56 motion files. `pwsh -File work/unity/tests/CheckStrokePaths.ps1` checks differences between the programmed hand paths and verifies that the contact and recovery offsets return to zero.
* In the main Unity project, use Play mode at the idle selector. Write `test:1,4,13,17,33,40,49,50,51,53,55,68,70,91,104,114` to `Unity/Logs/Review.once` on each revision. Wait for the posture completion message. Compare the two posture.csv files with `node work/unity/tests/CheckWalkingReach.cjs BEFORE AFTER --strict`. The walk runs for 90 frames at 30 fps and 1.2 m/s. The check measures the change in acceleration of the hip midpoint and each knee and ankle after settling. It checks leg length variation separately.
* Use `fight:9,15,16,22,49,51,53,55` in the same review file to produce fabric.csv. Compare identical attack samples using `node work/unity/tests/CheckWardrobe.cjs BEFORE AFTER`. The measurement sums edge stretch above 120% of rest length during three attacks. Large local distortions can persist even when the sum falls.
* For five reproducible opening exchanges, place an empty file at `Unity/Logs/Contact.once`. Compare the two clearance.csv files with `node work/unity/tests/CheckFilmContacts.cjs BEFORE AFTER --strict` after both runs log FILM_END. Use the same FilmStudy diagnostic harness on both revisions. Body, shield and steel tests can overlap and must not be added together.
* In the separate HDRP editor, a pair of publication numbers separated by a comma in `CinemaHDRP/Logs/Cast.once` starts that matchup. An empty `Still.once` in the same folder saves a settled UHD frame. A positive frame count in `Take.once` caps the take at that many frames, up to 3,000. Zero requests the full fight. An empty `SelectorReview.once` opens the selector and saves the Game view to `Logs/SelectorReview.png`.

Run `pwsh -File .\CinemaHDRP\Tests\CheckJade.ps1` for 400 deterministic logic trials and replay checks. This excludes rendered contacts. It cannot certify foot planting, framing, hit distance, historical fidelity or safe stage combat.

## What changes on screen

* The 3D set replaces the painted panorama in the pilot. Inspect roof parallax, gates, the low stone course, inlaid paving, foliage, and pools of lantern light during the opening descent.
* HDRP Lit handles the original models and 94 expansion models. The adaptation separates cloth, leather, metal, exposed skin and hair response. Fitted sleeves, a collar lining and protected cuff axes reduce joint artifacts. It retains the current body topology and original deformation system. The portrait data is a surface reference. New scanned heads and facial performances are still needed.
* The Viking–Samurai duel uses 12 paired phrases, including a shield press, a feint into a low attack, an overhand bind and a broken-rhythm point invitation. Entries, counters and recoveries use different timing. The simulation checks the dressed geometry on contact. An offer can be avoided, blocked, parried or land. Motion still includes shared source clips, authored poses and procedural corrections.
* The camera follows the action line. It delays cuts during impacts and frames the outcome after the final movement. Recording advances two 60 Hz steps per frame, resolving a pending hit before moving past it. Each take synthesizes its own footsteps, breath, cloth and weapon sounds from the combat clock, independently of PC sound output. It does not record the microphone.

## Contact and playback checks

The Viking–Samurai pilot evaluates the dressed actors at 60 Hz, including the two steps inside each 30 fps video frame. The body tests use capsules and fitted garment samples for both principals, including the Samurai's helmet ornaments, gloves and boots. The shield has a face, a rim and a raised boss. The signed clearance keeps an approaching body on the front of the board or lets it escape around its edge. Separation is retained throughout the final fall and hold.

The weapon test follows the curve of the katana and samples the Viking axe from the haft across its cutting face. It checks their swept paths, the sword against the moving board and the Viking axe against the Viking shield. The grips and arms move with the prop. The final test runs after adjusting the distance between actors. A blade catch near delivery can register a parry. A shield press, elbow check or kick uses its own contact area before awarding damage.

Use these checks from the repository root in PowerShell. Keep the Game view visible during recording.

| Check | How to run it | What to inspect |
| --- | --- | --- |
| Detector | `pwsh -File .\CinemaHDRP\Tests\CheckJadeSteel.ps1` | 754 synthetic cases against the production detector, including fast crossings, close misses, both sides of the shield, multi-part weapons and rim clearance. This omits animation, cloth and hand motion. |
| Same seed | In Edit mode with Jade Gate open, create empty files `CinemaHDRP/Logs/Compare.once` and `CinemaHDRP/Logs/Watch.once`. | The two `Jade result` lines in the Editor log record the previous and current methods. The reference samples at display rate plus pending contacts. The revision samples every tick. Compare peak values and rates. Timing and winners can change when a blow is caught. Use `Test.once` in place of `Compare.once` for the revision only. |
| Contact report | `pwsh -File .\CinemaHDRP\Tests\CheckContacts.ps1 -Log PATH_TO_EDITOR_LOG` | Reads a complete Viking–Samurai UHD recording. Add `-Take Jade-Gate-yyyyMMdd-HHmmss` for a specific recording. Use `-Strict -LimitMm 5` to fail on unresolved contacts above that review threshold, blade crossings or body violations over 20 mm. |
| Editor replay | `pwsh -File .\CinemaHDRP\Tests\CheckContacts.ps1 -Probe -Strict` | Run after a complete Viking-Samurai test with Test.once in the current Play session. This applies the same limits to the pose and weapon checks. A replay does not produce a movie. |
| Picture and sound | `pwsh -File .\CinemaHDRP\Tests\CheckTake.ps1 -Movie PATH_TO_MP4` | Requires FFmpeg and ffprobe on PATH or pass `-Decoder` and `-Probe`. Checks resolution, frame rate, stereo, duration and a complete decode. |

Distances in the contact report are model estimates. A body that went behind the board can require a large correction to return to the front. That distance is distinct from the visible depth of mesh overlap. The sweep value measures the remaining correction along the path from the preceding tick. The step value records the largest single root correction, which can expose foot sliding. Inspect the actual frames at normal speed and in slow motion, especially during sudden reversals and the final kneel. The test does not certify every mesh triangle or collisions between layers of a fighter's own clothing.

## Production and review plan

| Stage | Specific work | Evidence required before expanding |
| --- | --- | --- |
| 1. Pilot | Compare the same seed in UHD and a clear wide view. Review the approach, shield edge, katana grip, knees under load, release after each bind and grounded finish. | Record the seed, exchange, frame and camera for each defect. Compare against the same edit after fixing it. Confirm neither actor drops a prop or snaps during a camera cut. |
| 2. Independent review | Give a stage combat coordinator and practitioners familiar with both traditions annotated front, side and overhead footage. Review measure, feet, balance, intent, deflections, recoil and equipment. | Collect marked frames and written feedback. Repeat flagged passages, track disagreements and obtain independent sign-off. This review is pending. |
| 3. Individual performances | Work from approved shot lists with two performers and a qualified coordinator. Record synchronized body, hand, prop, head and reference cameras with inert props. Include advances, retreats, fatigue, alternate misses, check and break, and both outcomes. | Verify usage rights. Clean and retarget each performer separately. Align both takes to a common origin and preserve contact frames through transitions. Validate hand, heel and toe locks against witness footage. Keep deterministic decision logic. |
| 4. Hero assets | Replace weakest head, hands, costume and hair geometry first. Use licensed or self-produced anatomy scans, eye and mouth geometry, facial shapes, calibrated albedo, roughness, micro-normal and thickness. Refit lacing and cloth with deformation correctives. | Compare neutral-light turntables, extreme poses and final camera close-ups. Reject visible neck seams, eyelid drift, glove intersections and cloth collapse. |
| 5. Final photography | Refine arena surfaces from scale references, foliage variation, contact shadows, bounce, wind response and wet materials. Record location sound, cloth, breath and prop foley timed to actual contacts. | Inspect 4K frames for aliasing, temporal ghosts, clipped highlights, focus hunting and background repetition. Verify the final audio and picture together. Measure real-time frame times separately from offline render speed. |
| 6. Expansion | Test one contrasting pair with different body proportions, then roll out by weapon family. Keep per-fighter stance, signature clips, gear and review records. | Test both sides of each matchup and keep arcade controls and the full roster under regression tests. Promote only after review. |

No paid captures, external services, credits or asset licenses are part of this pilot. Obtain approval for specific costs before any such commitment.
