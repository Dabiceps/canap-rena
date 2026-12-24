using System;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using UnityEngine;

namespace CanapRena.MapArt
{
    /// <summary>
    /// Plays the hero from the state of the simulation: the guard, the run and the blow of the weapon in hand, the parry, the dash, the spells,
    /// the fall, the death, the pose of the winner. Looks only, and never ahead or behind: the pose of a blow is read from
    /// PlayerSimulation.ActionTime, the step from the speed of the player.
    /// Layers (ProjectSetupHero): 0 guard, 1 run, 2 blow (whole body, standing), 3 blow (upper body, running), 4 dash, 5 fall, 6 death,
    /// 7 spell (free hand only). Over them, in LateUpdate (HeroPose): the hips and the back go with a blow struck on the run, the body leans
    /// when it starts, stops and turns, the feet take real steps where the run does not fit (HeroSteps), and the reactions (hit, parried, spell) are added to whatever it is doing.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public sealed class HeroMotion : MonoBehaviour
    {
        /// <summary>Speed of the planted foot in the run clip (m/s) and length of its cycle (s), made by course_jambes.py: short and quick strides.</summary>
        public const float RunSpeed = 6.36f, RunCycle = 0.6f;
        const float StartTime = 0.08f, StopTime = 0.12f, StrikeIn = 0.03f, StrikeOut = 0.08f, CatchUp = 2.5f;
        /// <summary>Clips made by mouvement.py: the dash fills DashPart, then gets up until DashClip; the others in seconds.</summary>
        const float DashPart = 0.15f, DashClip = 0.36f, DashIn = 0.02f, DashOut = 0.16f, SpellClip = 0.4f, FallClip = 0.9f, DeathClip = 1.0f, DownIn = 0.06f;
        /// <summary>The lean of the body: degrees per m/s of change, at most, and how long the body takes to follow the legs (s).</summary>
        const float LeanRate = 4.3f, LeanMost = 25f, LeanTime = 0.14f;
        /// <summary>The lean is a spring: its pace (rad/s) and its damping (under 1 = goes past, then comes back). A spell pushes it forward (degrees/s).</summary>
        const float LeanPace = 21f, LeanDamping = 0.5f, SpellPush = 520f;
        /// <summary>Share of a turn of the torso given by the hips: looking elsewhere than where the legs go, and in a blow.</summary>
        const float HipsAim = 0.4f, HipsBlow = 0.8f;
        /// <summary>
        /// The run is for going where one looks. Beyond this angle between the two (degrees, with some slack to come back to it), or in a
        /// blow, whatever the speed, the clip of the guard or of the blow is shown whole and the feet step: the long stride of the run would be frozen under it.
        /// </summary>
        const float AsideFrom = 65f, AsideTo = 50f;
        /// <summary>How long the body takes to go from the run to the steps and back (s), and how much it opens toward a move to the side (degrees).</summary>
        const float StepsIn = 0.04f, StepsOut = 0.11f, Opens = 28f, Aslant = 9f;
        /// <summary>The dagger repeats when a blow starts this soon after the last one (s); after the last on the run, the run takes over in this time.</summary>
        const float RepeatGap = 0.07f;
        /// <summary>
        /// The run clips do not bend the back alike (36 to 39 degrees with a blade, 21 with a bow): this brings the straight run of all weapons
        /// between 25 and 40 (HeroBodyTests).
        /// </summary>
        const float RunLeanBlade = -4f, RunLeanShot = 9f;
        /// <summary>A blow throws the head far over the feet: it stops this short of a wall (m), and the body gives way at this speed (m/s).</summary>
        const float HeadRoom = 0.16f, GiveWay = 16f;
        /// <summary>From this damage on, a hit is a heavy one (the heavy sword does 26, a full arrow 25).</summary>
        const float HeavyHit = 20f;
        /// <summary>Phases of the run clip where a foot lands (left, right), checked by the PlayMode test on the toes.</summary>
        const float FootA = 0.04f, FootB = 0.54f;
        /// <summary>Where the run starts from: a foot pushes behind, the other knee is up.</summary>
        const float PushA = 0.2f, PushB = 0.7f;
        /// <summary>The run takes over the end of a blow in this time (s). A blow out of a dash: how much more the body leans (degrees) and sinks (m).</summary>
        const float HandOver = 0.1f, DashBlowLean = 17f, DashBlowSink = 0.09f;
        const float ThrownEnd = 0.21f;
        /// <summary>Dazed by a parry: where the clip waits (s), how much the body and the head sway (degrees), turns per second.</summary>
        const float Reels = 0.3f, SwayBody = 9f, SwayHead = 16f, SwayPace = 1.7f;
        float _dazed, _sway;
        HeroDaze _stars;
        float _cut, _low;
        int _cutId = -1;
        /// <summary>A running foot lands (player id). For the step sound: looks only, the simulation never knows it.</summary>
        public static event Action<int> FootPlanted;
        static readonly int DashState = Animator.StringToHash("Dash"),
            Spell = Animator.StringToHash("Sort"), GroundSpell = Animator.StringToHash("SortSol"), FallState = Animator.StringToHash("Chute"),
            DeathBack = Animator.StringToHash("Mort"), DeathFront = Animator.StringToHash("MortAvant");
        static readonly string[] Sides = { "Avant", "Droite", "Arriere", "Gauche" }; // where the blow comes from, clockwise

        PlayerAgent _agent;
        Animator _animator;
        Transform _armL, _handL;
        HeroPose _pose;
        HeroClips.Track _guardTrack, _runTrack, _strikeTrack, _spellTrack, _groundTrack;
        readonly HeroClips.Track[] _light = new HeroClips.Track[4], _heavy = new HeroClips.Track[4];
        HeroClips _clips;
        string _model;
        int _guard, _run;
        bool _bare; // the disc is out of his hand
        float _phase, _legYaw, _strikeTime, _dashTime = DashClip, _dashYaw, _spellTime = SpellClip, _fallTime, _deathTime, _deathYaw;
        int _spells = -1;
        readonly float[] _cooldowns = new float[Carriers.SpellSlots];
        bool _fell, _down, _throwing, _discOut, _catching, _onGround, _onFace, _otherFoot;
        HeroGesture _gesture = HeroGesture.Of(WeaponModels.Light);
        float _loosed;
        bool _held;
        // the lean: the speed of the legs, and that of the body, which follows late
        Vector3 _legs, _body, _lean, _leanSpeed;
        float _runLean, _heldBack;
        // the steps: wanted, shown (0-1), and the turn of the look
        readonly HeroSteps _steps = new HeroSteps();
        bool _stepping, _aside, _begun;
        float _stepped, _feetOwn, _lastLook, _turning;
        // the dagger that repeats
        int _strikeId = -1;
        float _sinceBlow = 9f;
        HeroGesture _blow = HeroGesture.Of(WeaponModels.Light);
        // reactions: seconds since they began (past the end = over)
        float _hurtTime = 9f, _hurtForce, _hurtAngle, _parriedTime = 9f, _counterTime = 9f, _idle;
        int _parriedStrike;
        bool _hurtHeavy;
        Vector3 _hitDirection;
        float _hitAmount;
        GameplayWorldHost _host;


        /// <summary>How much of the run is shown (0 = guard, 1 = run), and of the strike.</summary>
        public float RunWeight { get; private set; }
        public float StrikeWeight { get; private set; }
        /// <summary>How much of the run clip is shown: none of it while the feet step by themselves.</summary>
        float Running => RunWeight * (1f - Mathf.SmoothStep(0f, 1f, _stepped));
        /// <summary>The feet step by themselves (0-1), for the tests.</summary>
        public float StepWeight => _stepped;
        /// <summary>The crossbow is being reloaded: it follows the hands, it does not aim.</summary>
        public bool Reloading => _gesture == HeroGesture.Reload && StrikeWeight > 0f;
        /// <summary>The hand has put the new bolts in: they show from there, a little before the simulation counts them.</summary>
        public bool BoltsIn => Reloading && _strikeTime >= 0.95f;
        /// <summary>The weapon follows the fist, it does not aim: parrying, parried, or lifted by the winner.</summary>
        public bool Busy => _gesture != HeroGesture.Of(_model) && StrikeWeight > 0f;
        /// <summary>The free hand belongs on the bow string (0-1); it lets go with the arrow.</summary>
        public float FreeHandOnString => (_gesture == HeroGesture.Bow && _strikeTime <= HeroGesture.FullDraw ? StrikeWeight : 0f) * (1f - SpellWeight);
        /// <summary>The reaction to the last hit: how strongly it is shown (0-1), for the tests.</summary>
        public float HurtWeight => Shown(_hurtTime, _hurtHeavy ? _heavy[0] : _light[0]) * _hurtForce;
        /// <summary>The state played by the guard, for the tests.</summary>
        public string GuardShown => _model == null || _bare ? HeroStance.Guard : HeroStance.GuardOf(_model);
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
                if (t.name == "UpperArm.L") _armL = t;
                else if (t.name == "Hand.L") _handL = t;
            }
            _pose = HeroPose.Of(transform);
            _clips = Resources.Load<HeroClips>(HeroClips.ResourceName);
            if (_clips == null) { Debug.LogError("[Hero] no HerosHommeClips: run CanapRena/Build hero character."); return; }
            _spellTrack = _clips.Find("Sort"); _groundTrack = _clips.Find("SortSol");
            for (int i = 0; i < 4; i++) { _light[i] = _clips.Find("Touche" + Sides[i]); _heavy[i] = _clips.Find("ToucheLourd" + Sides[i]); }
            Take(WeaponModels.NameOf(agent != null && agent.Simulation != null && agent.Simulation.Kit != null ? agent.Simulation.Kit.Weapon : null));
        }

        /// <summary>Another weapon: its own guard and run, joined from the pose of the former one.</summary>
        void Take(string model)
        {
            bool first = _model == null;
            _model = model;
            _bare = false;
            Stand(HeroStance.GuardOf(model), HeroStance.RunOf(model));
            _runLean = model == WeaponModels.Light || model == WeaponModels.Dagger ? RunLeanBlade : model == WeaponModels.Bow || model == WeaponModels.Crossbow || model == WeaponModels.Disc ? RunLeanShot : 0f;
            if (first) return;
            _pose?.Join(0.14f);
            _throwing = _catching = false;
        }

        void Stand(string guard, string run)
        {
            _guard = Animator.StringToHash(guard); _run = Animator.StringToHash(run);
            _guardTrack = _clips.Find(guard); _runTrack = _clips.Find(run);
            _animator.Play(_guard, 0, Mathf.Repeat(_animator.GetCurrentAnimatorStateInfo(0).normalizedTime, 1f));
        }

        /// <summary>
        /// The disc is out: once the arm has finished to throw, he stands and runs with free arms, and takes the hold of the disc again when it comes
        /// into his hand or when he picks it up.
        /// </summary>
        void StepBare(PlayerSimulation sim)
        {
            var world = _host != null ? _host.World : null;
            bool bare = _model == WeaponModels.Disc && world != null && world.DiscOf(sim.Id) != null && !_throwing && !_catching && !sim.IsStriking;
            if (bare == _bare) return;
            _bare = bare;
            Stand(bare ? HeroStance.Guard : HeroStance.GuardOf(_model), bare ? HeroStance.Run : HeroStance.RunOf(_model));
            _runLean = bare ? RunLeanBlade : RunLeanShot;
            _pose?.Join(bare ? 0.18f : 0.12f);
        }

        /// <summary>
        /// Where the left hand holds a weapon held with both hands, in the frame of the weapon, from the clips shown now. Returns how much it
        /// belongs there (0-1): it leaves for a spell, a hit that throws the arms, a fall, and comes back.
        /// </summary>
        public float LeftHand(out Vector3 at, out Quaternion turn)
        {
            at = Vector3.zero; turn = Quaternion.identity;
            if (_guardTrack == null || !_guardTrack.HasHand) return 0f;
            float weight = _guardTrack.Hand(Mathf.Repeat(_animator.GetCurrentAnimatorStateInfo(0).normalizedTime, 1f) * _guardTrack.length, out at, out turn);
            float run = Mathf.SmoothStep(0f, 1f, Running);
            if (run > 0f && _runTrack != null && _runTrack.HasHand) Mix(ref weight, ref at, ref turn, _runTrack, _phase * _runTrack.length, run);
            if (StrikeWeight > 0f && _strikeTrack != null && _strikeTrack.HasHand) Mix(ref weight, ref at, ref turn, _strikeTrack, _strikeTime, StrikeWeight);
            else if (_gesture == HeroGesture.Victory || _gesture == HeroGesture.Parried) weight *= 1f - StrikeWeight;
            return weight * (1f - SpellWeight) * (1f - DashWeight) * (1f - Mathf.Max(FallWeight, DeathWeight));
        }

        static void Mix(ref float weight, ref Vector3 at, ref Quaternion turn, HeroClips.Track track, float time, float share)
        {
            float w = track.Hand(time, out var at2, out var turn2);
            // a clip where the hand is away from the weapon has nothing to say about where it holds it
            float place = weight <= 0f ? 1f : w <= 0f ? 0f : share;
            at = Vector3.Lerp(at, at2, place);
            turn = Quaternion.Slerp(turn, turn2, place);
            weight = Mathf.Lerp(weight, w, share);
        }

        // The body goes white for 50 ms when this player is hit (FEEL §1); the victim only, never the attacker.
        static readonly int FlashId = Shader.PropertyToID("_HitFlash");
        SkinnedMeshRenderer[] _skins;
        MaterialPropertyBlock _flash;
        float _whiteUntil;

        // One look at a time: a wound = the body white, its dark line and its weapon stay (3 images). A parry = everything white, line and weapon too,
        // as long as it protects. A parry that caught something = everything gold.
        enum Glow { None, Wound, Parry, Caught }
        static readonly int LineFlashId = Shader.PropertyToID("_LineFlash"), FlashColorId = Shader.PropertyToID("_HitColor");
        static readonly Color Gold = new Color32(0xFF, 0xC4, 0x3C, 0xFF);
        Glow _glow;
        float _goldUntil;

        void OnEnable() { CanapRena.Core.HitReact.Hurt += OnHurt; CanapRena.Core.HitReact.Parried += OnParried; }
        void OnDisable()
        {
            CanapRena.Core.HitReact.Hurt -= OnHurt; CanapRena.Core.HitReact.Parried -= OnParried;
            if (_host != null) _host.GameplayEventRaised -= OnEvent;
            _host = null;
        }

        /// <summary>HitReact says that this hero is hit; the event of the simulation says from where and how hard.</summary>
        void OnEvent(GameplayEvent e)
        {
            var sim = _agent != null ? _agent.Simulation : null;
            if (sim == null) return;
            if (e.Kind == GameplayEventKind.Hit && e.OtherId == sim.Id && !e.Continuous)
            {
                _hitDirection = new Vector3(e.Direction.x, 0f, e.Direction.z);
                _hitAmount = e.Amount;
            }
            else if (e.Kind == GameplayEventKind.Parried && e.PlayerId == sim.Id) _counterTime = 0f;
            else if (e.Kind == GameplayEventKind.Parried && e.OtherId == sim.Id && (e.Position - sim.Position).sqrMagnitude < 12f && sim.IsStriking) { _parriedTime = 0f; _parriedStrike = sim.CurrentStrikeId; } // a blow, not a shot sent back from afar
        }

        void OnParried(int id)
        {
            if (_agent == null || _agent.Simulation == null || _agent.Simulation.Id != id) return;
            _goldUntil = Time.time + CanapRena.Core.HitReact.ParrySeconds;
        }

        void OnHurt(int id)
        {
            if (_agent == null || _agent.Simulation == null || _agent.Simulation.Id != id) return;
            _whiteUntil = Time.unscaledTime + CanapRena.Core.HitReact.WhiteSeconds;
            if (_down) return;
            // The hit-stop freezes the victim right after this: the reaction is already at its strongest, so the stop shows the shock.
            _hurtTime = 0.034f;
            _hurtHeavy = _hitAmount >= HeavyHit;
            _hurtForce = _hurtHeavy ? 1f : Mathf.Lerp(0.7f, 1f, _hitAmount / HeavyHit);
            _hurtAngle = _hitDirection.sqrMagnitude > 1e-4f ? Mathf.Repeat(Vector3.SignedAngle(_agent.transform.forward, -_hitDirection, Vector3.up), 360f) : 0f;
        }

        void UpdateGlow(PlayerSimulation sim)
        {
            bool alive = sim != null && sim.State == PlayerLifeState.Alive;
            var glow = alive && Time.time < _goldUntil ? Glow.Caught : alive && sim.IsParrying ? Glow.Parry : Time.unscaledTime < _whiteUntil ? Glow.Wound : Glow.None;
            if (glow == _glow) return;
            _glow = glow;
            if (_skins == null) { _skins = GetComponentsInChildren<SkinnedMeshRenderer>(); _flash = new MaterialPropertyBlock(); }
            foreach (var s in _skins) Paint(s, glow);
            foreach (var m in GetComponentsInChildren<MeshRenderer>(true)) Paint(m, glow == Glow.Wound ? Glow.None : glow); // the weapon in hand, even if it was just taken
        }

        void Paint(Renderer r, Glow glow)
        {
            if (glow == Glow.None) { r.SetPropertyBlock(null); return; }
            bool parry = glow != Glow.Wound;
            _flash.Clear();
            _flash.SetFloat(FlashId, parry && CanapRena.Core.GameOptions.ReducedFlashes ? 0.6f : 1f);
            _flash.SetFloat(LineFlashId, parry ? 1f : 0f);
            _flash.SetColor(FlashColorId, glow == Glow.Caught ? Gold : Color.white);
            r.SetPropertyBlock(_flash);
        }

        void Update()
        {
            var sim = _agent != null ? _agent.Simulation : null;
            UpdateGlow(sim);
            if (sim == null || _animator.speed == 0f) { _held = sim != null; return; } // speed 0: hit-stop, the pose is frozen
            float dt = Time.deltaTime;
            if (_host == null) { _host = GameplayWorldHost.Instance; if (_host != null) _host.GameplayEventRaised += OnEvent; }
            if (_clips == null) return;
            string model = WeaponModels.NameOf(sim.Kit != null ? sim.Kit.Weapon : null);
            if (model != _model) Take(model);
            StepBare(sim);
            StepDown(sim, dt);
            StepDash(sim, dt);
            _sinceBlow += dt;
            StepCut(sim, dt);
            StepRun(sim, dt);
            StepStrike(sim, dt);
            StepSpell(sim, dt);
            StepLean(sim, dt);
            _hurtTime += dt; _parriedTime += dt; _counterTime += dt;
            bool stunned = sim.IsStunned && sim.State == PlayerLifeState.Alive;
            _dazed = Mathf.MoveTowards(_dazed, stunned ? 1f : 0f, dt / (stunned ? 0.06f : 0.18f));
            _sway += dt * SwayPace * 360f;
            float up = 1f - Mathf.Max(FallWeight, DeathWeight);
            // at once in, eased out: the end of the clip is already the guard
            _animator.SetLayerWeight(4, (sim.Action == PlayerAction.Dash ? DashWeight : Mathf.SmoothStep(0f, 1f, DashWeight)) * up);
            _animator.SetLayerWeight(5, FallWeight);
            _animator.SetLayerWeight(6, DeathWeight);
            _animator.SetLayerWeight(7, SpellWeight * up);
            _animator.Play(DashState, 4, _dashTime / DashClip);
            _animator.Play(FallState, 5, Mathf.Min(_fallTime / FallClip, 1f));
            _animator.Play(_onFace ? DeathFront : DeathBack, 6, Mathf.Min(_deathTime / DeathClip, 1f));
            _animator.Play(_onGround ? GroundSpell : Spell, 7, Mathf.Min(_spellTime / SpellClip, 1f));
            _animator.SetLayerWeight(1, Mathf.SmoothStep(0f, 1f, Running)); // eased: no snap when the legs start and stop
            _animator.SetLayerWeight(2, StrikeWeight * (1f - Running));
            _animator.SetLayerWeight(3, StrikeWeight * Running);
            _animator.Play(_run, 1, _phase);
            _animator.Play(_gesture.State, 2, _strikeTime / _gesture.Length);
            _animator.Play(_gesture.State, 3, _strikeTime / _gesture.Length);
        }

        /// <summary>The end of a blow is cut by the run as soon as the simulation frees the legs; never the blow itself.</summary>
        void StepCut(PlayerSimulation sim, float dt)
        {
            if (sim.IsStriking && sim.CurrentStrikeId != _cutId) { _cutId = sim.CurrentStrikeId; _cut = 0f; }
            // the player who has thrown his disc runs at once: the gesture ends sooner than standing
            bool thrown = _throwing && !sim.IsStriking && _strikeTime > ThrownEnd;
            bool goes = (sim.StrikeReleased || thrown) && sim.MoveVelocity.sqrMagnitude > 1f || !sim.IsStriking && _cut > 0f && StrikeWeight > 0f;
            _cut = goes ? Mathf.MoveTowards(_cut, 1f, dt / HandOver) : sim.IsStriking ? _cut : 0f;
            if (_cut >= 1f) _throwing = false;
            if (_cut > 0f) _sinceBlow = 9f;
            if (_cut > 0f || _throwing) { _body = Vector3.MoveTowards(_body, _legs, 60f * dt); } // the run is back: no more feet of the blow, nor the lean of a start
            _low = Mathf.MoveTowards(_low, sim.IsStriking && sim.DashBlow && _cut <= 0f && sim.ActionTime < sim.Kit.Weapon.startup + sim.Kit.Weapon.active + sim.Kit.Weapon.recovery * 0.6f ? 1f : 0f, dt / (sim.DashBlow && sim.IsStriking ? 0.05f : 0.16f));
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
            float yaw = 0f;
            _legs = speed > 0f ? want.normalized * speed : Vector3.zero;
            if (_down) yaw = _deathYaw;
            else if (DashWeight > 0f) yaw = _dashYaw; // the whole body goes with the dash, no stepping back
            else if (runs) yaw = Vector3.SignedAngle(_agent.transform.forward, want, Vector3.up); // the model looks where the player aims, the legs go where he goes
            else if (RunWeight <= 0f && !_stepping && _phase != PushA && _phase != PushB) { _otherFoot = !_otherFoot; _phase = _otherFoot ? PushB : PushA; } // not always the same foot first
            WantSteps(sim, runs, yaw, dt);
            if (_stepping && !_down && DashWeight <= 0f) yaw = Opens * Mathf.Sin(yaw * Mathf.Deg2Rad) * (1f - StrikeWeight);
            _legYaw = Mathf.MoveTowardsAngle(_legYaw, yaw, 900f * dt);
            transform.localRotation = Quaternion.Euler(0f, _legYaw, 0f);
            float was = _phase, step = _stepping ? 0f : Mathf.Min(speed / RunSpeed, 1.7f) * dt / RunCycle;
            _phase = Mathf.Repeat(_phase + step, 1f);
            if (runs && !_stepping && DashWeight <= 0f && (Crosses(was, step, FootA) || Crosses(was, step, FootB))) FootPlanted?.Invoke(sim.Id);
        }

        /// <summary>Does the run fit what the player does? If not, the feet step by themselves until they are back under the body.</summary>
        void WantSteps(PlayerSimulation sim, bool runs, float yaw, float dt)
        {
            float look = _agent.transform.eulerAngles.y, turn = dt > 0f ? Mathf.Abs(Mathf.DeltaAngle(_lastLook, look)) / dt : 0f;
            _lastLook = look;
            _turning = turn > 50f && !runs ? 0.1f : _turning - dt;
            _aside = runs && Mathf.Abs(yaw) > (_aside ? AsideTo : AsideFrom);
            // between two blows of the dagger, and while the arm finishes to throw the disc, the feet go on
            bool blow = _cut <= 0f && (sim.IsStriking || _sinceBlow < RepeatGap || _throwing && StrikeWeight > 0.5f), lunges = sim.IsStriking && sim.Kit.Weapon != null && sim.Kit.Weapon.lunge != null && sim.Kit.Weapon.lunge.Length > 0;
            bool can = !_down && sim.State == PlayerLifeState.Alive && sim.Action != PlayerAction.Dash && DashWeight < 0.3f;
            bool want = can && (runs ? blow || _aside : blow && lunges || _cut <= 0f && _gesture.OwnFeet && StrikeWeight > 0f || _turning > 0f || RunWeight > 0f || _stepping && !_steps.AtRest); // the run that stops: the feet catch the body, they do not slide back to the guard
            if (want && !_stepping) _begun = false;
            // the run goes on from the foot that carries the body
            if (!want && _stepping && runs) _phase = (_steps.LeftCarries ? FootA : FootB) + 0.1f;
            _stepping = want;
            _stepped = can ? Mathf.MoveTowards(_stepped, want ? 1f : 0f, dt / (want ? StepsIn : StepsOut)) : 0f;
            _feetOwn = want ? 1f : can ? Mathf.MoveTowards(_feetOwn, 0f, dt / StepsOut) : 0f;
        }

        /// <summary>The feet of the steps, over those of the clip.</summary>
        void PlaceFeet(Quaternion facing, float dt, float up)
        {
            float own = Mathf.SmoothStep(0f, 1f, _feetOwn) * up;
            if (own <= 0f) return;
            var centre = _agent.transform.position;
            float floor = transform.position.y;
            _pose.Feet(out var balls, out var yaws);
            if (!_begun)
            {
                _begun = true;
                for (int i = 0; i < 2; i++) _steps.Start(i, _pose.ShownBalls[i], _pose.ShownYaws[i], _pose.ShownHeels[i], floor, _legs, centre);
            }
            if (_stepping)
            {
                var sim = _agent.Simulation;
                bool strikes = sim.IsStriking && _cut <= 0f, slides = strikes && sim.DashBlow && sim.Action == PlayerAction.StrikeRecovery;
                // the player is shown one step of the simulation late: so is what is left of his lunge
                float at = sim.ActionTime + Mathf.Clamp(Time.time - Time.fixedTime, 0f, Time.fixedDeltaTime) - Time.fixedDeltaTime;
                var left = strikes ? sim.LungeLeft(at) : Vector3.zero;
                // held on the run (the dagger): faster than the steps of the clip, the feet run under it. Not under a whole turn.
                bool rushes = _gesture.OwnFeet && _gesture.Lunge < 0.5f && _legs.magnitude > 2f;
                if (rushes)
                {
                    var w = sim.Kit.Weapon; // none before the first choice
                    var way = _legs + (strikes && w != null ? sim.ActionDirection * (sim.LungeLength / (w.startup + w.active + w.recovery)) : Vector3.zero);
                    _steps.Step(dt, way, facing, centre, balls, yaws);
                }
                else if (_gesture.OwnFeet && StrikeWeight > 0f && _cut <= 0f && _parriedTime > 0.6f) _steps.Follow(dt, _legs, centre, floor, balls, yaws, left - facing * Vector3.forward * _gesture.LungeLeft(_strikeTime), slides);
                else _steps.Step(dt, _legs, facing, centre, balls, yaws, left, strikes ? Mathf.Clamp((sim.Kit.Weapon != null ? sim.Kit.Weapon.startup : sim.Tuning.strikeStartup) - sim.ActionTime, 0.08f, 0.15f) : 0f, slides);
                if (_steps.Landed && _legs.sqrMagnitude > 0.25f) FootPlanted?.Invoke(_agent.Simulation.Id);
            }
            var hips = _pose.Hips.position;
            _steps.Get(0, hips, _legs, out var ballL, out float yawL, out float heelL);
            _steps.Get(1, hips, _legs, out var ballR, out float yawR, out float heelR);
            // the hips follow the feet: they turn with the one in front, and rise over each step
            float ahead = Vector3.Dot(ballL - ballR - (balls[0] - balls[1]), facing * Vector3.forward), moving = _steps.Follows ? 0f : Mathf.Clamp01(_legs.magnitude / 2f) * own;
            _pose.TwistHips(Mathf.Clamp(ahead * 24f, -10f, 10f) * moving * (1f - 0.5f * StrikeWeight));
            _pose.MoveHips(Vector3.up * ((_steps.Lift - 0.6f) * 0.035f * moving));
            _pose.PlaceFoot(0, ballL, yawL, heelL, own, _steps.Carries(0));
            _pose.PlaceFoot(1, ballR, yawR, heelR, own, _steps.Carries(1));
        }

        /// <summary>The blow of the weapon. Those that come in a chain go on from where the last one ended, when it follows closely enough.</summary>
        void ChooseBlow(PlayerSimulation sim, float dt)
        {
            if (sim.CurrentStrikeId != _strikeId)
            {
                bool follows = _sinceBlow < RepeatGap && _gesture.End != null && StrikeWeight > 0.9f;
                _strikeId = sim.CurrentStrikeId;
                _blow = HeroGesture.Of(_model, sim.StrikeRank);
                // the poses are the same from one to the next: nothing to join, unless the way back had begun
                Choose(_blow, follows ? 0f : 0.07f);
                if (follows) _strikeTime = 0f;
            }
            else Choose(_blow, 0.06f);
            _sinceBlow = 0f;
        }

        /// <summary>A chain after its blow: engaged while another may come, then back to the guard with the feet of the clip; on the run, the run takes over.</summary>
        bool StepBlowEnd(PlayerSimulation sim, bool free, float dt)
        {
            bool engaged = _gesture.End != null, ends = !engaged && _gesture.OwnFeet;
            if (StrikeWeight <= 0f || !engaged && !ends) return false;
            if (free && engaged && sim.StrikeHeld && _sinceBlow < RepeatGap) return true;
            if (!free || _cut > 0f || _legs.sqrMagnitude > 1f || _hurtTime < 0.1f) { StrikeWeight = Mathf.Min(Mathf.MoveTowards(StrikeWeight, 0f, dt / HandOver), 1f - _cut); return true; }
            if (engaged) { Choose(_gesture.End, 0f); _strikeTime = 0f; }
            else if (_strikeTime >= _gesture.Length * 0.99f) return false;
            Show(_strikeTime + dt, dt);
            return true;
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
            DashWeight = Mathf.MoveTowards(DashWeight, 0f, dt / (sim.IsStriking ? 0.05f : DashOut)); // a blow out of the dash shows at once
        }

        void StepSpell(PlayerSimulation sim, float dt)
        {
            if (_spells < 0) _spells = sim.SpellsCast;
            if (sim.SpellsCast != _spells) { _spells = sim.SpellsCast; _spellTime = 0f; _onGround = OnTheGround(sim); _leanSpeed += _agent.transform.forward * SpellPush; }
            else _spellTime = Mathf.Min(_spellTime + dt, SpellClip);
            for (int i = 0; i < _cooldowns.Length; i++) _cooldowns[i] = sim.SpellCooldown(i);
            // the hand is out at once, holds, then comes back: the shot is already gone
            float t = _spellTime;
            SpellWeight = t >= SpellClip ? 0f : Mathf.Min(Mathf.Clamp01(t / 0.04f + 0.8f), 1f - Mathf.SmoothStep(0f, 1f, (t - 0.18f) / (SpellClip - 0.18f)));
        }

        /// <summary>The spell just cast is laid on the ground (a zone, a wall, a burst): the hand goes down instead of out.</summary>
        bool OnTheGround(PlayerSimulation sim)
        {
            for (int i = 0; i < _cooldowns.Length; i++)
            {
                if (sim.SpellCooldown(i) <= _cooldowns[i]) continue;
                var spell = sim.Kit != null ? sim.Kit.Spell(i) : null;
                return spell != null && ((spell.form & (SpellForm.Zone | SpellForm.Wall | SpellForm.Well | SpellForm.Burst)) != 0 || spell.shape is FallingWallShape || spell.shape is WaveShape || spell.shape is ZigzagShape);
            }
            return false;
        }

        void StepDown(PlayerSimulation sim, float dt)
        {
            if (sim.State == PlayerLifeState.Alive)
            {
                if (_down) { _down = _fell = false; FallWeight = DeathWeight = DashWeight = 0f; _fallTime = _deathTime = 0f; _dashTime = DashClip; _legYaw = 0f; _hurtTime = _parriedTime = _counterTime = 9f; _body = _legs; _lean = _leanSpeed = Vector3.zero; } // back for a new round
                return;
            }
            if (!_down)
            {
                _down = true; DashWeight = 0f; _spellTime = SpellClip;
                // it falls the way the blow pushes: on its back, or on its face when hit from behind
                var push = _hitDirection.sqrMagnitude > 1e-4f && _hurtTime < 0.5f ? _hitDirection : -_agent.transform.forward;
                float to = Vector3.SignedAngle(_agent.transform.forward, push, Vector3.up);
                _onFace = Mathf.Abs(to) < 80f;
                _deathYaw = sim.State == PlayerLifeState.Falling ? 0f : _onFace ? to : Mathf.DeltaAngle(180f, to);
            }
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

        void StepLean(PlayerSimulation sim, float dt)
        {
            // the legs start, stop and turn at once; the weight of the body follows, so it leans into the change
            // a blow slows the player: that is not a stop, the body must not be held back while it strikes
            if (sim.IsStriking) _body = Vector3.ClampMagnitude(_body, _legs.magnitude);
            _body = Vector3.Lerp(_body, _legs, 1f - Mathf.Exp(-dt / LeanTime));
            var lean = sim.State == PlayerLifeState.Alive && DashWeight < 0.5f ? Vector3.ClampMagnitude((_legs - _body) * LeanRate, LeanMost) : Vector3.zero;
            for (float left = dt; left > 1e-5f; left -= 1f / 120f)
            {
                float step = Mathf.Min(left, 1f / 120f);
                _leanSpeed += ((lean - _lean) * (LeanPace * LeanPace) - _leanSpeed * (2f * LeanDamping * LeanPace)) * step;
                _lean += _leanSpeed * step;
            }
        }

        /// <summary>The blow, the parry or the pose shown on the layers of the strike.</summary>
        void Choose(HeroGesture gesture, float join = 0.07f)
        {
            if (gesture == _gesture && _strikeTrack != null) return;
            if (StrikeWeight > 0.15f && join > 0f) _pose?.Join(join);
            _gesture = gesture;
            _strikeTrack = _clips.Find(gesture.Name);
        }

        /// <summary>The parry: the weapon is up during the window, then the guard stays open if it caught nothing.</summary>
        bool StepParry(PlayerSimulation sim, float ahead, float dt)
        {
            if (sim.State != PlayerLifeState.Alive || sim.Action != PlayerAction.Parry && sim.Action != PlayerAction.ParryRecovery) return false;
            var g = HeroGesture.Parry;
            Choose(g);
            float window = Mathf.Max(0.02f, sim.Kit.Stats(Carrier.Parry).Get(StatIds.ParryWindow, AugTag.DEF)), open = Mathf.Max(0.02f, sim.Tuning.parryMissRecovery), t = sim.ActionTime + ahead;
            Show(sim.Action == PlayerAction.Parry ? g.Startup * Mathf.Min(1f, t / window) : Mathf.Lerp(g.Startup, g.Length, t / open), dt);
            return true;
        }

        /// <summary>The round is won and the winner stands still: he shows it, until he moves.</summary>
        bool StepVictory(PlayerSimulation sim, float dt)
        {
            var round = _host != null ? _host.Round : null;
            bool won = round != null && sim.State == PlayerLifeState.Alive && sim.Action == PlayerAction.None && SpellWeight <= 0f
                && (round.Phase == RoundPhase.MatchEnd ? round.MatchWinnerId == sim.Id : round.Phase == RoundPhase.RoundEnd && round.LastRoundWinnerId == sim.Id);
            _idle = won && RunWeight <= 0f ? _idle + dt : 0f;
            if (_idle < 0.2f) return false;
            Choose(HeroGesture.Victory);
            float t = _idle - 0.2f, end = _gesture.Length, breath = 0.6f; // then he breathes: the end of the clip, back and forth
            Show(t < end ? t : end - breath * Mathf.SmoothStep(0f, 1f, Mathf.PingPong((t - end) / breath * 0.6f, 1f)), dt * 0.25f);
            return true;
        }

        /// <summary>A blow that met a weapon: the one who struck is thrown open, the one who parried pushes back. A new action ends it at once.</summary>
        bool StepClash(PlayerSimulation sim, float dt)
        {
            if (sim.State != PlayerLifeState.Alive || sim.Action == PlayerAction.Dash) return false;
            if (sim.IsStunned)
            {   // thrown open, he stays so and reels; the end of the clip brings him back
                if (_parriedTime >= HeroGesture.Parried.Length) _parriedTime = 0f;
                _parriedTime = Mathf.Min(_parriedTime, Reels);
                Choose(HeroGesture.Parried); Show(_parriedTime, dt);
                return true;
            }
            if (_parriedTime < HeroGesture.Parried.Length && (!sim.IsStriking || sim.CurrentStrikeId == _parriedStrike)) { Choose(HeroGesture.Parried); Show(_parriedTime, dt); return true; }
            if (_counterTime < HeroGesture.Counter.Length && !sim.IsStriking) { Choose(HeroGesture.Counter); Show(_counterTime, dt); return true; }
            return false;
        }

        void StepStrike(PlayerSimulation sim, float dt)
        {
            var weapon = sim.Kit != null ? sim.Kit.Weapon : null;
            bool throws = weapon != null && weapon.kind == WeaponKind.Disc;
            bool free = sim.State == PlayerLifeState.Alive && sim.Action != PlayerAction.Dash;
            float ahead = Mathf.Clamp(Time.time - Time.fixedTime, 0f, Time.fixedDeltaTime);
            if (StepClash(sim, dt) || StepParry(sim, ahead, dt)) { _throwing = _catching = false; return; }
            if (!sim.IsStriking)
            {
                if (StepVictory(sim, dt)) return;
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
                    Choose(HeroGesture.Reload);
                    Show(_gesture.Length * (1f - Mathf.Max(0f, sim.ReloadRemaining - ahead) / weapon.reloadSeconds), dt * 0.4f);
                    return;
                }
                if (StepBlowEnd(sim, free, dt)) return;
                StrikeWeight = Mathf.MoveTowards(StrikeWeight, 0f, dt / StrikeOut);
                return;
            }
            _throwing = throws;
            _catching = false;
            _discOut = false;
            ChooseBlow(sim, dt);
            var g = _gesture;
            // The three phases of the clip are stretched on those of the simulation, whatever the tuning.
            float startup = weapon != null ? weapon.startup : sim.Tuning.strikeStartup, active = weapon != null ? weapon.active : sim.Tuning.strikeActive,
                recovery = weapon != null ? weapon.recovery : sim.Tuning.strikeRecovery;
            float t = sim.ActionTime + ahead, from = g.Startup, time;
            if (g == HeroGesture.Bow)
            {
                bool drawing = sim.Action == PlayerAction.StrikeStartup;
                if (drawing) _loosed = sim.BowCharge > 0f ? Mathf.Lerp(g.Startup, HeroGesture.FullDraw, Mathf.Clamp01(sim.BowCharge / Mathf.Max(0.01f, weapon.chargeSeconds))) : g.Startup * Mathf.Clamp01(t / Mathf.Max(startup, 1e-4f));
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
            if (clipTime < _strikeTime - 0.1f && StrikeWeight > 0.15f) _pose?.Join(0.06f); // the next blow starts before the end of this one
            _strikeTime = clipTime;
            // it hands over to the guard at the end
            StrikeWeight = Mathf.Min(Mathf.MoveTowards(StrikeWeight, 1f, dt / StrikeIn), _gesture.Hold >= _gesture.Length ? 1f : 1f - Mathf.SmoothStep(0f, 1f, (_strikeTime - _gesture.Hold) / (_gesture.Length - _gesture.Hold)));
            StrikeWeight = Mathf.Min(StrikeWeight, 1f - _cut);
        }

        /// <summary>The arm goes to the disc that comes back, so that the hand closes on it when it is there. True while it waits for it.</summary>
        bool StepDisc(PlayerSimulation sim, bool throws, float ahead)
        {
            var host = GameplayWorldHost.Instance;
            var disc = throws && host != null && host.World != null ? host.World.DiscOf(sim.Id) : null;
            if (disc == null)
            {
                if (_discOut && _catching) _strikeTime = Mathf.Max(_strikeTime, HeroGesture.Catch.Startup); // in the hand
                _discOut = false;
                return false;
            }
            _discOut = true;
            if (disc.Phase != DiscPhase.Returning) return false;
            var way = disc.Position - sim.Position;
            way.y = 0f;
            float left = Mathf.Max(0f, way.magnitude - sim.HitRadius - 0.4f) / Mathf.Max(1f, sim.Kit.Weapon.discReturnSpeed) - ahead;
            if (left >= HeroGesture.Catch.Startup) return false;
            _throwing = false;
            _catching = true;
            Choose(HeroGesture.Catch);
            Show(Mathf.Min(HeroGesture.Catch.Startup - left, HeroGesture.Catch.Startup), Time.deltaTime);
            return true;
        }

        void LateUpdate()
        {
            if (_pose == null || _agent == null || _agent.Simulation == null) return; // also during a hit-stop: the animator writes the frozen pose again every frame
            var facing = _agent.transform.rotation;
            float run = Mathf.SmoothStep(0f, 1f, Running), up = (1f - DashWeight) * (1f - Mathf.Max(FallWeight, DeathWeight)), blow = StrikeWeight * run * up;
            _pose.Begin();
            // The legs are turned toward the movement: the torso comes back toward the aim. In a blow on the run it takes the turn, the tilt and
            // the weight that the whole body has in the clip, and the hips go with it.
            var torso = Quaternion.AngleAxis(-_legYaw * up, Vector3.up);
            if (blow > 0f && _strikeTrack != null) torso = Quaternion.Slerp(torso, _pose.HipsTo(facing * _strikeTrack.Hips(_strikeTime)), blow);
            if (Quaternion.Angle(torso, Quaternion.identity) > 0.1f) _pose.TurnTorso(torso, Mathf.Lerp(HipsAim, HipsBlow, blow), Mathf.Lerp(HipsAim, 1f, blow));
            if (blow > 0f && _strikeTrack != null && _guardTrack != null)
            {
                var weight = _strikeTrack.HipsAt(_strikeTime) - _guardTrack.hipsAt[0];
                _pose.MoveHips(facing * new Vector3(weight.x * 0.8f, Mathf.Clamp(weight.y * 0.8f, -0.18f, 0.04f), weight.z * 0.95f) * blow);
            }
            float dt = _animator.speed > 0f ? Time.deltaTime : 0f;
            PlaceFeet(facing, dt, up);
            if (_aside && _legs.sqrMagnitude > 0.1f) _pose.Lean(Quaternion.AngleAxis(Aslant * _stepped * (1f - StrikeWeight) * up * _legs.magnitude / RunSpeed, Vector3.Cross(Vector3.up, _legs)));
            if (_low > 0f)
            {
                float low = Mathf.SmoothStep(0f, 1f, _low) * StrikeWeight * up;
                _pose.Lean(Quaternion.AngleAxis(DashBlowLean * low, facing * Vector3.right));
                _pose.MoveHips(Vector3.down * (DashBlowSink * low));
            }
            if (_lean.sqrMagnitude > 0.01f)
            {
                _pose.Lean(Quaternion.AngleAxis(_lean.magnitude * up, Vector3.Cross(Vector3.up, _lean)));
                _pose.MoveHips(Vector3.down * (0.08f * up * _lean.magnitude / LeanMost)); // the knees take the change
            }
            float steady = _runLean * run * (1f - StrikeWeight) * up;
            if (Mathf.Abs(steady) > 0.1f) _pose.Lean(Quaternion.AngleAxis(steady, facing * Vector3.right));
            if (_dazed > 0f)
            {
                var way = facing * Quaternion.AngleAxis(_sway, Vector3.up) * Vector3.right;
                _pose.Lean(Quaternion.AngleAxis(SwayBody * _dazed * up, way));
                _pose.Head.rotation = Quaternion.AngleAxis(SwayHead * _dazed * up, way) * _pose.Head.rotation;
            }
            React(facing, up);
            StayOutOfWalls(up);
            _pose.PlantFeet();
            if (SpellWeight > 0f && _armL != null && _handL != null)
            {
                // the free hand points where the spell goes, whatever the stance
                var from = _handL.position - _armL.position;
                var to = _agent.transform.forward * new Vector2(from.x, from.z).magnitude + Vector3.up * from.y;
                _armL.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(from, to), SpellWeight * up) * _armL.rotation;
            }
            _pose.End(dt, Mathf.Max(run, _feetOwn) * up);
            if (_dazed > 0f || _stars != null)
            {
                if (_stars == null) _stars = HeroDaze.Create(transform);
                _stars.Show(_pose.Head.position, _agent.transform.lossyScale.x, _dazed * up);
            }
        }

        /// <summary>The player stops at a wall, his head goes on with the blow: the hips hold back so that it stays on this side.</summary>
        void StayOutOfWalls(float up)
        {
            var terrain = _host != null && _host.World != null ? _host.World.Terrain : null;
            var centre = _agent.transform.position;
            var head = _pose.Head.position;
            var way = new Vector3(head.x - centre.x, 0f, head.z - centre.z);
            float far = way.magnitude, back = 0f;
            if (terrain != null && up > 0f && far > 0.1f)
            {
                way /= far;
                float end = far + HeadRoom, free = 0f, solid = -1f;
                bool Solid(float d) => terrain.IsBlockedAt(centre.x + way.x * d, centre.z + way.z * d, head.y - 0.05f, head.y + 0.2f, out _);
                for (float d = 0.2f; solid < 0f && free < end; d += 0.2f)
                {
                    d = Mathf.Min(d, end);
                    if (Solid(d)) solid = d; else free = d;
                }
                if (solid >= 0f)
                {
                    for (int i = 0; i < 5; i++) { float middle = (free + solid) * 0.5f; if (Solid(middle)) solid = middle; else free = middle; }
                    back = Mathf.Min(end - free, far) * up;
                }
            }
            _heldBack = Mathf.MoveTowards(_heldBack, back, GiveWay * Time.deltaTime);
            if (_heldBack > 0.001f && far > 0.1f) _pose.ShiftHips(way * -_heldBack);
        }

        /// <summary>The weight of a reaction that began this many seconds ago: whole, then eased out over its last third.</summary>
        static float Shown(float time, HeroClips.Track track) => track == null || time >= track.length ? 0f : 1f - Mathf.SmoothStep(0f, 1f, (time / track.length - 0.66f) / 0.34f);

        void React(Quaternion facing, float up)
        {
            float arms = 1f - 0.65f * StrikeWeight; // the blow goes on: the arms keep it readable
            var clips = _hurtHeavy ? _heavy : _light;
            float hurt = Shown(_hurtTime, clips[0]) * _hurtForce * up;
            if (hurt > 0f)
            {
                // two of the four sides, by the angle the blow comes from
                float side = _hurtAngle / 90f;
                int a = (int)side % 4;
                float b = side - (int)side;
                _pose.Add(clips[a], _hurtTime, hurt * (1f - b), arms, facing);
                _pose.Add(clips[(a + 1) % 4], _hurtTime, hurt * b, arms, facing);
            }
            // the shoulder and the chest go behind the hand that casts; a blow struck at the same time keeps the body
            var spell = _onGround ? _groundTrack : _spellTrack;
            if (SpellWeight > 0f && spell != null) _pose.Add(spell, _spellTime, Shown(_spellTime, spell) * up * (1f - 0.7f * StrikeWeight), 0f, facing);
        }
    }
}
