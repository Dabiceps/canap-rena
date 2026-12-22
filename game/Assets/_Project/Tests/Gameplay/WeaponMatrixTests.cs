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
        static AugmentationRegistry _registry;
        static AugmentationRegistry Registry => _registry = _registry ?? AugmentationRegistry.Discover();

        static WeaponDefinition Weapon(string id)
        {
            foreach (var w in KitCatalog.Weapons()) if (w.id == id) return w;
            Assert.Fail(id);
            return null;
        }

        static bool IsVariant(AugmentationDefinition d) => !string.IsNullOrEmpty(d.weaponId) && string.IsNullOrEmpty(d.grantsWeaponId);

        /// <summary>A second scene: a wall 3.5 m ahead, nothing in front, side targets at 45 deg (0.9 m), 30 deg (2.2 m) and 95 deg (1.5 m).
        /// Shows what the first one cannot: a shot that goes to the wall (bounce, boomerang) and the side blows of the Trio.</summary>
        static string Walled(string weaponId, AugmentationDefinition card, bool headOn = false, bool open = false)
        {
            var sink = new RecordingGameplaySink();
            var world = GameplayTestFactory.World(null, sink);
            const int size = 25;
            var cells = new TerrainCellKind[size * size];
            for (int i = 0; i < cells.Length; i++) cells[i] = TerrainCellKind.Floor;
            var heights = new float[size * size];
            var bouncy = new bool[size * size];
            for (int x = 6; x < 19 && !headOn && !open; x++) { cells[12 * size + x] = TerrainCellKind.Block; heights[12 * size + x] = 3f; bouncy[12 * size + x] = true; }
            world.Terrain = new GridTerrain(size, size, cells, new int[size * size], heights, bouncy);            var origin = new Vector3(12.5f, 0f, 8.5f);
            var tuning = GameplayTestFactory.Tuning();
            tuning.maxHealth = 1000f;
            var hero = world.AddPlayer(tuning, origin);
            hero.Kit.SetWeapon(Weapon(weaponId));
            Vector3 Spot(float degrees, float meters) => origin + new Vector3(Mathf.Sin(degrees * Mathf.Deg2Rad), 0f, Mathf.Cos(degrees * Mathf.Deg2Rad)) * meters;
            world.AddPlayer(tuning, Spot(45f, 0.9f));
            world.AddPlayer(tuning, Spot(30f, 2.2f));
            world.AddPlayer(tuning, Spot(95f, 1.5f));
            var behind = world.AddPlayer(tuning, origin + new Vector3(-1.5f, 0f, -2f));
            var gunner = world.AddPlayer(tuning, open ? origin + new Vector3(8f, 0f, 0f) : origin + new Vector3(headOn ? 0f : 1.1f, 0f, 3.2f)); // fires at the hero: what a Reflet card sends back
            gunner.Kit.SetWeapon(Weapon("WEAPON_CROSSBOW"));
            if (card != null) { if (IsVariant(card)) hero.Loadout.Acquire(card); else hero.Kit.Place(card, Carrier.Strike); }
            var sb = new StringBuilder();
            for (int t = 0; t < 300; t++)
            {
                bool at(float s) => t == Mathf.RoundToInt(s / Dt);
                var c = new PlayerCommand { Aim = new Vector2(0f, 1f) };
                c.Strike = t % 15 == 3; // presses every 0.3 s: a slow weapon takes what it can, a blow chain builds up
                world.SetCommand(hero.Id, c);
                world.SetCommand(gunner.Id, new PlayerCommand { Aim = open ? new Vector2(1f, 0f) : headOn ? new Vector2(0f, -1f) : new Vector2(-0.34f, -1f).normalized, Strike = t % 20 == 3 });
                if (at(0.02f) || at(0.6f)) world.ApplyHit(behind, hero, new HitInfo { AttackerId = behind.Id, Damage = 15f, Direction = Vector3.forward });
                world.Step(Dt);
                if (t % 3 == 0) foreach (var p in world.Projectiles) sb.Append(Mathf.Round(p.Position.x * 10f)).Append(':').Append(Mathf.Round(p.Position.z * 10f)).Append(';');
            }
            foreach (var p in world.Players) sb.Append(Mathf.Round(p.Health * 10f)).Append(',');
            var kinds = new SortedDictionary<int, int>();
            foreach (var e in sink.Events) { kinds.TryGetValue((int)e.Kind, out int n); kinds[(int)e.Kind] = n + 1; }
            foreach (var kv in kinds) sb.Append(kv.Key).Append('x').Append(kv.Value).Append(',');
            return sb.ToString();
        }

        /// <summary>Changes something in the scripted exchange of CombosMatrixTests (the exchange, a one-blow target, an off-line cast)?</summary>
        static bool Changes(string weaponId, AugmentationDefinition card)
        {
            var strike = new CombosMatrixTests.Context { Name = "Frappe", Carrier = Carrier.Strike };
            if (Walled(weaponId, card) != Walled(weaponId, null) || Walled(weaponId, card, true) != Walled(weaponId, null, true) || Walled(weaponId, card, false, true) != Walled(weaponId, null, false, true)) return true;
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
                    else { md.Append(" ⚠ |"); nothing.Add(card.id + "|" + Weapons[w]); }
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
            Assert.IsEmpty(nothing, "cards that do nothing with a weapon (client rule: every card works with every weapon):\n" + string.Join("\n", nothing));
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
