using System.Collections.Generic;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    public enum PlayerLifeState
    {
        Alive = 0,
        /// <summary>Left the ground longer than the coyote time: no control, dies below fallDeathDepth.</summary>
        Falling = 1,
        Dead = 2,
    }

    public enum PlayerAction
    {
        None = 0,
        StrikeStartup = 1,
        StrikeActive = 2,
        StrikeRecovery = 3,
        Dash = 4,
    }

    /// <summary>What a hit applies to its target.</summary>
    public struct HitInfo
    {
        public int AttackerId;
        public int SubjectId;
        public AugTag Tags;
        public int Generation;
        public float Damage;
        /// <summary>Knockback speed before the target's growing multiplier (m/s).</summary>
        public float Knockback;
        public Vector3 Direction;
    }

    /// <summary>
    /// One player, pure simulation, stepped at a fixed rate by GameplayWorld. Deterministic: same commands,
    /// same dt, same state. Moddable values are read from the StatSheet (never fields), triggers go through
    /// the AugmentationLoadout, presentation only sees GameplayEvents.
    /// </summary>
    public sealed class PlayerSimulation
    {
        const float Epsilon = 1e-5f;

        readonly GameplayWorld _world;
        readonly List<int> _strikeHits = new List<int>();
        float _strikeBuffer;
        float _spellBuffer;
        float _dashBuffer;
        float _fallStartY;
        float _fallSpeed;

        public int Id { get; }
        public PlayerTuning Tuning { get; }
        public StatSheet Stats { get; }
        public AugmentationLoadout Loadout { get; }

        public PlayerLifeState State { get; private set; }
        public Vector3 Position { get; private set; }
        /// <summary>Position at the start of the last Step (equal to Position after Teleport / Respawn). Presentation interpolates between the two.</summary>
        public Vector3 PreviousPosition { get; private set; }
        /// <summary>True once removed from the world (RemovePlayer): the id is never reused, the player is ignored by everything.</summary>
        public bool IsRemoved { get; internal set; }
        /// <summary>Velocity driven by the stick (acceleration / braking).</summary>
        public Vector3 MoveVelocity { get; private set; }
        /// <summary>Velocity received from hits, decays at knockbackDeceleration.</summary>
        public Vector3 KnockbackVelocity { get; private set; }
        /// <summary>Instant facing (GDD §9.1: rotation is instant, smoothing is visual).</summary>
        public Vector3 Facing { get; private set; } = Vector3.forward;
        /// <summary>Current aim direction (free aim or facing with aim assist).</summary>
        public Vector3 Aim { get; private set; } = Vector3.forward;
        /// <summary>True when the command's aim (right stick / mouse) was past the dead zone on the last Step.</summary>
        public bool AimActive { get; private set; }
        /// <summary>
        /// Where the model should look. Rule: the locked strike direction during a strike, else the manual aim
        /// while the aim is active, else Facing (movement direction).
        /// </summary>
        public Vector3 LookDirection
        {
            get
            {
                if (IsStriking && ActionDirection.sqrMagnitude > Epsilon) return ActionDirection;
                if (AimActive) return Aim;
                return Facing;
            }
        }
        public float Health { get; private set; }

        public PlayerAction Action { get; private set; }
        public float ActionTime { get; private set; }
        /// <summary>Strike direction or dash direction, locked when the action starts.</summary>
        public Vector3 ActionDirection { get; private set; }
        public int CurrentStrikeId { get; private set; }

        public float SpellCooldownRemaining { get; private set; }
        public float DashCooldownRemaining { get; private set; }
        public float InvulnerableRemaining { get; private set; }
        public bool IsInvulnerable => InvulnerableRemaining > 0f;
        /// <summary>Seconds without ground under the feet (coyote time).</summary>
        public float TimeOffGround { get; private set; }
        public int LastAttackerId { get; private set; } = -1;

        public float MaxHealth => Stats.Get(StatIds.MaxHealth);
        /// <summary>GDD §2.3: 1 + (health lost / 100) x 1.2.</summary>
        public float KnockbackMultiplier => 1f + Mathf.Max(0f, MaxHealth - Health) / 100f * Tuning.knockbackGrowth;
        public float DashSpeed => Stats.Get(StatIds.DashDistance, AugTag.DASH) / Tuning.dashDuration;
        public bool IsStriking => Action == PlayerAction.StrikeStartup || Action == PlayerAction.StrikeActive || Action == PlayerAction.StrikeRecovery;

        internal PlayerSimulation(int id, PlayerTuning tuning, Vector3 position, GameplayWorld world, ResolutionOrder order)
        {
            Id = id;
            Tuning = tuning;
            _world = world;
            Stats = new StatSheet(order);
            tuning.ApplyBaseStats(Stats);
            Loadout = new AugmentationLoadout(id, Stats, world, world.AugmentationEvents);
            Position = position;
            PreviousPosition = position;
            Health = MaxHealth;
        }

        /// <summary>Moves the player without simulating (spawn, round start). No interpolated slide: the previous position follows.</summary>
        public void Teleport(Vector3 position)
        {
            Position = position;
            PreviousPosition = position;
            TimeOffGround = 0f;
        }

        /// <summary>
        /// Back to life at <paramref name="position"/>: full health, no action, timers, velocities, last attacker and
        /// falling state cleared. The loadout (augmentations) is kept. False if the player was removed.
        /// </summary>
        public bool Respawn(Vector3 position)
        {
            if (IsRemoved) return false;
            State = PlayerLifeState.Alive;
            Health = MaxHealth;
            Action = PlayerAction.None;
            ActionTime = 0f;
            ActionDirection = Vector3.zero;
            MoveVelocity = Vector3.zero;
            KnockbackVelocity = Vector3.zero;
            SpellCooldownRemaining = 0f;
            DashCooldownRemaining = 0f;
            InvulnerableRemaining = 0f;
            TimeOffGround = 0f;
            LastAttackerId = -1;
            AimActive = false;
            _strikeBuffer = 0f;
            _spellBuffer = 0f;
            _dashBuffer = 0f;
            _fallSpeed = 0f;
            _strikeHits.Clear();
            Teleport(position);
            _fallStartY = position.y;
            return true;
        }

        /// <summary>Same as Respawn: start of a round.</summary>
        public bool ResetForRound(Vector3 position) => Respawn(position);

        /// <summary>Called by the world: out of the game for good, without a death event.</summary>
        internal void MarkRemoved()
        {
            IsRemoved = true;
            State = PlayerLifeState.Dead;
            Action = PlayerAction.None;
            MoveVelocity = Vector3.zero;
            KnockbackVelocity = Vector3.zero;
        }

        internal void Step(in PlayerCommand command, float dt)
        {
            PreviousPosition = Position;
            if (State == PlayerLifeState.Dead) return;
            if (State == PlayerLifeState.Falling)
            {
                StepFalling(dt);
                return;
            }

            // Timers first, then this step's presses (buffered for inputBuffer seconds).
            SpellCooldownRemaining = Mathf.Max(0f, SpellCooldownRemaining - dt);
            DashCooldownRemaining = Mathf.Max(0f, DashCooldownRemaining - dt);
            InvulnerableRemaining = Mathf.Max(0f, InvulnerableRemaining - dt);
            _strikeBuffer -= dt;
            _spellBuffer -= dt;
            _dashBuffer -= dt;
            float window = Mathf.Max(Tuning.inputBuffer, Epsilon);
            if (command.Strike) _strikeBuffer = window;
            if (command.Spell) _spellBuffer = window;
            if (command.Dash) _dashBuffer = window;

            Vector3 move = ApplyDeadZone(command.Move);
            if (move.sqrMagnitude > 0f) Facing = move.normalized;
            AimActive = command.Aim.magnitude > Tuning.stickDeadZone;
            Aim = ComputeAim(command.Aim);

            TryStartBufferedAction(move);

            Vector3 displacement;
            if (Action == PlayerAction.Dash)
            {
                float slice = Mathf.Min(dt, Mathf.Max(0f, Tuning.dashDuration - ActionTime));
                float speed = DashSpeed;
                displacement = ActionDirection * (speed * slice);
                ActionTime += dt;
                if (ActionTime >= Tuning.dashDuration - Epsilon)
                {
                    Action = PlayerAction.None;
                    ActionTime = 0f;
                    MoveVelocity = ActionDirection * Mathf.Min(speed, Stats.Get(StatIds.MoveSpeed));
                }
            }
            else
            {
                AdvanceStrike(dt);
                float maxSpeed = Stats.Get(StatIds.MoveSpeed);
                if (IsStriking) maxSpeed *= Tuning.strikeMoveSpeedFactor;
                Vector3 target = move * maxSpeed;
                float baseSpeed = Mathf.Max(Stats.Get(StatIds.MoveSpeed), Epsilon);
                float rate = move.sqrMagnitude > 0f
                    ? baseSpeed / Tuning.accelerationTime
                    : baseSpeed / Tuning.decelerationTime;
                MoveVelocity = Vector3.MoveTowards(MoveVelocity, target, rate * dt);
                displacement = MoveVelocity * dt;
            }

            displacement += KnockbackVelocity * dt;
            KnockbackVelocity = Vector3.MoveTowards(KnockbackVelocity, Vector3.zero, Tuning.knockbackDeceleration * dt);
            Position += new Vector3(displacement.x, 0f, displacement.z);

            if (_world.Ground == null || _world.Ground.HasGround(Position)) TimeOffGround = 0f;
            else
            {
                TimeOffGround += dt;
                if (TimeOffGround > Tuning.coyoteTime + Epsilon) StartFalling();
            }
        }

        /// <summary>Applies damage and growing knockback. False if dead, falling or invulnerable (dash i-frames).</summary>
        public bool ReceiveHit(in HitInfo hit)
        {
            if (State != PlayerLifeState.Alive || IsInvulnerable) return false;
            Health = Mathf.Max(0f, Health - hit.Damage);
            if (hit.AttackerId != Id) LastAttackerId = hit.AttackerId;
            Vector3 dir = Planar(hit.Direction);
            dir = dir.sqrMagnitude > Epsilon ? dir.normalized : -Facing;
            // Multiplier computed after the damage (the blow that brings you low sends you far).
            KnockbackVelocity = dir * (hit.Knockback * KnockbackMultiplier * Stats.Get(StatIds.KnockbackTaken));
            return true;
        }

        internal bool HasStrikeHit(int targetId) => _strikeHits.Contains(targetId);

        internal void RegisterStrikeHit(int targetId) => _strikeHits.Add(targetId);

        internal void Die(DeathCause cause, int killerId, AugTag killTags)
        {
            if (State == PlayerLifeState.Dead) return;
            State = PlayerLifeState.Dead;
            Action = PlayerAction.None;
            MoveVelocity = Vector3.zero;
            KnockbackVelocity = Vector3.zero;
            if (cause == DeathCause.Health) Health = 0f;
            _world.Emit(new GameplayEvent(GameplayEventKind.Death, Id, killerId, Id, killTags, Position, Facing, 0f, cause));
            var args = new TriggerArgs { SubjectTags = killTags, SubjectId = Id, TargetId = Id, Position = Position, Direction = Facing };
            Loadout.Dispatch(TriggerKind.OnDeath, args);
            var killer = killerId != Id ? _world.GetPlayer(killerId) : null;
            if (killer != null) killer.Loadout.Dispatch(TriggerKind.OnKill, args);
        }

        void TryStartBufferedAction(Vector3 move)
        {
            if (Action != PlayerAction.None) return;
            if (_dashBuffer > 0f && DashCooldownRemaining <= 0f) StartDash(move);
            else if (_strikeBuffer > 0f) StartStrike();
            else if (_spellBuffer > 0f && SpellCooldownRemaining <= 0f) CastSpell();
        }

        void StartDash(Vector3 move)
        {
            _dashBuffer = 0f;
            Action = PlayerAction.Dash;
            ActionTime = 0f;
            ActionDirection = move.sqrMagnitude > 0f ? move.normalized : Facing;
            DashCooldownRemaining = Stats.Get(StatIds.DashCooldown, AugTag.DASH);
            InvulnerableRemaining = Stats.Get(StatIds.DashInvulnerability, AugTag.DASH);
            _world.Emit(new GameplayEvent(GameplayEventKind.Dash, Id, -1, Id, AugTag.DASH, Position, ActionDirection));
            Loadout.Dispatch(TriggerKind.OnDash, new TriggerArgs
            {
                SubjectTags = AugTag.DASH, SubjectId = Id, TargetId = -1, Position = Position, Direction = ActionDirection,
            });
        }

        void StartStrike()
        {
            _strikeBuffer = 0f;
            Action = PlayerAction.StrikeStartup;
            ActionTime = 0f;
            ActionDirection = Aim;
            CurrentStrikeId = _world.NextObjectId();
            _strikeHits.Clear();
            _world.Emit(new GameplayEvent(GameplayEventKind.Strike, Id, -1, CurrentStrikeId, AugTag.MELEE, Position, ActionDirection));
        }

        void CastSpell()
        {
            _spellBuffer = 0f;
            const AugTag tags = AugTag.PROJ;
            SpellCooldownRemaining = Stats.Get(StatIds.SpellCooldown, tags);
            float speed = Stats.Get(StatIds.SpellSpeed, tags);
            var projectile = _world.CreateProjectile(Id, Position, Aim, tags, 0,
                Stats.Get(StatIds.SpellDamage, tags),
                speed,
                Stats.Get(StatIds.SpellRadius, tags),
                Stats.Get(StatIds.SpellKnockback, tags) * Stats.Get(StatIds.Knockback, tags),
                Stats.Get(StatIds.SpellRange, tags));
            _world.Emit(new GameplayEvent(GameplayEventKind.Cast, Id, -1, projectile.Id, tags, Position, Aim));
            Loadout.Dispatch(TriggerKind.OnCast, new TriggerArgs
            {
                SubjectTags = tags, SubjectId = projectile.Id, TargetId = -1, Generation = 0, Position = Position, Direction = Aim,
            });
        }

        void AdvanceStrike(float dt)
        {
            if (!IsStriking) return;
            ActionTime += dt;
            float activeEnd = Tuning.strikeStartup + Tuning.strikeActive;
            if (ActionTime >= activeEnd + Tuning.strikeRecovery - Epsilon)
            {
                Action = PlayerAction.None;
                ActionTime = 0f;
            }
            else if (ActionTime >= activeEnd - Epsilon) Action = PlayerAction.StrikeRecovery;
            else if (ActionTime >= Tuning.strikeStartup - Epsilon) Action = PlayerAction.StrikeActive;
        }

        void StartFalling()
        {
            State = PlayerLifeState.Falling;
            Action = PlayerAction.None;
            ActionTime = 0f;
            _fallStartY = Position.y;
            _fallSpeed = 0f;
            _world.Emit(new GameplayEvent(GameplayEventKind.Fall, Id, LastAttackerId, Id, AugTag.None, Position, Facing));
        }

        void StepFalling(float dt)
        {
            _fallSpeed += Tuning.fallGravity * dt;
            Vector3 horizontal = (MoveVelocity + KnockbackVelocity) * dt;
            KnockbackVelocity = Vector3.MoveTowards(KnockbackVelocity, Vector3.zero, Tuning.knockbackDeceleration * dt);
            Position += new Vector3(horizontal.x, -_fallSpeed * dt, horizontal.z);
            if (_fallStartY - Position.y >= Tuning.fallDeathDepth) Die(DeathCause.Fall, LastAttackerId, AugTag.None);
        }

        Vector3 ComputeAim(Vector2 rawAim)
        {
            if (rawAim.magnitude > Tuning.stickDeadZone) return PlayerCommand.ToWorld(rawAim).normalized;
            return _world.AssistAim(this, Facing);
        }

        /// <summary>Radial dead zone, rescaled so the output still reaches 1.</summary>
        Vector3 ApplyDeadZone(Vector2 raw)
        {
            float magnitude = raw.magnitude;
            float dz = Tuning.stickDeadZone;
            if (magnitude <= dz || magnitude < Epsilon) return Vector3.zero;
            float scaled = Mathf.Min(1f, (magnitude - dz) / (1f - dz));
            return PlayerCommand.ToWorld(raw / magnitude * scaled);
        }

        internal static Vector3 Planar(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
