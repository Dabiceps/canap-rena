using System.Collections.Generic;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>Glaçon: the caster is an ice block. Untouchable (hits do no damage, no status) but a hit still pushes it. Press again (after MinSeconds) or wait: it bursts.</summary>
    public sealed class IceBlockState : LotObject
    {
        /// <summary>Seconds since the cast, and the whole duration.</summary>
        public float Elapsed, Duration;
        /// <summary>Earliest second a second press bursts it.</summary>
        public float MinSeconds;
        public bool CanBurst => Elapsed >= MinSeconds;
        /// <summary>How much wider than usual it bursts (Avalanche, Fusion).</summary>
        public float BurstScale = 1f;
        internal override float Size { get => BurstScale; set => BurstScale = value; }
    }

    public sealed partial class GameplayWorld
    {
        readonly List<IceBlockState> _iceBlocks = new List<IceBlockState>(4);
        public IReadOnlyList<IceBlockState> IceBlocks => _iceBlocks;

        readonly List<IceBlockState> _smallBlocks = new List<IceBlockState>(4);
        /// <summary>The copies of the cards: small blocks that slide on their own, with nobody inside, and burst.</summary>
        public IReadOnlyList<IceBlockState> SmallIceBlocks => _smallBlocks;
        const float SmallBlockSeconds = 0.45f, SmallBlockSpeed = 7f, IceBlockLeash = 3f;

        /// <summary>Slide speed while a block (the walk speed x this), read by the movement.</summary>
        public const float IceBlockSlide = 1.5f;
        const float IceBlockMinSeconds = 0.4f;

        internal IceBlockState IceBlockOf(int ownerId, Carrier carrier)
        {
            for (int i = 0; i < _iceBlocks.Count; i++) if (_iceBlocks[i].OwnerId == ownerId && _iceBlocks[i].Carrier == carrier) return _iceBlocks[i];
            return null;
        }

        internal void CastIceBlock(PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim, float duration)
        {
            BeginSpell(carrier, out _);
            _iceBlocks.RemoveAll(b => b.OwnerId == caster.Id);
            var block = new IceBlockState { Id = NextObjectId(), OwnerId = caster.Id, Carrier = carrier, Tags = tags, Position = caster.Position, Direction = Flat(aim, caster.Facing), Duration = duration > 0f ? duration : 0.9f, MinSeconds = IceBlockMinSeconds };
            block.Launch = block.Id;
            block.Damage = caster.Kit.Stats(carrier).Get(StatIds.SpellDamage, tags) * _castFactor;
            _iceBlocks.Add(block);
            caster.IceBlock = true;
            EndSpell(caster, carrier, tags, aim, block.Damage, block.Id);
            Emit(new GameplayEvent(GameplayEventKind.SpellMoment, caster.Id, -1, block.Id, tags, caster.Position, aim, 0f));
        }

        internal bool CanBurstIceBlock(PlayerSimulation caster, Carrier carrier)
        {
            var b = IceBlockOf(caster.Id, carrier);
            return b != null && b.CanBurst;
        }

        internal void BurstIceBlock(PlayerSimulation caster, Carrier carrier)
        {
            var b = IceBlockOf(caster.Id, carrier);
            if (b == null) return;
            _iceBlocks.Remove(b);
            caster.IceBlock = false;
            if (caster.State != PlayerLifeState.Alive) return;
            var stats = caster.Kit.Stats(carrier);
            float full = stats.Get(StatIds.SpellDamage, b.Tags) * _castFactor;
            b.Position = caster.Position;
            BurstAt(caster, b, stats.Get(StatIds.SpellRadius, b.Tags) * b.BurstScale, Mathf.Max(full, b.Damage), stats.Get(StatIds.SpellKnockback, b.Tags) * stats.Get(StatIds.Knockback, b.Tags), caster.Facing);
        }

        void BurstAt(PlayerSimulation caster, IceBlockState b, float radius, float damage, float knockback, Vector3 facing)
        {
            damage = Mathf.Min(damage, caster.Tuning.maxHitDamage);
            var previous = _carrier;
            _carrier = b.Carrier;
            bool any = false;
            for (int t = 0; t < _players.Count; t++)
            {
                var target = _players[t];
                if (target == caster || target.State != PlayerLifeState.Alive) continue;
                Vector3 offset = PlayerSimulation.Planar(target.Position - b.Position);
                float distance = offset.magnitude;
                if (distance > radius + target.HitRadius) continue;
                var h = new HitInfo
                {
                    AttackerId = caster.Id, SubjectId = b.Id, Carrier = b.Carrier, Tags = b.Tags, Generation = b.Generation, LaunchId = b.Launch,
                    Damage = damage, Knockback = knockback * Heavy(b), Direction = distance < Epsilon ? facing : offset / distance,
                };
                if (!ApplyHit(caster, target, h)) continue;
                any = true;
                if (b.Generation == 0) LayPassive(caster, target, AugTag.FROST, true, h.Direction, null); // two frost marks
                QuietMoment(b, target.Id, target.Position, h.Direction, damage);
            }
            if (!any) QuietMoment(b, -1, b.Position, facing, damage); // nobody: the place is the moment
            _carrier = previous;
            Emit(new GameplayEvent(GameplayEventKind.Explosion, caster.Id, -1, b.Id, b.Tags, b.Position, facing, radius));
        }

        /// <summary>The child of the block: a small one leaves along the way, slides, slows down and bursts, with the cards it has not met.</summary>
        internal bool CopyIceBlock(PlayerSimulation owner, in SpawnRequest r)
        {
            Vector3 dir = Flat(r.Direction, owner.Facing);
            _smallBlocks.Add(StandingChild(owner, in r, StandingPlace(r.Position, ChildPlace(in r, 0.7f, 0.4f)), dir, new IceBlockState { Duration = SmallBlockSeconds }));
            return true;
        }

        void StepSmallBlocks(float dt)
        {
            for (int i = 0; i < _smallBlocks.Count; i++)
            {
                var b = _smallBlocks[i];
                if (LotOwnerGone(b)) { _smallBlocks.RemoveAt(i--); continue; }
                var owner = GetPlayer(b.OwnerId);
                b.Age += dt;
                b.Elapsed += dt;
                b.Direction = Quaternion.AngleAxis(LotTurn(owner, b, dt), Vector3.up) * b.Direction;
                float travel = SmallBlockSpeed * Mathf.Max(0f, 1f - b.Elapsed / b.Duration) * dt;
                Vector3 next = b.Position + b.Direction * travel;
                if (!LaneBlocked(next + b.Direction * 0.3f)) { b.Position = OnGround(next); LotSow(owner, b, travel); LotGrow(owner, b, travel, 2f); }
                if (b.Elapsed < b.Duration - Epsilon) continue;
                _smallBlocks.RemoveAt(i--);
                var stats = owner.Kit.Stats(b.Carrier);
                BurstAt(owner, b, Mathf.Max(0.5f, stats.GetBase(StatIds.SpellRadius) * b.Scale * b.BurstScale), b.Damage, b.Knockback * Mathf.Max(0.5f, b.Scale), b.Direction);
            }
        }

        void StepIceBlocks(float dt)
        {
            for (int i = 0; i < _iceBlocks.Count; i++)
            {
                var b = _iceBlocks[i];
                var owner = GetPlayer(b.OwnerId);
                if (owner == null || owner.IsRemoved || owner.State != PlayerLifeState.Alive)
                {
                    if (owner != null) owner.IceBlock = false;
                    _iceBlocks.RemoveAt(i--);
                    continue;
                }
                b.Elapsed += dt;
                b.Age += dt;
                if (LeashHeld(owner, b)) owner.Pull(Flat(owner.Aim, owner.Facing) * (IceBlockLeash * dt)); // Laisse: it slides where he aims
                float travel = Mathf.Max(PlayerSimulation.Planar(owner.Position - b.Position).magnitude, 2.5f * dt);
                b.Direction = Flat(owner.Position - b.Position, b.Direction);
                b.Position = owner.Position;
                LotSow(owner, b, travel);
                LotGrow(owner, b, travel, 2f);
                if (b.Elapsed >= b.Duration) { BurstIceBlock(owner, b.Carrier); i = -1; } // list changed: start over, each block is gone once it burst
            }
        }

        void ClearIceBlocks()
        {
            for (int i = 0; i < _iceBlocks.Count; i++) GetPlayer(_iceBlocks[i].OwnerId)?.ClearIceBlock();
            _iceBlocks.Clear();
            _smallBlocks.Clear();
        }
    }
}
