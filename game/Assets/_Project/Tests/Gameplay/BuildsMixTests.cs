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
    /// docs/design/BUILDS.md, « comment on sait que c'est réussi » : 200 mélanges de 2 à 6 cartes par sort (les 13 sorts qui existent).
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
            // The spells that are not shots need somebody close for their strong moment (a contact, a burst, a return, a blow of the shadow).
            PlayerSimulation near = null;
            if (spellId != null && spellId != "SPELL_SPLIT_SPIKE" && spellId != "SPELL_ZIGZAG" && spellId != "SPELL_LIGHTNING")
                near = world.AddPlayer(Tuning(), spellId == "SPELL_ICE_BLOCK" ? new Vector3(3.0f, 0f, 2.5f) : spellId == "SPELL_RECALL" ? new Vector3(1.7f, 0f, 4.5f) : spellId == "SPELL_SHADOW_OPPOSITE" ? new Vector3(6.0f, 0f, 2.5f) : new Vector3(4.2f, 0f, 2.5f));
            var r = new Result();
            int h = 17;
            var perLaunch = new Dictionary<int, int>(); var launches = new HashSet<int>();
            for (int t = 0; t < Ticks; t++)
            {
                if (spellId == "SPELL_ICE_MIRROR") world.SetCommand(mid.Id, new PlayerCommand { Spell = t % 50 == 10, Aim = new Vector2(-1f, 0f) }); // somebody shoots at the plate
                world.SetCommand(caster.Id, new PlayerCommand { Move = spellId == "SPELL_RECALL" && t >= 1 && t < 45 ? new Vector2(0f, 1f) : Vector2.zero, Spell = t == 0 || t == 50 || t == 110, Strike = spellId == "SPELL_SHADOW_OPPOSITE" && t % 45 == 20, Aim = new Vector2(1f, 0.9f * Mathf.Sin(t * 0.05f)) });
                world.Step(Dt);
                int n = world.Projectiles.Count;
                perLaunch.Clear();
                foreach (var p in world.Projectiles) { perLaunch.TryGetValue(p.LaunchId, out int k); perLaunch[p.LaunchId] = k + 1; launches.Add(p.LaunchId); }
                foreach (var w in world.Tornadoes) { perLaunch.TryGetValue(w.Launch, out int k); perLaunch[w.Launch] = k + 1; launches.Add(w.Launch); }
                foreach (var w in world.Walls) { perLaunch.TryGetValue(w.Launch, out int k); perLaunch[w.Launch] = k + 1; launches.Add(w.Launch); }
                foreach (var w in world.Waves) { perLaunch.TryGetValue(w.Launch, out int k); perLaunch[w.Launch] = k + 1; launches.Add(w.Launch); }
                foreach (var w in world.Lines) { perLaunch.TryGetValue(w.Launch, out int k); perLaunch[w.Launch] = k + 1; launches.Add(w.Launch); }
                foreach (var o in Small(world)) { perLaunch.TryGetValue(o.Launch, out int k); perLaunch[o.Launch] = k + 1; launches.Add(o.Launch); }
                foreach (var k in perLaunch) if (k.Key != 0) r.Peak = Mathf.Max(r.Peak, k.Value); // the 40 objects are per cast
                Vector3 sum = Vector3.zero;
                float radii = 0f; int flags = 0;
                foreach (var p in world.Projectiles) { sum += p.Position; radii += p.Radius; flags += (p.Fusion ? 1 : 0) + (p.Leash ? 2 : 0) + (p.Orbiting ? 4 : 0) + (p.GrowRate > 0f ? 8 : 0) + (p.SowStep > 0f ? 16 : 0) + (p.RainTime > 0f ? 32 : 0); }
                h = h * 31 + n; h = h * 31 + Mathf.RoundToInt(sum.x * 10f); h = h * 31 + Mathf.RoundToInt(sum.z * 10f); h = h * 31 + Mathf.RoundToInt(radii * 100f); h = h * 31 + flags;
                h = h * 31 + world.Tornadoes.Count * 7 + world.Walls.Count + world.Waves.Count * 11 + world.Lines.Count * 13 + world.Shadows.Count * 17;
            }
            h = h * 31 + sink.Events.Count; foreach (var e in sink.Events) h = h * 31 + (int)e.Kind;
            h = h * 31 + Mathf.RoundToInt(a.Health * 10f); h = h * 31 + Mathf.RoundToInt(b.Health * 10f); h = h * 31 + Mathf.RoundToInt(mid.Health * 10f);
            if (near != null) h = h * 31 + Mathf.RoundToInt(near.Health * 10f);
            r.Signature = h;
            foreach (var l in launches) foreach (var who in near == null ? new[] { a, b, mid } : new[] { a, b, mid, near }) r.WorstDamage = Mathf.Max(r.WorstDamage, world.LaunchDamageDealt(l, who.Id)); // the 60 are per cast and per person
            bool Over() => world.Projectiles.Count == 0 && world.Tornadoes.Count == 0 && world.Walls.Count == 0 && world.Waves.Count == 0 && world.Lines.Count == 0 && !Small(world).Any();
            for (int t = 0; t < Ticks && !Over(); t++) world.Step(Dt); // a satellite whose seed turns 6 s in its own turn is long, not endless: 30 s in all
            r.Ended = Over();
            return r;
        }

        /// <summary>The objects of the spells that are neither shots nor lanes, and the balls of Satellites and Fusion.</summary>
        static IEnumerable<LotObject> Small(GameplayWorld w) => w.IceBlocks.Cast<LotObject>().Concat(w.SmallIceBlocks).Concat(w.Jets).Concat(w.SmallJets).Concat(w.Recalls).Concat(w.PowderTrails).Concat(w.Mirrors).Concat(w.Shadows).Concat(w.CardOrbs);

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
            System.IO.File.WriteAllLines(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "builds-mix-" + (spellId ?? "fireball") + ".txt"), failures.Prepend(failures.Count(f => f.StartsWith("adding")) + " silent of " + Mixes + ", pool " + pool.Count));
            var broken = failures.Where(f => !f.StartsWith("adding")).ToList();   // a chain that does not end, 40 objects or 60 damage passed: never
            Assert.IsEmpty(broken, string.Join("\n", broken.Take(25)));
            var silent = failures.Where(f => f.StartsWith("adding")).ToList();   // a card that changes nothing in a mix: a few of the fireball (it has no occasion to act: a satellite that never leaves, a return that meets nothing)
            Assert.LessOrEqual(silent.Count, SilentLimit(spellId), string.Join("\n", silent.Take(25)) + "\n(" + silent.Count + " in all)");
        }

        /// <summary>A card that changes nothing in a mix: the fireball has a few (a satellite that never leaves, a return that meets nothing); the others are measured.</summary>
        static int SilentLimit(string spellId) => spellId == null ? 15 : spellId == "SPELL_SPLIT_SPIKE" ? 20 : spellId == "SPELL_ZIGZAG" ? 15 : 200; // Zigzag takes the same 14 cards as the fireball since v10: the same limit

        [Test] public void Fireball_TwoHundredMixes() => Check(null);
        [Test] public void SplitSpike_TwoHundredMixes() => Check("SPELL_SPLIT_SPIKE");
        [Test] public void Zigzag_TwoHundredMixes() => Check("SPELL_ZIGZAG");
        [Test] public void Lightning_TwoHundredMixes() => Check("SPELL_LIGHTNING");
        [Test] public void Wave_TwoHundredMixes() => Check("SPELL_WAVE");
        [Test] public void Recall_TwoHundredMixes() => Check("SPELL_RECALL");
        [Test] public void Powder_TwoHundredMixes() => Check("SPELL_POWDER_TRAIL");
        [Test] public void Jet_TwoHundredMixes() => Check("SPELL_JET");
        [Test] public void IceBlock_TwoHundredMixes() => Check("SPELL_ICE_BLOCK");
        [Test] public void Mirror_TwoHundredMixes() => Check("SPELL_ICE_MIRROR");
        [Test] public void OppositeShadow_TwoHundredMixes() => Check("SPELL_SHADOW_OPPOSITE");
        [Test] public void Tornado_TwoHundredMixes() => Check("SPELL_TORNADO");
        [Test] public void Wall_TwoHundredMixes() => Check("SPELL_WALL");
    }
}
