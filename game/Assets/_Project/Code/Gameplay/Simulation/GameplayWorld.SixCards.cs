using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>
    /// The six cards of the ball (Semis, Pluie, Satellites, Avalanche, Laisse, Fusion) on the spells that are not shots. Each one is read from the stats of the carrier
    /// and acts on the object of the spell (its state, its shape's SpawnChild), never on a pair of spell and card.
    /// </summary>
    public sealed partial class GameplayWorld
    {
        const string SowId = "AUG_PROJ_SOW", RainId = "AUG_PROJ_RAIN", AvalancheId = "AUG_PROJ_AVALANCHE", LeashId = "AUG_PROJ_LEASH", FusionId = "AUG_PROJ_FUSION", SatellitesId = "AUG_PROJ_SATELLITES";

        /// <summary>True when the carrier holds the card; <paramref name="bit"/> is its mark in a lineage.</summary>
        bool BuildCard(PlayerSimulation owner, Carrier carrier, string id, out ulong bit)
        {
            bit = 0UL;
            var loadout = owner.Kit.Loadout(carrier);
            if (loadout == null) return false;
            var all = loadout.Instances;
            for (int i = 0; i < all.Count; i++) if (all[i].Definition.id == id) { bit = all[i].Bit; return true; }
            return false;
        }

        /// <summary>Avalanche: how much of its starting size an object gains over <paramref name="travel"/> metres (0 without the card). It stops at three times its size.</summary>
        float GrowStep(PlayerSimulation owner, Carrier carrier, AugTag tags, float travel)
            => Mathf.Max(0f, owner.Kit.Stats(carrier).Get(StatIds.AvalancheGrowth, tags | AugTag.PROJ)) * travel;

        /// <summary>Laisse: the object turns by the angle its caster turns the aim (360 degrees per second at most), as the shot does.</summary>
        void LeashSteer(PlayerSimulation owner, Carrier carrier, AugTag tags, ref float yaw, ref bool started, ref Vector3 direction, float dt)
        {
            if (owner.Kit.Stats(carrier).Get(StatIds.Leash, tags | AugTag.PROJ) <= 0.5f) return;
            Vector3 aim = PlayerSimulation.Planar(owner.Aim);
            if (aim.sqrMagnitude < Epsilon) return;
            float now = Mathf.Atan2(aim.x, aim.z) * Mathf.Rad2Deg;
            if (!started) { started = true; yaw = now; return; }
            float turn = Mathf.Clamp(Mathf.DeltaAngle(yaw, now), -360f * dt, 360f * dt);
            yaw += turn;
            direction = Quaternion.AngleAxis(turn, Vector3.up) * direction;
        }

        /// <summary>Semis on an object that moves or strikes along a way: a small copy of the spell every 2 m, left then right. A seed does not sow.</summary>
        void SowAlong(PlayerSimulation owner, Carrier carrier, AugTag tags, ref float carry, ref int count, float travel, Vector3 position, Vector3 direction, int launch, ulong lineage, float scale, float damage)
        {
            if (launch == 0 || !BuildCard(owner, carrier, SowId, out ulong bit) || (lineage & bit) != 0UL) return;
            float step = Mathf.Max(0.5f, owner.Kit.Stats(carrier).Get(StatIds.SowEvery, tags | AugTag.PROJ));
            carry += travel;
            while (carry >= step)
            {
                carry -= step;
                Spawn(new SpawnRequest
                {
                    OwnerId = owner.Id, Carrier = carrier, Kind = OffensiveKind.Projectile, Tags = tags | AugTag.PROJ, Generation = 1, Position = position,
                    Direction = Quaternion.AngleAxis(count++ % 2 == 0 ? 90f : -90f, Vector3.up) * direction, Damage = damage * 0.5f, CopyFactor = 0.5f,
                    Lineage = lineage | bit, Scale = scale * 0.65f, ScaleToMother = 0.65f, LaunchId = launch,
                });
            }
        }
    }
}
