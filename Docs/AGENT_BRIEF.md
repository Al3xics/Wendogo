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

## Phase 8: Netplay under bad network conditions

- Stress-test four-client matches with emulated packet loss and latency.
- There must be no disconnection, no broken mechanic and no crash. If there are, fix them, and optimize the online
  architecture for smooth netplay.

**Done when:** full matches under emulated lag and packet loss end normally in every client, with no disconnection,
broken mechanic or crash.

## Phase 9: Real online conditions (only if free)

Only if it costs nothing but tokens: once Phase 8 passes, test on a local server under real online conditions.

**Done when:** that test passed, or the report explains why it could not be run at no cost.

## Phase 10: Verify every phase

Go back over Phases 1 to 9, one at a time, and check each "Done when" again against the current project, with
evidence (test output, captures, match logs). Fix whatever no longer holds, and commit each phase's fixes separately.

**Done when:** every phase's checklist is ticked in the final report.
