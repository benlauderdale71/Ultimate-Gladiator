"""Check the seven art packages from any working directory with Python 3."""
import hashlib
import json
from pathlib import Path

root = Path(__file__).resolve().parent
packages = json.loads((root / "sources.json").read_text(encoding="utf-8"))
failed = []
for package in packages:
    for name, digest in package["files"].items():
        path = root / package["family"] / name
        if not path.is_file() or hashlib.sha256(path.read_bytes()).hexdigest() != digest:
            failed.append(str(path))
if failed:
    raise SystemExit("Missing or modified files\n" + "\n".join(failed))
print("Verified", sum(len(p["files"]) for p in packages), "files in", len(packages), "packages")
