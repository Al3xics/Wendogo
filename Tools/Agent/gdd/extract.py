"""Extracts the GDD's text as translation units.
A unit is either a paragraph (lines of one column, reflowed in its box) or a table cell / lone fragment
(kept at its own position). Bullet glyphs are left untouched in the PDF."""
import json, sys, html
import pymupdf

SRC, OUT = sys.argv[1], sys.argv[2]
BULLETS = {"•", "", "", "▪", "-", "–", "o", "§"}


def span_html(sp, main_color):
    t = sp["text"]
    bold = bool(sp["flags"] & 16) or "Bold" in sp["font"]
    ital = bool(sp["flags"] & 2) or "Italic" in sp["font"]
    s = html.escape(t)
    if ital: s = f"<i>{s}</i>"
    if bold: s = f"<b>{s}</b>"
    if sp["color"] != main_color: s = f'<span style="color:#{sp["color"]:06x}">{s}</span>'
    return s


def cells_of_line(ln):
    """Splits a line's spans where a wide horizontal gap separates them (table columns)."""
    cells, cur = [], []
    for sp in ln["spans"]:
        if not sp["text"]:
            continue
        if cur and sp["bbox"][0] - cur[-1]["bbox"][2] > 1.2 * sp["size"]:
            cells.append(cur); cur = []
        cur.append(sp)
    if cur: cells.append(cur)
    return cells


def stats(spans):
    sizes, colors, fonts = {}, {}, {}
    for sp in spans:
        n = len(sp["text"].strip()) or 1
        sizes[round(sp["size"], 1)] = sizes.get(round(sp["size"], 1), 0) + n
        colors[sp["color"]] = colors.get(sp["color"], 0) + n
        fam = sp["font"].split("+")[-1].split("-")[0].split(",")[0]
        fonts[fam] = fonts.get(fam, 0) + n
    return max(sizes, key=sizes.get), max(colors, key=colors.get), max(fonts, key=fonts.get)


def union(spans):
    r = pymupdf.Rect(spans[0]["bbox"])
    for sp in spans[1:]: r |= pymupdf.Rect(sp["bbox"])
    return [round(v, 1) for v in r]


def make_unit(uid, page, spans, lines, kind):
    size, color, font = stats(spans)
    by_line = []
    for ln in lines:
        by_line.append("".join(span_html(sp, color) for sp in ln))
    text = " ".join(l.strip() for l in by_line if l.strip())
    for a, b in (("</b> <b>", " "), ("</b><b>", ""), ("</i><i>", ""), ("</b></i> <i><b>", " ")):
        text = text.replace(a, b)
    plain = "".join(sp["text"] for sp in spans).strip()
    base = [ln[0]["origin"][1] for ln in lines]
    ends = [max(sp["bbox"][2] for sp in ln) for ln in lines]
    return {"x": round(lines[0][0]["origin"][0], 1), "base": [round(v, 2) for v in base], "ends": [round(v, 1) for v in ends],"id": uid, "page": page, "kind": kind, "bbox": union(spans), "size": size, "font": font,
            "color": f"#{color:06x}", "lines": len(lines), "src": text, "plain": plain}


doc = pymupdf.open(SRC)
units = []
for pno, page in enumerate(doc):
    d = page.get_text("dict")
    for bi, b in enumerate(d["blocks"]):
        if b.get("type") != 0:
            continue
        line_cells = [cells_of_line(ln) for ln in b["lines"]]
        line_cells = [[c for c in lc if "".join(s["text"] for s in c).strip() not in BULLETS] for lc in line_cells]
        line_cells = [lc for lc in line_cells if lc]
        if not line_cells:
            continue
        table = any(len(lc) > 1 for lc in line_cells)
        if not table:
            xs = [lc[0][0]["bbox"][0] for lc in line_cells]
            table = max(xs) - min(xs) > 25  # lines that do not share a left edge: separate fragments
        if table:
            for li, lc in enumerate(line_cells):
                for ci, cell in enumerate(lc):
                    u = make_unit(f"p{pno+1}b{bi}l{li}c{ci}", pno + 1, cell, [cell], "cell")
                    if u["plain"]: units.append(u)
        else:
            spans = [sp for lc in line_cells for sp in lc[0]]
            u = make_unit(f"p{pno+1}b{bi}", pno + 1, spans, [lc[0] for lc in line_cells], "para")
            if u["plain"]: units.append(u)
json.dump(units, open(OUT, "w", encoding="utf-8"), ensure_ascii=False, indent=0)
print(len(units), "units:", sum(u["kind"] == "para" for u in units), "paragraphs,", sum(u["kind"] == "cell" for u in units), "cells;",
      sum(len(u["src"]) for u in units), "chars")
