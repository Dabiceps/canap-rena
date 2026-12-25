using System.Collections.Generic;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>
    /// What a spell that is not a shot leaves for the cards that repeat it (Écho): where and how each of its objects was made, by id.
    /// An echo asks the shape of the spell for a copy (<see cref="SpellShape.SpawnChild"/>), as any other card does, so no spell needs a line of its own.
    /// </summary>
    public sealed partial class GameplayWorld
    {
        struct Standing
        {
            public int Id, OwnerId, Launch, Generation;
            public Carrier Carrier;
            public AugTag Tags;
            public Vector3 Start, Direction;
            public float Damage, Scale;
            public ulong Lineage;
        }

        const int StandingMemory = 128, MaxStandingRecasts = 16;
        const float RainAimCone = 25f;
        readonly List<Standing> _standing = new List<Standing>(StandingMemory);

        struct StandingRecast { public bool Active, Drop; public float TimeLeft, Factor; public Standing Source; public ulong Lineage; }
        readonly StandingRecast[] _standingRecasts = new StandingRecast[MaxStandingRecasts];

        void RememberStanding(int id, PlayerSimulation owner, Carrier carrier, AugTag tags, Vector3 start, Vector3 direction, float damage, float scale, int launch, ulong lineage, int generation)
        {
            if (id < 0 || launch == 0) return;
            if (_standing.Count >= StandingMemory) _standing.RemoveRange(0, StandingMemory / 4);
            _standing.Add(new Standing { Id = id, OwnerId = owner.Id, Launch = launch, Generation = generation, Carrier = carrier, Tags = tags, Start = start, Direction = direction, Damage = damage, Scale = scale <= 0f ? 1f : scale, Lineage = lineage });
        }

        bool FindStanding(int id, out Standing found)
        {
            for (int i = _standing.Count - 1; i >= 0; i--) if (_standing[i].Id == id) { found = _standing[i]; return true; }
            found = default;
            return false;
        }

        /// <summary>Écho on a spell that is not a shot: it is made again after the delay, from where it was made (the caster, for the first one).</summary>
        bool RecastStanding(int playerId, int subjectId, float delay, float factor, ulong lineage)
        {
            if (delay <= 0f || factor <= 0f || !FindStanding(subjectId, out var source) || source.OwnerId != playerId) return false;
            var owner = GetPlayer(playerId);
            if (owner == null || owner.IsRemoved) return false;
            if (source.Scale < PlayerTuning.MinScale - 1e-4f || LiveInLaunch(source.Launch) >= owner.Tuning.maxObjectsPerLaunch) return true;
            for (int i = 0; i < MaxStandingRecasts; i++)
            {
                if (_standingRecasts[i].Active) continue;
                _standingRecasts[i] = new StandingRecast { Active = true, TimeLeft = delay, Factor = factor, Source = source, Lineage = lineage != 0UL ? lineage | source.Lineage : source.Lineage };
                return true;
            }
            return true;
        }

        void StepStandingRecasts(float dt)
        {
            for (int i = 0; i < MaxStandingRecasts; i++)
            {
                if (!_standingRecasts[i].Active) continue;
                _standingRecasts[i].TimeLeft -= dt;
                if (_standingRecasts[i].TimeLeft > Epsilon) continue;
                var r = _standingRecasts[i];
                _standingRecasts[i].Active = false;
                var owner = GetPlayer(r.Source.OwnerId);
                if (owner == null || owner.IsRemoved || owner.State != PlayerLifeState.Alive) continue;
                bool fromOwner = r.Source.Generation == 0;
                _dropping = r.Drop;
                Spawn(new SpawnRequest
                {
                    OwnerId = owner.Id, SourceAugmentationId = null, Kind = OffensiveKind.Projectile, Carrier = r.Source.Carrier, Tags = r.Source.Tags,
                    Generation = 1, Position = fromOwner ? owner.Position : r.Source.Start, Direction = r.Source.Direction, Damage = r.Source.Damage * r.Factor,
                    CopyFactor = r.Factor, Lineage = r.Lineage, Scale = r.Source.Scale, ScaleToMother = 1f, LaunchId = r.Source.Launch,
                });
                _dropping = false;
            }
        }

        /// <summary>
        /// Pluie on a spell that is not a shot: besides the cast itself, three small copies come down where the caster aims (on the first one that way, else at 80 % of the range, 3 m at least),
        /// one after the other, after the time the rain takes to rise. A drop does not rain again (its lineage holds the card).
        /// </summary>
        void RainStanding(PlayerSimulation owner, Carrier carrier, AugTag tags, Vector3 aim, float amount, int launch)
        {
            if (!BuildCard(owner, carrier, RainId, out ulong bit)) return;
            float reach = Mathf.Max(3f, owner.Kit.Stats(carrier).Get(StatIds.SpellRange, tags) * 0.8f);
            aim = Flat(aim, owner.Facing);
            float nearest = reach + 2f;
            for (int i = 0; i < _players.Count; i++) // somebody stands on the way he aims: the drops are for that one, not for the end of the street
            {
                var p = _players[i];
                if (p == owner || p.State != PlayerLifeState.Alive) continue;
                Vector3 to = PlayerSimulation.Planar(p.Position - owner.Position);
                float far = to.magnitude;
                if (far > 1f && far < nearest && Vector3.Angle(to, aim) <= RainAimCone) nearest = far;
            }
            if (nearest < reach + 2f) reach = nearest;
            Vector3 target = owner.Position + aim * reach;
            if (Terrain != null && !Terrain.TryGetGroundHeight(target.x, target.z, out _)) target = owner.Position + PlayerSimulation.Planar(aim).normalized * 3f;
            var source = new Standing { Id = -1, OwnerId = owner.Id, Launch = launch, Generation = 1, Carrier = carrier, Tags = tags, Start = target, Direction = aim, Damage = amount, Scale = 0.65f, Lineage = bit };
            Vector3 side = new Vector3(-aim.z, 0f, aim.x).normalized;
            for (int d = 0, slot = 0; d < 3 && slot < MaxStandingRecasts; slot++)
            {
                if (_standingRecasts[slot].Active) continue;
                source.Start = target + side * (d == 0 ? 0f : d == 1 ? 0.9f : -0.9f); // spread, as the drops of the ball
                _standingRecasts[slot] = new StandingRecast { Active = true, Drop = true, TimeLeft = 0.45f + 0.16f * d, Factor = 0.5f, Source = source, Lineage = bit };
                d++;
            }
        }

        void ClearStanding()
        {
            _standing.Clear();
            for (int i = 0; i < MaxStandingRecasts; i++) _standingRecasts[i].Active = false;
        }
    }
}
