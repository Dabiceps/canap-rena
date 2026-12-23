using System.Collections.Generic;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>Vague: a low wall of water rolling ahead. It is cut in lanes, each stopped by the block it meets.</summary>
    public sealed class WaveState
    {
        public const int Lanes = 5;

        public int Id, OwnerId;
        public Carrier Carrier;
        public AugTag Tags;
        /// <summary>Middle of the front.</summary>
        public Vector3 Position;
        public Vector3 Direction;
        public float HalfWidth, Speed, Remaining, Damage, Knockback;
        public readonly bool[] Open = { true, true, true, true, true };
        internal readonly List<int> Touched = new List<int>(4);

        public Vector3 Side => new Vector3(Direction.z, 0f, -Direction.x);
        public Vector3 LanePoint(int lane) => Position + Side * (((lane + 0.5f) / Lanes * 2f - 1f) * HalfWidth);
        internal int LaneAt(float side) => Mathf.Clamp(Mathf.FloorToInt((side / HalfWidth + 1f) * 0.5f * Lanes), 0, Lanes - 1);
        internal bool AnyOpen { get { for (int i = 0; i < Lanes; i++) if (Open[i]) return true; return false; } }
    }

    public sealed partial class GameplayWorld
    {
        readonly List<WaveState> _waves = new List<WaveState>(4);
        public IReadOnlyList<WaveState> Waves => _waves;

        internal void CastWave(PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim)
        {
            BeginSpell(carrier, out _);
            var stats = caster.Kit.Stats(carrier);
            var hit = SpellHit(caster, carrier, tags, stats, aim);
            _waves.Add(new WaveState
            {
                Id = hit.SubjectId, OwnerId = caster.Id, Carrier = carrier, Tags = tags, Position = caster.Position + aim * 0.5f, Direction = aim,
                HalfWidth = Mathf.Max(0.3f, stats.Get(StatIds.SpellRadius, tags)), Speed = stats.Get(StatIds.SpellSpeed, tags),
                Remaining = stats.Get(StatIds.SpellRange, tags), Damage = hit.Damage * _castFactor, Knockback = hit.Knockback,
            });
            EndSpell(caster, carrier, tags, aim, hit.Damage);
        }

        void StepWaves(float dt)
        {
            for (int i = 0; i < _waves.Count; i++)
            {
                var w = _waves[i];
                var owner = GetPlayer(w.OwnerId);
                float travel = Mathf.Min(w.Speed * dt, w.Remaining);
                if (owner == null || owner.IsRemoved || travel <= Epsilon) { _waves.RemoveAt(i--); continue; }
                w.Position += w.Direction * travel;
                w.Remaining -= travel;
                for (int n = 0; n < WaveState.Lanes; n++)
                    if (w.Open[n] && LaneBlocked(w.LanePoint(n))) w.Open[n] = false;
                if (!w.AnyOpen) { _waves.RemoveAt(i--); continue; }
                for (int n = 0; n < WaveState.Lanes; n++) if (w.Open[n]) BreakShadowsAlong(w.OwnerId, w.LanePoint(n), w.LanePoint(n), w.HalfWidth / WaveState.Lanes);
                for (int t = 0; t < _players.Count; t++)
                {
                    var target = _players[t];
                    if (target == owner || target.State != PlayerLifeState.Alive || w.Touched.Contains(target.Id)) continue;
                    Vector3 offset = PlayerSimulation.Planar(target.Position - w.Position);
                    float along = Vector3.Dot(offset, w.Direction), side = Vector3.Dot(offset, w.Side);
                    if (along > target.HitRadius || along < -travel - target.HitRadius || Mathf.Abs(side) > w.HalfWidth + target.HitRadius) continue;
                    if (!w.Open[w.LaneAt(side)]) continue; // sheltered behind the block that stopped this lane
                    if (target.IsParrying && !target.IsInvulnerable) // the water parts around a parry
                    {
                        w.Touched.Add(target.Id);
                        target.ParrySucceeded(owner, w.Tags, w.Id);
                        continue;
                    }
                    var hit = new HitInfo
                    {
                        AttackerId = owner.Id, SubjectId = w.Id, Carrier = w.Carrier, Tags = w.Tags, Generation = 0,
                        Damage = w.Damage, Knockback = w.Knockback, Direction = w.Direction,
                    };
                    if (!ApplyHit(owner, target, hit)) continue; // dashing through
                    w.Touched.Add(target.Id);
                    StrongMoment(owner, w.Carrier, w.Tags, w.Id, target.Id, target.Position, w.Direction, w.Damage);
                }
            }
        }

        /// <summary>Something low that runs on the ground stops here: a block, a hillside, or no ground.</summary>
        bool LaneBlocked(Vector3 at)
        {
            if (Terrain == null) return Ground != null && !Ground.HasGround(at);
            if (!Terrain.TryGetGroundHeight(at.x, at.z, out _)) return true;
            return SolidAt(Terrain, at.x, at.z, at.y, 0.1f, 0.9f);
        }
    }
}
