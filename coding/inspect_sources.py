from __future__ import annotations

import json
import tempfile
from pathlib import Path

from pypdf import PdfReader


ROOT = Path(__file__).resolve().parents[1]
OUT = Path(tempfile.gettempdir()) / "isovist_plugin_review" / "pdfs"
OUT.mkdir(parents=True, exist_ok=True)

pdfs = sorted(ROOT.glob("*.pdf"))
summary = []
for pdf in pdfs:
    reader = PdfReader(str(pdf))
    pages = []
    for index, page in enumerate(reader.pages, start=1):
        pages.append(f"\n\n===== PAGE {index} =====\n\n{page.extract_text() or ''}")
    text_path = OUT / f"{pdf.stem}.txt"
    text_path.write_text("".join(pages), encoding="utf-8")
    summary.append(
        {
            "file": pdf.name,
            "pages": len(reader.pages),
            "metadata": {str(k): str(v) for k, v in (reader.metadata or {}).items()},
            "text_chars": sum(len(p) for p in pages),
            "text_output": str(text_path),
        }
    )

print(json.dumps(summary, ensure_ascii=False, indent=2))
