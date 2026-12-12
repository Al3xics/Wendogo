"""Writes translated units back into the GDD: removes the French text of each unit (images and drawings stay)
and writes the English in its place, same font family, size, colour and baseline (shrunk when longer).
Single lines are drawn glyph-exact at the original baseline; paragraphs are laid out in their box with the
original line spacing. usage: gdd_apply.py SRC.pdf units.json translations.json OUT.pdf [pages]"""
import json, sys, re, html
import pymupdf

SRC, UNITS, TR, OUT = sys.argv[1:5]
ONLY = set(int(p) for p in sys.argv[5].split(",")) if len(sys.argv) > 5 else None
FD = "C:/Windows/Fonts/"
FAMILIES = {  # PDF family -> css name, files (regular, bold, italic, bold italic), ascender
    "Calibri": ("calibri", ("calibri.ttf", "calibrib.ttf", "calibrii.ttf", "calibriz.ttf"), 0.75),
    "BerlinSansFBDemi": ("berlin", ("BRLNSDB.TTF",) * 4, 0.80),
    "ArialMT": ("arialx", ("arial.ttf", "arialbd.ttf", "ariali.ttf", "arialbi.ttf"), 0.905),
    "TimesNewRomanPSMT": ("timesx", ("times.ttf", "timesbd.ttf", "timesi.ttf", "timesbi.ttf"), 0.891),
}
FAMILIES["Aptos"] = FAMILIES["Calibri"]  # Aptos is not installed: Calibri is the closest
css_fonts = ""
for name, files, _ in {v[0]: v for v in FAMILIES.values()}.values():
    for f, extra in zip(files, ("", "font-weight:bold;", "font-style:italic;", "font-weight:bold; font-style:italic;")):
        css_fonts += f"@font-face {{font-family:{name}; src:url({f}); {extra}}}\n"
archive = pymupdf.Archive(FD)
font_objs = {}


def font(path):
    if path not in font_objs: font_objs[path] = pymupdf.Font(fontfile=FD + path)
    return font_objs[path]


def segments(markup):
    """(text, bold, italic, color or None) runs of the light HTML used in the units."""
    out, bold, ital, colors = [], 0, 0, []
    for tok in re.split(r"(<[^>]+>)", markup):
        if not tok: continue
        if tok.startswith("<"):
            t = tok.lower()
            if t == "<b>": bold += 1
            elif t == "</b>": bold -= 1
            elif t == "<i>": ital += 1
            elif t == "</i>": ital -= 1
            elif t.startswith("<span"):
                m = re.search(r"#([0-9a-f]{6})", t); colors.append(m.group(1) if m else None)
            elif t == "</span>": colors and colors.pop()
            continue
        out.append((html.unescape(tok), bold > 0, ital > 0, colors[-1] if colors else None))
    return out


def rgb(hexstr):
    h = hexstr.lstrip("#"); return tuple(int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))


units = json.load(open(UNITS, encoding="utf-8"))
tr = json.load(open(TR, encoding="utf-8"))
doc = pymupdf.open(SRC)
by_page = {}
for u in units:
    en = tr.get(u["id"])
    if en is None or en.strip() == u["src"].strip():
        continue  # unchanged: leave the original text alone
    by_page.setdefault(u["page"], []).append((u, en))

report, done = [], 0
for pno, items in sorted(by_page.items()):
    if ONLY and pno not in ONLY:
        continue
    page = doc[pno - 1]
    for u, en in items:
        page.add_redact_annot(pymupdf.Rect(u["bbox"]) + (0.5, 0.5, -0.5, -0.5), fill=False)
    page.apply_redactions(images=pymupdf.PDF_REDACT_IMAGE_NONE, graphics=pymupdf.PDF_REDACT_LINE_ART_NONE)
    registered = set()
    for u, en in items:
        name, files, asc = FAMILIES.get(u["font"], FAMILIES["Calibri"])
        size, r = u["size"], pymupdf.Rect(u["bbox"])
        if u["lines"] == 1:
            runs = [(t, files[(2 if i else 0) + (1 if b else 0)], c or u["color"].lstrip("#")) for t, b, i, c in segments(en)]
            runs = [(t, f, c) for t, f, c in runs if t]
            width = sum(font(f).text_length(t, size) for t, f, c in runs)
            # May grow a little past its box (never past the page margin), else shrink.
            room = min(page.rect.width - 8, r.x1 + max(0.12 * r.width, 6)) - u["x"]
            s = size * min(1.0, room / width) if width else size
            x, y = u["x"], u["base"][0]
            for t, f, c in runs:
                key = f.split(".")[0]
                if key not in registered: page.insert_font(fontname=key, fontfile=FD + f); registered.add(key)
                page.insert_text((x, y), t, fontname=key, fontsize=s, color=rgb(c))
                x += font(f).text_length(t, s)
            if s < 0.8 * size: report.append(f"{u['id']} line scale={s / size:.2f}: {html.unescape(en)[:60]}")
        else:
            gap = (u["base"][-1] - u["base"][0]) / (u["lines"] - 1)
            lh = gap / size
            justified = all(abs(e - r.x1) < 4 for e in u["ends"][:-1]) and r.width > 250
            top = u["base"][0] - ((lh - 1) / 2 + asc) * size
            box = pymupdf.Rect(r.x0, top, r.x1 + 2, r.y1 + gap)  # one spare line before shrinking
            css = css_fonts + (f"* {{font-family:{name}; font-size:{size}px; color:{u['color']}; line-height:{lh:.3f};"
                               f" margin:0; padding:0; text-align:{'justify' if justified else 'left'};}}")
            spare, scale = page.insert_htmlbox(box, f"<div>{en}</div>", css=css, archive=archive, scale_low=0.5)
            if spare < 0 or scale < 0.8: report.append(f"{u['id']} para scale={scale:.2f} spare={spare:.1f}: {html.unescape(en)[:60]}")
        done += 1
doc.save(OUT, garbage=3, deflate=True)
print(f"saved {OUT}; {done} units replaced; {len(report)} shrunk below 80% or overflowing:")
print("\n".join(report))
