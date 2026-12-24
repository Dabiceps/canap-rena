using System.Collections.Generic;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CanapRena.UI
{
    /// <summary>
    /// The Tab screen: hold Tab (or the View / Select button of a pad) and every player stands side by side, 1 to 4 columns, with the
    /// weapon, the three spells, the cards hung on each of them and the score. The game goes on behind it (nothing is paused, nothing is
    /// read from here but the key): in local and online alike, the screen only shows state. The rank of a card is its edge (see
    /// <see cref="RarityStyle"/>), so 15 small cards per player stay readable at 4 players.
    /// </summary>
    public sealed partial class MatchHud
    {
        const float OvMargin = 40f, OvGap = 16f, OvTop = 150f, OvChipH = 42f, OvChipGap = 5f;

        sealed class OvColumn
        {
            public RectTransform Root, Content;
            public Text Score;
            public int Sig = int.MinValue;
        }

        GameObject _overview;
        OvColumn[] _ovColumns;
        bool _ovForced;

        /// <summary>True while the Tab screen is on.</summary>
        public bool OverviewVisible => _overview != null && _overview.activeSelf;

        /// <summary>Holds the Tab screen open (hosts, tests) as if the key were down; false releases it.</summary>
        public void SetOverview(bool on) => _ovForced = on;

        static bool OverviewKeyHeld()
        {
            var k = Keyboard.current;
            if (k != null && k.tabKey.isPressed) return true;
            var pads = Gamepad.all;
            for (int i = 0; i < pads.Count; i++) if (pads[i].selectButton.isPressed) return true;
            return false;
        }

        void BuildOverview(int n)
        {
            _overview = new GameObject("Overview", typeof(RectTransform));
            _overview.transform.SetParent(transform, false);
            Apply((RectTransform)_overview.transform, Stretch(0f));
            MakeImage(_overview.transform, "Veil", new Color(UiStyle.Night.r, UiStyle.Night.g, UiStyle.Night.b, 0.93f), Stretch(0f));
            var title = MakeText(_overview.transform, "Title", UiStyle.SizeMenuSub, TextAnchor.MiddleLeft, UiStyle.Bone, TopLeft(OvMargin + 8f, -30f, 900f, 84f));
            title.font = UiStyle.TitleFont;
            title.fontStyle = UiStyle.TitleStyle;
            title.text = UiStrings.OverviewTitle;
            var hint = MakeText(_overview.transform, "Hint", UiStyle.SizeHint, TextAnchor.MiddleRight, UiStyle.SteelDeep, TopLeft(1920f - OvMargin - 900f, -42f, 900f, 60f));
            hint.text = UiStrings.OverviewHint;
            // the three ranks, as a key
            float lx = OvMargin + 8f;
            for (int rank = 1; rank <= 3; rank++)
            {
                var chip = MakeImage(_overview.transform, "Key" + rank, UiStyle.CardOff, TopLeft(lx, -100f, 170f, 38f));
                var frame = MakeImage(chip.transform, "Frame", Color.white, Stretch(0f));
                frame.sprite = RarityStyle.ChipFrame(170, 38, rank);
                var t = MakeText(chip.transform, "Word", 20, TextAnchor.MiddleCenter, RarityStyle.TextOn(rank, false), Stretch(0f));
                t.text = RarityStyle.Name(rank);
                lx += 184f;
            }

            _ovColumns = new OvColumn[n];
            float colW = (1920f - 2f * OvMargin - (n - 1) * OvGap) / n;
            for (int i = 0; i < n; i++)
            {
                var v = _views[i];
                var col = new OvColumn();
                var go = new GameObject("Column" + i, typeof(RectTransform));
                go.transform.SetParent(_overview.transform, false);
                col.Root = (RectTransform)go.transform;
                Apply(col.Root, TopLeft(OvMargin + i * (colW + OvGap), -OvTop, colW, 1080f - OvTop - 24f));
                var back = MakeImage(col.Root, "Back", new Color(UiStyle.CardOffShade.r, UiStyle.CardOffShade.g, UiStyle.CardOffShade.b, 0.9f), Stretch(0f));
                back.sprite = UiShapes.SlotPlate(Mathf.RoundToInt(colW), Mathf.RoundToInt(1080f - OvTop - 24f), false);
                back.color = new Color(1f, 1f, 1f, 0.95f);
                var tab = MakeImage(col.Root, "Tab", v.Color, TopLeft(16f, -14f, 46f, 46f));
                tab.sprite = UiShapes.Tab(46, 46);
                var num = MakeText(tab.transform, "Number", 30, TextAnchor.MiddleCenter, UiStyle.Ink, TopLeft(0f, -3f, 46f, 40f));
                num.font = UiStyle.TitleFont; num.fontStyle = UiStyle.TitleStyle;
                num.text = (v.Sim.Id + 1).ToString();
                var name = MakeText(col.Root, "Name", 38, TextAnchor.MiddleLeft, UiStyle.Bone, TopLeft(74f, -12f, colW - 74f - 110f, 50f));
                name.font = UiStyle.TitleFont; name.fontStyle = UiStyle.TitleStyle;
                name.text = v.Name;
                col.Score = MakeText(col.Root, "Score", 54, TextAnchor.MiddleRight, UiStyle.Bone, TopLeft(colW - 130f, -4f, 110f, 64f));
                col.Score.font = UiStyle.TitleFont; col.Score.fontStyle = UiStyle.TitleStyle;
                var content = new GameObject("Content", typeof(RectTransform));
                content.transform.SetParent(col.Root, false);
                col.Content = (RectTransform)content.transform;
                Apply(col.Content, TopLeft(0f, -72f, colW, 1080f - OvTop - 24f - 72f));
                _ovColumns[i] = col;
            }
            _overview.SetActive(false);
        }

        void UpdateOverview()
        {
            if (_overview == null) return;
            bool on = _ovForced || OverviewKeyHeld();
            if (_overview.activeSelf != on) { _overview.SetActive(on); if (!on) return; foreach (var c in _ovColumns) c.Sig = int.MinValue; }
            if (!on) return;
            float colW = (1920f - 2f * OvMargin - (_views.Length - 1) * OvGap) / _views.Length;
            for (int i = 0; i < _views.Length; i++)
            {
                var col = _ovColumns[i];
                var sim = _views[i].Sim;
                int score = _round != null ? _round.GetScore(sim.Id) : 0;
                if (col.Score.text != score.ToString()) col.Score.text = score.ToString();
                int sig = OverviewSignature(sim, score);
                if (sig == col.Sig) continue;
                col.Sig = sig;
                RebuildOverview(col, sim, colW);
            }
        }

        static int OverviewSignature(PlayerSimulation sim, int score)
        {
            unchecked
            {
                var kit = sim.Kit;
                int sig = score + 17;
                sig = sig * 31 + (kit.Weapon != null ? kit.Weapon.id.GetHashCode() : 0);
                for (int s = 0; s < Carriers.SpellSlots; s++) sig = sig * 31 + (kit.Spell(s) != null ? kit.Spell(s).id.GetHashCode() : 0);
                for (int c = 0; c < Carriers.Count; c++)
                {
                    var loadout = kit.Loadout((Carrier)c);
                    if (loadout == null) continue;
                    var list = loadout.Instances;
                    for (int k = 0; k < list.Count; k++) sig = sig * 31 + (list[k].Definition != null ? list[k].Definition.id.GetHashCode() : 0) + list[k].Level * 7;
                }
                return sig;
            }
        }

        // Weapon and its strike cards, then the three spells and theirs, then dash, parry and "for you".
        void RebuildOverview(OvColumn col, PlayerSimulation sim, float colW)
        {
            for (int i = col.Content.childCount - 1; i >= 0; i--) Destroy(col.Content.GetChild(i).gameObject);
            var kit = sim.Kit;
            float y = 4f;
            string weaponName = null;
            Sprite weaponIcon = UiShapes.Weapon(kit.Weapon != null ? GlyphOf(kit.Weapon) : UiShapes.WeaponGlyph.Light);
            if (kit.Weapon != null) { _qsb.Clear(); AugmentationTexts.AppendName(_qsb, kit.Weapon.id); weaponName = _qsb.ToString(); }
            y = OvGroup(col, y, colW, weaponName ?? UiStrings.ActionStrike, weaponIcon, Color.white, UiStrings.KindWeapon, kit.Loadout(Carrier.Strike), true);
            for (int s = 0; s < Carriers.SpellSlots; s++)
            {
                var spell = kit.Spell(s);
                var loadout = kit.Loadout(Carriers.Spell(s));
                string nm = UiStrings.PortEmpty;
                Sprite icon = null;
                if (spell != null) { _qsb.Clear(); AugmentationTexts.AppendName(_qsb, spell.id); nm = _qsb.ToString(); icon = SpellIcons.Get(spell.id, false); }
                y = OvGroup(col, y, colW, nm, icon, Color.white, UiStrings.KindSpell, loadout, spell != null || s == 0);
            }
            y = OvGroup(col, y, colW, UiStrings.ActionDash, UiShapes.ActionIcon(false), UiStyle.Bone, null, kit.Loadout(Carrier.Dash), false);
            y = OvGroup(col, y, colW, UiStrings.ActionParry, UiShapes.ActionIcon(true), UiStyle.Bone, null, kit.Loadout(Carrier.Parry), false);
            OvGroup(col, y, colW, UiStrings.OverviewSelf, null, Color.white, null, kit.Loadout(Carrier.None), false);
        }

        float OvGroup(OvColumn col, float y, float colW, string title, Sprite icon, Color iconColor, string kind, AugmentationLoadout loadout, bool always)
        {
            var cards = new List<AugmentationInstance>();
            if (loadout != null) for (int i = 0; i < loadout.Instances.Count; i++) if (loadout.Instances[i].Definition != null) cards.Add(loadout.Instances[i]);
            if (cards.Count == 0 && !always) return y;
            cards.Sort((a, b) =>
            {
                int r = RarityStyle.RankOf(b.Definition.rarity).CompareTo(RarityStyle.RankOf(a.Definition.rarity));
                return r != 0 ? r : string.CompareOrdinal(a.Definition.id, b.Definition.id);
            });
            float x = 14f;
            if (icon != null)
            {
                var img = MakeImage(col.Content, "Icon", iconColor, TopLeft(x, -y, 30f, 30f));
                img.sprite = icon;
                img.preserveAspect = true;
                x += 38f;
            }
            var head = MakeText(col.Content, "Head", 26, TextAnchor.MiddleLeft, UiStyle.Bone, TopLeft(x, -(y - 2f), colW - x - 14f, 34f));
            head.font = UiStyle.TitleFont; head.fontStyle = UiStyle.TitleStyle;
            head.horizontalOverflow = HorizontalWrapMode.Overflow;
            head.text = title;
            y += 38f;
            float cw = (colW - 28f - OvChipGap) * 0.5f;
            for (int i = 0; i < cards.Count; i++)
            {
                float cx = 14f + (i % 2) * (cw + OvChipGap);
                float cy = y + (i / 2) * (OvChipH + OvChipGap);
                OvChip(col.Content, cards[i], cx, cy, cw);
            }
            y += (cards.Count + 1) / 2 * (OvChipH + OvChipGap) + 12f;
            return y;
        }

        void OvChip(Transform parent, AugmentationInstance inst, float x, float y, float w)
        {
            int rank = RarityStyle.RankOf(inst.Definition.rarity);
            var chip = MakeImage(parent, "Chip", UiStyle.CardOff, TopLeft(x, -y, w, OvChipH));
            chip.sprite = null;
            if (rank > 0)
            {
                var frame = MakeImage(chip.transform, "Frame", Color.white, Stretch(0f));
                frame.sprite = RarityStyle.ChipFrame(Mathf.RoundToInt(w), Mathf.RoundToInt(OvChipH), rank);
            }
            float pad = rank == RarityStyle.Forbidden ? 20f : rank == RarityStyle.Engraved ? 15f : 12f;
            var t = MakeText(chip.transform, "Name", 25, TextAnchor.MiddleLeft, rank > 0 ? UiStyle.Bone : UiStyle.TextDim, TopLeft(pad, 0f, w - pad - (inst.Level > 1 ? 52f : 12f), OvChipH));
            _qsb.Clear();
            AugmentationTexts.AppendName(_qsb, inst.Definition.id);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 15; t.resizeTextMaxSize = 25;
            t.text = _qsb.ToString();
            if (inst.Level > 1)
            {
                var lv = MakeText(chip.transform, "Level", 20, TextAnchor.MiddleRight, UiStyle.Bone, TopLeft(w - 50f, 0f, 38f, OvChipH));
                lv.text = "×" + inst.Level;
            }
        }
    }
}
