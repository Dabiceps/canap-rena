namespace CanapRena.Net.Play
{
    /// <summary>All that decides a match before its first step. Same recipe, same build, same inputs: same match.</summary>
    public sealed class MatchRecipe
    {
        public string MapId = "RUE";
        public int Seed = 1;
        /// <summary>Humans first (0..Humans-1), then the bots.</summary>
        public int Humans = 2;
        public int Bots;
        public bool Events;
        /// <summary>Rounds to win, 0 = the value of RoundTuning.</summary>
        public int TargetScore;

        public int Players => Humans + Bots;
    }
}
