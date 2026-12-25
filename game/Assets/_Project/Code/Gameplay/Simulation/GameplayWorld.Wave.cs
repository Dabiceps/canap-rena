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
        /// <summary>BUILDS.md: the cast it belongs to, the cards that acted on its ancestors, its size relative to the first wave, 1 = a child.</summary>
        public int Launch, Generation;
        public ulong Lineage;
        public float Scale = 1f;
        internal bool Returned;
        public int Fused;
        internal float Age;
        internal float SowCarry, StartHalf, LeashYaw;
        internal bool LeashStarted;
        internal int SowCount;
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
            _spellLaunch = hit.SubjectId; // the first wave names the cast
            _waves.Add(new WaveState
            {
                Launch = hit.SubjectId, Id = hit.SubjectId, OwnerId = caster.Id, Carrier = carrier, Tags = tags, Position = caster.Position + aim * 0.5f, Direction = aim,
                HalfWidth = Mathf.Max(0.3f, stats.Get(StatIds.SpellRadius, tags)), Speed = stats.Get(StatIds.SpellSpeed, tags),
                Remaining = stats.Get(StatIds.SpellRange, tags), Damage = hit.Damage * _castFactor, Knockback = hit.Knockback,
            });
            EndSpell(caster, carrier, tags, aim, hit.Damage, hit.SubjectId);
        }

        /// <summary>A smaller wave, born where the strong moment happened (or at the feet of the caster, for a copy made at the cast): the same spell, with its calibre and its range scaled.</summary>
        internal void CopyWave(PlayerSimulation owner, in SpawnRequest request, AugTag tags, Vector3 dir)
        {
            var stats = owner.Kit.Stats(request.Carrier);
            float scale = request.Scale > 0f ? request.Scale : 1f;
            float range = request.Range > 0f ? request.Range : stats.Get(StatIds.SpellRange, tags);
            var wave = new WaveState
            {
                Id = NextObjectId(), OwnerId = owner.Id, Carrier = request.Carrier, Tags = tags & ~AugTag.PROJ, Position = request.Position + dir * 0.3f, Direction = dir,
                HalfWidth = Mathf.Max(0.3f, stats.Get(StatIds.SpellRadius, tags) * scale), Speed = stats.Get(StatIds.SpellSpeed, tags),
                Remaining = Mathf.Max(1.5f, range * Mathf.Max(scale, 0.5f)), Damage = request.Damage, Knockback = stats.Get(StatIds.SpellKnockback, tags) * stats.Get(StatIds.Knockback, tags) * Mathf.Max(0.5f, scale),
                Generation = request.Generation, Launch = request.LaunchId, Lineage = request.Lineage, Scale = scale,
            };
            if (_impactTargetId >= 0) wave.Touched.Add(_impactTargetId); // born from this body: it leaves it alone
            _waves.Add(wave);
            Emit(new GameplayEvent(GameplayEventKind.Cast, owner.Id, -1, wave.Id, tags, wave.Position, dir, Carriers.SpellSlot(request.Carrier)));
            QueueChildCast(owner, request.Carrier, wave.Tags | AugTag.PROJ, wave.Id, wave.Position, dir, wave.Damage, wave.Lineage, wave.Scale, wave.Launch);
        }

        /// <summary>Boomerang on a wave: at the end of its way it draws back toward the caster, a little smaller, and takes along whoever it meets (once).</summary>
        void WaveReturn(PlayerSimulation owner, WaveState w)
        {
            if (w.Generation > 0 || w.Launch == 0 || w.Remaining > 0.05f) return; // only at the end of its way
            if (owner.Kit.Stats(w.Carrier).Get(StatIds.BoomerangReturn, w.Tags | AugTag.PROJ) <= 0.5f) return;
            if (w.Scale * 0.9f < PlayerTuning.MinScale - 1e-4f || LiveInLaunch(w.Launch) >= owner.Tuning.maxObjectsPerLaunch) return;
            Vector3 home = PlayerSimulation.Planar(owner.Position - w.Position);
            Vector3 dir = home.sqrMagnitude > Epsilon ? home.normalized : -w.Direction;
            var request = new SpawnRequest
            {
                OwnerId = owner.Id, Carrier = w.Carrier, Kind = OffensiveKind.Projectile, Tags = w.Tags | AugTag.PROJ, Generation = 1, Position = w.Position, Direction = dir,
                Damage = w.Damage * 0.8f, Range = Mathf.Min(home.magnitude + 1f, 12f), Lineage = w.Lineage, Scale = w.Scale * 0.9f, ScaleToMother = 0.9f, LaunchId = w.Launch,
            };
            CopyWave(owner, in request, w.Tags | AugTag.PROJ, dir);
        }

        void StepWaves(float dt)
        {
            for (int i = 0; i < _waves.Count; i++)
            {
                var w = _waves[i];
                var owner = GetPlayer(w.OwnerId);
                float travel = Mathf.Min(w.Speed * dt, w.Remaining);
                if (owner == null || owner.IsRemoved || travel <= Epsilon)
                {
                    _waves.RemoveAt(i--);
                    if (owner != null && !owner.IsRemoved) WaveReturn(owner, w);
                    continue;
                }
                w.Age += dt;
                LeashSteer(owner, w.Carrier, w.Tags, ref w.LeashYaw, ref w.LeashStarted, ref w.Direction, dt);
                w.Position += w.Direction * travel;
                w.Remaining -= travel;
                SowAlong(owner, w.Carrier, w.Tags, ref w.SowCarry, ref w.SowCount, travel, w.Position, w.Direction, w.Launch, w.Lineage, w.Scale, w.Damage);
                float grow = GrowStep(owner, w.Carrier, w.Tags, travel);
                if (grow > 0f) { if (w.StartHalf <= 0f) w.StartHalf = w.HalfWidth; w.HalfWidth = Mathf.Min(w.StartHalf * 3f, w.HalfWidth + w.StartHalf * grow); }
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
                        Damage = w.Damage, Knockback = w.Knockback, Direction = w.Direction, LaunchId = w.Launch,
                    };
                    if (!ApplyHit(owner, target, hit)) continue; // dashing through
                    w.Touched.Add(target.Id);
                    StrongMoment(owner, w.Carrier, w.Tags, w.Id, target.Id, target.Position, w.Direction, w.Damage, generation: w.Generation, launch: w.Launch, lineage: w.Lineage, scale: w.Scale);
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
