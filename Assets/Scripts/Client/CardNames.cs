using System.Collections.Generic;
using Wendogo.Rules;

namespace Wendogo
{
    /// <summary>Card and resource names, and the host's refusal reasons, in the player's language.</summary>
    public static class CardNames
    {
        /// <summary>A card's name (Cards table, <c>card.{Kind}</c>).</summary>
        public static Txt Of(CardKind k) => Txt.From(Loc.Cards, "card." + k);

        /// <summary>A card's rules (Cards table, <c>card.{Kind}.effect</c>).</summary>
        public static Txt Effect(CardKind k) => Txt.From(Loc.Cards, "card." + k + ".effect");

        public static Txt Of(Resource r, int n = 1) =>
            Txt.Of((r == Resource.Food ? "res.food" : "res.wood") + (n > 1 ? ".many" : ".one"));

        // Match refuses an action with an English sentence; each one has a key in the UI table.
        private static readonly Dictionary<string, string> Reasons = new()
        {
            ["Card not in hand."] = "reject.not_in_hand",
            ["Not enough action points."] = "reject.no_ap",
            ["Only the Wendigo has these actions."] = "reject.wendigo_only",
            ["Not a Wendigo action."] = "reject.not_wendigo_action",
            ["The Wendigo attacks only at night."] = "reject.attack_night_only",
            ["Already attacked this night."] = "reject.already_attacked",
            ["No discards left this turn."] = "reject.no_discards",
            ["Hand is full."] = "reject.hand_full",
            ["Both decks are empty."] = "reject.decks_empty",
            ["No vote in progress."] = "reject.no_vote",
            ["Dead players cannot vote."] = "reject.dead_vote",
            ["Silenced players cannot vote."] = "reject.silenced_vote",
            ["Already voted."] = "reject.already_voted",
            ["Invalid vote target."] = "reject.bad_vote_target",
            ["A vote is in progress."] = "reject.vote_in_progress",
            ["The match is not running."] = "reject.not_running",
            ["Not your turn."] = "reject.not_your_turn",
            ["Pick another living player."] = "reject.pick_other",
            ["Pick a living player."] = "reject.pick_living",
            ["Pick at least one resource."] = "reject.pick_one_resource",
            ["Not enough resources."] = "reject.no_resources",
            ["Decoy needs exactly two resources."] = "reject.decoy_two",
            ["Decoy adds one or two resources."] = "reject.decoy_one_or_two",
            ["Pick two resources."] = "reject.pick_two",
        };

        /// <summary>A host refusal reason, translated (an unknown one is shown as sent).</summary>
        public static Txt Reason(string error) =>
            error != null && Reasons.TryGetValue(error, out var key) ? Txt.Of(key) : Txt.Literal(error);
    }
}
