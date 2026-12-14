namespace CanapRena.UI
{
    /// <summary>
    /// String table of the in-game uGUI (French). No text is written anywhere else in Code/UI; a future localisation
    /// swaps this class for a lookup without touching the screens.
    /// </summary>
    public static class UiStrings
    {
        public const string Round = "Round";
        public const string PhaseCountdown = "Prêts ?";
        public const string PhaseActive = "Combat";
        public const string PhaseSuddenDeath = "Mort subite";
        public const string PhaseRoundEnd = "Fin du round";
        public const string PhaseDraft = "Tirage";
        public const string PhaseMatchEnd = "Fin du match";
        public const string DraftTitle = "Choisis une carte";
        public const string DraftSecondsSuffix = " s";
        public const string KeyboardHint = "touches 1 à 4";
        public const string OwnsNothing = "rien";
        public const string OwnedPrefix = "possède : ";
        public const string MatchWinnerFormat = "Joueur {0} gagne";
        public const string MatchDraw = "Égalité";
        public const string ScoreFormat = "{0} {1}";
        public const string Replay = "Entrée ou A : rejouer";
        public const string AugmentationIdPrefix = "AUG_";
        public const string RarityIdPrefix = "RAR_";
        public const string LobbyTitle = "Appuie pour rejoindre";
        public const string LobbyJoinPrompt = "Appuie pour rejoindre";
        public const string LobbyStartHint = "Start ou Entrée : lancer";
        public const string KeyboardLabel = "Clavier";
        public const string PadLabel = "Manette";
        public const string LobbyNeedPlayers = "Il faut au moins 2 joueurs";
        public const string PhaseVote = "Vote";
        public const string VoteTitle = "Vote : une carte pour le couronné";
        public const string CrownedFormat = "{0} est couronné !";
        public const string CrownMarker = "Couronne";
        public const string RerollFormat = "Reroll x {0}";
        public const string LevelFormat = "Niv {0}";
        public const string RarityLevelSeparator = " - ";
        public const string MalusSeparator = ", ";
        public const string PodiumLineFormat = "{0}   {1}   {2}";
        public static readonly string[] RankLabels = { "1er", "2e", "3e", "4e" };
    }
}
