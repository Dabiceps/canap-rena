using System;
using System.Collections.Generic;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;

namespace CanapRena.Net.Dev
{
    /// <summary>Rehearsals only: three spells and many cards for everybody before the first step, drawn from the seed, so the same on every computer.</summary>
    public static class LoadedBuild
    {
        /// <summary>The 14 cards of BUILDS.md.</summary>
        public static readonly string[] ChainCards =
        {
            "AUG_PROJ_SPLIT", "AUG_PROJ_EXPLODE", "AUG_PROJ_BOUNCE", "AUG_PROJ_MULTI", "AUG_PRISM_ECHO", "AUG_PROJ_SEEK", "AUG_PROJ_BOOMERANG", "AUG_PROJ_BIG",
            "AUG_PROJ_AVALANCHE", "AUG_PROJ_SOW", "AUG_PROJ_SATELLITES", "AUG_PROJ_LEASH", "AUG_PROJ_RAIN", "AUG_PROJ_FUSION",
        };

        /// <param name="turn">Set: the spells go round match after match, so that a few matches see them all. Otherwise the seed draws them.</param>
        /// <returns>How many cards were taken in all.</returns>
        public static int Give(GameplayWorld world, int seed, int cardsPerSpell, int turn = -1)
        {
            var cards = new List<AugmentationDefinition>();
            foreach (string id in ChainCards) if (AugmentationRegistry.Discover().TryGet(id, out var card)) cards.Add(card);
            var spells = (SpellDefinition[])KitCatalog.DraftSpells().Clone();
            Array.Sort(spells, (a, b) => string.CompareOrdinal(a.id, b.id));
            int taken = 0;
            for (int p = 0; p < world.Players.Count; p++)
            {
                var kit = world.GetPlayer(p).Kit;
                var rng = new DraftRandom(DraftRandom.Derive(seed, 4242, p));
                int first = rng.NextInt(spells.Length);
                if (turn >= 0) first = (turn * world.Players.Count + p) * 3 % spells.Length;
                for (int s = 0; s < 3; s++)
                {
                    kit.SetSpell(s, spells[(first + s) % spells.Length]);
                    var pool = new List<AugmentationDefinition>(cards);
                    for (int n = 0; n < cardsPerSpell && pool.Count > 0;)
                    {
                        int i = rng.NextInt(pool.Count);
                        if (kit.Place(pool[i], (Carrier)((int)Carrier.Spell1 + s))) { n++; taken++; }
                        pool.RemoveAt(i);
                    }
                }
            }
            return taken;
        }
    }
}
