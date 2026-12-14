namespace CanapRena.Match
{
    /// <summary>Banner texts of the match (crown and rarity moments), passed to MatchHud.ShowBanner.</summary>
    public static class MatchTexts
    {
        public const string Prime = "Prime !";
        public const string PrismaticRound = "Round prismatique !";
        public const string BonusExtraCard = "Bonus : 4e carte !";
        public const string BonusFreeReroll = "Bonus : relance offerte !";
        public const string BonusRarityUp = "Bonus : rareté en plus !";

        /// <summary>Banner of a bonus draw.</summary>
        public static string ForBonus(CanapRena.Gameplay.DraftBonusKind kind)
        {
            switch (kind)
            {
                case CanapRena.Gameplay.DraftBonusKind.ExtraCard: return BonusExtraCard;
                case CanapRena.Gameplay.DraftBonusKind.FreeReroll: return BonusFreeReroll;
                default: return BonusRarityUp;
            }
        }
    }
}
