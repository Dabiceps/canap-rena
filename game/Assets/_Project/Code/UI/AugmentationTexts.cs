using System;
using System.Collections.Generic;
using System.Text;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.UI
{
    /// <summary>
    /// Display texts of augmentations, maluses and rarities, read from Resources/Texts/fr.json (keys "&lt;id&gt;.name",
    /// "&lt;id&gt;.desc"; rarities "&lt;id&gt;.name"). Loaded once. An unknown id falls back to a readable form of the id,
    /// an unknown description to nothing. A new augmentation = new lines in the json, no code.
    /// </summary>
    public static class AugmentationTexts
    {
        const string ResourcePath = "Texts/fr";
        const string NameSuffix = ".name", DescSuffix = ".desc", CardSuffix = ".card";

        [Serializable] sealed class FileEntry { public string key; public string value; }
        [Serializable] sealed class FileData { public FileEntry[] entries; }

        static Dictionary<string, string> _table;

        static Dictionary<string, string> Table
        {
            get
            {
                if (_table != null) return _table;
                _table = new Dictionary<string, string>(StringComparer.Ordinal);
                var asset = Resources.Load<TextAsset>(ResourcePath);
                if (asset == null) return _table;
                var data = JsonUtility.FromJson<FileData>(asset.text);
                if (data?.entries == null) return _table;
                for (int i = 0; i < data.entries.Length; i++)
                {
                    var e = data.entries[i];
                    if (e != null && !string.IsNullOrEmpty(e.key)) _table[e.key] = e.value ?? "";
                }
                return _table;
            }
        }

        /// <summary>Forces a reload of the file at the next lookup (tests, hot edits).</summary>
        public static void Reload() => _table = null;

        /// <summary>Text of an exact key; false if the file has no such line.</summary>
        public static bool TryGet(string key, out string text)
        {
            text = null;
            return !string.IsNullOrEmpty(key) && Table.TryGetValue(key, out text);
        }

        /// <summary>Appends the display name of <paramref name="id"/> (file, else the id made readable).</summary>
        public static void AppendName(StringBuilder sb, string id)
        {
            if (Lookup(id, NameSuffix, out var s)) { sb.Append(s); return; }
            AppendReadable(sb, id, UiStrings.AugmentationIdPrefix);
        }

        /// <summary>The text printed on a card: the short version (<c>.card</c> key) when the full description is too long for a card, else the description.</summary>
        public static void AppendCardDescription(StringBuilder sb, string id)
        {
            if (Lookup(id, CardSuffix, out var s)) { sb.Append(s); return; }
            AppendDescription(sb, id);
        }

        /// <summary>Appends the one-line description of <paramref name="id"/>; nothing for an unknown id.</summary>
        public static void AppendDescription(StringBuilder sb, string id)
        {
            if (Lookup(id, DescSuffix, out var s)) sb.Append(s);
        }

        /// <summary>Appends the name of a rarity (its nameKey, else "&lt;id&gt;.name", else the id made readable).</summary>
        public static void AppendRarityName(StringBuilder sb, RarityDefinition rarity)
        {
            if (rarity == null) return;
            if (TryGet(rarity.nameKey, out var s) || Lookup(rarity.id, NameSuffix, out s)) { sb.Append(s); return; }
            AppendReadable(sb, rarity.id, UiStrings.RarityIdPrefix);
        }

        /// <summary>"AUG_FIRE_BALL" -> "FIRE BALL".</summary>
        public static void AppendReadable(StringBuilder sb, string id, string prefix)
        {
            if (string.IsNullOrEmpty(id)) return;
            int start = id.StartsWith(prefix, StringComparison.Ordinal) ? prefix.Length : 0;
            for (int i = start; i < id.Length; i++) sb.Append(id[i] == '_' ? ' ' : id[i]);
        }

        // Lookups run only when a text is rewritten (signature change), so the concatenation does not matter per frame.
        static bool Lookup(string id, string suffix, out string text)
        {
            text = null;
            return !string.IsNullOrEmpty(id) && Table.TryGetValue(id + suffix, out text);
        }
    }
}
