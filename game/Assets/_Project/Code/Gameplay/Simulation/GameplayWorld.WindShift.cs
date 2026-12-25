using System;
using System.Collections.Generic;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>Whatever flies or is thrown around the caster leaves at once where he aims (Saute de vent).</summary>
    [Serializable]
    public sealed class WindShiftShape : SpellShape
    {
        internal override void Cast(GameplayWorld world, PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim) => world.CastWindShift(caster, carrier, tags, aim);
        internal override bool Refuses(string cardId) => cardId is "AUG_RELAY" or "AUG_DEF_VAMP" or "AUG_KILL_FIREWORK"; // a share of its damage, a kill: this spell has no damage of its own
        internal override bool MakesChildren => true;
        internal override bool SpawnChild(GameplayWorld world, PlayerSimulation owner, in SpawnRequest request, AugTag tags, Vector3 direction) => world.CopyWindShift(owner, in request);
    }

    /// <summary>Saute de vent: it acts in one step, then stays a moment for the picture.</summary>
    public sealed class WindShiftState : LotObject
    {
        public float Radius;
        /// <summary>A copy waits a little before it blows.</summary>
        public float Delay;
        /// <summary>How many things it turned.</summary>
        public int Changed;
        internal bool Blown;
        /// <summary>Avalanche: it has blown a second time, wider.</summary>
        public bool Again;
        internal override float Size { get => Radius; set => Radius = value; }
    }

    public sealed partial class GameplayWorld
    {
        readonly List<WindShiftState> _windShifts = new List<WindShiftState>(4);
        public IReadOnlyList<WindShiftState> WindShifts => _windShifts;
        const float WindShiftShown = 0.35f, WindShiftCopyDelay = 0.15f, WindShiftSwell = 1.6f;
        const int WindShiftMoments = 6;

        internal void CastWindShift(PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim)
        {
            BeginSpell(carrier, out _);
            var gust = CastLot(caster, carrier, tags, caster.Position, aim, new WindShiftState());
            gust.Radius = LotRadius(caster, carrier, tags, gust);
            _windShifts.Add(gust);
            EndSpell(caster, carrier, tags, aim, gust.Damage, gust.Id);
            BlowGust(gust);
        }

        internal bool CopyWindShift(PlayerSimulation owner, in SpawnRequest r)
        {
            var gust = ChildLot(owner, in r, ChildPlace(in r, 3f, 1f), r.Direction, new WindShiftState { Delay = WindShiftCopyDelay });
            gust.Radius = LotRadius(owner, r.Carrier, gust.Tags, gust) * 0.6f;
            _windShifts.Add(gust);
            return true;
        }

        void StepWindShifts(float dt)
        {
            for (int i = 0; i < _windShifts.Count; i++)
            {
                var g = _windShifts[i];
                if (LotOwnerGone(g)) { _windShifts.RemoveAt(i--); continue; }
                if (g.Delay > 0f) { g.Delay -= dt; if (g.Delay > Epsilon) continue; g.Delay = 0f; BlowGust(g); continue; }
                g.Age += dt;
                if (g.Age < WindShiftShown) continue;
                if (!g.Again && GrowStep(GetPlayer(g.OwnerId), g.Carrier, g.Tags, 1f) > 0f) // Avalanche: the gust swells and blows once more
                {
                    g.Again = true; g.Blown = false; g.Age = 0f; g.Radius *= WindShiftSwell;
                    BlowGust(g);
                    continue;
                }
                _windShifts.RemoveAt(i--);
            }
        }

        bool InGust(WindShiftState g, Vector3 at, float radius) => PlayerSimulation.Planar(at - g.Position).magnitude <= g.Radius + radius;

        void BlowGust(WindShiftState g)
        {
            if (g.Blown) return;
            g.Blown = true;
            var owner = GetPlayer(g.OwnerId);
            Vector3 dir = g.Direction;
            PlayerSimulation standing = null;
            var moments = new List<(int target, Vector3 at)>(WindShiftMoments);
            void Changed(int target, Vector3 at) { g.Changed++; if (moments.Count < WindShiftMoments) moments.Add((target, at)); }

            for (int i = 0; i < _projectiles.Count; i++)
            {
                var p = _projectiles[i];
                if (!p.Alive || p.RainTime > 0f || !InGust(g, p.Position, p.Radius)) continue;
                TurnShot(p, owner, dir);
                if (LeashHeld(owner, g)) { p.Leash = true; p.LeashAim = owner.Aim; } // Laisse: what it turned goes on following the aim
                float seek = LotSeek(owner, g); // Tête chercheuse: what it sends finds its way
                if (seek > 0f) { p.SeekTurnRate = Mathf.Max(p.SeekTurnRate, seek); p.SeekCone = Mathf.Max(p.SeekCone, 90f); }
                Changed(-1, p.Position);
            }
            for (int i = 0; i < _discs.Count; i++) // thrown, it stays its owner's
            {
                var d = _discs[i];
                if (d.Phase != DiscPhase.Out && d.Phase != DiscPhase.Returning || !InGust(g, d.Position, 0f)) continue;
                float range = GetPlayer(d.OwnerId)?.Kit.Weapon?.range ?? 6f;
                d.Phase = DiscPhase.Out;
                d.Direction = dir;
                d.Travelled = Mathf.Min(d.Travelled, Mathf.Max(0f, range - MirrorDiscFlight));
                d.HitIds.Clear();
                Changed(-1, d.Position);
            }
            for (int i = 0; i < _sliders.Count; i++)
            {
                var s = _sliders[i];
                if (!s.Moving || !InGust(g, s.Position, s.Radius)) continue;
                LaunchSlider(s, owner, dir, s.Speed);
                Changed(-1, s.Position);
            }
            for (int i = 0; i < _chunks.Count; i++)
            {
                var c = _chunks[i];
                if (c.Phase != ChunkPhase.Flying || !InGust(g, c.Position, c.Half)) continue;
                TurnChunk(c, dir);
                Changed(-1, c.Position);
            }
            for (int i = 0; i < _players.Count; i++)
            {
                var p = _players[i];
                if (p.State != PlayerLifeState.Alive || p.Lifted || !InGust(g, p.Position, 0f)) continue;
                if (p == owner) { if (p.IsThrown) { p.Redirect(dir); g.Changed++; } continue; } // caught in a knockback: he saves himself
                if (p.IsParrying && !p.IsInvulnerable) { p.ParrySucceeded(owner, g.Tags, g.Id); continue; }
                bool thrown = p.IsThrown;
                if (thrown)
                {
                    var into = LotSeek(owner, g) > 0f ? NearestOther(owner.Id, p.Id, p.Position) : null; // and people are thrown at one another
                    p.Redirect(into != null && PlayerSimulation.Planar(into.Position - p.Position).magnitude < g.Radius ? into.Position - p.Position : dir);
                    p.CreditTo(owner.Id);
                }
                bool touched = LotBlow(g, p, g.Damage, 0f, dir); // no damage of its own: the breeze, and what the cards add
                if (thrown) Changed(p.Id, p.Position);
                else if (touched && (standing == null || PlayerSimulation.Planar(p.Position - g.Position).sqrMagnitude < PlayerSimulation.Planar(standing.Position - g.Position).sqrMagnitude)) standing = p;
            }
            if (moments.Count == 0) moments.Add(standing != null ? (standing.Id, standing.Position) : (-1, g.Position + dir * 2f));
            for (int i = 0; i < moments.Count; i++) LotMoment(g, moments[i].target, moments[i].at, dir, g.Damage, g.Changed);
            for (float d = 2f; d <= g.Radius + 1f; d += 2f) SowAlong(owner, g.Carrier, g.Tags, ref g.SowCarry, ref g.SowCount, 2f, g.Position + dir * d, dir, g.Launch, g.Lineage, g.Scale, g.Damage);
        }

        /// <summary>A shot leaves another way with the same speed. Another's becomes the caster's, without the cards it had.</summary>
        static void TurnShot(ProjectileState p, PlayerSimulation owner, Vector3 dir)
        {
            if (p.OwnerId != owner.Id)
            {
                p.OwnerId = owner.Id;
                p.Carrier = Carrier.None;
                p.LaunchId = 0;
                p.Lineage = 0UL;
                p.TurnsLeft = 0;
                p.Leash = false;
                p.ShadowShot = false;
                p.Trail = default;
            }
            p.Direction = dir;
            p.Orbiting = false;
            p.Returning = false;
            p.IgnoreTargetId = -1;
            p.HitIds?.Clear();
            p.Corners?.Add(p.Position);
            p.RemainingDistance = Mathf.Max(p.RemainingDistance, p.InitialRange);
        }
    }
}
