# Wendigo (CardGame)

Online 4-player social-deduction card game for Android (1 hidden Wendigo vs 3 Survivors).
Unity 6.7 (6000.7.0f1), URP 2D, Netcode for GameObjects 3.x, Unity Multiplayer Services (sessions + Relay), Vivox voice.

## Source of truth

- **Game rules: `Docs/GDD_Wendigo.pdf`** (French, 63 pages, image-heavy). Read it in page ranges, or extract
  text with `pypdf`. Card rules are on pp. 41–63, core loop on pp. 3–18. If the game disagrees with the GDD,
  the game is wrong. If the GDD is silent, keep the current behaviour.
- `Docs/AGENT_BRIEF.md` holds the current work plan.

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

## Architecture

- Server-authoritative. Clients never change game state: they call `MatchNetwork.Request*`, the host validates in `Match`,
  then every client gets a fresh snapshot. A refused request comes back as `Rejected` and the snapshot puts the card back.
- Night secrecy is in `Match`: effects apply at once, but the public view is frozen at nightfall, each player's own view follows
  only their own actions, and other players' consequences are queued until dawn. Never send `Match` state to a client
  except through `BuildSnapshot` / `MatchEvent.Audience`.
- Seats: the host sorts ready client ids; seat i = i-th. `GameClient` maps seats to screen slots (0 = me, then clockwise).
- `ServerManager` only moves everybody between menu and game scenes.

## Conventions

- Use `[Rpc(SendTo.X)]` RPCs (the old `ClientRpc`/`ServerRpc` attributes are not used). Target one client with `RpcTarget.Single(id, RpcTargetUse.Temp)`.
- Async code uses UniTask; tweens use LitMotion (`LMotion.Create(...).Bind...`). Don't add DOTween.
- UI is uGUI + TextMeshPro. Don't mix in UI Toolkit for game UI.
- GDD "12 tours" = 6 days + 6 nights: `RulesConfig.MaxDays` is 6. `Match.Day` counts days from 1.
- Rules change → change `Match` and add a test in `MatchTests` (name the GDD rule). Keep `Wendogo.Rules` free of UnityEngine.

## Build, run, test

- The Unity CLI drives the open Editor through `com.unity.pipeline`:
  `unity command --project-path . <group> <cmd>` (e.g. `script recompile`, `console status`, `editor.playmode start`).
- **Online match locally:** Multiplayer Play Mode (MPPM) with player tags `Host`/`Client`. In `Game Martin UI` the
  `AutoSessionBootstrapper` prefab (`autoConnect`, `expectedPlayersCount`) starts host/clients over direct UTP 127.0.0.1:7777,
  skipping the lobby. For the real flow, start from `Menu_Refonte` (needs Unity Services sign-in + Relay).
- Tests: `unity command --project-path . test run --mode editor --filter MatchTests` (rules, ~0.1 s).
- After `script recompile`, poll `script recompile_status` until `status: completed` before running tests or evals.
- Android build: Build Profiles → Android. Scenes come from Build Settings.

## Gotchas

- If the Editor freezes with "not responding", check whether Rider's debugger is attached (port 56000): a paused debugger freezes the Editor and its import workers.
- Never put `using UnityEditor;` in runtime scripts outside `#if UNITY_EDITOR`: it breaks player builds.
- Don't edit an open scene's file on disk while the Editor runs: it keeps the in-memory copy and shows a modal
  "modified externally" dialog that blocks every CLI command. Change scenes through an editor script instead.
- `autoConnect` must be off in the committed game scene (on only for local MPPM tests).
- Odin Inspector was removed: use plain `[SerializeField]` lists/structs, not dictionaries.
- MPPM clones (`Library/VP/mppm*`) log a URP "Host type is not matching any asset type" error every frame, which
  can grow each clone's `Editor.log` by gigabytes. `Assets/Editor/MppmCloneLogGuard.cs` drops stack traces in clones
  only; still delete `Library/VP/*/Logs`/Editor logs after long MPPM sessions if the disk fills.
- Card rules images (`Carte Ecriture/*copie*.png`) are the `EffectVisual` of each `CardDataSO`; every card has one.
