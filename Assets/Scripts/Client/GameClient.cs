using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using Unity.Netcode;
using Unity.Services.Analytics;
using UnityEngine;
using UnityEngine.UI;
using Wendogo.Rules;
using EventType = Wendogo.Rules.EventType;

namespace Wendogo
{
    /// <summary>
    /// The local player's side of a match. Shows what the host sends (<see cref="MatchNetwork"/>), turns player
    /// input into requests, and turns match events into on-screen feedback. It never changes the game itself.
    /// </summary>
    public class GameClient : MonoBehaviour
    {
        public static GameClient Instance { get; private set; }

        [Header("Board")]
        [SerializeField] private PlayerUI board;
        [SerializeField] private GameAudio gameAudio;
        [SerializeField] private HandManager hand;
        [SerializeField] private CardDropZone playZone;
        [SerializeField] private CardDropZone trashZone;
        [SerializeField] private Button endTurnButton;
        private TMP_Text _endTurnLabel;

        [Header("Pickers")]
        [SerializeField] private GameObject targetCanvas;
        [SerializeField] private List<TargetSelectionUI> targetButtons = new();
        [SerializeField] private GameObject decksCanvas;
        [SerializeField] private GameObject resourcesCanvasPrefab;

        [Header("Messages")]
        [SerializeField] private TMP_Text popupText;
        [Tooltip("Texts that show the Wendigo's name on the end screens.")]
        [SerializeField] private List<TMP_Text> wendigoNameTexts = new();
        [SerializeField] private Transform overlayParent;
        [Tooltip("Back of an action card: what the others see of a hidden action.")]
        [SerializeField] private Texture2D cardBack;

        private const int RitualGoal = 6;

        private NetSnapshot _s;
        /// <summary>The phase the sky shows (sun or moon), or null before the first transition.</summary>
        private Phase? _sky;
        private string[] _names = Array.Empty<string>();
        private float _snapshotTime;
        private bool _started, _wendigoSkinApplied, _gameOverShown, _drawThenEnd, _voting;
        private int _busy;
        private CancellationTokenSource _pickerCts;
        private ResourcesSelectionUI _resources;
        private int _lastBlocking;

        private Txt _prompt;
        private TMP_Text _pickerPrompt; // the question shown on top of the open picker
        private ActionFeed _feed;
        private CardActions _actions;
        private readonly Queue<(NetSnapshot snapshot, NetEvent[] events, float at)> _syncs = new();
        private bool _pumping;

        private GameObject _revealPanel;
        private TMP_Text _revealTitle;
        private Transform _revealRows;
        private readonly List<(string label, CardKind[] cards)> _pendingReveal = new();
        private string _pendingRevealTitle;

        public NetSnapshot Snapshot => _s;
        public bool IsBusy => _busy > 0;

        #region Life cycle

        // The characters are sprites drawn at sorting order 1000 over the main canvas: a panel that must cover them
        // needs its own canvas above that (the toasts and journal are at 1500, card actions at 2000).
        private const int PopupOrder = 1300;
        private const int EndPanelOrder = 1400;
        private const int RevealOrder = 1450;

        private static void AboveCharacters(Component panel, int order)
        {
            if (panel == null) return;
            // TryGetComponent, not "?? AddComponent": a missing Unity component is not a C# null.
            if (!panel.TryGetComponent(out Canvas canvas)) canvas = panel.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = order;
            if (panel.GetComponent<GraphicRaycaster>() == null) panel.gameObject.AddComponent<GraphicRaycaster>();
        }

        private void Awake()
        {
            Instance = this;
            var canvasRoot = board.GetComponentInParent<Canvas>(true).rootCanvas.transform;
            _feed = new ActionFeed(canvasRoot, board.Font, cardBack);
            AboveCharacters(canvasRoot.Find("Pop-up"), PopupOrder);
            AboveCharacters(canvasRoot.Find("Win - Lose Panel"), EndPanelOrder);
            _actions = new CardActions(canvasRoot, board.Font,
                card => OnCardDropped(card, false), card => OnCardDropped(card, true), SelectionStates);
            if (targetCanvas != null) targetCanvas.SetActive(false);
            if (decksCanvas != null) decksCanvas.SetActive(false);
            if (endTurnButton != null)
            {
                endTurnButton.onClick.AddListener(OnEndTurnButton);
                endTurnButton.gameObject.SetActive(false);
                _endTurnLabel = endTurnButton.GetComponentInChildren<TMP_Text>(true);
            }
        }

        private void OnEnable()
        {
            CardDropZone.OnCardDropped += OnCardDropped;
            DeckClickHandler.OnDeckClicked += OnDeckClicked;
            CardClickHandler.OnCardClicked += OnCardTapped;
            Loc.Changed += OnLanguageChanged;
            FXEventManager.VoiceLineStarted += OnVoiceLine;
        }

        private void OnVoiceLine(AudioClip clip)
        {
            if (SubtitleSettings.Enabled) _feed?.Subtitle(SubtitleSettings.ForClip(clip), clip.length + 0.3f);
        }

        private void OnDisable()
        {
            CardDropZone.OnCardDropped -= OnCardDropped;
            DeckClickHandler.OnDeckClicked -= OnDeckClicked;
            CardClickHandler.OnCardClicked -= OnCardTapped;
            Loc.Changed -= OnLanguageChanged;
            FXEventManager.VoiceLineStarted -= OnVoiceLine;
            if (MatchNetwork.Instance != null)
            {
                MatchNetwork.Instance.Synced -= OnSynced;
                MatchNetwork.Instance.NamesReceived -= OnNames;
                MatchNetwork.Instance.Rejected -= OnRejected;
            }
            _pickerCts?.Cancel();
        }

        /// <summary>The player switched language: everything built from code is written again.</summary>
        private void OnLanguageChanged()
        {
            _feed?.Relocalize();
            if (_s == null) return;
            board.SetLocal(Name(_s.Seat), _s.Seat); // "Player 1" / "Joueur 1" when no name was typed
            ApplySnapshot();
            if (_pickerPrompt != null && _pickerPrompt.gameObject.activeInHierarchy) _pickerPrompt.text = _prompt.ToString();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private async void Start()
        {
            hand.SetInteractable(false);
            playZone.enabled = false;
            trashZone.enabled = false;
            // Until the first snapshot there is no timer and no passive card: hide the scene's placeholder texts
            // (French, whatever the language) rather than show them.
            board.ShowTimer(false);
            hand.SyncPassives(new byte[0], new byte[0]);
            Toast(Txt.Of("msg.waiting_players"), 30f);

            await UniTask.WaitUntil(() => this == null || (MatchNetwork.Instance != null && MatchNetwork.Instance.IsSpawned
                && NetworkManager.Singleton != null && NetworkManager.Singleton.IsConnectedClient));
            if (this == null) return;

            var net = MatchNetwork.Instance;
            net.Synced += OnSynced;
            net.NamesReceived += OnNames;
            net.Rejected += OnRejected;
            NetworkManager.Singleton.OnClientDisconnectCallback += OnDisconnected;
            if (net.Names.Length > 0) OnNames(net.Names);
            net.SendHello(LocalName());
        }

        private static string LocalName()
        {
            var session = SessionManager.Instance != null ? SessionManager.Instance.ActiveSession : null;
            if (!AutoSessionBootstrapper.AutoConnect && session?.CurrentPlayer != null
                && session.CurrentPlayer.Properties.TryGetValue(SessionConstants.PlayerNamePropertyKey, out var prop))
                return prop.Value;
            return ""; // no name: every client shows "Player N" in its own language
        }

        private void OnDisconnected(ulong clientId)
        {
            if (NetworkManager.Singleton == null || clientId != NetworkManager.Singleton.LocalClientId) return;
            if (_s != null && _s.Stage == Stage.Over) return;
            Toast(Txt.Of("msg.host_lost"), 10f);
        }

        private void Update()
        {
            if (_s != null)
            {
                float elapsed = Time.realtimeSinceStartup - _snapshotTime;
                float left = _s.Stage == Stage.Vote ? _s.VoteSecondsLeft : _s.TurnSecondsLeft;
                int seconds = Mathf.Max(0, Mathf.CeilToInt(left - elapsed));
                // On the player's turn the end-turn button stands in the timer row and carries the countdown.
                if (_endTurnLabel != null && endTurnButton.gameObject.activeSelf) _endTurnLabel.text = Loc.T("ui.end_turn_timer", seconds);
                if (_pickerPrompt != null && _pickerPrompt.gameObject.activeInHierarchy)
                    _pickerPrompt.text = _voting ? $"{_prompt}\n<size=70%>{Loc.T("ui.seconds", seconds)}</size>" : _prompt.ToString();
                if (FXEventManager.BlockingCount != _lastBlocking)
                {
                    _lastBlocking = FXEventManager.BlockingCount;
                    UpdateInteractivity();
                }
                UpdateStatus(seconds);
            }
            _feed.Update();
        }

        /// <summary>The status line and the board's timer say whose turn it is and how long is left.</summary>
        private void UpdateStatus(int seconds)
        {
            string phase = Loc.T(_s.Phase == Phase.Night ? "ui.night_n" : "ui.day_n", _s.Day);
            string label = Loc.T("ui.time_left");
            string status;
            if (_s.Stage == Stage.Over) status = Loc.T("status.over");
            else if (_s.Stage == Stage.Vote)
            {
                status = Loc.T(_s.VoteKind == CardKind.GroupHeal ? "status.vote_heal" : "status.vote_attack", seconds);
                label = Loc.T("ui.vote_label");
            }
            else if (_s.Stage == Stage.Turn && _s.CurrentSeat >= 0)
            {
                status = _s.IsMyTurn ? Loc.T("status.your_turn", phase, seconds) : Loc.T("status.their_turn", phase, Name(_s.CurrentSeat), seconds);
                if (!_s.IsMyTurn) label = Loc.T("ui.their_turn_label", Name(_s.CurrentSeat));
            }
            else status = phase;
            _feed.SetStatus(status, urgent: _s.Stage == Stage.Turn && _s.IsMyTurn && seconds <= 5);
            board.SetTimer(label, seconds);
        }

        #endregion

        #region Host messages

        private void OnNames(string[] names) => _names = names;

        private void OnRejected(string reason)
        {
            Toast(CardNames.Reason(reason));
            // The snapshot that follows puts any refused card back in the hand.
        }

        private void OnSynced(NetSnapshot snapshot, NetEvent[] events)
        {
            // Snapshots are shown in order. Another player's action is first shown on its own (the card comes to
            // the middle of the camp), then its consequences and the new state.
            _syncs.Enqueue((snapshot, events, Time.realtimeSinceStartup));
            if (!_pumping) PumpSyncs().Forget();
        }

        private async UniTaskVoid PumpSyncs()
        {
            _pumping = true;
            try
            {
                while (_syncs.Count > 0 && this != null)
                {
                    var (snapshot, events, at) = _syncs.Dequeue();
                    if (_started)
                        foreach (var e in events)
                        {
                            if (this == null) return;
                            // Catch up when actions pile up: faster, and nothing at all past a few.
                            if (_syncs.Count > 3) break;
                            try { await ShowcaseOf(e, _syncs.Count > 0 ? 1.8f : 1f); }
                            catch (Exception ex) { Debug.LogException(ex); }
                        }
                    if (this == null) return;
                    Apply(snapshot, events, at);
                }
            }
            finally
            {
                _pumping = false;
            }
        }

        /// <summary>The showcase of another player's action, if this event is one.</summary>
        private UniTask ShowcaseOf(NetEvent e, float pace)
        {
            if (e.Actor < 0 || IsMe(e.Actor)) return UniTask.CompletedTask;
            var from = board.PanelAnchor(Slot(e.Actor));
            switch (e.Type)
            {
                case EventType.CardPlayed when e.Card != CardKind.None:
                {
                    var to = e.Target >= 0 && e.Target != e.Actor ? board.PanelAnchor(Slot(e.Target)) : null;
                    var what = CardNames.Of(e.Card);
                    var caption = e.Target < 0 || e.Target == e.Actor ? Txt.Of("show.plays", N(e.Actor), what)
                        : IsMe(e.Target) ? Txt.Of("show.plays_on_you", N(e.Actor), what)
                        : Txt.Of("show.plays_on", N(e.Actor), what, N(e.Target));
                    return _feed.Showcase(hand.Data(e.Card)?.CardVisual, from, to, caption, hidden: false, pace);
                }
                case EventType.PlayerActed:
                    return _feed.Showcase(null, from, null, Txt.Of("show.acts_hidden", N(e.Actor)), hidden: true, pace * 1.3f);
                case EventType.FaceDownPlaced:
                    return _feed.Showcase(null, from, null, Txt.Of("show.facedown", N(e.Actor)), hidden: true, pace * 1.2f);
                case EventType.CardDiscarded:
                    return _feed.Showcase(null, from, null, Txt.Of("show.discards", N(e.Actor)), hidden: true, pace * 1.6f);
                default:
                    return UniTask.CompletedTask;
            }
        }

        private void Apply(NetSnapshot snapshot, NetEvent[] events, float receivedAt)
        {
            var previous = _s;
            _s = snapshot;
            _snapshotTime = receivedAt;

            if (!_started)
            {
                _started = true;
                ClearToasts();
                board.SetLocal(Name(_s.Seat), _s.Seat);
            }

            foreach (var e in events) Handle(e, previous);
            ApplySnapshot();
            FlushReveal();
        }

        private void ApplySnapshot()
        {
            var me = _s.Me;
            // The sky follows the state, not only the phase event: a snapshot that arrives without it
            // (lost, merged or late) still turns the sun or moon.
            if (_s.Stage == Stage.Turn || _s.Stage == Stage.Vote) ShowSky(_s.Phase);
            if (gameAudio != null)
            {
                if (_s.Stage == Stage.Over) gameAudio.StopMusic();
                else if (_s.Stage != Stage.NotStarted) gameAudio.SetPhase(_s.Phase);
            }
            board.SetHp(me.Hp);
            board.SetResources(me.Food, me.Wood);
            board.SetActionPoints(_s.IsMyTurn ? $"{_s.ActionPoints}/2" : "0/2");

            int n = _s.Players.Length;
            for (int slot = 1; slot <= board.otherSlots.Count; slot++)
            {
                if (slot >= n) { board.HideOther(slot - 1); continue; }
                int seat = SeatOfSlot(slot);
                board.SetOther(slot - 1, Name(seat), seat, _s.Players[seat], _s.Stage == Stage.Over && seat == _s.WendigoSeat);
            }

            board.SetRitual(_s.RitualFood, _s.RitualWood, RitualGoal, RitualGoal);
            hand.Sync(_s.HandUids, _s.HandKinds);
            hand.SyncPassives(_s.FaceDown, _s.FaceDownTurns);

            if (_s.Role == Role.Wendigo && !_wendigoSkinApplied)
            {
                _wendigoSkinApplied = true;
                board.SetWendigoUI();
            }

            // Voice: everybody is muted at night, and so are the dead and the silenced (GDD p.11, p.45).
            board.SetForcedMute(_s.Stage != Stage.Over && (_s.Phase == Phase.Night || !me.Alive || me.Silenced));

            if (!_s.IsMyTurn)
            {
                _drawThenEnd = false;
                if (!_voting) CancelPicker();
            }

            if (_s.Stage == Stage.Vote && !_voting && me.Alive && !me.Silenced && !_s.HasVoted) RunVote().Forget();
            if (_s.Stage != Stage.Vote && _voting) CancelPicker();

            if (_s.IsMyTurn && _drawThenEnd && _s.HandUids.Length >= 5)
            {
                _drawThenEnd = false;
                MatchNetwork.Instance.RequestEndTurn();
            }

            hand.SetDimmed(!(_s.IsMyTurn && me.Alive) && _s.Stage != Stage.Over);
            UpdateInteractivity();
            if (_s.Stage == Stage.Over) ShowGameOver();
        }

        private bool CanAct => _s != null && _s.IsMyTurn && _s.Me.Alive && _busy == 0 && FXEventManager.BlockingCount == 0;

        private void UpdateInteractivity()
        {
            if (_s == null) return;
            bool can = CanAct;
            hand.SetInteractable(can);
            playZone.enabled = can;
            trashZone.enabled = can && _s.DiscardsLeft > 0;
            board.SetWendigoButtons(
                can && _s.Phase == Phase.Night && !_s.WendigoAttackUsed && _s.ActionPoints > 0,
                can && _s.CanDecoy && _s.ActionPoints > 0);
            if (endTurnButton != null)
            {
                bool mine = _s.IsMyTurn && _s.Me.Alive;
                endTurnButton.gameObject.SetActive(mine);
                endTurnButton.interactable = can;
                board.ShowTimer(!mine);
            }

            bool needDraw = _s.IsMyTurn && _s.Me.Alive && _busy == 0 && _s.HandUids.Length < 5
                            && (_s.ActionPoints == 0 || _drawThenEnd) && _s.ActionDeck + _s.ResourceDeck > 0;
            if (decksCanvas != null && decksCanvas.activeSelf != needDraw)
            {
                if (needDraw) _feed?.CloseJournal(); // the draw panel is drawn over everything: it needs the player now
                decksCanvas.SetActive(needDraw);
            }
            _actions.Refresh();
        }

        /// <summary>A tap on a card: shows it big, with Play / Discard for a hand card.</summary>
        private void OnCardTapped(CardObjectData card)
        {
            if (card == null || _s == null || _busy > 0) return;
            _actions.Toggle(card, withButtons: card.Uid != 0);
            UpdateInteractivity();
        }

        private (CardActions.ButtonState play, CardActions.ButtonState discard) SelectionStates(CardObjectData card)
        {
            var kind = card.Card != null ? card.Card.Kind : CardKind.None;
            int cost = CardRules.Cost(kind);
            string wait = !_s.IsMyTurn ? Loc.T("sel.not_your_turn") : !_s.Me.Alive ? Loc.T("sel.dead") : !CanAct ? Loc.T("sel.wait") : null;
            var play = new CardActions.ButtonState
            {
                Enabled = wait == null && _s.ActionPoints >= cost,
                Detail = wait ?? (_s.ActionPoints < cost ? Loc.T("sel.no_ap") : cost == 0 ? Loc.T("sel.free") : Loc.T(cost == 1 ? "sel.cost_one" : "sel.cost_many", cost)),
            };
            var discard = new CardActions.ButtonState
            {
                Enabled = wait == null && _s.DiscardsLeft > 0,
                Detail = wait ?? (_s.DiscardsLeft > 0 ? Loc.T(_s.DiscardsLeft > 1 ? "sel.discards_many" : "sel.discards_one", _s.DiscardsLeft) : Loc.T("sel.no_discard")),
            };
            return (play, discard);
        }

        #endregion

        #region Player input

        private void OnCardDropped(CardObjectData card, bool trash)
        {
            if (!CanAct || card.Uid == 0)
            {
                hand.Cancel(card);
                return;
            }
            if (trash)
            {
                hand.MarkPending(card, trashZone.transform);
                MatchNetwork.Instance.RequestDiscard(card.Uid);
                return;
            }
            PlayFlow(card).Forget();
        }

        private async UniTaskVoid PlayFlow(CardObjectData card)
        {
            var kind = card.Card.Kind;
            if (_s.ActionPoints < CardRules.Cost(kind))
            {
                Toast(CardNames.Reason("Not enough action points."));
                hand.Cancel(card);
                return;
            }
            var args = await AskArgs(kind);
            if (args == null || _s == null || !_s.IsMyTurn)
            {
                if (card != null) hand.Cancel(card);
                return;
            }
            hand.MarkPending(card, playZone.transform);
            MatchNetwork.Instance.RequestPlay(card.Uid, args.Value);
            Record(card.Card);
        }

        private async UniTask<PlayArgs?> AskArgs(CardKind kind)
        {
            var me = _s.Me;
            switch (CardRules.Input(kind, _s.Role))
            {
                case CardInput.None:
                    return PlayArgs.None;
                case CardInput.OtherPlayer:
                case CardInput.AnyPlayer:
                {
                    int target = await PickTarget(LivingSeats(includeMe: false), TargetPrompt(kind));
                    if (target < 0) return null;
                    if (!CardRules.NeedsResourceTypeToo(kind)) return PlayArgs.At(target);
                    var r = await PickResourceType(Txt.Of("pick.steal_which", N(target)));
                    return r == null ? null : PlayArgs.Steal(target, r.Value);
                }
                case CardInput.ResourceType:
                {
                    var prompt = Txt.Of(kind == CardKind.AntiSabotage ? "pick.unsabotage" : "pick.sabotage");
                    var r = await PickResourceType(prompt);
                    return r == null ? null : PlayArgs.Of(r.Value);
                }
                case CardInput.Resources:
                {
                    int maxTotal = kind == CardKind.Decoy ? 2 : RitualGoal * 2;
                    var pick = await PickResources(me.Food, me.Wood, 1, maxTotal,
                        Txt.Of(kind == CardKind.Decoy ? "pick.decoy" : "pick.offering"));
                    return pick == null ? null : PlayArgs.Res(pick.Value.food, pick.Value.wood);
                }
                case CardInput.TwoResources:
                {
                    var pick = await PickResources(2, 2, 2, 2, Txt.Of("pick.bounty"));
                    return pick == null ? null : PlayArgs.Res(pick.Value.food, pick.Value.wood);
                }
            }
            return null;
        }

        private static Txt TargetPrompt(CardKind kind) => kind switch
        {
            CardKind.Pillage or CardKind.Silence or CardKind.Spy or CardKind.Sacrifice or CardKind.DarkTrick
                or CardKind.FightOrFlight or CardKind.WendigoAttack => Txt.Of("pick.target." + kind),
            _ => Txt.Of("pick.target.default"),
        };

        public void OnWendigoAttackButton() => WendigoAction(CardKind.WendigoAttack).Forget();
        public void OnDecoyButton() => WendigoAction(CardKind.Decoy).Forget();

        private async UniTaskVoid WendigoAction(CardKind action)
        {
            if (!CanAct || _s.Role != Role.Wendigo) return;
            var args = await AskArgs(action);
            if (args == null || !_s.IsMyTurn) return;
            MatchNetwork.Instance.RequestWendigoAction(action, args.Value);
            AnalyticsRecord(action == CardKind.WendigoAttack ? "wendigoAttackActiveCardWasApplied" : null);
        }

        private void OnDeckClicked(int deckId)
        {
            if (_s == null || !_s.IsMyTurn || _busy > 0 || _s.HandUids.Length >= 5) return;
            MatchNetwork.Instance.RequestDraw(deckId == (int)DeckType.Resource ? DeckType.Resource : DeckType.Action);
        }

        private void OnEndTurnButton()
        {
            if (!CanAct) return;
            if (_s.HandUids.Length < 5 && _s.ActionDeck + _s.ResourceDeck > 0)
            {
                // GDD p.14: the turn ends with a full hand; the player chooses where the missing cards come from.
                _drawThenEnd = true;
                Toast(Txt.Of("msg.fill_hand"));
                UpdateInteractivity();
                return;
            }
            MatchNetwork.Instance.RequestEndTurn();
        }

        private async UniTaskVoid RunVote()
        {
            _voting = true;
            try
            {
                var what = Txt.Of(_s.VoteKind == CardKind.GroupHeal ? "vote.heal_prompt" : "vote.attack_prompt");
                int target = await PickTarget(LivingSeats(includeMe: true), what, cancellable: false);
                if (target >= 0 && _s.Stage == Stage.Vote)
                {
                    MatchNetwork.Instance.RequestVote(target);
                    Toast(Txt.Of("vote.sent", N(target)));
                }
            }
            finally
            {
                _voting = false;
            }
        }

        #endregion

        #region Pickers

        private void CancelPicker()
        {
            _pickerCts?.Cancel();
        }

        private CancellationToken BeginPicker()
        {
            _actions.Clear();
            _pickerCts?.Cancel();
            _pickerCts = new CancellationTokenSource();
            _busy++;
            UpdateInteractivity();
            return _pickerCts.Token;
        }

        private void EndPicker()
        {
            _busy = Math.Max(0, _busy - 1);
            _prompt = default;
            UpdateInteractivity();
        }

        private async UniTask<int> PickTarget(List<int> seats, Txt prompt, bool cancellable = true)
        {
            if (seats.Count == 0) return -1;
            var token = BeginPicker();
            var tcs = new UniTaskCompletionSource<int>();
            void Picked(int seat) => tcs.TrySetResult(seat);
            TargetSelectionUI.OnTargetPicked += Picked;
            var cancelButton = CancelArea(targetCanvas, cancellable, () => tcs.TrySetResult(-1));
            using var reg = token.Register(() => tcs.TrySetResult(-1));
            try
            {
                _prompt = prompt;
                for (int i = 0; i < targetButtons.Count; i++)
                {
                    bool used = i < seats.Count;
                    targetButtons[i].gameObject.SetActive(used);
                    if (used) FillTargetButton(targetButtons[i], seats[i]);
                }
                _feed?.CloseJournal();
                targetCanvas.SetActive(true);
                ShowPickerPrompt(targetCanvas);
                return await tcs.Task;
            }
            finally
            {
                TargetSelectionUI.OnTargetPicked -= Picked;
                if (cancelButton != null) cancelButton.onClick.RemoveAllListeners();
                if (targetCanvas != null) targetCanvas.SetActive(false);
                EndPicker();
            }
        }

        private void FillTargetButton(TargetSelectionUI button, int seat)
        {
            button.Seat = seat;
            var view = _s.Players[seat];
            var label = button.transform.Find("Text (TMP)")?.GetComponent<TMP_Text>();
            if (label != null) label.text = Name(seat);
            var panel = button.transform.childCount > 1 ? button.transform.GetChild(1) : null;
            if (panel == null) return;
            foreach (var t in panel.GetComponentsInChildren<TMP_Text>(true))
            {
                if (t.name.EndsWith("_Name")) t.text = Name(seat);
                else if (t.name.Contains("Food")) t.text = view.Food.ToString();
                else if (t.name.Contains("Wood")) t.text = view.Wood.ToString();
            }
            var health = panel.Find("Health");
            if (health != null)
            {
                int heart = 0;
                foreach (Transform h in health)
                    if (!h.name.Contains("Null")) h.gameObject.SetActive(heart++ < view.Hp);
            }
            var icon = panel.GetComponentsInChildren<RawImage>(true).FirstOrDefault(r => r.name.EndsWith("_Icon"));
            var portrait = board.Character(seat).portrait;
            if (icon != null && portrait != null) icon.texture = portrait;
            var passives = panel.Find("PassiveCards");
            if (passives != null)
                for (int i = 0; i < passives.childCount; i++) passives.GetChild(i).gameObject.SetActive(i < view.FaceDown);
        }

        private async UniTask<Resource?> PickResourceType(Txt prompt)
        {
            var pick = await PickResources(1, 1, 1, 1, Txt.Of("pick.resource_type", prompt));
            if (pick == null) return null;
            return pick.Value.food > 0 ? Resource.Food : Resource.Wood;
        }

        private async UniTask<(int food, int wood)?> PickResources(int maxFood, int maxWood, int minTotal, int maxTotal, Txt prompt)
        {
            if (maxFood + maxWood < minTotal)
            {
                Toast(CardNames.Reason("Not enough resources."));
                return null;
            }
            if (_resources == null)
            {
                var go = Instantiate(resourcesCanvasPrefab);
                go.name = "SelectResourcesCanvas";
                _resources = go.GetComponentInChildren<ResourcesSelectionUI>(true);
            }
            var canvas = _resources.GetComponentInParent<Canvas>(true).gameObject;
            var token = BeginPicker();
            var tcs = new UniTaskCompletionSource<(int, int)?>();
            void Validated(int f, int w) => tcs.TrySetResult((f, w));
            ResourcesSelectionUI.OnResourcesValidated += Validated;
            var cancelButton = CancelArea(canvas, true, () => tcs.TrySetResult(null));
            using var reg = token.Register(() => tcs.TrySetResult(null));
            try
            {
                _prompt = prompt;
                _feed?.CloseJournal();
                canvas.SetActive(true);
                ShowPickerPrompt(canvas);
                _resources.Open(maxFood, maxWood, minTotal, maxTotal);
                return await tcs.Task;
            }
            finally
            {
                ResourcesSelectionUI.OnResourcesValidated -= Validated;
                if (cancelButton != null) cancelButton.onClick.RemoveAllListeners();
                if (canvas != null) canvas.SetActive(false);
                EndPicker();
            }
        }

        /// <summary>
        /// The pickers are overlay canvases drawn above the popup text, so each gets its own question label
        /// (game font, outlined), created the first time. Call it once the picker is active: TextMeshPro
        /// sets up its material in Awake, and the outline needs it.
        /// </summary>
        private void ShowPickerPrompt(GameObject canvas)
        {
            var root = canvas.GetComponentInParent<Canvas>(true).rootCanvas.transform;
            var label = root.Find("PickerPrompt")?.GetComponent<TMP_Text>();
            if (label == null)
            {
                var go = new GameObject("PickerPrompt", typeof(RectTransform));
                go.transform.SetParent(root, false);
                go.AddComponent<LayoutElement>().ignoreLayout = true;
                label = go.AddComponent<TextMeshProUGUI>();
                if (board != null && board.Font != null) label.font = board.Font;
                label.outlineWidth = 0.25f;
                label.outlineColor = new Color32(20, 12, 8, 255);
                label.alignment = TextAlignmentOptions.Center;
                label.enableAutoSizing = true;
                label.fontSizeMin = 20;
                label.fontSizeMax = 72;
                label.color = Color.white;
                label.raycastTarget = false;
                var rt = (RectTransform)go.transform;
                rt.anchorMin = new Vector2(0.05f, 0.86f);
                rt.anchorMax = new Vector2(0.95f, 0.97f);
                rt.offsetMin = rt.offsetMax = Vector2.zero;
            }
            label.transform.SetAsLastSibling();
            label.text = _prompt.ToString();
            _pickerPrompt = label;
        }

        /// <summary>Lets a click on a picker's backdrop cancel it.</summary>
        private static Button CancelArea(GameObject canvas, bool enabled, Action onCancel)
        {
            var backdrop = canvas.transform.Find("Panel/Background") ?? canvas.transform.Find("Panel");
            if (backdrop == null) return null;
            if (!backdrop.TryGetComponent<Button>(out var button))
            {
                button = backdrop.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
            }
            button.onClick.RemoveAllListeners();
            if (enabled) button.onClick.AddListener(() => onCancel());
            return button;
        }

        #endregion

        #region Match events -> feedback

        private int SlotOfSeat(int seat) => _s == null ? 0 : (seat - _s.Seat + _s.Players.Length) % _s.Players.Length;
        private int SeatOfSlot(int slot) => (_s.Seat + slot) % _s.Players.Length;
        private bool IsMe(int seat) => _s != null && seat == _s.Seat;
        /// <summary>A player's name: the one they typed, or "Player N" in the local language.</summary>
        private Txt N(int seat) => seat >= 0 && seat < _names.Length && !string.IsNullOrWhiteSpace(_names[seat])
            ? Txt.Literal(_names[seat]) : Txt.Of("ui.player_n", seat + 1);

        private string Name(int seat) => N(seat).ToString();

        private List<int> LivingSeats(bool includeMe) =>
            Enumerable.Range(0, _s.Players.Length).Where(i => _s.Players[i].Alive && (includeMe || i != _s.Seat)).ToList();

        private BoardFeedback _feedback;
        private BoardFeedback Feedback => _feedback ??= new BoardFeedback(board);
        private int Slot(int seat) => SlotOfSeat(seat);

        private void ShowSky(Phase phase)
        {
            if (_sky == phase) return;
            _sky = phase;
            FX(phase == Phase.Night ? FXEventType.OnTransitionToNight : FXEventType.OnTransitionToDay);
        }

        private void FX(FXEventType type, int seat = -1)
        {
            GameEvents.RaiseLocalFX(new FXEventContext
            {
                fxType = type,
                seat = seat,
                slot = seat < 0 ? 0 : SlotOfSeat(seat),
                playerName = seat < 0 ? null : Name(seat),
            });
        }

        /// <summary>
        /// Picks the sentence for "you" or for another player. Both keys get the player's name as {0}, then
        /// <paramref name="args"/> as {1}, {2}...
        /// </summary>
        private Txt Who(int seat, string youKey, string otherKey, params object[] args)
        {
            var all = new object[args.Length + 1];
            all[0] = N(seat);
            Array.Copy(args, 0, all, 1, args.Length);
            return Txt.Of(IsMe(seat) ? youKey : otherKey, all);
        }

        private static Txt Res(Resource r, int n = 1) => CardNames.Of(r, n);

        private void Handle(NetEvent e, NetSnapshot before)
        {
            if (gameAudio != null) gameAudio.Play(e.Type, e.Card, e.Resource);
            switch (e.Type)
            {
                case EventType.RoleAssigned:
                    var role = (Role)e.A;
                    Reveal(Loc.T(role == Role.Wendigo ? "role.wendigo" : "role.survivor"), null,
                        Loc.T(role == Role.Wendigo ? "role.wendigo_goal" : "role.survivor_goal"));
                    break;
                case EventType.PhaseStarted:
                    bool night = (Phase)e.A == Phase.Night;
                    ShowSky((Phase)e.A);
                    _feed.Header(Txt.Of(night ? "ui.night_n" : "ui.day_n", e.B));
                    _feed.Toast(Txt.Of(night ? "msg.night_falls" : "ui.day_n", e.B), 3f, journal: false);
                    break;
                case EventType.TurnStarted:
                    FX(FXEventType.OnPlayerTurn, e.Actor);
                    Feedback.Turn(Slot(e.Actor));
                    break;
                // Another player's plays were shown by the showcase (which also writes them in the journal).
                case EventType.CardPlayed:
                    Feedback.Acted(Slot(e.Actor));
                    if (IsMe(e.Actor))
                        _feed.Log(e.Card == CardKind.WendigoAttack ? Txt.Of("log.you_attack", N(e.Target))
                            : e.Target >= 0 ? Txt.Of("log.you_play_on", CardNames.Of(e.Card), N(e.Target)) : Txt.Of("log.you_play", CardNames.Of(e.Card)));
                    break;
                case EventType.PlayerActed:
                    Feedback.Acted(Slot(e.Actor));
                    break;
                // Your own new card flies into the hand; another player's draw shows only its deck (the card is secret).
                case EventType.CardDrawn:
                    if (IsMe(e.Actor)) _feed.Log(Txt.Of("log.you_draw", CardNames.Of(e.Card)));
                    else
                    {
                        Feedback.Acted(Slot(e.Actor));
                        _feed.Log(Txt.Of(e.A == (int)DeckType.Resource ? "log.draws_resource" : "log.draws_action", N(e.Actor)));
                    }
                    break;
                case EventType.FaceDownPlaced:
                    Feedback.Acted(Slot(e.Actor));
                    if (IsMe(e.Actor)) Toast(Txt.Of("msg.facedown_placed", CardNames.Of(e.Card)));
                    break;
                case EventType.CardDiscarded:
                    if (!IsMe(e.Actor)) Feedback.Acted(Slot(e.Actor));
                    break;
                case EventType.Harvested:
                    if (IsMe(e.Target)) FX(e.Resource == Resource.Food ? FXEventType.OnFarmFood : FXEventType.OnFarmWood, e.Target);
                    Feedback.Resource(Slot(e.Target), e.Resource, e.A);
                    Toast(Who(e.Target, "msg.harvest.you", "msg.harvest.other", e.A, Res(e.Resource, e.A)));
                    break;
                case EventType.HarvestBlocked:
                    Feedback.Word(Slot(e.Target), Loc.T("word.sabotaged"), bad: true);
                    Toast(Who(e.Target, "msg.harvest_blocked.you", "msg.harvest_blocked.other", Res(e.Resource)));
                    break;
                case EventType.RitualAdded:
                    if (e.Actor >= 0)
                    {
                        FX(e.Resource == Resource.Food ? FXEventType.OnBuildRitualFood : FXEventType.OnBuildRitualWood, e.Actor);
                        Feedback.Resource(Slot(e.Actor), e.Resource, -e.A);
                    }
                    Toast(e.Actor < 0 ? Txt.Of("msg.ritual_night", e.A, Res(e.Resource, e.A))
                        : Who(e.Actor, "msg.offer.you", "msg.offer.other", e.A, Res(e.Resource, e.A)));
                    break;
                case EventType.RitualFakesRevealed:
                    FX(FXEventType.OnRitualFakeComplete);
                    Toast(Txt.Of("msg.fakes_revealed", e.A + e.B), 4f);
                    break;
                case EventType.Stolen:
                    if (IsMe(e.Target)) FX(e.Resource == Resource.Food ? FXEventType.OnStolenFood : FXEventType.OnStolenWood, e.Target);
                    else if (IsMe(e.Actor)) FX(e.Resource == Resource.Food ? FXEventType.OnStealFood : FXEventType.OnStealWood, e.Target);
                    Feedback.Resource(Slot(e.Target), e.Resource, -1);
                    if (e.Actor >= 0) Feedback.Resource(Slot(e.Actor), e.Resource, 1);
                    Toast(e.Actor < 0 ? Who(e.Target, "msg.stolen_night.you", "msg.stolen_night.other", Res(e.Resource))
                        : Txt.Of("msg.stole", N(e.Actor), N(e.Target), Res(e.Resource)));
                    break;
                case EventType.StealBlocked:
                    Feedback.Word(Slot(e.Target), Loc.T("word.antitheft"));
                    Toast(Who(e.Target, "msg.steal_blocked.you", "msg.steal_blocked.other"));
                    break;
                case EventType.StealFailed:
                    Toast(Txt.Of("msg.steal_failed", N(e.Target), Res(e.Resource)));
                    break;
                case EventType.Damaged:
                    Feedback.Hp(Slot(e.Target), -e.A);
                    Toast(Who(e.Target, "msg.damaged.you", "msg.damaged.other", e.A), 3f);
                    break;
                case EventType.Healed:
                    if (IsMe(e.Target)) FX(FXEventType.OnHealVFX, e.Target);
                    Feedback.Hp(Slot(e.Target), e.A);
                    Toast(Who(e.Target, "msg.healed.you", "msg.healed.other", e.A));
                    break;
                case EventType.Dodged:
                    Feedback.Word(Slot(e.Target), Loc.T("word.dodge"));
                    Toast(Who(e.Target, "msg.dodged.you", "msg.dodged.other"));
                    break;
                case EventType.TrapTriggered:
                    Feedback.Word(Slot(e.Target), Loc.T("word.trap"));
                    Toast(Who(e.Target, "msg.trap.you", "msg.trap.other"));
                    break;
                case EventType.BountyTriggered:
                    Feedback.Resource(Slot(e.Target), Resource.Food, e.A);
                    Feedback.Resource(Slot(e.Target), Resource.Wood, e.B);
                    Toast(Who(e.Target, "msg.bounty.you", "msg.bounty.other", e.A, e.B));
                    break;
                case EventType.SacrificeTriggered:
                    Feedback.Word(Slot(e.Actor), Loc.T("word.sacrifice"), bad: true);
                    Toast(Txt.Of("msg.sacrifice", N(e.Actor), N(e.Target)), 3f);
                    break;
                case EventType.BrawlTriggered:
                    Feedback.Word(Slot(e.Actor), Loc.T("word.brawl"));
                    Toast(Who(e.Actor, "msg.brawl.you", "msg.brawl.other"));
                    break;
                case EventType.Died:
                    FX(IsMe(e.Target) ? FXEventType.OnPlayerDeath : FXEventType.OnOtherPlayerDeath, e.Target);
                    Toast(Who(e.Target, "msg.died.you", "msg.died.other", Txt.Of((Role)e.A == Role.Wendigo ? "msg.was_wendigo" : "msg.was_survivor")), 4f);
                    break;
                case EventType.Ate:
                    Feedback.Resource(Slot(e.Target), Resource.Food, -1);
                    if (IsMe(e.Target)) { FX(FXEventType.OnEatFood, e.Target); Toast(Txt.Of("msg.ate")); }
                    break;
                case EventType.Starved:
                    Feedback.Word(Slot(e.Target), Loc.T("word.starved"), bad: true);
                    Toast(Who(e.Target, "msg.starved.you", "msg.starved.other"));
                    break;
                case EventType.Sabotaged:
                    Toast(Txt.Of(e.Resource == Resource.Food ? "msg.sabotaged.food" : "msg.sabotaged.wood"), 4f);
                    break;
                case EventType.SabotageCleared:
                    Toast(Txt.Of(e.Resource == Resource.Food ? "msg.sabotage_cleared.food" : "msg.sabotage_cleared.wood"));
                    break;
                case EventType.TrapsDestroyed:
                    Toast(Txt.Of("msg.traps_destroyed", e.A));
                    break;
                case EventType.FaceDownExpired:
                    Toast(Txt.Of("msg.expired", CardNames.Of(e.Card)));
                    break;
                case EventType.Silenced:
                    Feedback.Word(Slot(e.Target), Loc.T("word.silence"), bad: true);
                    Toast(Who(e.Target, "msg.silenced.you", "msg.silenced.other"), 3f);
                    break;
                case EventType.MotivationGained:
                    Feedback.Word(Slot(e.Actor), Loc.T("word.plus_ap"));
                    Toast(Who(e.Actor, "msg.motivation.you", "msg.motivation.other"));
                    break;
                case EventType.VoteStarted:
                    Toast(e.Actor < 0 ? Txt.Of("msg.vote_village") : Txt.Of("msg.vote_started", N(e.Actor), CardNames.Of(e.Card)), 3f);
                    break;
                case EventType.VoteCast:
                    Feedback.Acted(Slot(e.Actor));
                    break;
                case EventType.VoteResolved:
                    if (e.Target >= 0) Feedback.Word(Slot(e.Target), Loc.T("word.designated"), bad: e.Card == CardKind.GroupAttack);
                    Toast(e.Target < 0 ? Txt.Of("msg.vote_tie") : Txt.Of("msg.vote_result", N(e.Target)), 3f);
                    break;
                case EventType.DivinationReveal:
                    AddReveal(Loc.T("reveal.divination", Name(e.Actor)), Name(e.Target), e.Cards);
                    break;
                case EventType.SpyReveal:
                    AddReveal(CardNames.Of(CardKind.Spy).ToString(), Loc.T("reveal.spy_label", Name(e.Target)),
                        e.Card == CardKind.None ? Array.Empty<byte>() : new[] { (byte)e.Card },
                        e.Card == CardKind.None ? Loc.T("reveal.spy_empty") : null);
                    break;
                case EventType.NightActionsReveal:
                    AddReveal(CardNames.Of(CardKind.DarkTrick).ToString(), Loc.T("reveal.darktrick_label", Name(e.Target)), e.Cards,
                        e.Cards.Length == 0 ? Loc.T("reveal.darktrick_empty") : null);
                    break;
                case EventType.DecoyUsed:
                    Toast(Txt.Of("msg.decoy_used", e.A + e.B));
                    break;
                case EventType.GameOver:
                    break;
            }
        }

        private void ShowGameOver()
        {
            if (_gameOverShown) return;
            _gameOverShown = true;
            CancelPicker();
            if (decksCanvas != null) decksCanvas.SetActive(false);
            bool survivorsWon = _s.Winner == Winner.Survivors;
            bool iAmWendigo = _s.Role == Role.Wendigo;
            foreach (var t in wendigoNameTexts) if (t != null) t.text = Name(_s.WendigoSeat);
            FX(iAmWendigo ? (survivorsWon ? FXEventType.OnWendogoLose : FXEventType.OnWendogoWin)
                          : (survivorsWon ? FXEventType.OnPlayerWin : FXEventType.OnPlayerLose), _s.Seat);
            var why = _s.EndReason switch
            {
                EndReason.RitualCompleted => Txt.Of("end.ritual"),
                EndReason.WendigoKilled => Txt.Of("end.wendigo_killed"),
                EndReason.SurvivorsKilled => Txt.Of("end.survivors_killed"),
                EndReason.TimeOut => Txt.Of("end.timeout"),
                _ => Txt.Literal(""),
            };
            Toast(Txt.Of("msg.game_over", why, N(_s.WendigoSeat)), 15f);
        }

        #endregion

        #region Toasts and reveals

        public void Toast(Txt text, float seconds = 2.5f)
        {
            Debug.Log("[Game] " + text);
            _feed?.Toast(text, seconds);
        }

        private void ClearToasts() => _feed?.ClearToasts();

        private void AddReveal(string title, string label, byte[] cards, string emptyText = null)
        {
            _pendingRevealTitle = title;
            _pendingReveal.Add((emptyText != null ? $"{label} : {emptyText}" : label, cards.Select(c => (CardKind)c).ToArray()));
        }

        private void FlushReveal()
        {
            if (_pendingReveal.Count == 0) return;
            Reveal(_pendingRevealTitle, _pendingReveal.ToList(), null);
            _pendingReveal.Clear();
        }

        /// <summary>Full-screen panel showing cards (Spy, Divination, Dark Trick) or a message (role). Click to close.</summary>
        private void Reveal(string title, List<(string label, CardKind[] cards)> rows, string message)
        {
            EnsureRevealPanel();
            _revealTitle.text = title;
            foreach (Transform child in _revealRows) Destroy(child.gameObject);
            if (message != null) MakeText(_revealRows, message, 34, 900, 120);
            if (rows != null)
                foreach (var (label, cards) in rows)
                {
                    MakeText(_revealRows, label, 30, 900, 50);
                    if (cards.Length == 0) continue;
                    // Cards side by side, centred; smaller when many rows must fit on the screen.
                    float cardHeight = rows.Count >= 3 ? 250 : 300;
                    var row = new GameObject("Cards", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
                    row.transform.SetParent(_revealRows, false);
                    var layout = row.GetComponent<HorizontalLayoutGroup>();
                    layout.spacing = 24;
                    layout.childAlignment = TextAnchor.MiddleCenter;
                    layout.childControlWidth = layout.childControlHeight = true;
                    layout.childForceExpandWidth = layout.childForceExpandHeight = false;
                    var rowSize = row.GetComponent<LayoutElement>();
                    rowSize.preferredWidth = 1000;
                    rowSize.preferredHeight = cardHeight;
                    foreach (var kind in cards)
                    {
                        var img = new GameObject(kind.ToString(), typeof(RectTransform), typeof(RawImage), typeof(LayoutElement));
                        img.transform.SetParent(row.transform, false);
                        var size = img.GetComponent<LayoutElement>();
                        size.preferredWidth = cardHeight * 0.7f;
                        size.preferredHeight = cardHeight;
                        var data = hand.Data(kind);
                        img.GetComponent<RawImage>().texture = data != null ? data.CardVisual : null;
                    }
                }
            _revealPanel.SetActive(true);
            _revealPanel.transform.SetAsLastSibling();
            var cg = _revealPanel.GetComponent<CanvasGroup>();
            cg.alpha = 0;
            LitMotion.LMotion.Create(0f, 1f, 0.25f).Bind(a => { if (cg != null) cg.alpha = a; });
            CloseRevealLater(_revealPanel, 8f).Forget();
        }

        private async UniTaskVoid CloseRevealLater(GameObject panel, float seconds)
        {
            var shownAt = Time.unscaledTime;
            await UniTask.WaitUntil(() => panel == null || !panel.activeSelf || Time.unscaledTime - shownAt > seconds);
            if (panel != null && Time.unscaledTime - shownAt > seconds) panel.SetActive(false);
        }

        private void EnsureRevealPanel()
        {
            if (_revealPanel != null) return;
            var parent = overlayParent != null ? overlayParent : board.transform.root;
            _revealPanel = new GameObject("RevealPanel", typeof(RectTransform), typeof(Image), typeof(Button), typeof(CanvasGroup), typeof(VerticalLayoutGroup));
            _revealPanel.transform.SetParent(parent, false);
            AboveCharacters(_revealPanel.transform, RevealOrder);
            var rt = (RectTransform)_revealPanel.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            _revealPanel.GetComponent<Image>().color = new Color(0.02f, 0.03f, 0.06f, 0.85f);
            _revealPanel.GetComponent<Button>().transition = Selectable.Transition.None;
            _revealPanel.GetComponent<Button>().onClick.AddListener(() => _revealPanel.SetActive(false));
            var layout = _revealPanel.GetComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = 16;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            _revealTitle = MakeText(_revealPanel.transform, "", 52, 1000, 80);
            // Every child states its size (LayoutElement) and the groups place them: nothing overlaps.
            var rows = new GameObject("Rows", typeof(RectTransform), typeof(VerticalLayoutGroup));
            rows.transform.SetParent(_revealPanel.transform, false);
            var rowsLayout = rows.GetComponent<VerticalLayoutGroup>();
            rowsLayout.childAlignment = TextAnchor.MiddleCenter;
            rowsLayout.spacing = 10;
            rowsLayout.childControlWidth = rowsLayout.childControlHeight = true;
            rowsLayout.childForceExpandWidth = rowsLayout.childForceExpandHeight = false;
            _revealRows = rows.transform;
            var hint = MakeText(_revealPanel.transform, "", 24, 600, 40);
            hint.color = new Color(1, 1, 1, 0.6f);
            hint.gameObject.AddComponent<LocalizedText>().Set(Loc.UI, "ui.tap_to_close");
            _revealPanel.SetActive(false);
        }

        private TMP_Text MakeText(Transform parent, string text, float size, float width, float height)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            ((RectTransform)go.transform).sizeDelta = new Vector2(width, height);
            var element = go.GetComponent<LayoutElement>();
            element.preferredWidth = width;
            element.preferredHeight = height;
            var tmp = go.GetComponent<TextMeshProUGUI>();
            if (popupText != null) tmp.font = popupText.font;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;
            return tmp;
        }

        #endregion

        #region Analytics

        private static void Record(CardDataSO card)
        {
            AnalyticsRecord(card.isPassive ? "passiveCardPlayed" : "activeCardPlayed");
            AnalyticsRecord(card.analyticsEvent);
        }

        private static void AnalyticsRecord(string eventName)
        {
            if (string.IsNullOrEmpty(eventName) || AutoSessionBootstrapper.AutoConnect) return;
            try { AnalyticsManager.Instance.RecordEvent(new CustomEvent(eventName)); }
            catch (Exception ex) { Debug.Log($"[Analytics] {eventName} not recorded: {ex.Message}"); }
        }

        #endregion
    }
}
