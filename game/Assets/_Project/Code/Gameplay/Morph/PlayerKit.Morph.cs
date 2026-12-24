namespace CanapRena.Gameplay
{
    /// <summary>The metamorphoses of a player: one form per place (body, weapon, one spell), kept until the end of the match.</summary>
    public sealed partial class PlayerKit
    {
        readonly MorphKind[] _morphs = new MorphKind[3];

        /// <summary>The form on a place; None when it is free.</summary>
        public MorphKind Morph(MorphSlot slot) => _morphs[(int)slot];

        public bool HasMorph(MorphKind kind) => kind != MorphKind.None && _morphs[(int)MorphCatalog.Get(kind).Slot] == kind;

        public bool IsMorphSlotFree(MorphSlot slot) => _morphs[(int)slot] == MorphKind.None;

        /// <summary>The spell slot the spell form sits on: the first one, the L1 spell.</summary>
        public const int MorphSpellSlot = 0;

        /// <summary>Puts a form on its place, replacing what was there (the draft only offers a free place; the try mode changes freely).</summary>
        public void SetMorph(MorphDefinition morph)
        {
            if (morph == null) return;
            _morphs[(int)morph.Slot] = morph.Kind;
        }

        public void ClearMorph(MorphSlot slot) => _morphs[(int)slot] = MorphKind.None;
    }
}
