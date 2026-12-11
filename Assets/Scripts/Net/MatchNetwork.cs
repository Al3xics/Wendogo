using System;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using Unity.Netcode;
using UnityEngine;
using Wendogo.Rules;

namespace Wendogo
{
    /// <summary>
    /// Network side of a match. The host owns the only <see cref="Match"/> and is the only one to change it;
    /// clients send requests and receive, each, a snapshot and the events they are allowed to see.
    /// </summary>
    public class MatchNetwork : NetworkBehaviour
    {
        public static MatchNetwork Instance { get; private set; }

        [Header("Rules (GDD values)")]
        [SerializeField] private float turnSeconds = 45f;
        [SerializeField] private float voteSeconds = 60f;
        [SerializeField] private int maxDays = 6;
        [Tooltip("A group attack vote every X days. Not in the GDD; 0 disables it.")]
        [SerializeField] private int voteEveryXDays = 2;
        [Tooltip("Seconds the end screen stays before the host returns everybody to the menu (online sessions only).")]
        [SerializeField] private float returnToMenuDelay = 15f;

        // Client side
        public event Action<string[]> NamesReceived;
        public event Action<NetSnapshot, NetEvent[]> Synced;
        public event Action<string> Rejected;
        public string[] Names { get; private set; } = Array.Empty<string>();
        public NetSnapshot Latest { get; private set; }

        // Host side
        private Match _match;
        private readonly Dictionary<ulong, string> _hello = new();
        private readonly Dictionary<ulong, int> _seatOf = new();
        private ulong[] _clientOf = Array.Empty<ulong>();
        private bool _returning;

        /// <summary>The host's match (null on clients). Used by debug tools.</summary>
        public Match ServerMatch => _match;

        public override void OnNetworkSpawn()
        {
            Instance = this;
            if (IsServer) NetworkManager.OnClientDisconnectCallback += OnClientDisconnected;
        }

        public override void OnNetworkDespawn()
        {
            if (IsServer && NetworkManager != null) NetworkManager.OnClientDisconnectCallback -= OnClientDisconnected;
            if (Instance == this) Instance = null;
        }

        private static double Now => Time.realtimeSinceStartupAsDouble;

        private void Update()
        {
            if (!IsServer || _match == null || _match.Stage == Stage.Over) return;
            _match.Tick(Now);
            Flush();
        }

        #region Client -> host

        /// <summary>Called by each client once its scene is ready. The match starts when everybody said hello.</summary>
        public void SendHello(string playerName) => HelloRpc(playerName);

        public void RequestPlay(int uid, PlayArgs a) => PlayCardRpc(uid, a.Target, a.Resource, a.Food, a.Wood);
        public void RequestWendigoAction(CardKind action, PlayArgs a) => WendigoActionRpc(action, a.Target, a.Food, a.Wood);
        public void RequestDiscard(int uid) => DiscardRpc(uid);
        public void RequestDraw(DeckType deck) => DrawRpc(deck);
        public void RequestEndTurn() => EndTurnRpc();
        public void RequestVote(int target) => VoteRpc(target);

        [Rpc(SendTo.Server)]
        private void HelloRpc(string playerName, RpcParams p = default)
        {
            ulong id = p.Receive.SenderClientId;
            if (_match != null)
            {
                // Late joiner or reconnect: they can only watch with what they are allowed to see.
                if (_seatOf.ContainsKey(id)) { NamesRpc(string.Join("\n", _clientOf.Select(c => _hello[c]))); SendSnapshot(id, new List<MatchEvent>()); }
                return;
            }
            _hello[id] = string.IsNullOrWhiteSpace(playerName) ? "" : playerName.Trim(); // blank: clients show "Player N"
            TryStartMatch();
        }

        [Rpc(SendTo.Server)]
        private void PlayCardRpc(int uid, int target, Resource resource, int food, int wood, RpcParams p = default) =>
            Handle(p, seat => _match.PlayCard(seat, uid, new PlayArgs { Target = target, Resource = resource, Food = food, Wood = wood }));

        [Rpc(SendTo.Server)]
        private void WendigoActionRpc(CardKind action, int target, int food, int wood, RpcParams p = default) =>
            Handle(p, seat => _match.UseWendigoAction(seat, action, new PlayArgs { Target = target, Food = food, Wood = wood }));

        [Rpc(SendTo.Server)]
        private void DiscardRpc(int uid, RpcParams p = default) => Handle(p, seat => _match.Discard(seat, uid));

        [Rpc(SendTo.Server)]
        private void DrawRpc(DeckType deck, RpcParams p = default) => Handle(p, seat => _match.Draw(seat, deck));

        [Rpc(SendTo.Server)]
        private void EndTurnRpc(RpcParams p = default) => Handle(p, seat => _match.EndTurn(seat));

        [Rpc(SendTo.Server)]
        private void VoteRpc(int target, RpcParams p = default) => Handle(p, seat => _match.CastVote(seat, target));

        private void Handle(RpcParams p, Func<int, ActionResult> action)
        {
            ulong id = p.Receive.SenderClientId;
            if (_match == null || !_seatOf.TryGetValue(id, out int seat)) return;
            var result = action(seat);
            if (!result.Ok)
            {
                Debug.Log($"[Match] seat {seat} request rejected: {result.Error}");
                RejectedRpc(result.Error, RpcTarget.Single(id, RpcTargetUse.Temp));
            }
            Flush(force: !result.Ok);
        }

        #endregion

        #region Host

        private void TryStartMatch()
        {
            int expected = AutoSessionBootstrapper.AutoConnect
                ? AutoSessionBootstrapper.ExpectedPlayersCount
                : NetworkManager.ConnectedClientsIds.Count;
            var ready = NetworkManager.ConnectedClientsIds.Where(_hello.ContainsKey).OrderBy(id => id).ToArray();
            if (ready.Length < Math.Max(2, expected)) return;

            _clientOf = ready;
            _seatOf.Clear();
            for (int i = 0; i < ready.Length; i++) _seatOf[ready[i]] = i;
            var names = ready.Select(id => _hello[id]).ToArray();

            var config = new RulesConfig
            {
                PlayerCount = ready.Length,
                TurnSeconds = turnSeconds,
                VoteSeconds = voteSeconds,
                MaxDays = maxDays,
                VoteEveryXDays = voteEveryXDays,
            };
            _match = new Match(config);
            Debug.Log($"[Match] Starting with {ready.Length} players: {string.Join(", ", names)}");
            NamesRpc(string.Join("\n", names));
            _match.Start(now: Now);
            Flush(force: true);
        }

        private void OnClientDisconnected(ulong clientId)
        {
            if (_match == null || !_seatOf.TryGetValue(clientId, out int seat)) return;
            Debug.Log($"[Match] seat {seat} left the match.");
            _match.Forfeit(seat);
            Flush(force: true);
        }

        private float _lastFlush;
        [Tooltip("When nothing happens, the host re-sends each client its snapshot this often (timer drift).")]
        [SerializeField] private float idleRefreshSeconds = 3f;

        /// <summary>Sends every client its snapshot and the events it may see, when something happened.</summary>
        private void Flush(bool force = false)
        {
            var events = _match.DrainEvents();
            // Nothing happened: clients count the timers down themselves, so only correct their drift now and then.
            // Fewer idle packets is less to resend on a lossy mobile connection.
            if (events.Count == 0 && !force && Time.unscaledTime - _lastFlush < idleRefreshSeconds) return;
            _lastFlush = Time.unscaledTime;
            foreach (var id in _clientOf)
                if (NetworkManager.ConnectedClientsIds.Contains(id)) SendSnapshot(id, events);

            if (_match.Stage == Stage.Over && !_returning && !AutoSessionBootstrapper.AutoConnect)
            {
                _returning = true;
                ReturnToMenuLater().Forget();
            }
        }

        private void SendSnapshot(ulong clientId, List<MatchEvent> events)
        {
            int seat = _seatOf[clientId];
            var snap = BuildSnapshot(seat);
            var visible = events.Where(e => e.IsVisibleTo(seat)).Select(NetEvent.From).ToArray();
            SyncRpc(snap, visible, RpcTarget.Single(clientId, RpcTargetUse.Temp));
        }

        private NetSnapshot BuildSnapshot(int seat)
        {
            var m = _match;
            var me = m.Player(seat);
            var s = new NetSnapshot
            {
                Seat = seat,
                Role = me.Role,
                Stage = m.Stage,
                Phase = m.Phase,
                Day = m.Day,
                CurrentSeat = m.CurrentSeat,
                ActionPoints = m.ActionPoints,
                DiscardsLeft = m.DiscardsLeft,
                TurnSecondsLeft = (float)m.TurnSecondsLeft,
                VoteSecondsLeft = (float)m.VoteSecondsLeft,
                VoteKind = m.VoteKind,
                HasVoted = m.HasVoted(seat),
                WendigoAttackUsed = m.WendigoAttackUsed,
                CanDecoy = m.CanUseDecoy(seat),
                RitualFood = m.RitualFoodShown,
                RitualWood = m.RitualWoodShown,
                SabotageFood = m.IsSabotagePublic(Resource.Food),
                SabotageWood = m.IsSabotagePublic(Resource.Wood),
                ActionDeck = m.ActionDeckCount,
                ResourceDeck = m.ResourceDeckCount,
                Winner = m.Winner,
                EndReason = m.EndReason,
                WendigoSeat = m.Stage == Stage.Over || me.Role == Role.Wendigo ? m.WendigoSeat : -1,
                Players = new NetPlayer[m.Players.Length],
                HandUids = me.Hand.Select(c => c.Uid).ToArray(),
                HandKinds = me.Hand.Select(c => (byte)c.Kind).ToArray(),
                FaceDown = m.SelfFaceDown(seat).Select(c => (byte)c.Kind).ToArray(),
                FaceDownTurns = m.SelfFaceDown(seat).Select(c => (byte)(c.ExpiresAtPhase > 0 ? Math.Max(0, c.ExpiresAtPhase - m.PhaseIndex) : 0)).ToArray(),
            };
            for (int i = 0; i < m.Players.Length; i++)
            {
                var v = i == seat ? m.SelfView(i) : m.PublicView(i);
                s.Players[i] = new NetPlayer
                {
                    Hp = v.Hp, Food = v.Food, Wood = v.Wood, FaceDown = v.FaceDownCount,
                    Alive = v.Alive, Silenced = m.IsSilenced(i) && m.Phase == Phase.Day,
                };
            }
            return s;
        }

        private async UniTaskVoid ReturnToMenuLater()
        {
            await UniTask.Delay(TimeSpan.FromSeconds(returnToMenuDelay), ignoreTimeScale: true);
            if (this != null && IsServer && ServerManager.Instance != null) ServerManager.Instance.ReturnToMenu();
        }

        #endregion

        #region Host -> clients

        [Rpc(SendTo.ClientsAndHost)]
        private void NamesRpc(string names)
        {
            Names = names.Split('\n');
            NamesReceived?.Invoke(Names);
        }

        [Rpc(SendTo.SpecifiedInParams)]
        private void SyncRpc(NetSnapshot snapshot, NetEvent[] events, RpcParams p)
        {
            Latest = snapshot;
            Synced?.Invoke(snapshot, events);
        }

        [Rpc(SendTo.SpecifiedInParams)]
        private void RejectedRpc(string reason, RpcParams p) => Rejected?.Invoke(reason);

        #endregion
    }
}
