using System.Collections.Generic;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>Tornade: a slow whirl. It draws bodies and shots a little, its core throws whoever it takes out to the side. With Ricochet it comes back from walls and blocks.</summary>
    public sealed class TornadoState
    {
        public int Id, OwnerId;
        public Carrier Carrier;
        public AugTag Tags;
        public Vector3 Position, Direction;
        public float CoreRadius, PullRadius, PullSpeed, Speed, Remaining, Damage, Knockback;
        public int BouncesLeft;
        /// <summary>BUILDS.md: the cast it belongs to, the cards that acted on its ancestors, its size relative to the first whirl.</summary>
        public int Launch;
        public ulong Lineage;
        public float Scale = 1f;
        /// <summary>Tête chercheuse: degrees per second toward the nearest body inside SeekCone (0 = straight). Boomerang: it comes back to its caster at the end of its way, once.</summary>
        public float SeekTurnRate, SeekCone;
        public bool BoomerangReturn, Returning;
        public float ReturnFactor = 1f;
        /// <summary>Satellites: turns around its caster at OrbitAngle degrees (6 s at most) until the caster casts again.</summary>
        public bool Orbiting; public float OrbitAngle, OrbitTime;
        internal float StartCore, StartPull, LeashYaw;
        internal bool LeashStarted;
        internal float Age;
        public int Fused;
        internal float Range, Falloff, SowCarry;
        internal int SowCount;
        internal readonly List<int> Touched = new List<int>(4);
    }

    public sealed partial class GameplayWorld
    {
        readonly List<TornadoState> _tornadoes = new List<TornadoState>(4);
        public IReadOnlyList<TornadoState> Tornadoes => _tornadoes;

        /// <summary>After a rebound it goes on for at least this share of its range: a bounce at the very end of its way would not be seen.</summary>
        const float TornadoReboundRange = 0.5f;
        const float TornadoBend = 120f; // degrees per second a shot turns at the core, less with the distance

        internal void CastTornado(PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim, float pullSpeed, float pullRadius)
        {
            BeginSpell(carrier, out _);
            if (ReleaseWhirls(caster, carrier, aim)) { _carrier = _spellPrev; return; } // Satellites: casting again sends them all
            var stats = caster.Kit.Stats(carrier);
            var hit = SpellHit(caster, carrier, tags, stats, aim);
            float core = Mathf.Max(0.2f, stats.Get(StatIds.SpellRadius, tags));
            float scale = core / Mathf.Max(0.01f, stats.GetBase(StatIds.SpellRadius)); // a bigger calibre widens the draught too
            const AugTag shot = AugTag.PROJ; // the cards of the rebound speak of shots: here the whirl is one
            _tornadoes.Add(new TornadoState
            {
                Id = hit.SubjectId, OwnerId = caster.Id, Carrier = carrier, Tags = tags, Position = caster.Position + aim * 0.6f, Direction = aim,
                CoreRadius = core, PullRadius = pullRadius * scale, PullSpeed = pullSpeed, Speed = stats.Get(StatIds.SpellSpeed, tags),
                Remaining = stats.Get(StatIds.SpellRange, tags), Damage = hit.Damage * _castFactor, Knockback = hit.Knockback,
                Launch = hit.SubjectId, SeekTurnRate = Mathf.Max(0f, stats.Get(StatIds.SeekTurnRate, tags | shot)), SeekCone = Mathf.Clamp(stats.Get(StatIds.SeekCone, tags | shot), 0f, 180f),
                BoomerangReturn = TornadoBoomerang && stats.Get(StatIds.BoomerangReturn, tags | shot) > 0.5f, ReturnFactor = ReturnFactorOf(stats, tags | shot),
                Range = stats.Get(StatIds.SpellRange, tags), BouncesLeft = Mathf.Max(0, Mathf.RoundToInt(stats.Get(StatIds.Bounces, tags | shot))), Falloff = Mathf.Clamp01(stats.Get(StatIds.BounceDamageFalloff, tags | shot)),
            });
            if (BuildCard(caster, carrier, SatellitesId, out _)) { var first = _tornadoes[_tornadoes.Count - 1]; first.Orbiting = true; first.OrbitAngle = Mathf.Atan2(aim.x, aim.z) * Mathf.Rad2Deg; }
            _spellLaunch = hit.SubjectId; // the whirl names the cast
            EndSpell(caster, carrier, tags, aim, hit.Damage, hit.SubjectId);
        }

        /// <summary>Boomerang on a whirl is written but off: with Division, Fourche and Écho the chain of returns lasts more than 25 s in the 200 mixes (BuildsMixTests). To finish before it is turned on.</summary>
        const bool TornadoBoomerang = false;

        const float OrbitSpeed = 260f; // radius and time: the ones of the shots

        /// <summary>Satellites: the whirl turns around its caster, tangent to the circle, and acts there as anywhere (it draws, it spits out).</summary>
        void OrbitTornado(TornadoState w, PlayerSimulation owner, float dt)
        {
            w.OrbitTime += dt;
            w.OrbitAngle = Mathf.Repeat(w.OrbitAngle + OrbitSpeed * dt, 360f);
            Vector3 radial = Quaternion.AngleAxis(w.OrbitAngle, Vector3.up) * Vector3.forward;
            w.Position = owner.Position + radial * (OrbitRadius + w.CoreRadius);
            w.Direction = Vector3.Cross(Vector3.up, radial).normalized;
            if (w.OrbitTime >= OrbitSeconds) w.Orbiting = false;
        }

        bool ReleaseWhirls(PlayerSimulation caster, Carrier carrier, Vector3 aim)
        {
            bool any = false;
            for (int i = 0; i < _tornadoes.Count; i++)
            {
                var w = _tornadoes[i];
                if (!w.Orbiting || w.OwnerId != caster.Id || w.Carrier != carrier) continue;
                w.Orbiting = false; w.Direction = aim; w.Touched.Clear(); any = true;
            }
            return any;
        }

        const float TornadoNose = 0.3f;

        static float ReturnFactorOf(StatSheet stats, AugTag tags)
        {
            float factor = stats.Get(StatIds.BoomerangReturnDamage, tags);
            return factor > 0f ? factor : DefaultReturnDamageFactor;
        }

        /// <summary>Tête chercheuse on a whirl: it bends toward the nearest body inside its cone, as a shot would.</summary>
        void SteerTornado(TornadoState w, PlayerSimulation owner, float dt)
        {
            PlayerSimulation best = null;
            float bestSqr = float.MaxValue;
            for (int t = 0; t < _players.Count; t++)
            {
                var p = _players[t];
                if (p == owner || p.State != PlayerLifeState.Alive || w.Touched.Contains(p.Id)) continue;
                Vector3 offset = PlayerSimulation.Planar(p.Position - w.Position);
                float sqr = offset.sqrMagnitude;
                if (sqr < Epsilon || sqr >= bestSqr || Vector3.Angle(w.Direction, offset) > w.SeekCone) continue;
                best = p; bestSqr = sqr;
            }
            if (best == null) return;
            Vector3 to = PlayerSimulation.Planar(best.Position - w.Position).normalized;
            w.Direction = Vector3.RotateTowards(w.Direction, to, w.SeekTurnRate * Mathf.Deg2Rad * dt, 0f).normalized;
        }

        /// <summary>Off a wall or a block, not off the void: turned back, everybody can be taken again, a little weaker. The gust at the wall shows it.</summary>
        bool ReboundTornado(TornadoState w, PlayerSimulation owner, Vector3 next)
        {
            Vector3 d = w.Direction, nose = next + d * TornadoNose;
            if (w.BouncesLeft <= 0 || Terrain == null || !Solid(nose)) return false;
            bool sideX = Solid(new Vector3(nose.x, nose.y, w.Position.z)), sideZ = Solid(new Vector3(w.Position.x, nose.y, nose.z));
            if (!sideX && !sideZ) sideX = sideZ = true; // the corner of a block: straight back
            Vector3 turned = new Vector3(sideX ? -d.x : d.x, 0f, sideZ ? -d.z : d.z).normalized;
            if (Vector3.Dot(turned, d) > 0.999f) turned = -d;
            w.BouncesLeft--;
            w.Direction = turned;
            w.Damage *= 1f - w.Falloff;
            w.Remaining = Mathf.Max(w.Remaining, w.Range * TornadoReboundRange);
            w.Touched.Clear();
            Emit(new GameplayEvent(GameplayEventKind.SpellMoment, w.OwnerId, -1, w.Id, w.Tags, w.Position, turned, w.Damage));
            Trigger(owner, TriggerKind.OnBounce, w.Carrier, new TriggerArgs
            {
                SubjectTags = w.Tags | AugTag.PROJ, SubjectId = w.Id, TargetId = -1, Generation = 0, Position = w.Position, Direction = turned, Amount = w.Damage,
                Lineage = w.Lineage, Scale = w.Scale, LaunchId = w.Launch,
            });
            return true;
        }

        bool Solid(Vector3 at) => SolidAt(Terrain, at.x, at.z, at.y, 0.1f, 0.9f);

        /// <summary>Fusion: two whirls of the same caster that touch make one, bigger. The older swallows the other (3 fusions at most).</summary>
        void FuseWhirls()
        {
            for (int i = 0; i < _tornadoes.Count; i++)
            {
                var a = _tornadoes[i];
                var owner = GetPlayer(a.OwnerId);
                if (owner == null || a.Fused >= 3 || a.Age < 0.35f || owner.Kit.Stats(a.Carrier).Get(StatIds.Fusion, a.Tags | AugTag.PROJ) <= 0.5f) continue;
                for (int j = i + 1; j < _tornadoes.Count; j++)
                {
                    var b = _tornadoes[j];
                    if (b.OwnerId != a.OwnerId || b.Carrier != a.Carrier || b.Age < 0.35f) continue;
                    float reach = a.CoreRadius + b.CoreRadius;
                    if (PlayerSimulation.Planar(a.Position - b.Position).sqrMagnitude > reach * reach) continue;
                    a.CoreRadius *= 1.41f; a.PullRadius *= 1.41f; a.Scale *= 1.25f; a.Damage += b.Damage * 0.5f; a.Fused++;
                    a.Remaining = Mathf.Max(a.Remaining, b.Remaining);
                    _tornadoes.RemoveAt(j);
                    break;
                }
            }
        }

        void StepTornadoes(float dt)
        {
            for (int i = 0; i < _tornadoes.Count; i++)
            {
                var w = _tornadoes[i];
                var owner = GetPlayer(w.OwnerId);
                if (owner == null || owner.IsRemoved) { _tornadoes.RemoveAt(i--); continue; }
                w.Age += dt;
                if (w.Orbiting) OrbitTornado(w, owner, dt);
                else
                {
                    if (w.Returning)
                    {
                        Vector3 home = PlayerSimulation.Planar(owner.Position - w.Position);
                        if (home.magnitude < 1.2f) { _tornadoes.RemoveAt(i--); continue; }
                        w.Direction = home.normalized;
                    }
                    else if (w.SeekTurnRate > 0f) SteerTornado(w, owner, dt);
                    LeashSteer(owner, w.Carrier, w.Tags, ref w.LeashYaw, ref w.LeashStarted, ref w.Direction, dt);
                    float travel = Mathf.Min(w.Speed * dt, w.Remaining);
                    if (travel <= Epsilon)
                    {
                        if (w.BoomerangReturn && !w.Returning) { w.Returning = true; w.Damage *= w.ReturnFactor; w.Remaining = Mathf.Min(w.Range * 2f, PlayerSimulation.Planar(owner.Position - w.Position).magnitude + 2f); w.Touched.Clear(); } // Boomerang: back to the caster, once
                        else _tornadoes.RemoveAt(i--);
                        continue;
                    }
                    Vector3 next = w.Position + w.Direction * travel;
                    if (LaneBlocked(next + w.Direction * TornadoNose))
                    {
                        if (!ReboundTornado(w, owner, next)) _tornadoes.RemoveAt(i--);
                        continue;
                    }
                    w.Position = next;
                    w.Remaining -= travel;
                    SowAlong(owner, w.Carrier, w.Tags, ref w.SowCarry, ref w.SowCount, travel, w.Position, w.Direction, w.Launch, w.Lineage, w.Scale, w.Damage);
                    float grow = GrowStep(owner, w.Carrier, w.Tags, travel);
                    if (grow > 0f)
                    {
                        if (w.StartCore <= 0f) { w.StartCore = w.CoreRadius; w.StartPull = w.PullRadius; }
                        w.CoreRadius = Mathf.Min(w.StartCore * 3f, w.CoreRadius + w.StartCore * grow);
                        w.PullRadius = Mathf.Min(w.StartPull * 3f, w.PullRadius + w.StartPull * grow);
                    }
                }
                BreakShadowsAlong(w.OwnerId, w.Position, w.Position, w.CoreRadius);
                for (int t = 0; t < _players.Count; t++)
                {
                    var target = _players[t];
                    if (target == owner || target.State != PlayerLifeState.Alive || w.Touched.Contains(target.Id)) continue; // spat out: it is left alone
                    Vector3 offset = PlayerSimulation.Planar(target.Position - w.Position);
                    float distance = offset.magnitude;
                    if (distance > w.PullRadius + target.HitRadius) continue;
                    if (distance > w.CoreRadius + target.HitRadius)
                    {
                        if (!target.IsInvulnerable) target.Pull(-offset / distance * (w.PullSpeed * dt));
                        continue;
                    }
                    Vector3 side = new Vector3(w.Direction.z, 0f, -w.Direction.x);
                    Vector3 outward = Vector3.Dot(offset, side) >= 0f ? side : -side;
                    if (target.IsParrying && !target.IsInvulnerable)
                    {
                        w.Touched.Add(target.Id);
                        target.ParrySucceeded(owner, w.Tags, w.Id);
                        continue;
                    }
                    var hit = new HitInfo
                    {
                        AttackerId = owner.Id, SubjectId = w.Id, Carrier = w.Carrier, Tags = w.Tags, Generation = 0,
                        Damage = w.Damage, Knockback = w.Knockback, Direction = outward, LaunchId = w.Launch,
                    };
                    if (!ApplyHit(owner, target, hit)) continue;
                    w.Touched.Add(target.Id);
                    StrongMoment(owner, w.Carrier, w.Tags, w.Id, target.Id, target.Position, outward, w.Damage, launch: w.Launch, lineage: w.Lineage, scale: w.Scale);
                }
                for (int j = 0; j < _projectiles.Count; j++)
                {
                    var p = _projectiles[j];
                    if (!p.Alive || p.Returning) continue;
                    Vector3 to = PlayerSimulation.Planar(w.Position - p.Position);
                    float distance = to.magnitude;
                    if (distance > w.PullRadius || distance < 0.2f) continue;
                    p.Direction = Vector3.RotateTowards(p.Direction, to / distance, TornadoBend * Mathf.Deg2Rad * dt * (1f - 0.5f * distance / w.PullRadius), 0f).normalized;
                }
            }
            FuseWhirls();
        }
    }
}
