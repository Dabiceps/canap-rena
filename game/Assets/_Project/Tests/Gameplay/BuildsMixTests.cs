using System.Collections.Generic;
using System.Linq;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;
using static CanapRena.Tests.Gameplay.GameplayTestFactory;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>
    /// docs/design/BUILDS.md, « comment on sait que c'est réussi » : 200 mélanges de 2 à 6 cartes par sort (boule de feu, Tornade, Muraille).
    /// Chaque chaîne finit, reste sous 40 objets et 60 dégâts par personne, et ajouter une carte change toujours le résultat.
    /// </summary>
    public sealed class BuildsMixTests
    {
        const int Mixes = 200, Ticks = 1500;
        static AugmentationRegistry _registry;

        sealed class Result { public int Signature, Peak; public float WorstDamage; public bool Ended; }

        static IReadOnlyList<AugmentationDefinition> Registry()
        {
            _registry = _registry ?? AugmentationRegistry.Discover();
            return _registry.All;
        }

        static SpellDefinition SpellAsset(string id) => System.Array.Find(KitCatalog.Spells(), x => x.id == id);

        /// <summary>Cards that sit on that spell, in a fixed order.</summary>
        static List<AugmentationDefinition> Pool(string spellId)
        {
            var world = World();
            var probe = world.AddPlayer(Tuning(), Vector3.zero);
            if (spellId != null) probe.Kit.SetSpell(0, SpellAsset(spellId));
            return Registry().Where(c => c.transformation && probe.Kit.CanPlace(c, Carrier.Spell1)).OrderBy(c => c.id, System.StringComparer.Ordinal).ToList();
        }

        static Result Run(string spellId, IList<AugmentationDefinition> cards)
        {
            var world = World();
            var caster = world.AddPlayer(Tuning(), new Vector3(1.5f, 0f, 2.5f));
            var a = world.AddPlayer(Tuning(), new Vector3(6f, 0f, 2.5f));
            var b = world.AddPlayer(Tuning(), new Vector3(8f, 0f, 4.5f));
            if (spellId != null) caster.Kit.SetSpell(0, SpellAsset(spellId));
            foreach (var c in cards) Assert.IsTrue(caster.Kit.Place(c, Carrier.Spell1), c.id);
            var r = new Result();
            int h = 17;
            for (int t = 0; t < Ticks; t++)
            {
                world.SetCommand(caster.Id, new PlayerCommand { Spell = t == 0 || t == 50, Aim = new Vector2(1f, t > 20 && t < 40 ? 0.3f : 0f) });
                world.Step(Dt);
                int n = world.Projectiles.Count;
                r.Peak = Mathf.Max(r.Peak, n);
                Vector3 sum = Vector3.zero;
                float radii = 0f;
                foreach (var p in world.Projectiles) { sum += p.Position; radii += p.Radius; }
                h = h * 31 + n; h = h * 31 + Mathf.RoundToInt(sum.x * 10f); h = h * 31 + Mathf.RoundToInt(sum.z * 10f); h = h * 31 + Mathf.RoundToInt(radii * 100f);
                h = h * 31 + world.Tornadoes.Count * 7 + world.Walls.Count;
            }
            h = h * 31 + Mathf.RoundToInt(a.Health * 10f); h = h * 31 + Mathf.RoundToInt(b.Health * 10f);
            r.Signature = h;
            r.WorstDamage = Mathf.Max(a.MaxHealth - a.Health, b.MaxHealth - b.Health);
            r.Ended = world.Projectiles.Count == 0 && world.Tornadoes.Count == 0 && world.Walls.Count == 0;
            return r;
        }

        static void Check(string spellId)
        {
            var pool = Pool(spellId);
            Assert.GreaterOrEqual(pool.Count, 8, "cards for " + (spellId ?? "the fireball"));
            var failures = new List<string>();
            int spell = spellId == null ? 0 : spellId.GetHashCode() & 0xff;
            var rng = new System.Random(1234 + (spellId == null ? 0 : spellId.Length * 97));
            for (int i = 0; i < Mixes; i++)
            {
                int size = Mathf.Min(pool.Count - 1, 2 + rng.Next(5));
                var mix = pool.OrderBy(_ => rng.Next()).Take(size).ToList();
                var extra = pool.Where(c => !mix.Contains(c)).OrderBy(_ => rng.Next()).First();
                string name = string.Join("+", mix.Select(c => c.id.Replace("AUG_", "")));
                var one = Run(spellId, mix);
                if (!one.Ended) failures.Add("does not end: " + name);
                if (one.Peak > 40) failures.Add("peak " + one.Peak + ": " + name);
                if (one.WorstDamage > 60.01f) failures.Add("damage " + one.WorstDamage + ": " + name);
                var more = new List<AugmentationDefinition>(mix) { extra };
                if (Run(spellId, more).Signature == one.Signature) failures.Add("adding " + extra.id + " changes nothing: " + name);
            }
            Assert.IsEmpty(failures, string.Join("\n", failures.Take(25)) + "\n(" + failures.Count + " in all)");
        }

        [Test] public void Fireball_TwoHundredMixes() => Check(null);
        [Test] public void Tornado_TwoHundredMixes() => Check("SPELL_TORNADO");
        [Test] public void Wall_TwoHundredMixes() => Check("SPELL_WALL");
    }
}
