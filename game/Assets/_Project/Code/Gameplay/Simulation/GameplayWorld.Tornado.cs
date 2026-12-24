using System.Collections.Generic;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>Tornade: a slow whirl. It draws bodies and shots a little, its core throws whoever it takes out to the side.</summary>
    public sealed class TornadoState
    {
        public int Id, OwnerId;
        public Carrier Carrier;
        public AugTag Tags;
        public Vector3 Position, Direction;
        public float CoreRadius, PullRadius, PullSpeed, Speed, Remaining, Damage, Knockback;
        internal readonly List<int> Touched = new List<int>(4);
    }

    public sealed partial class GameplayWorld
    {
        readonly List<TornadoState> _tornadoes = new List<TornadoState>(4);
        public IReadOnlyList<TornadoState> Tornadoes => _tornadoes;

        const float TornadoBend = 120f; // degrees per second a shot turns at the core, less with the distance

        internal void CastTornado(PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim, float pullSpeed, float pullRadius)
        {
            BeginSpell(carrier, out _);
            var stats = caster.Kit.Stats(carrier);
            var hit = SpellHit(caster, carrier, tags, stats, aim);
            float core = Mathf.Max(0.2f, stats.Get(StatIds.SpellRadius, tags));
            float scale = core / Mathf.Max(0.01f, stats.GetBase(StatIds.SpellRadius)); // a bigger calibre widens the draught too
            _tornadoes.Add(new TornadoState
            {
                Id = hit.SubjectId, OwnerId = caster.Id, Carrier = carrier, Tags = tags, Position = caster.Position + aim * 0.6f, Direction = aim,
                CoreRadius = core, PullRadius = pullRadius * scale, PullSpeed = pullSpeed, Speed = stats.Get(StatIds.SpellSpeed, tags),
                Remaining = stats.Get(StatIds.SpellRange, tags), Damage = hit.Damage * _castFactor, Knockback = hit.Knockback,
            });
            EndSpell(caster, carrier, tags, aim, hit.Damage);
        }

        void StepTornadoes(float dt)
        {
            for (int i = 0; i < _tornadoes.Count; i++)
            {
                var w = _tornadoes[i];
                var owner = GetPlayer(w.OwnerId);
                float travel = Mathf.Min(w.Speed * dt, w.Remaining);
                Vector3 next = w.Position + w.Direction * travel;
                if (owner == null || owner.IsRemoved || travel <= Epsilon || LaneBlocked(next + w.Direction * 0.3f)) { _tornadoes.RemoveAt(i--); continue; }
                w.Position = next;
                w.Remaining -= travel;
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
                        Damage = w.Damage, Knockback = w.Knockback, Direction = outward,
                    };
                    if (!ApplyHit(owner, target, hit)) continue;
                    w.Touched.Add(target.Id);
                    StrongMoment(owner, w.Carrier, w.Tags, w.Id, target.Id, target.Position, outward, w.Damage);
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
        }
    }
}
