from pathlib import Path
import re
import subprocess
import sys

root = Path(__file__).resolve().parents[1]
html = (root / "index.html").read_text(encoding="utf-8")
required = [
    'id="file"', 'id="preview"', 'id="motion"', 'id="frames"',
    'id="fps"', 'id="strength"', 'id="play"', 'id="export"',
    "URL.createObjectURL", "imageSmoothingEnabled=false",
    "toBlob", "spritemotion-"
]
missing = [item for item in required if item not in html]
if missing:
    raise SystemExit("Missing browser companion features: " + ", ".join(missing))
scripts = re.findall(r"<script>(.*?)</script>", html, flags=re.S)
if len(scripts) != 1:
    raise SystemExit(f"Expected one inline script, found {len(scripts)}")
check = subprocess.run(
    ["node", "--check", "-"],
    input=scripts[0],
    text=True,
    capture_output=True,
)
if check.returncode:
    sys.stderr.write(check.stderr)
    raise SystemExit(check.returncode)
print("PASS: required UI, local image handling, PNG export, and JavaScript syntax")
