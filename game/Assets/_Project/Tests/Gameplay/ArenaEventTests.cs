using System.Collections.Generic;
using CanapRena.Core;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>The six arena events (GDD 6.3) with the real simulation and director: one value each, and the schedule.</summary>
    public sealed class ArenaEventTests
    {
        const float Dt = GameplayTestFactory.Dt;
        const float Tol = 0.05f;

        RecordingGameplaySink _sink;
        GameplayWorld _world;
        ArenaEventDirector _director;
        float _time;

        [SetUp]
        public void SetUp()
        {
            _sink = new RecordingGameplaySink();
            _world = GameplayTestFactory.World(sink: _sink);
            _world.Terrain = Floor(12, 18);
            _director = new ArenaEventDirector(_world, 99);
            _director.BeginRound(1);
            _time = 0f;
        }

        static GridTerrain Floor(int width, int depth)
        {
            var kinds = new TerrainCellKind[width * depth];
            for (int i = 0; i < kinds.Length; i++) kinds[i] = TerrainCellKind.Floor;
            return new GridTerrain(width, depth, kinds, new int[width * depth], new float[width * depth]);
        }

        PlayerSimulation Add(float x, float z) => _world.AddPlayer(GameplayTestFactory.Tuning(), new Vector3(x, 0f, z));

        void Run(float seconds, System.Func<int, int, PlayerCommand> command = null)
        {
            for (int t = 0; t < Mathf.RoundToInt(seconds / Dt); t++)
            {
                if (command != null)
                    for (int p = 0; p < _world.Players.Count; p++) _world.SetCommand(p, command(t, p));
                _world.Step(Dt);
                _time += Dt;
                _director.Step(Dt, _time);
            }
        }

        [Test]
        public void Schedule_HalfTheRounds_Between20And35s_Announced2sBefore()
        {
            int events = 0;
            for (int round = 1; round <= 400; round++)
            {
                _director.BeginRound(round);
                if (_director.Kind == ArenaEventKind.None) continue;
                events++;
                Assert.GreaterOrEqual(_director.StartTime, 20f);
                Assert.LessOrEqual(_director.StartTime, 35f);
            }
            Assert.AreEqual(200, events, 30);

            _director.Force(ArenaEventKind.Blackout, 22f);
            Run(19.9f);
            Assert.IsFalse(_director.Announced);
            Run(0.3f);
            Assert.IsTrue(_director.Announced);
            Assert.IsFalse(_director.Running);
            Run(2f);
            Assert.IsTrue(_director.Running);
            Run(6.1f);
            Assert.IsTrue(_director.Finished, "6 s of blackout");
            Assert.AreEqual(1, _sink.Count(GameplayEventKind.ArenaEventStarted));
        }

        [Test]
        public void Meteors_8Impacts_20Damage_WithinTheirSpan()
        {
            var a = Add(6f, 9f);
            _director.Force(ArenaEventKind.Meteors, 2f);
            Run(2.05f);
            var first = _director.Meteors[0];
            a.Teleport(first.Position);
            float before = a.Health;
            Run(1.6f);
            Assert.AreEqual(before - ArenaEventDirector.MeteorDamage, a.Health, Tol);
            Run(5f);
            Assert.AreEqual(8, _sink.Count(GameplayEventKind.Explosion));
            Assert.IsTrue(_director.Finished);
        }

        [Test]
        public void GoldenChicken_AStrikeCatchesIt()
        {
            var a = Add(1f, 1f);
            var caught = new List<int>();
            _director.ChickenCaught += caught.Add;
            _director.Force(ArenaEventKind.GoldenChicken, 2f);
            Run(2.05f);
            a.Teleport(_director.ChickenPosition + Vector3.back);
            Run(0.6f, (t, p) => new PlayerCommand { Aim = new Vector2(0f, 1f), Strike = t == 0 });
            Assert.AreEqual(new[] { a.Id }, caught.ToArray());
            Assert.IsFalse(_director.ChickenAlive);
        }

        [Test]
        public void Wind_PushesPlayers3MetresPerSecond()
        {
            var a = Add(6f, 9f);
            _director.Force(ArenaEventKind.Wind, 2f);
            Run(2.02f);
            Assert.AreEqual(3f, _world.Wind.magnitude, Tol);
            Vector3 from = a.Position;
            Run(1f);
            Assert.AreEqual(3f, Vector3.Distance(from, a.Position), 0.1f);
            Run(5f);
            Assert.AreEqual(0f, _world.Wind.magnitude, Tol);
        }

        [Test]
        public void RisingBlocks_ALineRises_ThenComesDown()
        {
            _director.Force(ArenaEventKind.RisingBlocks, 2f);
            Run(2.05f);
            Assert.AreEqual(12, _director.RisingCells.Count, "the whole short side");
            int cell = _director.RisingCells[0];
            var terrain = _world.Terrain;
            Assert.AreEqual(TemporaryKind.Pillar, terrain.TemporaryAt(cell % terrain.Width, cell / terrain.Width));
            Run(6.2f);
            Assert.AreEqual(TemporaryKind.None, terrain.TemporaryAt(cell % terrain.Width, cell / terrain.Width));
        }

        [Test]
        public void Surge_EverySpellImpactExplodes_For8Damage()
        {
            var a = Add(6f, 4f);
            var b = Add(6f, 9f);
            _director.Force(ArenaEventKind.Surge, 2f);
            Run(2.05f);
            float before = b.Health;
            Run(1.5f, (t, p) => p == 0 ? new PlayerCommand { Aim = new Vector2(0f, 1f), Spell = t == 0 } : default);
            Assert.AreEqual(1, _sink.Count(GameplayEventKind.Explosion));
            Assert.AreEqual(before - a.Stats.Get(StatIds.SpellDamage, CanapRena.Core.Augmentations.AugTag.PROJ) - 8f, b.Health, Tol);
            Run(8f);
            Assert.IsFalse(_world.SpellSurge);
        }
    }
}
