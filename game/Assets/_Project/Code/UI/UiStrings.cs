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
        public const string GameTitle = "Respell";
        public const string MenuPlay = "Jouer";
        public const string MenuOptions = "Options";
        public const string MenuQuit = "Quitter";
        public const string MenuBack = "Retour";
        public const string MenuHint = "Stick ou flèches : choisir     A ou Entrée : valider     B ou Échap : retour";
        public const string LobbyContinueHint = "Start ou Entrée : continuer     B ou Échap : partir";
        public const string LobbyBackHint = "B ou Échap : retour au titre";
        public const string SetupTitle = "La partie";
        public const string SetupMap = "Carte";
        public const string SetupBots = "Bots";
        public const string SetupEvents = "Événements";
        public const string SetupScore = "Rounds à gagner";
        public const string SetupStart = "Lancer";
        public const string MapRandom = "Au hasard";
        public const string MapDefault = "Îlot";
        public const string ScoreDefaultFormat = "Normal ({0})";
        public const string SetupNeedOpponent = "Il faut un adversaire : ajoute au moins 1 bot";
        public const string ValueFormat = "<  {0}  >";
        public const string Yes = "Oui";
        public const string No = "Non";
        public const string PauseTitle = "Pause";
        public const string PauseResume = "Reprendre";
        public const string PauseQuit = "Quitter vers le titre";
        public const string OptionsTitle = "Options";
        public const string OptionVolume = "Volume";
        public const string OptionShake = "Tremblement de caméra";
        public const string OptionRotation = "Rotation de caméra";
        public const string OptionFullscreen = "Plein écran";
        public const string OptionReducedFlashes = "Flashs réduits";
        public const string OptionRumble = "Vibrations par joueur";
        public const string RumbleTitle = "Vibrations";
        public const string HintConfirm = "Valider";
        public const string HintBack = "Retour";
        public const string HintContinue = "Continuer";
        public const string HintLeave = "Partir";
        public const string TitleIntro = "Appuie pour te battre";
        public const string LobbyWho = "Qui se bat ?";
        public const string LobbyEveryoneReady = "Tout le monde est prêt.";
        public const string LobbyReadyFormat = "{0} prêt{1} sur {2}";
        public const string LobbyJoinLine = "Rejoins la partie";
        public const string LobbyNotReady = "Pas prêt";
        public const string LobbyReady = "Prêt";
        public const string LobbyNeedOne = "Appuie pour rejoindre.";
        public const string LobbyFree = "Libre";
        public const string PercentFormat = "{0} %";
        public const string EndReplay = "Rejouer";
        public const string EndChangeMap = "Changer de carte";
        public const string EndTitle = "Revenir au titre";
        public static readonly string[] RankLabels = { "1er", "2e", "3e", "4e" };
    }
}
