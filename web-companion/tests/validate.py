from pathlib import Path
import json
import re
import subprocess
import sys

root = Path(__file__).resolve().parents[1]
html = (root / "index.html").read_text(encoding="utf-8")
required = [
    'id="file"', 'id="preview"', 'id="motion"', 'id="frames"',
    'id="fps"', 'id="strength"', 'id="play"', 'id="export"', 'id="rigOverlay"', 'id="maskStart"', 'id="maskFinish"', 'id="setPivot"', 'id="undoRig"', 'id="exportRig"', 'spritemotion.project', 'coordinate_units:\'source_pixels\'',
    "URL.createObjectURL", "imageSmoothingEnabled=false",
    "toBlob", "spritemotion-", 'rel="manifest"',
    'navigator.serviceWorker.register("./sw.js")'
]
missing = [item for item in required if item not in html]
if missing:
    raise SystemExit("Missing browser companion features: " + ", ".join(missing))
manifest = json.loads((root / "manifest.webmanifest").read_text(encoding="utf-8"))
if manifest.get("display") != "standalone" or not manifest.get("start_url"):
    raise SystemExit("PWA manifest must define standalone display and start_url")
if not (root / "icon.svg").is_file():
    raise SystemExit("PWA icon is missing")
scripts = re.findall(r"<script>(.*?)</script>", html, flags=re.S)
if len(scripts) != 1:
    raise SystemExit(f"Expected one inline script, found {len(scripts)}")
for name, source in [("page script", scripts[0]), ("service worker", (root / "sw.js").read_text(encoding="utf-8"))]:
    check = subprocess.run(
        ["node", "--check", "-"],
        input=source,
        text=True,
        capture_output=True,
    )
    if check.returncode:
        sys.stderr.write(f"{name} syntax check failed:\\n{check.stderr}")
        raise SystemExit(check.returncode)
print("PASS: local image handling, PNG export, PWA manifest, service worker, and JavaScript syntax")
