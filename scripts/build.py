from pathlib import Path
import hashlib
import json
import re
import shutil
import zipfile
import xml.etree.ElementTree as ET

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
    svgs = [n for n in z.namelist() if n.endswith(".svg")]
    assert len(svgs) >= 240, f"Expected 240 artwork files, found {len(svgs)}"
    geometry = set()
    for name in svgs:
        root = ET.fromstring(z.read(name))
        lines = tuple(e.attrib["points"] for e in root.iter() if e.tag.endswith("polyline"))
        assert lines, f"Artwork missing geometry: {name}"
        geometry.add(lines)
    assert len(geometry) >= 240, f"Only {len(geometry)} distinct vector geometries"
    source = z.read("Editor/Themes.cs").decode()
    assert len(re.findall(r'new Theme \{name=', source)) >= 42
    for file in ("Backdrop.cs", "WorkspaceSettings.cs", "ScopedIMGUI.cs", "UiToolkitStyling.cs", "MediaAssets.cs", "PanelEffects.cs", "ThemeBundle.cs", "EditorStyling.cs", "Studio.cs"):
        assert "Editor/" + file in z.namelist()
        assert "Editor/" + file + ".meta" in z.namelist()
    print(f"Verified {len(geometry)} distinct vector drawings and 42+ theme palettes")
manifest["url"] = f'https://github.com/y2kbeatzz-dot/Nevermore/releases/download/v{version}/{zipname}'
manifest["zipSHA256"] = hashlib.sha256(archive.read_bytes()).hexdigest()
(output / "package.json").write_text(json.dumps(manifest, indent=2) + "\n")
print(f"Built {archive} ({archive.stat().st_size} bytes)")
