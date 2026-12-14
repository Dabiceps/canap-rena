using System.Collections.Generic;
using System.Text;

namespace CanapRena.UI
{
    /// <summary>
    /// Display texts of the J1 augmentations (id -> name, one-line description), from GDD section 4.6.
    /// Unknown ids fall back to a readable form of the id. Replaced by the string table keys (nameKey, descKey) later.
    /// </summary>
    public static class AugmentationTexts
    {
        public readonly struct Entry
        {
            public readonly string Name, Description;
            public Entry(string name, string description) { Name = name; Description = description; }
        }

        static readonly Dictionary<string, Entry> Table = new Dictionary<string, Entry>
        {
            { "AUG_PROJ_BOUNCE", new Entry("Ricochet", "Le projectile rebondit 2 fois, -10 % dégâts par rebond") },
            { "AUG_PROJ_EXPLODE", new Entry("Charge creuse", "Explose à l'impact : rayon 1,5 m, 8 dégâts") },
            { "AUG_PROJ_TRAIL", new Entry("Comète", "Traînée au sol 2 s, 6 dégâts/s") },
            { "AUG_PROJ_SPLIT", new Entry("Fourche", "Se divise en 3 éclats à 40 % des dégâts") },
            { "AUG_PROJ_MULTI", new Entry("Salve", "+2 projectiles en éventail, 70 % des dégâts chacun") },
            { "AUG_MELEE_WAVE", new Entry("Lame d'onde", "La frappe lance une onde de 5 m à 50 % des dégâts") },
            { "AUG_MELEE_BAT", new Entry("Batte", "Recul de la frappe x1,6") },
            { "AUG_DASH_TRAIL", new Entry("Sillage", "Le dash laisse une traînée 2,5 s, 8 dégâts/s") },
            { "AUG_ELEM_FIRE", new Entry("Brasier", "Vos dégâts brûlent : 3 dégâts/s pendant 3 s") },
            { "AUG_ELEM_FROST", new Entry("Givre", "-12 % de vitesse 2 s, cumul x3 puis gel 0,8 s") },
        };

        /// <summary>Appends the display name of <paramref name="id"/> (table, else the id made readable).</summary>
        public static void AppendName(StringBuilder sb, string id)
        {
            if (id != null && Table.TryGetValue(id, out var e)) { sb.Append(e.Name); return; }
            AppendReadable(sb, id, UiStrings.AugmentationIdPrefix);
        }

        /// <summary>Appends the one-line description of <paramref name="id"/>; nothing for an unknown id.</summary>
        public static void AppendDescription(StringBuilder sb, string id)
        {
            if (id != null && Table.TryGetValue(id, out var e)) sb.Append(e.Description);
        }

        /// <summary>"AUG_FIRE_BALL" -> "FIRE BALL".</summary>
        public static void AppendReadable(StringBuilder sb, string id, string prefix)
        {
            if (string.IsNullOrEmpty(id)) return;
            int start = id.StartsWith(prefix, System.StringComparison.Ordinal) ? prefix.Length : 0;
            for (int i = start; i < id.Length; i++) sb.Append(id[i] == '_' ? ' ' : id[i]);
        }
    }
}
