using System;
using CanapRena.Gameplay;
using UnityEngine;

namespace CanapRena.Net.Play
{
    /// <summary>
    /// The input of one player for one step, as it travels: 10 bytes, sticks rounded. Every computer plays the rounded value, the one that
    /// pressed included. A new spell or card changes nothing here; a new button of PlayerCommand does (a test says so).
    /// </summary>
    public struct WireInput : IEquatable<WireInput>
    {
        [Flags]
        public enum Bits : ushort
        {
            Strike = 1, Spell = 2, Spell2 = 4, Spell3 = 8, Dash = 16, Parry = 32, StrikeHeld = 64,
            HeldShift = 128, // 4 bits: SpellsHeld
            Left = 1 << 11,
            Presses = Strike | Spell | Spell2 | Spell3 | Dash | Parry,
        }

        public Bits Flags;
        public sbyte MoveX, MoveY;
        public short AimX, AimY;
        public ChoiceCommand Choice;

        public bool HasLeft => (Flags & Bits.Left) != 0;
        public bool HasPress => (Flags & Bits.Presses) != 0 || Choice.Kind != ChoiceKind.None;

        public static WireInput From(in MatchInput input)
        {
            var c = input.Command;
            Bits f = 0;
            if (c.Strike) f |= Bits.Strike;
            if (c.Spell) f |= Bits.Spell;
            if (c.Spell2) f |= Bits.Spell2;
            if (c.Spell3) f |= Bits.Spell3;
            if (c.Dash) f |= Bits.Dash;
            if (c.Parry) f |= Bits.Parry;
            if (c.StrikeHeld) f |= Bits.StrikeHeld;
            if (input.Left) f |= Bits.Left;
            f |= (Bits)((c.SpellsHeld & 15) * (int)Bits.HeldShift);
            return new WireInput
            {
                Flags = f, Choice = input.Choice,
                MoveX = (sbyte)Round(c.Move.x, 127), MoveY = (sbyte)Round(c.Move.y, 127),
                AimX = (short)Round(c.Aim.x, 32767), AimY = (short)Round(c.Aim.y, 32767),
            };
        }

        static int Round(float v, int max) => float.IsNaN(v) ? 0 : (int)Math.Round(Math.Max(-1.0, Math.Min(1.0, v)) * max);

        public MatchInput ToMatch() => new MatchInput
        {
            Choice = Choice,
            Left = HasLeft,
            Command = new PlayerCommand
            {
                Move = new Vector2(MoveX / 127f, MoveY / 127f),
                Aim = new Vector2(AimX / 32767f, AimY / 32767f),
                Strike = (Flags & Bits.Strike) != 0, Spell = (Flags & Bits.Spell) != 0, Spell2 = (Flags & Bits.Spell2) != 0, Spell3 = (Flags & Bits.Spell3) != 0,
                Dash = (Flags & Bits.Dash) != 0, Parry = (Flags & Bits.Parry) != 0, StrikeHeld = (Flags & Bits.StrikeHeld) != 0,
                SpellsHeld = ((int)Flags / (int)Bits.HeldShift) & 15,
            },
        };

        /// <summary>The best guess for the step after this one: same sticks and held buttons, no new press, no choice.</summary>
        public WireInput Continued() { var c = this; c.Flags &= ~Bits.Presses; c.Choice = default; return c; }

        /// <summary>Two samples in one step: the last sticks, and no press lost.</summary>
        public WireInput After(in WireInput earlier)
        {
            var c = this;
            c.Flags |= earlier.Flags & Bits.Presses;
            if (c.Choice.Kind == ChoiceKind.None) c.Choice = earlier.Choice;
            return c;
        }

        public bool Equals(WireInput o) => Flags == o.Flags && MoveX == o.MoveX && MoveY == o.MoveY && AimX == o.AimX && AimY == o.AimY
            && Choice.Kind == o.Choice.Kind && Choice.Index == o.Choice.Index;
        public override bool Equals(object o) => o is WireInput w && Equals(w);
        public override int GetHashCode() => ((int)Flags * 397) ^ (MoveX << 24) ^ (MoveY << 16) ^ (AimX << 8) ^ AimY;
    }
}
