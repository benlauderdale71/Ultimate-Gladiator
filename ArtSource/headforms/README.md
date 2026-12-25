# Facial depth calibration

The game uses the five averaged, symmetric headforms from [CDC/NIOSH dataset RD-1013-2020-0](https://stacks.cdc.gov/view/cdc/223510), released April 16, 2020 under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/). [NIOSH describes how each average was constructed](https://archive.cdc.gov/www_cdc_gov/niosh/npptl/topics/respirators/headforms/default.html). These are population references for facial shape. They contain no performer identities, body scans, skin textures or expressions. Use of these data and links does not imply endorsement by CDC, ATSDR, HHS or the United States Government.

## Reproduction

From the project root in PowerShell, download the original CDC archive and compare the regenerated atlas byte for byte with the Unity resource. The converter reads only the five averaged STL files from the verified ZIP. The archive stays outside game assets.

```powershell
New-Item -ItemType Directory -Force Unity/Logs/FaceRelief
curl.exe --fail --location "https://data.cdc.gov/download/c2hx-eeis/application%2Fx-zip-compressed" -o Unity/Logs/FaceRelief/niosh.zip
node.exe ArtSource/headforms/BuildHeadforms.cjs --check
& ./work/unity/tests/CheckFaceRelief.ps1
& ./work/unity/tests/CheckRikishi.ps1
```

Omit `--check` to regenerate the resource. The game and managed tests use the shipped atlas offline.

| Item | SHA-256 |
| --- | --- |
| Source archive | `f8633144d49cfd64aea2305edf8244d25d32bf12af596456e00f91ae1d5c5e8b` |
| Unity/Assets/Resources/Desktop/HeadformDepth.bytes | `a28d160bcca444728639ca20cfb719d4e161f09627c4fe133def0f07b2f262ed` |

## Registration and limits

The converter projects each triangle into a half-millimetre frontal depth buffer, keeps the nearest anterior surface, and averages matching left and right samples. It uses the constructed headforms' interpupillary distances from [Zhuang, Benson and Viscusi, Table 4](https://doi.org/10.1080/00140130903581656). The models have patched eyes. Registration estimates eye height from the medial orbital depression and places the origin halfway between eye sites. That approximation limits the accuracy of any individual fit.

| Reference | Source triangles | Eye span in mm | Nose tip below registered eyes in mm at 64 mm eye spacing |
| --- | ---: | ---: | ---: |
| Small | 252,263 | 59 | 31 |
| Medium | 306,692 | 62 | 32 |
| Large | 357,482 | 71 | 29 |
| Long and narrow | 302,513 | 62 | 37 |
| Short and wide | 283,353 | 67 | 27 |

The atlas stores 5 × 65 × 136 little-endian signed 16-bit values in hundredths of a millimetre. Its 88,400 bytes cover the right half of each 64 mm eye frame at 1 mm intervals. X runs from 0 to 64 and Y from −98 to 37. The converter fills unsupported samples with −80 mm. The runtime fades out before the edge and rejects distant or missing surfaces.

At binding, the game compares nine landmark regions on each eligible fighter with all five shapes. It estimates a depth translation up to 8 mm to align the reference, then applies a much smaller depth correction to the fighter's existing facial surface. The correction leaves the eye rims, lip seam, moving jaw, and silhouette alone. Triangles at risk of folding receive a further local reduction. The correction remains in the rest pose, so sampling adds no per-frame work. A separate normal bake follows rest, exertion, breath, eyelids, recoil and gaze.

## Verification

The managed test uses game geometry and the production head refinement code. Across 40 exposed faces, 42,753 expression vertices changed by more than 0.1 mm from the calibration, with maximum change 2.111 mm. The nearest references were small for 5 fighters, medium for 3, large for 10 and short and wide for 22. No fighter selected the long and narrow form.

Six controlled expression states yielded 1,271,874 vertex comparisons. The mean angular error relative to recomputing area-weighted normals on the same deformed geometry fell from 3.3306° with frozen normals to 0.2004° with the baked changes. This measures normal tracking only. The test checks matching displacement at duplicate UV vertices and screens for projected reversals on triangles larger than 0.5 mm². It does not evaluate facial likeness, garment clearance, screen-space realism or frame rate.

Run `& ./work/unity/tests/CheckFaceRelief.ps1 -Stress` to include 32 additional mixed states per fighter with fixed random seeds. The combined 38-state run passed 8,055,202 comparisons, with mean angular error falling from 3.2671° to 0.1713°. No tested triangle exceeded the reversal threshold.
