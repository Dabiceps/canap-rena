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
        /// <summary>The first spell (KIT §1: L1).</summary>
        public bool Spell;
        public bool Spell2, Spell3, Spell4;
        public bool Dash;
        public bool Parry;
        /// <summary>Buttons still down (charged bow, breath): the weapon, and the spells as bits 0-3.</summary>
        public bool StrikeHeld;
        public int SpellsHeld;

        public bool SpellPressed(int slot) => slot == 0 ? Spell : slot == 1 ? Spell2 : slot == 2 ? Spell3 : slot == 3 && Spell4;

        public static Vector3 ToWorld(Vector2 v) => new Vector3(v.x, 0f, v.y);
    }
}
