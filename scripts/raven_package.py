"""Create an independent Unity editor package from Raven's shared source."""
from pathlib import Path
import json
import hashlib
import zipfile
import re

def build_raven(package, output, base):
    name = "com.ksyusha.raven"
    version = base["version"]
    filename = f"{name}-{version}.zip"
    manifest = dict(name=name, displayName="Raven SDK", version=version,
        unity="2022.3", author=base["author"], description="Standalone Raven creator tools. Install the matching VRChat SDK for uploads.",
        url=base["url"].rsplit("/",1)[0] + "/" + filename,
        documentationUrl=base["documentationUrl"], changelogUrl=base["changelogUrl"])
    assembly = dict(name="Ksyusha.Raven.Editor", includePlatforms=["Editor"], autoReferenced=True,
        versionDefines=[dict(name="com.ksyusha.nevermore",expression="0.5.0",define="RAVEN_BUNDLED")],
        defineConstraints=["!RAVEN_BUNDLED"])
    def metadata(path):
        guid = hashlib.sha256((name + "/" + path).encode()).hexdigest()[:32]
        return "fileFormatVersion: 2\nguid: " + guid + "\n"
    files = {"package.json":json.dumps(manifest,indent=2), "Editor.meta":metadata("Editor") + "folderAsset: yes\n",
        "Editor/Ksyusha.Raven.Editor.asmdef":json.dumps(assembly,indent=2)}
    for src in sorted((package/"Editor").glob("Raven*")):
        if src.suffix not in (".cs",".jpg"):
            continue
        path = "Editor/"+src.name
        if src.suffix == ".cs":
            code = src.read_text(encoding="utf-8")
            # Ship only standalone branches. The Nevermore assembly keeps theme integration.
            code = re.sub(r"(?ms)^#if !RAVEN_STANDALONE\n.*?^#endif\n",
                lambda m: m.group().split("#else\n",1)[1].split("#endif")[0] if "#else\n" in m.group() else "", code)
            for token in ("Store.", "Workspace.", "MidnightTools.", "com.ksyusha.nevermore/", "RAVEN_STANDALONE"):
                assert token not in code, (path,token)
            files[path] = code
        else:
            files[path] = src.read_bytes()
    for path in list(files):
        if path.startswith("Editor/"):
            files[path+".meta"] = metadata(path)
    archive = output/filename
    with zipfile.ZipFile(archive,"w",compression=zipfile.ZIP_DEFLATED) as z:
        for path,data in files.items():
            z.writestr(path,data)
    with zipfile.ZipFile(archive) as z:
        assert z.testzip() is None
        for stem in ("RavenWindow","RavenSDK","RavenPublisher","RavenStudio"):
            assert "Editor/"+stem+".cs" in z.namelist()
        assert z.read("Editor/RavenBanner.jpg").startswith(b"\xff\xd8")
        assert b"com.ksyusha.raven/Editor/RavenBanner.jpg" in z.read("Editor/RavenWindow.cs")
    manifest["zipSHA256"] = hashlib.sha256(archive.read_bytes()).hexdigest()
    (output/"raven.json").write_text(json.dumps(manifest,indent=2)+"\n")
    print("Built", archive)
