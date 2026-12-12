"""Appends the March 2027 - March 2028 roadmap to the English GDD, in the deck's own style.
usage: gdd_roadmap.py IN.pdf OUT.pdf"""
import sys
import pymupdf

IN, OUT = sys.argv[1:3]
FD = "C:/Windows/Fonts/"
DARK = (25 / 255, 37 / 255, 17 / 255)       # header bar #192511
GREEN = (75 / 255, 117 / 255, 51 / 255)     # titles #4b7533
TEXT = "#192511"
CSS = ("@font-face {font-family:cal; src:url(calibri.ttf);} @font-face {font-family:cal; src:url(calibrib.ttf); font-weight:bold;}"
       "@font-face {font-family:cal; src:url(calibrii.ttf); font-style:italic;}"
       "@font-face {font-family:cal; src:url(calibriz.ttf); font-weight:bold; font-style:italic;}"
       "@font-face {font-family:berlin; src:url(BRLNSDB.TTF);}"
       f"* {{font-family:cal; color:{TEXT}; margin:0; padding:0;}} b {{color:#192511;}} .g {{color:#4b7533;}}"
       "ul {margin:0 0 0 1.1em; padding:0;} li {margin:0 0 0.35em 0;} p {margin:0 0 0.45em 0;}"
       "h3 {font-size:20px; color:#4b7533; margin:0 0 0.3em 0;}")
ARCH = pymupdf.Archive(FD)
CAL_B = pymupdf.Font(fontfile=FD + "calibrib.ttf")
CAL_BI = pymupdf.Font(fontfile=FD + "calibriz.ttf")

src = pymupdf.open(IN)
doc = pymupdf.open(IN)
pageno = len(doc)


def box(page, rect, html, size=15, scale_low=0.6):
    spare, scale = page.insert_htmlbox(pymupdf.Rect(rect), f"<div style='font-size:{size}px'>{html}</div>", css=CSS,
                                       archive=ARCH, scale_low=scale_low)
    if spare < 0: print("  overflow on page", page.number + 1, html[:50])
    return scale


def chrome(page, title, n):
    """Header bar + green title + footer, as on every content slide of the deck."""
    page.draw_rect(pymupdf.Rect(0, 0, 960, 84), color=None, fill=DARK)
    page.insert_font(fontname="calb", fontfile=FD + "calibrib.ttf")
    page.insert_font(fontname="calz", fontfile=FD + "calibriz.ttf")
    size = min(54.1, 54.1 * 920 / CAL_B.text_length(title, 54.1))
    page.insert_text((19.2, 57.45), title, fontname="calb", fontsize=size, color=GREEN)
    page.insert_text((6.8, 528.17), "Wendigo", fontname="calz", fontsize=20.3, color=(36 / 255, 55 / 255, 25 / 255))
    num = str(n)
    page.insert_text((937.3 - CAL_B.text_length(num, 20.3), 528.15), num, fontname="calb", fontsize=20.3, color=DARK)


def content_page(title):
    global pageno
    pageno += 1
    p = doc.new_page(width=960, height=540)
    chrome(p, title, pageno)
    return p


# 1. Section divider: a copy of the "CARD INDEX" divider (page 40) with its own title.
doc.insert_pdf(src, from_page=39, to_page=39)
pageno += 1
div = doc[-1]
for b in div.get_text("dict")["blocks"]:
    if b.get("type") != 0: continue
    t = "".join(s["text"] for l in b["lines"] for s in l["spans"]).strip()
    if t and t != "Wendigo" or (t == "Wendigo" and b["bbox"][1] < 400) or t.isdigit():
        div.add_redact_annot(pymupdf.Rect(b["bbox"]) + (0.5, 0.5, -0.5, -0.5), fill=False)
div.apply_redactions(images=pymupdf.PDF_REDACT_IMAGE_NONE, graphics=pymupdf.PDF_REDACT_LINE_ART_NONE)
div.insert_font(fontname="calb", fontfile=FD + "calibrib.ttf")
div.insert_font(fontname="brl", fontfile=FD + "BRLNSDB.TTF")
t = "ROADMAP"
div.insert_text((480 - CAL_B.text_length(t, 60.1) / 2, 263.02), t, fontname="calb", fontsize=60.1, color=(0, 0, 0))
sub = "March 2027 – March 2028"
brl = pymupdf.Font(fontfile=FD + "BRLNSDB.TTF")
div.insert_text((480 - brl.text_length(sub, 26) / 2, 325), sub, fontname="brl", fontsize=26, color=(46 / 255, 72 / 255, 32 / 255))
div.insert_text((937.7 - CAL_B.text_length(str(pageno), 20.3), 528.15), str(pageno), fontname="calb", fontsize=20.3, color=GREEN)

# 2. Priorities
p = content_page("ROADMAP: PRIORITIES")
box(p, (24, 100, 936, 135), "The order follows one question: <b>what stops a player from having a good match today?</b>", 18)
prio = [
    ("1. Getting a match at all", "Wendigo needs exactly 4 players online at once, on phones whose connections drop. "
     "<b>Bots</b> that fill empty seats, <b>reconnection</b> after a drop, surviving the <b>host leaving</b>, and <b>quick match</b> "
     "come first: without them the best content goes unplayed."),
    ("2. The first match", "Hidden roles, night secrecy and 25 cards are a lot to learn. An <b>interactive tutorial</b> against bots, "
     "then a practice mode, turns curious downloads into players."),
    ("3. True localization", "The English release still shows <b>French titles and rules printed on the card art</b>. Textless art with "
     "the name and rules drawn as text fixes English for good and lets the team rebalance a card without redrawing it."),
    ("4. Stronger feedback", "Players should read the board without reading the log: a <b>dawn recap</b>, targeting arrows, a "
     "visual vote, <b>VFX and animations</b> for each card, clear turn and timer signals."),
    ("5. New mechanics", "Roles, cards and modes add depth, but only once <b>match data</b> (win rate per side, card use, match "
     "length) shows what the game needs. Before that, new rules risk breaking the balance."),
]
y = 140
for head, body in prio:
    box(p, (24, y, 936, y + 72), f"<h3>{head}</h3><p>{body}</p>", 15)
    y += 72

# 3. Overview timeline
p = content_page("ROADMAP: OVERVIEW")
months = ["MAR", "APR", "MAY", "JUN", "JUL", "AUG", "SEP", "OCT", "NOV", "DEC", "JAN", "FEB", "MAR"]
x0, x1, ty = 40, 920, 118
step = (x1 - x0) / 13
for i, m in enumerate(months):
    box(p, (x0 + i * step, ty, x0 + (i + 1) * step, ty + 20), f"<div style='text-align:center'><b>{m}</b></div>", 13)
box(p, (x0, ty - 22, x0 + 200, ty - 4), "<span class='g'><b>2027</b></span>", 14)
box(p, (x0 + 10 * step, ty - 22, x0 + 10 * step + 200, ty - 4), "<span class='g'><b>2028</b></span>", 14)
p.draw_line((x0, ty + 24), (x1, ty + 24), color=DARK, width=1.2)
phases = [
    (0, 3, "PHASE 1 · Foundations", (0.16, 0.25, 0.11), "Reconnection, host leaving, textless card art, analytics, itch.io open beta"),
    (3, 6, "PHASE 2 · Anyone can play", (0.29, 0.46, 0.20), "Bots, tutorial, quick match & invites, Google Play closed test"),
    (6, 9, "PHASE 3 · Readable & alive", (0.45, 0.60, 0.25), "Dawn recap, visual vote, VFX & animations, accessibility, Play Store launch"),
    (9, 13, "PHASE 4 · Depth & longevity", (0.62, 0.48, 0.18), "New roles & cards, 5–6 player mode, quick chat, cosmetics, v2.0"),
]
for a, b, name, col, desc in phases:
    r = pymupdf.Rect(x0 + a * step + 2, ty + 34, x0 + b * step - 2, ty + 64)
    p.draw_rect(r, color=None, fill=col, radius=0.25)
    box(p, r + (8, 7, -4, 0), f"<b style='color:#ffffff'>{name}</b>", 14)
    box(p, (r.x0 + 2, ty + 72, r.x1 - 2, ty + 160), desc, 13.5)
miles = [(3, "May 2027", "Open beta v1.1 (itch.io)"), (6, "Aug 2027", "Closed test on Google Play"),
         (9, "Nov 2027", "Google Play launch v1.5"), (13, "Mar 2028", "v2.0 “Long Night”")]
my = ty + 190
box(p, (x0, my - 6, 400, my + 14), "<span class='g'><b>Milestones</b></span>", 16)
for i, (m, when, what) in enumerate(miles):
    cx = x0 + m * step - (12 if m == 13 else 0)
    d = pymupdf.Rect(cx - 7, my + 26, cx + 7, my + 40)
    p.draw_quad(pymupdf.Quad((cx, d.y0), (d.x1, (d.y0 + d.y1) / 2), (d.x0, (d.y0 + d.y1) / 2), (cx, d.y1)), color=None, fill=GREEN)
    last = m == 13
    bx = 920 - 190 if last else cx - 95
    align = "right" if last else "center"
    box(p, (bx, my + 46, bx + 190, my + 100), f"<div style='text-align:{align}'><b>{when}</b><br/>{what}</div>", 13.5)
box(p, (x0, 420, 920, 480), "Each phase ends with a <b>public build</b>. Bots and reconnection are tested with outside players before anything "
    "else: every later test needs full matches.", 14)

# 4-7. One page per phase
detail = [
    ("PHASE 1 · MAR–MAY 2027: FOUNDATIONS",
     ["<b>Reconnection:</b> a player who drops (call, app switch, network) gets their seat back for 60 s instead of leaving the match.",
      "<b>Host leaving:</b> the match survives the host quitting (host migration, or a hosted server if the budget allows).",
      "<b>True localization:</b> textless card art; the card name and rules are drawn as text in the player's language (FR/EN). "
      "The menu card gallery uses the same cards.",
      "<b>Data:</b> crash reports and analytics events per match (winner side, day reached, cards played, quits).",
      "<b>itch.io open beta</b> (English-first APK) and a Discord server to collect feedback."],
     "Open beta v1.1 on itch.io", ["90% of started matches reach an end screen", "No crash in 95% of sessions", "50 testers from outside the team"]),
    ("PHASE 2 · JUN–AUG 2027: ANYONE CAN PLAY",
     ["<b>Bots:</b> AI players fill empty seats, so 1 to 3 humans can start a match. The rules engine is plain C#, so a bot sends the same "
      "requests as a player; three levels, and a bot Wendigo that bluffs.",
      "<b>Tutorial:</b> a guided first match against bots (play, discard, night, vote, ritual), then a free practice mode.",
      "<b>Quick match:</b> public sessions joined in one tap, invite links for friends, a rematch button at the end screen.",
      "<b>Google Play closed test:</b> new personal developer accounts must run a closed test with at least 12 testers for 14 days "
      "before going public; this phase covers it."],
     "Closed test on Google Play", ["A match starts in under 60 s", "70% of new players finish the tutorial", "Day-1 retention above 30%"]),
    ("PHASE 3 · SEP–NOV 2027: READABLE & ALIVE",
     ["<b>Dawn recap:</b> an animated summary of the night (who lost HP, ritual progress, revealed traps) instead of log lines.",
      "<b>Smarter UI:</b> targeting arrows when dragging a card, a visual vote with avatars and live counts, clear turn, timer and AP signals.",
      "<b>VFX & animations:</b> one effect per card (attack slash, heal, trap snap, sabotage), character reactions, a stronger Wendigo reveal.",
      "<b>Accessibility:</b> color-blind safe icons, text size option, haptics, subtitles for every voice line.",
      "<b>Google Play launch:</b> store page, trailer and screenshots in French and English."],
     "Google Play launch v1.5", ["Store rating of 4.2 or more", "Players can name the night's events in tests", "Average match under 20 min"]),
    ("PHASE 4 · DEC 2027–MAR 2028: DEPTH & LONGEVITY",
     ["<b>New roles</b> to prototype from the data: a Shaman (one reveal per match), a Hunter (one night kill), a Traitor helping the Wendigo.",
      "<b>New cards</b> as an expansion, and balance changes driven by the win rate per side (target 40–55% for the Wendigo).",
      "<b>5–6 player mode</b> with two Wendigos, if bots and quick match keep lobbies full.",
      "<b>Quick chat and emotes</b> for players without voice chat.",
      "<b>Cosmetics</b> (card backs, character skins) with no gameplay advantage, and a winter event, “Long Night”. iOS feasibility study."],
     "v2.0 “Long Night” update", ["Wendigo win rate within 40–55%", "Day-30 retention above 8%", "Weekly players up 50% after v2.0"]),
]
for title, items, milestone, metrics in detail:
    p = content_page(title)
    box(p, (24, 100, 600, 500), "<ul>" + "".join(f"<li>{it}</li>" for it in items) + "</ul>", 18)
    r = pymupdf.Rect(630, 104, 936, 196)
    p.draw_rect(r, color=None, fill=DARK, radius=0.08)
    box(p, r + (14, 14, -14, -10), f"<b style='color:#9bc27a'>MILESTONE</b><br/><b style='color:#ffffff; font-size:19px'>{milestone}</b>", 15)
    box(p, (634, 214, 936, 240), "<span class='g'><b>Success metrics</b></span>", 18)
    box(p, (634, 244, 936, 470), "<ul>" + "".join(f"<li>{m}</li>" for m in metrics) + "</ul>", 17)

# 8. Risks
p = content_page("ROADMAP: RISKS")
risks = [
    ("Not enough players online", "Bots fill seats (Phase 2); invites and rematch keep groups together; play-test evenings on Discord."),
    ("Mobile connections drop", "Reconnection and host leaving come first (Phase 1); network tests with lag and packet loss before every release."),
    ("Balance drifts with new cards", "No new rule without a rules test; changes driven by match data; one balance patch per month."),
    ("Scope versus team time", "Each phase ships a public build; anything late moves to the next phase rather than delaying the build."),
    ("Store requirements", "Target Android API level kept current (API 36 required since Aug 2026); closed test planned in Phase 2."),
]
y = 104
box(p, (24, y, 330, y + 24), "<span class='g'><b>Risk</b></span>", 18)
box(p, (340, y, 936, y + 24), "<span class='g'><b>Answer</b></span>", 18)
y += 34
for risk, ans in risks:
    p.draw_line((24, y - 6), (936, y - 6), color=(0.8, 0.83, 0.78), width=0.8)
    box(p, (24, y, 330, y + 62), f"<b>{risk}</b>", 16)
    box(p, (340, y, 936, y + 62), ans, 15.5)
    y += 66

doc.save(OUT, garbage=3, deflate=True)
print("pages", len(doc))
