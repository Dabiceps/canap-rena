using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using CanapRena.Core.Augmentations;
using UnityEditor;
using UnityEngine;

namespace CanapRena.EditorTools
{
    /// <summary>
    /// Validates the augmentation data (tools-dev, J1 pass 4). One line per problem: severity, file, rule, detail.
    /// Menu: CanapRena/Tools/Validate augmentations.
    /// CLI:  Unity -batchmode -nographics -quit -executeMethod CanapRena.EditorTools.AugmentationValidator.RunBatch [-report path]
    /// Exit code 1 if at least one error (warnings never fail).
    /// </summary>
    public static class AugmentationValidator
    {
        public const string DefaultFolder = "Assets/_Project/Data/Augmentations";
        public const string DefaultReportPath = "Logs/augmentation-validation.txt";

        static readonly Regex IdPattern = new Regex("^(AUG|MAL|FUS)_[A-Z0-9]+(_[A-Z0-9]+)*$", RegexOptions.CultureInvariant);
        static readonly Regex KeyPattern = new Regex("^[A-Za-z0-9_]+(\\.[A-Za-z0-9_]+)+$", RegexOptions.CultureInvariant);

        public readonly struct Issue
        {
            public readonly bool IsError;
            public readonly string File;
            public readonly string Rule;
            public readonly string Message;
            public Issue(bool isError, string file, string rule, string message) { IsError = isError; File = file; Rule = rule; Message = message; }
            public override string ToString() => (IsError ? "ERROR " : "WARN  ") + File + " [" + Rule + "] " + Message;
        }

        public sealed class Report
        {
            public readonly List<Issue> Issues = new List<Issue>();
            public int AugmentationCount;
            public int ErrorCount { get { int n = 0; foreach (var i in Issues) if (i.IsError) n++; return n; } }
            public int WarningCount => Issues.Count - ErrorCount;
            public bool HasErrors => ErrorCount > 0;

            internal void Error(string file, string rule, string msg) => Issues.Add(new Issue(true, file, rule, msg));
            internal void Warn(string file, string rule, string msg) => Issues.Add(new Issue(false, file, rule, msg));

            public string ToText()
            {
                var sb = new StringBuilder();
                sb.Append("Augmentation validation: ").Append(AugmentationCount).Append(" augmentations, ")
                  .Append(ErrorCount).Append(" errors, ").Append(WarningCount).Append(" warnings\n");
                foreach (var i in Issues) sb.Append(i).Append('\n');
                return sb.ToString();
            }
        }

        [MenuItem("CanapRena/Tools/Validate augmentations")]
        public static void ValidateFromMenu()
        {
            var report = Validate(DefaultFolder);
            if (report.HasErrors) Debug.LogError(report.ToText()); else Debug.Log(report.ToText());
        }

        public static void RunBatch()
        {
            string path = DefaultReportPath;
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-report") path = args[i + 1];

            var report = Validate(DefaultFolder);
            string text = report.ToText();
            try
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(path, text);
            }
            catch (Exception e) { Debug.LogError("[AugmentationValidator] cannot write report: " + e.Message); }
            if (report.HasErrors) Debug.LogError(text); else Debug.Log(text);
            EditorApplication.Exit(report.HasErrors ? 1 : 0);
        }

        /// <summary>Validates every augmentation (and the families, rarities, phases and synergy rules) under <paramref name="folder"/>.</summary>
        public static Report Validate(string folder)
        {
            var report = new Report();
            var augs = LoadAll<AugmentationDefinition>(folder);
            report.AugmentationCount = augs.Count;

            ValidateCategories(LoadAll<FamilyDefinition>(folder), LoadAll<RarityDefinition>(folder), report);
            var phases = LoadAll<ResolutionPhase>(folder);
            ValidatePhases(phases, out var order, report);
            ValidateSynergies(LoadAll<SynergyRule>(folder), report);

            var ids = new Dictionary<string, string>(StringComparer.Ordinal);
            var nameKeys = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var pair in augs)
            {
                ValidateAugmentation(pair.Key, pair.Value, order, ids, nameKeys, report);
            }
            foreach (var pair in augs) CheckFusionCycle(pair.Key, pair.Value, report);
            ValidateReactions(Resources.Load<ReactionTable>("ReactionTable"), report);
            return report;
        }

        // ---- reactions ----

        /// <summary>Rule: the reaction table (Resources/ReactionTable) has unique ids, two different non-empty tags per line and at least one positive output.</summary>
        internal static void ValidateReactions(ReactionTable table, Report r)
        {
            const string file = "Resources/ReactionTable.asset";
            if (table == null) { r.Warn(file, "reaction-table-missing", "no ReactionTable in Resources: no reaction will fire"); return; }
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var lines = table.reactions;
            if (lines == null) return;
            for (int i = 0; i < lines.Count; i++)
            {
                var d = lines[i];
                string at = "reactions[" + i + "]";
                if (d == null) { r.Error(file, "reaction-null", at + " is null"); continue; }
                if (string.IsNullOrEmpty(d.id)) r.Error(file, "reaction-id", at + ": id is empty");
                else if (!ids.Add(d.id)) r.Error(file, "reaction-id", at + ": duplicate id '" + d.id + "'");
                if (d.tagA == AugTag.None || d.tagB == AugTag.None) r.Error(file, "reaction-tags", at + ": tagA and tagB must not be empty");
                else if (d.tagA == d.tagB) r.Error(file, "reaction-tags", at + ": tagA and tagB must differ");
                bool output = d.directDamage > 0f || (d.explosionDamage > 0f && d.explosionRadius > 0f) || (d.projectileCount > 0 && d.projectileDamage > 0f) || d.lockSeconds > 0f;
                if (!output) r.Error(file, "reaction-output", at + ": no positive output (direct damage, explosion, projectiles or freeze)");
            }
        }

        // ---- augmentations ----

        static void ValidateAugmentation(string file, AugmentationDefinition a, ResolutionOrder order,
            Dictionary<string, string> ids, Dictionary<string, string> nameKeys, Report r)
        {
            // Identity
            if (string.IsNullOrEmpty(a.id)) r.Error(file, "id-empty", "id is empty");
            else
            {
                if (!IdPattern.IsMatch(a.id)) r.Error(file, "id-format", "id '" + a.id + "' must match AUG_UPPER_SNAKE, MAL_UPPER_SNAKE or FUS_UPPER_SNAKE");
                if (ids.TryGetValue(a.id, out string other)) r.Error(file, "id-duplicate", "id '" + a.id + "' already used by " + other);
                else ids.Add(a.id, file);
                if (!string.Equals(a.id, Path.GetFileNameWithoutExtension(file), StringComparison.Ordinal))
                    r.Error(file, "id-filename", "id '" + a.id + "' differs from the file name");
            }

            // Tags
            int bits = (int)a.tags;
            if (a.tags == AugTag.None) r.Error(file, "tags-empty", "no tag");
            if ((bits & ~KnownTagMask()) != 0) r.Error(file, "tags-unknown", "unknown tag bits 0x" + (bits & ~KnownTagMask()).ToString("X"));

            // References
            if (a.rarity == null) r.Error(file, "rarity-missing", "rarity not set or asset missing");
            if (a.family == null) r.Error(file, "family-missing", "family not set or asset missing");
            CheckMissingReferences(file, a, r);

            // Levels and values
            if (a.maxLevel < 1) r.Error(file, "maxlevel", "maxLevel must be >= 1");
            int maxLevel = a.rarity != null ? Mathf.Min(Mathf.Max(a.maxLevel, 1), a.rarity.maxLevelCap) : Mathf.Max(a.maxLevel, 1);
            if (a.rarity != null && a.maxLevel > a.rarity.maxLevelCap)
                r.Warn(file, "maxlevel-cap", "maxLevel " + a.maxLevel + " is capped to " + a.rarity.maxLevelCap + " by rarity " + a.rarity.id);
            if (a.passive != AugTag.None && (a.values == null || a.values.Count == 0)) { } // a family passive: its numbers are the rule of the family, not the card's
            else if (a.values == null || a.values.Count == 0) r.Error(file, "values-empty", "no level values");
            else
            {
                if (a.values.Count > maxLevel) r.Error(file, "values-count", a.values.Count + " level entries for maxLevel " + maxLevel);
                else if (a.values.Count < maxLevel) r.Warn(file, "values-count", a.values.Count + " level entries for maxLevel " + maxLevel + " (last one is reused)");
                for (int i = 0; i < a.values.Count; i++)
                {
                    var lv = a.values[i];
                    if (lv == null) { r.Error(file, "values-null", "level " + (i + 1) + " entry is null"); continue; }
                    var keys = new HashSet<string>(StringComparer.Ordinal);
                    foreach (var e in lv.entries)
                    {
                        if (string.IsNullOrEmpty(e.key)) r.Error(file, "values-key", "level " + (i + 1) + ": empty key");
                        else if (!keys.Add(e.key)) r.Error(file, "values-key", "level " + (i + 1) + ": duplicate key '" + e.key + "'");
                        if (float.IsNaN(e.value) || float.IsInfinity(e.value)) r.Error(file, "values-nan", "level " + (i + 1) + ": '" + e.key + "' is not finite");
                    }
                }
            }

            // Text keys (no text table exists yet: format and uniqueness only)
            CheckTextKey(file, "nameKey", a.nameKey, r);
            CheckTextKey(file, "descKey", a.descKey, r);
            if (!string.IsNullOrEmpty(a.nameKey))
            {
                if (nameKeys.TryGetValue(a.nameKey, out string other)) r.Error(file, "text-duplicate", "nameKey '" + a.nameKey + "' already used by " + other);
                else nameKeys.Add(a.nameKey, file);
            }
            if (string.IsNullOrEmpty(a.vfxId)) r.Warn(file, "presentation", "vfxId empty");
            if (string.IsNullOrEmpty(a.sfxId)) r.Warn(file, "presentation", "sfxId empty");
            if (string.IsNullOrEmpty(a.iconId)) r.Warn(file, "presentation", "iconId empty");

            // Fusion
            if (a.fusionParents != null)
            {
                for (int i = 0; i < a.fusionParents.Count; i++)
                {
                    var p = a.fusionParents[i];
                    if (p == null) r.Error(file, "fusion-parent", "fusionParents[" + i + "] is missing");
                    else if (p == a) r.Error(file, "fusion-self", "an augmentation cannot be its own fusion parent");
                }
            }
            bool needsParents = a.rarity != null && a.rarity.requiresFusionParents;
            if (needsParents && (a.fusionParents == null || a.fusionParents.Count < 2))
                r.Error(file, "fusion-parent", "fusion rarity needs at least 2 fusionParents");

            // Effects
            if (a.passive != AugTag.None && (a.effects == null || a.effects.Count == 0)) { }
            else if (a.effects == null || a.effects.Count == 0) r.Warn(file, "effects-empty", "no effect");
            else
            {
                for (int i = 0; i < a.effects.Count; i++)
                {
                    var b = a.effects[i];
                    if (b == null || b.effect == null) { r.Error(file, "effect-null", "effects[" + i + "] has no effect (type missing or renamed)"); continue; }
                    CheckEffectKeysAndPhases(file, a, i, b.effect, order, r);
                }
            }
        }

        static int KnownTagMask()
        {
            int mask = 0;
            foreach (AugTag t in Enum.GetValues(typeof(AugTag))) mask |= (int)t;
            return mask;
        }

        static void CheckTextKey(string file, string field, string key, Report r)
        {
            if (string.IsNullOrEmpty(key)) r.Error(file, "text-missing", field + " is empty");
            else if (!KeyPattern.IsMatch(key)) r.Error(file, "text-format", field + " '" + key + "' must look like <id>.name (or aug.some_id.name)");
        }

        static void CheckEffectKeysAndPhases(string file, AugmentationDefinition a, int index, IAugmentationEffect effect, ResolutionOrder order, Report r)
        {
            var type = effect.GetType();
            foreach (var f in type.GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                if (f.FieldType == typeof(string) && f.Name.EndsWith("Key", StringComparison.Ordinal))
                {
                    string key = (string)f.GetValue(effect);
                    if (string.IsNullOrEmpty(key)) continue;
                    if (!AnyLevelHasKey(a, key))
                    {
                        bool strict = f.Name == "valueKey";
                        string msg = "effects[" + index + "] (" + type.Name + "): " + f.Name + " '" + key + "' is in no level of values";
                        if (strict) r.Error(file, "effect-key", msg); else r.Warn(file, "effect-key", msg);
                    }
                }
                else if (f.FieldType == typeof(ResolutionPhase))
                {
                    var phase = (ResolutionPhase)f.GetValue(effect);
                    if (phase != null && order != null && order.RankOf(phase) < 0)
                        r.Error(file, "phase-unknown", "effects[" + index + "] (" + type.Name + "): phase '" + phase.id + "' is not part of the resolution order");
                }
            }
        }

        static bool AnyLevelHasKey(AugmentationDefinition a, string key)
        {
            if (a.values == null) return false;
            foreach (var lv in a.values) if (lv != null && lv.TryGet(key, out _)) return true;
            return false;
        }

        /// <summary>Any object reference that points to a deleted asset (non-zero instance id, null object) is an error.</summary>
        static void CheckMissingReferences(string file, UnityEngine.Object asset, Report r)
        {
            var so = new SerializedObject(asset);
            var it = so.GetIterator();
            bool enter = true;
            while (it.Next(enter))
            {
                enter = true;
                if (it.propertyType == SerializedPropertyType.ObjectReference)
                {
                    if (it.objectReferenceValue == null && it.objectReferenceInstanceIDValue != 0)
                        r.Error(file, "reference-missing", "'" + it.propertyPath + "' points to a missing asset");
                }
                else if (it.propertyType == SerializedPropertyType.ManagedReference && string.IsNullOrEmpty(it.managedReferenceFullTypename))
                {
                    r.Error(file, "effect-null", "'" + it.propertyPath + "' has a missing effect type");
                }
            }
        }

        static void CheckFusionCycle(string file, AugmentationDefinition root, Report r)
        {
            if (root.fusionParents == null || root.fusionParents.Count == 0) return;
            var stack = new List<AugmentationDefinition>();
            if (FusionCycleFrom(root, root, stack, new HashSet<AugmentationDefinition>()))
                r.Error(file, "fusion-cycle", "fusion parents loop back to " + root.id);
        }

        static bool FusionCycleFrom(AugmentationDefinition root, AugmentationDefinition cur, List<AugmentationDefinition> stack, HashSet<AugmentationDefinition> visited)
        {
            if (cur.fusionParents == null) return false;
            foreach (var p in cur.fusionParents)
            {
                if (p == null || p == cur) continue; // reported elsewhere
                if (p == root) return true;
                if (!visited.Add(p)) continue;
                if (FusionCycleFrom(root, p, stack, visited)) return true;
            }
            return false;
        }

        // ---- categories, phases, synergies ----

        static void ValidateCategories(List<KeyValuePair<string, FamilyDefinition>> families, List<KeyValuePair<string, RarityDefinition>> rarities, Report r)
        {
            var ids = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var p in families)
            {
                if (string.IsNullOrEmpty(p.Value.id)) r.Error(p.Key, "family-id", "id is empty");
                else if (ids.TryGetValue(p.Value.id, out string o)) r.Error(p.Key, "family-id", "id '" + p.Value.id + "' already used by " + o);
                else ids.Add(p.Value.id, p.Key);
                CheckMissingReferences(p.Key, p.Value, r);
            }
            ids.Clear();
            foreach (var p in rarities)
            {
                if (string.IsNullOrEmpty(p.Value.id)) r.Error(p.Key, "rarity-id", "id is empty");
                else if (ids.TryGetValue(p.Value.id, out string o)) r.Error(p.Key, "rarity-id", "id '" + p.Value.id + "' already used by " + o);
                else ids.Add(p.Value.id, p.Key);
                if (p.Value.offerWeight < 0f) r.Error(p.Key, "rarity-weight", "offerWeight is negative");
                if (p.Value.maxLevelCap < 1) r.Error(p.Key, "rarity-cap", "maxLevelCap must be >= 1");
                CheckMissingReferences(p.Key, p.Value, r);
            }
        }

        static void ValidatePhases(List<KeyValuePair<string, ResolutionPhase>> phases, out ResolutionOrder order, Report r)
        {
            order = null;
            var list = new List<ResolutionPhase>();
            foreach (var p in phases) { list.Add(p.Value); CheckMissingReferences(p.Key, p.Value, r); }
            if (list.Count == 0) { r.Warn(DefaultFolder, "phases-none", "no resolution phase asset (built-in fallback order will be used)"); return; }
            if (!ResolutionOrder.TryBuild(list, out order, out string error)) r.Error(DefaultFolder + "/Phases", "phase-cycle", error);
        }

        static void ValidateSynergies(List<KeyValuePair<string, SynergyRule>> rules, Report r)
        {
            var ids = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var p in rules)
            {
                var s = p.Value;
                if (string.IsNullOrEmpty(s.id)) r.Error(p.Key, "synergy-id", "id is empty");
                else if (ids.TryGetValue(s.id, out string o)) r.Error(p.Key, "synergy-id", "id '" + s.id + "' already used by " + o);
                else ids.Add(s.id, p.Key);
                if (s.ownedTags == AugTag.None) r.Error(p.Key, "synergy-tags", "ownedTags is empty");
                if (s.boostedTags == AugTag.None) r.Error(p.Key, "synergy-tags", "boostedTags is empty");
                if (s.minOwnedCount < 1) r.Error(p.Key, "synergy-count", "minOwnedCount must be >= 1");
                if (s.weightMultiplier < 0f) r.Error(p.Key, "synergy-weight", "weightMultiplier is negative");
            }
        }

        // ---- loading ----

        static List<KeyValuePair<string, T>> LoadAll<T>(string folder) where T : ScriptableObject
        {
            var list = new List<KeyValuePair<string, T>>();
            foreach (var guid in AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var asset = AssetDatabase.LoadAssetAtPath<T>(path);
                if (asset != null) list.Add(new KeyValuePair<string, T>(path, asset));
            }
            list.Sort((a, b) => string.CompareOrdinal(a.Key, b.Key));
            return list;
        }
    }
}
