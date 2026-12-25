using System;
using CanapRena.Gameplay;
using CanapRena.MapArt;
using CanapRena.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CanapRena.Presentation
{
    /// <summary>
    /// Sound player, hooked at launch (no scene change). Finds the GameplayWorldHost by polling (the scene may be
    /// reloaded on replay), plays short 2D clips from a small AudioSource pool on gameplay events, and watches the round
    /// controller (countdown, go, draft pick) by polling its public state. One-way: the simulation never knows this code.
    /// The sounds of the hero (docs/audio/da/anim) hold their own delay: each file starts with its event and peaks with the image.
    /// The menus and the choice screens say what they do through UiCue; those sounds have their own sources and make room for each other (CueMix).
    /// Steps come from HeroMotion.FootPlanted and have their own sources, so they never cut a hit.
    /// Respects the <c>-mute</c> launch option (nothing is loaded, nothing plays).
    /// </summary>
    public sealed class SfxPlayer : MonoBehaviour
    {
        const int PoolSize = 16, StepPool = 4, MenuPool = 6; // FEEL §4: 16 voices, the impacts first; the steps have their own 4 sources
        const float MasterVolume = 0.6f;
        const float PitchSpread = 0.05f;
        const float ScanInterval = 0.4f;
        const float MinRepeat = 0.04f; // same clip, same moment: one play only (no stacking on multi-hits)
        const int MaxPlayers = 4;

        enum Id { Strike, Hit, Dash, Spell, Death, Explosion, Countdown, Body, Fall, Ready, Refused, Step, Go, ReadySpell, StrikeFast, Lift, Shot,
            StepSoil, StepGrass, StepWood, StepClay, StepWax,
            MenuMove, MenuConfirm, MenuBack, MenuRefused, Join, PlayerReady, Launch, LogoArrive, LogoCut, Pause, Aim, Choose, Place, Vote, VoteResult, LogoIce, LogoFire, LogoBolt, Score, Podium, Count }

        /// <summary>One line per Id. Several names = variants, never the same one twice in a row. Body is another matter than the weapon's hit: "it is him".</summary>
        static readonly string[][] ClipNames =
        {
            new[] { "epee_1", "epee_2", "epee_3" }, new[] { "touche_1", "touche_2", "touche_3" }, new[] { "dash_1", "dash_2", "dash_3" },
            new[] { "sort_geste" }, new[] { "mort" }, new[] { "explosion" }, new[] { "compte" },
            new[] { "corps_1", "corps_2", "corps_3" }, new[] { "chute" }, new[] { "pret_dash" }, new[] { "refus_combat" }, new[] { "pas_1", "pas_2", "pas_3", "pas_4", "pas_5" }, new[] { "depart" }, new[] { "pret_sort" },
            new[] { "epee_vite_1", "epee_vite_2", "epee_vite_3" }, new[] { "levee" }, new[] { "tir_1", "tir_2", "tir_3" },
            new[] { "pas_terre_1", "pas_terre_2", "pas_terre_3", "pas_terre_4", "pas_terre_5" }, new[] { "pas_herbe_1", "pas_herbe_2", "pas_herbe_3", "pas_herbe_4", "pas_herbe_5" },
            new[] { "pas_bois_1", "pas_bois_2", "pas_bois_3", "pas_bois_4", "pas_bois_5" }, new[] { "pas_argile_1", "pas_argile_2", "pas_argile_3", "pas_argile_4", "pas_argile_5" }, new[] { "pas_cire_1", "pas_cire_2", "pas_cire_3", "pas_cire_4", "pas_cire_5" },
            new[] { "ui_lame_1", "ui_lame_2", "ui_lame_3" }, new[] { "ui_valider" }, new[] { "ui_retour" }, new[] { "ui_refus" }, new[] { "ui_entree" }, new[] { "ui_pret" }, new[] { "ui_lancement" },
            new[] { "logo_arrivee" }, new[] { "logo_coupe" }, new[] { "ui_pause" }, new[] { "ui_carte_1", "ui_carte_2", "ui_carte_3" }, new[] { "ui_choisie" }, new[] { "ui_pose" },
            new[] { "ui_vote" }, new[] { "ui_resultat" }, new[] { "logo_glace" }, new[] { "logo_feu" }, new[] { "logo_foudre" }, new[] { "ui_score" }, new[] { "ui_podium" },
        };
        // the files are already balanced together (docs/audio/da): same volume for all of them, only the old explosion keeps its own
        const float Hero = 0.8f;
        // What repeats stays under what matters (hits, deaths, choices): about 3 dB lower (the files of the steps are 3 dB lower too).
        static float VolumeOf(Id id)
        {
            if (IsStep(id)) return Hero * 0.7f;
            switch (id)
            {
                case Id.Explosion: return 1f;
                case Id.Strike: case Id.StrikeFast: case Id.Lift: case Id.Shot: case Id.Dash: case Id.MenuMove: case Id.Aim: return Hero * 0.7f;
                default: return Hero;
            }
        }
        /// <summary>The score and the podium wait for the last blow to be heard (s).</summary>
        const float ScoreDelay = 0.35f;

        readonly AudioClip[][] _clips = new AudioClip[(int)Id.Count][];
        readonly int[] _lastVariant = new int[(int)Id.Count];
        readonly float[] _lastPlayed = new float[(int)Id.Count];
        AudioListener _ears;
        AudioSource[] _sources;
        /// <summary>Clip name, volume, delay of each sound started (tests and video).</summary>
        public static event Action<string, float, float> Started;
        /// <summary>A big blow has just rung: the music makes room for it.</summary>
        public static event Action Heavy;
        const float HeavyDamage = 20f;
        int _next, _nextStep, _nextMenu;
        GameplayWorldHost _host;
        StreetView _street;
        float _nextScan;
        RoundPhase _phase = RoundPhase.Idle;
        int _lastTick = -1;
        System.Random _rng;
        readonly CueMix _mix = new CueMix((int)Id.Count);
        readonly SoundGate _gate = new SoundGate((int)Id.Count, MaxPlayers);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (IsMuted()) return;
            if (FindAnyObjectByType<SfxPlayer>() != null) return;
            var go = new GameObject("SfxPlayer");
            DontDestroyOnLoad(go);
            go.AddComponent<SfxPlayer>();
        }

        internal static bool IsMuted()
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
                if (string.Equals(args[i], "-mute", StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        void Awake()
        {
            _rng = new System.Random(20260);
            for (int i = 0; i < _clips.Length; i++)
            {
                _clips[i] = Array.ConvertAll(ClipNames[i], n => Resources.Load<AudioClip>("Sfx/" + n));
                foreach (var c in _clips[i]) if (c != null) c.LoadAudioData(); // ready before the first hit
                _lastVariant[i] = -1;
                _lastPlayed[i] = -10f;
            }
            _sources = new AudioSource[PoolSize + StepPool + MenuPool + 1]; // the last one: the elements of the logo
            for (int i = 0; i < _sources.Length; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 0f; // 2D
                _sources[i] = s;
            }
            _ears = gameObject.AddComponent<AudioListener>();
            Listen();
            SceneManager.sceneLoaded += OnSceneLoaded;
            SceneManager.sceneUnloaded += OnSceneUnloaded;
            HeroMotion.FootPlanted += OnStep;
            UiCue.Raised += OnCue;
        }

        void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
            HeroMotion.FootPlanted -= OnStep;
            UiCue.Raised -= OnCue;
            if (_host != null) _host.GameplayEventRaised -= OnEvent;
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Listen();
        void OnSceneUnloaded(Scene scene) => Listen();

        // The match scenes have no AudioListener: without one nothing is heard. Everything is 2D, so listening from here is enough.
        void Listen()
        {
            _ears.enabled = false;
            foreach (var other in FindObjectsByType<AudioListener>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (other != _ears && other.enabled) return;
            _ears.enabled = true;
        }

        void Update()
        {
            if (Time.unscaledTime >= _nextScan)
            {
                _nextScan = Time.unscaledTime + ScanInterval;
                if (_host == null)
                {
                    _host = FindAnyObjectByType<GameplayWorldHost>();
                    if (_host != null) _host.GameplayEventRaised += OnEvent;
                }
            }
            WatchRound();
            WatchStrikes();
        }

        readonly StrikeCue[] _strikes = { new StrikeCue(), new StrikeCue(), new StrikeCue(), new StrikeCue() };
        readonly AudioSource[] _lifts = new AudioSource[MaxPlayers], _whooshes = new AudioSource[MaxPlayers];
        readonly System.Collections.Generic.List<AudioSource> _leaving = new System.Collections.Generic.List<AudioSource>();
        const float CutTime = 0.03f;

        // The strike is followed on the simulation and not on the press: each weapon has its own startup, and a dash may cancel it.
        void WatchStrikes()
        {
            for (int i = _leaving.Count - 1; i >= 0; i--) // cut short, without a click
            {
                _leaving[i].volume -= Time.unscaledDeltaTime * MasterVolume / CutTime;
                if (_leaving[i].volume > 0f) continue;
                _leaving[i].Stop();
                _leaving.RemoveAt(i);
            }
            var world = _host != null ? _host.World : null;
            if (world == null) return;
            foreach (var p in world.Players)
            {
                if (p.Id < 0 || p.Id >= MaxPlayers) continue;
                var weapon = p.Kit.Weapon;
                float startup = weapon != null ? weapon.startup : p.Tuning.strikeStartup;
                var order = _strikes[p.Id].Step(p.CurrentStrikeId, p.Action, p.ActionTime, startup, weapon != null && weapon.kind != WeaponKind.Melee, out float delay);
                switch (order)
                {
                    case StrikeCue.Order.Lift: _lifts[p.Id] = Play(Id.Lift); break;
                    case StrikeCue.Order.Whoosh: _whooshes[p.Id] = Play(StrikeCue.IsFast(startup) ? Id.StrikeFast : Id.Strike, delay / Mathf.Max(Time.timeScale, 0.1f)); break;
                    case StrikeCue.Order.Shot: Play(Id.Shot); break;
                    case StrikeCue.Order.Cancel: Leave(_lifts[p.Id]); Leave(_whooshes[p.Id]); break;
                }
                if (order == StrikeCue.Order.Cancel) _lifts[p.Id] = _whooshes[p.Id] = null;
            }
        }

        void Leave(AudioSource s)
        {
            if (s != null && !_leaving.Contains(s)) _leaving.Add(s);
        }

        static bool IsStep(Id id) => id == Id.Step || (id >= Id.StepSoil && id <= Id.StepWax);

        /// <summary>The names of the variants for a floor (tests).</summary>
        public static string[] StepClips(StepSurface surface) => ClipNames[(int)StepId(surface)];
        static Id StepId(StepSurface surface) => surface == StepSurface.Stone ? Id.Step : Id.StepSoil + ((int)surface - 1); // same order in both lists

        // The floor is the one of the cell under the feet; a map without its own view (plain blocks) is stone.
        void OnStep(int player)
        {
            var world = _host != null ? _host.World : null;
            var sim = world != null ? world.GetPlayer(player) : null;
            if (_street == null && _host != null) _street = FindAnyObjectByType<StreetView>();
            Play(sim != null && _street != null ? StepId(StepGround.At(_street.Map, sim.Position)) : Id.Step);
        }

        void OnEvent(GameplayEvent e)
        {
            switch (e.Kind)
            {
                case GameplayEventKind.Hit: OnHit(in e); break;
                case GameplayEventKind.Dash: Play(Id.Dash); break;
                case GameplayEventKind.Cast: Play(Id.Spell); break;
                case GameplayEventKind.Death: Heavy?.Invoke(); if (e.Cause != DeathCause.Fall) Play(Id.Death); break; // in the void, no body lands on the stone
                case GameplayEventKind.DashReady: Play(Id.Ready); break;
                case GameplayEventKind.SpellReady: if (e.Amount >= 3f) Play(Id.ReadySpell); break;
                case GameplayEventKind.PressRefused: Play(Id.Refused); break; // a dull "toc"
                case GameplayEventKind.Fall: if (InRound()) Play(Id.Fall); break; // the players also "fall" while the match is being set up
                case GameplayEventKind.Explosion: Heavy?.Invoke(); Play(Id.Explosion); break;
            }
        }

        bool InRound()
        {
            var round = _host != null ? _host.Round : null;
            return round != null && (round.Phase == RoundPhase.Active || round.Phase == RoundPhase.SuddenDeath || round.Phase == RoundPhase.RoundEnd || round.Phase == RoundPhase.MatchEnd);
        }

        // The round controller exposes its state, not an event stream, to this assembly: poll the phase.
        void WatchRound()
        {
            var round = _host != null ? _host.Round : null;
            if (round == null) { _phase = RoundPhase.Idle; return; }

            var phase = round.Phase;
            if (phase != _phase)
            {
                if (phase == RoundPhase.Countdown) _lastTick = -1;
                else if (_phase == RoundPhase.Countdown && phase == RoundPhase.Active) PlayPitched(Id.Go, 1f);
                if (phase == RoundPhase.RoundEnd) PlayMenu(Id.Score, ScoreDelay);
                else if (phase == RoundPhase.MatchEnd) PlayMenu(Id.Podium, ScoreDelay);
                _phase = phase;
            }

            if (phase == RoundPhase.Countdown)
            {
                int tick = (int)round.PhaseTime;
                if (tick != _lastTick)
                {
                    _lastTick = tick;
                    PlayPitched(Id.Countdown, 1f);
                }
            }
        }

        void OnCue(Cue cue)
        {
            var id = Id.MenuMove + (int)cue; // same order in both lists
            if (id < Id.LogoIce || id > Id.LogoBolt) { PlayMenu(id, 0f); return; }
            // outside of CueMix and of the menu voices: the ice follows the blade by 0.1 s and must be as loud as the fire and the lightning
            var clip = NextClip(id);
            if (clip != null) PlayOn(_sources[_sources.Length - 1], clip, 1f, VolumeOf(id), 0f);
        }

        void PlayMenu(Id id, float delay)
        {
            float volume = _mix.Volume((int)id, Time.unscaledTime);
            if (volume <= 0f || _sources == null) return;
            var clip = NextClip(id);
            if (clip == null) return;
            var s = _sources[PoolSize + StepPool + _nextMenu];
            _nextMenu = (_nextMenu + 1) % MenuPool;
            PlayOn(s, clip, 1f, volume * VolumeOf(id), delay);
        }

        // The weapon says "it hit", the body says "it is him": two sounds, the body lower, one pitch per player.
        void OnHit(in GameplayEvent e)
        {
            if (e.Continuous || e.PlayerId == e.OtherId) return; // zones and burns: nothing here
            float now = Time.unscaledTime;
            if (!_gate.Allow((int)Id.Hit, e.OtherId, now)) return;
            if (e.Amount >= HeavyDamage) Heavy?.Invoke();
            PlayPitched(Id.Hit, 1f + ((float)_rng.NextDouble() * 2f - 1f) * PitchSpread, gated: true);
            PlayPitched(Id.Body, 1.06f - 0.05f * Mathf.Clamp(e.OtherId, 0, MaxPlayers - 1), gated: true);
        }

        AudioSource Play(Id id, float delay = 0f)
        {
            float pitch = 1f + ((float)_rng.NextDouble() * 2f - 1f) * PitchSpread;
            return PlayPitched(id, pitch, false, delay);
        }

        AudioSource PlayPitched(Id id, float pitch, bool gated = false, float delay = 0f)
        {
            if (_sources == null) return null;
            float now = Time.unscaledTime;
            if (!gated && now - _lastPlayed[(int)id] < MinRepeat) return null;
            _lastPlayed[(int)id] = now;

            var clip = NextClip(id);
            if (clip == null) return null;

            // round robin: the oldest sound is stolen when all are busy
            AudioSource s;
            if (IsStep(id)) { s = _sources[PoolSize + _nextStep]; _nextStep = (_nextStep + 1) % StepPool; }
            else { s = _sources[_next]; _next = (_next + 1) % PoolSize; }
            _leaving.Remove(s);
            PlayOn(s, clip, pitch, VolumeOf(id), delay);
            return s;
        }

        // A variant, never the same one twice in a row.
        AudioClip NextClip(Id id)
        {
            var clips = _clips[(int)id];
            int v = clips.Length == 1 ? 0 : _lastVariant[(int)id] < 0 ? _rng.Next(clips.Length) : (_lastVariant[(int)id] + 1 + _rng.Next(clips.Length - 1)) % clips.Length;
            _lastVariant[(int)id] = v;
            return clips[v];
        }

        static void PlayOn(AudioSource s, AudioClip clip, float pitch, float volume, float delay)
        {
            s.clip = clip;
            s.pitch = pitch;
            s.volume = MasterVolume * volume;
            Started?.Invoke(clip.name, s.volume, delay);
            if (delay > 0f) s.PlayDelayed(delay);
            else s.Play();
        }
    }
}
