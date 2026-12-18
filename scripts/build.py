from pathlib import Path
import hashlib
import json
import re
import shutil
import zipfile

package = Path("Packages/com.ksyusha.nevermore")
manifest = json.loads((package / "package.json").read_text())
version = manifest["version"]
if not re.fullmatch(r"(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)(?:-[a-zA-Z0-9.-]+)?", version):
    raise ValueError("Invalid package version")
assert manifest["name"] == "com.ksyusha.nevermore"
asm = json.loads((package / "Editor/Nevermore.Editor.asmdef").read_text())
assert asm["includePlatforms"] == ["Editor"]
output = Path("dist")
output.mkdir(exist_ok=True)
zipname = f'{manifest["name"]}-{version}.zip'
archive = output / zipname
with zipfile.ZipFile(archive, "w", compression=zipfile.ZIP_DEFLATED) as z:
    for file in sorted(package.rglob("*")):
        if file.is_file():
            z.write(file, file.relative_to(package).as_posix())
with zipfile.ZipFile(archive) as z:
    assert "package.json" in z.namelist()
    assert z.testzip() is None
    assert len([n for n in z.namelist() if n.endswith(".svg")]) >= 45
manifest["url"] = f'https://github.com/y2kbeatzz-dot/Nevermore/releases/download/v{version}/{zipname}'
manifest["zipSHA256"] = hashlib.sha256(archive.read_bytes()).hexdigest()
(output / "package.json").write_text(json.dumps(manifest, indent=2) + "\n")
print(f"Built {archive} ({archive.stat().st_size} bytes)")
