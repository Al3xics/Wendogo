using Wendogo.Rules;

namespace Wendogo
{
    /// <summary>French card names (GDD pp. 41-63), used in on-screen messages.</summary>
    public static class CardNames
    {
        public static string Of(CardKind k) => k switch
        {
            CardKind.GroupAttack => "Attaque groupée",
            CardKind.GroupHeal => "Soin de groupe",
            CardKind.Divination => "Divination",
            CardKind.Pillage => "Pillage",
            CardKind.Silence => "Silence",
            CardKind.Spy => "Coup d'œil",
            CardKind.FightOrFlight => "Fuite ou combat",
            CardKind.Offering => "Offrande",
            CardKind.Motivation => "Motivation",
            CardKind.DarkTrick => "Ruse obscure",
            CardKind.AntiSabotage => "Anti-sabotage",
            CardKind.TrapDestruction => "Piège détruit",
            CardKind.BloodBounty => "Prime de sang",
            CardKind.Sacrifice => "Sacrifice",
            CardKind.Trap => "Piège",
            CardKind.AntiTheft => "Anti-vol",
            CardKind.DoubleRation => "Double ration",
            CardKind.BonusWood => "Bois bonus",
            CardKind.Brawl => "Bagarre",
            CardKind.Wood1 => "1 bois",
            CardKind.Wood2 => "2 bois",
            CardKind.Food1 => "1 viande",
            CardKind.Food2 => "2 viandes",
            CardKind.WendigoAttack => "Attaque du Wendigo",
            CardKind.Decoy => "Leurre",
            _ => "?",
        };

        public static string Of(Resource r, int n = 1) => r == Resource.Food ? (n > 1 ? "viandes" : "viande") : "bois";

        /// <summary>Host refusal reasons, in French.</summary>
        public static string Reason(string error) => error switch
        {
            "Not enough action points." => "Plus assez de points d'action.",
            "Not your turn." => "Ce n'est pas votre tour.",
            "No discards left this turn." => "Plus de défausse possible ce tour-ci.",
            "Hand is full." => "Votre main est pleine.",
            "Both decks are empty." => "Les deux pioches sont vides.",
            "The Wendigo attacks only at night." => "Le Wendigo n'attaque que la nuit.",
            "Already attacked this night." => "Vous avez déjà attaqué cette nuit.",
            "Decoy needs exactly two resources." => "Le Leurre demande d'avoir exactement 2 ressources.",
            "Silenced players cannot vote." => "Vous êtes réduit au silence : pas de vote.",
            "A vote is in progress." => "Un vote est en cours.",
            "Not enough resources." => "Pas assez de ressources.",
            _ => error,
        };
    }
}
