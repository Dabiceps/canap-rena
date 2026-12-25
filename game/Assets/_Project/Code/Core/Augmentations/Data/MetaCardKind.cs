namespace CanapRena.Core.Augmentations
{
    /// <summary>
    /// A card that plays with the player's other cards at the moment it is chosen, then is gone (PASSE_BUILDS_TOUS, "cartes qui jouent
    /// avec les raretés"). Resolved by Gameplay.RoundController. Never renumber: the value is saved in the assets.
    /// </summary>
    public enum MetaCardKind
    {
        None = 0,
        /// <summary>Brouillon: receive a random Gravée.</summary>
        RoughDraft = 1,
        /// <summary>Rature: lose a random card, receive two of the same rank.</summary>
        Erasure = 2,
        /// <summary>Marché noir: receive a random Interdite, lose a Gravée if there is one.</summary>
        BlackMarket = 3,
        /// <summary>Plagiat: copy a random card of the leader.</summary>
        Plagiarism = 4,
        /// <summary>Réécriture: every Griffonnée becomes a random Gravée.</summary>
        Rewrite = 5,
        /// <summary>Page blanche: lose every spell card, receive as many, each one rank higher.</summary>
        BlankPage = 6,
        /// <summary>Deux plumes: receive two random Interdites, on two different spells if possible.</summary>
        TwoQuills = 7,
    }
}
