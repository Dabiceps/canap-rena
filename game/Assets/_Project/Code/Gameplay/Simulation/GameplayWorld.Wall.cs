using System.Collections.Generic;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>Muraille: cells of the terrain standing in a line (a cover like any other), that its caster can drop forward.</summary>
    public sealed class WallState
    {
        public int Id, OwnerId;
        public Carrier Carrier;
        public AugTag Tags;
        public Vector3 Center, Direction;
        public float HalfWidth, Reach, Remaining, Damage, Knockback, FallSeconds;
        /// <summary>Seconds before it hits the ground, once dropped.</summary>
        public float FallLeft;
        public bool Falling;
        /// <summary>1 = the copy of a card.</summary>
        public int Generation;
        /// <summary>BUILDS.md: the cast it belongs to, the cards that acted on its ancestors, its size relative to the first wall.</summary>
        public int Launch;
        public ulong Lineage;
        public float Scale = 1f;
        internal float StartReach;
        internal readonly List<Vector2Int> Cells = new List<Vector2Int>(5);
        /// <summary>The cells it still stands on.</summary>
        public IReadOnlyList<Vector2Int> StandingOn => Cells;
    }

    public sealed partial class GameplayWorld
    {
        readonly List<WallState> _walls = new List<WallState>(4);
        public IReadOnlyList<WallState> Walls => _walls;

        const int WallCellQuota = 9; // the cells of one player: two walls and a block raised by a card

        internal WallState StandingWall(int ownerId, Carrier carrier)
        {
            for (int i = 0; i < _walls.Count; i++)
                if (_walls[i].OwnerId == ownerId && _walls[i].Carrier == carrier && !_walls[i].Falling) return _walls[i];
            return null;
        }

        internal void RaiseWall(PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim, float distance, float fallSeconds)
        {
            BeginSpell(carrier, out _);
            float damage = caster.Kit.Stats(carrier).Get(StatIds.SpellDamage, tags);
            var wall = MakeWall(caster, carrier, tags, caster.Position + aim * distance, aim, damage * _castFactor, fallSeconds);
            wall.Launch = wall.Id; // the wall names the cast
            _spellLaunch = wall.Id;
            StandWall(caster, wall, WallCellQuota);
            EndSpell(caster, carrier, tags, aim, damage, wall.Id);
        }

        WallState MakeWall(PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 center, Vector3 aim, float damage, float fallSeconds)
        {
            var stats = caster.Kit.Stats(carrier);
            var spell = caster.Kit.Spell(Carriers.SpellSlot(carrier));
            var hit = SpellHit(caster, carrier, tags, stats, aim);
            return new WallState
            {
                Id = hit.SubjectId, OwnerId = caster.Id, Carrier = carrier, Tags = tags, Center = center, Direction = aim,
                HalfWidth = Mathf.Max(0.5f, stats.Get(StatIds.SpellRadius, tags)), Reach = stats.Get(StatIds.SpellRange, tags),
                Remaining = spell != null ? spell.duration : 5f, Damage = damage, Knockback = hit.Knockback, FallSeconds = fallSeconds,
            };
        }

        void StandWall(PlayerSimulation caster, WallState wall, int quota)
        {
            Vector3 aim = wall.Direction;
            var terrain = Terrain;
            if (terrain != null)
            {
                Vector3 side = new Vector3(aim.z, 0f, -aim.x);
                int count = Mathf.Max(1, Mathf.RoundToInt(wall.HalfWidth * 2f));
                for (int i = 0; i < count; i++)
                {
                    Vector3 at = wall.Center + side * (i - (count - 1) * 0.5f);
                    var cell = new Vector2Int(Mathf.FloorToInt(at.x), Mathf.FloorToInt(at.z));
                    if (wall.Generation > 0 && InAWall(cell)) continue; // the copies never share a cell
                    if (!wall.Cells.Contains(cell) && TryPlaceCell(terrain, caster.Id, cell.x, cell.y, TemporaryKind.Pillar, wall.Remaining, quota)) wall.Cells.Add(cell);
                }
            }
            if (terrain == null || wall.Cells.Count > 0) _walls.Add(wall); // nowhere to stand (void, bodies): nothing rises
        }

        bool InAWall(Vector2Int cell)
        {
            for (int i = 0; i < _walls.Count; i++) if (_walls[i].Cells.Contains(cell)) return true;
            return false;
        }

        int StandingCells(int ownerId)
        {
            int n = 0;
            for (int i = 0; i < _walls.Count; i++) if (_walls[i].OwnerId == ownerId) n += _walls[i].Cells.Count;
            return n;
        }

        internal void DropWall(PlayerSimulation caster, Carrier carrier, Vector3 aim)
        {
            var wall = StandingWall(caster.Id, carrier);
            if (wall == null) return;
            aim = Flat(aim, wall.Direction);
            bool leash = caster.Kit.Stats(carrier).Get(StatIds.Leash, wall.Tags | AugTag.PROJ) > 0.5f; // Laisse: it falls where he aims now, its copies by the same turn
            float turn = leash ? Vector3.SignedAngle(wall.Direction, aim, Vector3.up) : 0f;
            for (int i = 0; leash && i < _walls.Count; i++)
                if (_walls[i].OwnerId == caster.Id && _walls[i].Carrier == carrier && !_walls[i].Falling) _walls[i].Direction = Quaternion.AngleAxis(turn, Vector3.up) * _walls[i].Direction;
            Lean(wall);
            for (int i = 0; i < _walls.Count; i++) // the copies fall with it, each one forward
                if (_walls[i].Generation > 0 && _walls[i].OwnerId == caster.Id && _walls[i].Carrier == carrier && !_walls[i].Falling) Lean(_walls[i]);
        }

        void Lean(WallState wall)
        {
            wall.Falling = true;
            wall.FallLeft = wall.FallSeconds;
            RemoveCells(wall); // no longer a cover
        }

        void RemoveCells(WallState wall)
        {
            for (int c = 0; c < wall.Cells.Count; c++)
                for (int i = 0; i < _temporaries.Length; i++)
                    if (_temporaries[i].Used && _temporaries[i].Kind == TemporaryKind.Pillar && _temporaries[i].OwnerId == wall.OwnerId
                        && _temporaries[i].Cx == wall.Cells[c].x && _temporaries[i].Cz == wall.Cells[c].y) ExpireTemporary(Terrain, i);
            wall.Cells.Clear();
        }

        void StepWalls(float dt)
        {
            for (int i = 0; i < _walls.Count; i++)
            {
                var w = _walls[i];
                var owner = GetPlayer(w.OwnerId);
                if (owner == null || owner.IsRemoved) { _walls.RemoveAt(i--); continue; }
                if (!w.Falling)
                {
                    w.Remaining -= dt;
                    float grow = GrowStep(owner, w.Carrier, w.Tags, dt * WaitGrowth); // Avalanche: the longer it stands, the farther it falls
                    if (grow > 0f) { if (w.StartReach <= 0f) w.StartReach = w.Reach; w.Reach = Mathf.Max(w.Reach, Mathf.Min(w.StartReach * 2f, w.Reach + w.StartReach * grow)); }
                    if (Terrain != null) w.Cells.RemoveAll(c => Terrain.TemporaryAt(c.x, c.y) != TemporaryKind.Pillar);
                    if (w.Remaining <= Epsilon || (Terrain != null && w.Cells.Count == 0)) _walls.RemoveAt(i--); // its time is over, or it was broken
                    continue;
                }
                w.FallLeft -= dt;
                if (w.FallLeft > Epsilon) continue;
                _walls.RemoveAt(i--);
                LandWall(owner, w);
            }
        }

        void LandWall(PlayerSimulation owner, WallState w)
        {
            PlayerSimulation first = null;
            float firstAlong = float.MaxValue;
            Vector3 side = new Vector3(w.Direction.z, 0f, -w.Direction.x);
            for (int t = 0; t < _players.Count; t++)
            {
                var target = _players[t];
                if (target == owner || target.State != PlayerLifeState.Alive) continue;
                Vector3 offset = PlayerSimulation.Planar(target.Position - w.Center);
                float along = Vector3.Dot(offset, w.Direction);
                if (along < -0.2f || along > w.Reach + target.HitRadius || Mathf.Abs(Vector3.Dot(offset, side)) > w.HalfWidth + target.HitRadius) continue;
                if (target.IsParrying && !target.IsInvulnerable) { target.ParrySucceeded(owner, w.Tags, w.Id); continue; }
                var hit = new HitInfo
                {
                    AttackerId = owner.Id, SubjectId = w.Id, Carrier = w.Carrier, Tags = w.Tags, Generation = w.Generation,
                    Damage = Mathf.Min(w.Damage, owner.Tuning.maxHitDamage), Knockback = w.Knockback * (w.StartReach > 0f ? Mathf.Clamp(w.Reach / w.StartReach, 1f, 2f) : 1f), Direction = w.Direction, LaunchId = w.Launch,
                };
                if (ApplyHit(owner, target, hit) && along < firstAlong) { first = target; firstAlong = along; }
            }
            BreakShadowsAlong(owner.Id, w.Center, w.Center + w.Direction * w.Reach, w.HalfWidth * 0.8f);
            // One fall, one strong moment: on the nearest one touched, else in the middle of the slab.
            Vector3 middle = w.Center + w.Direction * (w.Reach * 0.5f);
            StrongMoment(owner, w.Carrier, w.Tags, w.Id, first != null ? first.Id : -1, first != null ? first.Position : middle, w.Direction, w.Damage, w.HalfWidth, middle, w.Generation,
                owner.Kit.Spell(Carriers.SpellSlot(w.Carrier))?.element ?? AugTag.None, // a copy has no family, its fall is drawn all the same
                w.Launch, w.Lineage, w.Scale);
            WallReturn(owner, w, middle);
            WallSows(owner, w, middle);
        }

        /// <summary>Semis on a wall: where it has fallen, a small one stands up at each end and falls outward.</summary>
        void WallSows(PlayerSimulation owner, WallState w, Vector3 middle)
        {
            if (w.Launch == 0 || !BuildCard(owner, w.Carrier, SowId, out ulong bit) || (w.Lineage & bit) != 0UL || w.Scale * 0.65f < PlayerTuning.MinScale - 1e-4f) return;
            if (!(owner.Kit.Spell(Carriers.SpellSlot(w.Carrier))?.shape is FallingWallShape shape)) return;
            Vector3 side = new Vector3(w.Direction.z, 0f, -w.Direction.x);
            for (int n = -1; n <= 1; n += 2)
            {
                if (LiveInLaunch(w.Launch) >= owner.Tuning.maxObjectsPerLaunch) return;
                Vector3 dir = side * n;
                var request = new SpawnRequest
                {
                    OwnerId = owner.Id, Carrier = w.Carrier, Kind = OffensiveKind.Projectile, Tags = w.Tags | AugTag.PROJ, Generation = 1, Position = middle + dir * (w.HalfWidth * 0.6f), Direction = dir,
                    Damage = w.Damage * 0.5f, Ring = true, CopyTurn = 0f, Lineage = w.Lineage | bit, Scale = w.Scale * 0.65f, ScaleToMother = 0.65f, LaunchId = w.Launch,
                };
                var seed = CopyWall(owner, in request, w.Tags | AugTag.PROJ, dir, shape);
                if (seed != null && _walls.Contains(seed) && !seed.Falling) Lean(seed);
            }
        }

        /// <summary>Boomerang on a wall: once it has fallen, a smaller one stands beyond it and falls back toward the caster.</summary>
        void WallReturn(PlayerSimulation owner, WallState w, Vector3 middle)
        {
            if (w.Generation > 0 || w.Launch == 0 || owner.Kit.Stats(w.Carrier).Get(StatIds.BoomerangReturn, w.Tags | AugTag.PROJ) <= 0.5f) return;
            if (w.Scale * 0.85f < PlayerTuning.MinScale - 1e-4f || LiveInLaunch(w.Launch) >= owner.Tuning.maxObjectsPerLaunch) return;
            var shape = owner.Kit.Spell(Carriers.SpellSlot(w.Carrier))?.shape as FallingWallShape;
            if (shape == null) return;
            Vector3 home = PlayerSimulation.Planar(owner.Position - middle);
            Vector3 dir = home.sqrMagnitude > Epsilon ? home.normalized : -w.Direction;
            var request = new SpawnRequest
            {
                OwnerId = owner.Id, Carrier = w.Carrier, Kind = OffensiveKind.Projectile, Tags = w.Tags | AugTag.PROJ, Generation = 1, Position = middle - dir * 0.2f, Direction = dir,
                Damage = w.Damage * 0.7f, Ring = true, CopyTurn = 0f, Lineage = w.Lineage, Scale = w.Scale * 0.85f, ScaleToMother = 0.85f, LaunchId = w.Launch,
            };
            var back = CopyWall(owner, in request, w.Tags | AugTag.PROJ, dir, shape);
            if (back != null && _walls.Contains(back)) Lean(back);
        }
    }
}
