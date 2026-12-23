using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    public enum GameplayEventKind
    {
        Strike = 0,
        Cast = 1,
        Dash = 2,
        Hit = 3,
        Fall = 4,
        Death = 5,
        /// <summary>
        /// A projectile stopped on a wall, cover or hillside. PlayerId = owner, SubjectId = projectile id, Position = impact
        /// point, Direction = its flight direction, Amount = 1 if the surface bounces (rebound not simulated yet), else 0.
        /// </summary>
        ProjectileImpact = 6,
        /// <summary>A ground zone (trail segment) appeared. PlayerId = owner, SubjectId = zone id, Position = centre, Amount = radius, Tags = zone tags.</summary>
        ZoneStarted = 7,
        /// <summary>An explosion went off. PlayerId = owner, Position = centre, Amount = radius, Tags = explosion tags.</summary>
        Explosion = 8,
        /// <summary>A status was applied or refreshed. PlayerId = source, OtherId = target, Tags = status tags (FIRE, FROST), Amount = stacks.</summary>
        StatusApplied = 9,
        /// <summary>Damage dealt by a status, summed over a tick interval. PlayerId = source, OtherId = target, Tags = status tags, Amount = damage.</summary>
        StatusDamage = 10,
        /// <summary>The stacks of a status were full: the target is locked (frozen). PlayerId = source, OtherId = target, Amount = lock seconds.</summary>
        StatusLock = 11,
        /// <summary>A forced dash (hiccup) is announced. PlayerId = the player, Amount = seconds before it starts.</summary>
        DashTelegraph = 12,
        /// <summary>A player was healed (AUG_DEF_VAMP). PlayerId = the player, Amount = health actually gained, Tags = DEF.</summary>
        Heal = 13,
        /// <summary>
        /// A terrain cell changed (explosion, pillar, slab). PlayerId = owner (-1 if none), SubjectId = 0 destroyed, 1 placed,
        /// 2 expired, Position = centre of the cell, Tags = TERRAIN. Presentation redraws from ITerrain.Version.
        /// </summary>
        TerrainChanged = 14,
        /// <summary>
        /// An elemental reaction fired. PlayerId = credited player (who applied the second status), SubjectId and OtherId = the target,
        /// Position = the target, Amount = index of the line in the ReactionTable, Tags = the line's outputTags.
        /// </summary>
        ElementalReaction = 15,
        /// <summary>A teleport. PlayerId = the player, Position = departure, Direction = unit direction, Amount = length.</summary>
        Blink = 16,
        /// <summary>A strike sent a projectile back. PlayerId = new owner, OtherId = former owner, Position = the projectile.</summary>
        Reflect = 17,
        /// <summary>A lightning path (Pas de foudre). PlayerId = owner, Position = start, Direction = unit, Amount = length, SubjectId = half width in cm.</summary>
        LineStrike = 18,
        /// <summary>An arena event is coming. SubjectId = ArenaEventKind, Amount = seconds before it, Direction = wind.</summary>
        ArenaEventAnnounced = 19,
        /// <summary>The arena event begins. SubjectId = ArenaEventKind, Amount = its duration.</summary>
        ArenaEventStarted = 20,
        ArenaEventEnded = 21,
        /// <summary>A parry window opens. PlayerId = the player, Amount = window seconds.</summary>
        ParryStarted = 22,
        /// <summary>Something was parried. PlayerId = the parrier, OtherId = the attacker, SubjectId = projectile or strike id.</summary>
        Parried = 23,
        /// <summary>A dash stopped against a wall. PlayerId = the player, Position = where, Direction = the dash direction.</summary>
        DashBlocked = 24,
        /// <summary>A dash charge came back (from none). PlayerId = the player.</summary>
        DashReady = 25,
        /// <summary>A spell is ready again. PlayerId, SubjectId = slot 0-3, Amount = its cooldown in seconds (the click only rings from 3 s).</summary>
        SpellReady = 26,
        /// <summary>A press that cannot work (cooldown longer than the input buffer, hands free): at most 2 a second per player. SubjectId = 0 dash, 1-4 spells.</summary>
        PressRefused = 27,
        /// <summary>A Mèche was lit: the blow is held for Amount seconds. PlayerId = owner, OtherId = target, Position = where it will go off, Tags = the blow's tags.</summary>
        FuseLit = 28,
        /// <summary>The strong moment of a spell (SORTS_V3 §3: a break, a turn, a fall, a contact), when its cards act. PlayerId = caster, OtherId = the player touched (-1 = none), Position, Direction, Amount = its size or count, Tags = the spell's.</summary>
        SpellMoment = 29,
        /// <summary>A shadow strikes when its caster does (Vis-à-vis). PlayerId = caster, Position = the shadow, Direction, Amount = reach.</summary>
        ShadowStrike = 30,
        /// <summary>A shadow was broken by a blow. PlayerId = its caster, OtherId = who broke it, Position.</summary>
        ShadowBroken = 31,
        /// <summary>Ombre collée: the blow just received comes again at Position after Amount seconds. PlayerId = attacker, OtherId = target, Direction.</summary>
        ShadowCopy = 32,
    }

    public enum DeathCause
    {
        None = 0,
        Health = 1,
        Fall = 2,
    }

    /// <summary>
    /// Gameplay event for presentation (animation, VFX, SFX, camera). The simulation only emits;
    /// it never calls the presentation. PlayerId = the actor (attacker for Hit, victim for Death/Fall).
    /// </summary>
    public readonly struct GameplayEvent
    {
        public readonly GameplayEventKind Kind;
        public readonly int PlayerId;
        /// <summary>Hit: target. Death: killer (-1 if none).</summary>
        public readonly int OtherId;
        public readonly int SubjectId;
        public readonly AugTag Tags;
        public readonly Vector3 Position;
        public readonly Vector3 Direction;
        /// <summary>Hit: damage dealt. Others: 0.</summary>
        public readonly float Amount;
        public readonly DeathCause Cause;
        /// <summary>A Hit that is one tick of a zone, not a blow: no stop, no flash, no shake for it (FEEL §4).</summary>
        public readonly bool Continuous;

        public GameplayEvent(GameplayEventKind kind, int playerId, int otherId, int subjectId, AugTag tags,
            Vector3 position, Vector3 direction, float amount = 0f, DeathCause cause = DeathCause.None, bool continuous = false)
        {
            Continuous = continuous;
            Kind = kind;
            PlayerId = playerId;
            OtherId = otherId;
            SubjectId = subjectId;
            Tags = tags;
            Position = position;
            Direction = direction;
            Amount = amount;
            Cause = cause;
        }
    }

    public interface IGameplayEventSink
    {
        void OnGameplayEvent(in GameplayEvent e);
    }
}
