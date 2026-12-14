using System;
using System.Collections.Generic;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using UnityEngine;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>Records each call (copies of the context values, the context object is reused by the loadout).</summary>
    [Serializable]
    public sealed class GameplayRecordingTestEffect : IAugmentationEffect
    {
        [NonSerialized] public readonly List<(int ownerId, TriggerKind trigger, TriggerArgs args)> Calls =
            new List<(int, TriggerKind, TriggerArgs)>();

        public void Execute(EffectContext context)
        {
            if (context == null) return;
            Calls.Add((context.OwnerId, context.Trigger, context.Args));
        }
    }

    /// <summary>Effect world that records terrain placements (Passe 4). Spawn calls are ignored.</summary>
    public sealed class RecordingTerrainWorld : IEffectWorld, ITerrainWorld
    {
        public struct Placement
        {
            public int OwnerId;
            public Vector3 Position;
            public Vector3 Direction;
            public TemporaryKind Kind;
            public float Seconds;
            public int MaxPerOwner;
            public float LineLength;
        }

        public readonly List<Placement> Placements = new List<Placement>();
        public bool Result = true;

        public void Spawn(in SpawnRequest request) { }

        public bool PlaceTerrain(int ownerId, Vector3 position, Vector3 direction, TemporaryKind kind, float seconds, int maxPerOwner, float lineLength)
        {
            Placements.Add(new Placement
            {
                OwnerId = ownerId, Position = position, Direction = direction, Kind = kind,
                Seconds = seconds, MaxPerOwner = maxPerOwner, LineLength = lineLength,
            });
            return Result;
        }
    }

    /// <summary>Effect world for chain effects (Passe 5): programmable Roll, ChainHit and statuses recorded.</summary>
    public sealed class RecordingChainWorld : IEffectWorld, IStatusWorld, IChainWorld
    {
        public struct Chain
        {
            public int OwnerId, FromTargetId, MaxTargets, Generation;
            public float Radius, Damage;
            public AugTag Tags;
            public StatusRequest Status;
        }

        public bool RollResult;
        public readonly List<float> Rolls = new List<float>();
        public readonly List<Chain> Chains = new List<Chain>();
        public readonly List<StatusRequest> Statuses = new List<StatusRequest>();

        public void Spawn(in SpawnRequest request) { }
        public void ApplyStatus(in StatusRequest request) => Statuses.Add(request);
        public bool Roll(float probability) { Rolls.Add(probability); return RollResult; }

        public int ChainHit(int ownerId, int fromTargetId, int maxTargets, float radius, float damage, AugTag tags, int generation, in StatusRequest status)
        {
            Chains.Add(new Chain { OwnerId = ownerId, FromTargetId = fromTargetId, MaxTargets = maxTargets, Radius = radius, Damage = damage, Tags = tags, Generation = generation, Status = status });
            return maxTargets;
        }
    }

    public sealed class RecordingGameplaySink : IGameplayEventSink
    {
        public readonly List<GameplayEvent> Events = new List<GameplayEvent>();
        public void OnGameplayEvent(in GameplayEvent e) => Events.Add(e);

        public int Count(GameplayEventKind kind)
        {
            int n = 0;
            foreach (var e in Events) if (e.Kind == kind) n++;
            return n;
        }
    }

    public static class GameplayTestFactory
    {
        public const float Dt = 0.01f;

        public static PlayerTuning Tuning() => ScriptableObject.CreateInstance<PlayerTuning>();

        public static GameplayWorld World(IGroundProbe ground = null, IGameplayEventSink sink = null)
            => new GameplayWorld(ground, sink, null, ResolutionOrder.CreateFallback());

        /// <summary>Steps the world <paramref name="ticks"/> times; <paramref name="command"/> gives (tick index, player id) -> command.</summary>
        public static void Run(GameplayWorld world, int ticks, Func<int, int, PlayerCommand> command = null)
        {
            for (int t = 0; t < ticks; t++)
            {
                if (command != null)
                    for (int p = 0; p < world.Players.Count; p++) world.SetCommand(p, command(t, p));
                world.Step(Dt);
            }
        }

        public static PlayerCommand Move(float x, float y) => new PlayerCommand { Move = new Vector2(x, y) };

        /// <summary>Gives the player an augmentation whose single binding records every call of <paramref name="trigger"/>.</summary>
        public static GameplayRecordingTestEffect Listen(PlayerSimulation player, TriggerKind trigger)
        {
            var effect = new GameplayRecordingTestEffect();
            var def = ScriptableObject.CreateInstance<AugmentationDefinition>();
            def.id = "AUG_TEST_" + trigger;
            def.effects.Add(new EffectBinding { trigger = trigger, subjectFilter = AugTag.None, effect = effect });
            player.Loadout.Acquire(def);
            return effect;
        }

        public static HitInfo Hit(int attackerId, float damage, float knockback, Vector3 direction)
            => new HitInfo { AttackerId = attackerId, Damage = damage, Knockback = knockback, Direction = direction, Tags = AugTag.MELEE };
    }
}
