using System;
using System.Collections.Generic;

namespace Wendogo.Rules
{
    public enum Role : byte { Survivor, Wendigo }
    public enum Phase : byte { Day, Night }
    public enum Resource : byte { Food, Wood }
    public enum DeckType : byte { Action, Resource }
    public enum Stage : byte { NotStarted, Turn, Vote, Over }
    public enum Winner : byte { None, Survivors, Wendigo }
    public enum EndReason : byte { None, RitualCompleted, WendigoKilled, SurvivorsKilled, TimeOut }

    /// <summary>Every card of the GDD (pp. 41-63) plus the Wendigo's two night buttons.</summary>
    public enum CardKind : byte
    {
        None = 0,
        // Immediate action cards (action deck)
        GroupAttack, GroupHeal, Divination, Pillage, Silence, Spy, FightOrFlight,
        Offering, Motivation, DarkTrick, AntiSabotage, TrapDestruction,
        // Face-down cards (action deck)
        BloodBounty, Sacrifice, Trap, AntiTheft, DoubleRation, BonusWood, Brawl,
        // Resource deck
        Wood1, Wood2, Food1, Food2,
        // Wendigo buttons (never in a deck)
        WendigoAttack, Decoy,
    }

    /// <summary>What a card needs from the player when it is played.</summary>
    public enum CardInput : byte { None, OtherPlayer, AnyPlayer, ResourceType, Resources, TwoResources }

    public static class CardRules
    {
        public static bool IsFaceDown(CardKind k) => k >= CardKind.BloodBounty && k <= CardKind.Brawl;
        public static bool IsResourceCard(CardKind k) => k >= CardKind.Wood1 && k <= CardKind.Food2;
        public static bool IsWendigoButton(CardKind k) => k == CardKind.WendigoAttack || k == CardKind.Decoy;
        public static DeckType Deck(CardKind k) => IsResourceCard(k) ? DeckType.Resource : DeckType.Action;
        public static int Cost(CardKind k) => k == CardKind.Motivation ? 0 : 1;
        public static bool IsGroupCard(CardKind k) => k == CardKind.GroupAttack || k == CardKind.GroupHeal || k == CardKind.Divination;

        /// <summary>The input a card needs. Some cards differ by role (GDD p.47, p.28).</summary>
        public static CardInput Input(CardKind k, Role role)
        {
            switch (k)
            {
                case CardKind.Pillage:
                case CardKind.Silence:
                case CardKind.Spy:
                case CardKind.Sacrifice:
                    return CardInput.OtherPlayer;
                case CardKind.WendigoAttack:
                    return CardInput.AnyPlayer;
                case CardKind.FightOrFlight:
                    return role == Role.Wendigo ? CardInput.AnyPlayer : CardInput.None;
                case CardKind.DarkTrick:
                    return role == Role.Wendigo ? CardInput.ResourceType : CardInput.OtherPlayer;
                case CardKind.AntiSabotage:
                    return CardInput.ResourceType;
                case CardKind.Offering:
                case CardKind.Decoy:
                    return CardInput.Resources;
                case CardKind.BloodBounty:
                    return CardInput.TwoResources;
                default:
                    return CardInput.None;
            }
        }

        /// <summary>Pillage also needs a resource type, on top of its target.</summary>
        public static bool NeedsResourceTypeToo(CardKind k) => k == CardKind.Pillage;

        public static int HarvestAmount(CardKind k) => k == CardKind.Wood2 || k == CardKind.Food2 ? 2 : 1;
        public static Resource HarvestResource(CardKind k) => k == CardKind.Food1 || k == CardKind.Food2 ? Resource.Food : Resource.Wood;
    }

    /// <summary>Tunable numbers. Defaults are the GDD values.</summary>
    public sealed class RulesConfig
    {
        public int PlayerCount = 4;          // p.3: 3 survivors + 1 Wendigo
        public int MaxHp = 8;                // p.3-4
        public int HandSize = 5;             // p.3
        public int ActionPointsPerTurn = 2;  // p.14
        public int MaxDiscardsPerTurn = 2;   // p.14
        public int StartingActionCards = 3;  // p.16
        public int StartingResourceCards = 2;// p.16
        public int RitualFood = 6;           // p.9
        public int RitualWood = 6;           // p.9
        public int MaxDays = 6;              // p.2: 12 turns = 6 days + 6 nights
        public float TurnSeconds = 45f;      // p.11
        public float VoteSeconds = 60f;      // p.41
        public int VoteEveryXDays = 2;       // not in the GDD: kept from the original game
        public int WendigoAttackDamage = 1;
        public int FightOrFlightDamage = 1;  // p.47
        public int GroupAttackDamage = 2;    // p.41
        public int GroupHealAmount = 2;      // p.42

        public Dictionary<CardKind, int> ActionDeck = new()
        {
            { CardKind.GroupAttack, 7 }, { CardKind.GroupHeal, 7 }, { CardKind.Divination, 7 },
            { CardKind.Pillage, 13 }, { CardKind.Silence, 10 }, { CardKind.Spy, 10 },
            { CardKind.FightOrFlight, 10 }, { CardKind.Offering, 27 }, { CardKind.Motivation, 7 },
            { CardKind.DarkTrick, 7 }, { CardKind.AntiSabotage, 7 }, { CardKind.TrapDestruction, 7 },
            { CardKind.BloodBounty, 10 }, { CardKind.Sacrifice, 7 }, { CardKind.Trap, 13 },
            { CardKind.AntiTheft, 7 }, { CardKind.DoubleRation, 10 }, { CardKind.BonusWood, 10 },
            { CardKind.Brawl, 10 },
        };

        public Dictionary<CardKind, int> ResourceDeck = new()
        {
            { CardKind.Wood1, 20 }, { CardKind.Wood2, 10 }, { CardKind.Food1, 20 }, { CardKind.Food2, 10 },
        };
    }

    /// <summary>Optional data a played card carries. Unused fields are ignored.</summary>
    [Serializable]
    public struct PlayArgs
    {
        public int Target;
        public Resource Resource;
        public int Food;
        public int Wood;

        public static PlayArgs None => new() { Target = -1 };
        public static PlayArgs At(int target) => new() { Target = target };
        public static PlayArgs Of(Resource r) => new() { Target = -1, Resource = r };
        public static PlayArgs Steal(int target, Resource r) => new() { Target = target, Resource = r };
        public static PlayArgs Res(int food, int wood) => new() { Target = -1, Food = food, Wood = wood };
    }

    public struct CardInstance
    {
        public int Uid;
        public CardKind Kind;
        public CardInstance(int uid, CardKind kind) { Uid = uid; Kind = kind; }
        public override string ToString() => $"{Kind}#{Uid}";
    }

    public sealed class FaceDownCard
    {
        public int Uid;
        public CardKind Kind;
        public int ProtectedSeat = -1;   // Sacrifice
        public int BountyFood, BountyWood; // Blood Bounty: the 2 resources chosen when posed
        public int ExpiresAtPhase = -1;  // Double Ration / Bonus Wood
    }

    /// <summary>Result of a player request. Rejected requests change nothing.</summary>
    public readonly struct ActionResult
    {
        public readonly bool Ok;
        public readonly string Error;
        private ActionResult(bool ok, string error) { Ok = ok; Error = error; }
        public static readonly ActionResult Success = new(true, null);
        public static ActionResult Fail(string error) => new(false, error);
        public override string ToString() => Ok ? "Ok" : "Rejected: " + Error;
    }
}
