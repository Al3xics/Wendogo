# Wendigo (CardGame)

Online 4-player social-deduction card game for Android (1 hidden Wendigo vs 3 Survivors).
Unity 6.7 (6000.7.0f1), URP 2D, Netcode for GameObjects 3.x, Unity Multiplayer Services (sessions + Relay), Vivox voice.

## Source of truth

- **Game rules: `Docs/GDD_Wendigo.pdf`** (French, 63 pages, image-heavy). Its text, page by page, is in
  `Docs/GDD_Wendigo_FR.md`: search that first, then look at the PDF pages for pictures. Card rules are on pp. 41–63,
  core loop on pp. 3–18. If the game disagrees with the GDD, the game is wrong. If the GDD is silent, keep the current behaviour.
- `Docs/GDD_Wendigo_EN.pdf` is the English translation, plus the March 2027 – March 2028 roadmap (pp. 64–71). Its text is
  in `Docs/GDD_Wendigo_EN.md`. When it disagrees with the French, the French wins.
- **`Docs/ROADMAP.md` is the working roadmap**: priorities, phases with checkboxes and where each item lands in the code.
  Tick items there as they ship. Change the PDF pages through `Tools/Agent/gdd/roadmap.py`.
- `Docs/AGENT_BRIEF.md` holds the December 2026 work plan (Phases 1–10, all done). `Docs/QA/` holds the owner's
  fixed bug screenshots, kept as regression checks.

## Layout (what is not obvious from the tree)

- Code lives in `Assets/Scripts`, namespace `Wendogo` (the misspelling "Wendogo" is the codebase name; the game is "Wendigo").
- `Assets/Scripts/Rules` (asmdef `Wendogo.Rules`, no Unity references): the whole rule set. `Match` holds the state and
  applies every GDD rule; `RulesConfig` holds the numbers (HP, AP, timers, deck composition). Tests: `Assets/Tests/EditMode`.
- `Assets/Scripts/Net/MatchNetwork.cs`: the host runs the only `Match` and sends each client a `NetSnapshot` + the events it may see.
- `Assets/Scripts/Client/GameClient.cs`: the local player's side. It shows snapshots, sends requests, turns events into feedback.
  `PlayerUI`, `HandManager`, the drop zones and pickers are views it drives; none of them changes the game.
  `BoardFeedback` (LitMotion tweens on the panels) and `GameAudio` (day/night music, one SFX list per `EventType`)
  are its feedback views: new event → add a case in `GameClient.Handle` and, if it has a sound, an entry in `GameAudio`.
- Two more views are built in code at runtime (no prefab): `ActionFeed` (status line at the top, toasts, the "Journal"
  of the match, and the showcase that flies another player's card across the screen) and `CardActions` (tap a hand
  card: it is shown big with "Jouer" / "Défausser" buttons). Messages go through `GameClient.Toast` → `ActionFeed`;
  nothing writes `popupText` except the turn popup (`PlayerTurnLogic`). Snapshots are queued (`PumpSyncs`) so each
  showcase plays before the board changes.
- Dropping a card: `CardDropZone.ZoneAt` decides (trash if near the trash, play anywhere above the hand), not the
  uGUI drop target. `HandManager` keeps each card's layout tweens: stop them (`StopLayout`) before moving a card yourself.
- Audio mix: `Assets/Resources/Audio/WendigoMixer.mixer` (Master > Music, SFX, Voice, each with an exposed `*Volume`).
  Every AudioSource must set its Output to one of these groups (code-created ones: `GameAudioSettings.Group(channel)`).
  `GameAudioSettings` stores the player's 0-1 volumes (PlayerPrefs) and applies them as dB; the `AudioSettings` prefab
  (gear button + sliders) is in both build scenes. Vivox voice chat is outside this mix.
- Card art: `Assets/DESIGN/ScriptableObjects/Cards` + `CardDatabase.asset`. A `CardDataSO` is art + `Kind` (a `CardKind`);
  the rules for that kind are in `Match`. IDs: `1xxx` face-up, `2xxx` face-down. Never renumber them (analytics).
- FX pipeline: `GameClient` raises `FXEventType` → `GameEvents.RaiseLocalFX` → `FXEventManager` plays the matching
  `FXEventAsset` (clip + sound + optional `FXEventLogicBase`, which reads `FXEventContext.slot`: 0 = local, 1-3 = other panels).
- Build scenes: `Menu_Refonte` (lobby, `SessionManager`, `NetworkManager`, `ServerManager` live here and persist)
  → `Game Martin UI` (the game). The other `Game *` scenes are team members' sandboxes, not shipped.

## Screens (responsive UI)

- Portrait only, every shape from 9:21 phones to square foldables. Every CanvasScaler is ScaleWithScreenSize + **Expand**,
  its reference being the canvas size on a 1080x1920 screen: 9:16 and taller phones look as designed, wider screens
  keep the full height and get extra width. **Tools/Wendigo/Responsive UI** (`Assets/Editor/ResponsiveUI.cs`) applies
  this and the fills below to both build scenes and `Assets/Prefabs`; it is safe to run again.
- Never stretch art to fill a screen (owner rule). Extra width is filled with existing art: `MirrorFill` (game
  background, mirrored UVs), tiled board borders, mirrored copies of the menu trees/mountains (`* Fill L1`...), black
  bars round the intro film. Lobby forms keep their phone width.
- Safe area: uGUI's `UnityEngine.UI.SafeArea` (on the `ActionFeed` layer and around the gear button).
- Code that places things from the screen size subscribes to `ScreenLayout.Changed` (R3) to redo it on a resize.
- Check a change at 1080x1920, 1080x2340 (S26) and 1536x2048 (tablet): set the Game view size and capture it.

## Text and languages (French / English)

- Uses Unity 6.7's built-in Localization module (`Unity.Localization`, no package, no Addressables). Settings:
  `Assets/Localization/LocalizationSettings.asset`; string tables `UI`, `Cards`, `Subtitles` in `Assets/Localization/*`.
- **Edit the TSV files, not the table assets:** `Assets/Localization/Source/{UI,Cards,Subtitles}.tsv` (columns key, fr, en,
  comment; `\n` = new line; `{0}` = argument), then run **Tools/Wendigo/Import Localization**. It reports empty cells.
- Code never writes player-facing literals: `Loc.T("key", args)` (UI table), `Loc.Get(table, key)`, or a `Txt`
  (`Txt.Of(key, args)`) where the text must re-render when the language changes (toasts, journal, prompts).
  `Loc.Changed` fires on a switch; `GameClient.OnLanguageChanged` redraws the board.
- Fixed labels in scenes/prefabs carry a `LocalizedText` (table + key). **Tools/Wendigo/Localize Labels** tags them from their
  French text (`LocalizationLabels.Keys`); add the mapping there when you add a label. Labels code rewrites (names, counters,
  timers) must not get one.
- Keys: `card.{CardKind}` / `card.{CardKind}.effect` (Cards), `voice.{AudioClip name}` and `cutscene.NN` (Subtitles).
  A new voice clip needs a `voice.` line or it plays without subtitles. Card rules pictures are French: in English,
  `CardClickHandler` and the menu gallery (`OpenCardUI`) write the rules over the card art instead.
- Subtitles: `FXEventManager.VoiceLineStarted` → `ActionFeed.Subtitle`; the intro video uses `Menu.CutsceneView` (timed
  `cutscene.NN` lines + Skip). `SubtitleSettings` and the language buttons live in the `AudioSettings` panel (gear button).

## Architecture

- Server-authoritative. Clients never change game state: they call `MatchNetwork.Request*`, the host validates in `Match`,
  then every client gets a fresh snapshot. A refused request comes back as `Rejected` and the snapshot puts the card back.
- Night secrecy is in `Match`: effects apply at once, but the public view is frozen at nightfall, each player's own view follows
  only their own actions, and other players' consequences are queued until dawn. Never send `Match` state to a client
  except through `BuildSnapshot` / `MatchEvent.Audience`.
- Seats: the host sorts ready client ids; seat i = i-th. `GameClient` maps seats to screen slots (0 = me, then clockwise).
- `ServerManager` only moves everybody between menu and game scenes.
- Traffic: reliable RPCs only. The host sends a snapshot on every event, and when idle every `idleRefreshSeconds` (3 s;
  clients count timers down themselves). Unity Transport's `MaxPacketQueueSize` is 512 in both scenes: a lagged client
  receives bursts, and at 128 it dropped packets.

## Conventions

- **Keep every asset** (owner rule): never delete "unused" assets, scenes, scripts or folders, even when nothing references
  them. The owner reverted such a cleanup.
- Use `[Rpc(SendTo.X)]` RPCs (the old `ClientRpc`/`ServerRpc` attributes are not used). Target one client with `RpcTarget.Single(id, RpcTargetUse.Temp)`.
- Async code uses UniTask; tweens use LitMotion (`LMotion.Create(...).Bind...`). Don't add DOTween.
- UI is uGUI + TextMeshPro. Don't mix in UI Toolkit for game UI.
- GDD "12 tours" = 6 days + 6 nights: `RulesConfig.MaxDays` is 6. `Match.Day` counts days from 1.
- Rules change → change `Match` and add a test in `MatchTests` (name the GDD rule). Keep `Wendogo.Rules` free of UnityEngine.

## Build, run, test

- The Unity CLI drives the open Editor through `com.unity.pipeline`:
  `unity command --project-path . <group> <cmd>` (e.g. `script recompile`, `console status`, `editor.playmode start`).
- **Command-line tools for agents: `Tools/Agent`** (see its README). They cover:
  - bots that play a full 4-Editor match through the real UI (`play-match.sh`, `act.sh`, `host.sh`);
  - lobby driving, network emulation, Game view captures;
  - footage recording and the trailer cut;
  - the GDD translation and roadmap pages.
  Use them for netplay and regression tests.
- **Online match locally:** Multiplayer Play Mode (MPPM) with player tags `Host`/`Client`. In `Game Martin UI` the
  `AutoSessionBootstrapper` prefab (`autoConnect`, `expectedPlayersCount`) starts host/clients over direct UTP 127.0.0.1:7777,
  skipping the lobby. For the real flow, start from `Menu_Refonte` (needs Unity Services sign-in + Relay).
- Tests: `unity command --project-path . test run --mode editor --filter MatchTests` (rules, ~0.1 s).
- After `script recompile`, poll `script recompile_status` until `status: completed` before running tests or evals.
- Android build: **Tools/Wendigo/Android Release** (`Assets/Editor/AndroidRelease.cs`). "Apply Store Settings" (IL2CPP,
  ARM64, target API 36 = Google Play's minimum since Aug 2026), "Build Signed AAB" (Play Store), "Build Signed APK"
  (itch.io/sideloading; adds `WENDIGO_ENGLISH_FIRST`: first launch in English). Output in `Builds/Android` (ignored).
  Raise `AndroidBundleVersionCode` before every upload. The upload keystore (`WendogoKeystore.keystore`, project root)
  and its passwords are not in git (a new key was made on 2026-12-11; its backup and passwords are in
  `../Wendigo-keystore/`, outside the repo). An IL2CPP build needs ~10 GB free on C: (it failed once with the disk full).
  Avast's HTTPS scanning also breaks Gradle ("Plugin com.android.application was not found"): Unity's Java does not
  trust Avast's root. `~/.gradle/gradle.properties` holds `systemProp.javax.net.ssl.trustStoreType=Windows-ROOT` for that.
  Scenes come from Build Settings.

## Gotchas

- If the Editor freezes with "not responding", check whether Rider's debugger is attached (port 56000): a paused debugger freezes the Editor and its import workers.
- Never put `using UnityEditor;` in runtime scripts outside `#if UNITY_EDITOR`: it breaks player builds.
- Don't edit an open scene's file on disk while the Editor runs: it keeps the in-memory copy and shows a modal
  "modified externally" dialog that blocks every CLI command. Change scenes through an editor script instead.
- `autoConnect` must be off in the committed game scene (on only for local MPPM tests).
- Odin Inspector was removed: use plain `[SerializeField]` lists/structs, not dictionaries.
- **MPPM clones only render with Windows as the active build target.** With Android active, clones cannot load URP/TMP
  shaders (Unity bug UUM-159931: "Host type is not matching any asset type", magenta/garbled screens). For local
  4-player tests switch to Windows (`EditorUserBuildSettings.SwitchActiveBuildTarget(Standalone, StandaloneWindows64)`),
  restart the Editor after switching (URP warns `_AdditionalLightsLayerMasks exceeds previous array size` until then),
  and switch back to Android only to build. Set each clone's Game view to 1080x1920: clones open with a tiny one.
- Scenarios: `4Players` starts in `Game Martin UI` (direct connection, needs `autoConnect` on); `4PlayersMenu` starts in
  `Menu_Refonte` (real flow: names, session code, Relay). The real flow needs Unity Services' WebSocket ("Wire"): HTTPS
  scanning by an antivirus (e.g. Avast Web Shield) breaks its TLS handshake and session creation never finishes.
- Four Editors need ~14 GB of RAM. When Windows runs out, clones stall, NGO drops them and the host counts
  them as having left (they die, which can end the match): check memory before blaming the rules. With Rider open
  about 1 GB stays free and Claude Code stops background shells under memory pressure: drive long tests in the foreground.
- Lag tests: NGO 3 ignores `UnityTransport.SetDebugSimulatorParameters`. Add the Multiplayer Tools `NetworkSimulator`
  component to the NetworkManager at runtime, before the session starts, and set its `ConnectionPreset`
  (`NetworkSimulatorPreset.Create(name, desc, delayMs, jitterMs, 0, lossPercent)`) on every instance.
- Stopping a scenario leaves its clone Editors open; killing them makes the main Editor show a modal "Player N
  unexpectedly stopped" for each one, which blocks the CLI until answered.
- MPPM clones (`Library/VP/mppm*`) log a URP "Host type is not matching any asset type" error every frame, which
  can grow each clone's `Editor.log` by gigabytes. `Assets/Editor/MppmCloneLogGuard.cs` drops stack traces in clones
  only; still delete `Library/VP/*/Logs`/Editor logs after long MPPM sessions if the disk fills.
- Card rules images (`Carte Ecriture/*copie*.png`) are the `EffectVisual` of each `CardDataSO`; every card has one.
