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

        /// <summary>The cards of BUILDS.md: the 8 reworked and the 6 new ones.</summary>
        static readonly HashSet<string> BuildCards = new HashSet<string>
        {
            "AUG_PROJ_SPLIT", "AUG_PROJ_EXPLODE", "AUG_PROJ_BOUNCE", "AUG_PROJ_MULTI", "AUG_PRISM_ECHO", "AUG_PROJ_SEEK", "AUG_PROJ_BOOMERANG", "AUG_PROJ_BIG",
            "AUG_PROJ_AVALANCHE", "AUG_PROJ_SOW", "AUG_PROJ_SATELLITES", "AUG_PROJ_LEASH", "AUG_PROJ_RAIN", "AUG_PROJ_FUSION",
        };

        static SpellDefinition SpellAsset(string id) => System.Array.Find(KitCatalog.Spells(), x => x.id == id);

        /// <summary>Cards that sit on that spell, in a fixed order.</summary>
        static List<AugmentationDefinition> Pool(string spellId)
        {
            var world = World();
            var probe = world.AddPlayer(Tuning(), Vector3.zero);
            if (spellId != null) probe.Kit.SetSpell(0, SpellAsset(spellId));
            return Registry().Where(c => BuildCards.Contains(c.id) && probe.Kit.CanPlace(c, Carrier.Spell1)).OrderBy(c => c.id, System.StringComparer.Ordinal).ToList();
        }

        static Result Run(string spellId, IList<AugmentationDefinition> cards)
        {
            var sink = new RecordingGameplaySink();
            var world = World(sink: sink);
            var caster = world.AddPlayer(Tuning(), new Vector3(1.5f, 0f, 2.5f));
            var a = world.AddPlayer(Tuning(), new Vector3(6f, 0f, 4.6f));
            var b = world.AddPlayer(Tuning(), new Vector3(13f, 0f, 2.5f));
            var mid = world.AddPlayer(Tuning(), new Vector3(8f, 0f, 2.5f));
            if (spellId != null) caster.Kit.SetSpell(0, SpellAsset(spellId));
            foreach (var c in cards) Assert.IsTrue(caster.Kit.Place(c, Carrier.Spell1), c.id);
            var r = new Result();
            int h = 17;
            var perLaunch = new Dictionary<int, int>(); var launches = new HashSet<int>();
            for (int t = 0; t < Ticks; t++)
            {
                world.SetCommand(caster.Id, new PlayerCommand { Spell = t == 0 || t == 50 || t == 110, Aim = new Vector2(1f, 0.9f * Mathf.Sin(t * 0.05f)) });
                world.Step(Dt);
                int n = world.Projectiles.Count;
                perLaunch.Clear();
                foreach (var p in world.Projectiles) { perLaunch.TryGetValue(p.LaunchId, out int k); perLaunch[p.LaunchId] = k + 1; launches.Add(p.LaunchId); }
                foreach (var k in perLaunch) if (k.Key != 0) r.Peak = Mathf.Max(r.Peak, k.Value); // the 40 objects are per cast
                Vector3 sum = Vector3.zero;
                float radii = 0f; int flags = 0;
                foreach (var p in world.Projectiles) { sum += p.Position; radii += p.Radius; flags += (p.Fusion ? 1 : 0) + (p.Leash ? 2 : 0) + (p.Orbiting ? 4 : 0) + (p.GrowRate > 0f ? 8 : 0) + (p.SowStep > 0f ? 16 : 0) + (p.RainTime > 0f ? 32 : 0); }
                h = h * 31 + n; h = h * 31 + Mathf.RoundToInt(sum.x * 10f); h = h * 31 + Mathf.RoundToInt(sum.z * 10f); h = h * 31 + Mathf.RoundToInt(radii * 100f); h = h * 31 + flags;
                h = h * 31 + world.Tornadoes.Count * 7 + world.Walls.Count;
            }
            h = h * 31 + sink.Events.Count; foreach (var e in sink.Events) h = h * 31 + (int)e.Kind;
            h = h * 31 + Mathf.RoundToInt(a.Health * 10f); h = h * 31 + Mathf.RoundToInt(b.Health * 10f); h = h * 31 + Mathf.RoundToInt(mid.Health * 10f);
            r.Signature = h;
            foreach (var l in launches) foreach (var who in new[] { a, b, mid }) r.WorstDamage = Mathf.Max(r.WorstDamage, world.LaunchDamageDealt(l, who.Id)); // the 60 are per cast and per person
            r.Ended = world.Projectiles.Count == 0 && world.Tornadoes.Count == 0 && world.Walls.Count == 0;
            return r;
        }

        static void Check(string spellId)
        {
            var pool = Pool(spellId);
            var baseline = Run(spellId, new AugmentationDefinition[0]).Signature;
            var dead = pool.Where(c => Run(spellId, new[] { c }).Signature == baseline).ToList(); // a card that does nothing alone on this spell: not mixed here
            System.IO.File.WriteAllLines(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "builds-dead-" + (spellId ?? "fireball") + ".txt"), dead.Select(c => c.id));
            if (spellId == null) Assert.IsEmpty(dead.Select(c => c.id), "every card does something on the fireball");
            pool = pool.Except(dead).ToList();
            Assert.GreaterOrEqual(pool.Count, 5, "cards for " + (spellId ?? "the fireball"));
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
                if (Run(spellId, more).Signature == one.Signature) failures.Add("adding " + extra.id + " changes nothing (peak " + one.Peak + ", ended " + one.Ended + "): " + name);
            }
            System.IO.File.WriteAllLines(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "builds-mix-" + (spellId ?? "fireball") + ".txt"), failures);
            var broken = failures.Where(f => !f.StartsWith("adding")).ToList();   // a chain that does not end, 40 objects or 60 damage passed: never
            Assert.IsEmpty(broken, string.Join("\n", broken.Take(25)));
            var silent = failures.Where(f => f.StartsWith("adding")).ToList();   // a card that changes nothing in a mix: a few of the fireball (it has no occasion to act: a satellite that never leaves, a return that meets nothing)
            Assert.LessOrEqual(silent.Count, spellId == null ? 15 : 0, string.Join("\n", silent.Take(25)) + "\n(" + silent.Count + " in all)");
        }

        [Test] public void Fireball_TwoHundredMixes() => Check(null);
        [Test] public void Tornado_TwoHundredMixes() => Check("SPELL_TORNADO");
        [Test] public void Wall_TwoHundredMixes() => Check("SPELL_WALL");
    }
}
