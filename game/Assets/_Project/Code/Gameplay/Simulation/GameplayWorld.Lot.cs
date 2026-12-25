using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>What the spells of SORTS_V3 share: their step, their reset and their strong moment, when the cards act.</summary>
    public sealed partial class GameplayWorld
    {
        const float MomentBlockBehind = 1.4f; // a block raised by a card at a strong moment stands behind the body it touched
        const float MagnetMomentShots = 8f, MagnetMomentBodies = 3.5f, MagnetMomentPull = 1f;

        /// <summary>Impacts being resolved: what is spawned then is born from an impact, not from a cast.</summary>
        int _impacting;
        /// <summary>True while the cards of a strong moment run.</summary>
        bool _inMoment;

        /// <summary>True when the button of this slot acts on the spell already out instead of casting it.</summary>
        public bool CanRecast(PlayerSimulation player, int slot)
            => player != null && player.State == PlayerLifeState.Alive && player.Kit.Spell(slot)?.shape != null
                && player.Kit.Spell(slot).shape.CanRecast(this, player, Carriers.Spell(slot));

        internal void RecastSlot(PlayerSimulation player, int slot)
        {
            var carrier = Carriers.Spell(slot);
            player.Kit.Spell(slot)?.shape?.Recast(this, player, carrier, AssistedAim(player, player.Aim, carrier));
        }

        void StepLot(float dt)
        {
            StepLines(dt);
            StepWaves(dt);
            StepTornadoes(dt);
            StepWalls(dt);
            StepShadows(dt);
            StepIceBlocks(dt);
            StepSmallBlocks(dt);
            StepMirrors(dt);
            StepRecalls(dt);
            StepFrost(dt);
            StepJets(dt);
            StepSmallJets(dt);
            StepPowder(dt);
            StepLot3(dt);
            StepPassives(dt);
            Settle();
        }

        void ClearLot()
        {
            _lines.Clear();
            _waves.Clear();
            _tornadoes.Clear();
            _pendingWhirls.Clear();
            _pendingCasts.Clear();
            ClearStanding();
            _walls.Clear();
            _shadows.Clear();
            ClearIceBlocks();
            ClearMirrors();
            ClearRecalls();
            ClearFrost();
            _jets.Clear();
            _smallJets.Clear();
            _powder.Clear();
            ClearLot3();
            ClearPassives();
        }

        /// <summary>
        /// The strong moment of a spell (a contact, a turn, a fall): every card of its carrier acts here, whatever the shape (SORTS_V3 §3).
        /// <paramref name="targetId"/> = the player touched, -1 = the place only.
        /// </summary>
        void StrongMoment(PlayerSimulation caster, Carrier carrier, AugTag tags, int subjectId, int targetId, Vector3 position, Vector3 direction, float damage, float shown = 1f, Vector3? drawnAt = null, int generation = 0, AugTag drawnAs = AugTag.None, int launch = 0, ulong lineage = 0UL, float scale = 1f)
        {
            if (caster == null || caster.IsRemoved) return;
            // BUILDS.md: the first strong moment of a spell that did not name its cast is named by its object (a root only: its children carry their own).
            if (launch == 0 && generation == 0 && subjectId > 0 && Carriers.IsSpell(carrier)) { launch = subjectId; scale = 1f; }
            Emit(new GameplayEvent(GameplayEventKind.SpellMoment, caster.Id, targetId, subjectId, tags | drawnAs, drawnAt ?? position, direction, shown));
            _inMoment = true;
            DispatchCarrierImpact(caster, carrier, tags, subjectId, targetId, position, direction, damage, generation, launch, lineage, scale);
            _inMoment = false;
            if (Carriers.IsSpell(carrier) && CardOn(caster.Kit.Loadout(carrier), SpellMagnetId)) MagnetMoment(caster, targetId, position);
        }

        /// <summary>Aimant à sorts on a spell that is not a shot: the caster's shots in flight turn toward the place, the bodies around slide 1 m toward it.</summary>
        void MagnetMoment(PlayerSimulation caster, int touchedId, Vector3 position)
        {
            for (int i = 0; i < _projectiles.Count; i++)
            {
                var p = _projectiles[i];
                if (!p.Alive || p.OwnerId != caster.Id) continue;
                Vector3 to = PlayerSimulation.Planar(position - p.Position);
                if (to.sqrMagnitude > Epsilon && to.magnitude <= MagnetMomentShots) p.Direction = to.normalized;
            }
            for (int i = 0; i < _players.Count; i++)
            {
                var p = _players[i];
                if (p == caster || p.Id == touchedId || p.State != PlayerLifeState.Alive || p.IsInvulnerable) continue;
                Vector3 to = PlayerSimulation.Planar(position - p.Position);
                float distance = to.magnitude;
                if (distance < 0.8f || distance > MagnetMomentBodies) continue;
                p.Propel(to, Mathf.Min(MagnetMomentPull, distance - 0.6f));
            }
        }
    }
}
