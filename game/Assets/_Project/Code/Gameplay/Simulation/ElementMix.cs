using CanapRena.Core.Augmentations;

namespace CanapRena.Gameplay
{
    public enum MixKind : byte
    {
        /// <summary>A shot crossing a zone or a well takes its elements (A = the element mask that can be taken).</summary>
        Absorb,
        /// <summary>Two zones that overlap, one with tag A and the other with tag B, become one kind of zone (Result).</summary>
        Merge,
        /// <summary>Something carrying A (a shock shot or zone) touching a zone or a wall carrying B electrifies it: damage Value per second, Seconds long.</summary>
        Electrify,
        /// <summary>Something carrying A (fire) touching a wall carrying B (frost): the wall melts into a zone Result (radius Value, Seconds long).</summary>
        Melt,
        /// <summary>A zone carrying A slows whoever stands in it by Value (a fraction).</summary>
        Slow,
        /// <summary>A burst spell with element A leaves a patch on the ground (zone with tag A, radius of the spell, Seconds long).</summary>
        Ground,
    }

    public readonly struct MixRule
    {
        public readonly MixKind Kind;
        public readonly AugTag A, B, Result;
        public readonly float Value, Seconds;

        public MixRule(MixKind kind, AugTag a, AugTag b, AugTag result, float value = 0f, float seconds = 0f)
        { Kind = kind; A = a; B = b; Result = result; Value = value; Seconds = seconds; }
    }

    /// <summary>
    /// The elements mixing between spells, in the map, whoever cast them (KIT §6.2). A table: a new reaction is a new line,
    /// the world only knows the six kinds of line above, not a single element by name.
    /// </summary>
    public static class ElementMix
    {
        public const AugTag Elements = AugTag.FIRE | AugTag.FROST | AugTag.SHOCK;
        public const AugTag Wet = AugTag.STEAM | AugTag.FROST | AugTag.PUDDLE;

        public static readonly MixRule[] Rules =
        {
            // a shot that crosses a zone or goes through a well comes out with its elements too
            new MixRule(MixKind.Absorb, Elements, AugTag.None, AugTag.None),
            // frost on the ground, fire on it: steam
            new MixRule(MixKind.Ground, AugTag.FROST, AugTag.None, AugTag.FROST, 0f, 3f),
            new MixRule(MixKind.Merge, AugTag.FIRE, AugTag.FROST, AugTag.STEAM),
            new MixRule(MixKind.Slow, AugTag.STEAM, AugTag.None, AugTag.None, 0.4f),
            new MixRule(MixKind.Slow, AugTag.PUDDLE, AugTag.None, AugTag.None, 0.25f),
            // lightning in the steam, on the ice or in a puddle: the whole zone is electrified
            new MixRule(MixKind.Electrify, AugTag.SHOCK, Wet, AugTag.None, 8f, 3f),
            // fire on a frost wall: it melts into a puddle
            new MixRule(MixKind.Melt, AugTag.FIRE, AugTag.FROST, AugTag.PUDDLE, 1.1f, 4f),
        };
    }
}
