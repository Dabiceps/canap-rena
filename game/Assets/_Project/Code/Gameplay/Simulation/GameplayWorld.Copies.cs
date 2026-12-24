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
            if (request.CopyFactor <= 0f || request.Generation != 1 || !Carriers.IsSpell(request.Carrier)) return false;
            int slot = Carriers.SpellSlot(request.Carrier);
            var spell = owner.Kit.HasSpell(slot) ? owner.Kit.Spell(slot) : null;
            var line = spell?.shape as LineShape;
            var wall = spell?.shape as FallingWallShape;
            if (line == null && wall == null && !(spell?.shape is OppositeShadowShape)) return false;
            // Salve fires at the cast and at the impact: it has already copied this spell once.
            if (_impacting > 0 && CopiesAtTheCast(owner.Kit.Loadout(request.Carrier), request.SourceAugmentationId)) return true;

            var tags = request.Tags | AugTag.PROJ;
            Vector3 dir = PlayerSimulation.Planar(request.Direction);
            dir = dir.sqrMagnitude > Epsilon ? dir.normalized : owner.Facing;
            if (line != null) CopyLine(owner, in request, tags, dir, line.warning);
            else if (wall != null) CopyWall(owner, in request, tags, dir, wall);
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
            Vector3 forward = Quaternion.AngleAxis(-request.CopyTurn, Vector3.up) * dir;
            float half = Mathf.Max(0.5f, owner.Kit.Stats(request.Carrier).Get(StatIds.SpellRadius, tags));
            float arc = request.CopyStep > 0.5f ? half / Mathf.Tan(request.CopyStep * 0.5f * Mathf.Deg2Rad) : 0f;
            var wall = MakeWall(owner, request.Carrier, tags, owner.Position + forward * (shape.distance - arc) + dir * arc, dir,
                Mathf.Min(request.Damage * _castFactor, owner.Tuning.maxHitDamage), shape.fallSeconds);
            wall.Generation = request.Generation;
            StandWall(owner, wall, WallCellQuota + StandingCells(owner.Id));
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
