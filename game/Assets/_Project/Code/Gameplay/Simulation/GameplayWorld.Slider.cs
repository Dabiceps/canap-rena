using System;
using System.Collections.Generic;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>A flat block that does nothing until somebody strikes it: it then slides, and anybody can send it back (Gros caillou). Speed and range of the asset = its slide.</summary>
    [Serializable]
    public sealed class SliderShape : SpellShape
    {
        public float distance = 1.5f;
        [Tooltip("Speed after a strong blow (24 damage and more).")]
        public float strongSpeed = 16f;
        internal override void Cast(GameplayWorld world, PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim) => world.CastSlider(caster, carrier, tags, aim, this);
        internal override bool MakesChildren => true;
        internal override bool SpawnChild(GameplayWorld world, PlayerSimulation owner, in SpawnRequest request, AugTag tags, Vector3 direction) => world.CopySlider(owner, in request, this);
    }

    /// <summary>Gros caillou: it belongs to the last who struck it, whom it spares.</summary>
    public sealed class SliderState : LotObject
    {
        public float Radius, Remaining, Speed, DistanceLeft;
        public bool Moving;
        /// <summary>-1 = nobody has struck it yet.</summary>
        public int LastStrikerId = -1;
        internal float BaseSpeed, StrongSpeed, Range, Turn;
        internal int BouncesLeft, SparedId = -1;
        internal bool ComesBack;
        internal override float Size { get => Radius; set => Radius = value; }
        internal override float Body => Radius;
    }

    public sealed partial class GameplayWorld
    {
        readonly List<SliderState> _sliders = new List<SliderState>(4);
        public IReadOnlyList<SliderState> Sliders => _sliders;
        const float SliderAtLeast = 1.5f; // seconds it stays after a slide, so that somebody can play it again

        internal void CastSlider(PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim, SliderShape shape)
        {
            BeginSpell(carrier, out _);
            if (!_sosieCopying) _sliders.RemoveAll(s => s.OwnerId == caster.Id && !s.Moving); // one each
            var stone = CastLot(caster, carrier, tags, StandingPlace(caster.Position, caster.Position + aim * shape.distance), aim, new SliderState());
            SetSlider(caster, stone, shape);
            EndSpell(caster, carrier, tags, aim, stone.Damage, stone.Id);
        }

        internal bool CopySlider(PlayerSimulation owner, in SpawnRequest r, SliderShape shape)
        {
            bool fromShock = _impacting > 0 || _sowing || _dropping;
            var stone = ChildLot(owner, in r, StandingPlace(r.Position, ChildPlace(in r, shape.distance, 0.6f)), r.Direction, new SliderState { SparedId = _impactTargetId });
            SetSlider(owner, stone, shape);
            if (fromShock) LaunchSlider(stone, owner, stone.Direction, stone.BaseSpeed); // born of a shock: it is already sliding
            return true;
        }

        void SetSlider(PlayerSimulation owner, SliderState s, SliderShape shape)
        {
            var stats = owner.Kit.Stats(s.Carrier);
            s.Radius = LotRadius(owner, s.Carrier, s.Tags, s);
            s.Remaining = owner.Kit.Spell(Carriers.SpellSlot(s.Carrier))?.duration ?? 6f;
            s.BaseSpeed = stats.Get(StatIds.SpellSpeed, s.Tags);
            s.StrongSpeed = shape.strongSpeed * s.BaseSpeed / Mathf.Max(0.01f, stats.GetBase(StatIds.SpellSpeed));
            s.Range = stats.Get(StatIds.SpellRange, s.Tags) * Mathf.Lerp(0.4f, 1f, s.Scale);
            s.Turn = stats.Get(StatIds.SeekTurnRate, s.Tags);
            _sliders.Add(s);
        }

        /// <summary>Struck: it leaves that way and is now the striker's.</summary>
        void LaunchSlider(SliderState s, PlayerSimulation striker, Vector3 dir, float speed)
        {
            int before = s.LastStrikerId;
            var owner = GetPlayer(s.OwnerId);
            s.LastStrikerId = striker.Id;
            s.Direction = Flat(dir, striker.Facing);
            s.Speed = speed;
            s.DistanceLeft = s.Range;
            s.Moving = true;
            s.BouncesLeft = owner != null ? LotBounces(owner, s) : 0;
            s.ComesBack = owner != null && owner.Kit.Stats(s.Carrier).Get(StatIds.BoomerangReturn, s.Tags) > 0.5f;
            Emit(new GameplayEvent(GameplayEventKind.Reflect, striker.Id, before, s.Id, s.Tags, s.Position, s.Direction, speed));
        }

        /// <summary>The blow of a weapon reaches the stones in its arc, once per blow.</summary>
        void StrikeSliders(PlayerSimulation attacker, float range, float halfArc)
        {
            bool strong = attacker.Kit.Stats(Carrier.Strike).GetBase(StatIds.StrikeDamage) >= StrongBlow - 0.001f;
            for (int i = 0; i < _sliders.Count; i++)
            {
                var s = _sliders[i];
                if (attacker.HasStrikeHit(~s.Id)) continue;
                Vector3 offset = PlayerSimulation.Planar(s.Position - attacker.Position);
                if (offset.magnitude > range + s.Radius || (offset.magnitude > s.Radius && Vector3.Angle(attacker.ActionDirection, offset) > halfArc)) continue;
                attacker.RegisterStrikeHit(~s.Id);
                LaunchSlider(s, attacker, attacker.ActionDirection, strong ? s.StrongSpeed : s.BaseSpeed);
            }
        }

        void StepSliders(float dt)
        {
            for (int i = 0; i < _sliders.Count; i++)
            {
                var s = _sliders[i];
                var owner = GetPlayer(s.OwnerId);
                s.Age += dt;
                if (!s.Moving) s.Remaining -= dt;
                if (owner == null || owner.IsRemoved || s.Remaining <= Epsilon) { _sliders.RemoveAt(i--); continue; }
                PushedByOthers(s, dt);
                MetByShots(s);
                if (s.Moving) SlideStone(s, owner, dt);
                if (!OverGround(s.Position)) _sliders.Remove(s); // it falls
                if (i < _sliders.Count && _sliders[i] == s) continue;
                i--;
            }
        }

        // The water, the whirl and the slope move it like a body.
        void PushedByOthers(SliderState s, float dt)
        {
            Vector3 push = Vector3.zero;
            for (int i = 0; i < _waves.Count; i++)
            {
                Vector3 off = PlayerSimulation.Planar(s.Position - _waves[i].Position);
                if (Mathf.Abs(Vector3.Dot(off, _waves[i].Direction)) < s.Radius + 0.2f && Mathf.Abs(Vector3.Dot(off, _waves[i].Side)) < _waves[i].HalfWidth) push += _waves[i].Direction * _waves[i].Speed;
            }
            for (int i = 0; i < _tornadoes.Count; i++)
            {
                Vector3 off = PlayerSimulation.Planar(_tornadoes[i].Position - s.Position);
                if (off.magnitude < _tornadoes[i].PullRadius && off.magnitude > 0.3f) push += off.normalized * _tornadoes[i].PullSpeed;
            }
            push += SlopeAt(s.Position, -1, out _);
            if (push.sqrMagnitude < Epsilon) return;
            Vector3 next = s.Position + push * dt;
            if (!LineBlocked(next)) s.Position = OnGround(next);
        }

        Vector3 OnGround(Vector3 at)
        {
            if (Terrain != null && Terrain.TryGetGroundHeight(at.x, at.z, out float y)) at.y = y;
            return at;
        }

        // An arrow, a bolt, a ball or a thrown disc sends it away like a blow.
        void MetByShots(SliderState s)
        {
            for (int i = 0; i < _projectiles.Count; i++)
            {
                var p = _projectiles[i];
                if (!p.Alive || p.Orbiting || p.RainTime > 0f || s.Moving && s.LastStrikerId == p.OwnerId) continue;
                if (PlayerSimulation.Planar(p.Position - s.Position).magnitude > s.Radius + p.Radius) continue;
                var shooter = GetPlayer(p.OwnerId);
                if (shooter == null || shooter.IsRemoved) continue;
                LaunchSlider(s, shooter, p.Direction, p.Damage >= StrongBlow ? s.StrongSpeed : s.BaseSpeed);
                p.Alive = false;
                if (!p.Shard) DispatchImpact(p, p.Direction, -1);
                return;
            }
            for (int i = 0; i < _discs.Count; i++)
            {
                var d = _discs[i];
                if (d.Phase != DiscPhase.Out && d.Phase != DiscPhase.Returning || s.Moving && s.LastStrikerId == d.OwnerId) continue;
                if (PlayerSimulation.Planar(d.Position - s.Position).magnitude > s.Radius + MirrorDiscRadius) continue;
                LaunchSlider(s, GetPlayer(d.OwnerId), d.Direction, s.BaseSpeed);
                return;
            }
        }

        void SlideStone(SliderState s, PlayerSimulation owner, float dt)
        {
            if (s.Turn > 0f)
            {
                var prey = NearestAround(s.LastStrikerId, s.Position, s.Range);
                if (prey != null) s.Direction = Vector3.RotateTowards(s.Direction, Flat(prey.Position - s.Position, s.Direction), s.Turn * Mathf.Deg2Rad * dt, 0f).normalized;
            }
            s.Direction = Quaternion.AngleAxis(LotTurn(owner, s, dt), Vector3.up) * s.Direction;
            float travel = Mathf.Min(s.Speed * dt, s.DistanceLeft);
            Vector3 next = s.Position + s.Direction * travel, nose = next + s.Direction * s.Radius;
            if (LineBlocked(nose))
            {
                if (s.BouncesLeft <= 0) { StopSlider(s); return; }
                s.BouncesLeft--;
                bool x = LineBlocked(new Vector3(nose.x, nose.y, s.Position.z)), z = LineBlocked(new Vector3(s.Position.x, nose.y, nose.z));
                if (!x && !z) x = z = true;
                s.Direction = new Vector3(x ? -s.Direction.x : s.Direction.x, 0f, z ? -s.Direction.z : s.Direction.z).normalized;
                s.DistanceLeft = Mathf.Max(s.DistanceLeft, s.Range * 0.6f);
                s.SparedId = -1;
                return;
            }
            for (int m = 0; m < _mirrors.Count; m++)
            {
                var mirror = _mirrors[m];
                Vector3 a = PlayerSimulation.Planar(s.Position - mirror.Position), b = PlayerSimulation.Planar(nose - mirror.Position);
                if (mirror.ShotsLeft <= 0 || Vector3.Dot(a, mirror.Normal) >= 0f == Vector3.Dot(b, mirror.Normal) >= 0f || Mathf.Abs(Vector3.Dot(b, mirror.Side)) > mirror.HalfWidth + s.Radius) continue;
                s.Direction = Vector3.Reflect(s.Direction, mirror.Normal).normalized;
                CrackMirror(mirror, nose, s.Direction);
                return;
            }
            s.Position = OnGround(next);
            s.DistanceLeft -= travel;
            LotGrow(owner, s, travel, 2f);
            LotSow(owner, s, travel);
            BreakShadowsAlong(s.LastStrikerId, s.Position, s.Position, s.Radius);
            for (int t = 0; t < _players.Count; t++)
            {
                var target = _players[t];
                if (target.Id == s.LastStrikerId || target.Id == s.SparedId || target.State != PlayerLifeState.Alive || target.Lifted) continue;
                if (PlayerSimulation.Planar(target.Position - s.Position).magnitude > s.Radius + target.HitRadius) continue;
                var striker = GetPlayer(s.LastStrikerId);
                if (striker == null || striker.IsRemoved) striker = owner;
                if (target.IsParrying && !target.IsInvulnerable) // a parry plays it back
                {
                    target.ParrySucceeded(striker, s.Tags, s.Id);
                    LaunchSlider(s, target, striker.Position - s.Position, s.Speed);
                    return;
                }
                if (striker == target) { StopSlider(s); return; }
                bool his = striker == owner; // the cards are the caster's: another striker only lends his arm
                if (!ApplyHit(striker, target, new HitInfo
                {
                    AttackerId = striker.Id, SubjectId = s.Id, Carrier = his ? s.Carrier : Carrier.None, Tags = s.Tags, Generation = s.Generation, LaunchId = s.Launch,
                    Damage = Mathf.Min(s.Damage, owner.Tuning.maxHitDamage), Knockback = s.Knockback, Direction = s.Direction,
                })) continue;
                if (!his) LayPassive(striker, target, AugTag.STONE, false, s.Direction, null);
                Vector3 way = s.Direction;
                if (s.BouncesLeft > 0)
                {
                    s.BouncesLeft--;
                    s.SparedId = target.Id;
                    s.Direction = Flat(s.Position - target.Position, -way);
                    s.DistanceLeft = Mathf.Max(s.DistanceLeft, s.Range * 0.6f);
                }
                else StopSlider(s);
                LotMoment(s, target.Id, target.Position, way, s.Damage);
                return;
            }
            if (s.DistanceLeft > Epsilon) return;
            if (s.ComesBack) { s.ComesBack = false; s.Direction = -s.Direction; s.DistanceLeft = s.Range; s.SparedId = -1; }
            else StopSlider(s);
        }

        static void StopSlider(SliderState s)
        {
            s.Moving = false;
            s.Speed = 0f;
            s.SparedId = -1;
            s.Remaining = Mathf.Max(s.Remaining, SliderAtLeast);
        }
    }
}
