using CanapRena.Core;
using CanapRena.Core.Augmentations;
using UnityEngine;
using UnityEngine.UI;

namespace CanapRena.UI
{
    /// <summary>The crown vote of "La lame": a night screen, four standing-blade cards in the centre, one small tab per voter under the card they aim at.</summary>
    public sealed partial class MatchHud
    {
        const int VoteSlots = UiStyle.VoteSlots;
        const float VoteCardW = 300f, VoteCardH = 410f, VoteGap = 22f, VoteTop = 290f, TieDuration = 1f, TieStep = 0.1f;

        sealed class CardView
        {
            public Image Card, Icon;
            public Text Label, Kind, Desc;
            public bool Lit, Dim;
        }

        GameObject _votePanel;
        Text _voteTitle, _voteTimer, _voteSub;
        readonly CardView[] _voteCards = new CardView[VoteSlots];
        readonly bool[] _voteIsMalus = new bool[VoteSlots];
        readonly bool[] _voteHasIcon = new bool[VoteSlots];
        int _voteCardCount, _voteHighlight = -1, _voteResult = -1, _voteTimerSig = int.MinValue;
        bool _voteTie;
        float _voteResultTime;

        static float VoteX(int c, int count) => (UiStyle.ReferenceResolution.x - (count * VoteCardW + (count - 1) * VoteGap)) * 0.5f + c * (VoteCardW + VoteGap);

        void BuildVote(int n)
        {
            _votePanel = MakeImage(transform, "VotePanel", UiStyle.Night, Stretch(0f)).gameObject;
            var panel = (RectTransform)_votePanel.transform;
            _voteTitle = MakeText(panel, "Title", 84, TextAnchor.UpperLeft, UiStyle.Bone, TopLeft(96f, -48f, 1400f, 110f));
            _voteTitle.font = UiStyle.TitleFont;
            _voteTitle.fontStyle = UiStyle.TitleStyle;
            _voteTimer = MakeText(panel, "Timer", 64, TextAnchor.UpperRight, UiStyle.Bone, TopLeft(1920f - 96f - 240f, -56f, 240f, 90f));
            _voteTimer.font = UiStyle.TitleFont;
            _voteTimer.fontStyle = UiStyle.TitleStyle;
            _voteSub = MakeText(panel, "Subtitle", 32, TextAnchor.UpperLeft, UiStyle.TextDim, TopLeft(98f, -160f, 1400f, 44f));
            _voteSub.text = UiStrings.VoteTitle;
            for (int c = 0; c < VoteSlots; c++)
            {
                var cv = new CardView();
                cv.Card = MakeImage(panel, "VoteCard" + c, Color.white, TopLeft(0f, -VoteTop, VoteCardW, VoteCardH));
                cv.Icon = MakeImage(cv.Card.transform, "Icon", Color.white, TopLeft((VoteCardW - 110f) * 0.5f, -34f, 110f, 110f));
                cv.Icon.preserveAspect = true;
                cv.Label = MakeText(cv.Card.transform, "Label", 38, TextAnchor.MiddleLeft, UiStyle.Ink, TopLeft(22f, -170f, VoteCardW - 44f, 46f));
                cv.Label.font = UiStyle.TitleFont;
                cv.Label.fontStyle = UiStyle.TitleStyle;
                BestFit(cv.Label, 24, 38);
                cv.Kind = MakeText(cv.Card.transform, "Kind", 24, TextAnchor.MiddleLeft, UiStyle.Ink, TopLeft(22f, -218f, VoteCardW - 44f, 32f));
                cv.Desc = MakeText(cv.Card.transform, "Desc", 25, TextAnchor.UpperLeft, UiStyle.Ink, TopLeft(22f, -256f, VoteCardW - 44f, VoteCardH - 256f - 30f));
                BestFit(cv.Desc, 22, 25);
                _voteCards[c] = cv;
            }
            for (int i = 0; i < n; i++)
            {
                var v = _views[i];
                v.Chip = MakeImage(panel, "Cursor" + i, Color.white, TopLeft(0f, -(VoteTop + VoteCardH + 22f), 64f, 44f));
                v.Chip.sprite = UiShapes.Tab(64, 44);
                v.Chip.color = v.Color;
                var label = MakeText(v.Chip.transform, "Num", 30, TextAnchor.MiddleCenter, UiStyle.Ink, Stretch(0f));
                label.font = UiStyle.TitleFont;
                label.fontStyle = UiStyle.TitleStyle;
                label.text = (v.Sim.Id + 1).ToString();
                v.Chip.gameObject.SetActive(false);
            }
            _votePanel.SetActive(false);
        }

        void UpdateVote()
        {
            int seconds = Mathf.CeilToInt(Mathf.Max(0f, _round.VoteTimeLeft));
            if (seconds != _voteTimerSig)
            {
                _voteTimerSig = seconds;
                _voteTimer.text = seconds + UiStrings.DraftSecondsSuffix;
            }
            if (_voteResult < 0) return;
            _voteResultTime += Time.unscaledDeltaTime;
            int target = _voteResult;
            if (_voteTie && _voteResultTime < TieDuration)
            {
                // the highlight jumps from card to card and lands on the result at the end of TieDuration
                int steps = Mathf.RoundToInt(TieDuration / TieStep);
                int step = Mathf.Min(steps, Mathf.FloorToInt(_voteResultTime / TieStep));
                target = (((_voteResult - steps + step) % _voteCardCount) + _voteCardCount) % _voteCardCount;
            }
            if (target != _voteHighlight) { _voteHighlight = target; RefreshVoteCards(); }
        }

        // Nobody picked yet: every card is lit. Once the result is known the winner stays lit and the others go dark.
        void RefreshVoteCards()
        {
            for (int c = 0; c < _voteCardCount; c++)
            {
                var cv = _voteCards[c];
                bool lit = _voteHighlight < 0 || c == _voteHighlight;
                cv.Lit = lit;
                cv.Card.sprite = UiShapes.Card((int)VoteCardW, (int)VoteCardH, lit);
                var ink = lit ? UiStyle.Ink : UiStyle.Bone;
                cv.Label.color = _voteIsMalus[c] ? (lit ? UiStyle.MalusColor : new Color(1f, 0.55f, 0.5f)) : ink;
                cv.Kind.color = ink;
                cv.Desc.color = ink;
                cv.Icon.color = lit ? Color.white : new Color(1f, 1f, 1f, 0.55f);
            }
        }

        /// <summary>Opens the vote: 4 common cards (augmentations of the crowned player or maluses). Resets cursors and result.</summary>
        public void SetVoteCards(int crownedId, string[] augmentationIds, bool[] isMalus)
        {
            if (_views == null || augmentationIds == null) return;
            if (_registry == null) _registry = AugmentationRegistry.Discover();
            _voteCardCount = Mathf.Min(augmentationIds.Length, VoteSlots);
            _voteHighlight = _voteResult = -1;
            _voteTie = false;
            _voteTimerSig = int.MinValue;
            for (int i = 0; i < _views.Length; i++) { _views[i].ChipCard = -1; _views[i].Chip.gameObject.SetActive(false); }

            var crowned = FindView(crownedId);
            _sb.Clear().AppendFormat(UiStrings.CrownedFormat, crowned != null ? crowned.Name : PlayerPalette.Name(crownedId));
            _voteTitle.text = _sb.ToString();

            for (int c = 0; c < VoteSlots; c++)
            {
                var cv = _voteCards[c];
                bool has = c < _voteCardCount;
                cv.Card.gameObject.SetActive(has);
                if (!has) continue;
                cv.Card.rectTransform.anchoredPosition = new Vector2(VoteX(c, _voteCardCount), -VoteTop);
                string id = augmentationIds[c];
                bool malus = isMalus != null && c < isMalus.Length && isMalus[c];
                _voteIsMalus[c] = malus;
                AugmentationDefinition def = null;
                if (_registry.TryGet(id, out var d)) def = d;
                _sb.Clear();
                AugmentationTexts.AppendName(_sb, id);
                cv.Label.text = _sb.ToString();
                cv.Icon.sprite = AugmentationIcons.Get(id, def);
                _sb.Clear();
                if (malus) _sb.Append(UiStrings.VoteKindMalus);
                else AugmentationTexts.AppendRarityName(_sb, def != null ? def.rarity : null);
                cv.Kind.text = _sb.ToString();
                _sb.Clear();
                AugmentationTexts.AppendDescription(_sb, id);
                cv.Desc.text = _sb.ToString();
            }
            RefreshVoteCards();
            _votePanel.SetActive(true);
        }

        /// <summary>Puts the tab of <paramref name="voterId"/> under card <paramref name="cardIndex"/> (-1 = no vote).</summary>
        public void SetVoteCursor(int voterId, int cardIndex)
        {
            var v = FindView(voterId);
            if (v == null || v.Chip == null || v.ChipCard == cardIndex) return;
            v.ChipCard = cardIndex;
            bool show = cardIndex >= 0 && cardIndex < VoteSlots;
            v.Chip.gameObject.SetActive(show);
            if (!show) return;
            int slot = System.Array.IndexOf(_views, v);
            float x = VoteX(cardIndex, Mathf.Max(1, _voteCardCount)) + slot * 70f;
            v.Chip.rectTransform.anchoredPosition = new Vector2(x, -(VoteTop + VoteCardH + 22f));
        }

        /// <summary>Shows the winning card; on a tie the highlight jumps from card to card for 1 s before landing on it.</summary>
        public void ShowVoteResult(int cardIndex, bool wasTie)
        {
            if (cardIndex < 0 || cardIndex >= _voteCardCount) return;
            _voteResult = cardIndex;
            _voteTie = wasTie;
            _voteResultTime = 0f;
            if (!wasTie) { _voteHighlight = cardIndex; RefreshVoteCards(); }
        }

        public void HideVote()
        {
            if (_votePanel == null) return;
            _votePanel.SetActive(false);
            _voteResult = _voteHighlight = -1;
        }
    }
}
