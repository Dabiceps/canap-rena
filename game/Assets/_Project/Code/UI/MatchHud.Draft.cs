using System.Collections.Generic;
using System.Text;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace CanapRena.UI
{
    /// <summary>
    /// The choices of the draft in "La lame": one quarter of the screen per player on a plain night background (weapon, first spell, cards, then
    /// "Sur quoi ?" where the button of the action chooses it). Every quarter has its own pad: a player who validates never blocks the others.
    /// Mockup: docs/art/ui (ecrans.js quart / carte / pose). Texts are rewritten only when a signature changes.
    /// </summary>
    public sealed partial class MatchHud
    {
        const float QW = 960f, QH = 540f, CardY = 80f, CardH = 392f;
        const int QCards = 4, QPorts = 7;

        // Ports of "Sur quoi ?" in the order of the mockup: L2, R2 / L1, R1 / strike, dash, parry.
        static readonly Carrier[] PortCarrier = { Carrier.Spell3, Carrier.Spell4, Carrier.Spell1, Carrier.Spell2, Carrier.Strike, Carrier.Dash, Carrier.Parry };
        static readonly PadKey[] PortKey = { PadKey.L2, PadKey.R2, PadKey.L1, PadKey.R1, PadKey.Strike, PadKey.Dash, PadKey.Parry };
        static readonly float[][] PortRect =
        {
            new[] { 262f, 84f, 328f, 84f }, new[] { 600f, 84f, 328f, 84f }, new[] { 262f, 178f, 328f, 84f }, new[] { 600f, 178f, 328f, 84f },
            new[] { 262f, 284f, 216f, 150f }, new[] { 487f, 284f, 216f, 150f }, new[] { 712f, 284f, 216f, 150f },
        };

        sealed class QCard
        {
            public RectTransform Root;
            public Image Plate, Guard, Icon;
            public readonly Image[] Pips = new Image[3];
            public Text Name, Kind, Desc;
            public CanvasGroup Group;
        }

        sealed class QPort
        {
            public RectTransform Root, Cap;
            public Image Plate, Icon;
            public Text Name, Small;
            public readonly Image[] Pips = new Image[3];
            public CanvasGroup Group;
            public InputFamily CapFamily = (InputFamily)(-1);
        }

        sealed class Quarter
        {
            public PlayerView View;
            public int PlayerId;
            public RectTransform Root;
            public Image Tab;
            public Text TabNumber, Name, Label, Timer, Waiting, Note, Banner, RecapLabel, RecapMain;
            public Image RecapIcon;
            public readonly QCard[] Cards = new QCard[QCards];
            public RectTransform Ghost;
            public Image GhostPlate, GhostGuard, GhostIcon;
            public Text GhostName, GhostText;
            public readonly QPort[] Ports = new QPort[QPorts];
            public HintBar Hint;
            public InputFamily Family = InputFamily.Keyboard;
            public int Sig = int.MinValue, Focus = -1, Rerolls = -1;
            public string NoteText;
            public float NoteUntil;
        }

        GameObject _quarters;
        Quarter[] _quarterViews;
        int _quarterTimerSig = int.MinValue;
        readonly StringBuilder _qsb = new StringBuilder(128);

        // ---- construction --------------------------------------------------------------------------------------------

        static Vector2 QuarterCentre(int slot, int count, bool single)
        {
            if (single || count <= 1) return Vector2.zero;
            if (count == 2) return new Vector2((slot - 0.5f) * QW, 0f);
            return new Vector2(((slot % 2) - 0.5f) * QW, (0.5f - slot / 2) * QH);
        }

        Text QText(Transform parent, string name, int size, TextAnchor anchor, Color color, float x, float y, float w, float h, bool title = false)
        {
            var t = MakeText(parent, name, size, anchor, color, TopLeft(x, -y, w, h));
            if (title) { t.font = UiStyle.TitleFont; t.fontStyle = UiStyle.TitleStyle; }
            return t;
        }

        Image QImage(Transform parent, string name, Sprite sprite, Color color, float x, float y, float w, float h)
        {
            var img = MakeImage(parent, name, color, TopLeft(x, -y, w, h));
            img.sprite = sprite;
            return img;
        }

        void BuildQuarters(int n)
        {
            _quarters = new GameObject("Quarters", typeof(RectTransform));
            _quarters.transform.SetParent(transform, false);
            Apply((RectTransform)_quarters.transform, Stretch(0f));
            MakeImage(_quarters.transform, "Night", UiStyle.Night, Stretch(0f));
            if (n >= 2) MakeImage(_quarters.transform, "CutV", UiStyle.Steel, CenteredAt(0f, 0f, 10f, 1080f));
            if (n >= 3) MakeImage(_quarters.transform, "CutH", UiStyle.Steel, CenteredAt(0f, 0f, 1920f, 10f));
            _quarterViews = new Quarter[n];
            for (int i = 0; i < n; i++)
            {
                var v = _views[i];
                var q = new Quarter { View = v, PlayerId = v.Sim.Id };
                _quarterViews[i] = q;
                var root = new GameObject("Quarter" + i, typeof(RectTransform));
                root.transform.SetParent(_quarters.transform, false);
                q.Root = (RectTransform)root.transform;
                var c = QuarterCentre(i, n, false);
                Apply(q.Root, CenteredAt(c.x, c.y, QW, QH));
                BuildQuarterHeader(q);
                for (int k = 0; k < QCards; k++) q.Cards[k] = BuildCard(q, k);
                BuildGhost(q);
                for (int k = 0; k < QPorts; k++) q.Ports[k] = BuildPort(q, k);
                q.Waiting = QText(q.Root, "Waiting", 28, TextAnchor.MiddleLeft, UiStyle.Bone, 38f, 478f, 880f, 44f);
                q.Waiting.text = UiStrings.DraftWaiting;
                q.Note = QText(q.Root, "Note", 25, TextAnchor.UpperLeft, UiStyle.Bone, 38f, 478f, 884f, 58f);
                q.Hint = HintBar.Create(q.Root, new Vector2(38f, 500f));
                q.Banner = QText(q.Root, "Banner", 30, TextAnchor.MiddleRight, UiStyle.Bone, QW - 38f - 500f, 478f, 500f, 44f, true);
                q.Banner.gameObject.SetActive(false);
                q.RecapLabel = QText(q.Root, "RecapLabel", 30, TextAnchor.MiddleLeft, UiStyle.TextDim, 356f, 150f, 540f, 40f);
                q.RecapIcon = QImage(q.Root, "RecapIcon", null, Color.white, 356f, 200f, 72f, 72f);
                q.RecapIcon.preserveAspect = true;
                q.RecapMain = QText(q.Root, "RecapMain", 52, TextAnchor.MiddleLeft, UiStyle.Bone, 440f, 196f, 480f, 80f, true);
                q.RecapMain.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
            _quarters.SetActive(false);
        }

        void BuildQuarterHeader(Quarter q)
        {
            q.Tab = QImage(q.Root, "Tab", UiShapes.Tab(44, 44), q.View.Color, 38f, 26f, 44f, 44f);
            q.TabNumber = QText(q.Tab.transform, "Number", 30, TextAnchor.MiddleCenter, UiStyle.Ink, 0f, 4f, 44f, 40f, true);
            q.TabNumber.text = (q.PlayerId + 1).ToString();
            q.Name = QText(q.Root, "Name", 42, TextAnchor.MiddleLeft, UiStyle.Bone, 92f, 22f, 360f, 52f, true);
            q.Name.horizontalOverflow = HorizontalWrapMode.Overflow;
            q.Name.text = q.View.Name;
            float nameW = q.Name.preferredWidth;
            q.Label = QText(q.Root, "Label", 30, TextAnchor.MiddleLeft, UiStyle.Bone, 92f + nameW + 24f, 26f, 520f, 44f);
            q.Timer = QText(q.Root, "Timer", 44, TextAnchor.MiddleRight, UiStyle.Bone, QW - 38f - 140f, 22f, 140f, 52f, true);
        }

        QCard BuildCard(Quarter q, int index)
        {
            var c = new QCard();
            var go = new GameObject("Card" + index, typeof(RectTransform), typeof(CanvasGroup));
            go.transform.SetParent(q.Root, false);
            c.Root = (RectTransform)go.transform;
            Apply(c.Root, TopLeft(0f, 0f, 296f, CardH));
            c.Group = go.GetComponent<CanvasGroup>();
            c.Plate = MakeImage(c.Root, "Plate", Color.white, Stretch(0f));
            c.Guard = QImage(c.Root, "Guard", null, Color.white, 0f, 0f, 10f, 44f);
            c.Icon = QImage(c.Root, "Icon", null, Color.white, 0f, 0f, 10f, 10f);
            c.Icon.preserveAspect = true;
            for (int p = 0; p < 3; p++) c.Pips[p] = QImage(c.Root, "Pip" + p, UiShapes.Pip(true), Color.white, 20f + p * 28f, 165f, 24f, 18f);
            c.Name = QText(c.Root, "Name", 36, TextAnchor.MiddleLeft, UiStyle.Ink, 20f, 110f, 250f, 46f, true);
            c.Kind = QText(c.Root, "Kind", 24, TextAnchor.MiddleLeft, UiStyle.Ink, 20f, 158f, 240f, 32f);
            c.Desc = QText(c.Root, "Desc", 25, TextAnchor.UpperLeft, UiStyle.Ink, 20f, 204f, 250f, 160f);
            c.Root.gameObject.SetActive(false);
            return c;
        }

        void BuildGhost(Quarter q)
        {
            var go = new GameObject("Ghost", typeof(RectTransform));
            go.transform.SetParent(q.Root, false);
            q.Ghost = (RectTransform)go.transform;
            Apply(q.Ghost, TopLeft(30f, -CardY, 214f, 350f));
            q.GhostPlate = MakeImage(q.Ghost, "Plate", Color.white, Stretch(0f));
            q.GhostPlate.sprite = UiShapes.Card(214, 350, true);
            q.GhostGuard = QImage(q.Ghost, "Guard", UiShapes.GuardBar(238, q.View.Color), Color.white, -12f, 330f, 238f, 44f);
            q.GhostIcon = QImage(q.Ghost, "Icon", null, UiStyle.Ink, 47f, 44f, 120f, 120f);
            q.GhostIcon.preserveAspect = true;
            q.GhostName = QText(q.Ghost, "Name", 36, TextAnchor.MiddleLeft, UiStyle.Ink, 18f, 188f, 184f, 46f, true);
            BestFit(q.GhostName, 24, 36);
            q.GhostText = QText(q.Ghost, "Text", 25, TextAnchor.UpperLeft, UiStyle.Ink, 18f, 238f, 184f, 100f);
            q.Ghost.gameObject.SetActive(false);
        }

        QPort BuildPort(Quarter q, int index)
        {
            var p = new QPort();
            var r = PortRect[index];
            var go = new GameObject("Port" + index, typeof(RectTransform), typeof(CanvasGroup));
            go.transform.SetParent(q.Root, false);
            p.Root = (RectTransform)go.transform;
            Apply(p.Root, TopLeft(r[0], -r[1], r[2], r[3]));
            p.Group = go.GetComponent<CanvasGroup>();
            bool big = index >= 4;
            p.Plate = MakeImage(p.Root, "Plate", Color.white, Stretch(0f));
            p.Icon = QImage(p.Root, "Icon", null, Color.white, big ? 78f : 72f, big ? 30f : 18f, big ? 58f : 48f, big ? 58f : 48f);
            p.Icon.preserveAspect = true;
            p.Name = QText(p.Root, "Name", 28, TextAnchor.MiddleLeft, UiStyle.Ink, big ? 18f : 132f, big ? 94f : 12f, big ? r[2] - 30f : r[2] - 142f, 36f, true);
            BestFit(p.Name, 24, 28);
            p.Small = QText(p.Root, "Small", 24, TextAnchor.MiddleLeft, UiStyle.Ink, big ? 18f : 132f, big ? 114f : 44f, big ? r[2] - 30f : r[2] - 142f, 30f);
            for (int k = 0; k < 3; k++) p.Pips[k] = QImage(p.Root, "Pip" + k, UiShapes.Pip(true), Color.white, 0f, 0f, 24f, 18f);
            return p;
        }

        // ---- per frame -----------------------------------------------------------------------------------------------

        void UpdateQuarters()
        {
            UpdateQuarterBanner();
            int seconds = Mathf.CeilToInt(_round.DraftTimeLeft);
            bool newSecond = seconds != _quarterTimerSig;
            _quarterTimerSig = seconds;
            string timerText = null;
            if (newSecond) timerText = seconds + UiStrings.DraftSecondsSuffix;
            for (int i = 0; i < _quarterViews.Length; i++)
            {
                var q = _quarterViews[i];
                bool visible = _draftViewer < 0 || _draftViewer == q.PlayerId;
                if (q.Root.gameObject.activeSelf != visible) q.Root.gameObject.SetActive(visible);
                if (!visible) continue;
                if (timerText != null) q.Timer.text = timerText;
                if (q.NoteText != null && Time.unscaledTime > q.NoteUntil) { q.NoteText = null; q.Sig = int.MinValue; }
                var draft = _round.GetDraft(q.PlayerId);
                int sig = Signature(q, draft);
                if (sig == q.Sig) continue;
                q.Sig = sig;
                Rebuild(q, draft);
            }
        }

        int Signature(Quarter q, PlayerDraft draft)
        {
            unchecked
            {
                int sig = (int)q.Family + 7;
                sig = sig * 31 + q.Focus;
                sig = sig * 31 + q.Rerolls;
                sig = sig * 31 + (q.NoteText != null ? 1 : 0);
                if (draft == null) return sig;
                sig = sig * 31 + (int)draft.Step;
                sig = sig * 31 + draft.ChosenIndex;
                int n = draft.Offers.Count;
                sig = sig * 31 + n;
                for (int c = 0; c < n; c++) sig = sig * 31 + (draft.Offers[c].Id ?? "").GetHashCode();
                for (int c = 0; c < draft.Cards.Count; c++) sig = sig * 31 + (draft.Cards[c] != null ? draft.Cards[c].GetInstanceID() : 0);
                if (draft.Step == DraftStep.Carrier || draft.Step == DraftStep.SpellSlot)
                {
                    var kit = q.View.Sim.Kit;
                    for (int c = 0; c < QPorts; c++)
                    {
                        sig = sig * 31 + kit.PlacesUsed(PortCarrier[c]);
                        if (Carriers.IsSpell(PortCarrier[c])) { var s = kit.Spell(Carriers.SpellSlot(PortCarrier[c])); sig = sig * 31 + (s != null ? s.id.GetHashCode() : 0); }
                    }
                }
                return sig;
            }
        }

        static bool IsQuestion(DraftStep step) => step == DraftStep.Carrier || step == DraftStep.SpellSlot;

        void Rebuild(Quarter q, PlayerDraft draft)
        {
            var step = draft != null ? draft.Step : DraftStep.Card;
            bool question = draft != null && IsQuestion(step);
            bool chosen = draft != null && (draft.HasChosen && !question);
            // label
            string label = question ? UiStrings.DraftQuestion : chosen || draft == null || draft.Finished ? UiStrings.DraftChosen
                : step == DraftStep.Weapon ? UiStrings.DraftWeapon : step == DraftStep.Spell ? UiStrings.DraftSpell : UiStrings.DraftTitle;
            q.Label.text = label;
            for (int c = 0; c < QCards; c++) q.Cards[c].Root.gameObject.SetActive(false);
            q.Ghost.gameObject.SetActive(false);
            for (int c = 0; c < QPorts; c++) q.Ports[c].Root.gameObject.SetActive(false);

            bool offers = draft != null && !question && !draft.Finished;
            q.RecapLabel.gameObject.SetActive(false);
            q.RecapMain.gameObject.SetActive(false);
            q.RecapIcon.gameObject.SetActive(false);
            if (question) BuildQuestion(q, draft);
            else if (offers && !chosen) BuildOffers(q, draft, step);
            else if (draft != null) BuildRecap(q, draft);

            // bottom line: note, hints or the wait
            bool note = q.NoteText != null && question;
            q.Note.gameObject.SetActive(note);
            if (note) q.Note.text = q.NoteText;
            bool waiting = !question && (chosen || draft == null || draft.Finished);
            q.Waiting.gameObject.SetActive(waiting);
            bool hints = !note && !waiting;
            q.Hint.gameObject.SetActive(hints);
            if (!hints) return;
            if (question)
            {
                var offer = draft.ChosenIndex >= 0 && draft.ChosenIndex < draft.Offers.Count ? draft.Offers[draft.ChosenIndex] : default;
                bool circle = step == DraftStep.SpellSlot || offer.Card == null || (offer.Card.accepts & CarrierMask.Parry) == 0;
                q.Hint.Set(q.Family, new HintItem(circle ? PadKey.BackCircle : PadKey.Back, UiStrings.DraftBack));
            }
            else if (step == DraftStep.Card && q.Rerolls > 0)
                q.Hint.Set(q.Family, new HintItem(PadKey.Pick, UiStrings.DraftTake), new HintItem(PadKey.Reroll, string.Format(UiStrings.DraftRerollFormat, q.Rerolls)));
            else q.Hint.Set(q.Family, new HintItem(PadKey.Pick, UiStrings.DraftTake));
        }

        void BuildOffers(Quarter q, PlayerDraft draft, DraftStep step)
        {
            int n = draft.Offers.Count > 0 ? draft.Offers.Count : draft.Cards.Count;
            n = Mathf.Min(n, QCards);
            float cw = n <= 3 ? 296f : 228f, gap = n <= 3 ? 10f : 8f;
            float startX = (QW - (n * cw + (n - 1) * gap)) * 0.5f;
            bool noFocus = q.Focus < 0; // the keyboard picks with the number keys: every card is lit
            for (int c = 0; c < n; c++)
            {
                var offer = c < draft.Offers.Count ? draft.Offers[c] : default;
                var def = offer.Card ?? (c < draft.Cards.Count ? draft.Cards[c] : null);
                bool isChosen = draft.ChosenIndex == c;
                bool focused = !draft.HasChosen && q.Focus == c;
                bool dim = draft.HasChosen && !isChosen;
                bool lit = isChosen || focused || (noFocus && !draft.HasChosen);
                FillCard(q, q.Cards[c], startX + c * (cw + gap), cw, offer, def, lit, isChosen || focused, dim);
            }
        }

        // One card: picture, name, kind line and description, fitted to its box.
        void FillCard(Quarter q, QCard card, float x, float cw, DraftOffer offer, AugmentationDefinition def, bool lit, bool guard, bool dim)
        {
            string id = offer.Id ?? (def != null ? def.id : null);
            var ink = lit ? UiStyle.Ink : UiStyle.Bone;
            card.Root.gameObject.SetActive(true);
            card.Root.anchoredPosition = new Vector2(x, -CardY);
            card.Root.sizeDelta = new Vector2(cw, CardH);
            card.Group.alpha = dim ? 0.28f : 1f;
            card.Plate.sprite = UiShapes.Card(Mathf.RoundToInt(cw), Mathf.RoundToInt(CardH), lit);
            card.Guard.gameObject.SetActive(guard);
            if (guard)
            {
                card.Guard.sprite = UiShapes.GuardBar(Mathf.RoundToInt(cw + 24f), q.View.Color);
                card.Guard.rectTransform.anchoredPosition = new Vector2(-12f, -(CardH - 26f));
                card.Guard.rectTransform.sizeDelta = new Vector2(cw + 24f, 44f);
            }
            // picture: weapons and spells have their own logos, the other cards a family sign tinted with the ink
            bool weapon = offer.Weapon != null;
            var spellIcon = offer.Spell != null ? SpellIcons.Get(offer.Spell.id, lit) : null;
            card.Icon.sprite = weapon ? UiShapes.Weapon(GlyphOf(offer.Weapon)) : spellIcon != null ? spellIcon : AugmentationIcons.Get(id, def);
            card.Icon.color = weapon || spellIcon != null ? Color.white : ink;
            card.Icon.rectTransform.sizeDelta = new Vector2(92f, 92f);
            card.Icon.rectTransform.anchoredPosition = new Vector2((cw - 92f) * 0.5f, -16f);
            // texts
            _qsb.Clear();
            AugmentationTexts.AppendName(_qsb, id);
            CardText.Apply(card.Name, _qsb.ToString(), cw - 32f, 46f, 36, 22);
            card.Name.rectTransform.sizeDelta = new Vector2(cw - 32f, 46f);
            card.Name.color = ink;
            _qsb.Clear();
            AugmentationTexts.AppendCardDescription(_qsb, id);
            card.Desc.rectTransform.sizeDelta = new Vector2(CardText.DescWidth(cw), CardText.DescHeight(CardH));
            card.Desc.rectTransform.anchoredPosition = new Vector2(20f, -CardText.DescTop);
            CardText.Apply(card.Desc, _qsb.ToString(), CardText.DescWidth(cw), CardText.DescHeight(CardH), CardText.Max, CardText.Min);
            card.Desc.color = ink;
            int pips = weapon || offer.Spell != null ? 0 : PipsOf(def != null ? def.rarity : null);
            for (int p = 0; p < 3; p++)
            {
                card.Pips[p].gameObject.SetActive(pips > 0);
                if (pips == 0) continue;
                card.Pips[p].sprite = UiShapes.Pip(p < pips);
                card.Pips[p].color = ink;
            }
            _qsb.Clear();
            if (weapon) _qsb.Append(UiStrings.KindWeapon);
            else if (offer.Spell != null) _qsb.Append(UiStrings.KindSpell);
            else if (def != null) _qsb.Append(def.transformation ? UiStrings.KindPlace : UiStrings.KindSelf);
            if (def != null && offer.Spell == null && !weapon)
            {
                int owned = OwnedLevel(q.View.Sim, def);
                if (owned > 0) _qsb.Append(UiStrings.RarityLevelSeparator).AppendFormat(UiStrings.LevelFormat, owned + 1);
            }
            card.Kind.text = _qsb.ToString();
            card.Kind.color = ink;
            card.Kind.rectTransform.anchoredPosition = new Vector2(pips > 0 ? 20f + 3 * 28f + 4f : 20f, -158f);
        }

        // A player who has validated keeps what he chose in his quarter: the card and the action it sits on (round cards), or the weapon and
        // the spell (the opening choice).
        void BuildRecap(Quarter q, PlayerDraft draft)
        {
            var kit = q.View.Sim.Kit;
            const float x0 = 26f, w = 296f;
            if (draft.HasChosen)
            {
                var offer = draft.ChosenIndex < draft.Offers.Count ? draft.Offers[draft.ChosenIndex] : default;
                var def = offer.Card ?? (draft.ChosenIndex < draft.Cards.Count ? draft.Cards[draft.ChosenIndex] : null);
                FillCard(q, q.Cards[0], x0, w, offer, def, true, true, false);
                q.RecapLabel.gameObject.SetActive(true);
                q.RecapMain.gameObject.SetActive(true);
                q.RecapIcon.gameObject.SetActive(true);
                string on, main = null;
                Sprite icon = null;
                var colour = Color.white;
                if (offer.Spell != null)
                {
                    on = UiStrings.RecapSpell;
                    for (int slot = 0; slot < Carriers.SpellSlots; slot++)
                        if (kit.Spell(slot) == offer.Spell) { main = KeyCaps.Name(q.Family, SpellKey(slot)); icon = SpellIcons.Get(offer.Spell.id, false); }
                }
                else if (def != null && def.transformation)
                {
                    on = UiStrings.RecapOn;
                    for (int c = 1; c < Carriers.Count && main == null; c++)
                    {
                        var carrier = (Carrier)c;
                        if (kit.Loadout(carrier)?.Find(def) == null) continue;
                        main = CarrierName(kit, carrier, q.Family, out icon, out colour);
                    }
                }
                else { on = UiStrings.RecapSelf; main = def != null ? UiStrings.KindSelf : null; }
                q.RecapLabel.text = on;
                q.RecapMain.text = main ?? "";
                q.RecapIcon.gameObject.SetActive(icon != null);
                q.RecapIcon.sprite = icon;
                q.RecapIcon.color = colour;
                return;
            }
            if (kit.Weapon == null) return;
            FillCard(q, q.Cards[0], x0, w, new DraftOffer(kit.Weapon), null, true, true, false);
            for (int slot = 0; slot < Carriers.SpellSlots; slot++)
            {
                if (kit.Spell(slot) == null) continue;
                FillCard(q, q.Cards[1], x0 + w + 10f, w, new DraftOffer(kit.Spell(slot)), null, true, true, false);
                break;
            }
        }

        static PadKey SpellKey(int slot) => slot == 0 ? PadKey.L1 : slot == 1 ? PadKey.R1 : slot == 2 ? PadKey.L2 : PadKey.R2;

        // The name of an action ("Frappe", "Dash", "Parade", or the spell it holds) with its picture.
        static string CarrierName(PlayerKit kit, Carrier carrier, InputFamily family, out Sprite icon, out Color colour)
        {
            colour = Color.white;
            if (carrier == Carrier.Strike) { icon = UiShapes.Weapon(kit.Weapon != null ? GlyphOf(kit.Weapon) : UiShapes.WeaponGlyph.Light); return UiStrings.ActionStrike; }
            if (carrier == Carrier.Dash) { icon = UiShapes.ActionIcon(false); colour = UiStyle.Bone; return UiStrings.ActionDash; }
            if (carrier == Carrier.Parry) { icon = UiShapes.ActionIcon(true); colour = UiStyle.Bone; return UiStrings.ActionParry; }
            var spell = kit.Spell(Carriers.SpellSlot(carrier));
            icon = spell != null ? SpellIcons.Get(spell.id, false) : null;
            var sb = new StringBuilder();
            if (spell != null) AugmentationTexts.AppendName(sb, spell.id);
            return sb.Length > 0 ? sb.ToString() : KeyCaps.Name(family, SpellKey(Carriers.SpellSlot(carrier)));
        }

        static UiShapes.WeaponGlyph GlyphOf(WeaponDefinition w)
        {
            string id = w.id ?? "";
            if (w.kind == WeaponKind.Bow) return UiShapes.WeaponGlyph.Bow;
            if (w.kind == WeaponKind.Crossbow) return UiShapes.WeaponGlyph.Crossbow;
            if (w.kind == WeaponKind.Disc) return UiShapes.WeaponGlyph.Disc;
            if (id.Contains("DAGGER")) return UiShapes.WeaponGlyph.Dagger;
            if (id.Contains("SPEAR")) return UiShapes.WeaponGlyph.Spear;
            if (id.Contains("HEAVY")) return UiShapes.WeaponGlyph.Heavy;
            return UiShapes.WeaponGlyph.Light;
        }

        // One to three pips: silver, gold, prismatic (and fusion). The colour of the frame is gone, the number says it.
        static int PipsOf(RarityDefinition rarity)
        {
            if (rarity == null) return 1;
            if (rarity.animatedFrame || rarity.requiresFusionParents) return 3;
            string id = rarity.id ?? "";
            if (id.IndexOf("PRISM", System.StringComparison.OrdinalIgnoreCase) >= 0) return 3;
            if (id.IndexOf("GOLD", System.StringComparison.OrdinalIgnoreCase) >= 0) return 2;
            return 1;
        }

        void BuildQuestion(Quarter q, PlayerDraft draft)
        {
            var kit = q.View.Sim.Kit;
            var offer = draft.ChosenIndex >= 0 && draft.ChosenIndex < draft.Offers.Count ? draft.Offers[draft.ChosenIndex] : default;
            bool spellStep = draft.Step == DraftStep.SpellSlot;
            string id = offer.Id;
            q.Ghost.gameObject.SetActive(true);
            var ghostSpell = offer.Spell != null ? SpellIcons.Get(offer.Spell.id, true) : null;
            q.GhostIcon.sprite = ghostSpell != null ? ghostSpell : AugmentationIcons.Get(id, offer.Card);
            q.GhostIcon.color = ghostSpell != null ? Color.white : UiStyle.Ink;
            _qsb.Clear();
            AugmentationTexts.AppendName(_qsb, id);
            q.GhostName.text = _qsb.ToString();
            q.GhostText.text = spellStep ? UiStrings.QuestionSpell : UiStrings.QuestionCard;
            for (int i = 0; i < QPorts; i++)
            {
                var carrier = PortCarrier[i];
                bool spell = Carriers.IsSpell(carrier);
                var port = q.Ports[i];
                if (spellStep && !spell) continue;
                port.Root.gameObject.SetActive(true);
                bool ok = spellStep || kit.CanPlace(offer.Card, carrier);
                var held = spell ? kit.Spell(Carriers.SpellSlot(carrier)) : null;
                bool big = i >= 4;
                var ink = ok ? UiStyle.Ink : UiStyle.Bone;
                port.Group.alpha = ok ? 1f : 0.4f;
                port.Plate.sprite = UiShapes.Port(Mathf.RoundToInt(PortRect[i][2]), Mathf.RoundToInt(PortRect[i][3]), ok);
                if (port.CapFamily != q.Family)
                {
                    if (port.Cap != null) Destroy(port.Cap.gameObject);
                    port.Cap = KeyCaps.Build(port.Root, q.Family, PortKey[i], 44f, out _);
                    port.Cap.anchoredPosition = new Vector2(big ? 14f : 16f, big ? -56f : -42f);
                    port.CapFamily = q.Family;
                }
                // picture
                Sprite icon = null;
                Color iconColor = ink;
                if (carrier == Carrier.Strike) { icon = UiShapes.Weapon(kit.Weapon != null ? GlyphOf(kit.Weapon) : UiShapes.WeaponGlyph.Light); iconColor = Color.white; }
                else if (carrier == Carrier.Dash) icon = UiShapes.ActionIcon(false);
                else if (carrier == Carrier.Parry) icon = UiShapes.ActionIcon(true);
                else if (held != null)
                {
                    icon = SpellIcons.Get(held.id, ok);
                    if (icon != null) iconColor = Color.white; else icon = AugmentationIcons.Get(held.id);
                }
                port.Icon.gameObject.SetActive(icon != null);
                port.Icon.sprite = icon;
                port.Icon.color = iconColor;
                // texts
                _qsb.Clear();
                if (carrier == Carrier.Strike) _qsb.Append(UiStrings.ActionStrike);
                else if (carrier == Carrier.Dash) _qsb.Append(UiStrings.ActionDash);
                else if (carrier == Carrier.Parry) _qsb.Append(UiStrings.ActionParry);
                else if (held != null) AugmentationTexts.AppendName(_qsb, held.id);
                else _qsb.Append(UiStrings.PortEmpty);
                port.Name.text = _qsb.ToString();
                port.Name.color = ink;
                int places = Carriers.Places(carrier), used = kit.PlacesUsed(carrier);
                bool noSpell = spell && held == null;
                bool full = !spellStep && !noSpell && used >= places;
                port.Small.text = spellStep || noSpell ? "" : full ? UiStrings.PortFull : "";
                port.Small.color = ink;
                float pipX = big ? (PortRect[i][2] - 3 * 28f - 6f) : 132f + (port.Small.text.Length > 0 ? port.Small.preferredWidth + 12f : 0f);
                float pipY = big ? 118f : 48f;
                for (int p = 0; p < 3; p++)
                {
                    bool show = !spellStep && !noSpell && p < places;
                    port.Pips[p].gameObject.SetActive(show);
                    if (!show) continue;
                    port.Pips[p].sprite = UiShapes.Pip(p < used);
                    port.Pips[p].color = ink;
                    port.Pips[p].rectTransform.anchoredPosition = new Vector2(pipX + p * 28f, -pipY);
                }
            }
        }

        // ---- calls from the host --------------------------------------------------------------------------------------

        Quarter FindQuarter(int playerId)
        {
            if (_quarterViews == null) return null;
            for (int i = 0; i < _quarterViews.Length; i++) if (_quarterViews[i].PlayerId == playerId) return _quarterViews[i];
            return null;
        }

        /// <summary>
        /// Who sees the draft: -1 = every player (local: 4 quarters of the screen); a player id = only that player, centred (online: each client
        /// shows only its own offer). Display only, no network here.
        /// </summary>
        public void SetDraftViewer(int playerId)
        {
            if (_quarterViews == null || _draftViewer == playerId) return;
            _draftViewer = playerId;
            for (int i = 0; i < _quarterViews.Length; i++)
            {
                var q = _quarterViews[i];
                var c = QuarterCentre(i, _quarterViews.Length, playerId >= 0);
                q.Root.anchoredPosition = c;
                q.Sig = int.MinValue;
            }
        }

        /// <summary>Highlights the card a player is aiming at (not yet confirmed); -1 clears it.</summary>
        public void SetDraftFocus(int playerId, int cardIndex)
        {
            var q = FindQuarter(playerId);
            if (q == null || q.Focus == cardIndex) return;
            q.Focus = cardIndex;
        }

        /// <summary>The device of a player decides the keys shown in the quarter: PlayStation shapes, Xbox letters or keyboard names.</summary>
        public void SetPlayerFamily(int playerId, InputFamily family)
        {
            var q = FindQuarter(playerId);
            if (q == null || q.Family == family) return;
            q.Family = family;
            for (int i = 0; i < QPorts; i++) q.Ports[i].CapFamily = (InputFamily)(-1);
        }

        /// <summary>"Relancer (n)" in the hints of a player.</summary>
        public void SetRerolls(int playerId, int count)
        {
            var q = FindQuarter(playerId);
            if (q == null) return;
            q.Rerolls = count;
        }

        /// <summary>A press that "Sur quoi ?" refused: only the reason for the action that was pressed (empty place, wrong kind of spell, full, or the card's own note).</summary>
        public void ShowRefusal(int playerId, Carrier carrier)
        {
            var q = FindQuarter(playerId);
            var draft = _round?.GetDraft(playerId);
            if (q == null || draft == null || !IsQuestion(draft.Step)) return;
            var offer = draft.ChosenIndex >= 0 && draft.ChosenIndex < draft.Offers.Count ? draft.Offers[draft.ChosenIndex] : default;
            q.NoteText = RefusalText(q.View.Sim.Kit, offer.Card, carrier);
            q.NoteUntil = Time.unscaledTime + 3.5f;
            q.Sig = int.MinValue;
        }

        static string RefusalText(PlayerKit kit, AugmentationDefinition card, Carrier carrier)
        {
            if (card == null) return UiStrings.NoteRefused;
            if ((card.accepts & Carriers.MaskOf(carrier)) == 0)
                return !string.IsNullOrEmpty(card.refusalNote) ? card.refusalNote : UiStrings.NoteRefused;
            if (Carriers.IsSpell(carrier))
            {
                var spell = kit.Spell(Carriers.SpellSlot(carrier));
                if (spell == null) return UiStrings.PortEmpty;
                if (((int)spell.form & card.spellForms) == 0)
                {
                    var sb = new StringBuilder();
                    AugmentationTexts.AppendName(sb, spell.id);
                    return string.Format(UiStrings.NoteFormFormat, sb.ToString(), FormNames(card.spellForms));
                }
            }
            var owned = kit.Loadout(carrier)?.Find(card);
            if (owned != null && owned.IsMaxLevel) return UiStrings.NoteMaxLevel;
            return UiStrings.NoteFull;
        }

        // "projectile, zone": the kinds of spell a card accepts.
        static string FormNames(int forms)
        {
            var sb = new StringBuilder();
            void Add(SpellForm f, string name)
            {
                if ((forms & (int)f) == 0) return;
                if (sb.Length > 0) sb.Append(", ");
                sb.Append(name);
            }
            Add(SpellForm.Projectile, "projectile"); Add(SpellForm.Orb, "orbe"); Add(SpellForm.Burst, "explosion"); Add(SpellForm.Area, "cône ou cercle");
            Add(SpellForm.Zone, "zone"); Add(SpellForm.Wall, "mur"); Add(SpellForm.Well, "puits"); Add(SpellForm.Double, "doublure");
            return sb.ToString();
        }

        // ---- the banner of a draft ("Bonus : relance offerte !"): in the quarter of the player it is for, never over a header ----------------

        float _quarterBannerUntil;
        bool _quarterBannerPrismatic;

        void ShowQuarterBanner(string text, bool prismatic, int playerId)
        {
            _quarterBannerUntil = Time.unscaledTime + BannerDuration;
            _quarterBannerPrismatic = prismatic;
            for (int i = 0; i < _quarterViews.Length; i++)
            {
                var q = _quarterViews[i];
                bool mine = playerId < 0 || q.PlayerId == playerId;
                q.Banner.gameObject.SetActive(mine);
                if (!mine) continue;
                q.Banner.text = text ?? "";
                q.Banner.color = UiStyle.Bone;
            }
        }

        void UpdateQuarterBanner()
        {
            if (_quarterBannerUntil <= 0f) return;
            bool over = Time.unscaledTime > _quarterBannerUntil;
            for (int i = 0; i < _quarterViews.Length; i++)
            {
                var banner = _quarterViews[i].Banner;
                if (!banner.gameObject.activeSelf) continue;
                if (over) banner.gameObject.SetActive(false);
                else if (_quarterBannerPrismatic) banner.color = Color.HSVToRGB(Mathf.Repeat(Time.unscaledTime * 0.5f, 1f), 0.5f, 1f);
            }
            if (over) _quarterBannerUntil = 0f;
        }

        /// <summary>Text of the refusal a player sees now (tests); null when none.</summary>
        public string RefusalNoteOf(int playerId) => FindQuarter(playerId)?.NoteText;
    }
}
