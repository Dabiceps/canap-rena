using System.Collections.Generic;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>
    /// The passive of each family (SORTS_V3 §1), the same whether a spell or the weapon touches, and the gauge that paces the weapon (§4).
    /// An arc, a shadow copy and a spread state go through DealDirectDamage: they fill no gauge and wake no card.
    /// </summary>
    public sealed partial class GameplayWorld
    {
        public const AugTag Families = AugTag.FIRE | AugTag.FROST | AugTag.SHOCK | AugTag.WATER | AugTag.STONE | AugTag.WIND | AugTag.SHADOW;
        static readonly AugTag[] FamilyOrder = { AugTag.FIRE, AugTag.WATER, AugTag.FROST, AugTag.SHOCK, AugTag.STONE, AugTag.WIND, AugTag.SHADOW };

        const float ReactionPauseSeconds = 0.5f;
        const float GaugeFull = 12f, GaugeForget = 3f, GaugePause = 1f, StrongBlow = 24f, OwnReactionPause = 4f;
        const float WetSeconds = 3f, WetPush = 0.4f, WetPushStrong = 0.6f;
        const float WeightSeconds = 1.5f, WeightSecondsStrong = 2.5f, WeightRespite = 2f;
        const float DriftSeconds = 1.5f, DriftSpeed = 1.2f, DriftSpeedStrong = 2f;
        const float ShadowSeconds = 3f, ShadowCopyDelay = 0.5f, ShadowCopyShare = 0.4f, ShadowCopyShareStrong = 0.6f, ShadowCopyRadius = 0.5f;
        const float ArcReach = 3f, ArcDamage = 4f, ArcBackDelay = 0.3f;

        /// <summary>What one attacker's carrier has built on one target.</summary>
        sealed class GaugeState
        {
            public int AttackerId, TargetId, LastAttack = int.MinValue, Turn;
            public Carrier Carrier;
            public float Fill, SinceTouch, Pause, ReactionPause;
            public AugTag Laid;
        }

        struct ArcBack { public int OwnerId, TargetId; public float Left; }
        struct ShadowCopyState { public int OwnerId, TargetId; public float Left, Damage, Knockback; public Vector3 Position; }

        readonly List<GaugeState> _gauges = new List<GaugeState>(16);
        readonly List<ArcBack> _arcBacks = new List<ArcBack>(4);
        readonly List<ShadowCopyState> _shadowCopies = new List<ShadowCopyState>(4);
        readonly List<AugTag> _cardFamilies = new List<AugTag>(4);

        /// <summary>Fill of the weapon gauge of this pair, 0 to 12 and more (tests, HUD).</summary>
        public float WeaponGauge(int attackerId, int targetId)
        {
            for (int i = 0; i < _gauges.Count; i++)
                if (_gauges[i].AttackerId == attackerId && _gauges[i].TargetId == targetId && _gauges[i].Carrier == Carrier.Strike) return _gauges[i].Fill;
            return 0f;
        }

        void ApplyPassives(PlayerSimulation attacker, PlayerSimulation target, in HitInfo hit)
        {
            if (target.State != PlayerLifeState.Alive || hit.Tags.HasAny(AugTag.REACTION)) return;
            _cardFamilies.Clear();
            AddCardFamilies(attacker.Loadout);
            if (hit.Carrier != Carrier.None) AddCardFamilies(attacker.Kit.Loadout(hit.Carrier));
            if (hit.Carrier == Carrier.Strike)
            {
                if (hit.Gauge > 0f && _cardFamilies.Count > 0) FillGauge(attacker, target, in hit);
                return;
            }
            int count = _cardFamilies.Count; // a card of the spell's own family: the strong version
            AugTag own = Carriers.IsSpell(hit.Carrier) ? hit.Tags & Families : AugTag.None;
            for (int i = 0; i < FamilyOrder.Length; i++)
                if ((own & FamilyOrder[i]) != 0) LayPassive(attacker, target, FamilyOrder[i], _cardFamilies.Contains(FamilyOrder[i]), hit.Direction, count > 0 ? Gauge(attacker, target, hit.Carrier) : null);
            for (int i = 0; i < count; i++)
                if ((own & _cardFamilies[i]) == 0) LayPassive(attacker, target, _cardFamilies[i], false, hit.Direction, own != AugTag.None || count > 1 ? Gauge(attacker, target, hit.Carrier) : null);
        }

        void AddCardFamilies(AugmentationLoadout loadout)
        {
            if (loadout == null) return;
            var all = loadout.Instances;
            for (int i = 0; i < all.Count; i++)
            {
                var family = all[i].Definition.passive;
                if (family != AugTag.None && !_cardFamilies.Contains(family)) _cardFamilies.Add(family);
            }
        }

        /// <summary>Damage of the strike with its cards over its damage without.</summary>
        static float StrikeBoost(PlayerSimulation owner)
        {
            var sheet = owner.Kit.Stats(Carrier.Strike);
            return Mathf.Max(0.01f, sheet.Get(StatIds.StrikeDamage, AugTag.MELEE) / Mathf.Max(0.01f, sheet.GetBase(StatIds.StrikeDamage)));
        }

        // ---- The gauge ----

        GaugeState Gauge(PlayerSimulation attacker, PlayerSimulation target, Carrier carrier)
        {
            for (int i = 0; i < _gauges.Count; i++)
                if (_gauges[i].AttackerId == attacker.Id && _gauges[i].TargetId == target.Id && _gauges[i].Carrier == carrier) return _gauges[i];
            var g = new GaugeState { AttackerId = attacker.Id, TargetId = target.Id, Carrier = carrier };
            _gauges.Add(g);
            return g;
        }

        void FillGauge(PlayerSimulation attacker, PlayerSimulation target, in HitInfo hit)
        {
            var g = Gauge(attacker, target, Carrier.Strike);
            if (g.LastAttack == hit.AttackId) return; // one attack fills it once
            g.LastAttack = hit.AttackId;
            g.SinceTouch = 0f;
            g.Fill += hit.Gauge;
            if (g.Fill < GaugeFull - 0.001f || g.Pause > 0f) return;
            g.Fill = 0f;
            g.Pause = GaugePause;
            var family = _cardFamilies[g.Turn++ % _cardFamilies.Count]; // two elements take turns
            LayPassive(attacker, target, family, hit.Gauge >= StrongBlow - 0.001f, hit.Direction, _cardFamilies.Count > 1 ? g : null);
        }

        // ---- The passives ----

        /// <summary><paramref name="own"/> = set when the carrier holds two families: the reaction it makes by itself then comes at most every 4 s per target.</summary>
        void LayPassive(PlayerSimulation source, PlayerSimulation target, AugTag family, bool strong, Vector3 direction, GaugeState own)
        {
            if (target.State != PlayerLifeState.Alive) return;
            if (own != null) HoldOwnReaction(target, family, own);
            var t = target.Tuning;
            var r = new StatusRequest { SourceId = source.Id, TargetId = target.Id, Tags = family, MaxStacks = 1 };
            switch (family)
            {
                case AugTag.FIRE:
                    r.StatusId = "burn"; r.Duration = t.baseBurnSeconds; r.DamagePerSecond = t.baseBurnPerSecond;
                    break;
                case AugTag.FROST:
                    r.StatusId = "frost"; r.Duration = t.baseFrostSeconds; r.SlowPerStack = t.baseFrostSlow; r.MaxStacks = t.baseFrostStacks; r.LockDuration = t.baseFrostLock;
                    if (strong) ApplyStatus(in r); // two marks
                    break;
                case AugTag.SHOCK:
                    r.StatusId = "shock"; r.Duration = t.baseShockSeconds;
                    Leap(source, target, strong ? 2 : 1);
                    break;
                case AugTag.WATER:
                    r.StatusId = "wet"; r.Duration = WetSeconds;
                    target.Soak(strong ? WetPushStrong : WetPush);
                    break;
                case AugTag.STONE:
                    r.StatusId = "weighted"; r.Duration = strong ? WeightSecondsStrong : WeightSeconds;
                    if (!target.TryWeigh(r.Duration, WeightRespite)) return;
                    break;
                case AugTag.WIND:
                    r.StatusId = "drift"; r.Duration = DriftSeconds;
                    target.Drift(direction, strong ? DriftSpeedStrong : DriftSpeed);
                    break;
                case AugTag.SHADOW:
                    r.StatusId = "shadowed"; r.Duration = ShadowSeconds;
                    target.ShadowShare = strong ? ShadowCopyShareStrong : ShadowCopyShare;
                    break;
                default: return;
            }
            ApplyStatus(in r);
        }

        /// <summary>Too soon for another reaction made by one carrier alone: the new state replaces the old one.</summary>
        void HoldOwnReaction(PlayerSimulation target, AugTag family, GaugeState own)
        {
            if (Reactions != null && Reactions.reactions != null)
                for (int i = 0; i < Reactions.reactions.Count; i++)
                {
                    var line = Reactions.reactions[i];
                    if (line == null || !(line.tagA | line.tagB).HasAny(family)) continue;
                    AugTag other = line.tagA == family ? line.tagB : line.tagA;
                    if (!own.Laid.HasAny(other) || !target.Statuses.HasTag(other) || (line.requireLock && !target.Statuses.IsLocked)) continue;
                    if (own.ReactionPause > 0f) target.Statuses.RemoveByTag(other);
                    else if (line.lockSeconds <= 0f || target.Statuses.CanFreeze) own.ReactionPause = OwnReactionPause;
                }
            own.Laid |= family;
        }

        /// <summary>Saut: an arc to the nearest neighbours of the target; alone, it comes back on the target a moment later.</summary>
        void Leap(PlayerSimulation source, PlayerSimulation target, int arcs)
        {
            int first = -1;
            for (int n = 0; n < arcs; n++)
            {
                PlayerSimulation best = null;
                float bestSqr = ArcReach * ArcReach;
                for (int i = 0; i < _players.Count; i++)
                {
                    var p = _players[i];
                    if (p == source || p == target || p.Id == first || p.State != PlayerLifeState.Alive) continue;
                    float sqr = PlayerSimulation.Planar(p.Position - target.Position).sqrMagnitude;
                    if (sqr >= bestSqr) continue;
                    best = p;
                    bestSqr = sqr;
                }
                if (best == null) break;
                first = best.Id;
                Vector3 to = PlayerSimulation.Planar(best.Position - target.Position);
                Emit(new GameplayEvent(GameplayEventKind.LineStrike, source.Id, -1, 5, AugTag.SHOCK, target.Position, to.normalized, to.magnitude));
                DealDirectDamage(source.Id, best.Id, ArcDamage, AugTag.SHOCK);
            }
            if (first < 0) _arcBacks.Add(new ArcBack { OwnerId = source.Id, TargetId = target.Id, Left = ArcBackDelay });
        }

        /// <summary>Ombre collée: this blow will come again where it landed. The blow and its copy stay under the cap together.</summary>
        void QueueShadowCopy(PlayerSimulation attacker, PlayerSimulation target, in HitInfo hit)
        {
            target.Statuses.RemoveByTag(AugTag.SHADOW);
            float damage = Mathf.Min(hit.Damage * target.ShadowShare, attacker.Tuning.maxHitDamage - hit.Damage);
            if (damage <= 0f) return;
            _shadowCopies.Add(new ShadowCopyState
            {
                OwnerId = attacker.Id, TargetId = target.Id, Left = ShadowCopyDelay, Damage = damage, Knockback = hit.Knockback * target.ShadowShare, Position = target.Position,
            });
            Emit(new GameplayEvent(GameplayEventKind.ShadowCopy, attacker.Id, target.Id, hit.SubjectId, AugTag.SHADOW, target.Position, hit.Direction, ShadowCopyDelay));
        }

        void StepPassives(float dt)
        {
            for (int i = 0; i < _gauges.Count; i++)
            {
                var g = _gauges[i];
                g.Pause = Mathf.Max(0f, g.Pause - dt);
                g.ReactionPause = Mathf.Max(0f, g.ReactionPause - dt);
                g.SinceTouch += dt;
                if (g.SinceTouch >= GaugeForget) g.Fill = 0f;
            }
            for (int i = 0; i < _arcBacks.Count; i++)
            {
                var a = _arcBacks[i];
                a.Left -= dt;
                _arcBacks[i] = a;
                if (a.Left > Epsilon) continue;
                _arcBacks.RemoveAt(i--);
                DealDirectDamage(a.OwnerId, a.TargetId, ArcDamage, AugTag.SHOCK);
            }
            for (int i = 0; i < _shadowCopies.Count; i++)
            {
                var c = _shadowCopies[i];
                c.Left -= dt;
                _shadowCopies[i] = c;
                if (c.Left > Epsilon) continue;
                _shadowCopies.RemoveAt(i--);
                var target = GetPlayer(c.TargetId);
                if (target == null || PlayerSimulation.Planar(target.Position - c.Position).magnitude > ShadowCopyRadius + target.HitRadius) continue; // it moved
                DealDirectDamage(c.OwnerId, c.TargetId, c.Damage, AugTag.SHADOW, c.Knockback);
            }
        }

        void ClearPassives()
        {
            _gauges.Clear();
            _arcBacks.Clear();
            _shadowCopies.Clear();
        }
    }
}
