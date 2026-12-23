using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>The shapes painted by Resources/CombatFx.shader: same numbers there.</summary>
    public enum FxShape
    {
        Glow = 0, Spark = 1, Cut = 2, Star = 3, Drop = 4, Stain = 5, Dust = 6, Ring = 7, Crown = 8,
        Blade = 9, Thread = 10, Chip = 11, Wave = 12, Air = 13, Scrape = 14, Wake = 15,
    }

    /// <summary>How the quad of a sprite is turned.</summary>
    public enum FxPlace
    {
        /// <summary>Faces the camera, turned by Turn.</summary>
        Facing,
        /// <summary>Its length follows the speed (or Axis when it does not move), its width faces the camera.</summary>
        Along,
        /// <summary>Lies on the ground, its length along Axis.</summary>
        Flat,
        /// <summary>A circle of quads standing on the ground: Size = radius, Stretch = height in metres.</summary>
        Standing,
    }

    /// <summary>What a flying sprite does when it meets the ground.</summary>
    public enum FxLanding { Ignore, Vanish, Stain, Bounce }

    /// <summary>One element of an effect. Colours are linear and may go above 1 (bloom).</summary>
    public struct FxSprite
    {
        public FxShape Shape;
        public FxPlace Place;
        public FxLanding Landing;
        public Vector3 Position, Velocity, Axis;
        /// <summary>Metres per second squared, downwards; share of the speed lost per second.</summary>
        public float Gravity, Drag;
        public float Age, Life;
        /// <summary>Half width at the start and at the end (m); half length = width x Stretch.</summary>
        public float Size, SizeEnd, Stretch;
        public float Turn, Spin;
        public Vector3 Color, Second;
        public float Alpha;
        /// <summary>Shares of the life used to appear and to vanish.</summary>
        public float FadeIn, FadeOut;
        /// <summary>0 = matter that hides what is behind, 1 = pure light added to the picture.</summary>
        public float Own;
        /// <summary>Share of the light of the scene taken by the colours.</summary>
        public float Lit;
        /// <summary>Metres toward the camera, so that a flat picture does not cut the body it touches.</summary>
        public float Push;
        /// <summary>Free number of the shape (branches of the star, bend of the cut, throw of the stain).</summary>
        public float Param;
        public float Seed;
        public bool OnGround;
    }
}
