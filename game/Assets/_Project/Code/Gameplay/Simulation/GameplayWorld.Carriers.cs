using CanapRena.Core;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>The world side of the cards that ride on a strike, a dash, a parry or a non-projectile spell (ICarrierWorld).</summary>
    public sealed partial class GameplayWorld
    {
        struct PulseState
        {
            public bool Active, Follow;
            public int OwnerId, Generation;
            public Carrier Carrier;
            public AugTag Tags;
            public Vector3 Center;
            public float Radius, Damage, TimeLeft;
        }

        const int MaxPulses = 16;
        readonly PulseState[] _pulses = new PulseState[MaxPulses];

        public void Pulse(int ownerId, Carrier carrier, AugTag tags, Vector3 center, bool followOwner, float radius, float damage, float delay, int generation)
        {
            var owner = GetPlayer(ownerId);
            if (owner == null || owner.IsRemoved || damage <= 0f || radius <= 0f) return;
            for (int i = 0; i < MaxPulses; i++)
            {
                if (_pulses[i].Active) continue;
                _pulses[i] = new PulseState
                {
                    Active = true, Follow = followOwner, OwnerId = ownerId, Generation = generation, Carrier = carrier, Tags = tags,
                    Center = center, Radius = radius, Damage = damage, TimeLeft = Mathf.Max(0.01f, delay),
                };
                return;
            }
        }

        internal void ClearPulses(int ownerId)
        {
            for (int i = 0; i < MaxPulses; i++) if (ownerId < 0 || _pulses[i].OwnerId == ownerId) _pulses[i].Active = false;
        }

        void StepPulses(float dt)
        {
            for (int i = 0; i < MaxPulses; i++)
            {
                if (!_pulses[i].Active) continue;
                _pulses[i].TimeLeft -= dt;
                if (_pulses[i].TimeLeft > Epsilon) continue;
                var pulse = _pulses[i];
                _pulses[i].Active = false;
                var owner = GetPlayer(pulse.OwnerId);
                if (owner == null || owner.IsRemoved || owner.State != PlayerLifeState.Alive) continue;
                Vector3 center = pulse.Follow ? owner.Position : pulse.Center;
                var previous = _carrier;
                _carrier = pulse.Carrier;
                Emit(new GameplayEvent(GameplayEventKind.Explosion, owner.Id, -1, 0, pulse.Tags, center, owner.Facing, pulse.Radius));
                for (int t = 0; t < _players.Count; t++)
                {
                    var target = _players[t];
                    if (target == owner || target.State != PlayerLifeState.Alive) continue;
                    Vector3 offset = PlayerSimulation.Planar(target.Position - center);
                    if (offset.magnitude > pulse.Radius + target.HitRadius) continue;
                    var direction = offset.sqrMagnitude > Epsilon ? offset.normalized : owner.Facing;
                    ApplyHit(owner, target, new HitInfo
                    {
                        AttackerId = owner.Id, Carrier = pulse.Carrier, Tags = pulse.Tags, Generation = pulse.Generation,
                        Damage = pulse.Damage, Direction = direction, Knockback = 2f,
                    });
                }
                _carrier = previous;
            }
        }

        public void Propel(int ownerId, Vector3 direction, float distance)
            => GetPlayer(ownerId)?.Propel(direction, distance);

        struct DelayedHitState
        {
            public bool Active;
            public int OwnerId, TargetId, Generation;
            public Carrier Carrier;
            public AugTag Tags;
            public float Damage, TimeLeft, Throw;
            public Vector3 Direction;
        }

        const int MaxDelayedHits = 16;
        readonly DelayedHitState[] _delayedHits = new DelayedHitState[MaxDelayedHits];

        public void DelayedHit(int ownerId, Carrier carrier, AugTag tags, int targetId, float damage, float delay, float throwDistance, Vector3 direction, int generation)
        {
            if (damage <= 0f || GetPlayer(targetId) == null) return;
            for (int i = 0; i < MaxDelayedHits; i++)
            {
                if (_delayedHits[i].Active) continue;
                _delayedHits[i] = new DelayedHitState
                {
                    Active = true, OwnerId = ownerId, TargetId = targetId, Carrier = carrier, Tags = tags, Damage = damage,
                    TimeLeft = Mathf.Max(0.01f, delay), Throw = throwDistance, Direction = direction, Generation = generation,
                };
                return;
            }
        }

        internal void ClearDelayedHits(int ownerId)
        {
            for (int i = 0; i < MaxDelayedHits; i++) if (ownerId < 0 || _delayedHits[i].OwnerId == ownerId) _delayedHits[i].Active = false;
        }

        void StepDelayedHits(float dt)
        {
            for (int i = 0; i < MaxDelayedHits; i++)
            {
                if (!_delayedHits[i].Active) continue;
                _delayedHits[i].TimeLeft -= dt;
                if (_delayedHits[i].TimeLeft > Epsilon) continue;
                var h = _delayedHits[i];
                _delayedHits[i].Active = false;
                var owner = GetPlayer(h.OwnerId);
                var target = GetPlayer(h.TargetId);
                if (owner == null || owner.IsRemoved || owner.State != PlayerLifeState.Alive || target == null || target.State != PlayerLifeState.Alive) continue;
                var previous = _carrier;
                _carrier = h.Carrier;
                ApplyHit(owner, target, new HitInfo { AttackerId = owner.Id, Carrier = h.Carrier, Tags = h.Tags, Generation = h.Generation, Damage = h.Damage, Direction = h.Direction, Knockback = 0f });
                if (h.Throw > 0f && target.State == PlayerLifeState.Alive) target.Propel(h.Direction, h.Throw);
                _carrier = previous;
            }
        }

        /// <summary>The aim, turned toward the nearest living enemy inside the carrier's AimAssist cone (0 = no assist).</summary>
        internal Vector3 AssistedAim(PlayerSimulation player, Vector3 aim, Carrier carrier)
        {
            float cone = player.Kit.Stats(carrier).Get(StatIds.AimAssist);
            aim = PlayerSimulation.Planar(aim);
            if (cone <= 0f || aim.sqrMagnitude < Epsilon) return aim;
            aim.Normalize();
            PlayerSimulation best = null;
            float bestSqr = 12f * 12f;
            for (int t = 0; t < _players.Count; t++)
            {
                var p = _players[t];
                if (p == player || p.State != PlayerLifeState.Alive) continue;
                Vector3 offset = PlayerSimulation.Planar(p.Position - player.Position);
                float sqr = offset.sqrMagnitude;
                if (sqr < Epsilon || sqr >= bestSqr || Vector3.Angle(aim, offset) > cone) continue;
                best = p;
                bestSqr = sqr;
            }
            return best == null ? aim : PlayerSimulation.Planar(best.Position - player.Position).normalized;
        }

        /// <summary>
        /// The light touch of a dash (along its path), a parry (around the parrier) or a well (bodies inside), when a card of
        /// that carrier needs a hit to act (element, lifesteal, kill). Nothing happens without such a card.
        /// </summary>
        internal void ContactHits(PlayerSimulation owner, Carrier carrier, AugTag tags, Vector3 from, Vector3 to, float radius)
        {
            if (owner == null || owner.IsRemoved || !owner.Kit.HasContact(carrier)) return;
            Vector3 segment = PlayerSimulation.Planar(to - from);
            float lengthSqr = segment.sqrMagnitude;
            var previous = _carrier;
            _carrier = carrier;
            for (int t = 0; t < _players.Count; t++)
            {
                var target = _players[t];
                if (target == owner || target.State != PlayerLifeState.Alive) continue;
                Vector3 offset = PlayerSimulation.Planar(target.Position - from);
                float k = lengthSqr > Epsilon ? Mathf.Clamp01(Vector3.Dot(offset, segment) / lengthSqr) : 0f;
                Vector3 away = offset - segment * k;
                if (away.magnitude > radius + target.HitRadius) continue;
                Vector3 direction = lengthSqr > Epsilon ? segment.normalized : (away.sqrMagnitude > Epsilon ? away.normalized : owner.Facing);
                ApplyHit(owner, target, new HitInfo { AttackerId = owner.Id, Carrier = carrier, Tags = tags, Generation = 0, Damage = owner.Tuning.contactDamage, Direction = direction, Knockback = 1f });
            }
            _carrier = previous;
        }

        public int HitNearest(int ownerId, Carrier carrier, AugTag tags, Vector3 from, int excludeId, float radius, float damage, int generation)
        {
            var owner = GetPlayer(ownerId);
            if (owner == null || owner.IsRemoved || damage <= 0f) return -1;
            PlayerSimulation best = null;
            float bestSqr = radius * radius;
            for (int t = 0; t < _players.Count; t++)
            {
                var p = _players[t];
                if (p == owner || p.Id == excludeId || p.State != PlayerLifeState.Alive) continue;
                float sqr = PlayerSimulation.Planar(p.Position - from).sqrMagnitude;
                if (sqr > bestSqr) continue;
                best = p;
                bestSqr = sqr;
            }
            if (best == null) return -1;
            var direction = PlayerSimulation.Planar(best.Position - from);
            direction = direction.sqrMagnitude > Epsilon ? direction.normalized : owner.Facing;
            var previous = _carrier;
            _carrier = carrier;
            Emit(new GameplayEvent(GameplayEventKind.LineStrike, ownerId, -1, 10, tags, from, direction, Mathf.Sqrt(bestSqr)));
            ApplyHit(owner, best, new HitInfo { AttackerId = ownerId, Carrier = carrier, Tags = tags, Generation = generation, Damage = damage, Direction = direction, Knockback = 2f });
            _carrier = previous;
            return best.Id;
        }
    }
}
