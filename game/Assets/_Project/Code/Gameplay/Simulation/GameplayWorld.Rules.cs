namespace CanapRena.Gameplay
{
    public sealed partial class GameplayWorld
    {
        /// <summary>The law and the families of the match (ROGUELITE.md). Open (no law) until a RoundController sets it.</summary>
        public MatchRules Rules { get; set; } = MatchRules.Open;
    }
}
