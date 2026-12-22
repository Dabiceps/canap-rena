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
            public Text TabNumber, Name, Label, Timer, Waiting, Note;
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
            for (int p = 0; p < 3; p++) c.Pips[p] = QImage(c.Root, "Pip" + p, UiShapes.Pip(true), Color.white, 20f + p * 28f, 187f, 24f, 18f);
            c.Name = QText(c.Root, "Name", 36, TextAnchor.MiddleLeft, UiStyle.Ink, 20f, 130f, 250f, 46f, true);
            BestFit(c.Name, 26, 36);
            c.Kind = QText(c.Root, "Kind", 24, TextAnchor.MiddleLeft, UiStyle.Ink, 20f, 180f, 240f, 32f);
            c.Desc = QText(c.Root, "Desc", 25, TextAnchor.UpperLeft, UiStyle.Ink, 20f, 218f, 250f, 128f);
            BestFit(c.Desc, 24, 25);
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
            if (question) BuildQuestion(q, draft);
            else if (offers) BuildOffers(q, draft, step);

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
            float cw = n <= 3 ? 296f : 224f, gap = n <= 3 ? 10f : 8f;
            float startX = (QW - (n * cw + (n - 1) * gap)) * 0.5f;
            bool noFocus = q.Focus < 0; // the keyboard picks with the number keys: every card is lit
            for (int c = 0; c < n; c++)
            {
                var card = q.Cards[c];
                var offer = c < draft.Offers.Count ? draft.Offers[c] : default;
                var def = offer.Card ?? (c < draft.Cards.Count ? draft.Cards[c] : null);
                string id = offer.Id ?? (def != null ? def.id : null);
                bool isChosen = draft.ChosenIndex == c;
                bool focused = !draft.HasChosen && q.Focus == c;
                bool dim = draft.HasChosen && !isChosen;
                bool lit = isChosen || focused || (noFocus && !draft.HasChosen);
                var ink = lit ? UiStyle.Ink : UiStyle.Bone;
                card.Root.gameObject.SetActive(true);
                card.Root.anchoredPosition = new Vector2(startX + c * (cw + gap), -CardY);
                card.Root.sizeDelta = new Vector2(cw, CardH);
                card.Group.alpha = dim ? 0.28f : 1f;
                card.Plate.sprite = UiShapes.Card(Mathf.RoundToInt(cw), Mathf.RoundToInt(CardH), lit);
                bool guard = isChosen || focused;
                card.Guard.gameObject.SetActive(guard);
                if (guard)
                {
                    card.Guard.sprite = UiShapes.GuardBar(Mathf.RoundToInt(cw + 24f), q.View.Color);
                    card.Guard.rectTransform.anchoredPosition = new Vector2(-12f, -(CardH - 26f));
                    card.Guard.rectTransform.sizeDelta = new Vector2(cw + 24f, 44f);
                }
                // picture
                bool weapon = offer.Weapon != null;
                card.Icon.sprite = weapon ? UiShapes.Weapon(GlyphOf(offer.Weapon)) : AugmentationIcons.Get(id, def);
                card.Icon.color = weapon ? Color.white : ink;
                card.Icon.rectTransform.sizeDelta = new Vector2(100f, 100f);
                card.Icon.rectTransform.anchoredPosition = new Vector2((cw - 100f) * 0.5f, -26f);
                // texts
                _qsb.Clear();
                AugmentationTexts.AppendName(_qsb, id);
                card.Name.text = _qsb.ToString();
                card.Name.rectTransform.sizeDelta = new Vector2(cw - 32f, 46f);
                card.Name.color = ink;
                _qsb.Clear();
                AugmentationTexts.AppendDescription(_qsb, id);
                card.Desc.text = _qsb.ToString();
                card.Desc.rectTransform.sizeDelta = new Vector2(cw - 34f, CardH - 218f - 46f);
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
                card.Kind.rectTransform.anchoredPosition = new Vector2(pips > 0 ? 20f + 3 * 28f + 4f : 20f, -180f);
            }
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
            q.GhostIcon.sprite = AugmentationIcons.Get(id, offer.Card);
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
                else if (held != null) icon = AugmentationIcons.Get(held.id);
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
                port.Small.text = spellStep ? "" : noSpell ? UiStrings.PortNoSpell : full ? UiStrings.PortFull : "";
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

        /// <summary>A press that "Sur quoi ?" refused: the place is full, or the card says why this action does not take it (refusalNote).</summary>
        public void ShowRefusal(int playerId, Carrier carrier)
        {
            var q = FindQuarter(playerId);
            var draft = _round?.GetDraft(playerId);
            if (q == null || draft == null || !IsQuestion(draft.Step)) return;
            var offer = draft.ChosenIndex >= 0 && draft.ChosenIndex < draft.Offers.Count ? draft.Offers[draft.ChosenIndex] : default;
            var kit = q.View.Sim.Kit;
            string text;
            if (offer.Card != null && (offer.Card.accepts & Carriers.MaskOf(carrier)) != 0 && kit.PlacesUsed(carrier) >= Carriers.Places(carrier)) text = UiStrings.NoteFull;
            else if (offer.Card != null && !string.IsNullOrEmpty(offer.Card.refusalNote)) text = offer.Card.refusalNote;
            else text = UiStrings.NoteRefused;
            q.NoteText = text;
            q.NoteUntil = Time.unscaledTime + 3.5f;
            q.Sig = int.MinValue;
        }

        /// <summary>Text of the refusal a player sees now (tests); null when none.</summary>
        public string RefusalNoteOf(int playerId) => FindQuarter(playerId)?.NoteText;
    }
}
