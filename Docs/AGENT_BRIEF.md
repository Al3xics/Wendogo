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
