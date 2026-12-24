using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>
    /// The lunge of a blow: the weapon carries its wielder toward the aim, fast at first then braked, instead of only slowing him down. The game
    /// moves the player, the animation follows. It ends at reach of the target, against a wall, and never carries anyone into the void.
    /// </summary>
    public sealed partial class PlayerSimulation
    {
        /// <summary>A blow asked for during a dash, or this soon after it (s), goes on with it.</summary>
        const float DashBlowWindow = 0.1f;
        /// <summary>Ground kept in front of the feet (m), and how far apart the path is looked at when the blow starts.</summary>
        const float EdgeMargin = 0.2f, LungeProbe = 0.1f;

        float _lunge, _lungeFrom, _lungeEnd, _sinceDash = 9f, _lungePlanned;
        Vector3 _lungeAt, _strikeFrom;

        bool Lunges => Kit.Weapon != null && Kit.Weapon.lunge != null && Kit.Weapon.lunge.Length > 0;

        /// <summary>This blow came out of a dash: the longer lunge, which slides on.</summary>
        public bool DashBlow { get; private set; }

        /// <summary>How far this blow carries (m).</summary>
        public float LungeLength => IsStriking ? _lunge : 0f;

        /// <summary>The place of this blow in the chain of the weapon (0 = the first): its lunge, and its gesture for the presentation.</summary>
        public int StrikeRank { get; private set; }

        /// <summary>What the lunge still covers from this time of the blow, in metres, until the blow ends (out of a dash, the slide after it is not counted). Presentation: where a foot will land.</summary>
        public Vector3 LungeLeft(float at)
        {
            if (!IsStriking || _lunge <= 0f) return Vector3.zero;
            float end = DashBlow ? Kit.Weapon.startup + Kit.Weapon.active : _lungeEnd;
            return ActionDirection * (_lunge * Mathf.Max(0f, LungeCurve(end) - LungeCurve(at)));
        }

        /// <summary>The blow is over and its recovery well begun: the legs may run again (the next action still waits for the end of the recovery).</summary>
        public bool StrikeReleased
        {
            get
            {
                if (Action != PlayerAction.StrikeRecovery || !Lunges) return false;
                var w = Kit.Weapon;
                if (_strikeBuffer > 0f || StrikeHeld && w.autoRepeat) return false; // another one follows
                return ActionTime >= w.startup + w.active + Mathf.Max(w.recovery * 0.4f, w.dashCancelRecoveryFrom) - Epsilon;
            }
        }

        /// <summary>
        /// A weapon that strikes along a line counts its reach from where the blow began: its lunge is part of it. How far the player has come
        /// since, up to the lunge of the weapon (what a dash adds, the point carries further).
        /// </summary>
        public float LungeInReach => Lunges && Kit.Weapon.lineWidth > 0f ? Mathf.Min(LungeDone, Kit.Weapon.lunge[StrikeRank % Kit.Weapon.lunge.Length]) : 0f;

        /// <summary>How far ahead the player is of where his blow began (m).</summary>
        public float LungeDone => IsStriking && Lunges ? Mathf.Max(0f, Vector3.Dot(Position - _strikeFrom, ActionDirection)) : 0f;

        float LungeCurve(float t)
        {
            float left = 1f - Mathf.Clamp01((t - _lungeFrom) / Mathf.Max(_lungeEnd - _lungeFrom, Epsilon));
            return 1f - left * left;
        }

        /// <summary>The blow starts: how far it will carry, with what stands in the way now.</summary>
        void PlanLunge()
        {
            _lunge = 0f;
            _strikeFrom = Position;
            _lungePlanned = 0f;
            DashBlow = false;
            StrikeRank = 0;
            if (!Lunges) return;
            var w = Kit.Weapon;
            int rank = StrikeChain > 0 && _sinceLastStrike + w.startup < Mathf.Max(Tuning.strikeChainWindow, w.startup + w.active + w.recovery + 0.4f) ? StrikeChain : 0;
            StrikeRank = rank % w.lunge.Length;
            float far = w.lunge[StrikeRank];
            DashBlow = _sinceDash <= DashBlowWindow + Epsilon;
            _lungeFrom = DashBlow ? 0f : w.startup * w.lungeFrom;
            _lungeEnd = w.startup + w.active + (DashBlow ? w.recovery * 0.6f : 0f);
            if (DashBlow) far = Mathf.Min(far + Tuning.dashBlowLunge, Mathf.Max(far, Tuning.dashExitSpeed * 0.55f * _lungeEnd)); // never faster than the dash it comes from
            if (w.autoRepeat && Vector3.Dot(MoveVelocity, ActionDirection) < -1f) far = 0f; // held while backing away: no jerk forward at each blow
            if (_lungeFrom <= 0f) MoveVelocity *= w.moveSpeedFactor; // the lunge takes the speed of the run
            _lunge = FreeWay(Mathf.Min(far * Statuses.SpeedMultiplier * (1f - GroundSlow), RoomToTarget()));
        }

        /// <summary>How far it may go before the nearest enemy ahead is where the blow lands best.</summary>
        float RoomToTarget()
        {
            var w = Kit.Weapon;
            float room = float.MaxValue;
            float reach = w.kind == WeaponKind.Melee ? Kit.Stats(Carrier.Strike).Get(StatIds.StrikeRange, AugTag.MELEE) : 0f;
            reach = w.lineWidth > 0f ? reach - w.lunge[0] : reach * 0.7f; // the spear: where its point is at the end of the lunge
            for (int i = 0; i < _world.Players.Count; i++)
            {
                var other = _world.Players[i];
                if (other == this || other.IsRemoved || other.State != PlayerLifeState.Alive) continue;
                Vector3 to = Planar(other.Position - Position);
                float along = Vector3.Dot(to, ActionDirection);
                if (along <= 0f || (to - ActionDirection * along).magnitude > Tuning.bodyRadius + other.HitRadius) continue;
                room = Mathf.Min(room, along - Mathf.Max(reach, Tuning.bodyRadius + other.HitRadius + 0.1f));
            }
            return Mathf.Max(0f, room);
        }

        /// <summary>The part of a straight way ahead without wall nor void.</summary>
        float FreeWay(float far)
        {
            var terrain = _world.Terrain;
            for (float d = LungeProbe; d < far + LungeProbe; d += LungeProbe)
            {
                float at = Mathf.Min(d, far);
                Vector3 p = Position + ActionDirection * (at + EdgeMargin), body = Position + ActionDirection * (at + Tuning.bodyRadius);
                if (!GroundAt(p) || terrain != null && terrain.IsBlockedAt(body.x, body.z, Position.y + Tuning.stepHeight, Position.y + Tuning.bodyHeight, out _)) return Mathf.Max(0f, at - LungeProbe);
            }
            return far;
        }

        bool GroundAt(Vector3 p) => _world.Terrain != null ? _world.Terrain.TryGetGroundHeight(p.x, p.z, out _) : _world.Ground == null || _world.Ground.HasGround(p);

        /// <summary>Share of the walking speed left to the stick: a small influence in the blow, all of it once the legs are free.</summary>
        float StrikeSpeedShare => StrikeReleased ? 1f : Kit.Weapon.moveSpeedFactor;

        /// <summary>The step of the player's own movement with that of the lunge, kept on the ground while he strikes.</summary>
        Vector3 WithLunge(Vector3 step, float dt)
        {
            _sinceDash += dt; // not called during a dash, which sets it back when it ends
            if (!IsStriking || !Lunges) return step;
            // stopped by something that was not there when the blow started
            if (_lungePlanned > 0.01f && Vector3.Dot(Position - _lungeAt, ActionDirection) < _lungePlanned * 0.3f) _lunge = 0f;
            float ahead = _lunge * (LungeCurve(ActionTime) - LungeCurve(ActionTime - dt));
            ahead = Mathf.Min(ahead, RoomToTarget());
            Vector3 lunge = ActionDirection * ahead;
            if (GroundAt(Position)) // already over the void: the usual rules
            {
                if (ahead > 0f && !GroundAt(Position + lunge + ActionDirection * EdgeMargin)) { lunge = Vector3.zero; ahead = 0f; _lunge = 0f; }
                Vector3 all = Planar(step + lunge);
                if (all.sqrMagnitude > 0f && !GroundAt(Position + all + all.normalized * EdgeMargin)) { if (!StrikeReleased) step = Vector3.zero; } // once the legs are free, walking off is his own choice
            }
            _lungeAt = Position;
            _lungePlanned = ahead;
            return step + lunge;
        }
    }
}
