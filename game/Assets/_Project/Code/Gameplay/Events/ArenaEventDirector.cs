using System;
using System.Collections.Generic;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    public enum ArenaEventKind { None = 0, Meteors = 1, GoldenChicken = 2, Wind = 3, RisingBlocks = 4, Surge = 5, Blackout = 6 }

    /// <summary>One meteor on its way: its circle is on the ground for Delay + 1.5 s, then it hits.</summary>
    public struct Meteor
    {
        public Vector3 Position;
        /// <summary>Seconds before the circle appears (0 = visible).</summary>
        public float Delay;
        /// <summary>Seconds of warning left once visible.</summary>
        public float Remaining;
        public bool Landed;
    }

    /// <summary>
    /// Random map events (GDD 6.3): at most one per round, 50 % of the rounds, starting between 20 and 35 s, announced
    /// 2 s before, never after 45 s. Pure and seeded (match seed + round): stepped by RoundController during the fight.
    /// </summary>
    public sealed class ArenaEventDirector
    {
        public const float Chance = 0.5f;
        public const float EarliestStart = 20f, LatestStart = 35f, LastStart = 45f;
        public const float AnnounceLead = 2f;

        public const int MeteorCount = 8;
        public const float MeteorSpan = 6f, MeteorWarning = 1.5f, MeteorRadius = 1.5f, MeteorDamage = 20f;
        public const float ChickenSeconds = 8f, ChickenSpeed = 3.5f, ChickenRadius = 0.5f;
        public const float WindSeconds = 5f, WindSpeed = 3f;
        public const float RisingSeconds = 6f;
        public const float SurgeSeconds = 8f;
        public const float BlackoutSeconds = 6f;

        const int Salt = 0x2C9277B5;

        readonly GameplayWorld _world;
        readonly int _seed;
        readonly Meteor[] _meteors = new Meteor[MeteorCount];
        readonly List<int> _cells = new List<int>(128);
        DraftRandom _rng;
        float _startTime, _clock;
        Vector3 _chickenFrom, _chickenTo;

        /// <summary>The event of this round (None = no event).</summary>
        public ArenaEventKind Kind { get; private set; }
        public bool Announced { get; private set; }
        public bool Running { get; private set; }
        public bool Finished { get; private set; }
        /// <summary>Seconds left of the running event.</summary>
        public float Remaining { get; private set; }
        public float StartTime => _startTime;

        /// <summary>Wind direction (EVT_WIND), known from the announcement.</summary>
        public Vector3 WindDirection { get; private set; }
        /// <summary>Line of cells that rises (EVT_RISING_BLOCKS): x, z pairs packed as z * width + x.</summary>
        public IReadOnlyList<int> RisingCells => _cells;
        public IReadOnlyList<Meteor> Meteors => _meteors;
        public bool ChickenAlive => Running && Kind == ArenaEventKind.GoldenChicken;
        public Vector3 ChickenPosition { get; private set; }

        /// <summary>A player struck the golden chicken (player id).</summary>
        public event Action<int> ChickenCaught;

        public ArenaEventDirector(GameplayWorld world, int seed)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
            _seed = seed;
            world.Arena = this;
        }

        /// <summary>Rolls the event of a round.</summary>
        public void BeginRound(int round)
        {
            Stop();
            _rng = new DraftRandom(DraftRandom.Derive(_seed ^ Salt, round, 0));
            Announced = false;
            Finished = false;
            Kind = _rng.NextDouble() < Chance ? (ArenaEventKind)(1 + _rng.NextInt(6)) : ArenaEventKind.None;
            _startTime = Mathf.Lerp(EarliestStart, LatestStart, (float)_rng.NextDouble());
        }

        /// <summary>Imposes the event of the current round (tests, debug).</summary>
        public void Force(ArenaEventKind kind, float startTime)
        {
            Stop();
            Kind = kind;
            _startTime = Mathf.Min(startTime, LastStart);
            Announced = false;
            Finished = false;
        }

        /// <summary>Ends the running event and removes its effects (end of the fight).</summary>
        public void Stop()
        {
            if (!Running) return;
            Running = false;
            Finished = true;
            Remaining = 0f;
            if (Kind == ArenaEventKind.Wind) _world.Wind = Vector3.zero;
            if (Kind == ArenaEventKind.Surge) _world.SpellSurge = false;
            Emit(GameplayEventKind.ArenaEventEnded, 0f);
        }

        public void Step(float dt, float roundTime)
        {
            if (Kind == ArenaEventKind.None || Finished) return;
            if (!Announced)
            {
                if (roundTime + 1e-3f < _startTime - AnnounceLead) return;
                Announced = true;
                Prepare();
                Emit(GameplayEventKind.ArenaEventAnnounced, AnnounceLead);
            }
            if (!Running)
            {
                if (roundTime + 1e-3f < _startTime) return;
                Begin();
                return;
            }
            _clock += dt;
            Remaining -= dt;
            if (Kind == ArenaEventKind.Meteors) StepMeteors(dt);
            else if (Kind == ArenaEventKind.GoldenChicken) StepChicken();
            if (Remaining <= 1e-3f) Stop();
        }

        // Chosen at the announcement, so that the warning can show them.
        void Prepare()
        {
            if (Kind == ArenaEventKind.Wind)
            {
                float a = (float)_rng.NextDouble() * Mathf.PI * 2f;
                WindDirection = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            }
            if (Kind == ArenaEventKind.RisingBlocks) PickRow();
        }

        void Begin()
        {
            Running = true;
            _clock = 0f;
            switch (Kind)
            {
                case ArenaEventKind.Meteors:
                    Remaining = MeteorSpan;
                    for (int i = 0; i < MeteorCount; i++)
                        _meteors[i] = new Meteor
                        {
                            Position = RandomGround(), Delay = i * (MeteorSpan - MeteorWarning - 0.2f) / (MeteorCount - 1), Remaining = MeteorWarning,
                        };
                    break;
                case ArenaEventKind.GoldenChicken:
                    Remaining = ChickenSeconds;
                    PlaceChickenPath();
                    ChickenPosition = _chickenFrom;
                    break;
                case ArenaEventKind.Wind:
                    Remaining = WindSeconds;
                    _world.Wind = WindDirection * WindSpeed;
                    break;
                case ArenaEventKind.RisingBlocks:
                    Remaining = RisingSeconds;
                    var terrain = _world.Terrain;
                    for (int i = 0; i < _cells.Count; i++)
                        _world.RaiseBlock(_cells[i] % terrain.Width, _cells[i] / terrain.Width, RisingSeconds);
                    break;
                case ArenaEventKind.Surge:
                    Remaining = SurgeSeconds;
                    _world.SpellSurge = true;
                    break;
                case ArenaEventKind.Blackout:
                    Remaining = BlackoutSeconds;
                    break;
            }
            Emit(GameplayEventKind.ArenaEventStarted, Remaining);
        }

        void StepMeteors(float dt)
        {
            for (int i = 0; i < MeteorCount; i++)
            {
                var m = _meteors[i];
                if (m.Landed) continue;
                if (m.Delay > 0f) m.Delay = Mathf.Max(0f, m.Delay - dt);
                else
                {
                    m.Remaining -= dt;
                    if (m.Remaining <= 1e-3f)
                    {
                        m.Landed = true;
                        _world.HazardExplosion(m.Position, MeteorRadius, MeteorDamage);
                    }
                }
                _meteors[i] = m;
            }
        }

        // Back and forth between two sides of the arena.
        void StepChicken()
        {
            float length = Vector3.Distance(_chickenFrom, _chickenTo);
            float t = length > 0.01f ? Mathf.PingPong(_clock * ChickenSpeed, length) / length : 0f;
            var p = Vector3.Lerp(_chickenFrom, _chickenTo, t);
            var terrain = _world.Terrain;
            p.y = terrain != null && terrain.TryGetGroundHeight(p.x, p.z, out float y) ? y : ChickenPosition.y;
            ChickenPosition = p;
        }

        /// <summary>Called for every strike: the chicken is caught if it is inside the sector.</summary>
        internal void TryCatch(PlayerSimulation striker, float range, float halfArc)
        {
            if (!ChickenAlive) return;
            Vector3 offset = PlayerSimulation.Planar(ChickenPosition - striker.Position);
            float distance = offset.magnitude;
            if (distance > range + ChickenRadius) return;
            if (distance > 0.01f && Vector3.Angle(striker.ActionDirection, offset) > halfArc) return;
            if (Mathf.Abs(ChickenPosition.y - striker.Position.y) > striker.Tuning.bodyHeight) return;
            int id = striker.Id;
            Stop();
            ChickenCaught?.Invoke(id);
        }

        void PlaceChickenPath()
        {
            var terrain = _world.Terrain;
            if (terrain == null)
            {
                _chickenFrom = new Vector3(-6f, 0f, 0f);
                _chickenTo = new Vector3(6f, 0f, 0f);
                return;
            }
            // Two walkable cells far apart.
            _chickenFrom = RandomGround();
            _chickenTo = _chickenFrom;
            for (int i = 0; i < 24; i++)
            {
                var p = RandomGround();
                if ((p - _chickenFrom).sqrMagnitude > (_chickenTo - _chickenFrom).sqrMagnitude) _chickenTo = p;
            }
        }

        // Centre of a random cell with ground.
        Vector3 RandomGround()
        {
            var terrain = _world.Terrain;
            if (terrain == null)
                return new Vector3((float)_rng.NextDouble() * 12f - 6f, 0f, (float)_rng.NextDouble() * 12f - 6f);
            var last = new Vector3(terrain.Width * 0.5f, 0f, terrain.Depth * 0.5f);
            for (int i = 0; i < 64; i++)
            {
                int x = _rng.NextInt(terrain.Width), z = _rng.NextInt(terrain.Depth);
                if (terrain.TryGetGroundHeight(x + 0.5f, z + 0.5f, out float y)) return new Vector3(x + 0.5f, y, z + 0.5f);
            }
            return last;
        }

        // A line of ground cells across the short side, somewhere in the middle third of the long one: it cuts the arena.
        void PickRow()
        {
            _cells.Clear();
            var terrain = _world.Terrain;
            if (terrain == null) return;
            bool alongX = terrain.Width <= terrain.Depth; // the line runs along x and cuts the z axis
            int longSide = alongX ? terrain.Depth : terrain.Width, shortSide = alongX ? terrain.Width : terrain.Depth;
            int at = longSide / 3 + _rng.NextInt(Mathf.Max(1, longSide / 3));
            for (int i = 0; i < shortSide; i++)
            {
                int x = alongX ? i : at, z = alongX ? at : i;
                if (terrain.TryGetGroundHeight(x + 0.5f, z + 0.5f, out _)) _cells.Add(z * terrain.Width + x);
            }
        }

        void Emit(GameplayEventKind kind, float amount)
            => _world.Emit(new GameplayEvent(kind, -1, -1, (int)Kind, AugTag.None, Vector3.zero, WindDirection, amount));
    }
}
