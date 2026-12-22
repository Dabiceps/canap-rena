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

        public void CutCooldowns(int ownerId, float seconds) => GetPlayer(ownerId)?.CutCooldowns(seconds);

        public float HealthFraction(int ownerId)
        {
            var p = GetPlayer(ownerId);
            return p == null ? 1f : p.Health / Mathf.Max(1f, p.MaxHealth);
        }

        public void PullToward(int ownerId, int targetId, float speed)
        {
            var owner = GetPlayer(ownerId);
            var target = GetPlayer(targetId);
            if (owner == null || target == null || owner == target || target.State != PlayerLifeState.Alive) return;
            var toward = PlayerSimulation.Planar(owner.Position - target.Position);
            if (toward.sqrMagnitude < Epsilon) return;
            target.Push(toward.normalized * speed);
        }

        public void SwapPlaces(int ownerId, int targetId)
        {
            var a = GetPlayer(ownerId);
            var b = GetPlayer(targetId);
            if (a == null || b == null || a == b || a.State != PlayerLifeState.Alive || b.State != PlayerLifeState.Alive) return;
            Vector3 pa = a.Position, pb = b.Position;
            a.Teleport(pb);
            b.Teleport(pa);
        }

        public void RelayShot(int ownerId, int fromTargetId, float damage, AugTag tags)
        {
            var owner = GetPlayer(ownerId);
            var from = GetPlayer(fromTargetId);
            if (owner == null || from == null || damage <= 0f || _inDouble) return;
            PlayerSimulation best = null;
            float bestSqr = float.MaxValue;
            for (int t = 0; t < _players.Count; t++)
            {
                var p = _players[t];
                if (p == owner || p == from || p.State != PlayerLifeState.Alive) continue;
                float sqr = PlayerSimulation.Planar(p.Position - from.Position).sqrMagnitude;
                if (sqr < bestSqr) { best = p; bestSqr = sqr; }
            }
            if (best == null) return;
            var dir = PlayerSimulation.Planar(best.Position - from.Position).normalized;
            if (dir.sqrMagnitude < Epsilon) return;
            var previous = _carrier;
            _carrier = Carrier.Spell1;
            var shot = CreateProjectile(ownerId, from.Position, dir, tags, 1, damage, owner.Tuning.spellSpeed, 0.25f, 4f, 10f);
            _carrier = previous;
            shot.IgnoreTargetId = from.Id;
            shot.CastPending = true;
        }

        // ---- Doublé ----

        struct DoubleCastState
        {
            public bool Active;
            public int OwnerId, Slot;
            public float TimeLeft, Factor;
            public Vector3 Aim;
        }

        const int MaxDoubles = 8;
        readonly DoubleCastState[] _doubles = new DoubleCastState[MaxDoubles];
        readonly int[] _lastCastSlot = { -1, -1, -1, -1, -1, -1, -1, -1 };
        bool _inDouble;
        float _castFactor = 1f;

        public void DoublePrevious(int ownerId, Carrier cast, float delay, float factor)
        {
            var owner = GetPlayer(ownerId);
            if (owner == null || _inDouble || ownerId < 0 || ownerId >= _lastCastSlot.Length) return;
            int slot = Carriers.SpellSlot(cast);
            int previous = _lastCastSlot[ownerId];
            _lastCastSlot[ownerId] = slot;
            if (previous < 0 || previous == slot || !owner.Kit.HasSpell(previous)) return;
            for (int i = 0; i < MaxDoubles; i++)
            {
                if (_doubles[i].Active) continue;
                _doubles[i] = new DoubleCastState { Active = true, OwnerId = ownerId, Slot = previous, TimeLeft = Mathf.Max(0.01f, delay), Factor = factor, Aim = owner.Aim };
                return;
            }
        }

        internal void ClearDoubles(int ownerId)
        {
            for (int i = 0; i < MaxDoubles; i++) if (ownerId < 0 || _doubles[i].OwnerId == ownerId) _doubles[i].Active = false;
            if (ownerId < 0) for (int i = 0; i < _lastCastSlot.Length; i++) _lastCastSlot[i] = -1;
            else if (ownerId < _lastCastSlot.Length) _lastCastSlot[ownerId] = -1;
        }

        void StepDoubles(float dt)
        {
            for (int i = 0; i < MaxDoubles; i++)
            {
                if (!_doubles[i].Active) continue;
                _doubles[i].TimeLeft -= dt;
                if (_doubles[i].TimeLeft > Epsilon) continue;
                var d = _doubles[i];
                _doubles[i].Active = false;
                var owner = GetPlayer(d.OwnerId);
                if (owner == null || owner.IsRemoved || owner.State != PlayerLifeState.Alive) continue;
                _inDouble = true;
                _castFactor = d.Factor;
                owner.CastFree(d.Slot, d.Aim);
                _castFactor = 1f;
                _inDouble = false;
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
