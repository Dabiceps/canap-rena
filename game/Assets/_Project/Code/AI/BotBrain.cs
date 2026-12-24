using System.Collections.Generic;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using UnityEngine;

namespace CanapRena.AI
{
    /// <summary>
    /// A simple bot: walks on the terrain grid without stepping into the void or the collapsing rings, strikes, casts,
    /// dashes (also out of the way of projectiles). It only produces the same PlayerCommand as a gamepad. Pure and
    /// deterministic: same seed and same world give the same commands.
    /// </summary>
    public sealed class BotBrain
    {
        // Behaviour values (not gameplay tuning).
        const float StrikeDistance = 1.9f, SpellDistance = 9f, ApproachDistance = 4.5f;
        const float StrikePeriod = 0.45f, StrikeJitter = 0.3f;
        const float SpellPeriod = 0.9f, SpellJitter = 0.8f;
        const float DashPeriod = 1.8f, DashJitter = 2f;
        const float AimErrorDegrees = 9f;
        const float MoodPeriod = 1.5f, MoodJitter = 1.5f;
        const float LookAhead = 0.6f;
        const float MaxDrop = 1.6f;
        const float DodgeDistance = 3f, DodgeChance = 0.45f;
        const float StuckCheck = 0.6f, StuckTravel = 0.25f;

        static readonly int[] StepX = { 1, -1, 0, 0, 1, 1, -1, -1 };
        static readonly int[] StepZ = { 0, 0, 1, -1, 1, -1, 1, -1 };
        static readonly float[] Detours = { 0f, 40f, -40f, 80f, -80f, 130f, -130f };

        DraftRandom _rng;
        float _holdUntil, _time, _nextStrike, _nextSpell, _nextDash, _nextMood, _nextStuck, _escapeUntil;
        bool _rush, _wantsMove;
        float _side = 1f;
        Vector3 _lastPosition;
        Vector2 _escape;
        int _lastDodged = -1;
        int[] _from = System.Array.Empty<int>();
        int[] _queue = System.Array.Empty<int>();

        public BotBrain(int seed)
        {
            _rng = new DraftRandom(DraftRandom.Derive(seed, 0, 0));
            Reset();
        }

        /// <summary>Forgets the timers (new round): nothing fires on the first step.</summary>
        public void Reset()
        {
            _time = 0f;
            _nextStrike = 0.2f + Random(0.4f);
            _nextSpell = 0.6f + Random(0.8f);
            _nextDash = 1f + Random(DashJitter);
            _nextMood = 0f;
            _holdUntil = -1f;
            _nextStuck = StuckCheck;
            _escapeUntil = -1f;
            _wantsMove = false;
        }

        float Random(float range) => (float)_rng.NextDouble() * range;

        /// <summary>Command of one fixed step. Empty outside the fight or when dead.</summary>
        public PlayerCommand Think(GameplayWorld world, RoundController round, PlayerSimulation self, float dt)
        {
            var command = default(PlayerCommand);
            bool fighting = round == null || round.Phase == RoundPhase.Active || round.Phase == RoundPhase.SuddenDeath;
            if (world == null || self == null || !fighting || self.State != PlayerLifeState.Alive)
            {
                if (_time > 0f) Reset();
                return command;
            }
            _time += dt;
            var grid = world.Terrain;
            Vector3 position = self.Position;
            var target = NearestEnemy(world, self);

            if (_time >= _nextMood)
            {
                _nextMood = _time + MoodPeriod + Random(MoodJitter);
                _rush = _rng.NextInt(2) == 0;
                if (_rng.NextInt(2) == 0) _side = -_side;
            }

            // The weapon decides how far the bot strikes from and whether it keeps its distance.
            var weapon = self.Kit != null ? self.Kit.Weapon : null;
            bool ranged = weapon != null && weapon.kind != WeaponKind.Melee;
            float strikeDistance = StrikeDistance;
            if (ranged) strikeDistance = Mathf.Clamp(weapon.kind == WeaponKind.Bow ? weapon.fullRange * 0.8f : weapon.range * 0.85f, 4f, 10f);
            else if (weapon != null) strikeDistance = Mathf.Max(1.2f, weapon.range + 0.2f);
            float approach = ranged ? strikeDistance * 0.9f : ApproachDistance;

            Vector3 toTarget = target != null ? Planar(target.Position - position) : Vector3.zero;
            float distance = toTarget.magnitude;
            var aim = distance > 1e-3f ? new Vector2(toTarget.x, toTarget.z) / distance : new Vector2(self.Facing.x, self.Facing.z);

            // ---- movement ----
            bool inDanger = grid != null && Dangerous(grid, round, Cell(position.x), Cell(position.z));
            Vector2 move = Vector2.zero;
            var arena = world.Arena;
            var circle = MeteorOver(arena, position);
            if (inDanger) move = Path(grid, round, position, null);
            else if (circle.HasValue)
            {
                var away = new Vector2(position.x - circle.Value.x, position.z - circle.Value.z);
                move = away.sqrMagnitude > 1e-4f ? away.normalized : new Vector2(-aim.y, aim.x) * _side;
            }
            else if (arena != null && arena.ChickenAlive && Planar(arena.ChickenPosition - position).magnitude < 7f)
            {
                var to = arena.ChickenPosition - position;
                var flat = new Vector2(to.x, to.z);
                move = flat.magnitude > 1.2f ? Path(grid, round, position, arena.ChickenPosition) : flat.normalized;
                if (flat.magnitude < 1.8f && _time >= _nextStrike)
                {
                    command.Strike = true;
                    command.Aim = flat.normalized;
                    _nextStrike = _time + StrikePeriod;
                }
            }
            else if (target != null && (distance > approach || (_rush && !ranged && distance > strikeDistance * 0.7f))) move = Path(grid, round, position, target.Position);
            else if (target != null)
                move = distance < (ranged ? 3f : 1.2f) ? -aim : new Vector2(-aim.y, aim.x) * _side;

            if (_time >= _nextStuck)
            {
                if (_wantsMove && (position - _lastPosition).sqrMagnitude < StuckTravel * StuckTravel)
                {
                    float angle = Random(Mathf.PI * 2f);
                    _escape = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
                    _escapeUntil = _time + 0.5f;
                    _side = -_side;
                }
                _lastPosition = position;
                _nextStuck = _time + StuckCheck;
            }
            if (_time < _escapeUntil && !inDanger) move = _escape;
            move = Safe(world, round, self, move, inDanger);
            _wantsMove = move != Vector2.zero;
            command.Move = move;

            // Knocked over the void: head for the middle and dash back.
            if (self.TimeOffGround > 0f && grid != null)
            {
                var back = new Vector2(grid.Width * 0.5f - position.x, grid.Depth * 0.5f - position.z).normalized;
                command.Move = back;
                command.Dash = true;
                return command;
            }

            // ---- held spells: the slope until its end, the ride while there is ground ahead ----
            var surf = world.SurfOf(self.Id);
            var roll = world.RollOf(self.Id);
            if (surf != null || roll != null)
            {
                command.Aim = target != null ? aim : command.Aim;
                if (surf != null) command.Move = new Vector2(surf.Direction.x, surf.Direction.z);
                if (roll != null || SurfSafe(world, round, self, command.Move)) command.SpellsHeld |= 1 << Carriers.SpellSlot(surf != null ? surf.Carrier : roll.Carrier);
                return command;
            }

            // ---- attacks ----
            if (target != null && !command.Strike)
            {
                float error = Random(AimErrorDegrees * 2f) - AimErrorDegrees;
                var shot = Turn(aim, error);
                command.Aim = shot;
                if (distance <= strikeDistance && Mathf.Abs(target.Position.y - position.y) < 1f && _time >= _nextStrike
                    && !(weapon != null && weapon.kind == WeaponKind.Disc && world.DiscOf(self.Id) != null))
                {
                    command.Strike = true;
                    command.Aim = aim;
                    // bow: keep the button down for a full draw, then let go
                    if (weapon != null && weapon.kind == WeaponKind.Bow) _holdUntil = _time + weapon.startup + weapon.chargeSeconds + 0.05f;
                    _nextStrike = _time + (weapon != null && weapon.kind == WeaponKind.Bow ? weapon.chargeSeconds + 0.8f : StrikePeriod + Random(StrikeJitter));
                }
                else if (_time >= _nextRecast && Recastable(world, self, out int again))
                {   // Zigzag turns, Muraille falls: the button once more
                    if (again == 0) command.Spell = true; else if (again == 1) command.Spell2 = true; else command.Spell3 = true;
                    _nextRecast = _time + RecastPeriod + Random(SpellJitter);
                }
                else if (distance <= SpellDistance && _time >= _nextSpell)
                {
                    int slot = ReadySpell(world, round, self, aim);
                    if (slot >= 0)
                    {
                        if (slot == 0) command.Spell = true; else if (slot == 1) command.Spell2 = true; else command.Spell3 = true;
                        _nextRecast = _time + RecastPeriod;
                        _nextSpell = _time + SpellPeriod + Random(SpellJitter);
                    }
                    else _nextSpell = _time + 0.3f;
                }
            }
            if (weapon != null && weapon.kind == WeaponKind.Bow && _time < _holdUntil) command.StrikeHeld = true;
            if (weapon != null && weapon.kind == WeaponKind.Bow && self.Action == PlayerAction.StrikeStartup && target != null) command.Aim = aim; // the bow follows the aim while drawn: no trembling
            // Disc: once planted, call it back (hands free).
            if (weapon != null && weapon.kind == WeaponKind.Disc && !command.Strike)
            {
                var disc = world.DiscOf(self.Id);
                if (disc != null && disc.Phase == DiscPhase.Planted && disc.PlantedFor > 0.5f) command.Strike = true;
            }

            // ---- dash ----
            var threat = Incoming(world, self);
            if (threat != null && threat.Id != _lastDodged)
            {
                _lastDodged = threat.Id;
                if (Random(1f) < DodgeChance)
                {
                    var side = new Vector2(-threat.Direction.z, threat.Direction.x) * _side;
                    if (!DashSafe(world, round, self, side)) side = -side;
                    if (DashSafe(world, round, self, side))
                    {
                        command.Move = side;
                        command.Dash = true;
                    }
                }
            }
            else if (_time >= _nextDash && command.Move != Vector2.zero)
            {
                if (DashSafe(world, round, self, command.Move))
                {
                    command.Dash = true;
                    _nextDash = _time + DashPeriod + Random(DashJitter);
                }
                else _nextDash = _time + 0.25f;
            }
            return command;
        }

        static Vector3? MeteorOver(ArenaEventDirector arena, Vector3 position)
        {
            if (arena == null || !arena.Running || arena.Kind != ArenaEventKind.Meteors) return null;
            for (int i = 0; i < arena.Meteors.Count; i++)
            {
                var m = arena.Meteors[i];
                if (m.Landed || m.Delay > 0f) continue;
                if (Planar(position - m.Position).magnitude < ArenaEventDirector.MeteorRadius + 0.5f) return m.Position;
            }
            return null;
        }

        int _spellTurn;
        float _nextRecast;
        const float RecastPeriod = 0.45f;

        static bool Recastable(GameplayWorld world, PlayerSimulation self, out int slot)
        {
            for (slot = 0; slot < Carriers.SpellSlots; slot++) if (world.CanRecast(self, slot)) return true;
            return false;
        }

        // The next spell slot that is equipped and recharged, round robin so every spell gets used. -1 = none ready.
        int ReadySpell(GameplayWorld world, RoundController round, PlayerSimulation self, Vector2 aim)
        {
            for (int i = 0; i < Carriers.SpellSlots; i++)
            {
                int slot = (_spellTurn + i) % Carriers.SpellSlots;
                if (!self.Kit.HasSpell(slot) || self.SpellCooldown(slot) > 0f || self.Kit.Spell(slot)?.shape is JetShape or PowderTrailShape) continue; // bots do not hold these buttons
                if (self.Kit.Spell(slot)?.shape is SurfShape && !SurfSafe(world, round, self, aim)) continue;
                _spellTurn = slot + 1;
                return slot;
            }
            return -1;
        }

        static PlayerSimulation NearestEnemy(GameplayWorld world, PlayerSimulation self)
        {
            PlayerSimulation best = null;
            float bestSqr = float.MaxValue;
            var players = world.Players;
            for (int i = 0; i < players.Count; i++)
            {
                var p = players[i];
                if (p == self || p.IsRemoved || p.State != PlayerLifeState.Alive) continue;
                float sqr = (p.Position - self.Position).sqrMagnitude;
                if (sqr >= bestSqr) continue;
                best = p;
                bestSqr = sqr;
            }
            return best;
        }

        static ProjectileState Incoming(GameplayWorld world, PlayerSimulation self)
        {
            var list = world.Projectiles;
            for (int i = 0; i < list.Count; i++)
            {
                var p = list[i];
                if (!p.Alive || p.OwnerId == self.Id) continue;
                Vector3 to = Planar(self.Position - p.Position);
                if (to.sqrMagnitude > DodgeDistance * DodgeDistance) continue;
                float along = Vector3.Dot(to, p.Direction);
                if (along <= 0f) continue;
                if ((to - p.Direction * along).magnitude > self.HitRadius + p.Radius + 0.2f) continue;
                return p;
            }
            return null;
        }

        static Vector3 Planar(Vector3 v) => new Vector3(v.x, 0f, v.z);

        static int Cell(float v) => Mathf.FloorToInt(v);

        static Vector2 Turn(Vector2 v, float degrees)
        {
            float a = degrees * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        /// <summary>A cell of the ring about to fall (sudden death).</summary>
        static bool Dangerous(ITerrain terrain, RoundController round, int cx, int cz)
        {
            if (round == null || round.Phase != RoundPhase.SuddenDeath || !(terrain is GridTerrain grid)) return false;
            int zone = grid.ZoneAt(cx, cz);
            // Up to the next ring to fall; the last island (no ring left) is never dangerous.
            for (int i = 0; i <= round.RingsCollapsed && i < round.RingCount; i++)
                if (round.RingAt(i) == zone) return true;
            return false;
        }

        /// <summary>Ground of a point reachable on foot from <paramref name="fromY"/>.</summary>
        static bool Walkable(ITerrain terrain, float x, float z, float fromY, float stepHeight, out float y)
            => terrain.TryGetGroundHeight(x, z, out y) && y - fromY <= stepHeight && fromY - y <= MaxDrop;

        // Breadth first search on the cells; returns the direction of the next cell. No goal = nearest safe cell.
        Vector2 Path(ITerrain terrain, RoundController round, Vector3 position, Vector3? goal)
        {
            if (terrain == null)
                return goal.HasValue ? new Vector2(goal.Value.x - position.x, goal.Value.z - position.z).normalized : Vector2.zero;

            int width = terrain.Width, depth = terrain.Depth, n = width * depth;
            int sx = Cell(position.x), sz = Cell(position.z);
            if (sx < 0 || sz < 0 || sx >= width || sz >= depth) return Vector2.zero;
            if (_from.Length < n) { _from = new int[n]; _queue = new int[n]; }
            for (int i = 0; i < n; i++) _from[i] = -1;

            int start = sz * width + sx;
            _from[start] = start;
            _queue[0] = start;
            int head = 0, tail = 1, best = start;
            float bestSqr = float.MaxValue;
            bool escaping = !goal.HasValue;
            int goalCell = goal.HasValue ? Cell(goal.Value.z) * width + Cell(goal.Value.x) : -1;

            while (head < tail)
            {
                int c = _queue[head++];
                int cx = c % width, cz = c / width;
                if (escaping)
                {
                    if (!Dangerous(terrain, round, cx, cz)) { best = c; break; }
                }
                else
                {
                    float dx = cx + 0.5f - goal.Value.x, dz = cz + 0.5f - goal.Value.z;
                    float sqr = dx * dx + dz * dz;
                    if (sqr < bestSqr) { bestSqr = sqr; best = c; }
                    if (c == goalCell) { best = c; break; }
                }
                for (int d = 0; d < 8; d++)
                {
                    int nx = cx + StepX[d], nz = cz + StepZ[d];
                    if (nx < 0 || nz < 0 || nx >= width || nz >= depth) continue;
                    int next = nz * width + nx;
                    if (_from[next] >= 0 || !Linked(terrain, cx, cz, nx, nz)) continue;
                    // Diagonal: both side cells too, so no corner is cut over the void.
                    if (d >= 4 && (!Linked(terrain, cx, cz, nx, cz) || !Linked(terrain, cx, cz, cx, nz))) continue;
                    if (!escaping && Dangerous(terrain, round, nx, nz)) continue;
                    _from[next] = c;
                    _queue[tail++] = next;
                }
            }

            if (best == start)
                return goal.HasValue && goalCell == start ? new Vector2(goal.Value.x - position.x, goal.Value.z - position.z).normalized : Vector2.zero;
            int step = best;
            while (_from[step] != start) step = _from[step];
            var to = new Vector2(step % width + 0.5f - position.x, step / width + 0.5f - position.z);
            return to.normalized;
        }

        // Neighbour cells are linked when the heights at both sides of their shared edge allow walking across.
        static bool Linked(ITerrain terrain, int ax, int az, int bx, int bz)
        {
            float dx = bx - ax, dz = bz - az;
            if (!terrain.TryGetGroundHeight(ax + 0.5f + dx * 0.45f, az + 0.5f + dz * 0.45f, out float from)) return false;
            if (!terrain.TryGetGroundHeight(bx + 0.5f - dx * 0.45f, bz + 0.5f - dz * 0.45f, out float to)) return false;
            return to - from <= 0.55f && from - to <= MaxDrop;
        }

        // Never walk off: the move is bent around holes, walls and falling ground, or dropped.
        static Vector2 Safe(GameplayWorld world, RoundController round, PlayerSimulation self, Vector2 move, bool inDanger)
        {
            if (move == Vector2.zero) return move;
            move.Normalize();
            var terrain = world.Terrain;
            if (terrain == null)
            {
                if (world.Ground == null) return move;
                return world.Ground.HasGround(self.Position + new Vector3(move.x, 0f, move.y) * LookAhead) ? move : Vector2.zero;
            }
            for (int i = 0; i < Detours.Length; i++)
            {
                var candidate = Turn(move, Detours[i]);
                if (Clear(terrain, round, self, candidate, LookAhead, inDanger)) return candidate;
            }
            return Vector2.zero;
        }

        static bool Clear(ITerrain terrain, RoundController round, PlayerSimulation self, Vector2 direction, float length, bool inDanger)
        {
            Vector3 from = self.Position;
            float y = from.y;
            for (float d = 0.3f; ; d += 0.3f)
            {
                float at = Mathf.Min(d, length);
                float x = from.x + direction.x * at, z = from.z + direction.y * at;
                if (!Walkable(terrain, x, z, y, self.Tuning.stepHeight, out y)) return false;
                if (!inDanger && Dangerous(terrain, round, Cell(x), Cell(z))) return false;
                if (at >= length) return true;
            }
        }

        /// <summary>Ground under the shortest ride, and a step more.</summary>
        static bool SurfSafe(GameplayWorld world, RoundController round, PlayerSimulation self, Vector2 direction)
        {
            const float length = 3.2f;
            if (direction == Vector2.zero) return false;
            if (world.Terrain != null) return Clear(world.Terrain, round, self, direction.normalized, length, false);
            return world.Ground == null || world.Ground.HasGround(self.Position + new Vector3(direction.x, 0f, direction.y).normalized * length);
        }

        static bool DashSafe(GameplayWorld world, RoundController round, PlayerSimulation self, Vector2 direction)
        {
            if (self.DashChargesLeft <= 0 || direction == Vector2.zero) return false;
            float length = self.Stats.Get(StatIds.DashDistance, AugTag.DASH) + 0.6f;
            var terrain = world.Terrain;
            if (terrain != null) return Clear(terrain, round, self, direction.normalized, length, false);
            if (world.Ground == null) return true;
            return world.Ground.HasGround(self.Position + new Vector3(direction.x, 0f, direction.y).normalized * length);
        }
    }
}
