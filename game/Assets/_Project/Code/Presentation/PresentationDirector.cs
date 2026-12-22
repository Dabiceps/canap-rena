using System.Collections.Generic;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>
    /// Presentation entry point, hooked at launch (no scene change). Finds the GameplayWorldHost and the PlayerAgents
    /// by polling (the scene may be reloaded on replay), tints the players, and turns GameplayEvents into short pooled
    /// effects (<see cref="FxPool"/>). One-way: the simulation never knows this code.
    /// </summary>
    public sealed class PresentationDirector : MonoBehaviour
    {
        const float ScanInterval = 0.4f;
        const float TorsoHeight = 0.8f;

        static readonly Color FlashColor = new Color(1f, 1f, 1f, 1f);
        static readonly Color SparkColor = new Color32(0xFF, 0xF2, 0xC0, 0xFF);
        // Effect colours follow the element (client decision), never the player: see PlaceholderView.
        static readonly Color CastColor = PlaceholderView.Magic;
        static readonly Color ExplosionColor = PlaceholderView.Magic;
        static readonly Color ZoneColor = PlaceholderView.Magic;
        static readonly Color FireColor = PlaceholderView.Fire;
        static readonly Color FrostColor = PlaceholderView.Frost;
        static readonly Color ShockColor = PlaceholderView.Shock;

        readonly Dictionary<int, PlayerAgent> _agents = new Dictionary<int, PlayerAgent>();
        readonly HashSet<PlayerAgent> _decorated = new HashSet<PlayerAgent>();
        readonly List<PlayerAgent> _stale = new List<PlayerAgent>();
        readonly List<GameplayEvent> _strikes = new List<GameplayEvent>();
        readonly Dictionary<int, Material> _playerMaterials = new Dictionary<int, Material>();
        FxPool _pool;
        PlaceholderView _placeholders;
        FeelController _feel;
        GameplayWorldHost _host;
        float _nextScan;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindAnyObjectByType<PresentationDirector>() != null) return;
            var go = new GameObject("PresentationDirector");
            DontDestroyOnLoad(go);
            go.AddComponent<PresentationDirector>();
        }

        void Awake()
        {
            _pool = new FxPool(transform);
            _placeholders = new PlaceholderView(transform);
            _feel = gameObject.AddComponent<FeelController>();
            _feel.Fader.Agents = _agents;
        }

        void OnDestroy() => Unsubscribe();

        void Unsubscribe()
        {
            if (_host != null) _host.GameplayEventRaised -= OnEvent;
            _host = null;
        }

        void Update()
        {
            if (Time.unscaledTime >= _nextScan)
            {
                _nextScan = Time.unscaledTime + ScanInterval;
                Scan();
            }
            StepStrikes();
            _pool.Tick(Time.deltaTime);
            _placeholders.Tick(_host != null ? _host.World : null, Time.deltaTime);
        }

        static readonly string[] EventNames = { "", "Pluie de mÃ©tÃ©ores", "Poulet dorÃ©", "Rafale", "Sol qui respire", "Surcharge", "Coupure de courant" };
        GUIStyle _banner;

        // Placeholder announcement of the arena events, until the HUD has its own.
        void OnGUI()
        {
            var arena = _host != null ? _host.World?.Arena : null;
            if (arena == null || arena.Kind == ArenaEventKind.None || !arena.Announced || arena.Finished) return;
            if (arena.Running && _host.Round != null && _host.Round.RoundTime > arena.StartTime + 2f) return;
            if (_banner == null) _banner = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            _banner.fontSize = Mathf.Max(16, Screen.height / 18);
            var area = new Rect(0f, Screen.height * 0.14f, Screen.width, Screen.height * 0.1f);
            _banner.normal.textColor = Color.black;
            GUI.Label(new Rect(area.x + 2f, area.y + 2f, area.width, area.height), EventNames[(int)arena.Kind], _banner);
            _banner.normal.textColor = Color.white;
            GUI.Label(area, EventNames[(int)arena.Kind], _banner);
        }

        void Scan()
        {
            if (_host == null)
            {
                _host = FindAnyObjectByType<GameplayWorldHost>();
                if (_host != null) _host.GameplayEventRaised += OnEvent;
            }

            _stale.Clear();
            foreach (var a in _decorated) if (a == null) _stale.Add(a);
            for (int i = 0; i < _stale.Count; i++) _decorated.Remove(_stale[i]);

            var agents = FindObjectsByType<PlayerAgent>(FindObjectsSortMode.None);
            _agents.Clear();
            for (int i = 0; i < agents.Length; i++)
            {
                var a = agents[i];
                if (a.Simulation == null) continue;
                _agents[a.Simulation.Id] = a;
                if (_decorated.Add(a)) Decorate(a, a.Simulation.Id);
            }
        }

        void Decorate(PlayerAgent agent, int id)
        {
            var mat = PlayerMaterial(id);
            var renderers = agent.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] is ParticleSystemRenderer) continue;
                renderers[i].sharedMaterial = mat;
            }
            FxPool.CreateGroundRing(agent.transform, mat);
        }

        Material PlayerMaterial(int id)
        {
            int key = ((id % 4) + 4) % 4;
            if (!_playerMaterials.TryGetValue(key, out var m) || m == null)
            {
                m = FxMaterials.Get(PlayerPalette.Get(key));
                _playerMaterials[key] = m;
            }
            return m;
        }

        bool TryAgentPosition(int id, out Vector3 pos)
        {
            if (_agents.TryGetValue(id, out var a) && a != null)
            {
                pos = a.transform.position;
                return true;
            }
            pos = default;
            return false;
        }

        static Color TagColor(AugTag tags, Color fallback)
        {
            if ((tags & AugTag.FIRE) != 0) return FireColor;
            if ((tags & AugTag.FROST) != 0) return FrostColor;
            if ((tags & AugTag.SHOCK) != 0) return ShockColor;
            return fallback;
        }

        /// <summary>The mark of a strike comes with the blow, not with the button: shown during the startup, it reads as the blow itself.</summary>
        void StepStrikes()
        {
            var world = _host != null ? _host.World : null;
            for (int i = _strikes.Count - 1; i >= 0; i--)
            {
                var e = _strikes[i];
                var p = world?.GetPlayer(e.PlayerId);
                bool same = p != null && p.IsStriking && p.CurrentStrikeId == e.SubjectId;
                if (same && p.Action == PlayerAction.StrikeStartup) continue;
                _strikes.RemoveAt(i);
                if (same) ShowStrike(new GameplayEvent(e.Kind, e.PlayerId, e.OtherId, e.SubjectId, e.Tags, p.Position, p.ActionDirection), world); // cancelled by a dash: no mark
            }
        }

        void ShowStrike(GameplayEvent e, GameplayWorld world)
        {
            _placeholders.OnEvent(e, world);
            if (!TryAgentPosition(e.PlayerId, out var pos)) pos = e.Position;
            var striker = world.GetPlayer(e.PlayerId);
            var weapon = striker != null && striker.Kit != null ? striker.Kit.Weapon : null;
            if (weapon != null && (weapon.kind != WeaponKind.Melee || weapon.lineWidth > 0f)) return; // a shot or a spear has its own shape
            _pool.Arc(pos + new Vector3(0f, TorsoHeight, 0f), e.Direction, PlayerPalette.Get(e.PlayerId), weapon != null ? weapon.range : 1.6f);
        }

        void OnEvent(GameplayEvent e)
        {
            if (e.Kind == GameplayEventKind.Strike) { _strikes.Add(e); return; }
            _placeholders.OnEvent(e, _host != null ? _host.World : null);
            var up = new Vector3(0f, TorsoHeight, 0f);
            Vector3 pos;
            switch (e.Kind)
            {
                case GameplayEventKind.Hit:
                {
                    if (!TryAgentPosition(e.OtherId, out pos)) pos = e.Position;
                    pos += up;
                    if (e.Continuous) { _pool.Burst(pos, TagColor(e.Tags, SparkColor), 1, 0.6f, 0.1f, 0.2f); break; } // a zone tick: a glint on the victim, no shake, no stop
                    if (!CanapRena.Core.FeelOptions.ReducedFlashes) _pool.Flash(pos, FlashColor, 0.7f, 0.05f); // small: the white of the body (HitReact) is the real flash
                    _pool.Burst(pos, SparkColor, 6, 3f, 0.12f, 0.3f);
                    _agents.TryGetValue(e.PlayerId, out var attacker);
                    _agents.TryGetValue(e.OtherId, out var victim);
                    _feel.OnHit(e.Amount, attacker, victim);
                    CanapRena.Core.HitReact.Raise(e.OtherId);
                    break;
                }
                case GameplayEventKind.Parried:
                {
                    // a white flash at the weapon of the parrier, in front of the body
                    if (!TryAgentPosition(e.PlayerId, out pos)) pos = e.Position;
                    var toward = new Vector3(e.Direction.x, 0f, e.Direction.z);
                    CanapRena.Core.HitReact.RaiseParry(e.PlayerId); // the weapon itself flashes; only a small spark at the contact
                    if (!CanapRena.Core.FeelOptions.ReducedFlashes) _pool.Flash(pos + up + toward.normalized * 0.8f, FlashColor, 0.25f, 0.06f);
                    _agents.TryGetValue(e.PlayerId, out var parrier);
                    _agents.TryGetValue(e.OtherId, out var struck);
                    _feel.OnParry(parrier, struck);
                    break;
                }
                case GameplayEventKind.Fall:
                {
                    if (!TryAgentPosition(e.PlayerId, out pos)) pos = e.Position;
                    _pool.Burst(pos + up, PlayerPalette.Get(e.PlayerId), 10, 4f, 0.2f, 0.5f);
                    break;
                }
                case GameplayEventKind.Death:
                {
                    if (!TryAgentPosition(e.PlayerId, out pos)) pos = e.Position;
                    pos += up;
                    var c = PlayerPalette.Get(e.PlayerId);
                    if (!CanapRena.Core.FeelOptions.ReducedFlashes) _pool.Ring(pos, c, 2.2f, 0.15f);
                    _feel.OnElimination();
                    _pool.Burst(pos, c, 16, 5f, 0.25f, 0.6f);
                    _pool.Burst(pos, SparkColor, 8, 6f, 0.15f, 0.5f);
                    break;
                }
                case GameplayEventKind.Cast:
                    _pool.Burst(e.Position + up, CastColor, 3, 2f, 0.12f, 0.2f);
                    break;
                case GameplayEventKind.Dash:
                    _pool.Burst(e.Position + new Vector3(0f, 0.1f, 0f), PlayerPalette.Get(e.PlayerId), 4, 1.5f, 0.15f, 0.25f);
                    break;
                case GameplayEventKind.ProjectileImpact:
                    _pool.Burst(e.Position, TagColor(e.Tags, CastColor), 6, 3f, 0.12f, 0.3f);
                    break;
                case GameplayEventKind.ZoneStarted:
                    _pool.Burst(e.Position + new Vector3(0f, 0.1f, 0f), TagColor(e.Tags, ZoneColor), 1, 0.3f, 0.25f, 0.4f);
                    break;
                case GameplayEventKind.Explosion:
                {
                    var c = TagColor(e.Tags, ExplosionColor);
                    float r = Mathf.Max(e.Amount, 0.5f);
                    _pool.Burst(e.Position + new Vector3(0f, 0.3f, 0f), c, 14, 5f, 0.2f, 0.5f);
                    break;
                }
                case GameplayEventKind.StatusApplied:
                {
                    if (!TryAgentPosition(e.OtherId, out pos)) pos = e.Position;
                    _pool.Burst(pos + up, TagColor(e.Tags, ZoneColor), 3, 1.5f, 0.12f, 0.35f);
                    break;
                }
                case GameplayEventKind.StatusLock:
                {
                    if (!TryAgentPosition(e.OtherId, out pos)) pos = e.Position;
                    _pool.Flash(pos + up, FrostColor, 1.6f, 0.3f);
                    _pool.Burst(pos + up, FrostColor, 10, 2.5f, 0.15f, 0.5f);
                    break;
                }
            }
        }
    }
}
