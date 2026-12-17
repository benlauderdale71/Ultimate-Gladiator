"""Bundle the built Windows launcher and desktop game with Python 3.8+."""

from hashlib import sha256
from pathlib import Path
from tempfile import NamedTemporaryFile
from zipfile import ZIP_DEFLATED, ZIP_STORED, ZipFile

TEN = Path(__file__).resolve().parent
ROOT = TEN.parents[1]
DIST = TEN / "windows" / "dist"
OUTPUT = ROOT / "outputs" / "Gladiators-Bloodlines-of-War-v0.10-Windows-x64.zip"
README = """Gladiators: Bloodlines of War   /   v0.10   /   Windows x64

Extract the entire ZIP. Keep both executables beside the Game folder.
Open Gladiators - Bloodlines of War.exe for portable play.
Install.exe is optional.
See Windows.txt for requirements and removal instructions.

Choose a fighter with the arrow keys. Q changes your opponent.
V opens the Armory. Z changes zoom, N changes lighting and Esc returns.
Press Enter to fight or T to practice. L slows practice to half speed.
Move with Left and Right, dash with Up, guard with Down and jump with Space.
A, S and D attack. E fires a ranged attack and F uses special meter.
O changes graphics quality. H cycles Gore, Blood and Clean.
Graphic combat effects are on by default.

The data used in this project was obtained from mocap.cs.cmu.edu.
The database was created with funding from NSF EIA-0196217.
Classic face materials adapt MakeHuman Community CC0 Skins 01 and 02 by
MargaretToigo, Mindfront, rehmanpolanski, callharvey3d, OnlyTheGhosts
and CutOff3D. Meshy generated the fighter models and guardian lion.
The Three.js license is included in LICENSE.txt.
"""


def inventory():
    files = {name: DIST / name for name in
             ("Gladiators - Bloodlines of War.exe", "Install.exe", "Windows.txt")}
    files["LICENSE.txt"] = ROOT / "Three-LICENSE.txt"
    files["Game/index.html"] = TEN / "Game" / "index.html"
    for fighter in range(20):
        for suffix in ("a.jpg", "n.webp", "r.png"):
            name = f"Game/assets/{fighter}{suffix}"
            files[name] = TEN / name
    return files


def main():
    files = inventory()
    for name, path in files.items():
        if not path.is_file() or not path.stat().st_size:
            raise SystemExit(f"Missing or empty build input: {path}")
    if b"const desktopAssets10=true;" not in files["Game/index.html"].read_bytes():
        raise SystemExit("Rebuild Game/index.html with PC10=1 before packaging.")

    OUTPUT.parent.mkdir(parents=True, exist_ok=True)
    with NamedTemporaryFile(dir=OUTPUT.parent, delete=False) as tmp:
        pending = Path(tmp.name)
    try:
        with ZipFile(pending, "w", compression=ZIP_DEFLATED, compresslevel=2) as archive:
            archive.writestr("README.txt", README.replace("\n", "\r\n"))
            for name, path in files.items():
                method = ZIP_STORED if name.startswith("Game/assets/") else ZIP_DEFLATED
                archive.write(path, name, compress_type=method)
        with ZipFile(pending) as archive:
            bad = archive.testzip()
            if bad or len(archive.infolist()) != len(files) + 1:
                raise SystemExit(f"Archive verification failed: {bad or 'file count'}")
        digest = sha256()
        with pending.open("rb") as stream:
            for chunk in iter(lambda: stream.read(1024 * 1024), b""):
                digest.update(chunk)
        pending.replace(OUTPUT)
        print(f"{OUTPUT}  {OUTPUT.stat().st_size} bytes  SHA-256 {digest.hexdigest()}")
    finally:
        pending.unlink(missing_ok=True)


if __name__ == "__main__":
    main()
