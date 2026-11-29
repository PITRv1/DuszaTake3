# -*- coding: utf-8 -*-
"""A PDF konyvjelzoibol kiolvassa a cimselek oldalszamat a tartalomjegyzekhez."""
import json
import os
import re
import sys

sys.stdout.reconfigure(encoding="utf-8", errors="replace")

import pypdfium2 as pdfium

HERE = os.path.dirname(os.path.abspath(__file__))
TMP = os.path.join(HERE, "_tmp")

pdf_path = sys.argv[1] if len(sys.argv) > 1 else os.path.join(TMP, "felhasznaloi_kezikonyv.pdf")
pdf = pdfium.PdfDocument(pdf_path)

outline = []
for entry in pdf.get_toc():
    page = entry.get_dest().get_index() + 1
    outline.append((entry.level, entry.get_title().strip(), page))

headings = []
with open(os.path.join(HERE, "build_manual.py"), encoding="utf-8") as handle:
    for line in handle:
        match = re.match(r'h([12])\("([^"]+)"\)', line.strip())
        if match:
            headings.append(re.sub(r"\s+", " ", match.group(2)).strip())

print("konyvjelzok:", len(outline), "cimsek:", len(headings))

result = {}
if len(outline) == len(headings):
    for index, (level, title, page) in enumerate(outline):
        result["sec%d" % (index + 1)] = page
        print("%-45s %d. oldal" % (headings[index], page))
else:
    pages_text = [re.sub(r"\s+", " ", page.get_textpage().get_text_range()).strip() for page in pdf]
    start = 0
    for index, text in enumerate(headings):
        needle = text.lower()
        found = None
        for page_index in range(start, len(pages_text)):
            if needle in pages_text[page_index].lower():
                found = page_index
                break
        if found is None:
            print("NEM TALALHATO:", text)
            continue
        result["sec%d" % (index + 1)] = found + 1
        start = found
        print("%-45s %d. oldal" % (text, found + 1))

with open(os.path.join(TMP, "toc_pages.json"), "w", encoding="utf-8") as handle:
    json.dump(result, handle, ensure_ascii=False, indent=1)
print("oldalak szama:", len(pdf))
