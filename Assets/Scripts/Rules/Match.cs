using System;
using System.Collections.Generic;
using System.Linq;

namespace Wendogo.Rules
{
    /// <summary>What one player looks like from some point of view.</summary>
    public struct PlayerView
    {
        public int Hp, Food, Wood, FaceDownCount;
        public bool Alive;
    }

    public sealed class PlayerState
    {
        public int Seat;
        public Role Role;
        public int Hp, Food, Wood;
        public bool Dead;
        public readonly List<CardInstance> Hand = new();
        public readonly List<FaceDownCard> FaceDown = new();
        public int SilencedPhase = -1;
        public int FleeingPhase = -1;
        public bool IsAlive => !Dead;
    }

    /// <summary>
    /// The whole Wendigo rule set (GDD_Wendigo.pdf), with no Unity or network code.
    /// The host owns one instance and feeds it player requests and the clock; clients only ever
    /// see the views and events it produces.
    ///
    /// Night secrecy (GDD p.12): effects apply to the true state at once, but the public view is
    /// frozen at nightfall and each player's own view only follows their own actions. Both catch up
    /// with the true state at dawn, when the deferred public events are released.
    /// </summary>
    public sealed class Match
    {
        public readonly RulesConfig Config;
        private readonly Random _rng;
        private int _nextUid = 1;

        public PlayerState[] Players { get; private set; } = Array.Empty<PlayerState>();
        public Stage Stage { get; private set; } = Stage.NotStarted;
        public Phase Phase { get; private set; } = Phase.Day;
        public int PhaseIndex { get; private set; }
        public int Day => PhaseIndex / 2 + 1;
        public Winner Winner { get; private set; }
        public EndReason EndReason { get; private set; }

        // Turn state
        private readonly List<int> _order = new();
        private int _orderPos = -1;
        public int CurrentSeat { get; private set; } = -1;
        public int ActionPoints { get; private set; }
        public int DiscardsLeft { get; private set; }
        public double TurnDeadline { get; private set; }
        private double _pausedTurnRemaining = -1;
        public bool WendigoAttackUsed { get; private set; }
        public IReadOnlyList<int> TurnOrder => _order;

        // Decks
        private readonly List<CardKind> _actionDeck = new(), _resourceDeck = new();
        private readonly List<CardKind> _actionDiscard = new(), _resourceDiscard = new();
        public int ActionDeckCount => _actionDeck.Count;
        public int ResourceDeckCount => _resourceDeck.Count;

        // Ritual: true = real resource, false = Wendigo decoy (GDD p.12)
        private readonly List<bool> _ritualFood = new(), _ritualWood = new();
        private int _publicRitualFood, _publicRitualWood;
        public int RitualFoodShown => _publicRitualFood;
        public int RitualWoodShown => _publicRitualWood;
        public int RitualRealFood => _ritualFood.Count(x => x);
        public int RitualRealWood => _ritualWood.Count(x => x);
        public int RitualFakeFood => _ritualFood.Count(x => !x);
        public int RitualFakeWood => _ritualWood.Count(x => !x);

        // Sabotage (Ruse Obscure, Wendigo side): resource -> phase index at which it ends
        private readonly int[] _sabotageUntil = { -1, -1 };
        private readonly bool[] _publicSabotage = new bool[2];
        public bool IsSabotaged(Resource r) => _sabotageUntil[(int)r] > PhaseIndex;
        public bool IsSabotagePublic(Resource r) => _publicSabotage[(int)r];

        // Views
        private PlayerView[] _public = Array.Empty<PlayerView>();
        private PlayerView[] _self = Array.Empty<PlayerView>();
        private List<FaceDownCard>[] _selfFaceDown = Array.Empty<List<FaceDownCard>>();

        // Night bookkeeping
        private readonly List<MatchEvent> _dawnEvents = new();
        private List<CardKind>[] _nightActions = Array.Empty<List<CardKind>>();
        private List<CardKind>[] _lastNightActions = Array.Empty<List<CardKind>>();
        private int _actingSeat = -1;

        // Votes and dawn interrupts
        private sealed class Pending
        {
            public CardKind Kind;  // GroupAttack / GroupHeal = vote, Divination = reveal, DarkTrick = night actions reveal
            public int Caster = -1;
            public int Target = -1;
        }
        private readonly Queue<Pending> _interrupts = new();
        private readonly List<Pending> _nightQueue = new();
        public CardKind VoteKind { get; private set; }
        public int VoteCaster { get; private set; } = -1;
        public double VoteDeadline { get; private set; }
        private readonly Dictionary<int, int> _ballots = new();
        private bool _resumeTurnAfterInterrupts;
        private int _lastPeriodicVoteDay = 1;

        private readonly List<MatchEvent> _events = new();
        private double _now;

        public Match(RulesConfig config = null, int seed = 0)
        {
            Config = config ?? new RulesConfig();
            _rng = seed == 0 ? new Random() : new Random(seed);
        }

        #region Queries

        public PlayerState Player(int seat) => Players[seat];
        public PlayerView PublicView(int seat) => _public[seat];
        public PlayerView SelfView(int seat) => _self[seat];
        public IReadOnlyList<FaceDownCard> SelfFaceDown(int seat) => _selfFaceDown[seat];
        public int WendigoSeat => Players.First(p => p.Role == Role.Wendigo).Seat;
        public bool IsSilenced(int seat) => Players[seat].SilencedPhase == PhaseIndex;
        public bool HasVoted(int seat) => _ballots.ContainsKey(seat);
        public IEnumerable<int> EligibleVoters => Players.Where(p => p.IsAlive && !IsSilenced(p.Seat)).Select(p => p.Seat);
        public IReadOnlyDictionary<int, int> Ballots => _ballots;

        public bool CanUseDecoy(int seat)
        {
            var p = Players[seat];
            return p.Role == Role.Wendigo && p.Food + p.Wood == 2;
        }

        /// <summary>Events produced since the last call, in order.</summary>
        public List<MatchEvent> DrainEvents()
        {
            var list = new List<MatchEvent>(_events);
            _events.Clear();
            return list;
        }

        #endregion

        #region Setup

        /// <summary>Starts a match. <paramref name="wendigoSeat"/> -1 picks the Wendigo at random (GDD p.8).</summary>
        public void Start(int wendigoSeat = -1, IList<int> turnOrder = null, double now = 0)
        {
            if (Stage != Stage.NotStarted) throw new InvalidOperationException("Match already started.");
            _now = now;
            int n = Config.PlayerCount;
            if (wendigoSeat < 0) wendigoSeat = _rng.Next(n);

            Players = new PlayerState[n];
            _public = new PlayerView[n];
            _self = new PlayerView[n];
            _selfFaceDown = new List<FaceDownCard>[n];
            _nightActions = new List<CardKind>[n];
            _lastNightActions = new List<CardKind>[n];
            for (int i = 0; i < n; i++)
            {
                Players[i] = new PlayerState
                {
                    Seat = i,
                    Role = i == wendigoSeat ? Role.Wendigo : Role.Survivor,
                    Hp = Config.MaxHp,
                };
                _selfFaceDown[i] = new List<FaceDownCard>();
                _nightActions[i] = new List<CardKind>();
                _lastNightActions[i] = new List<CardKind>();
            }

            FillDeck(_actionDeck, Config.ActionDeck);
            FillDeck(_resourceDeck, Config.ResourceDeck);

            _order.Clear();
            if (turnOrder != null) _order.AddRange(turnOrder);
            else
            {
                _order.AddRange(Enumerable.Range(0, n));
                Shuffle(_order);
            }

            Emit(new MatchEvent { Type = EventType.MatchStarted });
            foreach (var p in Players)
                Emit(new MatchEvent { Type = EventType.RoleAssigned, Target = p.Seat, A = (int)p.Role, Audience = new[] { p.Seat } });

            // GDD p.16: everybody starts with 3 action cards and 2 resource cards.
            foreach (var p in Players)
            {
                for (int i = 0; i < Config.StartingActionCards; i++) DrawInto(p, DeckType.Action, silent: true);
                for (int i = 0; i < Config.StartingResourceCards; i++) DrawInto(p, DeckType.Resource, silent: true);
            }

            Phase = Phase.Day;
            PhaseIndex = 0;
            SyncViews();
            Emit(new MatchEvent { Type = EventType.PhaseStarted, A = (int)Phase.Day, B = 1 });
            Stage = Stage.Turn;
            _orderPos = -1;
            AdvanceToNextTurn();
        }

        private void FillDeck(List<CardKind> deck, Dictionary<CardKind, int> composition)
        {
            deck.Clear();
            foreach (var kv in composition)
                for (int i = 0; i < kv.Value; i++) deck.Add(kv.Key);
            Shuffle(deck);
        }

        private void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = _rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        #endregion

        #region Clock

        /// <summary>Advances timers. Call regularly with a monotonic time in seconds.</summary>
        public void Tick(double now)
        {
            _now = now;
            if (Stage == Stage.Turn && now >= TurnDeadline) EndTurnInternal();
            else if (Stage == Stage.Vote && now >= VoteDeadline) ResolveVote();
        }

        public double TurnSecondsLeft => Stage == Stage.Turn ? Math.Max(0, TurnDeadline - _now) : Math.Max(0, _pausedTurnRemaining);
        public double VoteSecondsLeft => Stage == Stage.Vote ? Math.Max(0, VoteDeadline - _now) : 0;

        #endregion

        #region Player requests

        public ActionResult PlayCard(int seat, int uid, PlayArgs args)
        {
            var check = CheckTurn(seat);
            if (!check.Ok) return check;
            var p = Players[seat];
            int index = p.Hand.FindIndex(c => c.Uid == uid);
            if (index < 0) return ActionResult.Fail("Card not in hand.");
            var card = p.Hand[index];
            if (ActionPoints < CardRules.Cost(card.Kind)) return ActionResult.Fail("Not enough action points.");
            var valid = Validate(p, card.Kind, args);
            if (!valid.Ok) return valid;

            p.Hand.RemoveAt(index);
            ActionPoints -= CardRules.Cost(card.Kind);
            Resolve(p, card, args);
            AfterAction();
            return ActionResult.Success;
        }

        public ActionResult UseWendigoAction(int seat, CardKind action, PlayArgs args)
        {
            var check = CheckTurn(seat);
            if (!check.Ok) return check;
            var p = Players[seat];
            if (p.Role != Role.Wendigo) return ActionResult.Fail("Only the Wendigo has these actions.");
            if (!CardRules.IsWendigoButton(action)) return ActionResult.Fail("Not a Wendigo action.");
            if (ActionPoints < 1) return ActionResult.Fail("Not enough action points.");
            if (action == CardKind.WendigoAttack)
            {
                if (Phase != Phase.Night) return ActionResult.Fail("The Wendigo attacks only at night.");
                if (WendigoAttackUsed) return ActionResult.Fail("Already attacked this night.");
            }
            var valid = Validate(p, action, args);
            if (!valid.Ok) return valid;

            ActionPoints -= 1;
            if (action == CardKind.WendigoAttack) WendigoAttackUsed = true;
            Resolve(p, new CardInstance(0, action), args);
            AfterAction();
            return ActionResult.Success;
        }

        public ActionResult Discard(int seat, int uid)
        {
            var check = CheckTurn(seat);
            if (!check.Ok) return check;
            if (DiscardsLeft <= 0) return ActionResult.Fail("No discards left this turn.");
            var p = Players[seat];
            int index = p.Hand.FindIndex(c => c.Uid == uid);
            if (index < 0) return ActionResult.Fail("Card not in hand.");
            var card = p.Hand[index];
            p.Hand.RemoveAt(index);
            DiscardPile(card.Kind).Add(card.Kind);
            DiscardsLeft--;
            Emit(new MatchEvent { Type = EventType.CardDiscarded, Actor = seat, Card = card.Kind, Audience = new[] { seat } });
            Emit(new MatchEvent { Type = EventType.CardDiscarded, Actor = seat, Audience = Others(seat) });
            AfterAction();
            return ActionResult.Success;
        }

        /// <summary>Draws one card into a hand that has fewer than the hand size (GDD p.14).</summary>
        public ActionResult Draw(int seat, DeckType deck)
        {
            var check = CheckTurn(seat);
            if (!check.Ok) return check;
            var p = Players[seat];
            if (p.Hand.Count >= Config.HandSize) return ActionResult.Fail("Hand is full.");
            if (!DrawInto(p, deck, silent: false)) return ActionResult.Fail("Both decks are empty.");
            AfterAction();
            return ActionResult.Success;
        }

        public ActionResult EndTurn(int seat)
        {
            var check = CheckTurn(seat);
            if (!check.Ok) return check;
            EndTurnInternal();
            return ActionResult.Success;
        }

        public ActionResult CastVote(int voter, int target)
        {
            if (Stage != Stage.Vote) return ActionResult.Fail("No vote in progress.");
            if (voter < 0 || voter >= Players.Length || !Players[voter].IsAlive) return ActionResult.Fail("Dead players cannot vote.");
            if (IsSilenced(voter)) return ActionResult.Fail("Silenced players cannot vote.");
            if (_ballots.ContainsKey(voter)) return ActionResult.Fail("Already voted.");
            if (target < 0 || target >= Players.Length || !Players[target].IsAlive) return ActionResult.Fail("Invalid vote target.");
            _ballots[voter] = target;
            Emit(new MatchEvent { Type = EventType.VoteCast, Actor = voter });
            if (EligibleVoters.All(_ballots.ContainsKey)) ResolveVote();
            return ActionResult.Success;
        }

        /// <summary>A player left the match: they die at once (their seat cannot be filled).</summary>
        public void Forfeit(int seat)
        {
            if (Stage == Stage.Over || Stage == Stage.NotStarted) return;
            var p = Players[seat];
            if (p.Dead) return;
            bool wasCurrent = Stage == Stage.Turn && CurrentSeat == seat;
            p.Hp = 0;
            Kill(p);
            SyncViews();
            if (CheckWin()) return;
            if (Stage == Stage.Vote && EligibleVoters.All(_ballots.ContainsKey)) ResolveVote();
            else if (wasCurrent) EndTurnInternal();
        }

        private ActionResult CheckTurn(int seat)
        {
            if (Stage == Stage.Vote) return ActionResult.Fail("A vote is in progress.");
            if (Stage != Stage.Turn) return ActionResult.Fail("The match is not running.");
            if (seat != CurrentSeat) return ActionResult.Fail("Not your turn.");
            return ActionResult.Success;
        }

        private ActionResult Validate(PlayerState p, CardKind kind, PlayArgs a)
        {
            switch (CardRules.Input(kind, p.Role))
            {
                case CardInput.OtherPlayer:
                    if (!IsTargetable(a.Target) || a.Target == p.Seat) return ActionResult.Fail("Pick another living player.");
                    break;
                case CardInput.AnyPlayer:
                    if (!IsTargetable(a.Target)) return ActionResult.Fail("Pick a living player.");
                    break;
                case CardInput.Resources:
                    if (a.Food < 0 || a.Wood < 0 || a.Food + a.Wood < 1) return ActionResult.Fail("Pick at least one resource.");
                    if (a.Food > p.Food || a.Wood > p.Wood) return ActionResult.Fail("Not enough resources.");
                    if (kind == CardKind.Decoy)
                    {
                        if (!CanUseDecoy(p.Seat)) return ActionResult.Fail("Decoy needs exactly two resources.");
                        if (a.Food + a.Wood > 2) return ActionResult.Fail("Decoy adds one or two resources.");
                    }
                    break;
                case CardInput.TwoResources:
                    if (a.Food < 0 || a.Wood < 0 || a.Food + a.Wood != 2) return ActionResult.Fail("Pick two resources.");
                    break;
            }
            return ActionResult.Success;
        }

        /// <summary>
        /// A player can be targeted if they are alive. At night a player who reached 0 HP still counts as alive
        /// until dawn (their death is not known yet).
        /// </summary>
        private bool IsTargetable(int seat) => seat >= 0 && seat < Players.Length && Players[seat].IsAlive;

        private void AfterAction()
        {
            SyncViews();
            if (Stage == Stage.Over) return;
            CheckRitualDuringDay();
            if (CheckWin()) return;
            if (Stage == Stage.Turn && CurrentSeat >= 0)
            {
                var p = Players[CurrentSeat];
                if (!p.IsAlive) { EndTurnInternal(); return; }
                // Nothing left to do: no action point and a full hand (discards come before the refill).
                if (ActionPoints == 0 && p.Hand.Count >= Config.HandSize)
                    EndTurnInternal();
            }
        }

        #endregion

        #region Card resolution

        private void Resolve(PlayerState p, CardInstance card, PlayArgs a)
        {
            _actingSeat = p.Seat;
            var kind = card.Kind;
            bool night = Phase == Phase.Night;
            if (night) _nightActions[p.Seat].Add(kind);

            if (CardRules.IsFaceDown(kind))
            {
                var fd = new FaceDownCard { Uid = card.Uid, Kind = kind };
                if (kind == CardKind.Sacrifice) fd.ProtectedSeat = a.Target;
                if (kind == CardKind.BloodBounty) { fd.BountyFood = a.Food; fd.BountyWood = a.Wood; }
                if (kind == CardKind.DoubleRation || kind == CardKind.BonusWood) fd.ExpiresAtPhase = PhaseIndex + 2;
                AddFaceDown(p, fd);
                Emit(new MatchEvent { Type = EventType.FaceDownPlaced, Actor = p.Seat, Card = kind, Target = a.Target, Audience = new[] { p.Seat } });
                Emit(new MatchEvent { Type = EventType.FaceDownPlaced, Actor = p.Seat, Audience = Others(p.Seat) }, consequence: true);
                if (night) EmitActedAtNight(p.Seat);
                _actingSeat = -1;
                return;
            }

            if (!CardRules.IsWendigoButton(kind)) DiscardPile(kind).Add(kind);
            AnnouncePlay(p.Seat, kind, a.Target);

            switch (kind)
            {
                case CardKind.Wood1:
                case CardKind.Wood2:
                case CardKind.Food1:
                case CardKind.Food2:
                    Harvest(p, CardRules.HarvestResource(kind), CardRules.HarvestAmount(kind));
                    break;
                case CardKind.Offering:
                    AddToRitual(p, a.Food, a.Wood, real: true);
                    break;
                case CardKind.Decoy:
                    AddToRitual(p, a.Food, a.Wood, real: false);
                    Emit(new MatchEvent { Type = EventType.DecoyUsed, Actor = p.Seat, A = a.Food, B = a.Wood, Audience = new[] { p.Seat } });
                    break;
                case CardKind.Motivation:
                    ActionPoints += 1; // GDD p.49: +1 AP, the card itself is free
                    Emit(new MatchEvent { Type = EventType.MotivationGained, Actor = p.Seat }, consequence: true);
                    break;
                case CardKind.Pillage:
                    Steal(p, Players[a.Target], a.Resource);
                    break;
                case CardKind.Silence:
                    // GDD p.45: a whole day; played at night it starts with the next day.
                    Players[a.Target].SilencedPhase = night ? PhaseIndex + 1 : PhaseIndex;
                    Emit(new MatchEvent { Type = EventType.Silenced, Actor = p.Seat, Target = a.Target }, consequence: true);
                    break;
                case CardKind.Spy:
                    {
                        var target = Players[a.Target];
                        var seen = target.FaceDown.Count == 0 ? CardKind.None : target.FaceDown[_rng.Next(target.FaceDown.Count)].Kind;
                        Emit(new MatchEvent { Type = EventType.SpyReveal, Actor = p.Seat, Target = a.Target, Card = seen, Audience = new[] { p.Seat } });
                        break;
                    }
                case CardKind.FightOrFlight:
                    if (p.Role == Role.Wendigo) DealAttack(p.Seat, Players[a.Target], Config.FightOrFlightDamage, kind);
                    else p.FleeingPhase = PhaseIndex; // GDD p.47: no damage if attacked this turn
                    break;
                case CardKind.WendigoAttack:
                    DealAttack(p.Seat, Players[a.Target], Config.WendigoAttackDamage, kind);
                    break;
                case CardKind.DarkTrick:
                    if (p.Role == Role.Wendigo)
                    {
                        // GDD p.28: nobody can harvest that resource for a night and a day.
                        _sabotageUntil[(int)a.Resource] = PhaseIndex + 2;
                        Emit(new MatchEvent { Type = EventType.Sabotaged, Actor = p.Seat, Resource = a.Resource }, consequence: true);
                    }
                    else if (night) _nightQueue.Add(new Pending { Kind = CardKind.DarkTrick, Caster = p.Seat, Target = a.Target });
                    else RevealNightActions(p.Seat, a.Target, _lastNightActions[a.Target]);
                    break;
                case CardKind.AntiSabotage:
                    if (IsSabotaged(a.Resource))
                    {
                        _sabotageUntil[(int)a.Resource] = -1;
                        Emit(new MatchEvent { Type = EventType.SabotageCleared, Actor = p.Seat, Resource = a.Resource }, consequence: true);
                    }
                    break;
                case CardKind.TrapDestruction:
                    {
                        int destroyed = 0;
                        foreach (var other in Players)
                            destroyed += RemoveFaceDown(other, f => f.Kind == CardKind.Trap);
                        Emit(new MatchEvent { Type = EventType.TrapsDestroyed, Actor = p.Seat, A = destroyed }, consequence: true);
                        break;
                    }
                case CardKind.Divination:
                    if (night) _nightQueue.Add(new Pending { Kind = kind, Caster = p.Seat });
                    else Divination(p.Seat);
                    break;
                case CardKind.GroupAttack:
                case CardKind.GroupHeal:
                    // GDD p.41-42: played at night, the vote happens at the start of the next day.
                    if (night) _nightQueue.Add(new Pending { Kind = kind, Caster = p.Seat });
                    else
                    {
                        _interrupts.Enqueue(new Pending { Kind = kind, Caster = p.Seat });
                        _resumeTurnAfterInterrupts = true;
                        PauseTurn();
                        RunInterrupts();
                    }
                    break;
            }
            _actingSeat = -1;
        }

        private void AnnouncePlay(int seat, CardKind kind, int target)
        {
            var played = new MatchEvent { Type = EventType.CardPlayed, Actor = seat, Card = kind, Target = target };
            if (Phase == Phase.Day && kind == CardKind.Decoy)
            {
                // GDD p.12/18: by day the decoy is played "in front of everybody" and must pass for an offering.
                played.Audience = new[] { seat };
                Emit(played);
                Emit(new MatchEvent { Type = EventType.CardPlayed, Actor = seat, Card = CardKind.Offering, Target = target, Audience = Others(seat) });
            }
            else if (Phase == Phase.Day) Emit(played);
            else
            {
                played.Audience = new[] { seat };
                Emit(played);
                EmitActedAtNight(seat);
            }
        }

        private void EmitActedAtNight(int seat) =>
            Emit(new MatchEvent { Type = EventType.PlayerActed, Actor = seat, Audience = Others(seat) });

        private void Harvest(PlayerState p, Resource r, int amount)
        {
            if (IsSabotaged(r))
            {
                Emit(new MatchEvent { Type = EventType.HarvestBlocked, Target = p.Seat, Resource = r }, consequence: true);
                return;
            }
            // GDD p.57-58: Double Ration / Bonus Wood add one per harvest while they last.
            var bonus = r == Resource.Food ? CardKind.DoubleRation : CardKind.BonusWood;
            amount += p.FaceDown.Count(f => f.Kind == bonus);
            ChangeResource(p, r, amount);
            Emit(new MatchEvent { Type = EventType.Harvested, Target = p.Seat, Resource = r, A = amount }, consequence: true);
        }

        private void AddToRitual(PlayerState p, int food, int wood, bool real)
        {
            int addFood = Math.Min(food, Config.RitualFood - _ritualFood.Count);
            int addWood = Math.Min(wood, Config.RitualWood - _ritualWood.Count);
            if (addFood > 0)
            {
                ChangeResource(p, Resource.Food, -addFood);
                for (int i = 0; i < addFood; i++) _ritualFood.Add(real);
                Emit(new MatchEvent { Type = EventType.RitualAdded, Actor = p.Seat, Resource = Resource.Food, A = addFood }, consequence: true);
            }
            if (addWood > 0)
            {
                ChangeResource(p, Resource.Wood, -addWood);
                for (int i = 0; i < addWood; i++) _ritualWood.Add(real);
                Emit(new MatchEvent { Type = EventType.RitualAdded, Actor = p.Seat, Resource = Resource.Wood, A = addWood }, consequence: true);
            }
        }

        private void Steal(PlayerState thief, PlayerState victim, Resource r)
        {
            // GDD p.56: Anti-Theft makes the attempt fail, then is destroyed.
            if (RemoveFaceDown(victim, f => f.Kind == CardKind.AntiTheft, max: 1) > 0)
            {
                Emit(new MatchEvent { Type = EventType.StealBlocked, Actor = thief.Seat, Target = victim.Seat, Resource = r }, consequence: true);
                return;
            }
            int has = r == Resource.Food ? victim.Food : victim.Wood;
            if (has <= 0)
            {
                Emit(new MatchEvent { Type = EventType.StealFailed, Actor = thief.Seat, Target = victim.Seat, Resource = r, Audience = new[] { thief.Seat } });
                return;
            }
            ChangeResource(victim, r, -1);
            ChangeResource(thief, r, +1);
            Emit(new MatchEvent { Type = EventType.Stolen, Actor = thief.Seat, Target = victim.Seat, Resource = r }, consequence: true);
        }

        /// <summary>
        /// One attack (Wendigo attack, Fight or Flight, Group Attack). Order: attacker's Brawl (+1),
        /// Sacrifice redirection, Fight-or-Flight dodge, Trap (-1), Blood Bounty (+1 and 2 resources).
        /// </summary>
        private void DealAttack(int attackerSeat, PlayerState victim, int amount, CardKind source)
        {
            if (attackerSeat >= 0 && RemoveFaceDown(Players[attackerSeat], f => f.Kind == CardKind.Brawl, max: 1) > 0)
            {
                amount += 1;
                Emit(new MatchEvent { Type = EventType.BrawlTriggered, Actor = attackerSeat }, consequence: true);
            }

            foreach (var protector in Players)
            {
                if (protector == victim || !protector.IsAlive) continue;
                if (RemoveFaceDown(protector, f => f.Kind == CardKind.Sacrifice && f.ProtectedSeat == victim.Seat, max: 1) > 0)
                {
                    Emit(new MatchEvent { Type = EventType.SacrificeTriggered, Actor = protector.Seat, Target = victim.Seat }, consequence: true);
                    victim = protector;
                    break;
                }
            }

            if (victim.Role == Role.Survivor && victim.FleeingPhase == PhaseIndex)
            {
                Emit(new MatchEvent { Type = EventType.Dodged, Target = victim.Seat, Card = source }, consequence: true);
                return;
            }

            if (RemoveFaceDown(victim, f => f.Kind == CardKind.Trap, max: 1) > 0)
            {
                amount = Math.Max(0, amount - 1);
                Emit(new MatchEvent { Type = EventType.TrapTriggered, Target = victim.Seat }, consequence: true);
            }

            var bounty = victim.FaceDown.FirstOrDefault(f => f.Kind == CardKind.BloodBounty);
            if (bounty != null)
            {
                RemoveFaceDown(victim, f => f == bounty);
                amount += 1;
                ChangeResource(victim, Resource.Food, bounty.BountyFood);
                ChangeResource(victim, Resource.Wood, bounty.BountyWood);
                Emit(new MatchEvent { Type = EventType.BountyTriggered, Target = victim.Seat, A = bounty.BountyFood, B = bounty.BountyWood }, consequence: true);
            }

            Damage(victim, amount, source);
        }

        private void Damage(PlayerState victim, int amount, CardKind source)
        {
            if (amount <= 0 || victim.Dead) return;
            ChangeHp(victim, -amount);
            Emit(new MatchEvent { Type = EventType.Damaged, Target = victim.Seat, A = amount, Card = source }, consequence: true);
            if (victim.Hp <= 0 && Phase == Phase.Day) Kill(victim);
        }

        private void Heal(PlayerState p, int amount)
        {
            if (p.Dead) return;
            int healed = Math.Min(amount, Config.MaxHp - p.Hp);
            if (healed <= 0) return;
            ChangeHp(p, healed);
            Emit(new MatchEvent { Type = EventType.Healed, Target = p.Seat, A = healed }, consequence: true);
        }

        private void Kill(PlayerState p)
        {
            if (p.Dead) return;
            p.Dead = true;
            foreach (var c in p.Hand) DiscardPile(c.Kind).Add(c.Kind);
            p.Hand.Clear();
            p.FaceDown.Clear();
            _selfFaceDown[p.Seat].Clear();
            // Sacrifices protecting this player are now useless, but they stay face down (no information leak).
            Emit(new MatchEvent { Type = EventType.Died, Target = p.Seat, A = (int)p.Role });
        }

        private void Divination(int caster)
        {
            // GDD p.20: every player except the one who played it reveals two random cards from their hand.
            foreach (var p in Players)
            {
                if (p.Seat == caster || !p.IsAlive || p.Hand.Count == 0) continue;
                var picks = p.Hand.OrderBy(_ => _rng.Next()).Take(2).Select(c => c.Kind).ToArray();
                Emit(new MatchEvent { Type = EventType.DivinationReveal, Actor = caster, Target = p.Seat, Cards = picks });
            }
        }

        private void RevealNightActions(int caster, int target, List<CardKind> actions) =>
            Emit(new MatchEvent { Type = EventType.NightActionsReveal, Actor = caster, Target = target, Cards = actions.ToArray(), Audience = new[] { caster } });

        #endregion

        #region State mutation (keeps the views honest)

        private void ChangeHp(PlayerState p, int delta)
        {
            p.Hp = Math.Max(0, Math.Min(Config.MaxHp, p.Hp + delta));
            if (SeesOwnChange(p)) _self[p.Seat].Hp = Math.Max(0, Math.Min(Config.MaxHp, _self[p.Seat].Hp + delta));
        }

        private void ChangeResource(PlayerState p, Resource r, int delta)
        {
            if (r == Resource.Food) p.Food = Math.Max(0, p.Food + delta);
            else p.Wood = Math.Max(0, p.Wood + delta);
            if (SeesOwnChange(p))
            {
                if (r == Resource.Food) _self[p.Seat].Food = Math.Max(0, _self[p.Seat].Food + delta);
                else _self[p.Seat].Wood = Math.Max(0, _self[p.Seat].Wood + delta);
            }
        }

        private void AddFaceDown(PlayerState p, FaceDownCard card)
        {
            p.FaceDown.Add(card);
            if (SeesOwnChange(p)) _selfFaceDown[p.Seat].Add(card);
        }

        private int RemoveFaceDown(PlayerState p, Func<FaceDownCard, bool> match, int max = int.MaxValue)
        {
            int removed = 0;
            for (int i = 0; i < p.FaceDown.Count && removed < max; i++)
            {
                var card = p.FaceDown[i];
                if (!match(card)) continue;
                p.FaceDown.RemoveAt(i--);
                DiscardPile(card.Kind).Add(card.Kind);
                if (SeesOwnChange(p)) _selfFaceDown[p.Seat].Remove(card);
                removed++;
            }
            return removed;
        }

        /// <summary>By day everybody sees everything; at night only the acting player sees changes to themselves.</summary>
        private bool SeesOwnChange(PlayerState p) => Phase == Phase.Day || _actingSeat == p.Seat;

        /// <summary>Brings the views up to date. By day they equal the true state.</summary>
        private void SyncViews()
        {
            if (Phase == Phase.Night) return;
            for (int i = 0; i < Players.Length; i++)
            {
                var p = Players[i];
                var v = new PlayerView { Hp = p.Hp, Food = p.Food, Wood = p.Wood, FaceDownCount = p.FaceDown.Count, Alive = p.IsAlive };
                _public[i] = v;
                _self[i] = v;
                _selfFaceDown[i].Clear();
                _selfFaceDown[i].AddRange(p.FaceDown);
            }
            _publicRitualFood = _ritualFood.Count;
            _publicRitualWood = _ritualWood.Count;
            _publicSabotage[0] = IsSabotaged(Resource.Food);
            _publicSabotage[1] = IsSabotaged(Resource.Wood);
        }

        #endregion

        #region Turns and phases

        private void PauseTurn()
        {
            _pausedTurnRemaining = Math.Max(0, TurnDeadline - _now);
        }

        private void EndTurnInternal()
        {
            if (Stage != Stage.Turn) return;
            var p = CurrentSeat >= 0 ? Players[CurrentSeat] : null;
            if (p != null && p.IsAlive)
            {
                // GDD p.14: a player always ends their turn with a full hand. Missing cards come from a random deck.
                while (p.Hand.Count < Config.HandSize)
                    if (!DrawInto(p, _rng.Next(2) == 0 ? DeckType.Action : DeckType.Resource, silent: false)) break;
                Emit(new MatchEvent { Type = EventType.TurnEnded, Actor = p.Seat });
            }
            SyncViews();
            AdvanceToNextTurn();
        }

        private void AdvanceToNextTurn()
        {
            while (true)
            {
                _orderPos++;
                if (_orderPos >= _order.Count)
                {
                    EndPhase();
                    return;
                }
                int seat = _order[_orderPos];
                if (!Players[seat].IsAlive) continue;
                BeginTurn(seat);
                return;
            }
        }

        private void BeginTurn(int seat)
        {
            CurrentSeat = seat;
            ActionPoints = Config.ActionPointsPerTurn;
            DiscardsLeft = Config.MaxDiscardsPerTurn;
            TurnDeadline = _now + Config.TurnSeconds;
            _pausedTurnRemaining = -1;
            Stage = Stage.Turn;
            Emit(new MatchEvent { Type = EventType.TurnStarted, Actor = seat });
        }

        private void EndPhase()
        {
            CurrentSeat = -1;
            PhaseIndex++;
            ExpireTimedCards();
            // Everybody keeps the same relative order, but the first player changes each turn.
            if (_order.Count > 1)
            {
                int last = _order[^1];
                _order.RemoveAt(_order.Count - 1);
                _order.Insert(0, last);
            }
            _orderPos = -1;

            if (Phase == Phase.Day)
            {
                Phase = Phase.Night;
                WendigoAttackUsed = false;
                for (int i = 0; i < Players.Length; i++) _nightActions[i].Clear();
                Emit(new MatchEvent { Type = EventType.PhaseStarted, A = (int)Phase.Night, B = Day });
                AdvanceToNextTurn();
            }
            else
            {
                Dawn();
            }
        }

        private void ExpireTimedCards()
        {
            foreach (var p in Players)
            {
                var expired = p.FaceDown.Where(f => f.ExpiresAtPhase >= 0 && f.ExpiresAtPhase <= PhaseIndex).ToList();
                foreach (var card in expired)
                {
                    RemoveFaceDown(p, f => f == card);
                    Emit(new MatchEvent { Type = EventType.FaceDownExpired, Target = p.Seat, Card = card.Kind, Audience = new[] { p.Seat } });
                }
            }
        }

        /// <summary>GDD p.11-12: the night's consequences become visible, then hunger, then queued votes.</summary>
        private void Dawn()
        {
            Phase = Phase.Day;
            for (int i = 0; i < Players.Length; i++)
            {
                _lastNightActions[i].Clear();
                _lastNightActions[i].AddRange(_nightActions[i]);
            }

            Emit(new MatchEvent { Type = EventType.PhaseStarted, A = (int)Phase.Day, B = Day });
            foreach (var e in _dawnEvents) _events.Add(e);
            _dawnEvents.Clear();

            // Deaths of the night are discovered now.
            foreach (var p in Players)
                if (!p.Dead && p.Hp <= 0) Kill(p);
            SyncViews();
            CheckRitualDuringDay();
            if (CheckWin()) return;

            // GDD p.10/p.16: from day 2, each player eats one food or loses one HP.
            if (Day >= 2)
            {
                foreach (var p in Players.Where(x => x.IsAlive))
                {
                    if (p.Food > 0)
                    {
                        ChangeResource(p, Resource.Food, -1);
                        Emit(new MatchEvent { Type = EventType.Ate, Target = p.Seat });
                    }
                    else
                    {
                        Emit(new MatchEvent { Type = EventType.Starved, Target = p.Seat });
                        Damage(p, 1, CardKind.None);
                    }
                }
                SyncViews();
                if (CheckWin()) return;
            }

            // GDD p.2: the Wendigo wins if he survives the 12 turns (6 days and 6 nights).
            if (Day > Config.MaxDays)
            {
                Finish(Winner.Wendigo, EndReason.TimeOut);
                return;
            }

            foreach (var pending in _nightQueue) _interrupts.Enqueue(pending);
            _nightQueue.Clear();
            if (Config.VoteEveryXDays > 0 && Day - _lastPeriodicVoteDay >= Config.VoteEveryXDays)
            {
                _lastPeriodicVoteDay = Day;
                _interrupts.Enqueue(new Pending { Kind = CardKind.GroupAttack, Caster = -1 });
            }

            _resumeTurnAfterInterrupts = false;
            RunInterrupts();
        }

        /// <summary>Runs queued group effects in order. Votes stop the queue until they resolve.</summary>
        private void RunInterrupts()
        {
            while (_interrupts.Count > 0 && Stage != Stage.Over)
            {
                var next = _interrupts.Dequeue();
                switch (next.Kind)
                {
                    case CardKind.Divination:
                        Divination(next.Caster);
                        break;
                    case CardKind.DarkTrick:
                        if (Players[next.Caster].IsAlive) RevealNightActions(next.Caster, next.Target, _lastNightActions[next.Target]);
                        break;
                    case CardKind.GroupAttack:
                    case CardKind.GroupHeal:
                        if (StartVote(next.Kind, next.Caster)) return;
                        break;
                }
            }
            if (Stage == Stage.Over) return;

            if (_resumeTurnAfterInterrupts && CurrentSeat >= 0 && Players[CurrentSeat].IsAlive)
            {
                Stage = Stage.Turn;
                TurnDeadline = _now + Math.Max(1, _pausedTurnRemaining);
                _pausedTurnRemaining = -1;
                _resumeTurnAfterInterrupts = false;
                AfterAction();
            }
            else
            {
                _resumeTurnAfterInterrupts = false;
                Stage = Stage.Turn;
                if (CurrentSeat >= 0 && !Players[CurrentSeat].IsAlive) { CurrentSeat = -1; }
                if (CurrentSeat < 0) AdvanceToNextTurn();
            }
        }

        private bool StartVote(CardKind kind, int caster)
        {
            if (!EligibleVoters.Any()) return false;
            Stage = Stage.Vote;
            VoteKind = kind;
            VoteCaster = caster;
            VoteDeadline = _now + Config.VoteSeconds;
            _ballots.Clear();
            Emit(new MatchEvent { Type = EventType.VoteStarted, Card = kind, Actor = caster });
            return true;
        }

        private void ResolveVote()
        {
            if (Stage != Stage.Vote) return;
            // Plurality wins; a tie (or no vote) has no effect.
            int target = -1;
            var counts = _ballots.Values.GroupBy(t => t).Select(g => (seat: g.Key, n: g.Count())).OrderByDescending(x => x.n).ToList();
            if (counts.Count == 1 || (counts.Count > 1 && counts[0].n > counts[1].n)) target = counts[0].seat;

            Emit(new MatchEvent { Type = EventType.VoteResolved, Card = VoteKind, Target = target, Actor = VoteCaster });
            if (target >= 0 && Players[target].IsAlive)
            {
                if (VoteKind == CardKind.GroupAttack) DealAttack(VoteCaster, Players[target], Config.GroupAttackDamage, CardKind.GroupAttack);
                else Heal(Players[target], Config.GroupHealAmount);
            }
            _ballots.Clear();
            Stage = Stage.Turn; // provisional, RunInterrupts decides
            SyncViews();
            if (CheckWin()) return;
            RunInterrupts();
        }

        #endregion

        #region Win conditions

        private void CheckRitualDuringDay()
        {
            if (Phase != Phase.Day || Stage == Stage.Over) return;
            if (_ritualFood.Count < Config.RitualFood || _ritualWood.Count < Config.RitualWood) return;
            int fakeFood = _ritualFood.RemoveAll(x => !x);
            int fakeWood = _ritualWood.RemoveAll(x => !x);
            if (fakeFood + fakeWood > 0)
            {
                // GDD p.12: the decoy is revealed only when the survivors think the ritual is complete.
                Emit(new MatchEvent { Type = EventType.RitualFakesRevealed, A = fakeFood, B = fakeWood });
                SyncViews();
                return;
            }
            Finish(Winner.Survivors, EndReason.RitualCompleted);
        }

        private bool CheckWin()
        {
            if (Stage == Stage.Over) return true;
            var wendigo = Players.First(p => p.Role == Role.Wendigo);
            if (wendigo.Dead) { Finish(Winner.Survivors, EndReason.WendigoKilled); return true; }
            if (Players.Where(p => p.Role == Role.Survivor).All(p => p.Dead)) { Finish(Winner.Wendigo, EndReason.SurvivorsKilled); return true; }
            return false;
        }

        private void Finish(Winner winner, EndReason reason)
        {
            if (Stage == Stage.Over) return;
            Winner = winner;
            EndReason = reason;
            Stage = Stage.Over;
            CurrentSeat = -1;
            Emit(new MatchEvent { Type = EventType.GameOver, A = (int)winner, B = (int)reason, Target = WendigoSeat });
        }

        #endregion

        #region Helpers

        private List<CardKind> DiscardPile(CardKind k) => CardRules.Deck(k) == DeckType.Action ? _actionDiscard : _resourceDiscard;

        private bool DrawInto(PlayerState p, DeckType preferred, bool silent)
        {
            var deck = TakeFrom(preferred) ?? TakeFrom(preferred == DeckType.Action ? DeckType.Resource : DeckType.Action);
            if (deck == null) return false;
            var card = new CardInstance(_nextUid++, deck.Value);
            p.Hand.Add(card);
            if (!silent)
            {
                Emit(new MatchEvent { Type = EventType.CardDrawn, Actor = p.Seat, Card = card.Kind, A = (int)CardRules.Deck(card.Kind), Audience = new[] { p.Seat } });
                Emit(new MatchEvent { Type = EventType.CardDrawn, Actor = p.Seat, A = (int)CardRules.Deck(card.Kind), Audience = Others(p.Seat) });
            }
            return true;
        }

        private CardKind? TakeFrom(DeckType type)
        {
            var deck = type == DeckType.Action ? _actionDeck : _resourceDeck;
            var discard = type == DeckType.Action ? _actionDiscard : _resourceDiscard;
            if (deck.Count == 0 && discard.Count > 0)
            {
                deck.AddRange(discard);
                discard.Clear();
                Shuffle(deck);
            }
            if (deck.Count == 0) return null;
            var k = deck[^1];
            deck.RemoveAt(deck.Count - 1);
            return k;
        }

        private int[] Others(int seat) => Enumerable.Range(0, Players.Length).Where(i => i != seat).ToArray();

        /// <summary>
        /// Records an event. At night, public consequences reach the acting player at once and everybody else at dawn
        /// (a night theft stays anonymous, GDD p.25).
        /// </summary>
        private void Emit(MatchEvent e, bool consequence = false)
        {
            if (!consequence || Phase == Phase.Day || e.Audience != null)
            {
                _events.Add(e);
                return;
            }
            if (_actingSeat >= 0)
            {
                var mine = e.Clone();
                mine.Audience = new[] { _actingSeat };
                _events.Add(mine);
            }
            var atDawn = e.Clone();
            if (atDawn.Type == EventType.Stolen || atDawn.Type == EventType.StealBlocked || atDawn.Type == EventType.Silenced
                || atDawn.Type == EventType.Sabotaged || atDawn.Type == EventType.RitualAdded)
                atDawn.Actor = -1;
            if (_actingSeat >= 0)
                atDawn.Audience = Others(_actingSeat);
            _dawnEvents.Add(atDawn);
        }

        #endregion

        #region Test and debug hooks

        /// <summary>Puts a specific card in a player's hand (debug tools and tests only).</summary>
        public CardInstance GiveCard(int seat, CardKind kind)
        {
            var c = new CardInstance(_nextUid++, kind);
            Players[seat].Hand.Add(c);
            return c;
        }

        /// <summary>Replaces a player's hand card by a specific card (debug tools and tests only).</summary>
        public CardInstance ReplaceHandCard(int seat, int index, CardKind kind)
        {
            var c = new CardInstance(_nextUid++, kind);
            Players[seat].Hand[index] = c;
            return c;
        }

        /// <summary>Sets resources directly (debug tools and tests only).</summary>
        public void SetResources(int seat, int food, int wood)
        {
            Players[seat].Food = food;
            Players[seat].Wood = wood;
            SyncViews();
        }

        #endregion
    }
}
