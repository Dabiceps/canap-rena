using System.Collections.Generic;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>The band of frost of Pic fendu (PLAN_RETOURS_V6 §2).</summary>
    public sealed partial class SpellLotTests
    {
        static List<FrostBand> Bands(GameplayWorld world)
        {
            var list = new List<FrostBand>();
            foreach (var b in world.FrostBands) if (b.Active) list.Add(b);
            list.Sort((a, b) => a.Id.CompareTo(b.Id));
            return list;
        }

        /// <summary>Speed of a player who walks north along the band, once at full speed.</summary>
        static float Walk(Scene s, PlayerSimulation p, float x = 0f)
        {
            p.Teleport(new Vector3(x, 0f, 2f));
            s.Run(0.3f, t => s.Next[p.Id].Move = new Vector2(0f, 1f));
            return p.MoveVelocity.magnitude;
        }

        [Test]
        public void Frost_TheGroundCrossedSlowsTheOthers_ThenMelts()
        {
            var s = new Scene("SPELL_SPLIT_SPIKE");
            var walker = s.Dummy(9f, 0f);
            float full = Walk(s, walker, 9f);
            s.Press();
            s.Run(0.5f); // 7 m at 18 m/s
            var bands = Bands(s.World);
            Assert.Greater(bands.Count, 3);
            for (int i = 0; i < bands.Count; i++)
            {
                Assert.AreEqual(i, bands[i].Index);
                Assert.AreEqual(bands[0].ShotId, bands[i].ShotId);
                Assert.AreEqual(0.8f, bands[i].Width, 1e-4f);
                Assert.AreEqual(2.5f, bands[i].Duration, 1e-4f);
                Assert.That(bands[i].Age, Is.InRange(0.05f, 0.55f));
                if (i > 0) Assert.AreEqual(0f, Vector3.Distance(bands[i - 1].To, bands[i].From), 1e-4f, "no gap");
            }
            Assert.AreEqual(0f, bands[0].From.z, 1e-3f);
            Assert.AreEqual(7f, bands[bands.Count - 1].To.z, 0.05f);

            Assert.AreEqual(full * 0.7f, Walk(s, walker), 0.01f, "-30 % on it");
            Assert.AreEqual(0, walker.Statuses.All.Count, "no mark of frost");
            Assert.AreEqual(Full, walker.Health);
            Assert.AreEqual(full, Walk(s, walker, 1.2f), 0.01f, "beside it");
            Assert.AreEqual(full, Walk(s, s.Hero), 0.01f, "never its caster");
            s.Run(1.6f);
            Assert.AreEqual(0, Bands(s.World).Count, "2.5 s");
            Assert.AreEqual(full, Walk(s, walker), 0.01f);
        }

        [Test]
        public void Frost_TwoBands_DoNotAddUp()
        {
            var s = new Scene("SPELL_SPLIT_SPIKE");
            var other = s.Dummy(-6f, 0f);
            other.Kit.SetSpell(0, Spell("SPELL_SPLIT_SPIKE"));
            var walker = s.Dummy(9f, 0f);
            float full = Walk(s, walker, 9f);
            s.Hero.Teleport(new Vector3(0f, 0f, 0f));
            s.Press();
            s.Run(0.5f);
            s.Hero.Teleport(new Vector3(-9f, 0f, 0f));
            other.Teleport(Vector3.zero);
            s.Next[other.Id].Spell = true;
            s.Next[other.Id].Aim = new Vector2(0f, 1f);
            s.Run(0.5f);
            other.Teleport(new Vector3(-6f, 0f, 0f));
            Assert.AreEqual(full * 0.7f, Walk(s, walker), 0.01f);
        }

        [Test]
        public void Frost_TheShardsLeaveTheirsToo_OnTheGroundOnly()
        {
            var s = new Scene("SPELL_SPLIT_SPIKE");
            s.Dummy(0f, 3f);
            s.Press();
            s.Run(0.6f);
            var shots = new HashSet<int>();
            foreach (var b in Bands(s.World)) shots.Add(b.ShotId);
            Assert.AreEqual(1 + 3, shots.Count, "the spike and its three shards");
            s.World.ClearProjectiles();
            Assert.AreEqual(0, Bands(s.World).Count, "gone with the round");

            s = new Scene("SPELL_SPLIT_SPIKE");
            s.World.Terrain = Floor((x, z) => z >= 14 ? TerrainCellKind.Void : TerrainCellKind.Floor);
            s.Hero.Teleport(new Vector3(12.5f, 0f, 10f));
            s.Press();
            s.Run(0.5f);
            foreach (var b in Bands(s.World)) Assert.Less(b.To.z, 14f, "the void keeps nothing");
            Assert.Greater(Bands(s.World).Count, 3);
        }
    }
}
