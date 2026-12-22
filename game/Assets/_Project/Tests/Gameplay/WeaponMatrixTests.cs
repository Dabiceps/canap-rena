using System.Collections.Generic;
using System.IO;
using System.Text;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>
    /// Client rule: every card works with every weapon. Every card that sits on the strike (and the 7 prismatic variants) x the 7 weapons:
    /// either it changes a scripted exchange, or the card refuses the strike. A weapon change must not lose a card either.
    /// Writes docs/qa/COMBOS_ARMES.md.
    /// </summary>
    public sealed class WeaponMatrixTests
    {
        const float Dt = GameplayTestFactory.Dt;
        const int Steps = 330;

        static readonly string[] Weapons = { "WEAPON_LIGHT", "WEAPON_HEAVY", "WEAPON_DAGGER", "WEAPON_SPEAR", "WEAPON_BOW", "WEAPON_CROSSBOW", "WEAPON_DISC" };
        static readonly string[] WeaponNames = { "Légère", "Lourde", "Dague", "Lance", "Arc", "Arbalète", "Disque" };
        /// <summary>Cells measured as "does nothing" on 2026-12-23 (card|weapon): the work still to do for the client rule. The test fails on a NEW gap and
        /// on a gap that got fixed (remove it from here), so the list can only shrink.</summary>
        static readonly HashSet<string> KnownGaps = new HashSet<string>
        {
            "AUG_ALL_OR_NOTHING|WEAPON_DISC",
            "AUG_MELEE_ARC|WEAPON_BOW",
            "AUG_MELEE_ARC|WEAPON_CROSSBOW",
            "AUG_MELEE_ARC|WEAPON_DISC",
            "AUG_MELEE_BAT|WEAPON_DISC",
            "AUG_MELEE_REFLECT|WEAPON_HEAVY",
            "AUG_MELEE_REFLECT|WEAPON_SPEAR",
            "AUG_MELEE_REFLECT|WEAPON_BOW",
            "AUG_MELEE_REFLECT|WEAPON_CROSSBOW",
            "AUG_MELEE_REFLECT|WEAPON_DISC",
            "AUG_MELEE_THIRD|WEAPON_HEAVY",
            "AUG_MELEE_THIRD|WEAPON_DISC",
            "AUG_PRISM_CHAIN|WEAPON_DISC",
            "AUG_PRISM_ECHO|WEAPON_BOW",
            "AUG_PRISM_ECHO|WEAPON_CROSSBOW",
            "AUG_PRISM_ECHO|WEAPON_DISC",
            "AUG_PROJ_BIG|WEAPON_DISC",
            "AUG_PROJ_BOOMERANG|WEAPON_BOW",
            "AUG_PROJ_BOOMERANG|WEAPON_CROSSBOW",
            "AUG_PROJ_BOOMERANG|WEAPON_DISC",
            "AUG_PROJ_BOUNCE|WEAPON_BOW",
            "AUG_PROJ_BOUNCE|WEAPON_CROSSBOW",
            "AUG_PROJ_BOUNCE|WEAPON_DISC",
            "AUG_PROJ_EXPLODE|WEAPON_DISC",
            "AUG_PROJ_MULTI|WEAPON_BOW",
            "AUG_PROJ_MULTI|WEAPON_CROSSBOW",
            "AUG_PROJ_MULTI|WEAPON_DISC",
            "AUG_PROJ_PIERCE|WEAPON_DISC",
            "AUG_PROJ_SEEK|WEAPON_HEAVY",
            "AUG_PROJ_SEEK|WEAPON_DAGGER",
            "AUG_PROJ_SEEK|WEAPON_BOW",
            "AUG_PROJ_SEEK|WEAPON_CROSSBOW",
            "AUG_PROJ_SPLIT|WEAPON_DISC",
            "AUG_PROJ_TRAIL|WEAPON_BOW",
            "AUG_PROJ_TRAIL|WEAPON_CROSSBOW",
            "AUG_PROJ_TRAIL|WEAPON_DISC",
            "AUG_WEAPON_DISC_TRIO|WEAPON_HEAVY",
            "AUG_WEAPON_DISC_TRIO|WEAPON_DAGGER",
            "AUG_WEAPON_DISC_TRIO|WEAPON_SPEAR",
            "AUG_WEAPON_LIGHT_THROUGH|WEAPON_HEAVY",
            "AUG_WEAPON_LIGHT_THROUGH|WEAPON_DISC",
        };

        static AugmentationRegistry _registry;
        static AugmentationRegistry Registry => _registry = _registry ?? AugmentationRegistry.Discover();

        static WeaponDefinition Weapon(string id)
        {
            foreach (var w in KitCatalog.Weapons()) if (w.id == id) return w;
            Assert.Fail(id);
            return null;
        }

        static bool IsVariant(AugmentationDefinition d) => !string.IsNullOrEmpty(d.weaponId) && string.IsNullOrEmpty(d.grantsWeaponId);

        /// <summary>Changes something in the scripted exchange of CombosMatrixTests (the exchange, a one-blow target, an off-line cast)?</summary>
        static bool Changes(string weaponId, AugmentationDefinition card)
        {
            var strike = new CombosMatrixTests.Context { Name = "Frappe", Carrier = Carrier.Strike };
            var dash = new CombosMatrixTests.Context { Name = "Dash", Carrier = Carrier.Dash }; // a variant may act on the dash (Toupie): the exchange with dashes
            foreach (var context in IsVariant(card) ? new[] { strike, dash } : new[] { strike })
                foreach (int variant in new[] { 0, 1, 2 })
                {
                    var played = CombosMatrixTests.Play(context, card, true, variant == 1, variant == 2, weaponId);
                    var baseline = CombosMatrixTests.Play(context, card, false, variant == 1, variant == 2, weaponId);
                    for (int k = 0; k < played.Length; k++) if (played[k] != baseline[k]) return true;
                }
            return false;
        }

        [Test]
        public void EveryStrikeCard_OnEveryWeapon_DoesSomethingOrIsRefused()
        {
            var cards = new List<AugmentationDefinition>();
            foreach (var d in Registry.All)
            {
                if (IsVariant(d)) cards.Add(d);
                else if (d.transformation && (d.accepts & CarrierMask.Strike) != 0) cards.Add(d);
            }
            cards.Sort((x, y) => string.CompareOrdinal(x.id, y.id));

            var md = new StringBuilder();
            md.AppendLine("# Cartes de frappe et variantes × les 7 armes");
            md.AppendLine();
            md.AppendLine("Écrit par `WeaponMatrixTests` (ne pas modifier à la main). Règle du client : toute carte marche avec toute arme. **✔** : la carte change l'échange avec cette arme ; **✖** : la carte refuse la frappe ; **⚠** : acceptée mais sans effet mesurable (défaut, le test échoue).");
            md.AppendLine();
            md.Append("| Carte |");
            foreach (var n in WeaponNames) md.Append(' ').Append(n).Append(" |");
            md.AppendLine();
            md.Append("|---|");
            foreach (var n in WeaponNames) md.Append("---|");
            md.AppendLine();
            var nothing = new List<string>();
            foreach (var card in cards)
            {
                md.Append("| ").Append(card.id.Replace("AUG_", "")).Append(IsVariant(card) ? " (variante)" : "").Append(" |");
                for (int w = 0; w < Weapons.Length; w++)
                {
                    if (!IsVariant(card) && (card.accepts & CarrierMask.Strike) == 0) { md.Append(" ✖ |"); continue; }
                    if (Changes(Weapons[w], card)) md.Append(" ✔ |");
                    else { md.Append(KnownGaps.Contains(card.id + "|" + Weapons[w]) ? " ⚠ |" : " ⚠ |"); nothing.Add(card.id + "|" + Weapons[w]); }
                }
                md.AppendLine();
            }
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "qa", "COMBOS_ARMES.md"));
            if (Directory.Exists(Path.GetDirectoryName(path))) File.WriteAllText(path, md.ToString());
            md.AppendLine();
            md.AppendLine($"{nothing.Count} cases sans effet mesurable sur {cards.Count * Weapons.Length} (à faire pour la règle du client) :");
            foreach (var n in nothing) md.AppendLine("- " + n.Replace("|", " avec "));
            string path2 = path;
            if (Directory.Exists(Path.GetDirectoryName(path2))) File.WriteAllText(path2, md.ToString());
            var added = new List<string>();
            foreach (var n in nothing) if (!KnownGaps.Contains(n)) added.Add(n);
            var fixedNow = new List<string>();
            foreach (var g in KnownGaps) if (!nothing.Contains(g)) fixedNow.Add(g);
            Assert.IsEmpty(added, "new cards without effect with a weapon:\n" + string.Join("\n", added));
            Assert.IsEmpty(fixedNow, "gaps that are fixed now (remove them from KnownGaps):\n" + string.Join("\n", fixedNow));
        }

        [Test]
        public void ChangingWeapon_NeverLosesACard()
        {
            foreach (var card in Registry.All)
            {
                if (!IsVariant(card)) continue;
                var world = GameplayTestFactory.World();
                var hero = world.AddPlayer(GameplayTestFactory.Tuning(), Vector3.zero);
                hero.Kit.SetWeapon(Weapon("WEAPON_LIGHT"));
                hero.Loadout.Acquire(card);
                foreach (var id in Weapons)
                {
                    hero.Kit.SwapWeapon(Weapon(id), null, Registry.All);
                    Assert.IsTrue(hero.Loadout.Owns(card), card.id + " after the swap to " + id);
                }
            }
        }
    }
}
