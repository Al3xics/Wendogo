# Agent tools

Scripts Claude Code used to test, record and document Wendigo from the command line, kept so the next sessions
(roadmap work: bots, reconnection, new cards…) start with them. Nothing here is part of the game build; Unity ignores
this folder (it is outside `Assets`).

The scripts were written for Git Bash on Windows and need:
- the `unity` CLI, with the project open in the Editor and the `com.unity.pipeline` package (see CLAUDE.md);
- Python with `pymupdf`, `Pillow` and `imageio-ffmpeg`, only for `gdd/` and `trailer/`.

Filled-in templates go to `.gen/` (gitignored).

## Playing a 4-player match with bots (netplay tests, footage)

Each player is an Editor: the main Editor plus 3 Multiplayer Play Mode clones. Before you start:
- Switch to the Windows build target (MPPM clones don't render with Android active).
- Close other apps: four Editors need ~14 GB of RAM.
- Run the long scripts in the foreground, in chunks (`timeout 540 ...`): background shells get stopped under memory pressure.

**Quick route (skips the lobby, direct 127.0.0.1:7777):**
```bash
Tools/Agent/autoconnect.sh on                       # the open scene must be Game Martin UI
unity command --project-path . editor.playmode set_active_scenario --path Assets/Settings/PlayMode/4Players.asset
unity command --project-path . editor.playmode start_scenario
Tools/Agent/host.sh state                           # wait until it prints "Turn ..." (players connect, roles dealt)
Tools/Agent/mapseats.sh                             # which Editor plays which seat
timeout 540 bash Tools/Agent/play-match.sh          # repeat until it prints FINAL ... Over
Tools/Agent/autoconnect.sh off                      # never commit the scene with autoConnect on
```

**Real route (lobby, Relay, names):** use scenario `4PlayersMenu`, then:
```bash
Tools/Agent/menu.sh 0 "host Maya Campfire"; Tools/Agent/menu.sh 0 state   # prints the session code
Tools/Agent/menu.sh 1 "join Leo CODE"     # same for instances 2 and 3
Tools/Agent/menu.sh N ready               # on every instance; then: menu.sh 0 start
```
Unity Services' WebSocket fails when an antivirus scans HTTPS (Avast Web Shield): session creation then fails with
"connection lost while attempting to subscribe".

| Script | What it does |
|---|---|
| `host.sh "<cmd>"` | On the host's `Match`: `state` (one line, parsed by play-match.sh), `detail` (every hand and role), `inject <seat> <CardKind>`, `setres <seat> <food> <wood>`, `slow <seconds>` (timers). |
| `act.sh <seat> "<cmd>\|<cmd>"` | Plays as a seat through its real UI (`cs/Act.cs`): `play <Kind> [target/args]`, `discard <Kind>`, `draw a\|r`, `end`, `vote <seat>`, `attack <seat>`, `decoy <food> <wood>`, `auto [Kind]` (simple policy), `refill`, `cancel`, `popup`. Waits for the host's answer like a player would. |
| `mapseats.sh` | Writes the seat → Editor table that act.sh uses. Run it after each match start. |
| `views.sh` | Prints every Editor's own snapshot. Use it to check night secrecy: a player sees only their own actions. |
| `menu.sh <inst> "<cmd>"` | Drives the lobby: `host`, `join`, `ready`, `start`, `state`. Instance 0 = main Editor, 1–3 = clones. |
| `netsim.sh <inst> "<ms> <jitter> <loss%>"` | Emulates a bad network on one Editor (Multiplayer Tools NetworkSimulator). Run it on every instance before the session starts. |
| `autoconnect.sh on\|off` | Toggles `AutoSessionBootstrapper.autoConnect` in the open game scene, then saves it. |
| `gv.sh W H [inst]`, `cap.sh W H name` | Sets the Game view size; captures it to `Builds/Captures`. Responsive checks: 1080×1920, 1080×2340, 1536×2048. |
| `dismiss-dialog.ps1` | Clicks a button in a modal of an Editor process, e.g. `-ProcId <main Editor pid> -TitleLike "*unexpectedly stopped*" -Button No` after closing clones by force. Such modals block every CLI command. |

`play-match.sh` gives each turn's player a different card kind (`KINDS`), so a single match plays every card.
- The Wendigo plays a decoy on Night 2.
- Survivors vote for the lowest other seat.
- From Day 4 the survivors complete the ritual.

Change those lines to steer a test toward another ending.

## Recording footage and cutting the trailer

```bash
unity command --project-path . package add --name com.unity.recorder@5.1.8 --confirm true --wait true   # temporary
# enter Play mode (or start a scenario), then:
Tools/Agent/record.sh start      # Game view 1080x1920, 30 fps, audio -> Builds/Trailer/takes/TAKE.mp4
Tools/Agent/record.sh stop       # rename TAKE.mp4 (menu.mp4, match.mp4...) before the next take
unity command --project-path . package remove --name com.unity.recorder --confirm true --wait true
python Tools/Agent/trailer/trailer.py   # -> Builds/Trailer/Wendigo_Trailer.mp4
```
- `trailer.py` holds the shot list (`SHOTS`: take, in/out seconds, caption, game sound effects). Captions and the title and end cards are drawn with the game's font (Germania One); the title-screen music plays under everything.
- The times in `SHOTS` are for the December 2026 takes, which are not in git: pick new times from a contact sheet of the new takes.
- Set the host to English first (`Wendogo.Loc.SetLanguage("en")` with `script eval`).
- With 4 Editors running, the recorder slows game time to keep every frame. Gameplay looks smooth, but videos and anything on real time (the intro film) come out cut.
- The finished trailer is in `Docs/Trailer/`.

## GDD translation and roadmap pages (`gdd/`)

How `Docs/GDD_Wendigo_EN.pdf` was made from the French `Docs/GDD_Wendigo.pdf`. Every step keeps the pictures and the layout:

```bash
python Tools/Agent/gdd/extract.py Docs/GDD_Wendigo.pdf units.json      # text units: paragraphs, cells, lines
#   translate units.json -> translations_en.json  ({"unit id": "English html"}; the ones used are committed)
python Tools/Agent/gdd/apply.py Docs/GDD_Wendigo.pdf Tools/Agent/gdd/units.json Tools/Agent/gdd/translations_en.json body.pdf
python Tools/Agent/gdd/roadmap.py body.pdf full.pdf                   # appends the 8 roadmap pages
python Tools/Agent/gdd/compress.py full.pdf Docs/GDD_Wendigo_EN.pdf   # font subsetting: ~340 MB -> ~10 MB
python Tools/Agent/gdd/to_text.py Docs/GDD_Wendigo_EN.pdf Docs/GDD_Wendigo_EN.md "Wendigo — Game Design Document (English, text only)"
```
- `apply.py` and `roadmap.py` use the Windows fonts the deck was made with (Calibri, Berlin Sans FB Demi, Arial, Times New Roman).
- To change the roadmap pages, edit the lists in `roadmap.py` (priorities, phases, milestones, risks) and run the last three steps.
- Keep `Docs/ROADMAP.md` in step: it is the working copy.
- `Docs/GDD_Wendigo_FR.md` and `Docs/GDD_Wendigo_EN.md` are the text of each PDF, page by page, for searching.
