using System.Collections.Generic;
using CanapRena.Core;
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
        Parry = 5,
        /// <summary>A parry that caught nothing: no action until it ends.</summary>
        ParryRecovery = 6,
    }

    /// <summary>What a hit applies to its target.</summary>
    public struct HitInfo
    {
        public int AttackerId;
        public int SubjectId;
        public AugTag Tags;
        public Carrier Carrier;
        public int Generation;
        public float Damage;
        /// <summary>Knockback speed before the target's growing multiplier (m/s).</summary>
        public float Knockback;
        public Vector3 Direction;
        /// <summary>A blow of the weapon: base damage (back and tip included, cards not) for the gauge of the target. 0 = fills nothing.</summary>
        public float Gauge;
        /// <summary>The attack it belongs to: one attack fills the gauge of a target once.</summary>
        public int AttackId;
        /// <summary>The cast this hit belongs to: one cast takes at most PlayerTuning.maxDamagePerLaunch from one person (0 = not counted).</summary>
        public int LaunchId;
    }

    /// <summary>
    /// One player, pure simulation, stepped at a fixed rate by GameplayWorld. Deterministic: same commands,
    /// same dt, same state. Moddable values are read from the StatSheet (never fields), triggers go through
    /// the AugmentationLoadout, presentation only sees GameplayEvents.
    /// </summary>
    public sealed partial class PlayerSimulation
    {
        const float Epsilon = 1e-5f;

        readonly GameplayWorld _world;
        readonly List<int> _strikeHits = new List<int>();
        float _strikeBuffer;
        readonly float[] _spellBuffers = new float[Carriers.SpellSlots];
        readonly float[] _spellCooldowns = new float[Carriers.SpellSlots];
        float _parryBuffer;
        Carrier _lastHitCarrier;
        float _dashBuffer;
        float _fallStartY;
        float _fallSpeed;
        float _dropSpeed;
        bool _strikeActiveFired;
        float _forcedDashDelay;
        bool _forcedDashPending;
        float _sinceLastStrike = 999f;
        bool _dashEnded;
        bool _blinking;
        WeaponDefinition _ammoWeapon;
        float _charge;
        int _blockedSteps;
        float _stepDt = 0.02f;
        int _dashSpent;
        int _seenDashCharges = -1;
        float _lastRefusedAt = -10f;
        readonly bool[] _spellWasCooling = new bool[Carriers.SpellSlots];
        readonly float[] _spellTotal = new float[Carriers.SpellSlots];
        float _shield;

        public int Id { get; }
        /// <summary>Statuses on this player (burn, frost...): data, read by presentation for their visuals.</summary>
        public StatusSet Statuses { get; } = new StatusSet();
        public PlayerTuning Tuning { get; }
        public StatSheet Stats { get; }
        public AugmentationLoadout Loadout { get; }

        public PlayerLifeState State { get; private set; }
        public Vector3 Position { get; private set; }
        /// <summary>Where the current or last dash began.</summary>
        public Vector3 DashStart { get; private set; }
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
        /// Where the model should look. Rule: the strike direction during a strike (a bow being drawn follows the aim), else the manual aim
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
        /// <summary>Share of the walking speed lost to the ground under the feet (frost band), 0 = none. Set by the world at every step; never a mark, never added up.</summary>
        public float GroundSlow { get; internal set; }
        /// <summary>Strike direction or dash direction, locked when the action starts. A bow follows the aim while it is drawn: locked when the arrow leaves.</summary>
        public Vector3 ActionDirection { get; private set; }
        public int CurrentStrikeId { get; private set; }

        /// <summary>Recharge of the first spell (slot 0).</summary>
        public float SpellCooldownRemaining => _spellCooldowns[0];
        public float SpellCooldown(int slot) => slot >= 0 && slot < Carriers.SpellSlots ? _spellCooldowns[slot] : 0f;
        /// <summary>Length of the recharge the spell of this slot started with (0 before its first cast); read by the HUD to fill its notch.</summary>
        public float SpellCooldownTotal(int slot) => slot >= 0 && slot < Carriers.SpellSlots ? _spellTotal[slot] : 0f;
        /// <summary>Counts the presses refused for a recharge (HUD: the spell icon shows for 0.6 s). LastRefused: 0 = dash, 1 to 4 = spell slot + 1.</summary>
        public int RefusedCount { get; private set; }
        public int LastRefused { get; private set; }
        /// <summary>Weapon, spells and the cards of each carrier.</summary>
        public PlayerKit Kit { get; }
        public float ParryCooldownRemaining { get; private set; }
        public bool IsParrying => State == PlayerLifeState.Alive && Action == PlayerAction.Parry;
        /// <summary>Bolts left (crossbow); -1 when the weapon has no ammunition.</summary>
        /// <summary>Seconds of hit-stop left: this player does not move (timers and inputs go on).</summary>
        public float FreezeRemaining { get; private set; }
        readonly List<Vector2> _freezes = new List<Vector2>(4); // x = world clock when granted, y = amount

        /// <summary>Grants hit-stop within the sliding budget. Returns what was really granted.</summary>
        public float Freeze(float seconds, float clock)
        {
            if (seconds <= 0f || !CanBeFrozen()) return 0f;
            float used = 0f;
            for (int i = _freezes.Count - 1; i >= 0; i--)
            {
                if (clock - _freezes[i].x >= Tuning.hitStopWindow - Epsilon) _freezes.RemoveAt(i);
                else used += _freezes[i].y;
            }
            float granted = Mathf.Min(seconds, Mathf.Max(0f, Tuning.hitStopBudget - used));
            if (granted <= Epsilon) return 0f;
            _freezes.Add(new Vector2(clock, granted));
            FreezeRemaining += granted;
            return granted;
        }

        /// <summary>No stop while dashing, protected, frozen, falling, dead, nor for a heavy sword swinging (it must not be pushed).</summary>
        bool CanBeFrozen()
        {
            if (State != PlayerLifeState.Alive || Action == PlayerAction.Dash) return false;
            if (ShieldRemaining > 0f || InvulnerableRemaining > 0f || Statuses.IsLocked) return false;
            bool braced = Kit.Weapon != null && Kit.Weapon.uninterruptible && (Action == PlayerAction.StrikeStartup || Action == PlayerAction.StrikeActive);
            return !braced;
        }

        public int Ammo { get; private set; } = -1;
        public float ReloadRemaining { get; private set; }
        /// <summary>Seconds the bow has been drawn beyond its startup.</summary>
        public float BowCharge => _charge;
        public bool StrikeHeld { get; private set; }
        /// <summary>Seconds the weapon button has been down (0 when up).</summary>
        public float StrikeHeldTime { get; private set; }
        public int SpellsHeld { get; private set; }
        public float DashCooldownRemaining { get; private set; }
        /// <summary>Dashes available now (several with AUG_DASH_DOUBLE); DashCooldownRemaining is the recharge of the next one.</summary>
        public int DashChargesLeft => Mathf.Max(0, MaxDashCharges - _dashSpent);
        public int MaxDashCharges => Mathf.Max(1, Mathf.RoundToInt(Kit.Stats(Carrier.Dash).Get(StatIds.DashCharges, AugTag.DASH)));
        /// <summary>Damage the shield can still absorb (AUG_DASH_GUARD), 0 = none.</summary>
        public float Shield => ShieldRemaining > 0f ? _shield : 0f;
        public float ShieldRemaining { get; private set; }
        public float InvulnerableRemaining { get; private set; }
        public bool IsInvulnerable => InvulnerableRemaining > 0f;
        /// <summary>Seconds without ground under the feet (coyote time).</summary>
        public float TimeOffGround { get; private set; }
        public int LastAttackerId { get; private set; } = -1;
        /// <summary>Order of death in the match (world counter, -1 while alive): tells who died first, even within one step.</summary>
        public int DeathStamp { get; private set; } = -1;

        /// <summary>Radius at which strikes, spells and explosions touch this player: body radius x HitboxScale stat (MAL_BIGHEAD). Terrain collisions keep the body radius.</summary>
        public float HitRadius => Tuning.bodyRadius * Mathf.Max(Stats.Get(StatIds.HitboxScale), 0.01f) * MorphScale;
        /// <summary>Base spells cast so far (drives MAL_WOBBLY: one cast out of N).</summary>
        public int SpellsCast { get; private set; }
        /// <summary>Strikes chained so far (AUG_MELEE_THIRD): +1 per strike less than Tuning.strikeChainWindow after the previous, else back to 1. 0 = none since the last respawn.</summary>
        public int StrikeChain { get; private set; }
        public float MaxHealth => Stats.Get(StatIds.MaxHealth);
        /// <summary>GDD §2.3: 1 + (health lost / 100) x 1.2.</summary>
        public float KnockbackMultiplier => 1f + Mathf.Max(0f, MaxHealth - Health) / 100f * Tuning.knockbackGrowth;
        public float DashSpeed => DashReach / Tuning.dashDuration;
        public bool IsStriking => Action == PlayerAction.StrikeStartup || Action == PlayerAction.StrikeActive || Action == PlayerAction.StrikeRecovery;

        /// <summary>Seconds left of the daze after a parried blow: no action, no step. Not a freeze: no ice, no mark, blows and pushes as usual.</summary>
        public float StunRemaining { get; private set; }
        public bool IsStunned => StunRemaining > 0f;
        float _stunImmune;

        /// <summary>False while dazed or just after, dead or in a block of ice.</summary>
        public bool Stun(float seconds, float immunity)
        {
            if (State != PlayerLifeState.Alive || seconds <= 0f || IsStunned || _stunImmune > 0f || IceBlock) return false;
            StunRemaining = seconds;
            _stunImmune = seconds + immunity;
            CancelDashOnLock();
            DropActions();
            MoveVelocity = Vector3.zero;
            _world.StopJet(Id);
            return true;
        }

        internal PlayerSimulation(int id, PlayerTuning tuning, Vector3 position, GameplayWorld world, ResolutionOrder order)
        {
            Id = id;
            Tuning = tuning;
            _world = world;
            Stats = new StatSheet(order);
            tuning.ApplyBaseStats(Stats);
            Loadout = new AugmentationLoadout(id, Stats, world, world.AugmentationEvents);
            Kit = new PlayerKit(this, world, world.AugmentationEvents);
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
            _reprieveUsed = false;
            Action = PlayerAction.None;
            ActionTime = 0f;
            ActionDirection = Vector3.zero;
            MoveVelocity = Vector3.zero;
            KnockbackVelocity = Vector3.zero;
            System.Array.Clear(_spellCooldowns, 0, _spellCooldowns.Length);
            System.Array.Clear(_spellBuffers, 0, _spellBuffers.Length);
            ParryCooldownRemaining = 0f;
            _parryBuffer = 0f;
            StrikeHeld = false;
            _ammoWeapon = null;
            _charge = 0f;
            StrikeHeldTime = 0f;
            GroundSlow = 0f;
            SpellsHeld = 0;
            DashCooldownRemaining = 0f;
            _dashSpent = 0;
            _seenDashCharges = -1;
            System.Array.Clear(_spellWasCooling, 0, _spellWasCooling.Length);
            _blinking = false;
            _shield = 0f;
            ShieldRemaining = 0f;
            InvulnerableRemaining = 0f;
            TimeOffGround = 0f;
            LastAttackerId = -1;
            DeathStamp = -1;
            AimActive = false;
            _strikeBuffer = 0f;
            _dashBuffer = 0f;
            _fallSpeed = 0f;
            _dropSpeed = 0f;
            _strikeHits.Clear();
            _strikeActiveFired = false;
            StrikeChain = 0;
            _sinceLastStrike = 999f;
            Statuses.Clear();
            ClearPassives();
            _dashEnded = false;
            _forcedDashPending = false;
            StunRemaining = _stunImmune = 0f;
            Teleport(position);
            _fallStartY = position.y;
            return true;
        }

        /// <summary>Same as Respawn: start of a round. Facing and Aim are kept.</summary>
        public bool ResetForRound(Vector3 position) => Respawn(position);

        /// <summary>
        /// Start of a round looking toward <paramref name="facing"/> (planar, normalized here; zero = kept): sets Facing and Aim
        /// so the player does not reappear turned the way it died.
        /// </summary>
        public bool ResetForRound(Vector3 position, Vector3 facing)
        {
            if (!Respawn(position)) return false;
            Vector3 f = Planar(facing);
            if (f.sqrMagnitude > Epsilon * Epsilon)
            {
                Facing = f.normalized;
                Aim = Facing;
            }
            return true;
        }

        /// <summary>Called by the world to push the player out of another one: planar move through the terrain collision (never into a wall). No velocity change.</summary>
        internal void Nudge(float dx, float dz)
        {
            var terrain = _world.Terrain;
            Vector3 move = HoldAtMirrors(new Vector3(dx, 0f, dz), 0f);
            if (terrain != null) MoveOnTerrain(terrain, move, 0f);
            else Position += move;
        }

        /// <summary>Called by the world: out of the game for good, without a death event.</summary>
        internal void MarkRemoved()
        {
            IsRemoved = true;
            State = PlayerLifeState.Dead;
            Action = PlayerAction.None;
            MoveVelocity = Vector3.zero;
            KnockbackVelocity = Vector3.zero;
        }

        internal void Step(in PlayerCommand rawCommand, float dt)
        {
            PreviousPosition = Position;
            if (State == PlayerLifeState.Dead) return;
            if (State == PlayerLifeState.Falling)
            {
                StepFalling(dt);
                return;
            }

            // Statuses first: damage over time may kill, a lock (freeze) takes the commands away.
            if (_world.HazardsEnabled) StepStatuses(dt);
            StepPassives(dt);
            if (State != PlayerLifeState.Alive) return;
            StunRemaining = Mathf.Max(0f, StunRemaining - dt);
            _stunImmune = Mathf.Max(0f, _stunImmune - dt);
            PlayerCommand command = Statuses.IsLocked || IsStunned ? default : rawCommand;
            if (Statuses.IsLocked) CancelDashOnLock();

            // Timers first, then this step's presses (buffered for inputBuffer seconds).
            for (int i = 0; i < Carriers.SpellSlots; i++)
            {
                _spellCooldowns[i] = Mathf.Max(0f, _spellCooldowns[i] - dt);
                _spellBuffers[i] -= dt;
            }
            ParryCooldownRemaining = Mathf.Max(0f, ParryCooldownRemaining - dt);
            StepAmmo(dt);
            _parryBuffer -= dt;
            DashCooldownRemaining = Mathf.Max(0f, DashCooldownRemaining - dt);
            if (DashCooldownRemaining <= 0f && _dashSpent > 0)
            {
                _dashSpent--;
                if (_dashSpent > 0) DashCooldownRemaining = Kit.Stats(Carrier.Dash).Get(StatIds.DashCooldown, AugTag.DASH);
            }
            ShieldRemaining = Mathf.Max(0f, ShieldRemaining - dt);
            InvulnerableRemaining = Mathf.Max(0f, InvulnerableRemaining - dt);
            _sinceLastStrike += dt;
            _strikeBuffer -= dt;
            _dashBuffer -= dt;
            float window = Mathf.Max(Tuning.inputBuffer, Epsilon);
            if (command.Strike) _strikeBuffer = window;
            int recast = 0; // slots whose spell is out and answers its button again
            for (int i = 0; i < Carriers.SpellSlots; i++) if (command.SpellPressed(i))
            {
                if (_world.CanRecast(this, i)) { recast |= 1 << i; _spellBuffers[i] = 0f; }
                else _spellBuffers[i] = window;
            }
            if (command.Parry) _parryBuffer = window;
            StrikeHeld = command.StrikeHeld;
            StrikeHeldTime = StrikeHeld ? StrikeHeldTime + dt : 0f;
            SpellsHeld = command.SpellsHeld;
            StepParry(dt);
            if (command.Dash) _dashBuffer = window;
            StepReadiness(in command, recast);

            Vector3 move = ApplyDeadZone(command.Move);
            if (move.sqrMagnitude > 0f) Facing = move.normalized;
            AimActive = command.Aim.magnitude > Tuning.stickDeadZone;
            Aim = ComputeAim(command.Aim);
            for (int i = 0; recast != 0 && i < Carriers.SpellSlots; i++) if ((recast & 1 << i) != 0) _world.RecastSlot(this, i);

            // Hit-stop (FEEL §3): only the movement of the target waits, every timer goes on. A dash that is ready ends it at once.
            bool frozen = FreezeRemaining > Epsilon;
            if (frozen)
            {
                if (!CanBeFrozen() || (_dashBuffer > 0f && DashChargesLeft > 0)) { FreezeRemaining = 0f; frozen = false; }
                else FreezeRemaining = Mathf.Max(0f, FreezeRemaining - dt);
            }
            else FreezeRemaining = 0f;

            _stepDt = dt;
            StepForcedDash(move, dt);
            TryStartBufferedAction(move);

            Vector3 displacement;
            if (Action == PlayerAction.Dash)
            {
                float reach = DashReach;
                float speed = DashSpeed;
                float travelled = DashCurve(ActionTime + dt) - DashCurve(ActionTime);
                displacement = _blinking ? Vector3.zero : ActionDirection * (reach * travelled);
                _plannedDash = displacement.magnitude;
                ActionTime += dt;
                if (ActionTime >= Tuning.dashDuration - Epsilon)
                {
                    Action = PlayerAction.None;
                    _dashEnded = true;
                    _sinceDash = 0f;
                    ActionTime = 0f;
                    MoveVelocity = _blinking ? Vector3.zero : ActionDirection * (move.sqrMagnitude > 0f ? Tuning.dashExitSpeed : Mathf.Min(speed, Stats.Get(StatIds.MoveSpeed)));
                }
            }
            else
            {
                AdvanceStrike(dt);
                float maxSpeed = Stats.Get(StatIds.MoveSpeed) * (IceBlock ? GameplayWorld.IceBlockSlide : 1f);
                if (IsStriking) maxSpeed *= Kit.Weapon != null ? StrikeSpeedShare : Tuning.strikeMoveSpeedFactor;
                maxSpeed *= Statuses.SpeedMultiplier * (1f - GroundSlow) * MorphSpeedFactor * CarrySpeed;
                Vector3 target = move * maxSpeed;
                float baseSpeed = Mathf.Max(Stats.Get(StatIds.MoveSpeed), Epsilon);
                float accelScale = Mathf.Max(Stats.Get(StatIds.Acceleration), 0.01f);
                float rate = move.sqrMagnitude > 0f
                    ? baseSpeed / Tuning.accelerationTime * accelScale
                    : baseSpeed / Tuning.decelerationTime * accelScale;
                MoveVelocity = Vector3.MoveTowards(MoveVelocity, target, rate * dt);
                if (_world.TryFly(this, move, dt, out var flight)) MoveVelocity = flight;
                else if (_world.TrySurf(this, move, dt, out var ride)) MoveVelocity = ride;
                displacement = WithLunge(MoveVelocity * dt, dt);
            }

            if (frozen) displacement = Vector3.zero; // the knockback keeps its speed: it starts after the stop, same distance
            else
            {
                displacement += KnockbackVelocity * dt;
                KnockbackVelocity = Vector3.MoveTowards(KnockbackVelocity, Vector3.zero, Tuning.knockbackDeceleration * dt);
                displacement += _world.Wind * dt;
                displacement += DriftStep(dt);
            }
            bool hasGround;
            Vector3 before = Position;
            var terrain = _world.Terrain;
            displacement = HoldAtMirrors(displacement, dt);
            if (terrain != null) hasGround = MoveOnTerrain(terrain, displacement, dt);
            else
            {
                Position += new Vector3(displacement.x, 0f, displacement.z);
                hasGround = _world.Ground == null || _world.Ground.HasGround(Position);
            }

            hasGround |= Lifted;
            StepMorphBody();
            bool justDashed = _dashEnded;
            if (Action == PlayerAction.Dash || _dashEnded) StepDashWall(before, hasGround);
            if (_dashEnded)
            {
                _dashEnded = false;
                // No landing on a fall or a death in the same frame (review J2-3 point 4).
                if (State == PlayerLifeState.Alive && hasGround)
                    _world.Trigger(this, TriggerKind.OnDashEnd, Carrier.Dash, new TriggerArgs
                {
                    SubjectTags = AugTag.DASH, SubjectId = Id, TargetId = -1, Position = Position, Direction = ActionDirection,
                });
                if (State == PlayerLifeState.Alive && hasGround) _world.ContactHits(this, Carrier.Dash, AugTag.DASH, DashStart, Position, 0.9f);
                if (State == PlayerLifeState.Alive && hasGround) MorphDashEnd();
                if (State == PlayerLifeState.Alive && hasGround)
                    _world.DispatchCarrierImpact(this, Carrier.Dash, AugTag.DASH, Id, -1, Position, ActionDirection, 0f);
            }

            if (hasGround) TimeOffGround = 0f;
            else
            {
                TimeOffGround += dt;
                // A dash crosses the void to its end, then the fall is immediate (no forgiveness after it).
                if (Action == PlayerAction.Dash || _world.JetOf(Id) != null) { }
                else if (justDashed || TimeOffGround > Tuning.coyoteTime + Epsilon) StartFalling();
            }
        }

        /// <summary>A plate of ice (Miroir) is a wall for everybody: what a knockback pushes into it is absorbed, like a wall.</summary>
        Vector3 HoldAtMirrors(Vector3 displacement, float dt)
        {
            if (_world.Mirrors.Count == 0) return displacement;
            Vector3 held = _world.HoldAtMirrors(Position, displacement, Tuning.bodyRadius, dt, out var normal);
            if (normal.sqrMagnitude > 0f && Vector3.Dot(KnockbackVelocity, normal) < 0f && !TryBounce(normal.x, normal.z)) KnockbackVelocity = RemoveInto(KnockbackVelocity, normal.x, normal.z);
            return held;
        }

        /// <summary>
        /// Moves against the terrain (walls, covers, mound edges block and slide), follows the ground height (steps
        /// up at once, drops with gravity), and removes the velocity that pushed into an obstacle. True if there is
        /// ground under the new position.
        /// </summary>
        bool MoveOnTerrain(ITerrain terrain, Vector3 displacement, float dt)
        {
            float x = Position.x, z = Position.z, y = Position.y;
            float wantX = x + displacement.x, wantZ = z + displacement.z;
            TerrainCollision.Move(terrain, ref x, ref z, ref y, displacement.x, displacement.z,
                Tuning.bodyRadius, Tuning.stepHeight, Tuning.bodyHeight);

            // The correction (what the obstacle took back) points along the obstacle's normal: a knockback going into
            // it is absorbed (no sliding "through" it later). The stick velocity is left alone on purpose: it follows
            // the stick exactly, so walking along a wall loses no speed (MoveTowards would lag on the tangent otherwise).
            float cx = x - wantX, cz = z - wantZ;
            float correction = Mathf.Sqrt(cx * cx + cz * cz);
            if (correction > 1e-5f && !TryBounce(cx / correction, cz / correction))
                KnockbackVelocity = RemoveInto(KnockbackVelocity, cx / correction, cz / correction);

            bool hasGround = terrain.TryGetGroundHeight(x, z, out float ground);
            if (!hasGround) _dropSpeed = 0f;
            else
            {
                // Ground within stepHeight below the feet (ramp down, one step down): stick to it. Lower ground: gravity.
                if (ground >= y || y - ground < Tuning.stepHeight) { y = ground; _dropSpeed = 0f; }
                else
                {
                    _dropSpeed += Tuning.fallGravity * dt;
                    y = Mathf.Max(ground, y - _dropSpeed * dt);
                }
            }
            // sliding off a block never takes the body to the other side of a plate
            if (_world.Mirrors.Count > 0 && _world.CrossesMirror(Position, new Vector3(x, Position.y, z), Tuning.bodyRadius)) return true;
            Position = new Vector3(x, y, z);
            return hasGround;
        }

        static Vector3 RemoveInto(Vector3 v, float nx, float nz)
        {
            float into = v.x * nx + v.z * nz;
            return into < 0f ? new Vector3(v.x - nx * into, v.y, v.z - nz * into) : v;
        }

        /// <summary>Applies damage and growing knockback. False if dead, falling or invulnerable (dash i-frames).</summary>
        public bool ReceiveHit(in HitInfo hit)
        {
            if (State != PlayerLifeState.Alive) return false;
            if (IceBlock) { PushOnly(in hit); return false; } // Glaçon: untouchable, but a blow still pushes
            if (IsInvulnerable) return false;
            Health = Mathf.Max(0f, Health - Absorb(hit.Damage));
            TryReprieve();
            if (hit.AttackerId != Id) LastAttackerId = hit.AttackerId;
            _lastHitCarrier = hit.Carrier;
            Vector3 dir = Planar(hit.Direction);
            dir = dir.sqrMagnitude > Epsilon ? dir.normalized : -Facing;
            // Multiplier computed after the damage (the blow that brings you low sends you far).
            // A hit without knockback (zone tick, status) leaves the current knockback alone.
            bool braced = Kit.Weapon != null && Kit.Weapon.uninterruptible && (Action == PlayerAction.StrikeStartup || Action == PlayerAction.StrikeActive);
            if (hit.Knockback > 0f && !braced) KnockbackVelocity = dir * (hit.Knockback * KnockbackMultiplier * Stats.Get(StatIds.KnockbackTaken) * PushFactor);
            return true;
        }

        bool _reprieveUsed;

        /// <summary>Glaçon: the player is a block of ice (no damage, no status, still pushed, walks x1.5).</summary>
        public bool IceBlock { get; internal set; }
        internal void ClearIceBlock() => IceBlock = false;

        void PushOnly(in HitInfo hit)
        {
            Vector3 dir = Planar(hit.Direction);
            if (hit.Knockback <= 0f || dir.sqrMagnitude < Epsilon) return;
            KnockbackVelocity = dir.normalized * (hit.Knockback * KnockbackMultiplier * Stats.Get(StatIds.KnockbackTaken) * PushFactor);
        }

        // Sursis: once per round, a killing blow leaves 1 HP and a short invulnerability.
        void TryReprieve()
        {
            if (Health > 0f || _reprieveUsed || Stats.Get(StatIds.Reprieve) <= 0f) return;
            _reprieveUsed = true;
            Health = 1f;
            InvulnerableRemaining = Mathf.Max(InvulnerableRemaining, Tuning.reprieveSeconds);
        }

        /// <summary>Applies or refreshes a status on this player (INTEGRATION.md: statuses are data). Ignored when not alive.</summary>
        internal void ApplyStatus(in StatusRequest request)
        {
            if (State != PlayerLifeState.Alive) return;
            int stacks = Statuses.Apply(in request, out bool lockStarted);
            _world.Emit(new GameplayEvent(GameplayEventKind.StatusApplied, request.SourceId, Id, Id, request.Tags, Position, Vector3.zero, stacks));
            if (lockStarted) BreakActionOnLock(in request);
        }

        void BreakActionOnLock(in StatusRequest request)
        {
            DropActions();
            _world.Emit(new GameplayEvent(GameplayEventKind.StatusLock, request.SourceId, Id, Id, request.Tags, Position, Vector3.zero, request.LockDuration));
        }

        void DropActions()
        {
            if (IsStriking) { Action = PlayerAction.None; ActionTime = 0f; }
            _strikeBuffer = 0f;
            System.Array.Clear(_spellBuffers, 0, _spellBuffers.Length);
            _parryBuffer = 0f;
            if (Action == PlayerAction.Parry || Action == PlayerAction.ParryRecovery) { Action = PlayerAction.None; ActionTime = 0f; }
            _dashBuffer = 0f;
        }

        void StepStatuses(float dt)
        {
            float damage = Statuses.Advance(dt, out int sourceId, out AugTag tags);
            if (damage > 0f)
            {
                Health = Mathf.Max(0f, Health - Absorb(damage));
                if (sourceId != Id) LastAttackerId = sourceId;
            }
            if (Statuses.AccumulateEvent(damage, sourceId, tags, dt, Tuning.zoneTickInterval, out float total, out int source, out AugTag eventTags))
                _world.Emit(new GameplayEvent(GameplayEventKind.StatusDamage, source, Id, Id, eventTags, Position, Vector3.zero, total));
            if (Health <= 0f && State == PlayerLifeState.Alive) Die(DeathCause.Health, sourceId, tags);
        }

        /// <summary>IPlayerControlWorld: announces then triggers a dash by itself (hiccup). Ignored while one is pending.</summary>
        internal void RequestForcedDash(float telegraphSeconds)
        {
            if (State != PlayerLifeState.Alive || _forcedDashPending) return;
            _forcedDashPending = true;
            _forcedDashDelay = Mathf.Max(0f, telegraphSeconds);
            _world.Emit(new GameplayEvent(GameplayEventKind.DashTelegraph, Id, -1, Id, AugTag.DASH, Position, Facing, _forcedDashDelay));
        }

        void StepForcedDash(Vector3 move, float dt)
        {
            if (!_forcedDashPending) return;
            _forcedDashDelay -= dt;
            // Waits for the end of the current action; the cooldown and the buffers are ignored (it is involuntary).
            if (_forcedDashDelay > 0f || Action != PlayerAction.None || IsStunned) return;
            _forcedDashPending = false;
            StartDash(move);
        }

        /// <summary>IPlayerControlWorld: damage to self (bomb). Ignores i-frames, no knockback; a death is credited to the last attacker if any.</summary>
        internal void DamageSelf(float amount, AugTag tags)
        {
            if (State != PlayerLifeState.Alive || amount <= 0f) return;
            Health = Mathf.Max(0f, Health - Absorb(amount));
            _world.Emit(new GameplayEvent(GameplayEventKind.Hit, Id, Id, Id, tags, Position, Vector3.zero, amount));
            if (Health <= 0f) Die(DeathCause.Health, LastAttackerId, tags); // never self as attacker (prime): last real attacker or nobody (-1)
        }

        /// <summary>The part of <paramref name="damage"/> the shield does not take.</summary>
        float Absorb(float damage)
        {
            if (Shield <= 0f || damage <= 0f) return damage;
            float taken = Mathf.Min(_shield, damage);
            _shield -= taken;
            return damage - taken;
        }

        internal void GiveShield(float amount, float seconds)
        {
            if (State != PlayerLifeState.Alive || amount <= 0f || seconds <= 0f) return;
            _shield = Mathf.Max(Shield, amount);
            ShieldRemaining = Mathf.Max(ShieldRemaining, seconds);
        }

        /// <summary>Freezes outright (glacier pillar), same effect as a full stack of frost. No damage.</summary>
        internal void Freeze(in StatusRequest request)
        {
            if (State != PlayerLifeState.Alive || request.LockDuration <= 0f) return;
            if (Statuses.Lock(in request)) BreakActionOnLock(in request);
        }

        /// <summary>IPlayerControlWorld: heals, capped at max health (AUG_DEF_VAMP). Ignored when not alive.</summary>
        internal void Heal(float amount)
        {
            if (State != PlayerLifeState.Alive || amount <= 0f) return;
            float before = Health;
            Health = Mathf.Min(MaxHealth, Health + amount);
            if (Health > before) _world.Emit(new GameplayEvent(GameplayEventKind.Heal, Id, -1, Id, AugTag.DEF, Position, Vector3.zero, Health - before));
        }

        internal bool HasStrikeHit(int targetId) => _strikeHits.Contains(targetId);

        internal void RegisterStrikeHit(int targetId) => _strikeHits.Add(targetId);

        public DeathCause LastDeathCause { get; private set; }

        internal void Die(DeathCause cause, int killerId, AugTag killTags)
        {
            LastDeathCause = cause;
            if (State == PlayerLifeState.Dead) return;
            State = PlayerLifeState.Dead;
            DeathStamp = _world.NextDeathStamp();
            _world.ClearRecasts(Id);
            _world.ClearPulses(Id);
            _world.ClearDelayedHits(Id);
            _world.ClearDoubles(Id);
            _dashEnded = false;
            _forcedDashPending = false;
            Statuses.Clear();
            Action = PlayerAction.None;
            MoveVelocity = Vector3.zero;
            KnockbackVelocity = Vector3.zero;
            if (cause == DeathCause.Health) Health = 0f;
            _world.Emit(new GameplayEvent(GameplayEventKind.Death, Id, killerId, Id, killTags, Position, Facing, 0f, cause));
            var args = new TriggerArgs { SubjectTags = killTags, SubjectId = Id, TargetId = Id, Position = Position, Direction = Facing };
            Loadout.Dispatch(TriggerKind.OnDeath, args);
            var killer = killerId != Id ? _world.GetPlayer(killerId) : null;
            if (killer != null) _world.Trigger(killer, TriggerKind.OnKill, cause == DeathCause.Health ? _lastHitCarrier : Carrier.None, args);
        }

        void TryStartBufferedAction(Vector3 move)
        {
            if (Action != PlayerAction.None)
            {
                // A dash cancels the startup and the recovery of a strike, never the blow itself (FEEL §3).
                if (_dashBuffer > 0f && DashChargesLeft > 0 && CanDashCancelStrike()) StartDash(move);
                return;
            }
            if (_dashBuffer > 0f && DashChargesLeft > 0) StartDash(move);
            else if (_parryBuffer > 0f && ParryCooldownRemaining <= 0f) StartParry();
            else if ((_strikeBuffer > 0f || (StrikeHeld && Kit.Weapon != null && Kit.Weapon.autoRepeat)) && TryUseWeapon()) { }
            else
                for (int i = 0; i < Carriers.SpellSlots; i++)
                {
                    if (_spellBuffers[i] <= 0f || _spellCooldowns[i] > 0f || !Kit.HasSpell(i)) continue;
                    if (SpellIsReplaced(i)) { _spellBuffers[i] = 0f; _world.PlaceAltar(this, Position + Planar(Facing).normalized * 1.5f); break; }
                    CastSpell(i);
                    break;
                }
        }

        /// <summary>"Ready" once when a charge or a spell comes back, "refused" for a press that cannot work (FEEL §3, lot 7).</summary>
        void StepReadiness(in PlayerCommand command, int recast)
        {
            int charges = DashChargesLeft;
            if (_seenDashCharges >= 0 && _seenDashCharges == 0 && charges > 0)
                _world.Emit(new GameplayEvent(GameplayEventKind.DashReady, Id, -1, Id, AugTag.DASH, Position, Facing));
            _seenDashCharges = charges;
            for (int i = 0; i < Carriers.SpellSlots; i++)
            {
                if (_spellWasCooling[i] && _spellCooldowns[i] <= 0f)
                {
                    _spellWasCooling[i] = false;
                    _world.Emit(new GameplayEvent(GameplayEventKind.SpellReady, Id, -1, i, AugTag.None, Position, Facing, _spellTotal[i]));
                }
            }
            if (IsStriking || Action == PlayerAction.Dash || Statuses.IsLocked) return; // busy: the body already says it
            float window = Mathf.Max(Tuning.inputBuffer, Epsilon);
            int refused = -1;
            if (command.Dash && charges == 0 && DashCooldownRemaining > window) refused = 0;
            for (int i = 0; i < Carriers.SpellSlots && refused < 0; i++)
                if (command.SpellPressed(i) && (recast & 1 << i) == 0 && Kit.Spell(i) != null && _spellCooldowns[i] > window) refused = 1 + i;
            if (refused >= 0 && _world.Clock - _lastRefusedAt >= 0.5f - Epsilon)
            {
                _lastRefusedAt = _world.Clock;
                RefusedCount++;
                LastRefused = refused;
                _world.Emit(new GameplayEvent(GameplayEventKind.PressRefused, Id, -1, refused, AugTag.None, Position, Facing));
            }
        }

        void StepAmmo(float dt)
        {
            var weapon = Kit.Weapon;
            if (weapon != _ammoWeapon)
            {
                _ammoWeapon = weapon;
                Ammo = weapon != null && weapon.kind == WeaponKind.Crossbow ? weapon.ammo : -1;
                ReloadRemaining = 0f;
            }
            if (Ammo < 0 || weapon == null || ReloadRemaining <= 0f) return;
            ReloadRemaining = Mathf.Max(0f, ReloadRemaining - dt);
            if (ReloadRemaining <= 0f) Ammo = weapon.ammo;
        }

        /// <summary>The weapon button was pressed with the hands free: a strike, a shot, a recall. False = nothing happened (empty, hands busy).</summary>
        bool TryUseWeapon()
        {
            if (StrikeIsReplaced) { _strikeBuffer = 0f; return false; }
            var weapon = Kit.Weapon;
            if (weapon != null && weapon.kind == WeaponKind.Crossbow && Ammo == 0) return false;
            if (weapon != null && weapon.kind == WeaponKind.Disc && _world.DiscCount(Id) >= _world.MaxDiscs(Id))
            {
                _strikeBuffer = 0f;
                _world.RecallDisc(Id);
                return false;
            }
            StartStrike();
            return true;
        }

        bool CanDashCancelStrike()
        {
            if (Action == PlayerAction.StrikeStartup) return Kit.Weapon == null || !Kit.Weapon.uninterruptible;
            if (Action != PlayerAction.StrikeRecovery) return false;
            var weapon = Kit.Weapon;
            float recovered = ActionTime - (weapon != null ? weapon.startup + weapon.active : Tuning.strikeStartup + Tuning.strikeActive);
            return weapon == null || recovered >= weapon.dashCancelRecoveryFrom - Epsilon;
        }

        float _plannedDash;

        /// <summary>Share of the dash distance covered after <paramref name="t"/> seconds: the profile is constant per step, so any step length gives the same total.</summary>
        /// <summary>The same share, for the dash animation to follow the movement (it starts fast and slows down).</summary>
        public float DashProgress(float t) => Mathf.Clamp01(DashCurve(t));

        float DashCurve(float t)
        {
            var profile = Tuning.dashProfile;
            if (profile == null || profile.Length == 0) return Mathf.Clamp01(t / Tuning.dashDuration);
            float step = Tuning.dashDuration / profile.Length;
            float sum = 0f;
            for (int i = 0; i < profile.Length; i++)
            {
                float from = i * step, to = from + step;
                if (t <= from) break;
                sum += profile[i] * (Mathf.Min(t, to) - from) / step;
            }
            return sum;
        }

        // A dash that is blocked head-on (most of its move lost during several steps) stops at once: the hand comes back, the cost stays.
        void StepDashWall(Vector3 before, bool hasGround)
        {
            if (_blinking || _plannedDash < Epsilon || State != PlayerLifeState.Alive) { _blockedSteps = 0; return; }
            float moved = Planar(Position - before).magnitude;
            if (moved >= _plannedDash * (1f - Tuning.dashWallBlocked)) { _blockedSteps = 0; return; }
            if (++_blockedSteps < Tuning.dashWallSteps || Action != PlayerAction.Dash) return;
            Action = PlayerAction.None;
            ActionTime = 0f;
            _dashEnded = true;
            InvulnerableRemaining = 0f;
            MoveVelocity = Vector3.zero;
            _blockedSteps = 0;
            _world.Emit(new GameplayEvent(GameplayEventKind.DashBlocked, Id, -1, Id, AugTag.DASH, Position, ActionDirection));
        }

        void StartParry()
        {
            _parryBuffer = 0f;
            Action = PlayerAction.Parry;
            ActionTime = 0f;
            ActionDirection = Aim;
            ParryCooldownRemaining = Tuning.parryCooldown;
            _world.Emit(new GameplayEvent(GameplayEventKind.ParryStarted, Id, -1, Id, AugTag.DEF, Position, Aim, Kit.Stats(Carrier.Parry).Get(StatIds.ParryWindow, AugTag.DEF)));
            _world.Trigger(this, TriggerKind.OnParryStart, Carrier.Parry, new TriggerArgs
            {
                SubjectTags = AugTag.DEF, SubjectId = Id, TargetId = -1, Position = Position, Direction = Aim,
            });
        }

        void StepParry(float dt)
        {
            if (Action != PlayerAction.Parry && Action != PlayerAction.ParryRecovery) return;
            ActionTime += dt;
            float length = Action == PlayerAction.Parry ? Kit.Stats(Carrier.Parry).Get(StatIds.ParryWindow, AugTag.DEF) : Tuning.parryMissRecovery;
            if (ActionTime < length - Epsilon) return;
            Action = Action == PlayerAction.Parry && Tuning.parryMissRecovery > 0f ? PlayerAction.ParryRecovery : PlayerAction.None;
            ActionTime = 0f;
        }

        /// <summary>Caught something: the window closes without the miss penalty, and the parry's cards fire.</summary>
        internal void ParrySucceeded(PlayerSimulation attacker, AugTag tags, int subjectId)
        {
            Action = PlayerAction.None;
            ActionTime = 0f;
            int other = attacker != null ? attacker.Id : -1;
            _world.Emit(new GameplayEvent(GameplayEventKind.Parried, Id, other, subjectId, tags, Position, ActionDirection));
            _world.Trigger(this, TriggerKind.OnParry, Carrier.Parry, new TriggerArgs
            {
                SubjectTags = tags, SubjectId = subjectId, TargetId = other, Position = Position, Direction = ActionDirection,
            });
            _world.ContactHits(this, Carrier.Parry, AugTag.DEF, Position, Position, 1.8f);
            _world.DispatchCarrierImpact(this, Carrier.Parry, AugTag.DEF, subjectId, other, Position, ActionDirection, 0f);
        }

        /// <summary>A pull (a well): a direct displacement, stopped by walls like any move.</summary>
        internal void Pull(Vector3 displacement)
        {
            var terrain = _world.Terrain;
            displacement = HoldAtMirrors(displacement, 0f);
            if (terrain != null) MoveOnTerrain(terrain, displacement, 0f);
            else Position += new Vector3(displacement.x, 0f, displacement.z);
        }

        /// <summary>Carried <paramref name="distance"/> metres along <paramref name="direction"/> (the knockback slide: it stops by itself).</summary>
        internal void Propel(Vector3 direction, float distance)
        {
            direction = Planar(direction);
            if (direction.sqrMagnitude < Epsilon || distance <= 0f) return;
            KnockbackVelocity = direction.normalized * Mathf.Sqrt(2f * Tuning.knockbackDeceleration * distance);
        }

        internal void Push(Vector3 velocity) => KnockbackVelocity = velocity * (Stats.Get(StatIds.KnockbackTaken) * PushFactor);

        // Client decision 2026-12-14: a freeze stops a dash dead. The dash is cleared with its pending forced dash and its invulnerability
        // (the only source of InvulnerableRemaining); the speed it had is lost with it.
        void CancelDashOnLock()
        {
            _forcedDashPending = false;
            if (Action != PlayerAction.Dash) return;
            Action = PlayerAction.None;
            ActionTime = 0f;
            InvulnerableRemaining = 0f;
            MoveVelocity = Vector3.zero;
        }

        void StartDash(Vector3 move)
        {
            _dashBuffer = 0f;
            _blockedSteps = 0;
            if (Ammo >= 0 && Kit.Weapon != null) { Ammo = Kit.Weapon.ammo; ReloadRemaining = 0f; } // dashing reloads the crossbow
            Action = PlayerAction.Dash;
            ActionTime = 0f;
            DashStart = Position;
            ActionDirection = _world.AssistedAim(this, move.sqrMagnitude > 0f ? move.normalized : Facing, Carrier.Dash);
            _dashSpent = Mathf.Min(_dashSpent + 1, MaxDashCharges);
            // One recharge runs at a time; a single charge (and a forced dash) restarts it in full.
            if (DashCooldownRemaining <= 0f || MaxDashCharges == 1) DashCooldownRemaining = Kit.Stats(Carrier.Dash).Get(StatIds.DashCooldown, AugTag.DASH);
            _dashScale = Statuses.HasTag(AugTag.STONE) ? WeightedDash : 1f;
            _blinking = Kit.Stats(Carrier.Dash).Get(StatIds.DashBlink, AugTag.DASH) > 0.5f;
            InvulnerableRemaining = Kit.Stats(Carrier.Dash).Get(StatIds.DashInvulnerability, AugTag.DASH);
            _world.Emit(new GameplayEvent(GameplayEventKind.Dash, Id, -1, Id, AugTag.DASH, Position, ActionDirection));
            _world.Trigger(this, TriggerKind.OnDash, Carrier.Dash, new TriggerArgs
            {
                SubjectTags = AugTag.DASH, SubjectId = Id, TargetId = -1, Position = Position, Direction = ActionDirection,
            });
            // After OnDash: slabs of the ice bridge already lie under the path, mine and decoy stay at the departure.
            if (_blinking) Blink();
        }

        // Teleports to the farthest free spot of the path: blocks are crossed, the void is not.
        void Blink()
        {
            Vector3 from = Position;
            float reach = DashReach;
            float spacing = Mathf.Max(0.02f, Tuning.blinkProbeSpacing);
            int n = Mathf.CeilToInt(reach / spacing);
            Vector3 best = from;
            float travelled = 0f;
            var terrain = _world.Terrain;
            for (int i = 1; i <= n; i++)
            {
                float d = Mathf.Min(reach, i * spacing);
                Vector3 p = from + ActionDirection * d;
                if (_world.CrossesMirror(from, p, Tuning.bodyRadius)) break; // a plate of ice stops it, unlike a block
                if (terrain == null)
                {
                    if (_world.Ground != null && !_world.Ground.HasGround(p)) break;
                    best = p;
                    travelled = d;
                    continue;
                }
                if (!terrain.TryGetGroundHeight(p.x, p.z, out float ground)) break;
                // A cell under a block reads the block top as ground: higher than a step = inside something.
                if (ground > from.y + Tuning.stepHeight || !BodyFits(terrain, p.x, ground, p.z)) continue;
                best = new Vector3(p.x, ground, p.z);
                travelled = d;
            }
            if (travelled <= 0f) return;
            Position = best;
            _world.Emit(new GameplayEvent(GameplayEventKind.Blink, Id, -1, Id, AugTag.DASH, from, ActionDirection, travelled));
            _world.Trigger(this, TriggerKind.OnBlink, Carrier.Dash, new TriggerArgs
            {
                SubjectTags = AugTag.DASH, SubjectId = Id, TargetId = -1, Position = best, Direction = ActionDirection, Amount = travelled,
            });
        }

        bool BodyFits(ITerrain terrain, float x, float y, float z)
        {
            float r = Tuning.bodyRadius * 0.9f, lo = y + Tuning.stepHeight, hi = y + Tuning.bodyHeight;
            return !terrain.IsBlockedAt(x, z, lo, hi, out _)
                && !terrain.IsBlockedAt(x + r, z, lo, hi, out _) && !terrain.IsBlockedAt(x - r, z, lo, hi, out _)
                && !terrain.IsBlockedAt(x, z + r, lo, hi, out _) && !terrain.IsBlockedAt(x, z - r, lo, hi, out _);
        }

        void StartStrike()
        {
            _strikeBuffer = 0f;
            Action = PlayerAction.StrikeStartup;
            ActionTime = -_stepDt; // the step that starts the strike is not counted: written times are real times (FEEL §5)
            ActionDirection = _world.AssistedAim(this, Aim, Carrier.Strike);
            CurrentStrikeId = _world.NextObjectId();
            _strikeActiveFired = false;
            _strikeHits.Clear();
            _charge = 0f;
            PlanLunge();
            _world.Emit(new GameplayEvent(GameplayEventKind.Strike, Id, -1, CurrentStrikeId, AugTag.MELEE, Position, ActionDirection));
        }

        /// <summary>Doublé: the spell of this slot goes off again, free (no cooldown, not counted).</summary>
        internal void CastFree(int slot, Vector3 aim)
        {
            var carrier = Carriers.Spell(slot);
            var spell = Kit.Spell(slot);
            if (spell == null) return;
            AugTag tags = AugTag.PROJ | spell.element;
            if (spell.shape == null) _world.LaunchSpell(this, carrier, tags, aim);
            else spell.shape.Cast(_world, this, carrier, tags, spell.form == SpellForm.Projectile || spell.form == SpellForm.Orb ? aim : _world.AssistedAim(this, aim, carrier));
        }

        /// <summary>Shortens every cooldown by this many seconds (spells, dash recharge, parry).</summary>
        internal void CutCooldowns(float seconds)
        {
            if (seconds <= 0f) return;
            for (int i = 0; i < _spellCooldowns.Length; i++) _spellCooldowns[i] = Mathf.Max(0f, _spellCooldowns[i] - seconds);
            DashCooldownRemaining = Mathf.Max(0f, DashCooldownRemaining - seconds);
            ParryCooldownRemaining = Mathf.Max(0f, ParryCooldownRemaining - seconds);
        }

        void CastSpell(int slot)
        {
            _spellBuffers[slot] = 0f;
            var carrier = Carriers.Spell(slot);
            var spell = Kit.Spell(slot);
            AugTag tags = spell != null ? AugTag.PROJ | spell.element : AugTag.PROJ;
            SpellsCast++;
            _spellCooldowns[slot] = Kit.Stats(carrier).Get(StatIds.SpellCooldown, tags);
            _spellTotal[slot] = _spellCooldowns[slot];
            _spellWasCooling[slot] = _spellCooldowns[slot] > 0f;
            if (spell == null || spell.shape == null) _world.LaunchSpell(this, carrier, tags, Aim);
            else spell.shape.Cast(_world, this, carrier, tags, spell.form == SpellForm.Projectile || spell.form == SpellForm.Orb ? Aim : _world.AssistedAim(this, Aim, carrier));
            _world.SosiesCopy(this, slot);
        }

        void AdvanceStrike(float dt)
        {
            if (!IsStriking) return;
            var weapon = Kit.Weapon;
            float startup = weapon != null ? weapon.startup : Tuning.strikeStartup;
            bool bow = weapon != null && weapon.kind == WeaponKind.Bow;
            if (bow && !_strikeActiveFired) ActionDirection = Aim; // free aim for the whole draw
            // A bow stays drawn while the button is held (the draw is its startup, stretched).
            if (bow && ActionTime + dt >= startup - Epsilon && Action != PlayerAction.StrikeRecovery && !_strikeActiveFired
                && StrikeHeld && _charge < weapon.chargeSeconds + weapon.flashSeconds + 5f)
            {
                _charge += dt;
                ActionTime = startup - dt;
                Action = PlayerAction.StrikeStartup;
                return;
            }
            ActionTime += dt;
            float activeEnd = startup + (weapon != null ? weapon.active : Tuning.strikeActive);
            if (ActionTime >= activeEnd + (weapon != null ? weapon.recovery : Tuning.strikeRecovery) - Epsilon)
            {
                Action = PlayerAction.None;
                ActionTime = 0f;
            }
            else if (ActionTime >= activeEnd - Epsilon) Action = PlayerAction.StrikeRecovery;
            else if (ActionTime >= startup - Epsilon) Action = PlayerAction.StrikeActive;
            if (!_strikeActiveFired && (Action == PlayerAction.StrikeActive || Action == PlayerAction.StrikeRecovery))
            {
                _strikeActiveFired = true;
                if (bow) ActionDirection = _world.AssistedAim(this, Aim, Carrier.Strike); // where it aims when it lets go
                // A slow weapon chains too: the window is stretched by the weapon's own cycle (the heavy blow takes 0.9 s, the disc must come back first).
                float window = Tuning.strikeChainWindow;
                if (weapon != null) window = Mathf.Max(window, weapon.startup + weapon.active + weapon.recovery + 0.4f + (weapon.kind == WeaponKind.Disc ? 1f : 0f));
                StrikeChain = StrikeChain > 0 && _sinceLastStrike < window ? StrikeChain + 1 : 1;
                _sinceLastStrike = 0f;
                if (weapon == null || weapon.kind == WeaponKind.Melee) // Tête chercheuse on a blow: it leans toward the nearest enemy inside the cone
                {
                    var lean = Kit.Stats(Carrier.Strike);
                    float cone = lean.Get(StatIds.SeekCone, AugTag.MELEE), rate = lean.Get(StatIds.SeekTurnRate, AugTag.MELEE);
                    if (cone > 0f && rate > 0f) ActionDirection = _world.SeekDirection(this, ActionDirection, cone, rate * 0.25f, lean.Get(StatIds.StrikeRange, AugTag.MELEE) * 1.5f);
                }
                if (weapon != null && weapon.thirdAdvance > 0f && StrikeChain % 3 == 0)
                    KnockbackVelocity += ActionDirection * Mathf.Sqrt(2f * Tuning.knockbackDeceleration * weapon.thirdAdvance);
                if (weapon != null && weapon.kind != WeaponKind.Melee)
                {
                    float fraction = weapon.chargeSeconds > 0f ? Mathf.Clamp01(_charge / weapon.chargeSeconds) : 1f;
                    bool perfect = weapon.kind == WeaponKind.Bow && _charge >= weapon.chargeSeconds - Epsilon && _charge <= weapon.chargeSeconds + weapon.flashSeconds + Epsilon;
                    _world.FireWeapon(this, weapon, fraction, perfect);
                    if (weapon.kind == WeaponKind.Crossbow && Ammo > 0 && --Ammo == 0) ReloadRemaining = weapon.reloadSeconds;
                }
                _world.ShadowsStrike(this, weapon, weapon != null && weapon.chargeSeconds > 0f ? Mathf.Clamp01(_charge / weapon.chargeSeconds) : 1f);
                _world.Trigger(this, TriggerKind.OnStrike, Carrier.Strike, new TriggerArgs
                {
                    SubjectTags = AugTag.MELEE, SubjectId = CurrentStrikeId, TargetId = -1, Position = Position, Direction = ActionDirection, Chain = StrikeChain,
                    Amount = Kit.Stats(Carrier.Strike).Get(StatIds.StrikeDamage, AugTag.MELEE),
                });
            }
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
