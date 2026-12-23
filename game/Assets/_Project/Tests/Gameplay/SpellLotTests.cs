using System.Collections.Generic;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>First lot of SORTS_V3, with the real assets. Per spell: what it does, its defence, a repetition card and a touch card.</summary>
    public sealed partial class SpellLotTests
    {
        const float Dt = GameplayTestFactory.Dt;
        const float Full = 1000f;
        static AugmentationRegistry _registry;

        static SpellDefinition Spell(string id)
        {
            foreach (var s in KitCatalog.Spells()) if (s.id == id) return s;
            Assert.Fail("missing spell " + id);
            return null;
        }

        static AugmentationDefinition Card(string id)
        {
            _registry = _registry ?? AugmentationRegistry.Discover();
            Assert.IsTrue(_registry.TryGet(id, out var card), id);
            return card;
        }

        /// <summary>A world with real asset spells: the caster (1000 HP) stands at the origin of an open floor.</summary>
        sealed class Scene
        {
            public readonly RecordingGameplaySink Sink = new RecordingGameplaySink();
            public readonly GameplayWorld World;
            public readonly PlayerSimulation Hero;
            public PlayerCommand[] Next = new PlayerCommand[8];

            public Scene(string spell, params string[] cards)
            {
                World = GameplayTestFactory.World(null, Sink);
                Hero = Dummy(0f, 0f);
                if (spell != null) Hero.Kit.SetSpell(0, Spell(spell));
                foreach (var id in cards) Assert.IsTrue(Hero.Kit.Place(Card(id), Carrier.Spell1), id + " must fit on " + spell);
            }

            public PlayerSimulation Dummy(float x, float z, float health = Full)
            {
                var tuning = GameplayTestFactory.Tuning();
                tuning.maxHealth = health;
                return World.AddPlayer(tuning, new Vector3(x, 0f, z));
            }

            /// <summary>One press of the spell, aimed at (x, z).</summary>
            public void Press(float x = 0f, float z = 1f)
            {
                Next[0].Spell = true;
                Next[0].Aim = new Vector2(x, z).normalized;
            }

            public void Run(float seconds, System.Action<int> each = null)
            {
                int n = Mathf.RoundToInt(seconds / Dt);
                for (int t = 0; t < n; t++)
                {
                    each?.Invoke(t);
                    for (int i = 0; i < World.Players.Count; i++)
                    {
                        if (i == 0 && Next[0].Aim == Vector2.zero) Next[0].Aim = new Vector2(0f, 1f);
                        World.SetCommand(i, Next[i]);
                        Next[i] = default;
                    }
                    World.Step(Dt);
                }
            }

            public int Count(GameplayEventKind kind, int other = -2)
            {
                int n = 0;
                foreach (var e in Sink.Events) if (e.Kind == kind && (other == -2 || e.OtherId == other)) n++;
                return n;
            }

            /// <summary>Damage of the blows received by this player (without burns and other ticks).</summary>
            public float Blows(PlayerSimulation target)
            {
                float sum = 0f;
                foreach (var e in Sink.Events) if (e.Kind == GameplayEventKind.Hit && e.OtherId == target.Id) sum += e.Amount;
                return sum;
            }
        }

        /// <summary>A 25 x 25 floor; the scene moves to its middle.</summary>
        static GridTerrain Floor(System.Func<int, int, TerrainCellKind> kind = null, float blockHeight = 3f)
        {
            const int size = 25;
            var cells = new TerrainCellKind[size * size];
            var heights = new float[size * size];
            for (int z = 0; z < size; z++)
                for (int x = 0; x < size; x++)
                {
                    cells[z * size + x] = kind != null ? kind(x, z) : TerrainCellKind.Floor;
                    if (cells[z * size + x] == TerrainCellKind.Block) heights[z * size + x] = blockHeight;
                }
            return new GridTerrain(size, size, cells, new int[size * size], heights);
        }

        // ---- Pic fendu ----

        [Test]
        public void SplitSpike_BreaksOnTheFirst_ShardsHitWhoStandsBehind()
        {
            var s = new Scene("SPELL_SPLIT_SPIKE");
            var front = s.Dummy(0f, 3f);
            var behind = s.Dummy(0f, 5.5f);
            var diagonal = s.Dummy(0.9f, 5.8f);
            s.Press();
            s.Run(0.8f);
            Assert.AreEqual(10f, s.Blows(front), 0.01f, "the spike, never its own shards");
            Assert.AreEqual(8f, s.Blows(behind), 0.01f, "one shard only");
            Assert.AreEqual(8f, s.Blows(diagonal), 0.01f, "the fan opens at 20 degrees");
            Assert.AreEqual(3f, s.Sink.Events.Find(e => e.Kind == GameplayEventKind.SpellMoment).Amount);
        }

        [Test]
        public void SplitSpike_OnAChilledTarget_FiveShards()
        {
            var s = new Scene("SPELL_SPLIT_SPIKE");
            var front = s.Dummy(0f, 3f);
            s.World.ApplyStatus(new StatusRequest { SourceId = 0, TargetId = front.Id, StatusId = "frost", Tags = AugTag.FROST, Duration = 2f, SlowPerStack = 0.12f, MaxStacks = 3, LockDuration = 0.8f });
            s.Press();
            s.Run(0.5f);
            Assert.AreEqual(5f, s.Sink.Events.Find(e => e.Kind == GameplayEventKind.SpellMoment).Amount);
        }

        [Test]
        public void SplitSpike_Dodged_NothingHappens_AndAParrySendsItBack()
        {
            var s = new Scene("SPELL_SPLIT_SPIKE");
            var aside = s.Dummy(1.2f, 3f);
            s.Press();
            s.Run(0.8f);
            Assert.AreEqual(Full, aside.Health);
            Assert.AreEqual(0, s.Count(GameplayEventKind.SpellMoment), "a miss leaves nothing");

            s = new Scene("SPELL_SPLIT_SPIKE");
            var parrier = s.Dummy(0f, 3f);
            s.Press();
            s.Run(0.8f, t => { if (t == 8) s.Next[1].Parry = true; });
            Assert.AreEqual(Full, parrier.Health);
            Assert.AreEqual(10f, s.Blows(s.Hero), 0.01f);
        }

        [Test]
        public void SplitSpike_WithEcho_BreaksTwice()
        {
            var s = new Scene("SPELL_SPLIT_SPIKE", "AUG_PRISM_ECHO");
            s.Dummy(0f, 3f);
            s.Press();
            s.Run(1.2f);
            Assert.AreEqual(2, s.Count(GameplayEventKind.SpellMoment));
        }

        [Test]
        public void SplitSpike_WithHollowCharge_ExplodesOnTheTouched_OnceNotPerShard()
        {
            var s = new Scene("SPELL_SPLIT_SPIKE", "AUG_PROJ_EXPLODE");
            var front = s.Dummy(0f, 3f);
            s.Dummy(0f, 5.8f);
            s.Press();
            s.Run(0.8f);
            Assert.AreEqual(1, s.Count(GameplayEventKind.Explosion));
            Assert.Greater(s.Blows(front), 10f);
        }
    }
}
