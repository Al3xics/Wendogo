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
        private string[] _names = Array.Empty<string>();
        private float _snapshotTime;
        private bool _started, _wendigoSkinApplied, _gameOverShown, _drawThenEnd, _voting;
        private int _busy;
        private CancellationTokenSource _pickerCts;
        private ResourcesSelectionUI _resources;
        private int _lastBlocking;

        private string _prompt;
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

        private void Awake()
        {
            Instance = this;
            var canvasRoot = board.GetComponentInParent<Canvas>(true).rootCanvas.transform;
            _feed = new ActionFeed(canvasRoot, board.Font, cardBack);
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
        }

        private void OnDisable()
        {
            CardDropZone.OnCardDropped -= OnCardDropped;
            DeckClickHandler.OnDeckClicked -= OnDeckClicked;
            CardClickHandler.OnCardClicked -= OnCardTapped;
            if (MatchNetwork.Instance != null)
            {
                MatchNetwork.Instance.Synced -= OnSynced;
                MatchNetwork.Instance.NamesReceived -= OnNames;
                MatchNetwork.Instance.Rejected -= OnRejected;
            }
            _pickerCts?.Cancel();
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
            Toast("En attente des autres joueurs...", 30f);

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
            return $"Joueur {NetworkManager.Singleton.LocalClientId + 1}";
        }

        private void OnDisconnected(ulong clientId)
        {
            if (NetworkManager.Singleton == null || clientId != NetworkManager.Singleton.LocalClientId) return;
            if (_s != null && _s.Stage == Stage.Over) return;
            Toast("Connexion à l'hôte perdue.", 10f);
        }

        private void Update()
        {
            if (_s != null)
            {
                float elapsed = Time.realtimeSinceStartup - _snapshotTime;
                float left = _s.Stage == Stage.Vote ? _s.VoteSecondsLeft : _s.TurnSecondsLeft;
                int seconds = Mathf.Max(0, Mathf.CeilToInt(left - elapsed));
                // On the player's turn the end-turn button stands in the timer row and carries the countdown.
                if (_endTurnLabel != null && endTurnButton.gameObject.activeSelf) _endTurnLabel.text = $"Fin du tour  ·  {seconds}";
                if (_pickerPrompt != null && _pickerPrompt.gameObject.activeInHierarchy)
                    _pickerPrompt.text = _voting ? $"{_prompt}\n<size=70%>{seconds} s</size>" : _prompt;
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
            string phase = $"{(_s.Phase == Phase.Night ? "Nuit" : "Jour")} {_s.Day}";
            string label = "Temps restant : ";
            string status;
            if (_s.Stage == Stage.Over) status = "Partie terminée";
            else if (_s.Stage == Stage.Vote)
            {
                status = $"Vote : {(_s.VoteKind == CardKind.GroupHeal ? "soin de groupe" : "attaque groupée")} · {seconds} s";
                label = "Vote : ";
            }
            else if (_s.Stage == Stage.Turn && _s.CurrentSeat >= 0)
            {
                status = _s.IsMyTurn ? $"{phase} · À vous de jouer · {seconds} s" : $"{phase} · Tour de {Name(_s.CurrentSeat)} · {seconds} s";
                if (!_s.IsMyTurn) label = $"Tour de {Name(_s.CurrentSeat)} : ";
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
                    string what = CardNames.Of(e.Card);
                    string caption = e.Target >= 0 && e.Target != e.Actor
                        ? $"{Name(e.Actor)} joue <color=#FFD54D>{what}</color> sur {(IsMe(e.Target) ? "vous" : Name(e.Target))}"
                        : $"{Name(e.Actor)} joue <color=#FFD54D>{what}</color>";
                    return _feed.Showcase(hand.Data(e.Card)?.CardVisual, from, to, caption, hidden: false, pace);
                }
                case EventType.PlayerActed:
                    return _feed.Showcase(null, from, null, $"{Name(e.Actor)} agit dans l'ombre…", hidden: true, pace * 1.3f);
                case EventType.FaceDownPlaced:
                    return _feed.Showcase(null, from, null, $"{Name(e.Actor)} pose une carte face cachée", hidden: true, pace * 1.2f);
                case EventType.CardDiscarded:
                    return _feed.Showcase(null, from, null, $"{Name(e.Actor)} défausse une carte", hidden: true, pace * 1.6f);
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
            if (decksCanvas != null && decksCanvas.activeSelf != needDraw) decksCanvas.SetActive(needDraw);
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
            string wait = !_s.IsMyTurn ? "Pas votre tour" : !_s.Me.Alive ? "Vous êtes mort" : !CanAct ? "Patientez…" : null;
            var play = new CardActions.ButtonState
            {
                Enabled = wait == null && _s.ActionPoints >= cost,
                Detail = wait ?? (_s.ActionPoints < cost ? "Plus de points d'action" : cost == 0 ? "Gratuit" : $"{cost} point d'action"),
            };
            var discard = new CardActions.ButtonState
            {
                Enabled = wait == null && _s.DiscardsLeft > 0,
                Detail = wait ?? (_s.DiscardsLeft > 0 ? $"{_s.DiscardsLeft} restante{(_s.DiscardsLeft > 1 ? "s" : "")}" : "Plus de défausse"),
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
                    var r = await PickResourceType($"Voler quelle ressource à {Name(target)} ?");
                    return r == null ? null : PlayArgs.Steal(target, r.Value);
                }
                case CardInput.ResourceType:
                {
                    string prompt = kind == CardKind.AntiSabotage ? "Quelle ressource libérer du sabotage ?" : "Quelle ressource saboter ?";
                    var r = await PickResourceType(prompt);
                    return r == null ? null : PlayArgs.Of(r.Value);
                }
                case CardInput.Resources:
                {
                    int maxTotal = kind == CardKind.Decoy ? 2 : RitualGoal * 2;
                    var pick = await PickResources(me.Food, me.Wood, 1, maxTotal,
                        kind == CardKind.Decoy ? "Leurre : ressources factices à ajouter au rituel" : "Offrande : ressources à donner au rituel");
                    return pick == null ? null : PlayArgs.Res(pick.Value.food, pick.Value.wood);
                }
                case CardInput.TwoResources:
                {
                    var pick = await PickResources(2, 2, 2, 2, "Prime de sang : 2 ressources gagnées si vous êtes attaqué");
                    return pick == null ? null : PlayArgs.Res(pick.Value.food, pick.Value.wood);
                }
            }
            return null;
        }

        private static string TargetPrompt(CardKind kind) => kind switch
        {
            CardKind.Pillage => "Pillage : qui voler ?",
            CardKind.Silence => "Silence : qui faire taire ?",
            CardKind.Spy => "Coup d'œil : chez qui regarder ?",
            CardKind.Sacrifice => "Sacrifice : qui protéger ?",
            CardKind.DarkTrick => "Ruse obscure : quelles actions de nuit révéler ?",
            CardKind.FightOrFlight => "Combat : qui attaquer ?",
            CardKind.WendigoAttack => "Attaque : quelle victime ?",
            _ => "Choisissez un joueur",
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
                Toast("Complétez votre main avant de finir le tour.");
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
                string what = _s.VoteKind == CardKind.GroupHeal ? "Soin de groupe : qui soigner ?" : "Attaque groupée : qui attaquer ?";
                int target = await PickTarget(LivingSeats(includeMe: true), what, cancellable: false);
                if (target >= 0 && _s.Stage == Stage.Vote)
                {
                    MatchNetwork.Instance.RequestVote(target);
                    Toast($"Vote envoyé contre {Name(target)}.");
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
            _prompt = null;
            UpdateInteractivity();
        }

        private async UniTask<int> PickTarget(List<int> seats, string prompt, bool cancellable = true)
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

        private async UniTask<Resource?> PickResourceType(string prompt)
        {
            var pick = await PickResources(1, 1, 1, 1, prompt + " (viande ou bois)");
            if (pick == null) return null;
            return pick.Value.food > 0 ? Resource.Food : Resource.Wood;
        }

        private async UniTask<(int food, int wood)?> PickResources(int maxFood, int maxWood, int minTotal, int maxTotal, string prompt)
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
            label.text = _prompt;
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
        private string Name(int seat) => seat >= 0 && seat < _names.Length ? _names[seat] : $"Joueur {seat + 1}";

        private List<int> LivingSeats(bool includeMe) =>
            Enumerable.Range(0, _s.Players.Length).Where(i => _s.Players[i].Alive && (includeMe || i != _s.Seat)).ToList();

        private BoardFeedback _feedback;
        private BoardFeedback Feedback => _feedback ??= new BoardFeedback(board);
        private int Slot(int seat) => SlotOfSeat(seat);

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

        /// <summary>Picks the right sentence for "you" or for another player.</summary>
        private string Who(int seat, string you, string other) => IsMe(seat) ? you : string.Format(other, Name(seat));

        private void Handle(NetEvent e, NetSnapshot before)
        {
            if (gameAudio != null) gameAudio.Play(e.Type, e.Card, e.Resource);
            switch (e.Type)
            {
                case EventType.RoleAssigned:
                    var role = (Role)e.A;
                    Reveal(role == Role.Wendigo ? "Vous êtes le Wendigo" : "Vous êtes un Survivant", null,
                        role == Role.Wendigo
                            ? "Tuez les survivants ou empêchez le rituel pendant 6 jours et 6 nuits. Attaquez la nuit."
                            : "Complétez le rituel (6 viandes + 6 bois) ou démasquez et tuez le Wendigo.");
                    break;
                case EventType.PhaseStarted:
                    bool night = (Phase)e.A == Phase.Night;
                    FX(night ? FXEventType.OnTransitionToNight : FXEventType.OnTransitionToDay);
                    _feed.Header(night ? $"Nuit {e.B}" : $"Jour {e.B}");
                    _feed.Toast(night ? $"La nuit {e.B} tombe. Vos actions resteront secrètes jusqu'à l'aube." : $"Jour {e.B}", 3f, journal: false);
                    break;
                case EventType.TurnStarted:
                    FX(FXEventType.OnPlayerTurn, e.Actor);
                    Feedback.Turn(Slot(e.Actor));
                    break;
                // Another player's plays were shown by the showcase (which also writes them in the journal).
                case EventType.CardPlayed:
                    Feedback.Acted(Slot(e.Actor));
                    if (IsMe(e.Actor))
                        _feed.Log(e.Card == CardKind.WendigoAttack ? $"Vous attaquez {Name(e.Target)}."
                            : e.Target >= 0 ? $"Vous jouez {CardNames.Of(e.Card)} sur {Name(e.Target)}." : $"Vous jouez {CardNames.Of(e.Card)}.");
                    break;
                case EventType.PlayerActed:
                    Feedback.Acted(Slot(e.Actor));
                    break;
                case EventType.FaceDownPlaced:
                    Feedback.Acted(Slot(e.Actor));
                    if (IsMe(e.Actor)) Toast($"{CardNames.Of(e.Card)} posée face cachée.");
                    break;
                case EventType.CardDiscarded:
                    if (!IsMe(e.Actor)) Feedback.Acted(Slot(e.Actor));
                    break;
                case EventType.Harvested:
                    if (IsMe(e.Target)) FX(e.Resource == Resource.Food ? FXEventType.OnFarmFood : FXEventType.OnFarmWood, e.Target);
                    Feedback.Resource(Slot(e.Target), e.Resource, e.A);
                    Toast(Who(e.Target, $"+{e.A} {CardNames.Of(e.Resource, e.A)}", $"{{0}} récolte {e.A} {CardNames.Of(e.Resource, e.A)}"));
                    break;
                case EventType.HarvestBlocked:
                    Feedback.Word(Slot(e.Target), "Saboté !", bad: true);
                    Toast(Who(e.Target, $"Récolte de {CardNames.Of(e.Resource)} sabotée !", $"La récolte de {{0}} est sabotée !"));
                    break;
                case EventType.RitualAdded:
                    if (e.Actor >= 0)
                    {
                        FX(e.Resource == Resource.Food ? FXEventType.OnBuildRitualFood : FXEventType.OnBuildRitualWood, e.Actor);
                        Feedback.Resource(Slot(e.Actor), e.Resource, -e.A);
                    }
                    Toast(e.Actor < 0 ? $"Cette nuit, {e.A} {CardNames.Of(e.Resource, e.A)} ont rejoint le rituel."
                        : Who(e.Actor, $"Vous offrez {e.A} {CardNames.Of(e.Resource, e.A)} au rituel", $"{{0}} offre {e.A} {CardNames.Of(e.Resource, e.A)} au rituel"));
                    break;
                case EventType.RitualFakesRevealed:
                    FX(FXEventType.OnRitualFakeComplete);
                    Toast($"Le rituel était truqué ! {e.A + e.B} ressource(s) du Leurre disparaissent.", 4f);
                    break;
                case EventType.Stolen:
                    if (IsMe(e.Target)) FX(e.Resource == Resource.Food ? FXEventType.OnStolenFood : FXEventType.OnStolenWood, e.Target);
                    else if (IsMe(e.Actor)) FX(e.Resource == Resource.Food ? FXEventType.OnStealFood : FXEventType.OnStealWood, e.Target);
                    Feedback.Resource(Slot(e.Target), e.Resource, -1);
                    if (e.Actor >= 0) Feedback.Resource(Slot(e.Actor), e.Resource, 1);
                    Toast(e.Actor < 0 ? Who(e.Target, $"On vous a volé 1 {CardNames.Of(e.Resource)} cette nuit !", $"Quelqu'un a volé 1 {CardNames.Of(e.Resource)} à {{0}} cette nuit")
                        : $"{Name(e.Actor)} vole 1 {CardNames.Of(e.Resource)} à {Name(e.Target)}");
                    break;
                case EventType.StealBlocked:
                    Feedback.Word(Slot(e.Target), "Anti-vol !");
                    Toast(Who(e.Target, "Votre Anti-vol a bloqué un vol !", "L'Anti-vol de {0} bloque un vol !"));
                    break;
                case EventType.StealFailed:
                    Toast($"{Name(e.Target)} n'a pas de {CardNames.Of(e.Resource)} : vol raté.");
                    break;
                case EventType.Damaged:
                    Feedback.Hp(Slot(e.Target), -e.A);
                    Toast(Who(e.Target, $"Vous perdez {e.A} PV !", $"{{0}} perd {e.A} PV"), 3f);
                    break;
                case EventType.Healed:
                    if (IsMe(e.Target)) FX(FXEventType.OnHealVFX, e.Target);
                    Feedback.Hp(Slot(e.Target), e.A);
                    Toast(Who(e.Target, $"Vous regagnez {e.A} PV", $"{{0}} regagne {e.A} PV"));
                    break;
                case EventType.Dodged:
                    Feedback.Word(Slot(e.Target), "Esquive !");
                    Toast(Who(e.Target, "Vous fuyez : l'attaque vous rate !", "{0} fuit : l'attaque le rate !"));
                    break;
                case EventType.TrapTriggered:
                    Feedback.Word(Slot(e.Target), "Piège !");
                    Toast(Who(e.Target, "Votre Piège réduit les dégâts !", "Un Piège protège {0} !"));
                    break;
                case EventType.BountyTriggered:
                    Feedback.Resource(Slot(e.Target), Resource.Food, e.A);
                    Feedback.Resource(Slot(e.Target), Resource.Wood, e.B);
                    Toast(Who(e.Target, $"Prime de sang : +{e.A} viande, +{e.B} bois (et +1 dégât)", "La Prime de sang de {0} se déclenche"));
                    break;
                case EventType.SacrificeTriggered:
                    Feedback.Word(Slot(e.Actor), "Sacrifice !", bad: true);
                    Toast($"{Name(e.Actor)} se sacrifie pour {Name(e.Target)} !", 3f);
                    break;
                case EventType.BrawlTriggered:
                    Feedback.Word(Slot(e.Actor), "Bagarre +1");
                    Toast(Who(e.Actor, "Bagarre : +1 dégât !", "Bagarre : {0} frappe plus fort !"));
                    break;
                case EventType.Died:
                    FX(IsMe(e.Target) ? FXEventType.OnPlayerDeath : FXEventType.OnOtherPlayerDeath, e.Target);
                    Toast(Who(e.Target, "Vous êtes mort.", "{0} est mort") + ((Role)e.A == Role.Wendigo ? " C'était le Wendigo !" : " C'était un survivant."), 4f);
                    break;
                case EventType.Ate:
                    Feedback.Resource(Slot(e.Target), Resource.Food, -1);
                    if (IsMe(e.Target)) { FX(FXEventType.OnEatFood, e.Target); Toast("Vous mangez 1 viande."); }
                    break;
                case EventType.Starved:
                    Feedback.Word(Slot(e.Target), "Affamé", bad: true);
                    Toast(Who(e.Target, "Rien à manger : vous perdez 1 PV.", "{0} n'a rien à manger"));
                    break;
                case EventType.Sabotaged:
                    Toast($"Sabotage ! Personne ne peut récolter de {CardNames.Of(e.Resource)} pendant une nuit et un jour.", 4f);
                    break;
                case EventType.SabotageCleared:
                    Toast($"Le sabotage du {CardNames.Of(e.Resource)} est levé.");
                    break;
                case EventType.TrapsDestroyed:
                    Toast($"Tous les pièges sont détruits ({e.A}).");
                    break;
                case EventType.FaceDownExpired:
                    Toast($"{CardNames.Of(e.Card)} a expiré.");
                    break;
                case EventType.Silenced:
                    Feedback.Word(Slot(e.Target), "Silence", bad: true);
                    Toast(Who(e.Target, "Vous êtes réduit au silence pour une journée.", "{0} est réduit au silence pour une journée."), 3f);
                    break;
                case EventType.MotivationGained:
                    Feedback.Word(Slot(e.Actor), "+1 PA");
                    Toast(Who(e.Actor, "Motivation : +1 point d'action", "{0} gagne 1 point d'action"));
                    break;
                case EventType.VoteStarted:
                    Toast(e.Actor < 0
                        ? "Le village se réunit : vote d'attaque groupée !"
                        : $"{Name(e.Actor)} lance un vote : {CardNames.Of(e.Card)}", 3f);
                    break;
                case EventType.VoteCast:
                    Feedback.Acted(Slot(e.Actor));
                    break;
                case EventType.VoteResolved:
                    if (e.Target >= 0) Feedback.Word(Slot(e.Target), "Désigné !", bad: e.Card == CardKind.GroupAttack);
                    Toast(e.Target < 0 ? "Égalité : le vote n'a aucun effet." : $"Le vote désigne {Name(e.Target)}.", 3f);
                    break;
                case EventType.DivinationReveal:
                    AddReveal($"Divination de {Name(e.Actor)}", Name(e.Target), e.Cards);
                    break;
                case EventType.SpyReveal:
                    AddReveal("Coup d'œil", $"Carte face cachée de {Name(e.Target)}",
                        e.Card == CardKind.None ? Array.Empty<byte>() : new[] { (byte)e.Card },
                        e.Card == CardKind.None ? "Aucune carte face cachée." : null);
                    break;
                case EventType.NightActionsReveal:
                    AddReveal("Ruse obscure", $"Actions de {Name(e.Target)} la nuit dernière", e.Cards,
                        e.Cards.Length == 0 ? "Aucune action." : null);
                    break;
                case EventType.DecoyUsed:
                    Toast($"Leurre : {e.A + e.B} fausse(s) ressource(s) ajoutée(s) au rituel.");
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
            string why = _s.EndReason switch
            {
                EndReason.RitualCompleted => "Le rituel est accompli.",
                EndReason.WendigoKilled => "Le Wendigo est mort.",
                EndReason.SurvivorsKilled => "Tous les survivants sont morts.",
                EndReason.TimeOut => "Le Wendigo a survécu 6 jours et 6 nuits.",
                _ => "",
            };
            Toast($"{why} Le Wendigo était {Name(_s.WendigoSeat)}.", 15f);
        }

        #endregion

        #region Toasts and reveals

        public void Toast(string text, float seconds = 2.5f)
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
                    var row = new GameObject("Cards", typeof(RectTransform), typeof(HorizontalLayoutGroup));
                    row.transform.SetParent(_revealRows, false);
                    var layout = row.GetComponent<HorizontalLayoutGroup>();
                    layout.spacing = 20;
                    layout.childAlignment = TextAnchor.MiddleCenter;
                    layout.childControlWidth = layout.childControlHeight = false;
                    ((RectTransform)row.transform).sizeDelta = new Vector2(900, 280);
                    foreach (var kind in cards)
                    {
                        var img = new GameObject(kind.ToString(), typeof(RectTransform), typeof(RawImage));
                        img.transform.SetParent(row.transform, false);
                        ((RectTransform)img.transform).sizeDelta = new Vector2(190, 270);
                        img.GetComponent<RawImage>().texture = hand.Data(kind)?.CardVisual;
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
            layout.childControlWidth = layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            _revealTitle = MakeText(_revealPanel.transform, "", 52, 1000, 80);
            var rows = new GameObject("Rows", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            rows.transform.SetParent(_revealPanel.transform, false);
            var rowsLayout = rows.GetComponent<VerticalLayoutGroup>();
            rowsLayout.childAlignment = TextAnchor.MiddleCenter;
            rowsLayout.spacing = 8;
            rowsLayout.childControlWidth = rowsLayout.childControlHeight = false;
            rows.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            ((RectTransform)rows.transform).sizeDelta = new Vector2(1000, 0);
            _revealRows = rows.transform;
            MakeText(_revealPanel.transform, "(toucher pour fermer)", 24, 600, 40).color = new Color(1, 1, 1, 0.6f);
            _revealPanel.SetActive(false);
        }

        private TMP_Text MakeText(Transform parent, string text, float size, float width, float height)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            ((RectTransform)go.transform).sizeDelta = new Vector2(width, height);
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
