using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using UnityEngine;

namespace CanapRena.MapArt
{
    /// <summary>
    /// The spells: which gesture (HeroSpell) and which of its phases, read from the simulation: the cast, held while the spell lasts, each press that
    /// acts on it (the turns of Zigzag, the fall of the Muraille), its end. Never before the spell, never a delay.
    /// </summary>
    public sealed partial class HeroMotion
    {
        enum Phase { None, Cast, Hold, Act, End }

        /// <summary>From a pose to the first of the next phase (s); a press of the button seen this long ago still counts (s); the open hand in the clip "Sort" (0-1).</summary>
        const float SpellIn = 0.03f, PressSeen = 0.15f, OpenHand = 0.25f, BendOnTheRun = 24f; // degrees

        HeroSpell _spell;
        HeroSpell.Key[] _keys;
        HeroSpell.Pose _shownSpell, _fromSpell;
        Phase _phaseOf;
        int _spells = -1, _slot, _corners;
        float _spellTime, _spellBlend, _heldFor;
        readonly float[] _cooldowns = new float[Carriers.SpellSlots], _pressed = new float[Carriers.SpellSlots];
        readonly bool[] _acts = new bool[Carriers.SpellSlots];
        Vector3 _boltWay;

        /// <summary>The spell whose gesture is shown and its phase ("SPELL_ZIGZAG/Act"), null when there is none, for the tests.</summary>
        public string SpellShown => _spell != null ? _spell.Id + "/" + _phaseOf : null;
        /// <summary>How many phases have begun: a turn of Zigzag may come before the flick of the last one is over.</summary>
        public int SpellPhases { get; private set; }
        /// <summary>He flies, slides or is planted: the legs do not run.</summary>
        bool SpellHoldsLegs => _spell != null && _spell.Still && _phaseOf != Phase.End;

        void DropSpell()
        {
            _spell = null; _phaseOf = Phase.None; SpellWeight = 0f; _shownSpell = default;
        }

        void Begin(Phase phase, HeroSpell.Key[] keys)
        {
            _fromSpell = _shownSpell; SpellPhases++;
            _phaseOf = phase; _keys = keys; _spellTime = 0f; _spellBlend = 0f;
        }

        void Begin(HeroSpell spell, int slot, Phase phase, HeroSpell.Key[] keys)
        {
            if (spell.Still != SpellHoldsLegs) _pose?.Join(0.08f); // the legs stop or start again
            _spell = spell; _slot = slot; _heldFor = 0f;
            Begin(phase, keys);
        }

        void StepSpell(PlayerSimulation sim, float dt)
        {
            var world = _host != null ? _host.World : null;
            if (sim.State != PlayerLifeState.Alive || world == null) { DropSpell(); _spells = sim.SpellsCast; return; }
            if (_spells < 0) _spells = sim.SpellsCast;
            if (sim.SpellsCast != _spells)
            {
                _spells = sim.SpellsCast;
                int slot = CastSlot(sim);
                var spell = sim.Kit != null ? sim.Kit.Spell(slot) : null;
                var g = HeroSpell.Of(spell != null ? spell.id : null, OnTheGround(spell));
                Begin(g, slot, Phase.Cast, g.Cast);
                _corners = 1;
                if (spell != null && spell.shape is ZigzagShape) _boltWay = _agent.transform.forward;
            }
            for (int i = 0; i < _cooldowns.Length; i++) _cooldowns[i] = sim.SpellCooldown(i);
            WatchPresses(sim, world, dt);
            if (_spell == null) return;

            _spellTime += dt; _heldFor += dt; _spellBlend += dt;
            bool lasts = _spell.Hold != null, on = lasts && StillOut(sim, world);
            if (_phaseOf == Phase.Hold && !on || _phaseOf == Phase.Cast && lasts && !on && _spellTime > 0.06f)
            {
                if (_spell.Still) _pose?.Join(0.1f);
                if (_spell.End != null) Begin(Phase.End, _spell.End); else { DropSpell(); return; }
            }
            else if (_phaseOf != Phase.Hold && _spellTime >= HeroSpell.Length(_keys))
            {
                if (on && _phaseOf != Phase.End) { Begin(Phase.Hold, _spell.Hold); _spellBlend = SpellIn; }
                else if (lasts && _phaseOf == Phase.Act && _spell.End != null && _shownSpell.Free > 0.01f) Begin(Phase.End, _spell.End);
                else { DropSpell(); return; }
            }
            var pose = HeroSpell.At(_keys, _spellTime, _phaseOf == Phase.Hold);
            _shownSpell = _spellBlend < SpellIn ? HeroSpell.Pose.Mix(_fromSpell, pose, Mathf.SmoothStep(0f, 1f, _spellBlend / SpellIn)) : pose;
            // a blow struck while the spell lasts takes the hand back; a short gesture ends over it
            SpellWeight = _shownSpell.Free * (_phaseOf == Phase.Hold && !_spell.Still ? 1f - StrikeWeight : 1f);
        }

        /// <summary>The slot whose cooldown has just started; the first one when nothing says it.</summary>
        int CastSlot(PlayerSimulation sim)
        {
            for (int i = 0; i < _cooldowns.Length; i++) if (sim.SpellCooldown(i) > _cooldowns[i]) return i;
            return 0;
        }

        /// <summary>A spell without a gesture of its own, laid on the ground (a zone, a wall, a burst).</summary>
        static bool OnTheGround(SpellDefinition spell) => spell != null && (spell.form & (SpellForm.Zone | SpellForm.Wall | SpellForm.Well | SpellForm.Burst)) != 0;

        /// <summary>The spell held or led is still out.</summary>
        bool StillOut(PlayerSimulation sim, GameplayWorld world)
        {
            switch (_spell.Id)
            {
                case "SPELL_JET": return world.JetOf(sim.Id) != null;
                case "SPELL_SURF": return world.SurfOf(sim.Id) != null || _heldFor < 0.1f;
                case "SPELL_ROLL": return world.RollOf(sim.Id) != null || _heldFor < 0.1f;
                case "SPELL_ICE_BLOCK": return sim.IceBlock;
                case "SPELL_MOVE_OUT": // from the crack on: he pulls before he carries
                    for (int i = 0; i < world.Chunks.Count; i++) if (world.Chunks[i].OwnerId == sim.Id && world.Chunks[i].Generation == 0 && world.Chunks[i].Phase != ChunkPhase.Flying) return true;
                    return false;
                case "SPELL_POWDER_TRAIL":
                    for (int i = 0; i < world.PowderTrails.Count; i++) if (world.PowderTrails[i].OwnerId == sim.Id && world.PowderTrails[i].Laying) return true;
                    return false;
                default:
                    if (_spell.Held > 0f) return _heldFor < _spell.Held && ((sim.SpellsHeld & 1 << _slot) != 0 || _heldFor < 0.1f);
                    return _acts[_slot];
            }
        }

        /// <summary>The presses that act on a spell already out, whatever he has cast since.</summary>
        void WatchPresses(PlayerSimulation sim, GameplayWorld world, float dt)
        {
            for (int i = 0; i < _acts.Length; i++)
            {
                _pressed[i] = (sim.SpellsHeld & 1 << i) != 0 ? 0f : _pressed[i] + dt;
                bool could = _acts[i], can = _acts[i] = world.CanRecast(sim, i);
                var spell = sim.Kit != null ? sim.Kit.Spell(i) : null;
                if (spell == null) continue;
                if (spell.shape is ZigzagShape) { if (could || can) WatchBolt(sim, world, i, spell); continue; }
                if (!could || can) continue;
                var g = HeroSpell.Of(spell.id, false);
                if (g.Act != null && (g.ActsAlone || (spell.shape is FallingWallShape ? Falls(sim, world) : _pressed[i] < PressSeen))) Begin(g, i, Phase.Act, g.Act);
            }
        }

        static bool Falls(PlayerSimulation sim, GameplayWorld world)
        {
            for (int i = 0; i < world.Walls.Count; i++) if (world.Walls[i].OwnerId == sim.Id && world.Walls[i].Falling && world.Walls[i].Generation == 0) return true;
            return false;
        }

        /// <summary>The bolt has one more corner: the hand flicks to the side it turned to.</summary>
        void WatchBolt(PlayerSimulation sim, GameplayWorld world, int slot, SpellDefinition spell)
        {
            ProjectileState bolt = null;
            for (int i = 0; i < world.Projectiles.Count; i++)
            {
                var p = world.Projectiles[i];
                if (p.Alive && p.OwnerId == sim.Id && p.Generation == 0 && p.Corners != null && (bolt == null || p.Corners.Count > bolt.Corners.Count)) bolt = p;
            }
            if (bolt == null) return;
            if (bolt.Corners.Count > _corners)
            {
                var g = HeroSpell.Of(spell.id, false);
                Begin(g, slot, Phase.Act, Vector3.Cross(_boltWay, bolt.Direction).y >= 0f ? g.Act : g.ActLeft);
            }
            _corners = bolt.Corners.Count; _boltWay = bolt.Direction;
        }

        /// <summary>The back, the hips and the feet of the gesture, over what the body does. A blow struck at the same time keeps the body.</summary>
        void SpellBody(Quaternion facing, float up)
        {
            if (_spell == null) return;
            var p = _shownSpell;
            float body = up * (1f - 0.75f * StrikeWeight), run = Running * body, stands = (1f - Mathf.Max(Running, _feetOwn)) * body;
            if (body <= 0f) return;
            var look = _pose.Head.rotation;
            // on the run the hips keep their way: the turn is in the back
            _pose.TurnTorso(Quaternion.AngleAxis(p.Turn * body, Vector3.up), Mathf.Lerp(0.55f, 0.2f, run), 0f);
            var tilt = facing * new Vector3(p.Bend, 0f, -p.Side);
            // the run leans already, and its knees come high: he bends less over them
            float angle = tilt.magnitude * body;
            angle = Mathf.Lerp(angle, Mathf.Min(angle * 0.7f, BendOnTheRun), run);
            if (angle > 0.05f) _pose.Lean(Quaternion.AngleAxis(angle, tilt));
            _pose.Head.rotation = Quaternion.Slerp(_pose.Head.rotation, look, 0.65f * body); // the eyes stay on the aim
            var hips = p.Hips;
            _pose.MoveHips(facing * new Vector3(hips.x * (stands + 0.4f * run), Mathf.Max(hips.y, -0.2f * run - 1f + run) * (stands + 0.35f * run), hips.z * (stands + 0.3f * run)));
            if (stands <= 0f) return;
            _pose.ShiftFoot(0, facing * p.Left * stands);
            _pose.ShiftFoot(1, facing * p.Right * stands);
        }

        /// <summary>Last: the hands, from the shoulders where the body has put them.</summary>
        void SpellHands(Quaternion facing, float up)
        {
            if (_spell == null || _handL == null || _handR == null) return;
            var p = _shownSpell;
            float free = SpellWeight * up, both = p.Both * up * (1f - StrikeWeight);
            if (both > 0f)
            {
                var held = _handR.rotation;
                Reach(_armR, _foreR, _handR, facing, p.Other, both, 1f);
                _handR.rotation = Quaternion.Slerp(_handR.rotation, held, 0.5f * both); // the weapon follows the arm, but does not swing about
            }
            if (free <= 0f) return;
            Reach(_armL, _foreL, _handL, facing, p.Hand, free, -1f);
            float bent = Mathf.Clamp01(p.Fingers.magnitude);
            if (bent > 0.05f)
            {
                var turn = Quaternion.FromToRotation(_handL.up, facing * p.Fingers);
                _handL.rotation = Quaternion.RotateTowards(Quaternion.identity, Quaternion.Slerp(Quaternion.identity, turn, bent * free), 75f) * _handL.rotation;
            }
        }

        static void Reach(Transform arm, Transform fore, Transform hand, Quaternion facing, Vector3 to, float weight, float outside)
        {
            float length = (fore.position - arm.position).magnitude + (hand.position - fore.position).magnitude;
            // the way round the shoulder, not through the body
            var at = arm.position + Vector3.Slerp(hand.position - arm.position, facing * to * length, weight);
            HeroPose.Bend(arm, fore, hand, at, facing * new Vector3(outside * 0.12f, -0.10f, -0.04f) * weight);
        }
    }
}
