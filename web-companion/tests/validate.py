from pathlib import Path
import json
import re
import subprocess
import sys

root = Path(__file__).resolve().parents[1]
html = (root / "index.html").read_text(encoding="utf-8")
required = [
    'id="file"', 'id="preview"', 'id="motion"', 'id="frames"',
    'id="fps"', 'id="strength"', 'id="play"', 'id="export"', 'id="gifExport"', 'id="rigOverlay"', 'id="maskStart"', 'id="maskFinish"', 'id="setPivot"', 'id="undoRig"', 'id="exportRig"', 'spritemotion.project', 'coordinate_units:\'source_pixels\'', 'encodeGif', 'image/gif', 'id="openbone"', 'openbone-bridge.bundle.js', 'pickDocument', 'openDocument',
    "URL.createObjectURL", "imageSmoothingEnabled=false",
    "toBlob", "spritemotion-", 'rel="manifest"',
    'navigator.serviceWorker.register("./sw.js")'
]
missing = [item for item in required if item not in html]
if missing:
    raise SystemExit("Missing browser companion features: " + ", ".join(missing))
gif_bridge = (root / "openbone-bridge.js").read_text(encoding="utf-8")
if "from './gif-encoder.mjs'" not in gif_bridge or "export { encodeGif }" not in gif_bridge:
    raise SystemExit("GIF encoder module is not connected to the native/web bridge")
gif_module = (root / "gif-encoder.mjs").read_text(encoding="utf-8")
if "from 'gifenc'" not in gif_module or "export function encodeGif" not in gif_module:
    raise SystemExit("GIF encoder dependency or API export is missing")
package = json.loads((root.parent / "package.json").read_text(encoding="utf-8"))
if "gifenc" not in package.get("devDependencies", {}) or "build:web" not in package.get("scripts", {}) or "test:gif" not in package.get("scripts", {}):
    raise SystemExit("GIF dependency, bundle build or smoke-test script is missing")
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
native_plugin = root.parent / "native/android/src/main/java/ai/spritemotion/app/OpenBonePlugin.java"
if not native_plugin.is_file():
    raise SystemExit("Native OpenBone Capacitor plugin source is missing")
native_source = native_plugin.read_text(encoding="utf-8")
native_required = [
    '@CapacitorPlugin(name = "OpenBone")', 'pickDocument', 'openDocument',
    'setInput', 'fire', 'play', 'pause', 'resume', 'close',
    'getCanonicalFile', 'MAX_DOCUMENT_BYTES', 'MAX_IMAGE_PIXELS', 'extractProjectZip', 'MAX_ARCHIVE_BYTES', 'MAX_PROJECT_BYTES', 'MAX_ARCHIVE_ENTRIES',
    'notifyListeners("openBoneEvent"'
]
native_missing = [item for item in native_required if item not in native_source]
if native_missing:
    raise SystemExit("Missing native bridge safety/API features: " + ", ".join(native_missing))
package = json.loads((root.parent / "package.json").read_text(encoding="utf-8"))
if "build:web" not in package.get("scripts", {}) or "esbuild" not in package.get("devDependencies", {}):
    raise SystemExit("Capacitor bridge bundling script/dependency is missing")
print("PASS: browser companion, PWA shell, OpenBone bridge contract and JavaScript syntax")
