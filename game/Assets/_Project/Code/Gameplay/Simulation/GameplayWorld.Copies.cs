using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>
    /// The copies a card makes (Salve at the cast, Fourche at the impact) of a spell that does not fly: each one is the spell again,
    /// a line, a wall or a shadow, never a shot without speed at the feet of the caster. A copy carries generation 1: it is not copied
    /// again. It has no family, like every other copy.
    /// </summary>
    public sealed partial class GameplayWorld
    {
        /// <summary>The shadow whose blow is being resolved: its copies are born from it.</summary>
        ShadowState _touching;

        /// <summary>True when the request was a copy of a spell that does not fly (made here, or refused by its rule).</summary>
        bool CopyStandingSpell(PlayerSimulation owner, in SpawnRequest request)
        {
            bool bound = request.LaunchId > 0; // BUILDS.md: a child of the whirl or of the wall is a whirl or a wall, whatever the card that makes it
            if (!Carriers.IsSpell(request.Carrier) || (!bound && (request.CopyFactor <= 0f || request.Generation != 1))) return false;
            int slot = Carriers.SpellSlot(request.Carrier);
            var spell = owner.Kit.HasSpell(slot) ? owner.Kit.Spell(slot) : null;
            var shape = spell?.shape;
            if (shape == null || !shape.MakesChildren) return false; // a shot: the shot engine makes its children
            // Salve fires at the cast and at the impact: it has already copied this spell once (outside the lineage engine, which has its own rule).
            if (_impacting > 0 && request.Generation == 1 && CopiesAtTheCast(owner.Kit.Loadout(request.Carrier), request.SourceAugmentationId)) return true;

            var tags = request.Tags | AugTag.PROJ;
            Vector3 dir = PlayerSimulation.Planar(request.Direction);
            dir = dir.sqrMagnitude > Epsilon ? dir.normalized : owner.Facing;
            return shape.SpawnChild(this, owner, in request, tags, dir);
        }

        static bool CopiesAtTheCast(AugmentationLoadout loadout, string cardId)
        {
            if (loadout == null || cardId == null) return false;
            var all = loadout.Instances;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].Definition.id != cardId) continue;
                var effects = all[i].Definition.effects;
                for (int e = 0; e < effects.Count; e++)
                    if (effects[e].trigger == TriggerKind.OnCast && effects[e].effect is SpawnProjectilesEffect) return true;
            }
            return false;
        }

        // Its own line, from the caster or from the body touched (which it spares), with the same thread before it.
        internal void CopyLine(PlayerSimulation owner, in SpawnRequest request, AugTag tags, Vector3 dir, float warning)
        {
            var line = MakeLine(owner, request.Carrier, tags, request.Position, dir, Mathf.Min(request.Damage, owner.Tuning.maxHitDamage), warning);
            line.Generation = request.Generation;
            line.IgnoreId = _impactTargetId;
            float scale = request.Scale > 0f ? request.Scale : 1f;
            if (request.LaunchId > 0) { line.Launch = request.LaunchId; line.Lineage = request.Lineage; line.Scale = scale; line.Length *= scale; line.Range *= scale; line.HalfWidth = Mathf.Max(0.1f, line.HalfWidth * scale); }
            _lines.Add(line);
        }

        // Side by side on a wide arc whose centre is far behind the caster: the feet touch, the falls spread out, the back stays open.
        internal WallState CopyWall(PlayerSimulation owner, in SpawnRequest request, AugTag tags, Vector3 dir, FallingWallShape shape)
        {
            float scale = request.LaunchId > 0 && request.Scale > 0f ? request.Scale : 1f;
            Vector3 forward = Quaternion.AngleAxis(-request.CopyTurn, Vector3.up) * dir;
            float half = Mathf.Max(0.5f, owner.Kit.Stats(request.Carrier).Get(StatIds.SpellRadius, tags) * scale);
            WallState wall;
            if (_dropping)
            {
                wall = MakeWall(owner, request.Carrier, tags, request.Position, dir, Mathf.Min(request.Damage * _castFactor, owner.Tuning.maxHitDamage), shape.fallSeconds); // out of the sky, on the very place
            }
            else if (request.LaunchId > 0 && request.Ring)
            {
                // A ring of small walls around the place of the fall: each one faces away from it and falls outward.
                Vector3 outward = Quaternion.AngleAxis(request.CopyTurn, Vector3.up) * dir;
                wall = MakeWall(owner, request.Carrier, tags, request.Position + outward * (shape.distance * 0.5f * scale + 0.4f), outward,
                    Mathf.Min(request.Damage * _castFactor, owner.Tuning.maxHitDamage), shape.fallSeconds);
            }
            else
            {
                float arc = request.CopyStep > 0.5f ? half / Mathf.Tan(request.CopyStep * 0.5f * Mathf.Deg2Rad) : 0f;
                wall = MakeWall(owner, request.Carrier, tags, owner.Position + forward * (shape.distance - arc) + dir * arc, dir,
                    Mathf.Min(request.Damage * _castFactor, owner.Tuning.maxHitDamage), shape.fallSeconds);
            }
            wall.Generation = request.Generation;
            wall.HalfWidth = Mathf.Max(0.5f, wall.HalfWidth * scale);
            wall.Launch = request.LaunchId; wall.Lineage = request.Lineage; wall.Scale = scale;
            StandWall(owner, wall, WallCellQuota + StandingCells(owner.Id));
            if ((_impacting > 0 || _dropping) && request.LaunchId > 0 && _walls.Contains(wall)) Lean(wall); // born at the fall of another: it falls at once
            return wall;
        }

        // A smaller whirl where the strong moment happened (or at the cast, beside the first one), the same spell with its calibre and its draught scaled.
        internal void CopyTornado(PlayerSimulation owner, in SpawnRequest request, AugTag tags, Vector3 dir, TornadoShape shape)
        {
            var stats = owner.Kit.Stats(request.Carrier);
            float scale = request.Scale > 0f ? request.Scale : 1f;
            float baseCore = Mathf.Max(0.2f, stats.Get(StatIds.SpellRadius, tags));
            float core = Mathf.Max(0.2f, baseCore * scale);
            float drawScale = baseCore / Mathf.Max(0.01f, stats.GetBase(StatIds.SpellRadius)) * scale;
            AugTag shot = AugTag.PROJ;
            var whirl = new TornadoState
            {
                Id = NextObjectId(), OwnerId = owner.Id, Carrier = request.Carrier, Tags = tags & ~AugTag.PROJ, Position = request.Position, Direction = dir,
                CoreRadius = core, PullRadius = shape.pullRadius * drawScale, PullSpeed = shape.pullSpeed, Speed = stats.Get(StatIds.SpellSpeed, tags),
                Remaining = request.Range > 0f ? request.Range : stats.Get(StatIds.SpellRange, tags), Damage = request.Damage, Knockback = stats.Get(StatIds.SpellKnockback, tags) * stats.Get(StatIds.Knockback, tags),
                Range = stats.Get(StatIds.SpellRange, tags), BouncesLeft = Mathf.Max(0, Mathf.RoundToInt(stats.Get(StatIds.Bounces, tags | shot))),
                Falloff = Mathf.Clamp01(stats.Get(StatIds.BounceDamageFalloff, tags | shot)),
                Launch = request.LaunchId, Lineage = request.Lineage, Scale = scale,
                SeekTurnRate = Mathf.Max(0f, stats.Get(StatIds.SeekTurnRate, tags | shot)), SeekCone = Mathf.Clamp(stats.Get(StatIds.SeekCone, tags | shot), 0f, 180f),
                Generation = 1,
            };
            if (_impactTargetId >= 0) whirl.Touched.Add(_impactTargetId); // spat out: it is left alone
            _tornadoes.Add(whirl);
            Emit(new GameplayEvent(GameplayEventKind.Cast, owner.Id, -1, whirl.Id, tags, request.Position, dir, Carriers.SpellSlot(request.Carrier)));
            RememberStanding(whirl.Id, owner, request.Carrier, tags, request.Position, dir, request.Damage, scale, request.LaunchId, request.Lineage, 1);
            _pendingWhirls.Add(whirl); // its OnCast runs at the next flush, never inside the trigger that made it
        }

        struct ChildCast { public int OwnerId, SubjectId, Launch; public Carrier Carrier; public AugTag Tags; public Vector3 Position, Direction; public float Amount, Scale; public ulong Lineage; }
        readonly System.Collections.Generic.List<ChildCast> _pendingCasts = new System.Collections.Generic.List<ChildCast>(4);

        /// <summary>The child of a spell asks the cards it has not met to act (OnCast), at the next flush: never inside the trigger that made it.</summary>
        void QueueChildCast(PlayerSimulation owner, Carrier carrier, AugTag tags, int subjectId, Vector3 position, Vector3 direction, float amount, ulong lineage, float scale, int launch)
        {
            RememberStanding(subjectId, owner, carrier, tags, position, direction, amount, scale, launch, lineage, 1);
            _pendingCasts.Add(new ChildCast { OwnerId = owner.Id, Carrier = carrier, Tags = tags, SubjectId = subjectId, Position = position, Direction = direction, Amount = amount, Lineage = lineage, Scale = scale, Launch = launch });
        }

        readonly System.Collections.Generic.List<TornadoState> _pendingWhirls = new System.Collections.Generic.List<TornadoState>(4);

        /// <summary>The first whirl of a cast is born with its cards' OnCast: a child asks the same of the cards it has not met.</summary>
        void FlushPendingWhirls()
        {
            if (_pendingCasts.Count > 0)
            {
                var casts = _pendingCasts.GetRange(0, _pendingCasts.Count);
                _pendingCasts.Clear();
                for (int i = 0; i < casts.Count; i++)
                {
                    var c = casts[i];
                    var who = GetPlayer(c.OwnerId);
                    if (who == null || who.IsRemoved) continue;
                    Trigger(who, TriggerKind.OnCast, c.Carrier, new TriggerArgs
                    {
                        SubjectTags = c.Tags, SubjectId = c.SubjectId, TargetId = -1, Generation = 1, Position = c.Position, Direction = c.Direction, Amount = c.Amount,
                        Lineage = c.Lineage, Scale = c.Scale, LaunchId = c.Launch,
                    });
                }
            }
            int n = _pendingWhirls.Count;
            if (n == 0) return;
            var batch = _pendingWhirls.GetRange(0, n);
            _pendingWhirls.RemoveRange(0, n);
            for (int i = 0; i < batch.Count; i++)
            {
                var whirl = batch[i];
                var owner = GetPlayer(whirl.OwnerId);
                if (owner == null || owner.IsRemoved || !_tornadoes.Contains(whirl)) continue;
                Trigger(owner, TriggerKind.OnCast, whirl.Carrier, new TriggerArgs
                {
                    SubjectTags = whirl.Tags | AugTag.PROJ, SubjectId = whirl.Id, TargetId = -1, Generation = 1, Position = whirl.Position, Direction = whirl.Direction, Amount = whirl.Damage,
                    Lineage = whirl.Lineage, Scale = whirl.Scale, LaunchId = whirl.Launch,
                });
            }
        }

        // One more shadow around the caster, at the first free angle on the way out.
        internal void CopyShadow(PlayerSimulation owner, in SpawnRequest request, AugTag tags, Vector3 dir, SpellDefinition spell)
        {
            var source = _touching;
            if (_dropping || _sowing) // at the very place, across the way to its caster
            {
                Vector3 at = request.Position + (_sowing ? dir * 1.4f : Vector3.zero);
                float room = owner.Kit.Stats(request.Carrier).Get(StatIds.SpellRadius, tags) * request.Scale;
                if (!CanStand(ref at) || ShadowNear(owner.Id, at, room)) return;
                var alone = ShadowAt(owner, request.Carrier, tags, at, Flat(at - owner.Position, dir), spell);
                alone.Share *= request.CopyFactor;
                BirthShadow(owner, alone, in request);
                return;
            }
            if (_impacting > 0 && (source == null || source.Copied)) return; // one series per shadow, however many blows it gives
            float step = Mathf.Max(15f, request.CopyStep), side = request.CopyTurn < 0f ? -1f : 1f;
            if (source != null) dir = Quaternion.AngleAxis(request.CopyTurn, Vector3.up) * source.Axis;
            for (int i = 0; i < 12; i++)
            {
                Vector3 axis = Quaternion.AngleAxis(side * step * i, Vector3.up) * dir;
                var copy = MakeShadow(owner, request.Carrier, tags, axis, spell, true);
                if (copy == null) continue;
                copy.Share = (source != null ? source.Share : copy.Share) * request.CopyFactor;
                if (source != null) copy.Remaining = source.Remaining;
                BirthShadow(owner, copy, in request);
                return;
            }
        }

        /// <summary>A real shadow of the cast: smaller, counted in its 40 objects and its 60 damage, with the cards it has not met.</summary>
        void BirthShadow(PlayerSimulation owner, ShadowState s, in SpawnRequest r)
        {
            s.Generation = Mathf.Max(1, r.Generation);
            s.Launch = r.LaunchId;
            s.Lineage = r.Lineage;
            s.Scale = r.Scale > 0f ? r.Scale : 1f;
            s.Damage = r.Damage;
            s.Size *= Mathf.Clamp(s.Scale, 0.4f, 1f);
            _shadows.Add(s);
            _newborns.Add(s);
            RememberStanding(s.Id, owner, s.Carrier, s.Tags, s.Position, s.Axis, s.Damage, s.Scale, s.Launch, s.Lineage, 1);
        }

        /// <summary>The strong moment of a shadow: the cards that copy know which one touched, and copy it once.</summary>
        void BeginShadowTouch(ShadowState s, out int before) { _touching = s; before = _shadows.Count; }

        void EndShadowTouch(int before)
        {
            if (_touching != null && _shadows.Count > before) _touching.Copied = true;
            _touching = null;
        }

        ShadowState ShadowById(int id)
        {
            for (int i = 0; i < _shadows.Count; i++) if (_shadows[i].Id == id) return _shadows[i];
            return null;
        }
    }
}
