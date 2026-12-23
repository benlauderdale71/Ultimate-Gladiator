# Art source archives

Run `node ArtPackages/restore.cjs` from the repository root. It checks each archive against its SHA-256 digest and restores the seven original ZIPs to `outputs/ArtPackages` and the large review page to `Unity/Warrior-HD-Review.html`. Existing files are preserved. Use `--check` to verify without writing.

The original archives are split into 48 MB parts for GitHub. The manifest includes the source notes, credits and import guidance. These are authoring assets. They are kept outside Unity's runtime asset directory so reference meshes, Blender files and alternate materials do not replace working rigs or ship in the player.
