# Unity art sources

Run `python ArtSource/restore.py` at the repository root with Python 3. It assembles the 12 large files from numbered parts and checks all 65 files against SHA-256 digests. It stops on local edits. Run `python ArtSource/verify.py` to check an existing copy without writing files.

| Directory | Contents |
| --- | --- |
| hair-materials | Hair atlas, swatches and generation scripts |
| hands | Left and right hand candidates and preparation scripts |
| [headforms](headforms/README.md) | Separate CDC/NIOSH mesh conversion and depth atlas verification |
| roman-gallery | Amphitheatre gallery geometry |
| roman-lighting | 4K HDR sky and lighting setup |
| skin | 4K Unity skin detail maps |
| viking-footwear | Hedeby boots and leather maps |
| viking-materials | Wool twill and linen maps |

These source assets are outside Unity's Assets folder. They do not modify the roster, shaders, prefabs or scenes automatically. Review scale, rig weights, texture import settings, clipping and performance in the target project before enabling them.

The seven original archive names, original archive hashes and included file hashes are in `sources.json`. The package notes describe the original archives. Large Blender working scenes, raw source archives, the source STL and most preview renders remain in those original archives. Some generation scripts require those inputs. See each package for attribution and usage details. The headform conversion has its own pinned source hash and verification command.
