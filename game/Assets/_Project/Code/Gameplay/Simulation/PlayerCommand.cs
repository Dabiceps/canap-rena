using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>
    /// The only input contract of the simulation, one per player per fixed step.
    /// Move and Aim are already in the world ground plane (x = world X, y = world Z), raw stick values:
    /// the dead zone is applied by the simulation. Buttons are "pressed since the previous step" (edges).
    /// </summary>
    public struct PlayerCommand
    {
        public Vector2 Move;
        /// <summary>Right stick / mouse direction. Neutral = aim along the facing, with aim assist.</summary>
        public Vector2 Aim;
        public bool Strike;
        public bool Spell;
        public bool Dash;

        public static Vector3 ToWorld(Vector2 v) => new Vector3(v.x, 0f, v.y);
    }
}
