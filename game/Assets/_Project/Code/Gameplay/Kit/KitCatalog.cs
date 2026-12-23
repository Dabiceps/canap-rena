using System;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>Weapons and spells shipped as assets under Resources/Kit, sorted by id so the draw only depends on the seed.</summary>
    public static class KitCatalog
    {
        public static WeaponDefinition[] Weapons()
        {
            var all = Resources.LoadAll<WeaponDefinition>("Kit/Weapons");
            Array.Sort(all, (a, b) => string.CompareOrdinal(a.id, b.id));
            return all;
        }

        /// <summary>The spells the draft offers. The others stay playable from data and tests, they are only no longer drawn.</summary>
        public static SpellDefinition[] DraftSpells() => Array.FindAll(Spells(), s => s.draftable);

        public static SpellDefinition[] Spells()
        {
            var all = Resources.LoadAll<SpellDefinition>("Kit/Spells");
            Array.Sort(all, (a, b) => string.CompareOrdinal(a.id, b.id));
            return all;
        }
    }
}
