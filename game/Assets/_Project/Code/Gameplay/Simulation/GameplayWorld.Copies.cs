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
            if (bound && spell?.shape != null && spell.shape.MakesChildren) return spell.shape.SpawnChild(this, owner, in request, request.Tags | AugTag.PROJ, request.Direction);
            var line = spell?.shape as LineShape;
            var wall = spell?.shape as FallingWallShape;
            var tornado = spell?.shape as TornadoShape;
            if (line == null && wall == null && tornado == null && !(spell?.shape is OppositeShadowShape)) return false;
            // Salve fires at the cast and at the impact: it has already copied this spell once (outside the lineage engine, which has its own rule).
            if (_impacting > 0 && request.Generation == 1 && CopiesAtTheCast(owner.Kit.Loadout(request.Carrier), request.SourceAugmentationId)) return true;

            var tags = request.Tags | AugTag.PROJ;
            Vector3 dir = PlayerSimulation.Planar(request.Direction);
            dir = dir.sqrMagnitude > Epsilon ? dir.normalized : owner.Facing;
            if (line != null) CopyLine(owner, in request, tags, dir, line.warning);
            else if (wall != null) CopyWall(owner, in request, tags, dir, wall);
            else if (tornado != null) CopyTornado(owner, in request, tags, dir, tornado);
            else CopyShadow(owner, in request, tags, dir, spell);
            return true;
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
        void CopyLine(PlayerSimulation owner, in SpawnRequest request, AugTag tags, Vector3 dir, float warning)
        {
            var line = MakeLine(owner, request.Carrier, tags, request.Position, dir, Mathf.Min(request.Damage, owner.Tuning.maxHitDamage), warning);
            line.Generation = request.Generation;
            line.IgnoreId = _impactTargetId;
            _lines.Add(line);
        }

        // Side by side on a wide arc whose centre is far behind the caster: the feet touch, the falls spread out, the back stays open.
        void CopyWall(PlayerSimulation owner, in SpawnRequest request, AugTag tags, Vector3 dir, FallingWallShape shape)
        {
            float scale = request.LaunchId > 0 && request.Scale > 0f ? request.Scale : 1f;
            Vector3 forward = Quaternion.AngleAxis(-request.CopyTurn, Vector3.up) * dir;
            float half = Mathf.Max(0.5f, owner.Kit.Stats(request.Carrier).Get(StatIds.SpellRadius, tags) * scale);
            WallState wall;
            if (request.LaunchId > 0 && request.Ring)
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
            if (_impacting > 0 && request.LaunchId > 0 && _walls.Contains(wall)) Lean(wall); // born at the fall of another: it falls at once
        }

        // A smaller whirl where the strong moment happened (or at the cast, beside the first one), the same spell with its calibre and its draught scaled.
        void CopyTornado(PlayerSimulation owner, in SpawnRequest request, AugTag tags, Vector3 dir, TornadoShape shape)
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
            };
            if (_impactTargetId >= 0) whirl.Touched.Add(_impactTargetId); // spat out: it is left alone
            _tornadoes.Add(whirl);
            Emit(new GameplayEvent(GameplayEventKind.Cast, owner.Id, -1, whirl.Id, tags, request.Position, dir, Carriers.SpellSlot(request.Carrier)));
            _pendingWhirls.Add(whirl); // its OnCast runs at the next flush, never inside the trigger that made it
        }

        readonly System.Collections.Generic.List<TornadoState> _pendingWhirls = new System.Collections.Generic.List<TornadoState>(4);

        /// <summary>The first whirl of a cast is born with its cards' OnCast: a child asks the same of the cards it has not met.</summary>
        void FlushPendingWhirls()
        {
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
        void CopyShadow(PlayerSimulation owner, in SpawnRequest request, AugTag tags, Vector3 dir, SpellDefinition spell)
        {
            var source = _touching;
            if (_impacting > 0 && (source == null || source.Copied)) return; // one series per shadow, however many blows it gives
            float step = Mathf.Max(15f, request.CopyStep), side = request.CopyTurn < 0f ? -1f : 1f;
            if (source != null) dir = Quaternion.AngleAxis(request.CopyTurn, Vector3.up) * source.Axis;
            for (int i = 0; i < 12; i++)
            {
                Vector3 axis = Quaternion.AngleAxis(side * step * i, Vector3.up) * dir;
                var copy = MakeShadow(owner, request.Carrier, tags, axis, spell, true);
                if (copy == null) continue;
                copy.Generation = request.Generation;
                copy.Share = (source != null ? source.Share : copy.Share) * request.CopyFactor;
                if (source != null) copy.Remaining = source.Remaining;
                _shadows.Add(copy);
                return;
            }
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
