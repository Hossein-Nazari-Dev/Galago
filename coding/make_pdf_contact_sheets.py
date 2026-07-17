from __future__ import annotations

import tempfile
from pathlib import Path

from PIL import Image, ImageDraw


ROOT = Path(__file__).resolve().parents[1]
SRC = Path(tempfile.gettempdir()) / "isovist_plugin_review" / "rendered"
OUT = Path(tempfile.gettempdir()) / "isovist_plugin_review" / "contacts"
OUT.mkdir(parents=True, exist_ok=True)

for pdf in sorted(ROOT.glob("*.pdf")):
    page_files = sorted((SRC / pdf.stem).glob("page-*.png"))
    if not page_files:
        continue
    thumbs = []
    for i, page_file in enumerate(page_files, 1):
        im = Image.open(page_file).convert("RGB")
        im.thumbnail((300, 400))
        tile = Image.new("RGB", (320, 440), "white")
        tile.paste(im, ((320 - im.width) // 2, 25))
        ImageDraw.Draw(tile).text((10, 5), f"Page {i}", fill="black")
        thumbs.append(tile)
    cols = 4
    rows = (len(thumbs) + cols - 1) // cols
    sheet = Image.new("RGB", (cols * 320, rows * 440), "#dddddd")
    for i, tile in enumerate(thumbs):
        sheet.paste(tile, ((i % cols) * 320, (i // cols) * 440))
    output = OUT / f"{pdf.stem}-contact.png"
    sheet.save(output)
    print(output)
