"""Builds NestPack icon assets from the hand-authored SVG render (assets/icon-1024.png).

The source icon is NOT AI-generated: it is a hand-written vector SVG (assets/icon.svg).
This script only downsamples that render into PNG/ICO frames for Windows.
"""
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
MASTER = ROOT / "assets" / "icon-1024.png"
GUI_ASSETS = ROOT / "src" / "NestPack.Gui" / "Assets"
STUB = ROOT / "src" / "NestPack.Stub"

GUI_ASSETS.mkdir(parents=True, exist_ok=True)

img = Image.open(MASTER).convert("RGBA")
assert img.size == (1024, 1024), img.size

# Window / store icon sizes
sizes = [16, 20, 24, 32, 40, 48, 64, 128, 256]
frames = [img.resize((s, s), Image.Resampling.LANCZOS) for s in sizes]
frames[-1].save(ROOT / "assets" / "icon.ico", format="ICO", sizes=[(s, s) for s in sizes], append_images=frames[:-1])
frames[-1].save(GUI_ASSETS / "app.ico", format="ICO", sizes=[(s, s) for s in sizes], append_images=frames[:-1])
frames[-1].save(STUB / "icon.ico", format="ICO", sizes=[(s, s) for s in sizes], append_images=frames[:-1])

img.resize((512, 512), Image.Resampling.LANCZOS).save(GUI_ASSETS / "app-icon.png")
img.resize((256, 256), Image.Resampling.LANCZOS).save(ROOT / "assets" / "icon.png")
(GUI_ASSETS / "app-icon.svg").write_bytes((ROOT / "assets" / "icon.svg").read_bytes())
print("built icons:", [(s, s) for s in sizes])
