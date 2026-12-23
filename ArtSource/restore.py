"""Rebuild split art files next to their parts without overwriting local edits."""
import hashlib
import json
from pathlib import Path

root = Path(__file__).resolve().parent
packages = json.loads((root / "sources.json").read_text(encoding="utf-8"))
for package in packages:
    for name, digest in package["files"].items():
        target = root / package["family"] / name
        if target.exists():
            if hashlib.sha256(target.read_bytes()).hexdigest() != digest:
                raise SystemExit(f"Local file differs. Left unchanged: {target}")
            continue
        pieces = sorted(target.parent.glob(target.name + ".part[0-9][0-9]"))
        if not pieces:
            raise SystemExit(f"Missing file: {target}")
        data = b"".join(piece.read_bytes() for piece in pieces)
        if hashlib.sha256(data).hexdigest() != digest:
            raise SystemExit(f"Missing or damaged parts for {target}")
        with target.open("xb") as output:
            output.write(data)
        print("Restored", target.name)
print("Verified", sum(len(p["files"]) for p in packages), "files in", len(packages), "packages")
