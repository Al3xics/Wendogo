"""Writes a PDF's text page by page as Markdown, for searching the GDD without opening the PDF.
usage: to_text.py IN.pdf OUT.md "Title" """
import re, sys
import pymupdf

IN, OUT, TITLE = sys.argv[1:4]
LIG = {"Ɵ": "ti", "Ʃ": "tt", "ﬀ": "ff", "ﬁ": "fi", "ﬂ": "fl", "ﬃ": "ffi", "ﬄ": "ffl", "‐": "-", "\u00ad": ""}
doc = pymupdf.open(IN)
out = [f"# {TITLE}", "",
       f"Text of `{IN}` page by page, for searching and quick reading. The PDF (pictures, layout) is the reference;",
       "the French original `Docs/GDD_Wendigo.pdf` is the source of truth for the rules.",
       f"Regenerate: `python Tools/Agent/gdd/to_text.py {IN} {OUT} \"{TITLE}\"`.", ""]
for i, page in enumerate(doc, 1):
    blocks = sorted((b for b in page.get_text("blocks") if b[6] == 0), key=lambda b: (round(b[1] / 6), b[0]))
    out += [f"## Page {i}", ""]
    for b in blocks:
        t = re.sub(r"\s+", " ", b[4]).strip()
        for k, v in LIG.items(): t = t.replace(k, v)
        if t and t not in ("Wendigo", str(i)): out.append(t)
    out.append("")
open(OUT, "w", encoding="utf-8").write("\n".join(out))
print(OUT, len(doc), "pages")
