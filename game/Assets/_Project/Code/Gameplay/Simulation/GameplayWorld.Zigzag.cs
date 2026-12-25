using System.Collections.Generic;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    public sealed partial class GameplayWorld
    {
        /// <summary>Zigzag is a shot like any other (a block stops it, a parry takes it over) that also obeys its caster's button.</summary>
        static void MakeZigzag(ProjectileState p, int turns, float turnShare)
        {
            p.TurnsLeft = turns;
            p.TurnDamage = p.Damage * turnShare;
            p.Corners = new List<Vector3>(turns + 2) { p.Position };
        }

        internal bool CanTurnZigzag(PlayerSimulation caster, Carrier carrier)
        {
            for (int i = 0; i < _projectiles.Count; i++) if (IsTurning(_projectiles[i], caster, carrier)) return true;
            return false;
        }

        // The echoes and copies of the bolt turn with it. A parried one carries the parrier's carrier: it is lost.
        static bool IsTurning(ProjectileState p, PlayerSimulation caster, Carrier carrier)
            => p.Alive && p.TurnsLeft > 0 && p.OwnerId == caster.Id && p.Carrier == carrier;

        internal void TurnZigzag(PlayerSimulation caster, Carrier carrier, Vector3 aim)
        {
            Vector3 dir = PlayerSimulation.Planar(aim);
            if (dir.sqrMagnitude < Epsilon) return;
            dir.Normalize();
            int count = _projectiles.Count;
            for (int i = 0; i < count; i++)
            {
                var p = _projectiles[i];
                if (!IsTurning(p, caster, carrier)) continue;
                p.TurnsLeft--;
                p.Damage = Mathf.Min(p.Damage + p.TurnDamage, caster.Tuning.maxHitDamage);
                p.Direction = dir;
                p.Returning = false;
                p.Corners.Add(p.Position);
                if (p.Generation == 0 || p.LaunchId > 0) StrongMoment(caster, carrier, p.Tags, p.Id, -1, p.Position, dir, p.Damage, p.Corners.Count - 1, generation: p.Generation, launch: p.LaunchId, lineage: p.Lineage, scale: p.Scale);
            }
        }
    }
}
