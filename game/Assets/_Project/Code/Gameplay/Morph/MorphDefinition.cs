using System;
using System.Collections.Generic;

namespace CanapRena.Gameplay
{
    /// <summary>The three places a metamorphosis can take (ROGUELITE.md): the body, the weapon, one spell. One form per place.</summary>
    public enum MorphSlot { Body = 0, Weapon = 1, Spell = 2 }

    public enum MorphKind
    {
        None = 0,
        // body
        Giant = 1, Toad = 2, Ball = 3,
        // weapon
        LivingWeapon = 4, Arsenal = 5, BareHands = 6,
        // spell
        Altar = 7, Reflex = 8, Excess = 9,
    }

    /// <summary>
    /// A metamorphosis as data. It replaces the FORM of an action (how it is done and how it looks); the cards (modifiers), the element
    /// and the triggers stay those of the carrier it replaces, so no card has to know a form (ROGUELITE.md, Technique).
    /// </summary>
    public sealed class MorphDefinition
    {
        public readonly string Id;
        public readonly MorphKind Kind;
        public readonly MorphSlot Slot;
        /// <summary>False until the form is played in the simulation: an unfinished form is never offered by the draft.</summary>
        public readonly bool Coded;

        public MorphDefinition(string id, MorphKind kind, MorphSlot slot, bool coded)
        {
            Id = id; Kind = kind; Slot = slot; Coded = coded;
        }
    }

    /// <summary>All the metamorphoses. Texts (name, desc, card) are in Resources/Texts/fr.json under the id.</summary>
    public static class MorphCatalog
    {
        static readonly MorphDefinition[] _all =
        {
            new MorphDefinition("MORPH_GIANT", MorphKind.Giant, MorphSlot.Body, false),
            new MorphDefinition("MORPH_TOAD", MorphKind.Toad, MorphSlot.Body, false),
            new MorphDefinition("MORPH_BALL", MorphKind.Ball, MorphSlot.Body, false),
            new MorphDefinition("MORPH_LIVING_WEAPON", MorphKind.LivingWeapon, MorphSlot.Weapon, false),
            new MorphDefinition("MORPH_ARSENAL", MorphKind.Arsenal, MorphSlot.Weapon, false),
            new MorphDefinition("MORPH_BARE_HANDS", MorphKind.BareHands, MorphSlot.Weapon, false),
            new MorphDefinition("MORPH_ALTAR", MorphKind.Altar, MorphSlot.Spell, false),
            new MorphDefinition("MORPH_REFLEX", MorphKind.Reflex, MorphSlot.Spell, false),
            new MorphDefinition("MORPH_EXCESS", MorphKind.Excess, MorphSlot.Spell, false),
        };

        /// <summary>Every form, coded or not, in a fixed order.</summary>
        public static IReadOnlyList<MorphDefinition> All => _all;

        /// <summary>The forms the draft may offer (coded ones only).</summary>
        public static MorphDefinition[] Coded() => Array.FindAll(_all, m => m.Coded);

        public static MorphDefinition Get(MorphKind kind)
        {
            for (int i = 0; i < _all.Length; i++) if (_all[i].Kind == kind) return _all[i];
            return null;
        }

        public static MorphDefinition Get(string id)
        {
            for (int i = 0; i < _all.Length; i++) if (_all[i].Id == id) return _all[i];
            return null;
        }
    }
}
