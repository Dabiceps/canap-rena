using System.Collections.Generic;
using CanapRena.Gameplay;

namespace CanapRena.AI
{
    /// <summary>The vote of a bot: any card, a malus three times more often than the others (GDD 5).</summary>
    public static class BotVote
    {
        public const int MalusWeight = 3;

        public static int Pick(ref DraftRandom rng, IReadOnlyList<VoteCard> cards)
        {
            int total = 0;
            for (int i = 0; i < cards.Count; i++) total += cards[i].IsMalus ? MalusWeight : 1;
            int roll = rng.NextInt(total);
            for (int i = 0; i < cards.Count; i++)
            {
                roll -= cards[i].IsMalus ? MalusWeight : 1;
                if (roll < 0) return i;
            }
            return 0;
        }
    }
}
