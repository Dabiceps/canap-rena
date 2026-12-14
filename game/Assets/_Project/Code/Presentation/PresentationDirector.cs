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
        // Effect families: distinct from the player palette.
        static readonly Color CastColor = new Color32(0x9B, 0x5D, 0xE5, 0xFF);   // violet: projectiles
        static readonly Color ExplosionColor = new Color32(0xE6, 0x4F, 0xB4, 0xFF); // magenta
        static readonly Color ZoneColor = new Color32(0x25, 0xD0, 0xC8, 0xFF);   // teal: trail / zone
        static readonly Color FireColor = new Color32(0xFF, 0x7F, 0x11, 0xFF);   // orange
        static readonly Color FrostColor = new Color32(0xBF, 0xEF, 0xFF, 0xFF);  // ice
        static readonly Color ShockColor = new Color32(0xC8, 0xB6, 0xFF, 0xFF);  // lavender

        readonly Dictionary<int, PlayerAgent> _agents = new Dictionary<int, PlayerAgent>();
        readonly HashSet<PlayerAgent> _decorated = new HashSet<PlayerAgent>();
        readonly List<PlayerAgent> _stale = new List<PlayerAgent>();
        readonly Dictionary<int, Material> _playerMaterials = new Dictionary<int, Material>();
        FxPool _pool;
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
            _pool.Tick(Time.deltaTime);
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

        void OnEvent(GameplayEvent e)
        {
            var up = new Vector3(0f, TorsoHeight, 0f);
            Vector3 pos;
            switch (e.Kind)
            {
                case GameplayEventKind.Strike:
                {
                    if (!TryAgentPosition(e.PlayerId, out pos)) pos = e.Position;
                    _pool.Arc(pos + up, e.Direction, PlayerPalette.Get(e.PlayerId));
                    break;
                }
                case GameplayEventKind.Hit:
                {
                    if (!TryAgentPosition(e.OtherId, out pos)) pos = e.Position;
                    pos += up;
                    _pool.Flash(pos, FlashColor, 1.3f, 0.1f);
                    _pool.Burst(pos, SparkColor, 6, 3f, 0.12f, 0.3f);
                    _agents.TryGetValue(e.PlayerId, out var attacker);
                    _agents.TryGetValue(e.OtherId, out var victim);
                    _feel.OnHit(e.Amount, attacker, victim);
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
                    _pool.Flash(pos, c, 2.2f, 0.25f);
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
                    _pool.Flash(e.Position + new Vector3(0f, 0.3f, 0f), c, r * 2f, 0.3f);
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
