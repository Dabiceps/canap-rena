using System;
using CanapRena.Gameplay;
using UnityEngine;

namespace CanapRena.MapArt
{
    /// <summary>
    /// Plays the guard, the run and the strike of the hero from the state of the simulation. Looks only, and never ahead or
    /// behind: the strike pose is read from PlayerSimulation.ActionTime, the step from the speed of the player.
    /// The spear, the heavy sword, the bow, the crossbow and the disc have their own gestures (gestes.py), stretched on the same data.
    /// Layers (ProjectSetupHero): 0 guard, 1 run, 2 strike (whole body, standing), 3 strike (upper body, running), 4 dash,
    /// 5 fall, 6 death, 7 spell (free hand only). The spell is read from PlayerSimulation.SpellsCast, after the shot.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public sealed class HeroMotion : MonoBehaviour
    {
        /// <summary>Speed of the planted foot in the run clip (m/s) and length of its cycle (s), measured by mouvement.py.</summary>
        public const float RunSpeed = 6.36f, RunCycle = 22.4f / 24f;
        const float StartTime = 0.08f, StopTime = 0.06f, StrikeIn = 0.03f, StrikeOut = 0.08f, CatchUp = 2.5f;
        /// <summary>Clips made by mouvement.py: the dash fills DashPart, then gets up until DashClip; the others in seconds.</summary>
        const float DashPart = 0.15f, DashClip = 0.30f, DashIn = 0.02f, DashOut = 0.12f, SpellClip = 0.4f, FallClip = 0.9f, DeathClip = 1.0f, DownIn = 0.06f;
        /// <summary>Phases of the run clip where a foot lands (left, right), checked by the PlayMode test on the toes.</summary>
        const float FootA = 0.04f, FootB = 0.54f;
        /// <summary>A running foot lands (player id). For the step sound: looks only, the simulation never knows it.</summary>
        public static event Action<int> FootPlanted;
        static readonly int Run = Animator.StringToHash("Course"), DashState = Animator.StringToHash("Dash"),
            Spell = Animator.StringToHash("Sort"), FallState = Animator.StringToHash("Chute"), DeathState = Animator.StringToHash("Mort");

        /// <summary>
        /// One strike clip: the ends of its startup and of its blow, its length and when it starts to hand over to the guard (s).
        /// Twist: on the run the hips belong to the run, so the back adds the turn that the hips give in the whole body clip (time, degrees).
        /// Eyes: how much the head turns back against that twist (0 when the clip already looks at the target).
        /// </summary>
        sealed class Gesture
        {
            public readonly int State;
            public readonly float Startup, Blow, Length, Hold, Eyes;
            public readonly AnimationCurve Twist = new AnimationCurve();
            public Gesture(string state, float startup, float blow, float length, float hold, float eyes, params float[] twist)
            {
                State = Animator.StringToHash(state); Startup = startup; Blow = blow; Length = length; Hold = hold; Eyes = eyes;
                for (int i = 0; i < twist.Length; i += 2) Twist.AddKey(new Keyframe(twist[i], twist[i + 1]));
            }
        }

        static readonly Gesture
            Swing = new Gesture("Frappe", 0.06f, 0.16f, 0.36f, 0.24f, 0.6f, 0f, -8f, 0.03f, -18f, 0.06f, -43f, 0.08f, -54f, 0.10f, -63f, 0.13f, -72f, 0.16f, -78f, 0.24f, -80f, 0.36f, -60f),
            Thrust = new Gesture("Lance", 0.15f, 0.25f, 0.55f, 0.42f, 0f, 0f, -14f, 0.07f, 6f, 0.105f, 12f, 0.145f, -26f, 0.175f, -36f, 0.27f, -37f, 0.38f, -26f, 0.55f, -22f),
            Heavy = new Gesture("Lourde", 0.30f, 0.45f, 0.90f, 0.76f, 0f, 0f, -16f, 0.12f, 4f, 0.19f, 22f, 0.235f, 24f, 0.27f, 4f, 0.30f, -14f, 0.345f, -30f, 0.41f, -42f, 0.45f, -46f, 0.60f, -48f, 0.72f, -38f, 0.90f, -24f),
            Stab = new Gesture("Dague", 0.05f, 0.1167f, 0.2167f, 0.16f, 0f, 0f, -2f, 0.05f, -32f, 0.075f, -38f, 0.1167f, -37f, 0.2167f, -26f),
            Bow = new Gesture("Arc", 0.10f, 0.8667f, 1.15f, 1.0f, 0f, 0f, -20f, 0.10f, -24f, 0.40f, -40f, 0.80f, -54f, 0.8667f, -56f, 0.95f, -54f, 1.15f, -30f),
            Crossbow = new Gesture("Arbalete", 0.0833f, 0.15f, 0.2667f, 0.22f, 0f, 0f, -8f, 0.0833f, -4f, 0.1167f, 2f, 0.2667f, -8f),
            Reload = new Gesture("Recharge", 0f, 0f, 1.25f, 1.12f, 0f, 0f, -8f, 1.04f, -8f, 1.25f, -24f),
            Throw = new Gesture("Disque", 0.1167f, 0.1367f, 0.45f, 0.30f, 0f, 0f, -34f, 0.075f, -50f, 0.1167f, -26f, 0.15f, -4f, 0.20f, 8f, 0.28f, 10f, 0.45f, -24f),
            Catch = new Gesture("Rattrape", 0.15f, 0.15f, 0.40f, 0.26f, 0f, 0f, -24f, 0.12f, -8f, 0.23f, -2f, 0.40f, -24f);
        /// <summary>The bow: the clip is fully drawn at this time, from the end of the startup (the charge of the simulation drives it).</summary>
        const float FullDraw = 0.80f;

        PlayerAgent _agent;
        Animator _animator;
        Transform _spine, _chest, _head, _armL, _handL;
        float _phase, _legYaw, _strikeTime, _dashTime = DashClip, _dashYaw, _spellTime = SpellClip, _fallTime, _deathTime;
        int _spells = -1;
        bool _fell, _down, _throwing, _discOut, _catching;
        Gesture _gesture = Swing;
        float _loosed;
        bool _held;

        /// <summary>How much of the run is shown (0 = guard, 1 = run), and of the strike.</summary>
        public float RunWeight { get; private set; }
        public float StrikeWeight { get; private set; }
        /// <summary>The crossbow is being reloaded: it follows the hands, it does not aim.</summary>
        public bool Reloading => _gesture == Reload && StrikeWeight > 0f;
        /// <summary>The free hand belongs on the bow string or under the crossbow (0-1); it lets go of the string with the arrow.</summary>
        public float FreeHandOnWeapon => (_gesture == Crossbow || _gesture == Bow && _strikeTime <= FullDraw ? StrikeWeight : 0f) * (1f - SpellWeight);
        /// <summary>How far the shot lifts the nose of the crossbow (degrees).</summary>
        public float Recoil => _gesture != Crossbow ? 0f : StrikeWeight * 13f * Mathf.SmoothStep(0f, 1f, (_strikeTime - Crossbow.Startup) / 0.033f) * (1f - Mathf.SmoothStep(0f, 1f, (_strikeTime - 0.1167f) / 0.15f));
        public float RunPhase => _phase;
        public float DashWeight { get; private set; }
        public float SpellWeight { get; private set; }
        public float FallWeight { get; private set; }
        public float DeathWeight { get; private set; }

        internal void Init(PlayerAgent agent)
        {
            _agent = agent;
            _animator = GetComponent<Animator>();
            foreach (var t in GetComponentsInChildren<Transform>())
            {
                if (t.name == "Spine") _spine = t;
                else if (t.name == "Chest") _chest = t;
                else if (t.name == "Head") _head = t;
                else if (t.name == "UpperArm.L") _armL = t;
                else if (t.name == "Hand.L") _handL = t;
            }
        }

        // The body goes white for 50 ms when this player is hit (FEEL §1); the victim only, never the attacker.
        static readonly int FlashId = Shader.PropertyToID("_HitFlash");
        SkinnedMeshRenderer[] _skins;
        MaterialPropertyBlock _flash;
        float _whiteUntil;
        bool _white;

        MeshRenderer[] _weaponParts;
        float _weaponWhiteUntil;
        bool _weaponWhite;

        void OnEnable() { CanapRena.Core.HitReact.Hurt += OnHurt; CanapRena.Core.HitReact.Parried += OnParried; }
        void OnDisable() { CanapRena.Core.HitReact.Hurt -= OnHurt; CanapRena.Core.HitReact.Parried -= OnParried; }

        void OnParried(int id)
        {
            if (_agent == null || _agent.Simulation == null || _agent.Simulation.Id != id) return;
            _weaponWhiteUntil = Time.time + CanapRena.Core.HitReact.ParrySeconds;
        }

        // The weapon in hand (the meshes under the hero, not the body) goes white for a parry.
        void UpdateWeaponWhite()
        {
            bool on = Time.time < _weaponWhiteUntil;
            if (on == _weaponWhite) return;
            _weaponWhite = on;
            var parts = GetComponentsInChildren<MeshRenderer>(false);
            if (_flash == null) _flash = new MaterialPropertyBlock();
            foreach (var m in parts)
            {
                if (on) { m.GetPropertyBlock(_flash); _flash.SetFloat(FlashId, 1f); m.SetPropertyBlock(_flash); }
                else m.SetPropertyBlock(null);
            }
        }

        void OnHurt(int id)
        {
            if (_agent == null || _agent.Simulation == null || _agent.Simulation.Id != id) return;
            _whiteUntil = Time.unscaledTime + CanapRena.Core.HitReact.WhiteSeconds;
        }

        void UpdateWhite()
        {
            bool on = Time.unscaledTime < _whiteUntil;
            if (on == _white) return;
            _white = on;
            if (_skins == null) { _skins = GetComponentsInChildren<SkinnedMeshRenderer>(); _flash = new MaterialPropertyBlock(); }
            foreach (var s in _skins)
            {
                if (on) { s.GetPropertyBlock(_flash); _flash.SetFloat(FlashId, 1f); s.SetPropertyBlock(_flash); }
                else s.SetPropertyBlock(null);
            }
        }

        void Update()
        {
            UpdateWhite();
            UpdateWeaponWhite();
            var sim = _agent != null ? _agent.Simulation : null;
            if (sim == null || _animator.speed == 0f) { _held = sim != null; return; } // speed 0: hit-stop, the pose is frozen
            float dt = Time.deltaTime;
            StepDown(sim, dt);
            StepDash(sim, dt);
            StepRun(sim, dt);
            StepStrike(sim, dt);
            StepSpell(sim, dt);
            float up = 1f - Mathf.Max(FallWeight, DeathWeight);
            // at once in, eased out: the end of the clip is already the guard
            _animator.SetLayerWeight(4, (sim.Action == PlayerAction.Dash ? DashWeight : Mathf.SmoothStep(0f, 1f, DashWeight)) * up);
            _animator.SetLayerWeight(5, FallWeight);
            _animator.SetLayerWeight(6, DeathWeight);
            _animator.SetLayerWeight(7, SpellWeight * up);
            _animator.Play(DashState, 4, _dashTime / DashClip);
            _animator.Play(FallState, 5, Mathf.Min(_fallTime / FallClip, 1f));
            _animator.Play(DeathState, 6, Mathf.Min(_deathTime / DeathClip, 1f));
            _animator.Play(Spell, 7, Mathf.Min(_spellTime / SpellClip, 1f));
            _animator.SetLayerWeight(1, Mathf.SmoothStep(0f, 1f, RunWeight)); // eased: no snap when the legs start and stop
            _animator.SetLayerWeight(2, StrikeWeight * (1f - RunWeight));
            _animator.SetLayerWeight(3, StrikeWeight * RunWeight);
            _animator.Play(Run, 1, _phase);
            _animator.Play(_gesture.State, 2, _strikeTime / _gesture.Length);
            _animator.Play(_gesture.State, 3, _strikeTime / _gesture.Length);
        }

        void StepRun(PlayerSimulation sim, float dt)
        {
            // What the player really does: nothing against a wall, and a knockback is not a run.
            var moved = (sim.Position - sim.PreviousPosition) / Time.fixedDeltaTime;
            moved.y = 0f;
            var want = sim.Action == PlayerAction.Dash ? moved : sim.MoveVelocity;
            float speed = sim.State == PlayerLifeState.Alive ? Mathf.Min(want.magnitude, moved.magnitude) : 0f;
            bool runs = speed > 0.3f;
            RunWeight = Mathf.MoveTowards(RunWeight, runs ? 1f : 0f, dt / (runs ? StartTime : StopTime));
            float yaw = 0f, direction = 1f;
            if (DashWeight > 0f) yaw = _dashYaw; // the whole body goes with the dash, no stepping back
            else if (runs)
            {
                // The model looks where the player aims, the legs go where the player goes; beyond 100 degrees they step back.
                yaw = Vector3.SignedAngle(_agent.transform.forward, want, Vector3.up);
                if (Mathf.Abs(yaw) > 100f) { yaw -= 180f * Mathf.Sign(yaw); direction = -1f; }
            }
            else if (RunWeight <= 0f) _phase = 0f;
            _legYaw = Mathf.MoveTowardsAngle(_legYaw, yaw, 900f * dt);
            transform.localRotation = Quaternion.Euler(0f, _legYaw, 0f);
            float was = _phase, step = direction * Mathf.Min(speed / RunSpeed, 1.7f) * dt / RunCycle;
            _phase = Mathf.Repeat(_phase + step, 1f);
            if (runs && DashWeight <= 0f && (Crosses(was, step, FootA) || Crosses(was, step, FootB))) FootPlanted?.Invoke(sim.Id);
        }

        /// <summary>Does the phase pass the mark during this step (forward or backward, around 1 too)?</summary>
        static bool Crosses(float from, float step, float mark)
        {
            float d = step >= 0f ? Mathf.Repeat(mark - from, 1f) : Mathf.Repeat(from - mark, 1f);
            return d > 0f && d <= Mathf.Abs(step);
        }

        void StepDash(PlayerSimulation sim, float dt)
        {
            if (sim.Action == PlayerAction.Dash)
            {
                if (DashWeight <= 0f || _dashTime >= DashPart)
                {
                    _dashYaw = Vector3.SignedAngle(_agent.transform.forward, sim.ActionDirection, Vector3.up);
                    _legYaw = _dashYaw; // at once: the dash is a flash
                }
                float t = sim.ActionTime + Mathf.Clamp(Time.time - Time.fixedTime, 0f, Time.fixedDeltaTime);
                _dashTime = DashPart * sim.DashProgress(t); // follows the real distance covered, whatever dashDuration is
                DashWeight = Mathf.MoveTowards(DashWeight, 1f, dt / DashIn);
                return;
            }
            // after the dash: gets up, and hands over to the run or the guard
            _dashTime = Mathf.Min(_dashTime + dt, DashClip * 0.999f);
            DashWeight = Mathf.MoveTowards(DashWeight, 0f, dt / DashOut);
        }

        void StepSpell(PlayerSimulation sim, float dt)
        {
            if (_spells < 0) _spells = sim.SpellsCast;
            if (sim.SpellsCast != _spells) { _spells = sim.SpellsCast; _spellTime = 0f; }
            else _spellTime = Mathf.Min(_spellTime + dt, SpellClip);
            // the hand is out at once, holds, then comes back: the shot is already gone
            float t = _spellTime;
            SpellWeight = t >= SpellClip ? 0f : Mathf.Min(Mathf.Clamp01(t / 0.04f + 0.8f), 1f - Mathf.SmoothStep(0f, 1f, (t - 0.18f) / (SpellClip - 0.18f)));
        }

        void StepDown(PlayerSimulation sim, float dt)
        {
            if (sim.State == PlayerLifeState.Alive)
            {
                if (_down) { _down = _fell = false; FallWeight = DeathWeight = DashWeight = 0f; _fallTime = _deathTime = 0f; _dashTime = DashClip; } // back for a new round
                return;
            }
            if (!_down) { _down = true; DashWeight = 0f; _spellTime = SpellClip; }
            if (sim.State == PlayerLifeState.Falling) _fell = true;
            if (_fell)
            {
                _fallTime += dt; // dead under the floor: the fall goes on, out of sight
                FallWeight = Mathf.MoveTowards(FallWeight, 1f, dt / DownIn);
            }
            else
            {
                _deathTime += dt; // the body stays where it fell until the next round
                DeathWeight = Mathf.MoveTowards(DeathWeight, 1f, dt / DownIn);
            }
        }

        static Gesture Of(WeaponDefinition weapon)
        {
            switch (WeaponModels.NameOf(weapon))
            {
                case WeaponModels.Spear: return Thrust;
                case WeaponModels.Heavy: return Heavy;
                case WeaponModels.Dagger: return Stab;
                case WeaponModels.Bow: return Bow;
                case WeaponModels.Crossbow: return Crossbow;
                case WeaponModels.Disc: return Throw;
                default: return Swing;
            }
        }

        void StepStrike(PlayerSimulation sim, float dt)
        {
            var weapon = sim.Kit != null ? sim.Kit.Weapon : null;
            bool throws = weapon != null && weapon.kind == WeaponKind.Disc;
            bool free = sim.State == PlayerLifeState.Alive && sim.Action != PlayerAction.Dash;
            float ahead = Mathf.Clamp(Time.time - Time.fixedTime, 0f, Time.fixedDeltaTime);
            if (!sim.IsStriking)
            {
                bool caught = StepDisc(sim, throws, ahead);
                if (free && throws && caught) return;
                // the disc is gone long before the arm has finished: the throw goes on by itself, and so does the catch
                if (free && throws && (_throwing || _catching) && _strikeTime < _gesture.Length * 0.99f)
                {
                    Show(_strikeTime + dt, dt);
                    return;
                }
                _throwing = _catching = false;
                if (free && weapon != null && weapon.kind == WeaponKind.Crossbow && sim.ReloadRemaining > 0f && weapon.reloadSeconds > 0f)
                {
                    _gesture = Reload;
                    Show(Reload.Length * (1f - Mathf.Max(0f, sim.ReloadRemaining - ahead) / weapon.reloadSeconds), dt * 0.4f);
                    return;
                }
                StrikeWeight = Mathf.MoveTowards(StrikeWeight, 0f, dt / StrikeOut);
                return;
            }
            _throwing = throws;
            _catching = false;
            _discOut = false;
            var g = _gesture = Of(weapon);
            // The three phases of the clip are stretched on those of the simulation, whatever the tuning.
            float startup = weapon != null ? weapon.startup : sim.Tuning.strikeStartup, active = weapon != null ? weapon.active : sim.Tuning.strikeActive,
                recovery = weapon != null ? weapon.recovery : sim.Tuning.strikeRecovery;
            float t = sim.ActionTime + ahead, from = g.Startup, time;
            if (g == Bow)
            {
                bool drawing = sim.Action == PlayerAction.StrikeStartup;
                if (drawing) _loosed = sim.BowCharge > 0f ? Mathf.Lerp(g.Startup, FullDraw, Mathf.Clamp01(sim.BowCharge / Mathf.Max(0.01f, weapon.chargeSeconds))) : g.Startup * Mathf.Clamp01(t / Mathf.Max(startup, 1e-4f));
                if (drawing) { Show(_loosed, dt); return; }
                from = _loosed; // let go from where the string was
                t = Mathf.Max(t, startup);
            }
            if (t < startup) time = g.Startup * t / startup;
            else if (throws) time = g.Startup + t - startup;
            else if (t < startup + active) time = Mathf.Lerp(from, g.Blow, (t - startup) / Mathf.Max(active, 1e-4f));
            else time = Mathf.Lerp(g.Blow, g.Length, (t - startup - active) / Mathf.Max(recovery, 1e-4f));
            Show(time, dt);
        }

        void Show(float clipTime, float dt)
        {
            clipTime = Mathf.Min(clipTime, _gesture.Length * 0.999f);
            // The simulation went on during the hit-stop: the blow goes on from the frozen pose, faster, instead of jumping over it.
            if (_held && clipTime > _strikeTime + CatchUp * dt) clipTime = _strikeTime + CatchUp * dt;
            else _held = false;
            _strikeTime = clipTime;
            // it hands over to the guard at the end
            StrikeWeight = Mathf.Min(Mathf.MoveTowards(StrikeWeight, 1f, dt / StrikeIn), 1f - Mathf.SmoothStep(0f, 1f, (_strikeTime - _gesture.Hold) / (_gesture.Length - _gesture.Hold)));
        }

        /// <summary>The arm goes to the disc that comes back, so that the hand closes on it when it is there. True while it waits for it.</summary>
        bool StepDisc(PlayerSimulation sim, bool throws, float ahead)
        {
            var host = GameplayWorldHost.Instance;
            var disc = throws && host != null && host.World != null ? host.World.DiscOf(sim.Id) : null;
            if (disc == null)
            {
                if (_discOut && _catching) _strikeTime = Mathf.Max(_strikeTime, Catch.Startup); // in the hand
                _discOut = false;
                return false;
            }
            _discOut = true;
            if (disc.Phase != DiscPhase.Returning) return false;
            var way = disc.Position - sim.Position;
            way.y = 0f;
            float left = Mathf.Max(0f, way.magnitude - sim.HitRadius - 0.4f) / Mathf.Max(1f, sim.Kit.Weapon.discReturnSpeed) - ahead;
            if (left >= Catch.Startup) return false;
            _throwing = false;
            _catching = true;
            _gesture = Catch;
            Show(Mathf.Min(Catch.Startup - left, Catch.Startup), Time.deltaTime);
            return true;
        }

        void LateUpdate()
        {
            if (_spine == null || _chest == null || _head == null) return; // also during a hit-stop: the animator writes the frozen pose again every frame
            // the legs are turned toward the movement: the back turns the chest and the head toward the aim again
            float twist = _gesture.Twist.Evaluate(_strikeTime) * StrikeWeight * RunWeight, yaw = (twist - _legYaw) * (1f - DashWeight) * (1f - Mathf.Max(FallWeight, DeathWeight));
            if (Mathf.Abs(yaw) + Mathf.Abs(twist) >= 0.1f)
            {
                _spine.rotation = Quaternion.AngleAxis(yaw * 0.45f, Vector3.up) * _spine.rotation;
                _chest.rotation = Quaternion.AngleAxis(yaw * 0.55f, Vector3.up) * _chest.rotation;
                _head.rotation = Quaternion.AngleAxis(-twist * _gesture.Eyes, Vector3.up) * _head.rotation; // eyes on the target
            }
            if (SpellWeight > 0f && _armL != null && _handL != null)
            {
                // the free hand points where the spell goes, whatever the stance
                var from = _handL.position - _armL.position;
                var to = _agent.transform.forward * new Vector2(from.x, from.z).magnitude + Vector3.up * from.y;
                _armL.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(from, to), SpellWeight) * _armL.rotation;
            }
        }
    }
}
