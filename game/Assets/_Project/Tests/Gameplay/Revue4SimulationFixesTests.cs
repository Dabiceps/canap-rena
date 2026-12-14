using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;
using static CanapRena.Tests.Gameplay.GameplayTestFactory;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>Revue 4 points 5, 6 and 8: explicit follow kind, zone damage per step, hazards frozen outside the fight.</summary>
    public sealed class Revue4SimulationFixesTests
    {
        sealed class RecordingEffectWorld : IEffectWorld
        {
            public readonly System.Collections.Generic.List<SpawnRequest> Spawns = new System.Collections.Generic.List<SpawnRequest>();
            public void Spawn(in SpawnRequest request) => Spawns.Add(request);
        }

        static AugmentationDefinition Aug(string id)
        {
            Assert.IsTrue(AugmentationRegistry.Discover().TryGet(id, out var definition), "missing asset " + id);
            return definition;
        }

        static SpawnRequest Zone(int owner, float dps, float duration, float radius = 1f) => new SpawnRequest
        {
            OwnerId = owner, Kind = OffensiveKind.Zone, Tags = AugTag.TRAIL, Follow = FollowKind.None, Generation = 1,
            Position = Vector3.zero, Duration = duration, Damage = dps, Radius = radius,
        };

        [Test]
        public void SpawnObjectEffect_SetsFollowKind_FromTheTrigger()
        {
            var fake = new RecordingEffectWorld();
            var dash = new AugmentationLoadout(0, new StatSheet(), fake);
            dash.Acquire(Aug("AUG_DASH_TRAIL"));
            dash.Dispatch(TriggerKind.OnDash, new TriggerArgs { SubjectTags = AugTag.DASH, SubjectId = 0 });
            Assert.AreEqual(FollowKind.Owner, fake.Spawns[0].Follow);

            var proj = new AugmentationLoadout(0, new StatSheet(), fake);
            proj.Acquire(Aug("AUG_PROJ_TRAIL"));
            proj.Dispatch(TriggerKind.OnCast, new TriggerArgs { SubjectTags = AugTag.PROJ, SubjectId = 42 });
            Assert.AreEqual(FollowKind.Projectile, fake.Spawns[1].Follow);
        }

        [Test]
        public void DashTrail_FollowsTheOwner_ThroughFollowKind_NotTagsOrIds()
        {
            var world = World();
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            world.AddPlayer(Tuning(), new Vector3(0f, 0f, 30f));
            // Same request as a dash trail but with the DASH tag absent and a subject id that is not the owner's: only Follow decides.
            var request = Zone(a.Id, 5f, 2f);
            request.Tags = AugTag.TRAIL;
            request.Follow = FollowKind.Owner;
            request.FollowSubjectId = 999;
            world.Spawn(in request);
            Run(world, 100, (t, id) => id == a.Id ? new PlayerCommand { Move = new Vector2(1f, 0f), Dash = t == 0 } : default);
            int active = 0;
            for (int i = 0; i < world.Zones.Count; i++) if (world.Zones[i].Active) active++;
            Assert.GreaterOrEqual(active, 6, "segments laid along the dash path");

            // A zone with Follow None and a DASH tag lies where it is: no trail.
            var still = World();
            var s = still.AddPlayer(Tuning(), Vector3.zero);
            var lone = Zone(s.Id, 5f, 2f);
            lone.Tags = AugTag.TRAIL | AugTag.DASH;
            lone.FollowSubjectId = s.Id;
            still.Spawn(in lone);
            int count = 0;
            for (int i = 0; i < still.Zones.Count; i++) if (still.Zones[i].Active) count++;
            Assert.AreEqual(1, count);
        }

        [Test]
        public void Zone_Damage_IsProportionalToTheTimeSpentInside()
        {
            var world = World();
            var a = world.AddPlayer(Tuning(), new Vector3(20f, 0f, 0f));
            var b = world.AddPlayer(Tuning(), new Vector3(0f, 0f, 0f));
            var request = Zone(a.Id, 10f, 5f);
            world.Spawn(in request);

            Run(world, 100);
            Assert.AreEqual(100f - 10f, b.Health, 0.05f, "1 s inside at 10/s");
            // Leaves at once: no more damage, and a step late would not cost a full tick.
            b.Teleport(new Vector3(0f, 0f, 10f));
            Run(world, 50);
            Assert.AreEqual(100f - 10f, b.Health, 0.05f);

            // Late entry: 0.1 s inside costs 1, not a full 0.25 s tick (2.5).
            b.Teleport(Vector3.zero);
            Run(world, 10);
            b.Teleport(new Vector3(0f, 0f, 10f));
            Assert.AreEqual(100f - 11f, b.Health, 0.05f);
        }

        [Test]
        public void Zone_ThatStaysInside_ForItsWholeLife_DealsDpsTimesDuration()
        {
            var world = World();
            var a = world.AddPlayer(Tuning(), new Vector3(20f, 0f, 0f));
            var b = world.AddPlayer(Tuning(), Vector3.zero);
            var sink = new RecordingGameplaySink();
            world.Events = sink;
            var request = Zone(a.Id, 8f, 2f);
            world.Spawn(in request);
            Run(world, 300);
            Assert.AreEqual(100f - 16f, b.Health, 0.05f);
            float reported = 0f;
            foreach (var e in sink.Events) if (e.Kind == GameplayEventKind.Hit) reported += e.Amount;
            Assert.AreEqual(16f, reported, 1.5f, "grouped Hit events, about one per 0.25 s");
            Assert.Less(sink.Count(GameplayEventKind.Hit), 12);
        }

        [Test]
        public void Burn_AndZones_AreFrozen_WhenHazardsAreDisabled()
        {
            var world = World();
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            var b = world.AddPlayer(Tuning(), Vector3.right);
            a.Loadout.Acquire(Aug("AUG_ELEM_FIRE"));
            world.ApplyHit(a, b, Hit(a.Id, 10f, 0f, Vector3.right));
            var request = Zone(a.Id, 10f, 5f);
            request.Position = Vector3.right;
            world.Spawn(in request);

            world.HazardsEnabled = false;
            Run(world, 100);
            Assert.AreEqual(90f, b.Health, 1e-3f, "no burn, no zone damage");
            Assert.AreEqual(1, b.Statuses.All.Count, "the burn waits");

            world.HazardsEnabled = true;
            Run(world, 100);
            Assert.Less(b.Health, 90f - 3f, "burn and zone resume (and the zone kept its whole life)");
        }
    }
}
