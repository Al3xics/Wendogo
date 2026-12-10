using System;

namespace Wendogo.Rules
{
    public enum EventType : byte
    {
        MatchStarted,
        RoleAssigned,        // private: A = (int)Role
        PhaseStarted,        // A = (int)Phase, B = day number
        TurnStarted,         // Actor
        TurnEnded,           // Actor
        CardPlayed,          // Actor, Card, Target. Night: private to the actor, others get PlayerActed
        PlayerActed,         // Actor did something at night (no detail)
        FaceDownPlaced,      // Actor (card private to the actor)
        CardDiscarded,       // Actor (card private to the actor)
        CardDrawn,           // Actor, A = (int)DeckType (card private to the actor)
        Harvested,           // Target, Resource, A = amount
        HarvestBlocked,      // Target, Resource (sabotaged)
        Stolen,              // Actor (-1 when anonymous), Target, Resource
        StealBlocked,        // Actor, Target (Anti-Theft)
        StealFailed,         // Actor, Target, Resource (target had none)
        Damaged,             // Target, A = amount, Card = source
        Healed,              // Target, A = amount
        Dodged,              // Target (Fight or Flight)
        TrapTriggered,       // Target
        BountyTriggered,     // Target, A = food, B = wood gained
        SacrificeTriggered,  // Actor = protector, Target = protected
        BrawlTriggered,      // Actor
        Died,                // Target, A = (int)Role
        Ate,                 // Target
        Starved,             // Target
        RitualAdded,         // Actor, Resource, A = amount (public counts follow in the snapshot)
        RitualFakesRevealed, // A = fake food removed, B = fake wood removed
        Sabotaged,           // Resource
        SabotageCleared,     // Resource
        TrapsDestroyed,      // A = number destroyed
        FaceDownExpired,     // Target, Card (card private to the owner)
        Silenced,            // Target
        MotivationGained,    // Actor
        VoteStarted,         // Card = GroupAttack / GroupHeal, Actor = caster (-1 = periodic)
        VoteCast,            // Actor (who voted, not for whom)
        VoteResolved,        // Card, Target (-1 = tie / no votes)
        DivinationReveal,    // Target, Cards = the 2 revealed cards
        SpyReveal,           // private to Actor: Target, Card (None = no face-down card)
        NightActionsReveal,  // private to Actor: Target, Cards
        DecoyUsed,           // private to the Wendigo: A = food, B = wood
        GameOver,            // A = (int)Winner, B = (int)EndReason, Target = Wendigo seat
    }

    /// <summary>
    /// Something that happened. <see cref="Audience"/> null means everyone sees it;
    /// otherwise only those seats do.
    /// </summary>
    public sealed class MatchEvent
    {
        public EventType Type;
        public int Actor = -1;
        public int Target = -1;
        public CardKind Card;
        public Resource Resource;
        public int A, B;
        public CardKind[] Cards = Array.Empty<CardKind>();
        public int[] Audience; // null = public

        public bool IsVisibleTo(int seat) => Audience == null || Array.IndexOf(Audience, seat) >= 0;

        public MatchEvent Clone() => (MatchEvent)MemberwiseClone();

        public override string ToString() =>
            $"{Type} actor={Actor} target={Target} card={Card} res={Resource} a={A} b={B}" +
            (Cards.Length > 0 ? " cards=[" + string.Join(",", Cards) + "]" : "") +
            (Audience == null ? "" : " to=[" + string.Join(",", Audience) + "]");
    }
}
