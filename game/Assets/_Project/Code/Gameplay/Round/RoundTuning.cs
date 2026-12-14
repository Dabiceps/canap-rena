using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>Round loop tuning. Defaults = GDD (sudden death at 50 s, one ring every 5 s announced 1.5 s ahead, first to 5).</summary>
    [CreateAssetMenu(menuName = "CanapRena/Gameplay/Round Tuning", fileName = "RoundTuning")]
    public sealed class RoundTuning : ScriptableObject
    {
        [Header("Round start / end")]
        [Tooltip("Seconds between the reset on the spawns and the fight (inputs ignored).")]
        [Min(0f)] public float countdownDuration = 3f;
        [Tooltip("Seconds between the end of a round and the next round (reset).")]
        [Min(0f)] public float roundEndPause = 3f;

        [Header("Sudden death")]
        [Tooltip("Seconds of fight before the first ring is announced (GDD: 50 s).")]
        [Min(0f)] public float suddenDeathStart = 50f;
        [Tooltip("Seconds between two rings (GDD: 5 s).")]
        [Min(0.01f)] public float ringInterval = 5f;
        [Tooltip("Warning time before a ring collapses (GDD: 1.5 s).")]
        [Min(0f)] public float ringAnnounceLead = 1.5f;

        [Tooltip("Round time (seconds of fight) at which a round with more than one player left ends in a draw, nobody scores (decision 2026-12-14). 0 = no cap.")]
        [Min(0f)] public float hardCapSeconds = 90f;

        [Header("Match")]
        [Tooltip("Rounds won to win the match (lobby: 3 / 5 / 7).")]
        [Min(1)] public int roundsToWin = 5;

        [Header("Draft (between two rounds)")]
        [Tooltip("False = no draft phase, the next round starts right after the round end pause.")]
        public bool draftEnabled = true;
        [Tooltip("Max seconds of the draft; at 0 the auto choice is applied to whoever has not chosen (GDD 8 s, brief 12 s).")]
        [Min(0f)] public float draftTimeout = 12f;
        [Tooltip("Rarity ids never offered by the draft (prismatic is out of J1). Malus rarities are always excluded.")]
        public string[] draftExcludedRarityIds = { "RAR_PRISMATIC" };
    }
}
