# Wendigo roadmap: March 2027 – March 2028

The working copy of the roadmap in `Docs/GDD_Wendigo_EN.pdf` (pp. 64–71). The PDF is the version to show people;
this file is the one to work from: tick items, add notes, and say where each one lands in the code.
To regenerate the PDF pages after a change here, edit `Tools/Agent/gdd/roadmap.py` (see `Tools/Agent/README.md`).

## Where the game stands (December 2026, v1.0.3, versionCode 20)

- The full GDD rule set is in `Match` (plain C#, 35 rules tests in `MatchTests`), with server-authoritative 4-player online play
  (NGO 3 + Relay + Vivox voice). Netplay was tested with 4 Editors at 360 ms/7% and 500 ms/10% packet loss: both matches finished cleanly.
- French and English (Unity Localization; `Tools/Wendigo/Import Localization`), subtitles, responsive portrait UI from 9:21 to square.
- Android: signed AAB for Google Play, and an English-first APK for itch.io (`Tools/Wendigo/Android Release`).
- Trailer: `Docs/Trailer/Wendigo_Trailer.mp4` (41 s, portrait, English).
- Known gaps the roadmap answers:
  - A player who drops is out for good: `MatchNetwork.OnClientDisconnected` calls `Match.Forfeit`.
  - The host leaving ends the match.
  - Card art has French titles and rules printed on it. In English, `CardClickHandler` writes the rules over the art.
  - Analytics only records lobby and Vivox events, through `AnalyticsManager`.
  - There are no bots and no tutorial.

## Priorities

The order follows one question: **what stops a player from having a good match today?**

1. **Getting a match at all.** The game needs exactly 4 players online at once, on phones whose connections drop. Bots, reconnection,
   surviving the host leaving and quick match come first: without them the best content goes unplayed.
2. **The first match.** Hidden roles, night secrecy and 25 cards are a lot to learn: an interactive tutorial against bots, then practice.
3. **True localization.** Textless card art, with the name and rules drawn as text. This fixes English for good and allows rebalancing a card without redrawing it.
4. **Stronger feedback.** Players should read the board without reading the log: a dawn recap, targeting arrows, a visual vote, VFX and animations per card.
5. **New mechanics**, only once match data (win rate per side, card use, match length) shows what the game needs.

## Milestones

| When | Milestone |
|---|---|
| May 2027 | Open beta v1.1 on itch.io |
| Aug 2027 | Closed test on Google Play (12 testers × 14 days, required for new personal developer accounts) |
| Nov 2027 | Google Play launch v1.5 |
| Mar 2028 | v2.0 "Long Night" |

Each phase ends with a public build. Anything late moves to the next phase rather than delaying the build.

## Phase 1 · Mar–May 2027 · Foundations → open beta v1.1 (itch.io)

- [ ] **Reconnection.** A player who drops (call, app switch, network) gets their seat back for 60 s instead of leaving.
  - *Code:* `MatchNetwork.OnClientDisconnected` currently forfeits. Instead, hold the seat and pause or auto-play the turn on a timer.
  - On rejoin, map the new client id to the seat (`_seatOf`) and send a full `BuildSnapshot`. Night secrecy must hold: send only that seat's own view.
  - Add `Match` tests for a seat that is away and then back.
- [ ] **Host leaving.** The match survives the host quitting: host migration (the host serialises `Match` state), or a hosted server if the budget allows.
  - `Match` has no Unity references, so it can run in a headless server build.
- [ ] **True localization.** Textless card art: draw the card name and rules as text (`Cards` table: `card.{Kind}`, `card.{Kind}.effect`) on art without lettering.
  - Covers the hand, the showcase, `CardActions` and the menu gallery (`OpenCardUI`).
  - Needs new art from the artists: one `EffectVisual` per `CardDataSO`.
- [ ] **Data.** Crash reports, plus analytics events per match: winner side, end reason, day reached, cards played per kind, quits.
  - Send them from the host at `Stage.Over`, through `AnalyticsManager`.
  - Card IDs (`1xxx`/`2xxx`) are the analytics keys: never renumber them.
- [ ] **itch.io open beta** (English-first APK, `Build Signed APK`) and a Discord server for feedback.
- **Success metrics:** 90% of started matches reach an end screen · no crash in 95% of sessions · 50 testers from outside the team.

## Phase 2 · Jun–Aug 2027 · Anyone can play → Google Play closed test

- [ ] **Bots.** AI players fill empty seats, so 1 to 3 humans can start a match.
  - *Code:* `Match` is plain C#. A bot runs on the host and calls the same `Match` methods that `MatchNetwork`'s RPCs call (play, discard, draw, end turn, vote), from the bot's own snapshot only (no peeking).
  - Three levels, and a bot Wendigo that bluffs.
  - `Tools/Agent/play-match.sh` and `cs/Act.cs` already show which decisions a bot needs to make.
- [ ] **Tutorial.** A guided first match against bots (play, discard, night, vote, ritual), then a free practice mode.
- [ ] **Quick match.** Public sessions joined in one tap (Multiplayer Services matchmaking or session list), invite links, and a rematch button on the end screen.
- [ ] **Google Play closed test**, at least 12 testers for 14 days, before production access.
- **Success metrics:** a match starts in under 60 s · 70% of new players finish the tutorial · day-1 retention above 30%.

## Phase 3 · Sep–Nov 2027 · Readable & alive → Google Play launch v1.5

- [ ] **Dawn recap.** An animated summary of the night (who lost HP, ritual progress, revealed traps) built from the queued dawn events, instead of log lines.
- [ ] **Smarter UI.** Targeting arrows when dragging a card; a visual vote with avatars and live counts; clear turn, timer and AP signals.
- [ ] **VFX & animations.** One effect per card (attack slash, heal, trap snap, sabotage), character reactions and a stronger Wendigo reveal.
  - *Code:* `FXEventType` → `FXEventManager` assets; `BoardFeedback` tweens (LitMotion).
- [ ] **Accessibility.** Colour-blind-safe icons, a text size option, haptics, and subtitles for every voice line (`voice.*` keys).
- [ ] **Google Play launch.** Store page, trailer and screenshots in French and English.
- **Success metrics:** a store rating of 4.2 or more · in tests, players can name the night's events · average match under 20 min.

## Phase 4 · Dec 2027–Mar 2028 · Depth & longevity → v2.0 "Long Night"

- [ ] **New roles**, prototyped from the data: a Shaman (one reveal per match), a Hunter (one night kill), a Traitor helping the Wendigo.
- [ ] **New cards** as an expansion. Balance changes are driven by the win rate per side (target: 40–55% for the Wendigo).
  - *Code:* a new `CardKind` gets its rule in `Match`, a `MatchTests` test, a `CardDataSO` with a new ID, and `Cards` table keys.
- [ ] **5–6 player mode** with two Wendigos, if bots and quick match keep lobbies full. `RulesConfig` and the seat/slot mapping assume 4 today.
- [ ] **Quick chat and emotes** for players without voice chat.
- [ ] **Cosmetics** (card backs, character skins) with no gameplay advantage; a winter event, "Long Night"; an iOS feasibility study.
- **Success metrics:** Wendigo win rate within 40–55% · day-30 retention above 8% · weekly players up 50% after v2.0.

## Risks

| Risk | Answer |
|---|---|
| Not enough players online | Bots fill seats (Phase 2); invites and rematch keep groups together; play-test evenings on Discord. |
| Mobile connections drop | Reconnection and host leaving come first (Phase 1); before every release, network tests with lag and packet loss (`Tools/Agent/netsim.sh`). |
| Balance drifts with new cards | No new rule without a rules test; changes driven by match data; one balance patch per month. |
| Scope versus team time | Each phase ships a public build; anything late moves to the next phase. |
| Store requirements | Keep the target Android API level current (API 36 has been required since Aug 2026); the closed test is planned in Phase 2. |
