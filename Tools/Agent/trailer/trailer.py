"""Cuts the Wendigo trailer from the recorded takes: captions and title cards drawn with Pillow, assembled with ffmpeg."""
import os, subprocess, sys
from PIL import Image, ImageDraw, ImageFont, ImageFilter
import imageio_ffmpeg

FF = imageio_ffmpeg.get_ffmpeg_exe()
HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
REC = os.path.join(ROOT, "Builds", "Trailer", "takes")      # RecordStart.cs writes TAKE.mp4 here: rename each take
OUT = os.path.join(ROOT, "Builds", "Trailer", "build")
os.makedirs(OUT, exist_ok=True)
PROJ = ROOT.replace(os.sep, "/") + "/"
FONT = PROJ + "Assets/Fonts/germania-one/GermaniaOne-Regular.ttf"
SFX = PROJ + "Assets/Audio/SFX/"
MUSIC = PROJ + "Assets/Audio/Music/Wendogo OST Ecran Titre - Miv V1.wav"
W, H, FPS = 1080, 1920, 30


def font(size): return ImageFont.truetype(FONT, size)


def wrap(draw, text, f, maxw):
    words, lines, cur = text.split(), [], ""
    for w in words:
        t = (cur + " " + w).strip()
        if draw.textlength(t, font=f) <= maxw: cur = t
        else: lines.append(cur); cur = w
    if cur: lines.append(cur)
    return lines


def caption_png(text, path, y=300, size=92, color=(255, 255, 255)):
    """Transparent overlay: big outlined caption on a soft dark band."""
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    f = font(size)
    lines = wrap(d, text, f, W - 60)
    lh = int(size * 1.08)
    top = y - lh * len(lines) // 2
    band = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    bd = ImageDraw.Draw(band)
    bd.rectangle([0, top - 40, W, top + lh * len(lines) + 40], fill=(10, 8, 6, 150))
    band = band.filter(ImageFilter.GaussianBlur(18))
    im = Image.alpha_composite(band, im)
    d = ImageDraw.Draw(im)
    for i, ln in enumerate(lines):
        tw = d.textlength(ln, font=f)
        d.text(((W - tw) / 2, top + i * lh), ln, font=f, fill=color, stroke_width=7, stroke_fill=(0, 0, 0))
    im.save(path)


def card_png(path, lines, art=None, logo=None, sub=None):
    """Full-screen title card on the game's dark green."""
    im = Image.new("RGB", (W, H), (14, 20, 10))
    g = Image.new("L", (W, H), 0)
    ImageDraw.Draw(g).ellipse([-300, 300, W + 300, H - 200], fill=110)
    g = g.filter(ImageFilter.GaussianBlur(160))
    im = Image.composite(Image.new("RGB", (W, H), (40, 58, 28)), im, g)
    d = ImageDraw.Draw(im)
    y = 330
    if logo:
        lg = Image.open(logo).convert("RGBA")
        lg.thumbnail((940, 700))
        im.paste(lg, ((W - lg.width) // 2, 520), lg)
        y = 520 + lg.height + 90
    if art:
        a = Image.open(art).convert("RGBA")
        a.thumbnail((900, 900))
        im.paste(a, ((W - a.width) // 2, 760), a)
    for text, size, color in lines:
        f = font(size)
        for ln in wrap(d, text, f, W - 120):
            tw = d.textlength(ln, font=f)
            d.text(((W - tw) / 2, y), ln, font=f, fill=color, stroke_width=6, stroke_fill=(0, 0, 0))
            y += int(size * 1.12)
        y += 26
    if sub:
        f = font(54)
        tw = d.textlength(sub, font=f)
        d.text(((W - tw) / 2, H - 260), sub, font=f, fill=(200, 220, 180), stroke_width=4, stroke_fill=(0, 0, 0))
    im.save(path)


RED = (235, 70, 60)
GOLD = (245, 205, 90)
WHITE = (255, 255, 255)
# (kind, source or png, start, end, caption, sfx list [(file, offset, volume)])
# Times are seconds in the takes recorded on 2026-12-12 (menu.mp4 = lobby + intro film, match.mp4 = a full match).
# Those takes are not in git (120 MB): after recording new ones, pick new times from a contact sheet.
SHOTS = [
    ("clip", "menu.mp4", 23.5, 26.0, None, []),
    ("card", "c_hook", 0, 2.4, None, [("WENDIGO - WENDIGO SE DEPLACE .wav", 0.2, 0.9)]),
    ("clip", "match.mp4", 6.6, 10.4, "Everyone has a secret role", []),
    ("clip", "match.mp4", 63.0, 67.2, "By day, play your cards and survive together", [("WENDIGO - JOUER UNE CARTE.wav", 0.1, 0.7)]),
    ("clip", "match.mp4", 87.8, 89.9, "Finish the ritual to win", [("WENDIGO - FARM BOIS.wav", 0.3, 0.9)]),
    ("clip", "match.mp4", 44.6, 47.6, "But when night falls...", [("WENDIGO - TRANSITION JOUR NUIT.wav", 0.6, 1.0)]),
    ("clip", "match.mp4", 52.4, 55.4, "...cards are played in secret", [("WENDIGO - POSER CARTE FACE CACHE.wav", 0.6, 0.9)]),
    ("clip", "match.mp4", 84.0, 86.9, "...and the Wendigo hunts", [("WENDIGO - ATTACK WENDIGO 1.wav", 1.2, 1.0), ("WENDIGO - SURVIVANT DOULEUR 2.wav", 1.5, 0.8)]),
    ("clip", "match.mp4", 57.0, 59.6, "Vote. Bluff. Accuse.", [("WENDIGO - LANCEMENT DU VOTE.wav", 0.0, 0.6)]),
    ("clip", "match.mp4", 60.0, 61.6, None, [("WENDIGO - RESULTAT VOTE .wav", 0.0, 0.8)]),
    ("clip", "match.mp4", 77.0, 78.4, None, [("WENDIGO - SOIN.wav", 0.2, 0.7)]),
    ("clip", "match.mp4", 96.4, 98.4, "Trust no one", [("WENDIGO - SURVIVANT DOULEUR 3.wav", 0.3, 0.8)]),
    ("clip", "match.mp4", 101.6, 105.8, "Who was the Wendigo?", [("WENDIGO - ACTIVATION PIEGE.wav", 0.0, 0.6)]),
    ("card", "c_end", 0, 5.2, None, []),
]


def run(args):
    r = subprocess.run([FF, "-hide_banner", "-loglevel", "error", "-y"] + args, capture_output=True, text=True)
    if r.returncode: print(r.stderr); sys.exit(1)


card_png(os.path.join(OUT, "c_hook.png"), [("4 players.", 120, WHITE), ("1 hidden monster.", 120, RED)],
         art=PROJ + "Assets/Art/Game Logo/Wendogo_Without_Background.png")
card_png(os.path.join(OUT, "c_end.png"), [("Online social deduction", 70, WHITE), ("for 4 players", 70, WHITE)],
         logo=PROJ + "Assets/Art/Game Logo/Logo Wendogo.png", sub="Android  ·  itch.io")

parts, t, sfx_events = [], 0.0, []
for i, (kind, src, a, b, cap, sfx) in enumerate(SHOTS):
    dur = b - a
    part = os.path.join(OUT, f"part{i:02d}.mp4")
    vf_tail = f"fps={FPS},format=yuv420p"
    if kind == "card":
        fade = f",fade=t=in:st=0:d=0.35,fade=t=out:st={dur - 0.35:.2f}:d=0.35"
        run(["-loop", "1", "-t", f"{dur}", "-i", os.path.join(OUT, src + ".png"),
             "-vf", f"scale='{W}*(1+0.05*t/{dur})':-1:eval=frame,crop={W}:{H},{vf_tail}{fade}",
             "-an", "-c:v", "libx264", "-preset", "medium", "-crf", "18", part])
    else:
        inputs = ["-ss", f"{a}", "-t", f"{dur}", "-i", os.path.join(REC, src)]
        vf = f"[0:v]scale={W}:{H},setsar=1[v0]"
        if cap:
            png = os.path.join(OUT, f"cap{i:02d}.png")
            caption_png(cap, png, **({"y": 1590, "size": 84} if cap.startswith("Who was") else {}))
            inputs += ["-loop", "1", "-t", f"{dur}", "-i", png]
            vf += f";[1:v]format=rgba,fade=t=in:st=0:d=0.25:alpha=1[c];[v0][c]overlay=0:0[v1];[v1]{vf_tail}[v]"
        else:
            vf += f";[v0]{vf_tail}[v]"
        run(inputs + ["-filter_complex", vf, "-map", "[v]", "-an", "-c:v", "libx264", "-preset", "medium", "-crf", "18", part])
    for f, off, vol in sfx: sfx_events.append((SFX + f, t + off, vol))
    parts.append(part); t += dur

total = t
listing = os.path.join(OUT, "parts.txt")
open(listing, "w").write("".join(f"file '{p.replace(os.sep, '/')}'\n" for p in parts))
video = os.path.join(OUT, "video.mp4")
run(["-f", "concat", "-safe", "0", "-i", listing, "-c", "copy", video])

# Audio: the title theme as the bed, the game's own sound effects on the cuts.
args = ["-i", video, "-i", MUSIC]
filt = [f"[1:a]atrim=0:{total:.2f},asetpts=PTS-STARTPTS,volume=0.75,afade=t=in:st=0:d=0.8,afade=t=out:st={total - 2.2:.2f}:d=2.2[m]"]
mix = ["[m]"]
for k, (f, at, vol) in enumerate(sfx_events):
    args += ["-i", f]
    filt.append(f"[{k + 2}:a]volume={vol},adelay={int(at * 1000)}|{int(at * 1000)}[s{k}]")
    mix.append(f"[s{k}]")
filt.append(f"{''.join(mix)}amix=inputs={len(mix)}:normalize=0,alimiter=limit=0.95[a]")
final = os.path.join(ROOT, "Builds", "Trailer", "Wendigo_Trailer.mp4")
run(args + ["-filter_complex", ";".join(filt), "-map", "0:v", "-map", "[a]",
            "-vf", f"fade=t=in:st=0:d=0.5,fade=t=out:st={total - 0.8:.2f}:d=0.8",
            "-c:v", "libx264", "-preset", "slow", "-crf", "18", "-c:a", "aac", "-b:a", "192k", "-movflags", "+faststart",
            "-t", f"{total:.2f}", final])
print(f"trailer {total:.1f}s -> {final}")
