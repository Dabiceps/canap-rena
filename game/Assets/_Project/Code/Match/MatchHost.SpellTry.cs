#if UNITY_EDITOR
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using CanapRena.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CanapRena.Match
{
    /// <summary>
    /// Try mode, editor only and off by default: F6 turns it on, then F7 / F8 / F9 change the spell of L1 / R1 / R2, F10 the weapon and
    /// F11 adds an element to the weapon, for every human player, without waiting for the draft. docs/qa/ESSAI_SORTS.md.
    /// </summary>
    public sealed partial class MatchHost
    {
        bool spellTryMode; // not serialized: always off when a game starts

        static readonly string[] SpellTryButtons = { "L1", "R1", "R2" };
        static readonly string[] SpellTryKeys = { "F7", "F8", "F9" };
        static readonly string[] SpellTryElements = { "AUG_ELEM_FROST", "AUG_ELEM_WATER" };

        SpellDefinition[] _trySpells;
        WeaponDefinition[] _tryWeapons;
        GUIStyle _tryStyle;

        public bool SpellTryMode { get => spellTryMode; set => spellTryMode = value; }

        void UpdateSpellTry()
        {
            var k = Keyboard.current;
            if (k == null) return;
            if (k.f6Key.wasPressedThisFrame) spellTryMode = !spellTryMode;
            if (!spellTryMode) return;
            int step = k.shiftKey.isPressed ? -1 : 1;
            if (k.f7Key.wasPressedThisFrame) TrySpell(0, step);
            if (k.f8Key.wasPressedThisFrame) TrySpell(1, step);
            if (k.f9Key.wasPressedThisFrame) TrySpell(2, step);
            if (k.f10Key.wasPressedThisFrame) TryWeapon(step);
            if (k.f11Key.wasPressedThisFrame) TryElement();
            UpdateMorphTry(k);
        }

        PlayerKit TryKit(int index)
            => _driver == null && index < players.Length && players[index] != null && players[index].Simulation != null && !IsBot(index) ? players[index].Simulation.Kit : null;

        PlayerKit FirstTryKit()
        {
            for (int i = 0; i < players.Length; i++) { var kit = TryKit(i); if (kit != null) return kit; }
            return null;
        }

        /// <summary>The next draft spell in this slot, the same for every human player.</summary>
        public void TrySpell(int slot, int step)
        {
            var first = FirstTryKit();
            if (first == null) return;
            if (_trySpells == null) _trySpells = KitCatalog.DraftSpells();
            int at = System.Array.IndexOf(_trySpells, first.Spell(slot));
            var next = _trySpells[at < 0 ? 0 : (at + step + _trySpells.Length) % _trySpells.Length];
            for (int i = 0; i < players.Length; i++) TryKit(i)?.SetSpell(slot, next);
        }

        void TryWeapon(int step)
        {
            var first = FirstTryKit();
            if (first == null) return;
            if (_tryWeapons == null) _tryWeapons = KitCatalog.Weapons();
            int at = System.Array.IndexOf(_tryWeapons, first.Weapon);
            var next = _tryWeapons[at < 0 ? 0 : (at + step + _tryWeapons.Length) % _tryWeapons.Length];
            for (int i = 0; i < players.Length; i++) TryKit(i)?.SetWeapon(next);
        }

        void TryElement()
        {
            var registry = AugmentationRegistry.Discover();
            for (int i = 0; i < players.Length; i++)
            {
                var kit = TryKit(i);
                if (kit == null) continue;
                foreach (var id in SpellTryElements)
                    if (!HasCard(kit, id) && registry.TryGet(id, out var card) && kit.Place(card, Carrier.Strike)) break;
            }
        }

        static bool HasCard(PlayerKit kit, string id)
        {
            var loadout = kit.Loadout(Carrier.Strike);
            if (loadout != null) foreach (var c in loadout.Instances) if (c.Definition != null && c.Definition.id == id) return true;
            return false;
        }

        void DrawSpellTry()
        {
            if (!spellTryMode) return;
            var kit = FirstTryKit();
            if (kit == null) return;
            if (_tryStyle == null) _tryStyle = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleLeft, richText = false, padding = new RectOffset(12, 12, 8, 8) };
            _tryStyle.fontSize = Mathf.Max(12, Screen.height / 48);
            var sb = new System.Text.StringBuilder("ESSAI (F6 pour couper)");
            for (int i = 0; i < SpellTryButtons.Length; i++)
            {
                sb.Append('\n').Append(SpellTryKeys[i]).Append("  ").Append(SpellTryButtons[i]).Append(" : ");
                var spell = kit.Spell(i);
                if (spell != null) AugmentationTexts.AppendName(sb, spell.id); else sb.Append("vide");
            }
            sb.Append("\nF10  Arme : ");
            if (kit.Weapon != null) AugmentationTexts.AppendName(sb, kit.Weapon.id);
            sb.Append("\nF11  Élément sur l'arme :");
            bool any = false;
            foreach (var id in SpellTryElements) if (HasCard(kit, id)) { sb.Append(' '); AugmentationTexts.AppendName(sb, id); any = true; }
            if (!any) sb.Append(" aucun");
            AppendMorphTry(sb, kit);
            var content = new GUIContent(sb.ToString());
            var size = _tryStyle.CalcSize(content);
            GUI.Box(new Rect(16f, Screen.height - size.y - 16f, size.x, size.y), content, _tryStyle);
        }
    }
}
#endif
