using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>Review J2-3 point 2: what is queued or flying stops when the round ends, through the real RoundController.</summary>
    public sealed class Passe3RoundTests
    {
        sealed class TerrainProbe : IGroundProbe
        {
            readonly ITerrain _terrain;
            public TerrainProbe(ITerrain terrain) { _terrain = terrain; }
            public bool HasGround(Vector3 p) => _terrain.TryGetGroundHeight(p.x, p.z, out _);
        }

        [Test]
        public void Echo_QueueAndShotsAreClearedWhenTheRoundEnds()
        {
            const float dt = 0.02f;
            const int size = 14;
            var kinds = new TerrainCellKind[size * size];
            for (int i = 0; i < kinds.Length; i++) kinds[i] = TerrainCellKind.Floor;
            var terrain = new GridTerrain(size, size, kinds, new int[size * size]);
            var world = GameplayTestFactory.World(new TerrainProbe(terrain));
            var tuning = GameplayTestFactory.Tuning();
            var a = world.AddPlayer(tuning, Vector3.zero);
            var b = world.AddPlayer(tuning, Vector3.zero);
            world.Terrain = terrain;
            var roundTuning = ScriptableObject.CreateInstance<RoundTuning>();
            roundTuning.countdownDuration = 1f;
            roundTuning.roundEndPause = 5f;
            roundTuning.roundsToWin = 3;
            var round = new RoundController(world, roundTuning, null);
            round.StartMatch(new[] { new Vector3(2f, 0f, 3f), new Vector3(10f, 0f, 10f) }, new[] { a.Id, b.Id });

            var registry = AugmentationRegistry.Discover();
            Assert.IsTrue(registry.TryGet("AUG_PRISM_ECHO", out var echo));
            a.Loadout.Acquire(echo);

            for (int n = 0; round.Phase != RoundPhase.Active && n < 1000; n++) { world.Step(dt); round.Step(dt); }
            Assert.AreEqual(RoundPhase.Active, round.Phase);

            // Cast now; the echo is queued for 0.35 s later. The opponent dies one tick after: the round ends.
            world.SetCommand(a.Id, new PlayerCommand { Spell = true, Aim = new Vector2(1f, 0f) });
            world.Step(dt); round.Step(dt);
            Assert.AreEqual(1, world.Projectiles.Count, "the spell flies");
            world.ApplyHit(null, b, GameplayTestFactory.Hit(-1, 9999f, 0f, Vector3.forward));
            world.Step(dt); round.Step(dt);
            Assert.AreEqual(RoundPhase.RoundEnd, round.Phase);
            Assert.AreEqual(0, world.Projectiles.Count, "the shot in flight is gone at RoundEnd");

            for (int n = 0; n < 40; n++)
            {
                world.Step(dt); round.Step(dt); // 0.8 s: well past the 0.35 s echo delay
                Assert.AreEqual(0, world.Projectiles.Count, "no echo during the round-end pause (tick " + n + ")");
            }
        }
    }
}
