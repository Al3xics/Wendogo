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
- Card data: `Assets/DESIGN/ScriptableObjects/{Cards,CardEffect,Decks}` plus `CardDatabase.asset`.
  A card = `CardDataSO` (art, flags, ID) + a `CardEffect` ScriptableObject subclass (rules).
  IDs are generated in the editor: `1xxx` active cards, `2xxx` face-down (passive) cards. IDs travel over the network, so never renumber them.
- FX pipeline: game code raises `FXEventType` → `GameEvents.RaiseLocalFX` → `FXEventManager` plays the matching
  `FXEventAsset` (animation clip + sound + optional `FXEventLogicBase`). Assets in `Assets/DESIGN/ScriptableObjects/FX`.
- Build scenes: `Menu_Refonte` (lobby, `SessionManager`, `NetworkManager`, `ServerManager` live here and persist)
  → `Game Martin UI` (the game). The other `Game *` scenes are team members' sandboxes, not shipped.
- `Assets/Plugins/Sirenix` is Odin Inspector (vendored, editor tooling + `SerializedMonoBehaviour`).

## Architecture

- Host-authoritative NGO. `ServerManager` (NetworkBehaviour, DontDestroyOnLoad) is the RPC hub.
- `GameStateMachine` (server only) drives the match: DefineTurnOrder → AssignRoles → DistributeCards →
  PlayerTurn ⇄ CheckWinLose → (day) CheckRitual → CheckTriggerVote → CheckLastTurn / (night) NightConsequences → … → EndGame.
- `PlayerControllerSM` (owner client) drives one player's turn: Input → Selection → TargetSelection → PlayCard → NotifyMissingCards (draw) → CheckPA → TurnOver.
- Night secrecy: during the night, changes go to "hidden" copies (`hiddenHealth/Food/Wood`, hidden ritual lists) and are
  revealed at dawn by `CopyHiddenToPublic`. Anything played at night must not be visible to other clients before dawn.

## Conventions

- Use `[Rpc(SendTo.X)]` RPCs (the old `ClientRpc`/`ServerRpc` attributes are not used). Target one client with `RpcTarget.Single(id, RpcTargetUse.Temp)`.
- Async code uses UniTask; tweens use LitMotion (`LMotion.Create(...).Bind...`). Don't add DOTween.
- UI is uGUI + TextMeshPro. Don't mix in UI Toolkit for game UI.
- Turn and cycle numbers: `CptTurn` counts **days**. GDD "12 tours" = 6 days + 6 nights, so `maximumTurn` is 6.

## Build, run, test

- The Unity CLI drives the open Editor through `com.unity.pipeline`:
  `unity command --project-path . <group> <cmd>` (e.g. `script recompile`, `console status`, `editor.playmode start`).
- **Online match locally:** Multiplayer Play Mode (MPPM) with player tags `Host`/`Client`. In `Game Martin UI` the
  `AutoSessionBootstrapper` prefab (`autoConnect`, `expectedPlayersCount`) starts host/clients over direct UTP 127.0.0.1:7777,
  skipping the lobby. For the real flow, start from `Menu_Refonte` (needs Unity Services sign-in + Relay).
- Tests: Unity Test Framework (`unity command test run --mode editor`).
- Android build: Build Profiles → Android. Scenes come from Build Settings.

## Gotchas

- If the Editor freezes with "not responding", check whether Rider's debugger is attached (port 56000): a paused debugger freezes the Editor and its import workers.
- Never put `using UnityEditor;` in runtime scripts outside `#if UNITY_EDITOR`: it breaks player builds.
