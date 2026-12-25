using System;
using System.Collections.Generic;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>A shadow stays there and does the caster's next spell again from its place (Sosie). The damage of the asset is a percentage of that spell.</summary>
    [Serializable]
    public sealed class SosieShape : SpellShape
    {
        internal override void Cast(GameplayWorld world, PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim) => world.CastSosie(caster, carrier, tags, aim);
        internal override bool Refuses(string cardId) => cardId is "AUG_RELAY" or "AUG_DEF_VAMP" or "AUG_KILL_FIREWORK"; // a share of its damage, a kill: this spell has no damage of its own
        internal override bool OrbitsItself => true;
        internal override bool MakesChildren => true;
        internal override bool SpawnChild(GameplayWorld world, PlayerSimulation owner, in SpawnRequest request, AugTag tags, Vector3 direction) => world.CopySosie(owner, in request);
    }

    /// <summary>Sosie: it never moves. It leaves once it has copied a spell.</summary>
    public sealed class SosieState : LoneShadow
    {
        /// <summary>It grows in what it is worth: its body follows.</summary>
        internal override float Size { get => Share; set { Radius *= value / Mathf.Max(0.01f, Share); Share = value; } }
        internal override void Absorb(float damage, float share) => Damage += damage * 0.5f;
    }

    public sealed partial class GameplayWorld
    {
        readonly List<SosieState> _sosies = new List<SosieState>(4);
        public IReadOnlyList<SosieState> Sosies => _sosies;
        /// <summary>A shadow is casting: nothing it makes is copied again.</summary>
        bool _sosieCopying;
        const int SosiesPerSpell = 3; // more of them (the copies of a card) wait for the next spell
        const float SosieAround = 1.6f, SosieCopyShare = 0.5f, SosieTouch = 1.5f, SosieCreep = 1.5f, SosieCreepReach = 7f;

        internal void CastSosie(PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim)
        {
            BeginSpell(carrier, out _);
            _sosies.RemoveAll(s => s.OwnerId == caster.Id);
            var shadow = CastLot(caster, carrier, tags, caster.Position, aim, new SosieState { Facing = Flat(aim, caster.Facing) });
            SetLone(caster, shadow);
            _sosies.Add(shadow);
            EndSpell(caster, carrier, tags, aim, shadow.Damage, shadow.Id);
        }

        internal bool CopySosie(PlayerSimulation owner, in SpawnRequest r)
        {
            Vector3 dir = Flat(r.Direction, owner.Facing);
            Vector3 at = StandingPlace(r.Position, _echoing ? r.Position - dir * SosieAround : ChildPlace(in r, SosieAround, SosieAround));
            var shadow = ChildLot(owner, in r, at, dir, new SosieState { Facing = dir });
            SetLone(owner, shadow);
            _sosies.Add(shadow);
            return true;
        }

        void SetLone(PlayerSimulation owner, LoneShadow s)
        {
            s.Radius = LotRadius(owner, s.Carrier, s.Tags, s);
            s.Remaining = owner.Kit.Spell(Carriers.SpellSlot(s.Carrier))?.duration ?? 5f;
            s.Share = owner.Kit.Stats(s.Carrier).Get(StatIds.SpellDamage, s.Tags) * 0.01f * _castFactor * Mathf.Pow(SosieCopyShare, s.Generation);
        }

        void StepSosies(float dt)
        {
            for (int i = 0; i < _sosies.Count; i++)
            {
                var s = _sosies[i];
                s.Age += dt;
                s.Remaining -= dt;
                if (LotOwnerGone(s) || s.Broken || s.Remaining <= Epsilon || !OverGround(s.Position)) { _sosies.RemoveAt(i--); continue; }
                var owner = GetPlayer(s.OwnerId);
                float turn = LotTurn(owner, s, dt) + (Orbits(owner, s) ? StandingOrbitSpeed * dt : 0f);
                if (turn != 0f && PlayerSimulation.Planar(s.Position - owner.Position).magnitude < SosieAround) s.Position = StandingPlace(s.Position, owner.Position + s.Direction * SosieAround); // born under his feet: it steps out first
                TurnAround(owner, s, turn, true);
                LotGrow(owner, s, dt * WaitGrowth, 2f);
                LotSow(owner, s, dt * WaitSowing);
                if (LotSeek(owner, s) <= 0f) continue;
                var prey = NearestAround(s.OwnerId, s.Position, SosieCreepReach); // Tête chercheuse: it comes closer by itself
                if (prey != null && PlayerSimulation.Planar(prey.Position - s.Position).magnitude > SosieTouch) s.Position = StandingPlace(s.Position, Vector3.MoveTowards(s.Position, new Vector3(prey.Position.x, s.Position.y, prey.Position.z), SosieCreep * dt));
            }
        }

        /// <summary>A shadow does what it can do alone: not the spells that are the caster's own body, never another shadow.</summary>
        static bool SosieCanDo(SpellDefinition spell)
        {
            if (spell == null || spell.shape == null) return true;
            return !(spell.shape is JetShape || spell.shape is PowderTrailShape || spell.shape is IceBlockShape || spell.shape is RecallShape || spell.shape is SurfShape || spell.shape is RollShape
                || spell.shape is MoveOutShape || spell.shape is OppositeShadowShape || spell.shape is DoubleShape || spell.shape is SosieShape || spell.shape is LateShadowShape);
        }

        /// <summary>Called right after a spell of the caster: his shadows cast it again, same aim, from where they stand.</summary>
        internal void SosiesCopy(PlayerSimulation caster, int slot)
        {
            if (_sosieCopying || _sosies.Count == 0 || caster.State != PlayerLifeState.Alive) return;
            var spell = caster.Kit.Spell(slot);
            if (!SosieCanDo(spell)) return;
            for (int done = 0; done < SosiesPerSpell; done++)
            {
                int at = _sosies.FindIndex(s => s.OwnerId == caster.Id && !s.Broken && s.Age > 0f);
                if (at < 0) return;
                var shadow = _sosies[at];
                _sosies.RemoveAt(at);
                CopyFrom(caster, slot, spell, shadow);
                Vector3 dir = Flat(caster.Aim, shadow.Facing);
                var near = LotTouch(shadow, shadow.Position, SosieTouch, dir); // it bursts beside somebody
                LotMoment(shadow, near != null ? near.Id : -1, shadow.Position, dir, shadow.Damage);
            }
        }

        void CopyFrom(PlayerSimulation caster, int slot, SpellDefinition spell, SosieState shadow)
        {
            Vector3 home = caster.Position;
            float factor = _castFactor;
            var plates = new List<MirrorState>(_mirrors); // a second plate would take the place of the first
            int walls = _walls.Count;
            var carrier = Carriers.Spell(slot);
            AugTag tags = spell != null ? AugTag.PROJ | spell.element : AugTag.PROJ;
            _sosieCopying = true;
            _castFactor = factor * shadow.Share;
            caster.StandAt(shadow.Position);
            if (spell == null || spell.shape == null) LaunchSpell(caster, carrier, tags, caster.Aim);
            else spell.shape.Cast(this, caster, carrier, tags, caster.Aim);
            caster.StandAt(home);
            _castFactor = factor;
            _sosieCopying = false;
            for (int i = 0; i < plates.Count; i++) if (!_mirrors.Contains(plates[i])) _mirrors.Add(plates[i]);
            for (int i = walls; i < _walls.Count; i++) _walls[i].Generation = Mathf.Max(1, _walls[i].Generation); // it falls with the caster's
        }
    }
}
