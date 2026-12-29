# Q28 Windows verification · 29 December 2026

## Decision

Keep Q27c as the default and offer Q28 through Play-Gladiators-Q28.cmd. This is a Windows candidate. The production performance check failed and visual review found only subtle changes to the character silhouettes. The new review branch consolidates the local development history from Q22 onward. Generated players, HD captures and logs remain local.

## Reproduction

Open the Unity folder through Unity Hub with 6000.5.7f1 and select Gladiators > Build Q28 preview. The local idle-editor queue also recognizes Logs/Q28Build.once. The interactive editor resolved licensing and produced a successful Windows build with zero shader warnings logged. Standalone command-line licensing has not been revalidated. The launcher checks the Q28 stamp, player binaries, 114 fighter files and 94 expansion reserve files. Run the following from the repository root in PowerShell 7. Use one player at a time.

~~~powershell
.\Play-Gladiators-Q28.cmd --check
$t='work/unity/tests'
$v=@{Variant='QualityPreviewQ28'}
& "$t/VerifyPlayer.ps1" @v -Api D3D12 -RequireFaces -DetailedProof
& "$t/VerifyPlayer.ps1" @v -Api D3D12 -RequireFaces -CastOnly -RetryMaps -RestoreMaps
& "$t/VerifySession.ps1" @v -Complete
& "$t/MeasurePreviewHost.ps1" -Preview Q28
& "$t/MeasurePlayer.ps1" @v -Api D3D11 -MotionUhd -Pairs Viking -DurationSeconds 22
~~~

For the randomized comparison use CompareRetainedCast.cjs with the retained Q27c frame directory, the full Q28 cast directory and a fresh output directory. Keep the JPEGs beside index.html. The exported preference sheet records missing votes. Contrast and preference are distinct from a calibrated visual quality score.

## Verified results

- All 114 full-map cast loads passed. The 228 pairs of 1920 by 1080 images showed mean fine contrast changes of -0.088% in portraits and +0.029% in full-body shots. 49 portraits and 85 stances had higher fine contrast. The 70% visual target is unproven. The SEAL vest still appears rigid, and Sumo, Spartan and Samurai silhouette changes are small. Q28 changes existing meshes and clothing. It does not replace every base model.
- Original body comparison, 93 expansion body fits and dedicated Sumo checks passed. The expansion test found no inversions or eye displacement and zero splits in 486,190 seam checks.
- All six grip sweep groups passed. The 28 cases measured 2,336,616 transitions with zero elbow or wrist jumps over 50 mm. This covers synthetic cases, not all possible live poses.
- Command tests completed 201,395 checks without errors. The balance run covered 935 comparable pairs and 168,300 trials. It did not cover all 6,441 unique pairings.
- Session, controls, AI, complete contacts and recording passed. Five contact traces recorded 5,786 samples with zero overlaps, crossings or untraced tails. No physical controller was detected.
- Twenty standalone shader checks passed. Node tests recorded 18 passes and one skipped symbolic-link check on this platform.
- The reference run encountered genuine system memory pressure. Available Windows commit memory reached 18,497,536 bytes before the monitor stopped sampling. Viking and Mongol Warrior used base maps and correctly failed the full-quality requirement. No player crash was recorded. The separate clean reference rerun completed with zero errors. A separate test of the revised monitor recovered after two injected allocation failures and preserved the gap.
- All 114 simulated upload interruptions used the expected fallback tier and subsequently restored full textures. The old validator allowed a missing pressure marker on Q28. The corrected verifier accepted the genuine log and rejected all seven damaged traces. Simulated recovery does not prove recovery from physical GPU memory exhaustion.

## Performance

Offscreen 3840 by 2160, full maps, 2x MSAA, GTX 1080 Ti. The benchmark verified identical package hashes before and after. Physical display latency was not measured.

| Run | Mean FPS | Late frames | First impact | Worst frame |
|---|---:|---:|---:|---:|
| Arcade DX12, 57 pairs | 84.46 | 3 / 5,472 | — | 17.27 ms |
| Simulation DX12, 90 seconds | 99.59 | 128 / 8,964 | 10.646 ms | 26.057 ms |
| Simulation DX11, 22 seconds | 40.05 | 836 / 882 | 18.605 ms | 245.74 ms |

All Arcade pair averages exceeded 60 FPS. Two late frames were in pairing 1/2 and one in 67/68. Q27c recorded 227 late simulation frames in 8,402 samples compared with 128 in 8,964 here. The worst simulation frame in both runs was 7,641. Q28 spent 23.114 ms of that frame in update. Isolate the restart, pose, contact and camera work at this frame before attributing the spike. No GPU timing samples were available. Host load varied between builds.

The new acceptance test checks mean rates of at least 75 FPS in each mode, the five-frame contact window, no missed deadlines and two physical GPU models running an identical package. Only one GPU was tested. Extended soak, clean checkout build, broader hardware, real controllers, physical memory recovery, dedicated performance capture, character reconstruction, arena and cinematic work remain open.
