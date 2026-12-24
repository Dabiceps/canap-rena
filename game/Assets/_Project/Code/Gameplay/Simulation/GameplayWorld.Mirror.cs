using System.Collections.Generic;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>Miroir: a plate of ice standing across the aim. Returns the shots that meet it (the caster's too), 4 at most. A body walking through breaks it.</summary>
    public sealed class MirrorState
    {
        public int Id, OwnerId;
        public Carrier Carrier;
        public AugTag Tags;
        public Vector3 Position;
        /// <summary>Faces the way it was cast (the shots of the caster arrive on its back).</summary>
        public Vector3 Normal;
        public float HalfWidth, Remaining;
        public int ShotsLeft;
        public Vector3 Side => new Vector3(Normal.z, 0f, -Normal.x);
    }

    public sealed partial class GameplayWorld
    {
        readonly List<MirrorState> _mirrors = new List<MirrorState>(2);
        public IReadOnlyList<MirrorState> Mirrors => _mirrors;
        const float MirrorDistance = 2f, MirrorHalfWidth = 1.5f;
        public const int MirrorShots = 4;

        internal void CastMirror(PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim, float seconds)
        {
            BeginSpell(carrier, out _);
            Vector3 n = PlayerSimulation.Planar(aim);
            n = n.sqrMagnitude > Epsilon ? n.normalized : caster.Facing;
            _mirrors.RemoveAll(m => m.OwnerId == caster.Id);
            var mirror = new MirrorState
            {
                Id = NextObjectId(), OwnerId = caster.Id, Carrier = carrier, Tags = tags, Normal = n, Position = caster.Position + n * MirrorDistance,
                HalfWidth = MirrorHalfWidth, Remaining = seconds > 0f ? seconds : 5f, ShotsLeft = MirrorShots,
            };
            _mirrors.Add(mirror);
            EndSpell(caster, carrier, tags, aim, 0f, mirror.Id);
        }

        void StepMirrors(float dt)
        {
            for (int i = 0; i < _mirrors.Count; i++)
            {
                var m = _mirrors[i];
                var owner = GetPlayer(m.OwnerId);
                m.Remaining -= dt;
                if (owner == null || owner.IsRemoved || owner.State != PlayerLifeState.Alive || m.Remaining <= Epsilon) { BreakMirror(i--, -1); continue; }
                for (int k = 0; k < _projectiles.Count && m.ShotsLeft > 0; k++) ReflectIfMet(m, _projectiles[k], dt);
                if (m.ShotsLeft <= 0) { BreakMirror(i--, -1); continue; }
                for (int t = 0; t < _players.Count; t++)
                {
                    var p = _players[t];
                    if (p.State != PlayerLifeState.Alive) continue;
                    float s0 = Vector3.Dot(PlayerSimulation.Planar(p.PreviousPosition - m.Position), m.Normal), s1 = Vector3.Dot(PlayerSimulation.Planar(p.Position - m.Position), m.Normal);
                    float lateral = Mathf.Abs(Vector3.Dot(PlayerSimulation.Planar(p.Position - m.Position), m.Side));
                    if (s0 * s1 > 0f || (s0 == 0f && s1 == 0f) || lateral > m.HalfWidth + p.Tuning.bodyRadius) continue;
                    LayPassive(owner, p, AugTag.FROST, true, m.Normal, null); // two marks for who goes through
                    BreakMirror(i--, p.Id);
                    break;
                }
            }
        }

        void ReflectIfMet(MirrorState m, ProjectileState p, float dt)
        {
            if (!p.Alive) return;
            Vector3 d = PlayerSimulation.Planar(p.Direction);
            float travelled = p.Speed * dt;
            float s1 = Vector3.Dot(PlayerSimulation.Planar(p.Position - m.Position), m.Normal);
            float s0 = s1 - Vector3.Dot(d, m.Normal) * travelled;
            if (s0 * s1 > 0f || (s0 == 0f && s1 == 0f)) return;
            if (Mathf.Abs(Vector3.Dot(PlayerSimulation.Planar(p.Position - m.Position), m.Side)) > m.HalfWidth + p.Radius) return;
            p.Direction = (p.Direction - 2f * Vector3.Dot(p.Direction, m.Normal) * m.Normal).normalized;
            p.Position -= m.Normal * (2f * s1);
            p.Returning = false;
            if (p.OwnerId != m.OwnerId) p.OwnerId = m.OwnerId; // the shot of an enemy goes back as the caster's
            p.IgnoreTargetId = p.OwnerId;
            m.ShotsLeft--;
            Emit(new GameplayEvent(GameplayEventKind.SpellMoment, m.OwnerId, -1, m.Id, m.Tags, p.Position, p.Direction, m.ShotsLeft));
        }

        void BreakMirror(int index, int byPlayerId)
        {
            var m = _mirrors[index];
            _mirrors.RemoveAt(index);
            Emit(new GameplayEvent(GameplayEventKind.Explosion, m.OwnerId, byPlayerId, m.Id, m.Tags, m.Position, m.Normal, m.HalfWidth));
        }

        void ClearMirrors() => _mirrors.Clear();
    }
}
