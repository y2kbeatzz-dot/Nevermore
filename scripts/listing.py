from pathlib import Path
import json
import os
import subprocess
import tempfile

repository = os.environ.get("GITHUB_REPOSITORY", "y2kbeatzz-dot/Nevermore")
canonical = f"https://raw.githubusercontent.com/{repository}/vpm/index.json"
output = Path("listing")
output.mkdir(exist_ok=True)
# GitHub returns all releases (including prereleases); exclude drafts.
tags = subprocess.check_output(["gh","api","--paginate",f"repos/{repository}/releases","--jq",'.[] | select(.draft == false) | .tag_name'],text=True).splitlines()
versions = {}
for tag in tags:
    with tempfile.TemporaryDirectory() as tmp:
        result = subprocess.run(["gh","release","download",tag,"--repo",repository,"--pattern","package.json","--dir",tmp],capture_output=True,text=True)
        if result.returncode != 0:
            print(f"Skipping {tag}: no downloadable VPM manifest")
            continue
        manifest = json.loads((Path(tmp)/"package.json").read_text())
        if manifest.get("name") != "com.ksyusha.nevermore":
            continue
        version = manifest["version"]
        if tag != "v"+version or not manifest.get("url") or not manifest.get("zipSHA256"):
            raise ValueError(f"Invalid VPM release manifest: {tag}")
        versions[version] = manifest
if not versions:
    raise RuntimeError("No valid release manifests were found")
listing = {"name":"Nevermore by Ksyusha","id":"com.ksyusha.nevermore.repository","url":canonical,"author":"Ksyusha (Ксюша)","packages":{"com.ksyusha.nevermore":{"versions":versions}}}
(output/"index.json").write_text(json.dumps(listing,indent=2)+"\n")
(output/"index.html").write_text(Path("site/index.html").read_text())
(output/".nojekyll").touch()
print(f"Listed {len(versions)} release(s)")
