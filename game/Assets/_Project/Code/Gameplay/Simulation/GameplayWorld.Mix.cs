using CanapRena.Core;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>The elements mixing in the map (KIT §6.2): zones, wells, walls and shots, driven by <see cref="ElementMix.Rules"/>.</summary>
    public sealed partial class GameplayWorld
    {
        const float MixWallReach = 1.4f;

        // Elements of the wall being placed (set by CastWall around PlaceTerrain, stored on each cell).
        AugTag _placeTags;

        void StepMix(float dt)
        {
            var rules = ElementMix.Rules;
            // shots: take the elements of the zones and wells they cross, electrify and melt on the way
            for (int j = 0; j < _projectiles.Count; j++)
            {
                var pr = _projectiles[j];
                if (!pr.Alive) continue;
                for (int r = 0; r < rules.Length; r++)
                    if (rules[r].Kind == MixKind.Absorb) AbsorbAt(pr, rules[r]);
                var elements = pr.Tags & ElementMix.Elements;
                if (elements == AugTag.None) continue;
                for (int r = 0; r < rules.Length; r++) Touch(pr.OwnerId, elements, pr.Position, pr.Radius, in rules[r]);
            }
            // zones with each other
            for (int r = 0; r < rules.Length; r++)
            {
                var rule = rules[r];
                if (rule.Kind != MixKind.Merge && rule.Kind != MixKind.Electrify) continue;
                for (int i = 0; i < _zones.Length; i++)
                {
                    var a = _zones[i];
                    if (!a.Active) continue;
                    if (rule.Kind == MixKind.Electrify) { Touch(a.OwnerId, a.Tags & ElementMix.Elements, a.Position, a.Radius, in rule, a); continue; }
                    if (!a.Tags.HasAny(rule.A)) continue;
                    for (int k = 0; k < _zones.Length; k++)
                    {
                        var b = _zones[k];
                        if (k == i || !b.Active || !b.Tags.HasAny(rule.B)) continue;
                        float reach = a.Radius + b.Radius;
                        if (PlayerSimulation.Planar(a.Position - b.Position).sqrMagnitude > reach * reach) continue;
                        Become(a, rule);
                        Become(b, rule);
                    }
                }
            }
            // slowing zones
            for (int r = 0; r < rules.Length; r++)
            {
                var rule = rules[r];
                if (rule.Kind != MixKind.Slow) continue;
                for (int i = 0; i < _zones.Length; i++)
                {
                    var z = _zones[i];
                    if (!z.Active || !z.Tags.HasAny(rule.A)) continue;
                    for (int t = 0; t < _players.Count; t++)
                    {
                        var p = _players[t];
                        if (p.State != PlayerLifeState.Alive) continue;
                        float reach = z.Radius + p.HitRadius;
                        if (PlayerSimulation.Planar(p.Position - z.Position).sqrMagnitude > reach * reach) continue;
                        ApplyStatus(new StatusRequest { SourceId = -1, TargetId = p.Id, StatusId = "mix_slow", Tags = rule.A, Duration = 0.3f, SlowPerStack = rule.Value, MaxStacks = 1 });
                    }
                }
            }
        }

        void AbsorbAt(ProjectileState pr, in MixRule rule)
        {
            for (int i = 0; i < _zones.Length; i++)
            {
                var z = _zones[i];
                if (!z.Active) continue;
                float reach = z.Radius + pr.Radius;
                if (PlayerSimulation.Planar(pr.Position - z.Position).sqrMagnitude <= reach * reach) pr.Tags |= z.Tags & rule.A;
            }
            for (int i = 0; i < _wells.Count; i++)
            {
                var w = _wells[i];
                float reach = w.Radius + pr.Radius;
                if (PlayerSimulation.Planar(pr.Position - w.Position).sqrMagnitude > reach * reach) continue;
                // the well mixes: the shot leaves with what the well kept, and the well keeps what the shot brought
                var brought = pr.Tags & rule.A;
                pr.Tags |= w.Tags & rule.A;
                w.Tags |= brought;
            }
        }

        void Become(ZoneState z, in MixRule rule)
        {
            z.Tags = (z.Tags & ~(rule.A | rule.B)) | rule.Result;
            z.DamagePerSecond = 0f;
        }

        // Something carrying 'elements' at 'at' touches the zones and the walls around it.
        void Touch(int ownerId, AugTag elements, Vector3 at, float radius, in MixRule rule, ZoneState self = null)
        {
            if (rule.Kind == MixKind.Electrify)
            {
                if ((elements & rule.A) == AugTag.None) return;
                for (int i = 0; i < _zones.Length; i++)
                {
                    var z = _zones[i];
                    if (!z.Active || z == self || !z.Tags.HasAny(rule.B) || z.Tags.HasAny(rule.A)) continue;
                    float reach = z.Radius + radius;
                    if (PlayerSimulation.Planar(at - z.Position).sqrMagnitude > reach * reach) continue;
                    z.Tags |= rule.A;
                    z.OwnerId = ownerId;
                    z.DamagePerSecond = Mathf.Max(z.DamagePerSecond, rule.Value);
                    z.Remaining = Mathf.Max(z.Remaining, rule.Seconds);
                    z.Duration = Mathf.Max(z.Duration, rule.Seconds);
                }
                WallsTouched(ownerId, at, radius, in rule);
            }
            else if (rule.Kind == MixKind.Melt && (elements & rule.A) != AugTag.None) WallsTouched(ownerId, at, radius, in rule);
        }

        void WallsTouched(int ownerId, Vector3 at, float radius, in MixRule rule)
        {
            var terrain = Terrain;
            if (terrain == null) return;
            for (int i = 0; i < _temporaries.Length; i++)
            {
                ref var t = ref _temporaries[i];
                if (!t.Used || !t.Tags.HasAny(rule.B)) continue;
                var centre = new Vector3(t.Cx + 0.5f, at.y, t.Cz + 0.5f);
                float reach = MixWallReach + radius;
                if (PlayerSimulation.Planar(at - centre).sqrMagnitude > reach * reach) continue;
                if (rule.Kind == MixKind.Melt)
                {

                    ExpireTemporary(terrain, i);
                    AddMixZone(ownerId, centre, rule.Result, 0f, rule.Value, rule.Seconds);
                }
                else if (!t.Tags.HasAny(rule.A))
                {
                    t.Tags |= rule.A;
                    AddMixZone(ownerId, centre, rule.A | AugTag.FROST, rule.Value, 1.4f, rule.Seconds);
                }
            }
        }

        void AddMixZone(int ownerId, Vector3 at, AugTag tags, float dps, float radius, float seconds)
        {
            var spec = new TrailSpec { Active = true, OwnerId = ownerId, GroupId = NextObjectId(), Carrier = Carrier.None, Tags = tags, Generation = 1, Duration = seconds, DamagePerSecond = dps, Radius = radius };
            AddZone(in spec, at);
        }

        // A burst spell with an element that leaves the ground behind it (frost circle).
        void LeaveGround(PlayerSimulation caster, AugTag tags, Vector3 at, float radius)
        {
            var rules = ElementMix.Rules;
            for (int r = 0; r < rules.Length; r++)
            {
                if (rules[r].Kind != MixKind.Ground || !tags.HasAny(rules[r].A)) continue;
                AddMixZone(caster.Id, at, rules[r].Result, 0f, radius, rules[r].Seconds);
            }
        }
    }
}
