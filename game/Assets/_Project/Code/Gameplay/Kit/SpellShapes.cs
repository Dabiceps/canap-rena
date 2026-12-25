using System;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>A short cone in front of the caster (Souffle, Onde): hits everyone in it at once.</summary>
    [Serializable]
    public sealed class ConeShape : SpellShape
    {
        internal override void Cast(GameplayWorld world, PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim)
            => world.CastArea(caster, carrier, tags, aim, circle: false);
    }

    /// <summary>An explosion around the caster (Cercle froid).</summary>
    [Serializable]
    public sealed class SelfBurstShape : SpellShape
    {
        internal override void Cast(GameplayWorld world, PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim)
            => world.CastArea(caster, carrier, tags, aim, circle: true);
    }

    /// <summary>A ground zone thrown ahead (Tapis de braises) or laid where the aim lands (Poteau électrique).</summary>
    [Serializable]
    public sealed class ZoneShape : SpellShape
    {
        internal override void Cast(GameplayWorld world, PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim)
            => world.CastZone(caster, carrier, tags, aim);
    }

    /// <summary>A wall that stops shots (Mur de givre).</summary>
    [Serializable]
    public sealed class WallShape : SpellShape
    {
        internal override void Cast(GameplayWorld world, PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim)
            => world.CastWall(caster, carrier, tags, aim);
    }

    /// <summary>A spike that breaks on the first body: shards leave behind it (Pic fendu).</summary>
    [Serializable]
    public sealed class SplitSpikeShape : SpellShape
    {
        public int shards = 3;
        [Header("Frost band left on the ground by the spike and its shards")]
        [Tooltip("Seconds each piece of the band lasts (0 = no band).")]
        public float bandSeconds = 2.5f;
        [Tooltip("Share of the walking speed lost on it (0.3 = -30 %). Never the caster, never added up between bands.")]
        [Range(0f, 1f)] public float bandSlow = 0.3f;
        [Tooltip("Width in metres. A body is slowed as soon as it touches it.")]
        public float bandWidth = 0.8f;

        internal FrostBandSpec Band => new FrostBandSpec { Seconds = bandSeconds, Slow = bandSlow, Width = bandWidth };

        internal override void Cast(GameplayWorld world, PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim)
            => world.LaunchSpell(caster, carrier, tags, aim, shards, frost: Band);
        internal override bool FliesAsShot => true;
    }

    /// <summary>A low wall of water that rolls ahead and carries everyone (Vague).</summary>
    [Serializable]
    public sealed class WaveShape : SpellShape
    {
        internal override void Cast(GameplayWorld world, PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim)
            => world.CastWave(caster, carrier, tags, aim);
        // Semis: a small wave every 2 m along its way.
        internal override bool AcceptsBuildCard(string id) => id == "AUG_PROJ_SOW" || id == "AUG_PROJ_RAIN" || id == "AUG_PROJ_AVALANCHE" || id == "AUG_PROJ_LEASH"; // Avalanche (wave): wider as it rolls
        internal override bool MakesChildren => true;
        internal override bool SpawnChild(GameplayWorld world, PlayerSimulation owner, in SpawnRequest request, AugTag tags, Vector3 direction) { world.CopyWave(owner, in request, tags, direction); return true; }
    }

    /// <summary>A slow whirl that draws bodies and shots a little; its core spits out to the side (Tornade).</summary>
    [Serializable]
    public sealed class TornadoShape : SpellShape
    {
        public float pullSpeed = 1.5f;
        public float pullRadius = 3f;
        internal override void Cast(GameplayWorld world, PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim)
            => world.CastTornado(caster, carrier, tags, aim, pullSpeed, pullRadius);
        // Semis: a small whirl every 2 m along its way.
        internal override bool AcceptsBuildCard(string id) => id == "AUG_PROJ_SOW" || id == "AUG_PROJ_RAIN" || id == "AUG_PROJ_SATELLITES" || id == "AUG_PROJ_AVALANCHE" || id == "AUG_PROJ_LEASH" || id == "AUG_PROJ_FUSION"; // Satellites: the whirl turns around the caster until the next cast
        internal override bool MakesChildren => true;
        internal override bool SpawnChild(GameplayWorld world, PlayerSimulation owner, in SpawnRequest request, AugTag tags, Vector3 direction) { world.CopyTornado(owner, in request, tags, direction, this); return true; }
    }

    /// <summary>A bolt on the ground; each press while it runs turns it sharply where the caster aims (Zigzag).</summary>
    [Serializable]
    public sealed class ZigzagShape : SpellShape
    {
        public int turns = 3;
        public float damageShare = 0.4f;
        internal override void Cast(GameplayWorld world, PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim)
            => world.LaunchSpell(caster, carrier, tags, aim, 0, turns, damageShare);
        internal override bool FliesAsShot => true;
        internal override bool CanRecast(GameplayWorld world, PlayerSimulation caster, Carrier carrier) => world.CanTurnZigzag(caster, carrier);
        internal override void Recast(GameplayWorld world, PlayerSimulation caster, Carrier carrier, Vector3 aim) => world.TurnZigzag(caster, carrier, aim);
    }

    /// <summary>A wall that rises ahead, a cover; pressed again it falls forward (Muraille).</summary>
    [Serializable]
    public sealed class FallingWallShape : SpellShape
    {
        public float distance = 2f;
        public float fallSeconds = 0.4f;
        internal override void Cast(GameplayWorld world, PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim)
            => world.RaiseWall(caster, carrier, tags, aim, distance, fallSeconds);
        internal override bool CanRecast(GameplayWorld world, PlayerSimulation caster, Carrier carrier) => world.StandingWall(caster.Id, carrier) != null;
        internal override void Recast(GameplayWorld world, PlayerSimulation caster, Carrier carrier, Vector3 aim) => world.DropWall(caster, carrier);
        // Pluie: three small walls come down at the aimed point.
        internal override bool AcceptsBuildCard(string id) => id == "AUG_PROJ_RAIN";
        internal override bool MakesChildren => true;
        internal override bool SpawnChild(GameplayWorld world, PlayerSimulation owner, in SpawnRequest request, AugTag tags, Vector3 direction) { world.CopyWall(owner, in request, tags, direction, this); return true; }
    }

    /// <summary>A shadow facing the caster that mirrors its steps and its weapon blows (Vis-à-vis). The damage of the asset is a percentage of the blow.</summary>
    [Serializable]
    public sealed class OppositeShadowShape : SpellShape
    {
        internal override void Cast(GameplayWorld world, PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim)
            => world.CastOppositeShadow(caster, carrier, tags, aim);
        internal override bool MakesChildren => true;
        internal override bool SpawnChild(GameplayWorld world, PlayerSimulation owner, in SpawnRequest request, AugTag tags, Vector3 direction) { world.CopyShadow(owner, in request, tags, direction, owner.Kit.Spell(Carriers.SpellSlot(request.Carrier))); return true; }
    }

    /// <summary>An instant line (Éclair).</summary>
    [Serializable]
    public sealed class LineShape : SpellShape
    {
        [UnityEngine.Tooltip("Seconds the thin thread shows where the line will strike.")]
        public float warning;

        internal override void Cast(GameplayWorld world, PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim)
            => world.CastLine(caster, carrier, tags, aim, warning);
        // Semis: a small line sideways every 2 m along the strike.
        internal override bool AcceptsBuildCard(string id) => id == "AUG_PROJ_SOW" || id == "AUG_PROJ_RAIN";
        internal override bool MakesChildren => true;
        internal override bool SpawnChild(GameplayWorld world, PlayerSimulation owner, in SpawnRequest request, AugTag tags, Vector3 direction) { world.CopyLine(owner, in request, tags, direction, warning); return true; }
    }

    /// <summary>A well that pulls bodies and shots in (Puits).</summary>
    [Serializable]
    public sealed class WellShape : SpellShape
    {
        internal override void Cast(GameplayWorld world, PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim)
            => world.CastWell(caster, carrier, tags, aim);
    }

    /// <summary>A fixed double that casts the base spell at the nearest enemy (Doublure).</summary>
    [Serializable]
    public sealed class DoubleShape : SpellShape
    {
        internal override void Cast(GameplayWorld world, PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim)
            => world.CastDouble(caster, carrier, tags, aim);
    }
}
