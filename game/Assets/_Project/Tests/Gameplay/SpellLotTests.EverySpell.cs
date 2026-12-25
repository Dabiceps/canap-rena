using System.Collections.Generic;
using System.Linq;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>Every card on every spell of the draft: the six cards of the ball, and real small copies for the five spells whose child was a spark.</summary>
    public sealed partial class SpellLotTests
    {
        static readonly string[] SixCards = { "AUG_PROJ_SOW", "AUG_PROJ_RAIN", "AUG_PROJ_SATELLITES", "AUG_PROJ_AVALANCHE", "AUG_PROJ_LEASH", "AUG_PROJ_FUSION" };

        static IEnumerable<LotObject> Objects(GameplayWorld w) => w.IceBlocks.Cast<LotObject>().Concat(w.SmallIceBlocks).Concat(w.Jets).Concat(w.SmallJets).Concat(w.Recalls).Concat(w.PowderTrails).Concat(w.Mirrors)
            .Concat(w.Shadows).Concat(w.CardOrbs).Concat(w.Snares).Concat(w.Sliders).Concat(w.WindShifts).Concat(w.Sosies).Concat(w.Chunks).Concat(w.Surfs).Concat(w.LateShadows).Concat(w.Rolls);

        static bool Over(GameplayWorld w) => w.Projectiles.Count == 0 && w.Tornadoes.Count == 0 && w.Walls.Count == 0 && w.Waves.Count == 0 && w.Lines.Count == 0 && !Objects(w).Any();

        sealed class Played { public string Felt; public int Peak; public float Worst; public bool Ended; }

        /// <summary>The same exchange for all: people all around, near and far, some shoot, some strike; the caster turns, walks, strikes and casts as often as he can.</summary>
        static Played Exchange(string spell, int seed, float seconds, params string[] cards)
        {
            var rng = new System.Random(seed); var walks = new Vector2[8];
            var s = Middle(spell, cards);
            s.Hero.Teleport(new Vector3(12.5f, 0f, 12.5f));
            for (int i = 0; i < 6; i++) { float a = i * 1.0472f + 0.2f + (float)rng.NextDouble(), r = 1.6f + 5f * (float)rng.NextDouble(); s.Dummy(12.5f + Mathf.Sin(a) * r, 12.5f + Mathf.Cos(a) * r); }
            foreach (int i in new[] { 1, 3 }) s.World.Players[i].Kit.SetSpell(0, Spell("SPELL_FIREBALL"));
            var played = new Played(); var count = new Dictionary<int, int>(); var launches = new HashSet<int>();
            void Watch(int t)
            {
                float yaw = 0.2f + t * Dt * 0.9f;
                if (t * Dt < 14f)
                {
                    s.Next[0].Aim = new Vector2(Mathf.Sin(yaw), Mathf.Cos(yaw));
                    s.Next[0].Spell = t % 75 == 60;
                    s.Next[0].SpellsHeld = t % 150 >= 60 && t % 150 < 110 ? (byte)1 : (byte)0;
                    s.Next[0].Strike = t % 80 == 30;
                    s.Next[0].Move = t % 300 < 160 ? new Vector2(Mathf.Sin(t * Dt * 3f), Mathf.Cos(t * Dt * 3f)) : Vector2.zero;
                    foreach (int i in new[] { 1, 3 }) { var to = s.Hero.Position - s.World.Players[i].Position; s.Next[i].Aim = new Vector2(to.x, to.z).normalized; s.Next[i].Spell = t % 90 == 20 * i; }
                }
                if (t % 60 == 0) for (int i = 1; i < 7; i++) walks[i] = rng.NextDouble() < 0.4 ? Vector2.zero : new Vector2((float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f).normalized * 0.5f;
                for (int i = 1; i < 7; i++) { var p = s.World.Players[i].Position; s.Next[i].Move = (p - s.Hero.Position).magnitude > 5f ? new Vector2(s.Hero.Position.x - p.x, s.Hero.Position.z - p.z).normalized * 0.8f : walks[i]; }
                count.Clear();
                void Add(int launch) { if (launch == 0) return; count.TryGetValue(launch, out int n); count[launch] = n + 1; launches.Add(launch); }
                foreach (var p in s.World.Projectiles) if (p.OwnerId == 0) Add(p.LaunchId);
                foreach (var o in s.World.Tornadoes) Add(o.Launch); foreach (var o in s.World.Walls) Add(o.Launch); foreach (var o in s.World.Waves) Add(o.Launch); foreach (var o in s.World.Lines) Add(o.Launch);
                foreach (var o in Objects(s.World)) Add(o.Launch);
                foreach (var n in count.Values) played.Peak = Mathf.Max(played.Peak, n);
            }
            s.Run(seconds, Watch);
            played.Ended = Over(s.World);
            foreach (int l in launches) for (int i = 1; i < s.World.Players.Count; i++) played.Worst = Mathf.Max(played.Worst, s.World.LaunchDamageDealt(l, i));
            // What the players felt, never the mere presence of an object: a card that only draws something does not count.
            played.Felt = string.Join(" ", s.World.Players.Select(p => Mathf.RoundToInt(p.Health * 10f) + "/" + Mathf.RoundToInt(p.Position.x * 20f) + ":" + Mathf.RoundToInt(p.Position.z * 20f)))
                + " hits " + s.Count(GameplayEventKind.Hit);
            return played;
        }

        const int Seeds = 12; // other people, elsewhere: it stops at the first exchange where the card is felt
        static IEnumerable<string> Drafted => KitCatalog.DraftSpells().Select(x => x.id).OrderBy(x => x, System.StringComparer.Ordinal);

        [Test]
        public void SixCards_OnEverySpell_AreFeltByThePlayers_AndTheChainEnds()
        {
            var wrong = new List<string>(); int n = 0;
            foreach (string spell in Drafted)
            {
                n++;
                var bare = new string[Seeds + 1];
                foreach (string card in SixCards)
                {
                    var probe = Middle(spell);
                    if (!probe.Hero.Kit.CanPlace(Card(card), Carrier.Spell1)) { wrong.Add(card + " refused by " + spell); continue; }
                    bool felt = false;
                    for (int i = 1; i <= Seeds && !felt; i++) felt = Exchange(spell, i, 18f, card).Felt != (bare[i] = bare[i] ?? Exchange(spell, i, 18f).Felt);
                    var one = Exchange(spell, 1, 40f, card);
                    if (!felt) wrong.Add(card + " on " + spell + ": nothing felt");
                    if (!one.Ended) wrong.Add(card + " on " + spell + ": does not end");
                    if (one.Peak > 40 || one.Worst > 60.01f) wrong.Add(card + " on " + spell + ": " + one.Peak + " objects, " + one.Worst + " damage");
                }
            }
            Assert.AreEqual(21, n);
            Assert.IsEmpty(wrong, wrong.Count + "\n" + string.Join("\n", wrong));
        }

        [Test]
        public void SixCardsTogether_WithDivisionAndRicochet_StayUnderTheLimits_AndEnd()
        {
            var wrong = new List<string>();
            foreach (string spell in Drafted)
                foreach (var more in new[] { new[] { "AUG_PROJ_SPLIT" }, new[] { "AUG_PROJ_BOUNCE", "AUG_PROJ_BOOMERANG" }, new[] { "AUG_PROJ_MULTI", "AUG_PRISM_ECHO" } })
                {
                    var probe = Middle(spell);
                    var all = SixCards.Concat(more).Where(c => probe.Hero.Kit.CanPlace(Card(c), Carrier.Spell1)).ToArray();
                    var one = Exchange(spell, 1, 45f, all);
                    if (!one.Ended) wrong.Add(spell + " + " + more[0] + ": does not end");
                    if (one.Peak > 40) wrong.Add(spell + " + " + more[0] + ": " + one.Peak + " objects");
                    if (one.Worst > 60.01f) wrong.Add(spell + " + " + more[0] + ": " + one.Worst + " damage");
                }
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }

        [Test]
        public void FiveSpells_ChildrenAreSmallCopies_ThatKeepTheCards([Values("SPELL_RECALL", "SPELL_POWDER_TRAIL", "SPELL_JET", "SPELL_ICE_BLOCK", "SPELL_ICE_MIRROR")] string spell)
        {
            var s = Middle(spell, "AUG_PROJ_MULTI", "AUG_PROJ_EXPLODE"); // Fourche makes children at the cast, Charge creuse must still act on them
            for (int i = 0; i < 3; i++) s.Dummy(10.5f + 2f * i, 10.8f);
            var children = new HashSet<int>(); int sparks = 0; float smallest = 1f; ulong met = 0UL;
            s.Press();
            s.Run(8f, t =>
            {
                s.Next[0].Aim = new Vector2(0f, 1f);
                if (spell == "SPELL_POWDER_TRAIL" || spell == "SPELL_RECALL") s.Next[0].Move = t < 60 ? new Vector2(1f, 0f) : Vector2.zero;
                if (t == 90) s.Next[0].Spell = spell != "SPELL_ICE_MIRROR";
                IEnumerable<LotObject> mine = spell == "SPELL_RECALL" ? s.World.Recalls : spell == "SPELL_POWDER_TRAIL" ? s.World.PowderTrails : spell == "SPELL_JET" ? s.World.SmallJets
                    : spell == "SPELL_ICE_BLOCK" ? s.World.SmallIceBlocks : (IEnumerable<LotObject>)s.World.Mirrors;
                foreach (var o in mine) if (o.Generation > 0) { children.Add(o.Id); smallest = Mathf.Min(smallest, o.Scale); met |= o.Lineage; Assert.AreNotEqual(0, o.Launch); }
                sparks += s.World.Lines.Count;
            });
            Assert.GreaterOrEqual(children.Count, 2, "small copies of the spell");
            Assert.AreEqual(0, sparks, "no spark any more");
            Assert.Less(smallest, 1f);
            Assert.AreNotEqual(0UL, met, "they know which cards have acted");
            Assert.IsTrue(Over(s.World), "all of it ends");
        }

        [Test]
        public void SmallRecall_StrikesButNeverMovesItsCaster()
        {
            var s = Middle("SPELL_RECALL", "AUG_PROJ_MULTI");
            s.Press();
            Vector3 at = s.Hero.Position; bool copies = false;
            s.Run(1.5f, _ => copies |= s.World.Recalls.Any(r => r.Generation > 0));
            Assert.IsTrue(copies);
            Assert.AreEqual(0f, (s.Hero.Position - at).magnitude, 0.05f);
            Assert.AreEqual(1, s.World.Recalls.Count, "the spark of the caster still waits");
        }

        [Test]
        public void Tornado_WithBoomerang_ComesBackOnce_AndEnds([Values("", "AUG_PROJ_SPLIT", "AUG_PROJ_MULTI", "AUG_PRISM_ECHO", "AUG_PROJ_BOUNCE")] string with)
        {
            var s = with == "" ? Middle("SPELL_TORNADO", "AUG_PROJ_BOOMERANG") : Middle("SPELL_TORNADO", "AUG_PROJ_BOOMERANG", with);
            s.Dummy(13.4f, 11f); s.Dummy(11.8f, 14f);
            s.Press();
            float before = -1f; int turns = 0, id = 0, peak = 0; bool toward = false;
            s.Run(30f, _ =>
            {
                peak = Mathf.Max(peak, s.World.Tornadoes.Count);
                var w = s.World.Tornadoes.FirstOrDefault(x => x.Generation == 0); if (w == null) return;
                if (id == 0) id = w.Id;
                float far = (w.Position - s.Hero.Position).magnitude;
                bool now = before >= 0f && far < before - 1e-4f; if (now && !toward) turns++;
                toward = now; before = far;
            });
            Assert.GreaterOrEqual(turns, 1, "it comes back");
            if (with != "AUG_PROJ_BOUNCE") Assert.AreEqual(1, turns, "once");
            Assert.LessOrEqual(peak, 40);
            Assert.IsTrue(Over(s.World), "the chain ends");
        }
    }
}
