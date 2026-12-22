from pathlib import Path
import hashlib
import json
import re
import shutil
import subprocess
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
if shutil.which("dotnet"):
    subprocess.run(["python3", "scripts/check_editor_source.py"], check=True)
    subprocess.run(["python3", "scripts/check_cmtheme.py"], check=True)
else:
    print("No .NET SDK: skipping C# syntax and wallpaper-coordinate tests")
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
    for file in ("MenuCommands.cs", "NativeIcons.cs", "ProjectLabels.cs", "WallpaperSlice.cs", "Backdrop.cs", "WorkspaceSettings.cs", "ScopedIMGUI.cs", "UiToolkitStyling.cs", "MediaAssets.cs", "PanelEffects.cs", "ThemeBundle.cs", "CmThemeImport.cs", "EditorStyling.cs", "Studio.cs"):
        assert "Editor/" + file in z.namelist()
        assert "Editor/" + file + ".meta" in z.namelist()
    backdrop = z.read("Editor/Backdrop.cs").decode()
    assert not re.search(r'\bpart\.rect\s*=', backdrop), "CS1654 regression: cannot assign to a foreach particle struct"
    assert "Paint(part,new Rect(" in backdrop, "Scaled particle bounds must be passed to the painter"
    assert "WallpaperSlice.Normalize(" in backdrop and "WallpaperSlice.U(sample,u)" in backdrop
    assert "resultsGridLabel" in z.read("Editor/ProjectLabels.cs").decode()
    icons = z.read("Editor/NativeIcons.cs").decode()
    assert "postAssetIconDrawCallback" in icons and "titleContent=new GUIContent" in icons
    assert icons.index("if(folder){DrawFolderEmblem") < icons.index("EditorGUI.DrawRect(slot,fill)"), "Folder decorations must bypass the full-slot cover"
    menu = z.read("Editor/MenuCommands.cs").decode()
    studio = z.read("Editor/Studio.cs").decode()
    assert f'internal const string Version = "{version}";' in menu
    expected_menu_items = ("Theme Studio", "Theme Library", "Make Your Own Theme", "Import .cmtheme", "Import .nevermore", "Import .nevermore Folder", "Export Saved Themes", "Panel Customization",
                           "RGB Color Studio", "Wallpaper Library", "Icon Library", "Icon Assignments",
                           "Particles and Effects", "Performance", "Compatibility", "Diagnostics",
                           "Updates", "About", "Installation Status", "Emergency Disable Styling")
    declared = re.findall(r'\[MenuItem\("([^"]+)"', menu)
    assert len(declared) == len(set(declared)), "Duplicate menu items"
    for item in expected_menu_items:
        assert f"Nevermore/{item}" in declared, f"Missing top-level menu command: {item}"
    for page in re.findall(r'Studio\.OpenPage\("([^"]+)"\)', menu):
        assert f'"{page}"' in studio, f"Menu targets missing Studio page: {page}"
    all_scripts = "\n".join(z.read(n).decode() for n in z.namelist() if n.endswith(".cs"))
    assert 'MenuItem("Tools/Nevermore' not in all_scripts
    assert 'MenuItem("Window/Nevermore' not in all_scripts
    print("Verified dedicated Nevermore menu source and package version (not Unity compilation)")
    print(f"Verified {len(geometry)} distinct vector drawings and 42+ theme palettes")
manifest["url"] = f'https://github.com/y2kbeatzz-dot/Nevermore/releases/download/v{version}/{zipname}'
manifest["zipSHA256"] = hashlib.sha256(archive.read_bytes()).hexdigest()
(output / "package.json").write_text(json.dumps(manifest, indent=2) + "\n")
print(f"Built {archive} ({archive.stat().st_size} bytes)")

from raven_package import build_raven
build_raven(package,output,manifest)
