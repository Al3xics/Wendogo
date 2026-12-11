# Agent brief: make Wendigo publishable

## Context

Wendigo started as a student project. The game design is good, but the technical side failed. Your job is to make the game playable online exactly as the Game Design Document planned, so it can be published. The codebase must end up well-architected and scalable.

- **The GDD is the source of truth:** `Docs/GDD_Wendigo.pdf` (a large PDF; read it in page ranges).
- **Engine:** the project was just upgraded from Unity 6000.0.34f1 to Unity 6.7 (6000.7.0f1).

## How to work

- Work fully autonomously until every phase below is done or you are stopped. Don't ask questions, and don't stop between phases.
- You may use Python, the Unity CLI (all of it), and open and close the Unity Editor yourself.
- Work on a git branch, and commit at the end of each phase, with a message naming the phase.
- Before Phase 1, study the whole project: source code, assets, and `Docs/`. Don't change anything until you know what you are working with.

## Phase 1: Write CLAUDE.md

Write a `CLAUDE.md` at the project root, in the format best suited to being read at the start of every Claude Code session: short, specific to this project, and limited to what can't be quickly learned from the code. Cover architecture, conventions, how to build, run and test, and where the GDD lives. Keep it up to date as later phases change the project.

## Phase 2: Fix the Unity 6.7 upgrade

Fix everything that broke or was lost in the upgrade to Unity 6.7, and anything else that stops the game from being played.

**Done when:** the project compiles, and the game can be started and played.

## Phase 3: Make the technical foundation solid

At the end of Phase 2 the console should be clean, but the technical foundation will still be shaky. Now make it solid.

- **The GDD is your bible.** If something doesn't work the way the GDD describes, it is broken.
- If the GDD doesn't specify some detail of implementation, infer it from how the game currently works.
- You are free to re-architect, rework and refactor anything in the codebase, to make the game as technically stable and up to industry standards as possible.
- Besides your own judgment, use tools such as Unity Project Auditor.

**Done when:**
- The Unity console shows 0 errors and 0 warnings after a full recompile and a play session.
- Project Auditor reports no critical issues in project code.
- A full online match with two clients has been played from start to finish, and every rule in the GDD has been checked off against what happened in it.
- No known bugs remain.

## Phase 4: Polish the use of assets

Much was left unfinished. The biggest complaint was that the game didn't give the player enough signs and feedback.

- Finish any asset work that was left incomplete.
- You may create VFX and UI animations and tweening.
- You may not create any other visual asset of your own unless a team member already started it.
- You may change how existing assets are used, and fix any that are used badly.

**Done when:** every player action and game event the GDD describes gives the player clear visual feedback, and no unfinished asset is left in use.

## Phase 5: Professional UX and English localization

Added by the project owner during Phase 4.

- **UX:** reach a professional level of UX and game feel. Playing a card must be easy and forgiving, and a player
  must always understand what is happening, on other players' turns as much as on their own.
- **English localization:** the game must be fully playable in English as well as French.
  - Every text in the UI that can be edited in Unity is in English when English is selected.
  - Every French voice line has English subtitles.
  - Cards: at the minimum, every card's effect has an English translation.
  - The player switches between English and French with an option in the menu, and the change is instant.

**Done when:** a match can be played start to finish in English and in French, switching language changes every
text at once, and the UX goals above are met.

Fixes asked for by the project owner during Phase 5, part of it: the English card-effect text over the card art
must be laid out cleanly; characters must never cover the cards revealed by Divination (or any panel); the losers
must not show and animate on the Wendigo's win screen.

## Phase 6: Responsive UI

Added by the project owner after Phase 5.

- The UI fits every phone and tablet in portrait. The reference device is the Samsung Galaxy S26 (about 1080 x 2340,
  19.5:9); the more screen shapes look right (9:16 to 9:21 phones, foldables, 3:4 tablets), the better.
- Anchors, layout and architecture may be reworked; R3 (installed by the owner) may be used where it helps.
- **No stretched art:** never stretch an asset out of its proportions to fill a screen. Fill extra space with assets
  the project already has (repeat, mirror or extend them) instead.
- UI stays clear of camera cutouts and the gesture bar (safe area).
- Characters stand on the ground (on their shadows), whatever their art and whichever panel they are in.

**Done when:** at 9:16, Galaxy S26 (19.5:9), 9:21, a foldable and a 3:4 tablet, every screen (menu, board, every
picker and panel, end screen) shows everything, nothing overlaps or is cut off, and no art is distorted by the
screen shape.

**Status (done):** checked at 1080x1920, 1080x2340 (S26), 1536x2048 (3:4), 1812x2176 (foldable) and 2000x2000 with
captures and an audit listing every image whose shape differs from 9:16. Game board, every picker and panel, end
screen, menu, lobby forms, card gallery and intro film fit; the only screen-dependent stretch left is on flat
colour panels (grey board, gallery cream panels, dim overlays), which have no shape to distort. Characters stand on
their shadows. The gallery's empty slot (the "Échange" card, not in the GDD) is closed up.

## Phase 7: Real four-player test from the main menu

- The local four-player emulation (Multiplayer Play Mode) must render and work in every client, not just the host.
- Play a full match with four clients starting from the main menu, through the real flow (session code, Relay), with
  each player under a unique name (not "Player 2", ...).

**Done when:** that match was played to the end, every mechanic worked in every client, and each GDD rule was checked
off in a list.

**Status (done, 2026-12-11):** MPPM scenario `4PlayersMenu` (Windows target), real flow: Aube created session
"Veillee" (Relay code 7LFR6P), Brume, Cendre and Dune joined by code, all ready, host started. All four clients
rendered the board, each with its own seat and hand; the match was driven through each client's UI (every GDD card
given once to the player whose turn it was) and ended Day 7, Wendigo (Brume) wins by TimeOut, with the right end
screen in all four (survivors "Échec complet...", Wendigo "Massacre réussi !"). No exception in any instance; the
host rejected only invalid harness requests. Fixed on the way: the host's sky stayed on the moon on Day 1 (a slow
frame cut the day transition: animations now end on their last frame, and the sky follows the snapshot's phase);
a false "copyCodeButton is missing" error in the joiners' lobby. GDD rules seen in the live match:

- [x] 4 players, 1 hidden Wendigo, roles private (survivors' snapshots never show the Wendigo seat) (p.3)
- [x] 8 HP, 5 cards (3 action + 2 resource), 2 AP, 2 free discards, hand refilled to 5 from the chosen decks (p.3-4, 14, 16)
- [x] 45 s turns, turn order, only the current player acts (p.11) — the host refused every out-of-turn request
- [x] Day then night, 6 days + 6 nights, Wendigo wins on survival (p.2, 11) — match ended Day 7, TimeOut
- [x] Night secrecy: night consequences shown at dawn (p.11-12) — Night 1-4 attacks appeared at dawn
- [x] Hunger from day 2: eat 1 food or lose 1 HP (p.10, 16) — Brume 8→7 at Day 2 dawn with no food
- [x] Wendigo attack: night only, once per night, 1 damage (p.28)
- [x] Harvest 1 and 2 (resource cards), Offering fills the ritual (p.48, 60-63) — ritual 3 food + 6 wood
- [x] Attaque Groupée: 1-min vote, most voted loses 2 HP; played at night, vote at dawn (p.41) — Aube 8→6
- [x] Soin de Groupe vote heals 2 (p.42) — Aube 4→6
- [x] Piège −1 damage (p.55) — Night 1 attack on Aube cancelled
- [x] Sacrifice takes the protected player's damage (p.54) — Night 2 attack on Aube hit Cendre
- [x] Prime de Sang, Pillage, Anti Vol, Silence, Coup d'œil, Divination, Ruse Obscure (both roles), Anti Sabotage,
      Fuite ou Combat (both roles), Bagarre, Double Ration, Bois Bonus, Motivation, Piège Détruit: each played live
      without error; exact effects asserted by `MatchTests` (35/35)
- [x] End screen and return to the menu (p.18)
- [x] Leurre (decoy) live and a survivors' win: played in both Phase 8 matches (see below).

## Phase 8: Netplay under bad network conditions

- Stress-test four-client matches with emulated packet loss and latency.
- There must be no disconnection, no broken mechanic and no crash. If there are, fix them, and optimize the online
  architecture for smooth netplay.

**Done when:** full matches under emulated lag and packet loss end normally in every client, with no disconnection,
broken mechanic or crash.

**Status (done, 2026-12-11):** real menu flow over Relay (MPPM `4PlayersMenu`), with the Multiplayer Tools
`NetworkSimulator` added at runtime to each instance's NetworkManager before the session (both directions, all four).
- Match "Rafale": Mobile 3G, 360 ms ±30 ms, 7% loss. Lobby, join by code, scene change and every turn went through.
  Ended Day 5 by the ritual (6 food + 6 wood): "Le rituel est accompli. Le Wendigo était Dune." Leurre played
  on Night 2 (one fake food), removed when the ritual was checked ("Le rituel était truqué ! 1 ressource(s) du Leurre
  disparaissent."). Group-attack votes, night attacks, hunger, a death by vote, silence and sabotage all resolved.
- Found: one client logged Unity Transport's "Receive queue is full, some packets could be dropped (128)": a lagged
  client gets packets in bursts. Fixed: `MaxPacketQueueSize` 128 -> 512 on the NetworkManager of `Menu_Refonte` and
  `Game Martin UI`. Optimized: when nothing happens the host re-sends snapshots every 3 s instead of every second
  (`MatchNetwork.idleRefreshSeconds`; clients count timers down themselves), a third of the idle traffic to resend.
- Match "Orage", after the fix, harsher: 500 ms ±50 ms, 10% loss. Ended Day 5 by the ritual again; Leurre added
  1 fake wood. No queue warning.
- Both matches: no player left (`[Match] ... left the match` never logged), all four returned to the lobby together,
  every instance's console 0 errors / 0 warnings at the end. Host rejections were only the test bots' invalid plays.
  The clones' "Scene file not found: ''" lines come from MPPM restoring their window layout at launch (no stack, before
  any project code). Four Editors need ~14 GB of RAM: run the bots in the foreground, background shells get reaped.

## Phase 9: Real online conditions (only if free)

Only if it costs nothing but tokens: once Phase 8 passes, test on a local server under real online conditions.

**Done when:** that test passed, or the report explains why it could not be run at no cost.

**Status (done, 2026-12-11):** the game has no dedicated server: the host is a player and everybody connects through
Unity Relay. Every Phase 7 and 8 match already carried all its traffic over the internet through Unity's Relay servers
(free tier), so they ran under real online conditions, plus the emulated loss of Phase 8. Measured without emulation
in a four-player lobby (session "Ciel", `UnityTransport.GetCurrentRtt`, 10 samples per client): 82-189 ms round trip,
median ~140 ms, including frame-time jitter from four Editors on one PC. Phase 8 passed at about three times that
(360-550 ms plus 7-10% loss). Not run, because not free: a hosted dedicated server (Multiplay is paid, and the game
would need a server-only mode), and phones on separate networks (needs people and devices: the owner's time).

## Phase 10: Verify every phase

Go back over Phases 1 to 9, one at a time, and check each "Done when" again against the current project, with
evidence (test output, captures, match logs). Fix whatever no longer holds, and commit each phase's fixes separately.

**Done when:** every phase's checklist is ticked in the final report.

**Status (done, 2026-12-11):** each phase checked again against the current project; fixes committed per phase.
- [x] Phase 1: `CLAUDE.md` at the root, updated with the netplay findings (traffic, packet queue, lag tests, memory).
- [x] Phase 2: full recompile clean (0 errors); the game starts from `Menu_Refonte` and three full matches were
  played today (Phases 7 and 8).
- [x] Phase 3: console 0 errors / 0 warnings after a full recompile and a play session. Fixed: the Vivox
  "Logout failed on quit" warning (our logout raced the SDK's own shutdown). Project Auditor: no Critical issue
  anywhere; no Critical or Major in project code (the 17 Major are TextMesh Pro's own built-in shaders, which render
  in URP); project code has only Moderate/Info performance hints and statics hints (domain reload is on). Online
  matches: four clients, every GDD rule checked off (Phase 7 list). Known left, outside project code: leaving Play
  mode while hosting a session logs the Multiplayer Services warning "NetworkManagerSession.StopAsync: Called after
  dispose" (the package's own quit handler, after NGO shut down); the old NGO exceptions on that exit are gone.
- [x] Phase 4: all 41 match event types give feedback. Fixed: another player's draw had none (now their panel reacts
  and the Journal says which deck; the card stays secret).
- [x] Phase 5: the UI, Cards and Subtitles tables have no empty French/English cell (220 + 50 + 80 keys); English
  captures of the game scene. Fixed: French placeholders ("Temps restant", "2 tours restant") showed in English
  before the first snapshot.
- [x] Phase 6: **Tools/Wendigo/Responsive UI** reports "nothing to change"; captures at 1080x2340 and 1536x2048.
- [x] Phases 7, 8, 9: match logs and measurements above.
