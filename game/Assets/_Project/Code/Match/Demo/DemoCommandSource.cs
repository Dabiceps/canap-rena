using CanapRena.Gameplay;
using UnityEngine;

namespace CanapRena.Match.Demo
{
    /// <summary>
    /// Scripted, deterministic command source of the -demo mode (lead dev, J1 pass 4): replaces the human input so the
    /// QA can watch a full match without anybody at the controls. Walks to the nearest living opponent (pulled back
    /// towards the arena centre near the edges), aims at it, casts, strikes when close and dashes on fixed timers with
    /// a small seeded variation. Time = number of ReadCommand calls x fixed step (one call per simulation step), so the
    /// same seed gives the same commands, hence the same match. Not a bot: no reading of the map beyond the centre.
    /// </summary>
    public sealed class DemoCommandSource : PlayerCommandSource
    {
        // Script timings (seconds) and distances (metres). Demo only, not gameplay tuning.
        const float ApproachDistance = 3f;
        const float StrikeDistance = 2.2f;
        const float SpellPeriod = 1.1f, SpellJitter = 0.6f;
        const float StrikePeriod = 0.45f, StrikeJitter = 0.2f;
        const float DashPeriod = 2.6f, DashJitter = 1.4f;
        // Not a bot, but it must not stay pinned against a wall: below this travel per check, sidestep for a while.
        const float StuckCheckPeriod = 0.6f, StuckTravel = 0.25f, EscapeDuration = 1.5f;
        const float StrafeFlipPeriod = 1.4f, StrafeFlipJitter = 1f;

        PlayerAgent _agent;
        Vector3 _center;
        float _safeRadius;
        DraftRandom _rng;
        long _steps;
        float _nextSpell, _nextStrike, _nextDash, _nextFlip;
        float _strafeSign = 1f;
        Vector3 _lastPos;
        float _nextStuckCheck, _escapeUntil;
        Vector2 _escapeDir;

        /// <summary>center = arena centre in simulation coordinates; safeRadius = distance from it where the pull back starts.</summary>
        public void Configure(int seed, Vector3 center, float safeRadius)
        {
            _agent = GetComponent<PlayerAgent>();
            _center = center;
            _safeRadius = Mathf.Max(1f, safeRadius);
            _rng = new DraftRandom(DraftRandom.Derive(seed, 0, 0));
            _steps = 0;
            _nextSpell = 1f + Jitter(SpellJitter);
            _nextStrike = 0f;
            _nextDash = 2f + Jitter(DashJitter);
            _nextFlip = StrafeFlipPeriod + Jitter(StrafeFlipJitter);
            _strafeSign = _rng.NextInt(2) == 0 ? 1f : -1f;
            _lastPos = Vector3.zero;
            _nextStuckCheck = 0f;
            _escapeUntil = -1f;
        }

        float Jitter(float range) => (float)_rng.NextDouble() * range;

        public override PlayerCommand ReadCommand()
        {
            var command = default(PlayerCommand);
            var self = _agent != null ? _agent.Simulation : null;
            var host = GameplayWorldHost.Instance;
            if (self == null || host == null || host.World == null) return command;

            _steps++;
            float t = _steps * Time.fixedDeltaTime;
            if (self.State != PlayerLifeState.Alive) return command;

            var pos = self.Position;
            var target = NearestOpponent(host.World, self, out bool found);
            if (!found) target = _center;

            var toTarget = new Vector2(target.x - pos.x, target.z - pos.z);
            float distance = toTarget.magnitude;
            var aim = distance > 1e-3f ? toTarget / distance : Vector2.zero;

            if (t >= _nextFlip)
            {
                _strafeSign = -_strafeSign;
                _nextFlip = t + StrafeFlipPeriod + Jitter(StrafeFlipJitter);
            }
            var move = !found || distance > ApproachDistance ? aim : new Vector2(-aim.y, aim.x) * _strafeSign;

            var toCenter = new Vector2(_center.x - pos.x, _center.z - pos.z);
            float fromCenter = toCenter.magnitude;
            if (fromCenter > _safeRadius && fromCenter > 1e-3f)
            {
                float pull = Mathf.Clamp01((fromCenter - _safeRadius) / 2f) * 2f;
                move = (move + toCenter / fromCenter * pull).normalized;
            }

            // Stuck detection (simulation time): little travel since the last check -> sidestep perpendicular to the aim.
            if (t >= _nextStuckCheck)
            {
                if (_nextStuckCheck > 0f && (pos - _lastPos).sqrMagnitude < StuckTravel * StuckTravel)
                {
                    _escapeUntil = t + EscapeDuration;
                    _strafeSign = -_strafeSign;
                    _escapeDir = new Vector2(-aim.y, aim.x) * _strafeSign;
                }
                _lastPos = pos;
                _nextStuckCheck = t + StuckCheckPeriod;
            }
            if (t < _escapeUntil) move = _escapeDir;

            command.Move = move;
            command.Aim = aim;
            if (!found) return command;

            if (t >= _nextSpell)
            {
                command.Spell = true;
                _nextSpell = t + SpellPeriod + Jitter(SpellJitter);
            }
            if (distance <= StrikeDistance && t >= _nextStrike)
            {
                command.Strike = true;
                _nextStrike = t + StrikePeriod + Jitter(StrikeJitter);
            }
            if (t >= _nextDash)
            {
                command.Dash = true;
                _nextDash = t + DashPeriod + Jitter(DashJitter);
            }
            return command;
        }

        static Vector3 NearestOpponent(GameplayWorld world, PlayerSimulation self, out bool found)
        {
            found = false;
            var best = Vector3.zero;
            float bestSqr = float.MaxValue;
            var players = world.Players;
            for (int i = 0; i < players.Count; i++)
            {
                var p = players[i];
                if (p == null || p == self || p.IsRemoved || p.State != PlayerLifeState.Alive) continue;
                float d = (p.Position - self.Position).sqrMagnitude;
                if (d < bestSqr)
                {
                    bestSqr = d;
                    best = p.Position;
                    found = true;
                }
            }
            return best;
        }
    }
}
