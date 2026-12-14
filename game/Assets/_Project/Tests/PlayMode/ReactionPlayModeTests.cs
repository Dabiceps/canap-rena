using System.Collections.Generic;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.PlayMode
{
    /// <summary>Resources/ReactionTable.asset is loaded and the real simulation fires Surcharge on burn then shock.</summary>
    public class ReactionPlayModeTests
    {
        sealed class Sink : IGameplayEventSink
        {
            public readonly List<GameplayEvent> Events = new List<GameplayEvent>();
            public void OnGameplayEvent(in GameplayEvent e) => Events.Add(e);
        }

        [Test]
        public void Surcharge_BurnThenShock_FiresOnce_StatusesConsumed()
        {
            var table = Resources.Load<ReactionTable>("ReactionTable");
            Assert.IsNotNull(table, "Resources/ReactionTable.asset must load");
            var sink = new Sink();
            var world = new GameplayWorld(null, sink, null, ResolutionOrder.CreateFallback()) { Reactions = table };
            var tuning = ScriptableObject.CreateInstance<PlayerTuning>();
            var a = world.AddPlayer(tuning, new Vector3(-6f, 0f, 0f));
            var victim = world.AddPlayer(tuning, Vector3.zero);
            var burn = new StatusRequest { SourceId = a.Id, TargetId = victim.Id, StatusId = "burn", Tags = AugTag.FIRE, Duration = 3f, DamagePerSecond = 3f, MaxStacks = 1 };
            var shock = new StatusRequest { SourceId = a.Id, TargetId = victim.Id, StatusId = "shock", Tags = AugTag.SHOCK, Duration = 3f, MaxStacks = 1 };
            world.ApplyStatus(in burn);
            world.ApplyStatus(in shock);
            world.Step(1f / 60f);

            int reactions = 0;
            foreach (var e in sink.Events) if (e.Kind == GameplayEventKind.ElementalReaction) reactions++;
            Assert.AreEqual(1, reactions);
            Assert.AreEqual(0, victim.Statuses.All.Count, "both statuses consumed");
        }
    }
}
