using CanapRena.Gameplay;
using UnityEngine;

namespace CanapRena.Match.Demo
{
    /// <summary>
    /// Scripted, deterministic command source of the -demo mode (lead dev, J1 pass 4; fixed in pass 6): replaces the
    /// human input so the QA can watch a full match without anybody at the controls. Walks to the nearest living
    /// opponent, aims at it, casts, strikes when close and dashes on timers with a seeded variation and a per-player
    /// tempo. Time = number of fighting ReadCommand calls x fixed step (one call per simulation step), counted only in
    /// the Active and SuddenDeath phases, so the same seed gives the same match. The pull back towards the centre is
    /// always applied last, and a bot never dashes towards the void. Not a bot: no reading of the map beyond the centre.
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
        // Pull back: blended over the last PullBlend metres inside the safe radius, pure beyond it. Dash landing estimate.
        const float PullBlend = 0.75f, DashReach = 3f;

        PlayerAgent _agent;
        Vector3 _center;
        float _safeRadius;
        DraftRandom _rng;
        long _steps;
        float _nextSpell, _nextStrike, _nextDash, _nextFlip;
        float _strafeSign = 1f;
        float _cadence = 1f; // per-player tempo multiplier (0.7..1.5): the two bots do not act in lockstep
        bool _wasFighting;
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
            _cadence = 0.7f + Jitter(0.8f);
            _strafeSign = _rng.NextInt(2) == 0 ? 1f : -1f;
            _wasFighting = false;
            ResetTimers();
        }

        float Jitter(float range) => (float)_rng.NextDouble() * range;

        void ResetTimers()
        {
            _steps = 0;
            _nextSpell = (1f + Jitter(SpellJitter)) * _cadence;
            _nextStrike = 0f;
            _nextDash = (2f + Jitter(DashJitter)) * _cadence;
            _nextFlip = StrafeFlipPeriod + Jitter(StrafeFlipJitter);
            _lastPos = _agent != null && _agent.Simulation != null ? _agent.Simulation.Position : Vector3.zero;
            _nextStuckCheck = StuckCheckPeriod;
            _escapeUntil = -1f;
        }

        public override PlayerCommand ReadCommand()
        {
            var command = default(PlayerCommand);
            var self = _agent != null ? _agent.Simulation : null;
            var host = GameplayWorldHost.Instance;
            if (self == null || host == null || host.World == null) return command;

            // Time and stuck detection only run while the round is fought; otherwise empty command and cleared timers,
            // so nothing fires on entering the round.
            var round = host.Round;
            bool fighting = round == null || round.Phase == RoundPhase.Active || round.Phase == RoundPhase.SuddenDeath;
            if (!fighting || self.State != PlayerLifeState.Alive)
            {
                _wasFighting = false;
                return command;
            }
            if (!_wasFighting)
            {
                _wasFighting = true;
                ResetTimers();
            }

            _steps++;
            float t = _steps * Time.fixedDeltaTime;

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

            // Stuck detection (simulation time): little travel since the last check -> sidestep perpendicular to the aim.
            if (t >= _nextStuckCheck)
            {
                if ((pos - _lastPos).sqrMagnitude < StuckTravel * StuckTravel)
                {
                    _escapeUntil = t + EscapeDuration;
                    _strafeSign = -_strafeSign;
                    _escapeDir = new Vector2(-aim.y, aim.x) * _strafeSign;
                }
                _lastPos = pos;
                _nextStuckCheck = t + StuckCheckPeriod;
            }
            if (t < _escapeUntil) move = _escapeDir;

            // Pull back towards the centre applied LAST, whatever the script wanted: blended near the safe radius,
            // pure beyond it (also covers a bot pushed out by a knockback).
            var toCenter = new Vector2(_center.x - pos.x, _center.z - pos.z);
            float fromCenter = toCenter.magnitude;
            var inward = fromCenter > 1e-3f ? toCenter / fromCenter : Vector2.zero;
            float w = Mathf.Clamp01((fromCenter - (_safeRadius - PullBlend)) / PullBlend);
            if (w >= 1f) move = inward;
            else if (w > 0f) move = (move * (1f - w) + inward * w).normalized;

            command.Move = move;
            command.Aim = aim;
            if (!found) return command;

            if (t >= _nextSpell)
            {
                command.Spell = true;
                _nextSpell = t + (SpellPeriod + Jitter(SpellJitter)) * _cadence;
            }
            if (distance <= StrikeDistance && t >= _nextStrike)
            {
                command.Strike = true;
                _nextStrike = t + (StrikePeriod + Jitter(StrikeJitter)) * _cadence;
            }
            if (t >= _nextDash)
            {
                // Never dash towards the void: the landing estimate must stay inside the safe radius (else retry shortly).
                var land = new Vector2(pos.x - _center.x, pos.z - _center.z) + move * DashReach;
                if (move.sqrMagnitude > 1e-4f && land.magnitude <= _safeRadius)
                {
                    command.Dash = true;
                    _nextDash = t + (DashPeriod + Jitter(DashJitter)) * _cadence;
                }
                else _nextDash = t + 0.25f;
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
