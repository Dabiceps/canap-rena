#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using CanapRena.UI;
using UnityEngine.InputSystem;

namespace CanapRena.Match
{
    /// <summary>
    /// Try mode (F6) for the roguelite layer: keys to change the metamorphosis of each place and the law of the match, for every human player,
    /// without finishing a game. Numpad 7 / 8 / 9 (or Insert / Home / Page Up): body, weapon, spell form; Numpad 0 (or Delete): law. Shift goes back.
    /// F7 to F11 are the spell try keys, F12 is the capture key: none is used here. The panel of the try mode names every key.
    /// </summary>
    public sealed partial class MatchHost
    {
        static readonly string[] MorphTryLabels = { "Num7/Ins  Corps", "Num8/Début  Arme", "Num9/PgHaut  Sort" };
        static readonly LawKind[] TryLaws = (LawKind[])System.Enum.GetValues(typeof(LawKind));

        // ---- BUILDS.md try mode: Num7/Ins next card, Num8/Home add it to spell 1, Num9/PgUp remove all, Num0/Del a random build of 5 ----
        /// <summary>The cards that chain (BUILDS.md): the random build draws them first, the others only if the spell refuses too many.</summary>
        static readonly string[] ChainCards =
        {
            "AUG_PROJ_SPLIT", "AUG_PROJ_EXPLODE", "AUG_PROJ_BOUNCE", "AUG_PROJ_MULTI", "AUG_PRISM_ECHO", "AUG_PROJ_SEEK", "AUG_PROJ_BOOMERANG", "AUG_PROJ_BIG",
            "AUG_PROJ_AVALANCHE", "AUG_PROJ_SOW", "AUG_PROJ_SATELLITES", "AUG_PROJ_LEASH", "AUG_PROJ_RAIN", "AUG_PROJ_FUSION",
        };

        int _tryCard = -1;
        List<AugmentationDefinition> _tryCards;

        List<AugmentationDefinition> TryCards()
        {
            if (_tryCards != null) return _tryCards;
            _tryCards = new List<AugmentationDefinition>();
            foreach (var card in AugmentationRegistry.Discover().All) if (card != null && card.transformation) _tryCards.Add(card);
            _tryCards.Sort((a, b) => string.CompareOrdinal(a.id, b.id));
            return _tryCards;
        }

        void UpdateBuildTry(Keyboard k)
        {
            var cards = TryCards();
            if (cards.Count == 0) return;
            int step = k.shiftKey.isPressed ? -1 : 1;
            if (k.numpad7Key.wasPressedThisFrame || k.insertKey.wasPressedThisFrame) _tryCard = ((_tryCard < 0 ? (step > 0 ? -1 : 0) : _tryCard) + step + cards.Count) % cards.Count;
            if ((k.numpad8Key.wasPressedThisFrame || k.homeKey.wasPressedThisFrame) && _tryCard >= 0)
                for (int i = 0; i < players.Length; i++) TryKit(i)?.Place(cards[_tryCard], Carrier.Spell1);
            if (k.numpad9Key.wasPressedThisFrame || k.pageUpKey.wasPressedThisFrame)
                for (int i = 0; i < players.Length; i++) TryKit(i)?.ClearCards(Carrier.Spell1);
            if (k.numpad0Key.wasPressedThisFrame || k.deleteKey.wasPressedThisFrame) TryRandomBuild(5);
        }

        /// <summary>Spell 1 of every human player gets the same random build of <paramref name="count"/> cards it accepts.</summary>
        public void TryRandomBuild(int count)
        {
            var first = FirstTryKit();
            if (first == null) return;
            var cards = TryCards();
            first.ClearCards(Carrier.Spell1);
            var chosen = new List<AugmentationDefinition>();
            var rng = new System.Random(UnityEngine.Random.Range(0, int.MaxValue));
            for (int guard = 0; guard < 400 && chosen.Count < count; guard++)
            {
                var card = cards[rng.Next(cards.Count)];
                if (guard < 300 && System.Array.IndexOf(ChainCards, card.id) < 0) continue;
                if (chosen.Contains(card) || !first.CanPlace(card, Carrier.Spell1)) continue;
                if (!first.Place(card, Carrier.Spell1)) continue;
                chosen.Add(card);
            }
            for (int i = 0; i < players.Length; i++)
            {
                var kit = TryKit(i);
                if (kit == null || kit == first) continue;
                kit.ClearCards(Carrier.Spell1);
                foreach (var c in chosen) kit.Place(c, Carrier.Spell1);
            }
        }

        void AppendBuildTry(StringBuilder sb, PlayerKit kit)
        {
            sb.Append("\nNum7/Ins  Carte suivante : ");
            var cards = TryCards();
            if (_tryCard >= 0 && _tryCard < cards.Count) AugmentationTexts.AppendName(sb, cards[_tryCard].id); else sb.Append("aucune");
            sb.Append("\nNum8/Début  L'ajouter au sort 1   Num9/PgHaut  Tout retirer   Num0/Suppr  Build au hasard (5)");
            sb.Append("\nSort 1 :");
            var loadout = kit.Loadout(Carrier.Spell1);
            if (loadout == null || loadout.Instances.Count == 0) sb.Append(" aucune carte");
            else foreach (var inst in loadout.Instances) { sb.Append(' '); AugmentationTexts.AppendName(sb, inst.Definition.id); sb.Append(';'); }
            sb.Append("\n(Maj : en arrière)");
        }

        void UpdateMorphTry(Keyboard k)
        {
            if (!MatchRules.RogueliteLayer) { UpdateBuildTry(k); return; }
            int step = k.shiftKey.isPressed ? -1 : 1;
            if (k.numpad7Key.wasPressedThisFrame || k.insertKey.wasPressedThisFrame) TryMorph(MorphSlot.Body, step);
            if (k.numpad8Key.wasPressedThisFrame || k.homeKey.wasPressedThisFrame) TryMorph(MorphSlot.Weapon, step);
            if (k.numpad9Key.wasPressedThisFrame || k.pageUpKey.wasPressedThisFrame) TryMorph(MorphSlot.Spell, step);
            if (k.numpad0Key.wasPressedThisFrame || k.deleteKey.wasPressedThisFrame) TryLaw(step);
        }

        /// <summary>The next form of a place (none, then each form of the place), the same for every human player.</summary>
        public void TryMorph(MorphSlot slot, int step)
        {
            var first = FirstTryKit();
            if (first == null) return;
            var list = new List<MorphDefinition> { null };
            foreach (var m in MorphCatalog.All) if (m.Slot == slot) list.Add(m);
            int at = list.FindIndex(m => m != null && m.Kind == first.Morph(slot));
            var next = list[((at < 0 ? 0 : at) + step + list.Count) % list.Count];
            for (int i = 0; i < players.Length; i++)
            {
                var kit = TryKit(i);
                if (kit == null) continue;
                if (next == null) kit.ClearMorph(slot); else kit.SetMorph(next);
            }
        }

        public void TryLaw(int step)
        {
            if (_round == null) return;
            int at = System.Array.IndexOf(TryLaws, _round.Rules.Law);
            _round.SetLaw(TryLaws[(at + step + TryLaws.Length) % TryLaws.Length]);
        }

        void AppendMorphTry(StringBuilder sb, PlayerKit kit)
        {
            if (!MatchRules.RogueliteLayer) { AppendBuildTry(sb, kit); return; }
            for (int s = 0; s < MorphTryLabels.Length; s++)
            {
                sb.Append('\n').Append(MorphTryLabels[s]).Append(" : ");
                var kind = kit.Morph((MorphSlot)s);
                if (kind == MorphKind.None) { sb.Append("aucune"); continue; }
                var def = MorphCatalog.Get(kind);
                AugmentationTexts.AppendName(sb, def.Id);
                if (!def.Coded) sb.Append(" (pas encore jouable)");
            }
            sb.Append("\nNum0/Suppr  Loi : ");
            var law = _round != null ? _round.Rules.Law : LawKind.None;
            if (law == LawKind.None) sb.Append("aucune"); else { AugmentationTexts.AppendName(sb, LawCatalog.IdOf(law)); if (!LawCatalog.IsCoded(law)) sb.Append(" (pas encore jouable)"); }
            sb.Append("\n(Maj : en arrière)");
        }
    }
}
#endif
