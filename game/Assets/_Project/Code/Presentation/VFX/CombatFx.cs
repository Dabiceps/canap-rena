using System.Collections.Generic;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using CanapRena.Level;
using CanapRena.MapArt;
using Unity.Profiling;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>
    /// The effects of the fight: blow, blood, death, parry, trails of the weapons, dash, steps, fall. Each one is a recipe: a few layers of
    /// sprites given to <see cref="FxPool"/>. Three families that never look alike: blood is dark, wet and falls in threads; dust is pale,
    /// soft and stays low; sparks are thin, hot and quick. Looks only: reads the simulation, never writes it.
    /// </summary>
    [DefaultExecutionOrder(60)] // after HeroMotion and HeroWeapon (50): the weapon is in its final pose
    public sealed class CombatFx : MonoBehaviour
    {
        /// <summary>From this damage a blow is heavy.</summary>
        public const float HeavyFrom = 24f;
        const float Chest = 0.95f;
        const int Players = 4;

        public enum Blow { Cut, Stab, Smash, Shot, Disc, Spell }

        static readonly Vector3
            Blood = Lin(0xCE, 0x14, 0x24, 1.15f), BloodDeep = Lin(0x6E, 0x08, 0x18, 1f),
            PoolFresh = Lin(0xA6, 0x10, 0x20, 1f), PoolDry = Lin(0x5A, 0x16, 0x22, 1f),
            Steel = Lin(0xB4, 0xC0, 0xF0, 1.05f), White = Lin(0xFF, 0xF4, 0xE2, 1.6f),
            Ember = Lin(0xFF, 0x9A, 0x3C, 1.7f), EmberHot = Lin(0xFF, 0xE9, 0xB0, 3f),
            Air = Lin(0xD6, 0xDC, 0xF0, 0.9f);

        static Vector3 Lin(byte r, byte g, byte b, float strength) => FxPool.Linear(new Color32(r, g, b, 255), strength);

        struct Walker
        {
            public bool Dashing;
            public float NextPuff;
            public Vector3 Last, LastHit, Floor;
            public bool HasFloor;
            public float LastHitTime;
            public int Side;
        }

        readonly Walker[] _walkers = new Walker[Players];
        FxPool _pool;
        WeaponTrails _trails;
        Dictionary<int, PlayerAgent> _agents;
        GameplayWorldHost _host;
        StreetView _street;
        Camera _camera;
        RoundPhase _phase;
        int _terrainVersion = -1;
        float _time;

        public FxPool Pool => _pool;
        public WeaponTrails Trails => _trails;
        static readonly ProfilerMarker Work = new ProfilerMarker(ProfilerCategory.Scripts, "CombatFx.Work");
        /// <summary>Off = nothing is drawn (measures).</summary>
        public static bool Shown = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Shown = true;

        public void Init(FxPool pool, Dictionary<int, PlayerAgent> agents)
        {
            _pool = pool;
            _agents = agents;
            _trails = new WeaponTrails();
            HeroMotion.FootPlanted += OnStep;
        }

        void OnDestroy()
        {
            HeroMotion.FootPlanted -= OnStep;
            _pool?.Dispose();
        }

        public void SetHost(GameplayWorldHost host)
        {
            if (_host == host) return;
            _host = host;
            _street = null;
            _terrainVersion = -1;
            _pool.Clear();
            _trails.Clear();
        }

        void LateUpdate()
        {
            using var _ = Work.Auto();
            float dt = Time.deltaTime;
            _time += dt;
            var world = _host != null ? _host.World : null;
            _pool.Terrain = world?.Terrain;
            WatchRound();
            if (_pool.Terrain != null && _pool.Terrain.Version != _terrainVersion)
            {
                _terrainVersion = _pool.Terrain.Version;
                _pool.CheckGround();
            }
            if (world != null) for (int i = 0; i < _walkers.Length; i++)
                {
                    var p = world.GetPlayer(i);
                    FollowDash(i, p, dt);
                    if (p == null || p.State != PlayerLifeState.Alive || _pool.Terrain == null) continue;
                    if (_pool.Terrain.TryGetGroundHeight(p.Position.x, p.Position.z, out float y) && p.Position.y < y + 0.3f) { _walkers[i].Floor = p.Position; _walkers[i].HasFloor = true; }
                }
            _trails.Tick(_agents, world, dt, _pool.Rand());
            _pool.Tick(dt);

            if (_camera == null || !_camera.isActiveAndEnabled) _camera = Camera.main;
            if (_camera == null) return;
            _pool.BeginDraw(_camera);
            _trails.Draw(_pool.Air, _camera);
            if (!Shown) _pool.Hide();
            _pool.EndDraw();
        }

        // A new round starts on a clean floor.
        void WatchRound()
        {
            var phase = _host != null && _host.Round != null ? _host.Round.Phase : RoundPhase.Idle;
            if (phase == _phase) return;
            if (phase == RoundPhase.Countdown) { _pool.Clear(); _trails.Clear(); }
            _phase = phase;
        }

        // ---- helpers ----

        static bool Calm => FeelOptions.ReducedFlashes;
        float R(float from, float to) => _pool.Rand(from, to);

        static Vector3 Planar(Vector3 v) { v.y = 0f; return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.zero; }

        /// <summary>A direction inside a cone around another one: spread 0 = straight, 1 = about 45 degrees.</summary>
        Vector3 Cone(Vector3 dir, float spread)
            => (dir + new Vector3(R(-1f, 1f), R(-1f, 1f), R(-1f, 1f)) * spread).normalized;

        StepSurface Surface(Vector3 at)
        {
            if (_street == null && _host != null) _street = FindAnyObjectByType<StreetView>();
            return _street != null ? StepGround.At(_street.Map, at) : StepSurface.Stone;
        }

        // The dust has the colour of the floor it comes from, a little paler; the shade is colder.
        static void DustColors(StepSurface s, out Vector3 light, out Vector3 shade)
        {
            switch (s)
            {
                case StepSurface.Soil: light = Lin(0xF6, 0xDE, 0xB8, 1.5f); shade = Lin(0xB4, 0x90, 0x70, 1f); break;
                case StepSurface.Grass: light = Lin(0xEE, 0xF0, 0xBC, 1.4f); shade = Lin(0x96, 0xA0, 0x64, 1f); break;
                case StepSurface.Wood: light = Lin(0xF6, 0xE2, 0xC6, 1.45f); shade = Lin(0xB0, 0x8C, 0x72, 1f); break;
                case StepSurface.Clay: light = Lin(0xFF, 0xF6, 0xE8, 1.75f); shade = Lin(0xB4, 0x90, 0x84, 1f); break;
                case StepSurface.Wax: light = Lin(0xFF, 0xE2, 0xC8, 1.45f); shade = Lin(0xC0, 0x90, 0x94, 1f); break;
                default: light = Lin(0xFC, 0xF2, 0xEA, 1.6f); shade = Lin(0xB4, 0xA4, 0xC0, 1.1f); break;
            }
        }

        void Dust(Vector3 at, Vector3 velocity, float from, float to, float life, float alpha, StepSurface ground, float delay = 0f)
        {
            DustColors(ground, out var light, out var shade);
            _pool.Add(new FxSprite
            {
                Shape = FxShape.Dust, Position = at, Velocity = velocity, Gravity = -0.35f, Drag = 5f, Age = -delay, Life = life, Size = from, SizeEnd = to, Stretch = R(1f, 1.25f),
                Turn = R(-0.3f, 0.3f), Color = light, Second = shade, Alpha = alpha, FadeIn = 0.05f, FadeOut = 0.5f, Lit = 1f, Push = 0.12f, Seed = _pool.Rand(),
            });
        }

        void Chip(Vector3 at, Vector3 velocity, float size, StepSurface ground)
        {
            DustColors(ground, out var light, out var shade);
            _pool.Add(new FxSprite
            {
                Shape = FxShape.Chip, Landing = FxLanding.Bounce, Position = at, Velocity = velocity, Gravity = 13f, Life = R(0.45f, 0.75f), Size = size, SizeEnd = size * 0.8f, Stretch = R(1f, 1.4f),
                Turn = R(0f, 6f), Spin = R(-14f, 14f), Color = light * 0.45f, Second = shade * 0.5f, Alpha = 1f, FadeOut = 0.25f, Lit = 1f, Seed = _pool.Rand(),
            });
        }

        void Spark(Vector3 at, Vector3 velocity, float width, float ratio, float life, Vector3 color, Vector3 hot, float gravity = 9f, FxLanding landing = FxLanding.Bounce, float push = 0.35f)
            => _pool.Add(new FxSprite
            {
                Shape = FxShape.Spark, Place = FxPlace.Along, Landing = landing, Position = at, Velocity = velocity, Axis = velocity, Gravity = gravity, Drag = 2.2f, Life = life,
                Size = width * 1.9f, SizeEnd = width * 0.7f, Stretch = ratio, Color = color, Second = hot, Alpha = 1f, FadeOut = 0.45f, Own = 0.7f, Push = push, Seed = _pool.Rand(),
            });

        // ---- blood ----

        /// <summary>Drops and threads thrown the way of the blow. amount 1 = a light blow, 2 = a heavy one, 3.5 = a death.</summary>
        void Bleed(Vector3 from, Vector3 dir, float amount, float spread)
        {
            if (!FeelOptions.Blood) return;
            int drops = Mathf.RoundToInt(7f * amount), threads = Mathf.Clamp(Mathf.RoundToInt(1.6f * amount), 1, 6);
            for (int i = 0; i < drops; i++)
            {
                var way = Cone(dir + Vector3.up * R(0.15f, 0.6f), spread);
                float size = R(0.036f, 0.066f) * (i % 4 == 0 ? 1.4f : 1f);
                _pool.Add(new FxSprite
                {
                    Shape = FxShape.Drop, Place = FxPlace.Along, Landing = i % 2 == 0 ? FxLanding.Stain : FxLanding.Vanish, Position = from + way * R(0.02f, 0.16f),
                    Velocity = way * (R(2.2f, 5.4f) * (0.8f + 0.2f * amount)), Axis = way, Gravity = 13f, Drag = 0.8f, Life = R(0.7f, 1f), Size = size, SizeEnd = size * 0.85f, Stretch = R(1.7f, 2.8f),
                    Color = Blood, Second = BloodDeep, Alpha = 1f, FadeOut = 0.08f, Lit = 0.75f, Push = 0.25f, Param = R(0.18f, 0.36f) * (0.85f + 0.15f * amount), Seed = _pool.Rand(),
                });
            }
            for (int i = 0; i < threads; i++)
            {
                var way = Cone(dir + Vector3.up * R(0.1f, 0.5f), spread * 0.7f);
                float size = R(0.11f, 0.17f) * (0.8f + 0.2f * amount);
                _pool.Add(new FxSprite
                {
                    Shape = FxShape.Thread, Place = FxPlace.Along, Position = from + way * (size * 2f), Velocity = way * (R(2.6f, 4.2f) * (0.8f + 0.2f * amount)), Axis = way, Gravity = 8f, Drag = 2.5f,
                    Life = R(0.24f, 0.36f), Size = size * 0.7f, SizeEnd = size * 1.25f, Stretch = R(2.6f, 3.6f), Color = Blood, Second = BloodDeep, Alpha = 1f, FadeOut = 0.12f, Lit = 0.75f, Push = 0.3f, Seed = _pool.Rand(),
                });
            }
        }

        // ---- a blow that lands ----

        public static Blow KindOf(WeaponDefinition weapon, AugTag tags, bool shot)
        {
            const AugTag families = AugTag.FIRE | AugTag.FROST | AugTag.SHOCK | AugTag.WATER | AugTag.STONE | AugTag.WIND | AugTag.SHADOW | AugTag.EXPLO;
            var kind = weapon != null ? weapon.kind : WeaponKind.Melee;
            if ((tags & AugTag.MELEE) != 0)
            {
                if (kind == WeaponKind.Disc) return Blow.Disc;
                switch (WeaponModels.NameOf(weapon))
                {
                    case WeaponModels.Heavy: return Blow.Smash;
                    case WeaponModels.Spear: case WeaponModels.Dagger: return Blow.Stab;
                    default: return Blow.Cut;
                }
            }
            if (shot || (tags & AugTag.PROJ) != 0 && (tags & families) == 0 && (kind == WeaponKind.Bow || kind == WeaponKind.Crossbow)) return Blow.Shot;
            return Blow.Spell;
        }

        public void OnHit(in GameplayEvent e, PlayerAgent attacker, PlayerAgent victim)
        {
            var feet = victim != null ? victim.transform.position : e.Position;
            var dir = Planar(e.Direction);
            if (dir == Vector3.zero && attacker != null && attacker != victim) dir = Planar(feet - attacker.transform.position);
            if (e.OtherId >= 0 && e.OtherId < _walkers.Length) { _walkers[e.OtherId].LastHit = dir; _walkers[e.OtherId].LastHitTime = _time; }
            if (e.Amount <= 0f) return;
            var weapon = attacker != null && attacker.Simulation != null && attacker.Simulation.Kit != null ? attacker.Simulation.Kit.Weapon : null;
            Impact(KindOf(weapon, e.Tags, _trails.IsShot(e.SubjectId)), feet + Vector3.up * Chest, dir, e.Amount, e.Tags, attacker != null && attacker != victim ? e.PlayerId : -1);
        }

        void Impact(Blow blow, Vector3 chest, Vector3 dir, float damage, AugTag tags, int attacker)
        {
            bool heavy = damage >= HeavyFrom, aimed = dir != Vector3.zero;
            float force = Mathf.Lerp(0.75f, 1.35f, Mathf.Clamp01((damage - 5f) / 25f));
            if (!aimed) dir = Vector3.up;
            var contact = chest - (aimed ? dir * 0.2f : Vector3.zero);
            var side = aimed ? new Vector3(-dir.z, 0f, dir.x) : Vector3.right;
            Vector3 edge = Steel, hot = Calm ? Steel * 1.1f : White;

            switch (blow)
            {
                case Blow.Cut:
                case Blow.Smash:
                case Blow.Disc:
                {
                    // the line follows the blade that just passed; without a clear speed, it crosses the blow
                    var across = side + Vector3.up * R(-0.35f, 0.35f);
                    if (blow != Blow.Disc && _trails.TryPoint(attacker, out _, out _, out var speed) && speed.sqrMagnitude > 9f)
                    {
                        var swing = speed.normalized - dir * Vector3.Dot(speed.normalized, dir) * 0.6f;
                        if (swing.sqrMagnitude > 0.1f) across = swing.normalized;
                    }
                    if (blow == Blow.Disc) across = side + Vector3.up * 0.08f;
                    float length = (blow == Blow.Smash ? 0.92f : 0.66f) * force;
                    Cut(contact, across, length, blow == Blow.Smash ? 0.15f : 0.105f, blow == Blow.Smash ? 0.19f : 0.16f, edge, hot, 0.12f);
                    if (blow == Blow.Disc) Cut(contact + Vector3.down * 0.16f, across, length * 0.65f, 0.07f, 0.14f, edge, hot, 0.1f);
                    break;
                }
                case Blow.Stab:
                case Blow.Shot:
                    // the point goes through: a line along the blow, a small star where it entered
                    Cut(contact + dir * 0.18f, dir, 0.58f * force, 0.075f, 0.15f, edge, hot, 0f);
                    Star(contact, 0.27f * force, 5f, 0.11f, edge, hot, 0.85f);
                    break;
                default:
                {
                    var c = FxPool.Linear(PlaceholderView.Element(tags), 1.2f);
                    Star(contact, 0.32f * force, 7f, 0.14f, c, Calm ? c : Vector3.Lerp(c, White, 0.6f), 0.8f);
                    break;
                }
            }

            int sparks = blow == Blow.Spell ? 2 : heavy ? 7 : 3;
            for (int i = 0; i < sparks; i++)
                Spark(contact, Cone(dir * 0.7f + Vector3.up * 0.3f, 0.75f) * R(3.5f, 7f), R(0.014f, 0.022f), R(5f, 8f), R(0.12f, 0.22f), Ember, EmberHot);

            if (heavy)
            {
                if (blow != Blow.Spell) Star(contact, 0.5f, 7f, 0.13f, edge, hot, 0.75f);
                var feet = chest + Vector3.down * Chest;
                var ground = Surface(feet);
                for (int i = 0; i < 4; i++) // the feet of the victim slide
                    Dust(feet + dir * R(-0.1f, 0.25f) + side * R(-0.3f, 0.3f) + Vector3.up * 0.1f, dir * R(1.2f, 2.6f) + side * R(-0.8f, 0.8f), 0.15f, R(0.32f, 0.46f), R(0.4f, 0.55f), 0.6f, ground);
                if (!Calm) _pool.Light(contact - dir * 0.4f + Vector3.up * 0.5f, new Color(1f, 0.86f, 0.66f), 3.2f, 3.5f, 0.12f);
            }
            Bleed(contact + dir * 0.25f, aimed ? dir : Vector3.up, blow == Blow.Spell ? force * 0.55f : heavy ? 2f : force, blow == Blow.Stab || blow == Blow.Shot ? 0.28f : 0.5f);
        }

        void Cut(Vector3 at, Vector3 along, float half, float width, float life, Vector3 color, Vector3 hot, float bend)
            => _pool.Add(new FxSprite
            {
                Shape = FxShape.Cut, Place = FxPlace.Along, Position = at, Axis = along, Life = life, Size = width * 1.6f, SizeEnd = width * 1.6f, Stretch = half / (width * 1.6f),
                Color = color, Second = hot, Alpha = 0.85f, FadeOut = 0.5f, Own = 0.65f, Push = 0.55f, Param = bend, Seed = _pool.Rand(),
            });

        void Star(Vector3 at, float size, float branches, float life, Vector3 color, Vector3 hot, float alpha)
        {
            if (Calm) { size *= 0.7f; alpha *= 0.5f; }
            _pool.Add(new FxSprite
            {
                Shape = FxShape.Star, Position = at, Turn = R(0f, 6f), Life = life, Size = size * 0.75f, SizeEnd = size * 1.1f, Stretch = 1f, Color = color, Second = hot,
                Alpha = alpha, FadeOut = 0.35f, Own = 0.6f, Push = 0.5f, Param = branches, Seed = _pool.Rand(),
            });
        }

        // ---- death ----

        public void OnDeath(in GameplayEvent e, PlayerAgent victim)
        {
            if (e.Cause == DeathCause.Fall) return; // the mark on the edge has said it
            var feet = victim != null ? victim.transform.position : e.Position;
            int id = e.PlayerId;
            var dir = id >= 0 && id < _walkers.Length && _time - _walkers[id].LastHitTime < 0.25f ? _walkers[id].LastHit : Vector3.zero;
            bool aimed = dir != Vector3.zero;
            var player = PlayerPalette.Get(id);
            Vector3 c = FxPool.Linear(player, 1.3f), hot = Vector3.Lerp(c * 1.5f, Vector3.one * 1.7f, Calm ? 0.05f : 0.22f), soft = FxPool.Linear(player, 1.05f);
            var chest = feet + Vector3.up * Chest;
            var ground = Surface(feet);

            // 1. the blood goes on in the direction of the last blow
            Bleed(chest + dir * 0.2f, aimed ? dir : Vector3.up * 0.6f, 3.6f, aimed ? 0.45f : 1f);
            if (FeelOptions.Blood) _pool.AddStain(feet + dir * 0.6f, dir, 0.95f, 9f, PoolFresh, PoolDry, aimed ? 0.8f : 0f);

            // 2. the energy leaves the body: a crown that opens around it, never over it, and a ring on the stones
            for (int i = 0; i < 2; i++)
                _pool.Add(new FxSprite
                {
                    Shape = FxShape.Crown, Place = FxPlace.Standing, Position = feet + Vector3.up * 0.03f, Age = i * -0.05f, Life = 0.52f + 0.1f * i, Size = 0.66f, SizeEnd = 1.35f - 0.3f * i, Stretch = 1.25f - 0.35f * i,
                    Color = soft, Second = hot, Alpha = 0.8f, FadeOut = 0.4f, Own = 0.4f, Seed = _pool.Rand(),
                });
            _pool.Add(new FxSprite
            {
                Shape = FxShape.Ring, Place = FxPlace.Flat, OnGround = true, Position = feet + Vector3.up * 0.05f, Axis = Vector3.right, Life = 0.5f, Size = 0.6f, SizeEnd = 2.3f, Stretch = 1f,
                Color = c, Second = hot, Alpha = 0.95f, FadeOut = 0.4f, Own = 0.45f, Seed = _pool.Rand(),
            });
            for (int i = 0; i < 9; i++) // short rays, outside the body
            {
                float a = (i + R(-0.3f, 0.3f)) * Mathf.PI * 2f / 9f;
                var way = new Vector3(Mathf.Cos(a), R(0.25f, 0.9f), Mathf.Sin(a)).normalized;
                Spark(chest + way * 0.5f, way * R(5f, 8.5f), R(0.022f, 0.036f), R(6f, 9f), R(0.18f, 0.28f), c, hot, 2f, FxLanding.Ignore, 0f);
            }

            // 3. what falls back
            for (int i = 0; i < 26; i++)
            {
                float a = R(0f, Mathf.PI * 2f), out_ = R(0.8f, 2.6f);
                var v = new Vector3(Mathf.Cos(a) * out_, R(2.4f, 5.2f), Mathf.Sin(a) * out_) + dir * R(0f, 1.6f);
                _pool.Add(new FxSprite
                {
                    Shape = FxShape.Spark, Place = FxPlace.Along, Landing = FxLanding.Bounce, Position = chest + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.35f, Velocity = v, Axis = v, Gravity = R(4.5f, 7f), Drag = 1.1f,
                    Life = R(0.8f, 1.6f), Size = R(0.05f, 0.085f), SizeEnd = 0.03f, Stretch = R(1.7f, 2.6f), Color = c, Second = hot, Alpha = 1f, FadeOut = 0.5f, Own = 0.65f, Seed = _pool.Rand(),
                });
            }
            for (int i = 0; i < 10; i++)
            {
                float a = (i + R(-0.3f, 0.3f)) * Mathf.PI * 0.2f;
                var way = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Dust(feet + way * 0.6f + Vector3.up * 0.1f, way * R(2.4f, 3.8f), 0.2f, R(0.4f, 0.58f), R(0.5f, 0.75f), 0.5f, ground, 0.03f);
            }
            for (int i = 0; i < 5; i++) Chip(feet + Vector3.up * 0.1f, Cone(Vector3.up + dir * 0.4f, 0.8f) * R(2f, 4f), R(0.025f, 0.045f), ground);
            _pool.Light(chest + Vector3.up * 0.5f, player, Calm ? 3f : 9f, 6.5f, 0.45f);
        }

        // ---- parry ----

        public void OnParry(in GameplayEvent e, PlayerAgent parrier, PlayerAgent attacker)
        {
            var feet = parrier != null ? parrier.transform.position : e.Position;
            var toward = attacker != null && attacker != parrier ? Planar(attacker.transform.position - feet) : Planar(e.Direction);
            if (toward == Vector3.zero) toward = parrier != null ? parrier.transform.forward : Vector3.forward;
            var at = feet + Vector3.up * 1.05f + toward * 0.55f;
            if (_trails.TryPoint(e.PlayerId, out _, out var middle, out _)) at = Vector3.Lerp(at, middle + toward * 0.15f, 0.6f); // on the weapon that stopped the blow

            Vector3 gold = Lin(0xFF, 0xD0, 0x86, 1.35f), bright = Calm ? gold : White;
            var side = new Vector3(-toward.z, 0f, toward.x);
            var view = _camera != null ? -_camera.transform.forward : Vector3.up;
            // the moon opens toward the attacker, as seen on screen
            var right = _camera != null ? _camera.transform.right : Vector3.right;
            var up = _camera != null ? _camera.transform.up : Vector3.forward;
            var flat = toward - view * Vector3.Dot(toward, view);
            float turn = Mathf.Atan2(Vector3.Dot(flat, up), Vector3.Dot(flat, right));
            for (int i = 0; i < 2; i++)
                _pool.Add(new FxSprite
                {
                    Shape = FxShape.Wave, Position = at - toward * 0.35f, Velocity = toward * 0.6f, Turn = turn, Age = i * -0.045f, Life = 0.22f, Size = 0.34f, SizeEnd = 0.82f - 0.22f * i, Stretch = 1f,
                    Color = gold, Second = bright, Alpha = 0.95f - 0.35f * i, FadeOut = 0.45f, Own = 0.55f, Push = 0.45f, Seed = _pool.Rand(),
                });
            Star(at, 0.34f, 6f, 0.12f, gold, bright, 0.95f);
            for (int i = 0; i < 18; i++)
            {
                var way = Cone(toward * 0.55f + side * (i % 2 == 0 ? 0.8f : -0.8f) + Vector3.up * R(0f, 0.9f), 0.45f);
                Spark(at, way * R(3.5f, 9f), R(0.012f, 0.024f), R(5f, 9f), R(0.2f, 0.45f), Ember, EmberHot, 14f);
            }
            if (!Calm) _pool.Light(at + Vector3.up * 0.3f, new Color(1f, 0.8f, 0.5f), 5f, 4f, 0.18f);
        }

        // ---- dash ----

        public void OnDash(in GameplayEvent e)
        {
            var dir = Planar(e.Direction);
            var side = new Vector3(-dir.z, 0f, dir.x);
            var ground = Surface(e.Position);
            for (int i = 0; i < 6; i++)
                Dust(e.Position + side * R(-0.28f, 0.28f) + Vector3.up * R(0.06f, 0.2f), -dir * R(1.4f, 3.4f) + side * R(-1.1f, 1.1f) + Vector3.up * R(0.1f, 0.7f), 0.17f, R(0.34f, 0.52f), R(0.4f, 0.6f), 0.7f, ground);
        }

        void FollowDash(int id, PlayerSimulation p, float dt)
        {
            ref var w = ref _walkers[id];
            bool dashing = p != null && p.State == PlayerLifeState.Alive && p.Action == PlayerAction.Dash;
            if (!dashing && !w.Dashing) return;
            var feet = _agents.TryGetValue(id, out var agent) && agent != null ? agent.transform.position : p != null ? p.Position : w.Last;
            if (dashing && !w.Dashing) { w.Last = feet; w.NextPuff = 0f; }
            if (dashing)
            {
                var step = feet - w.Last;
                var dir = Planar(p.ActionDirection);
                w.NextPuff -= dt;
                if (w.NextPuff <= 0f && step.sqrMagnitude > 1e-4f)
                {
                    w.NextPuff = 0.028f;
                    w.Side ^= 1;
                    var side = new Vector3(-dir.z, 0f, dir.x) * (w.Side == 0 ? 1f : -1f);
                    Dust(feet - dir * 0.25f + side * 0.12f + Vector3.up * 0.08f, side * 0.5f, 0.12f, 0.27f, 0.36f, 0.5f, Surface(feet));
                    float height = w.Side == 0 ? R(0.45f, 0.8f) : R(0.95f, 1.35f);
                    var tint = Vector3.Lerp(Air, FxPool.Linear(PlayerPalette.Get(id)), 0.45f);
                    _pool.Add(new FxSprite
                    {
                        Shape = FxShape.Air, Place = FxPlace.Along, Position = feet - dir * 0.55f + side * R(0.12f, 0.3f) + Vector3.up * height, Velocity = dir * 2.5f, Axis = dir, Drag = 6f, Life = 0.2f,
                        Size = 0.09f, SizeEnd = 0.04f, Stretch = 9f, Color = tint, Second = tint, Alpha = 0.75f, FadeOut = 0.6f, Own = 0.45f, Param = R(-1f, 1f), Seed = _pool.Rand(),
                    });
                }
                w.Last = feet;
            }
            else if (p != null && p.State == PlayerLifeState.Alive) // arrived: the feet brake
            {
                var dir = Planar(p.ActionDirection);
                var side = new Vector3(-dir.z, 0f, dir.x);
                var ground = Surface(feet);
                for (int i = 0; i < 4; i++)
                    Dust(feet + dir * 0.2f + side * R(-0.25f, 0.25f) + Vector3.up * 0.08f, dir * R(0.9f, 2.2f) + side * R(-1f, 1f) + Vector3.up * R(0f, 0.4f), 0.15f, R(0.28f, 0.42f), R(0.34f, 0.5f), 0.6f, ground);
            }
            w.Dashing = dashing;
        }

        /// <summary>The dash met a wall: the dust runs along it.</summary>
        public void OnDashBlocked(in GameplayEvent e)
        {
            var dir = Planar(e.Direction);
            var side = new Vector3(-dir.z, 0f, dir.x);
            var ground = Surface(e.Position);
            for (int i = 0; i < 7; i++)
                Dust(e.Position + dir * 0.35f + Vector3.up * R(0.15f, 1.1f), side * R(-2.6f, 2.6f) + Vector3.up * R(-0.2f, 1.6f) - dir * 0.6f, 0.12f, R(0.24f, 0.34f), R(0.32f, 0.5f), 0.55f, ground);
            for (int i = 0; i < 4; i++) Chip(e.Position + dir * 0.3f + Vector3.up * R(0.4f, 1.1f), -dir * R(0.8f, 2f) + side * R(-1.4f, 1.4f) + Vector3.up * R(0.5f, 2f), R(0.02f, 0.038f), ground);
        }

        // ---- steps ----

        void OnStep(int id)
        {
            if (_agents == null || !_agents.TryGetValue(id, out var agent) || agent == null || agent.Simulation == null) return;
            var sim = agent.Simulation;
            var feet = agent.transform.position;
            var back = -Planar(sim.MoveVelocity);
            ref var w = ref _walkers[Mathf.Clamp(id, 0, _walkers.Length - 1)];
            w.Side ^= 1;
            var side = new Vector3(-back.z, 0f, back.x) * (w.Side == 0 ? 0.13f : -0.13f);
            var ground = Surface(feet);
            // hard floors keep little dust; earth gives the most
            float share = ground == StepSurface.Soil ? 1f : ground == StepSurface.Clay || ground == StepSurface.Grass ? 0.85f : ground == StepSurface.Stone ? 0.75f : 0.5f;
            Dust(feet + side + back * 0.26f + Vector3.up * 0.06f, back * 0.9f + Vector3.up * 0.15f, 0.11f, 0.19f + 0.11f * share, 0.34f + 0.14f * share, 0.4f + 0.3f * share, ground);
            if (ground == StepSurface.Soil || ground == StepSurface.Grass)
                Chip(feet + side + Vector3.up * 0.04f, back * R(0.6f, 1.4f) + Vector3.up * R(0.9f, 1.6f), R(0.012f, 0.02f), ground);
        }

        // ---- fall ----

        /// <summary>The floor is missing: a mark of the player's colour stays half a second on the edge that was left.</summary>
        public void OnFall(in GameplayEvent e)
        {
            var player = PlayerPalette.Get(e.PlayerId);
            Vector3 c = FxPool.Linear(player, 1.2f), hot = Vector3.Lerp(c, Vector3.one, 0.35f);
            if (!TryEdge(e.PlayerId, e.Position, out var edge, out var outward)) return;
            var along = new Vector3(-outward.z, 0f, outward.x);
            const float half = 0.75f, deep = 0.36f;
            // x along the edge, y toward the void: the quad stops on the edge itself
            _pool.Add(new FxSprite
            {
                Shape = FxShape.Scrape, Place = FxPlace.Flat, OnGround = true, Position = edge - outward * deep + Vector3.up * 0.05f, Axis = -along, Life = 0.75f, Size = deep, SizeEnd = deep, Stretch = half / deep,
                Color = c, Second = hot, Alpha = 1f, FadeIn = 0.04f, FadeOut = 0.35f, Own = 0.25f, Seed = _pool.Rand(),
            });
            var ground = Surface(edge - outward * 0.3f);
            for (int i = 0; i < 6; i++)
                Dust(edge + along * R(-0.45f, 0.45f) + Vector3.up * 0.05f, outward * R(0.3f, 1.2f) + Vector3.up * R(-0.6f, 0.7f), 0.1f, R(0.2f, 0.32f), R(0.4f, 0.65f), 0.55f, ground);
            for (int i = 0; i < 6; i++)
                Chip(edge + along * R(-0.4f, 0.4f) + outward * 0.05f, outward * R(0.5f, 1.6f) + Vector3.up * R(0.4f, 1.8f), R(0.025f, 0.05f), ground);
        }

        /// <summary>The border of the floor that this player crossed, between its last step and the void, and the way out.</summary>
        bool TryEdge(int id, Vector3 from, out Vector3 edge, out Vector3 outward)
        {
            edge = outward = default;
            if (_pool.Terrain == null || id < 0 || id >= _walkers.Length || !_walkers[id].HasFloor) return false;
            var last = _walkers[id].Floor;
            var way = new Vector3(from.x - last.x, 0f, from.z - last.z);
            if (way.sqrMagnitude < 1e-4f || way.sqrMagnitude > 36f) return false; // the floor itself went away, or it was sent elsewhere
            const int Steps = 60;
            for (int i = 1; i <= Steps; i++)
            {
                var p = last + way * ((float)i / Steps);
                if (_pool.Terrain.TryGetGroundHeight(p.x, p.z, out _)) continue;
                // the cells are squares: which side did it leave by?
                float gx = Mathf.Round(p.x), gz = Mathf.Round(p.z);
                bool acrossX = Mathf.Abs(way.x) > 1e-4f && Mathf.Abs(p.x - gx) / Mathf.Abs(way.x) < (Mathf.Abs(way.z) > 1e-4f ? Mathf.Abs(p.z - gz) / Mathf.Abs(way.z) : float.MaxValue);
                edge = new Vector3(acrossX ? gx : p.x, last.y, acrossX ? p.z : gz);
                outward = acrossX ? new Vector3(Mathf.Sign(way.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(way.z));
                return true;
            }
            return false;
        }
    }
}
