using System.Collections.Generic;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>Glaçon: the caster is an ice block. Untouchable (hits do no damage, no status) but a hit still pushes it. Press again (after MinSeconds) or wait: it bursts.</summary>
    public sealed class IceBlockState
    {
        public int Id, OwnerId;
        public Carrier Carrier;
        public AugTag Tags;
        /// <summary>Seconds since the cast, and the whole duration.</summary>
        public float Elapsed, Duration;
        /// <summary>Earliest second a second press bursts it.</summary>
        public float MinSeconds;
        public bool CanBurst => Elapsed >= MinSeconds;
    }

    public sealed partial class GameplayWorld
    {
        readonly List<IceBlockState> _iceBlocks = new List<IceBlockState>(4);
        public IReadOnlyList<IceBlockState> IceBlocks => _iceBlocks;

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
            var block = new IceBlockState { Id = NextObjectId(), OwnerId = caster.Id, Carrier = carrier, Tags = tags, Duration = duration > 0f ? duration : 0.9f, MinSeconds = IceBlockMinSeconds };
            _iceBlocks.Add(block);
            caster.IceBlock = true;
            EndSpell(caster, carrier, tags, aim, 0f, block.Id);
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
            AugTag tags = b.Tags;
            float radius = stats.Get(StatIds.SpellRadius, tags);
            var hit = SpellHit(caster, carrier, tags, stats, caster.Facing);
            hit.Damage = Mathf.Min(hit.Damage * _castFactor, caster.Tuning.maxHitDamage);
            var previous = _carrier;
            _carrier = carrier;
            for (int t = 0; t < _players.Count; t++)
            {
                var target = _players[t];
                if (target == caster || target.State != PlayerLifeState.Alive) continue;
                Vector3 offset = PlayerSimulation.Planar(target.Position - caster.Position);
                float distance = offset.magnitude;
                if (distance > radius + target.HitRadius) continue;
                var h = hit;
                h.Direction = distance < Epsilon ? caster.Facing : offset / distance;
                if (ApplyHit(caster, target, h)) { LayPassive(caster, target, AugTag.FROST, true, h.Direction, null); DispatchCarrierImpact(caster, carrier, tags, hit.SubjectId, target.Id, target.Position, h.Direction, hit.Damage); } // two frost marks
            }
            _carrier = previous;
            Emit(new GameplayEvent(GameplayEventKind.Explosion, caster.Id, -1, b.Id, tags, caster.Position, caster.Facing, radius));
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
                if (b.Elapsed >= b.Duration) { BurstIceBlock(owner, b.Carrier); i = -1; } // list changed: start over, each block is gone once it burst
            }
        }

        void ClearIceBlocks()
        {
            for (int i = 0; i < _iceBlocks.Count; i++) GetPlayer(_iceBlocks[i].OwnerId)?.ClearIceBlock();
            _iceBlocks.Clear();
        }
    }
}
