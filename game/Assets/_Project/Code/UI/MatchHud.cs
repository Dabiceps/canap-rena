using System.Linq;
using System.Text;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace CanapRena.UI
{
    /// <summary>
    /// In-match uGUI built in code (no asset, built-in font): minimal HUD (phase/round, score and owned augmentations
    /// per player), draft cards (one row of 3 per player, coloured by player and rarity) and the end-of-match panel.
    /// Texts are rewritten only when a signature changes, so a steady frame allocates nothing.
    /// The host (MatchHost) owns the input: this class only shows state.
    /// </summary>
    public sealed class MatchHud : MonoBehaviour
    {
        const int CardsPerRow = UiStyle.DraftCards, VoteSlots = UiStyle.VoteSlots;
        const float Margin = UiStyle.VotePad, VoteCardWidth = UiStyle.VoteCardWidth, VoteCardHeight = UiStyle.VoteCardHeight, VoteCardGap = UiStyle.VoteCardGap;
        const float TieDuration = 1f, TieStep = 0.1f, BannerDuration = 1.5f;

        sealed class CardView
        {
            public Image Border, Background, Icon;
            public Text Label, Rarity, Desc, Number;
            public RarityDefinition FrameRarity; // animated frames are recoloured per frame
            public bool Dimmed, Lit;
        }

        sealed class PlayerView
        {
            public PlayerSimulation Sim;
            public Color Color;
            public string Name;
            public Text Score, Loadout, DraftHeader, DraftTimer, CrownText, MalusText, RerollText, KitText, SpellsText;
            public RectTransform Quad;
            public bool QuadVisible = true;
            public Image VoteCursor;
            public int VoteCursorCard = -1;
            public int Rerolls = -1;
            public CardView[] Cards = new CardView[CardsPerRow];
            public int ScoreSig = int.MinValue, LoadoutSig = int.MinValue, DraftSig = int.MinValue;
            public int Focus = -1;
        }

        RoundController _round;
        PlayerView[] _views;
        int _keyboardPlayerId = -1;
        int _draftViewer = -1;
        GameObject _top;
        Text _header, _endTitle, _endScore, _endHint;
        GameObject _draftPanel, _endPanel, _votePanel;
        Text _voteTitle, _voteTimer, _banner, _podium;
        readonly CardView[] _voteCards = new CardView[VoteSlots];
        readonly bool[] _voteIsMalus = new bool[VoteSlots];
        int _voteCardCount, _voteHighlight = -1, _voteResult = -1, _voteTimerSig = int.MinValue;
        bool _voteTie, _podiumShown;
        float _voteResultTime, _bannerTimeLeft;
        bool _bannerPrismatic;
        AugmentationRegistry _registry;
        int _headerSig = int.MinValue, _timerSig = int.MinValue, _endSig = int.MinValue;
        readonly StringBuilder _sb = new StringBuilder(128);

        /// <summary>Creates the HUD under <paramref name="parent"/> (destroyed with it). Players are the simulations of the match, in display order.</summary>
        public static MatchHud Create(Transform parent, RoundController round, PlayerSimulation[] players, int keyboardPlayerId)
        {
            var go = new GameObject("MatchHud", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var hud = go.AddComponent<MatchHud>();
            hud.Build(round, players, keyboardPlayerId);
            return hud;
        }

        void Build(RoundController round, PlayerSimulation[] players, int keyboardPlayerId)
        {
            _round = round;
            _keyboardPlayerId = keyboardPlayerId;

            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = UiStyle.ReferenceResolution;
            scaler.matchWidthOrHeight = 0.5f;

            int n = 0;
            for (int i = 0; i < players.Length; i++) if (players[i] != null) n++;
            _views = new PlayerView[n];
            for (int i = 0, v = 0; i < players.Length; i++)
            {
                if (players[i] == null) continue;
                _views[v++] = new PlayerView
                {
                    Sim = players[i],
                    Color = PlayerPalette.Get(players[i].Id),
                    Name = PlayerPalette.Name(players[i].Id),
                };
            }

            BuildHud(n);
            PlayerMarkers.Create(canvas, players.Where(p => p != null).ToArray());
            BuildDraft(n);
            BuildVote(n);
            BuildEnd();
            _banner = MakeText(transform, "Banner", UiStyle.SizeBanner, TextAnchor.MiddleCenter, UiStyle.Text, Centered(1400f, 100f));
            _banner.rectTransform.anchoredPosition = new Vector2(0f, UiStyle.BannerY); // top strip: the draft quarters leave it free
            _banner.gameObject.SetActive(false);
        }

        // ---- construction --------------------------------------------------------------------------------------

        void BuildHud(int n)
        {
            var top = new GameObject("Top", typeof(RectTransform));
            top.transform.SetParent(transform, false);
            Apply((RectTransform)top.transform, Stretch(0f));
            _top = top;
            var root = (RectTransform)top.transform;
            MakeImage(root, "HeaderBack", UiStyle.ScoreBack, TopLeft(UiStyle.ReferenceResolution.x * 0.5f - 230f, -6f, 460f, 42f));
            _header = MakeText(root, "Header", UiStyle.SizeHeader, TextAnchor.UpperCenter, UiStyle.TextDim, TopLeft(UiStyle.ReferenceResolution.x * 0.5f - 400f, -10f, 800f, 44f));
            for (int i = 0; i < n; i++)
            {
                var v = _views[i];
                float x = UiStyle.ReferenceResolution.x * 0.5f - n * UiStyle.ScoreSpacing * 0.5f + i * UiStyle.ScoreSpacing;
                MakeImage(root, "ScoreBack" + i, UiStyle.ScoreBack, TopLeft(x + (UiStyle.ScoreSpacing - UiStyle.ScoreBackWidth) * 0.5f, UiStyle.ScoreTop + 2f, UiStyle.ScoreBackWidth, UiStyle.ScoreBackHeight));
                v.Score = MakeText(root, "Score" + i, UiStyle.SizeScore, TextAnchor.UpperCenter, v.Color, TopLeft(x, UiStyle.ScoreTop, UiStyle.ScoreSpacing, 50f));
                v.CrownText = MakeText(root, "Crown" + i, UiStyle.SizeSmall, TextAnchor.UpperCenter, UiStyle.CrownColor, TopLeft(x, UiStyle.ScoreTop - 46f, UiStyle.ScoreSpacing, 30f));
                v.CrownText.text = UiStrings.CrownMarker;
                v.CrownText.gameObject.AddComponent<Outline>().effectColor = UiStyle.ScoreBack;
                v.CrownText.gameObject.SetActive(false);
                v.MalusText = MakeText(root, "Malus" + i, UiStyle.SizeSmall, TextAnchor.UpperCenter, UiStyle.MalusColor, TopLeft(x, UiStyle.ScoreTop - 76f, UiStyle.ScoreSpacing, 60f));
                v.MalusText.gameObject.AddComponent<Outline>().effectColor = UiStyle.ScoreBack;
                // provisional: the weapon and the spells of a player with their button and cooldown, along the bottom of the screen
                float colW = UiStyle.ReferenceResolution.x / n, bx = i * colW + 14f, by = -(UiStyle.ReferenceResolution.y - 150f);
                MakeImage(root, "SpellsBack" + i, UiStyle.ScoreBack, TopLeft(bx - 6f, by + 4f, colW - 16f, 146f));
                v.SpellsText = MakeText(root, "Spells" + i, UiStyle.SizeSmall, TextAnchor.UpperLeft, v.Color, TopLeft(bx, by, colW - 28f, 140f));
                v.SpellsText.gameObject.AddComponent<Outline>().effectColor = UiStyle.ScoreBack;
            }
        }

        // Quarter of the screen of a player slot: 2x2 grid for 3-4 players, side by side for 2, centred for 1 (or when a single viewer is set).
        static Rect2 QuadRect(int slot, int count, bool single)
        {
            float w = UiStyle.QuadWidth, h = UiStyle.QuadHeight, g = UiStyle.QuadGap;
            float oy = UiStyle.DraftOffsetY;
            if (single || count <= 1) return CenteredAt(0f, oy, w, h);
            if (count == 2) return CenteredAt((slot - 0.5f) * (w + g), oy, w, h);
            return CenteredAt(((slot % 2) - 0.5f) * (w + g), oy + (0.5f - slot / 2) * (h + g), w, h);
        }

        void BuildDraft(int n)
        {
            _draftPanel = new GameObject("DraftPanel", typeof(RectTransform));
            _draftPanel.transform.SetParent(transform, false);
            Apply((RectTransform)_draftPanel.transform, Stretch(0f));
            float pad = UiStyle.QuadPad, gap = UiStyle.CardGap;
            float cw = (UiStyle.QuadWidth - 2f * pad - (CardsPerRow - 1) * gap) / CardsPerRow;
            float ch = UiStyle.QuadHeight - UiStyle.QuadHeaderHeight - pad;
            for (int i = 0; i < n; i++)
            {
                var v = _views[i];
                var quad = MakeImage(_draftPanel.transform, "Quad" + i, UiStyle.Panel, QuadRect(i, n, false));
                v.Quad = quad.rectTransform;
                var panel = (RectTransform)quad.transform;
                v.DraftHeader = MakeText(panel, "Header", UiStyle.SizeHeader, TextAnchor.UpperLeft, v.Color, TopLeft(pad, -10f, UiStyle.QuadWidth - 2f * pad - 140f, 40f));
                v.DraftTimer = MakeText(panel, "Timer", UiStyle.SizeHeader, TextAnchor.UpperRight, UiStyle.Text, TopLeft(UiStyle.QuadWidth - pad - 130f, -10f, 130f, 40f));
                v.Loadout = MakeText(panel, "Loadout", UiStyle.SizeSmall, TextAnchor.UpperLeft, UiStyle.TextDim, TopLeft(pad, -48f, UiStyle.QuadWidth - 2f * pad - 230f, 32f));
                v.Loadout.verticalOverflow = VerticalWrapMode.Truncate;
                v.RerollText = MakeText(panel, "Reroll", UiStyle.SizeSmall, TextAnchor.UpperRight, UiStyle.TextDim, TopLeft(UiStyle.QuadWidth - pad - 220f, -48f, 220f, 32f));
                v.KitText = MakeText(panel, "Question", UiStyle.SizeBody, TextAnchor.UpperLeft, UiStyle.Text, TopLeft(pad, -UiStyle.QuadHeaderHeight, UiStyle.QuadWidth - 2f * pad, ch));
                v.KitText.gameObject.SetActive(false);
                for (int c = 0; c < CardsPerRow; c++)
                {
                    float x = pad + c * (cw + gap);
                    var cv = new CardView();
                    float bd = UiStyle.CardBorder;
                    cv.Border = MakeImage(panel, "Card" + c, UiStyle.Text, TopLeft(x, -UiStyle.QuadHeaderHeight, cw, ch));
                    cv.Background = MakeImage(cv.Border.transform, "Bg", UiStyle.Card, Stretch(bd));
                    cv.Number = MakeText(cv.Background.transform, "Number", UiStyle.SizeSmall, TextAnchor.UpperLeft, UiStyle.TextDim, TopLeft(10f, -6f, 60f, 30f));
                    cv.Icon = MakeImage(cv.Background.transform, "Icon", UiStyle.Text, TopLeft((cw - 2f * bd - UiStyle.CardIcon) * 0.5f, -8f, UiStyle.CardIcon, UiStyle.CardIcon));
                    cv.Label = MakeText(cv.Background.transform, "Label", UiStyle.SizeCardName, TextAnchor.UpperCenter, UiStyle.Text, TopLeft(8f, -100f, cw - 16f - 2f * bd, 40f));
                    BestFit(cv.Label, UiStyle.SizeCardNameMin, UiStyle.SizeCardName);
                    cv.Rarity = MakeText(cv.Background.transform, "Rarity", UiStyle.SizeCardRarity, TextAnchor.UpperCenter, UiStyle.TextDim, TopLeft(8f, -140f, cw - 16f - 2f * bd, 32f));
                    cv.Desc = MakeText(cv.Background.transform, "Desc", UiStyle.SizeCardDesc, TextAnchor.UpperCenter, UiStyle.Text, TopLeft(8f, -174f, cw - 16f - 2f * bd, ch - 184f));
                    BestFit(cv.Desc, UiStyle.SizeCardDescMin, UiStyle.SizeCardDesc);
                    v.Cards[c] = cv;
                }
            }
            _draftPanel.SetActive(false);
        }

        void BuildVote(int n)
        {
            float width = Margin * 2f + VoteSlots * VoteCardWidth + (VoteSlots - 1) * VoteCardGap;
            float height = 150f + VoteCardHeight + 70f;
            _votePanel = MakeImage(transform, "VotePanel", UiStyle.Panel, Centered(width, height)).gameObject;
            var panel = (RectTransform)_votePanel.transform;
            _voteTitle = MakeText(panel, "Title", UiStyle.SizeTitle, TextAnchor.UpperLeft, UiStyle.Text, TopLeft(Margin, -14f, width - 2f * Margin - 200f, 50f));
            _voteTimer = MakeText(panel, "Timer", UiStyle.SizeTitle, TextAnchor.UpperRight, UiStyle.Text, TopLeft(width - Margin - 180f, -14f, 180f, 50f));
            var sub = MakeText(panel, "Subtitle", UiStyle.SizeBody, TextAnchor.UpperLeft, UiStyle.TextDim, TopLeft(Margin, -66f, width - 2f * Margin, 34f));
            sub.text = UiStrings.VoteTitle;
            for (int c = 0; c < VoteSlots; c++)
            {
                float x = Margin + c * (VoteCardWidth + VoteCardGap);
                var cv = new CardView();
                cv.Border = MakeImage(panel, "VoteCard" + c, UiStyle.Text, TopLeft(x, -110f, VoteCardWidth, VoteCardHeight));
                cv.Background = MakeImage(cv.Border.transform, "Bg", UiStyle.Card, Stretch(6f));
                cv.Label = MakeText(cv.Background.transform, "Label", UiStyle.SizeCardName, TextAnchor.UpperCenter, UiStyle.Text, TopLeft(50f, -92f, VoteCardWidth - 100f, 40f));
                cv.Icon = MakeImage(cv.Background.transform, "Icon", UiStyle.Text, TopLeft((VoteCardWidth - 2f * UiStyle.CardBorder - UiStyle.VoteIcon) * 0.5f, -8f, UiStyle.VoteIcon, UiStyle.VoteIcon));
                cv.Rarity = MakeText(cv.Background.transform, "Rarity", UiStyle.SizeCardRarity, TextAnchor.UpperCenter, UiStyle.TextDim, TopLeft(16f, -134f, VoteCardWidth - 44f, 30f));
                cv.Desc = MakeText(cv.Background.transform, "Desc", UiStyle.SizeCardDesc, TextAnchor.UpperCenter, UiStyle.Text, TopLeft(16f, -168f, VoteCardWidth - 44f, VoteCardHeight - 184f));
                BestFit(cv.Desc, UiStyle.SizeCardDescMin, UiStyle.SizeCardDesc);
                cv.Number = MakeText(cv.Background.transform, "Number", UiStyle.SizeBody, TextAnchor.UpperLeft, UiStyle.TextDim, TopLeft(12f, -8f, 50f, 34f));
                cv.Number.text = (c + 1).ToString();
                _voteCards[c] = cv;
            }
            for (int i = 0; i < n; i++)
            {
                var v = _views[i];
                v.VoteCursor = MakeImage(panel, "Cursor" + i, v.Color, TopLeft(0f, -110f - VoteCardHeight - 8f, VoteCardWidth / 4f - 4f, 34f));
                var label = MakeText(v.VoteCursor.transform, "Name", UiStyle.SizeSmall, TextAnchor.MiddleCenter, UiStyle.Panel, Stretch(0f));
                label.text = v.Name;
                v.VoteCursor.gameObject.SetActive(false);
            }
            _votePanel.SetActive(false);
        }

        void BuildEnd()
        {
            _endPanel = MakeImage(transform, "EndPanel", UiStyle.Panel, Centered(1000f, 540f)).gameObject;
            var panel = (RectTransform)_endPanel.transform;
            _endTitle = MakeText(panel, "Title", UiStyle.SizeEndTitle, TextAnchor.MiddleCenter, UiStyle.Text, TopLeft(0f, -30f, 1000f, 110f));
            _endScore = MakeText(panel, "Score", UiStyle.SizeEndBody, TextAnchor.MiddleCenter, UiStyle.Text, TopLeft(0f, -150f, 1000f, 80f));
            _podium = MakeText(panel, "Podium", UiStyle.SizeEndBody, TextAnchor.UpperCenter, UiStyle.Text, TopLeft(0f, -140f, 1000f, 280f));
            _podium.supportRichText = true;
            _podium.gameObject.SetActive(false);
            _endHint = MakeText(panel, "Hint", UiStyle.SizeBody + 6, TextAnchor.MiddleCenter, UiStyle.TextDim, TopLeft(0f, -440f, 1000f, 60f));
            _endHint.text = UiStrings.Replay;
            _endPanel.SetActive(false);
        }

        // ---- per frame -----------------------------------------------------------------------------------------

        void Update()
        {
            if (_round == null) return;
            var phase = _round.Phase;
            UpdateHeader(phase);
            UpdateScoresAndLoadouts();

            bool draft = phase == RoundPhase.Draft;
            if (_draftPanel.activeSelf != draft) _draftPanel.SetActive(draft);
            if (_top.activeSelf == draft) _top.SetActive(!draft); // the quarters cover the screen: round and scores step aside
            if (draft)
            {
                UpdateDraft();
                for (int i = 0; i < _views.Length; i++) AnimateFrames(_views[i].Cards, CardsPerRow);
            }

            if (_votePanel.activeSelf) UpdateVote();
            UpdateBanner();

            bool end = phase == RoundPhase.MatchEnd;
            if (_endPanel.activeSelf != end) _endPanel.SetActive(end);
            if (end) UpdateEnd();
            else if (_podiumShown) ClearPodium();
        }

        // Prismatic and fusion frames cycle their hue; static frames are not touched (no per-frame work).
        void AnimateFrames(CardView[] cards, int count)
        {
            for (int c = 0; c < count; c++)
            {
                var cv = cards[c];
                if (cv == null || cv.FrameRarity == null || !cv.FrameRarity.animatedFrame || cv.Lit || !cv.Border.gameObject.activeSelf) continue;
                var color = UiStyle.Frame(cv.FrameRarity, Time.unscaledTime);
                cv.Border.color = cv.Dimmed ? color * UiStyle.Dimmed : color;
            }
        }

        void UpdateVote()
        {
            int seconds = Mathf.CeilToInt(Mathf.Max(0f, _round.VoteTimeLeft));
            if (seconds != _voteTimerSig)
            {
                _voteTimerSig = seconds;
                _sb.Clear().Append(seconds).Append(UiStrings.DraftSecondsSuffix);
                _voteTimer.text = _sb.ToString();
            }

            if (_voteResult >= 0)
            {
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
            AnimateFrames(_voteCards, _voteCardCount);
        }

        void UpdateBanner()
        {
            if (_bannerTimeLeft <= 0f) return;
            _bannerTimeLeft -= Time.unscaledDeltaTime;
            if (_bannerTimeLeft <= 0f) { _banner.gameObject.SetActive(false); return; }
            if (_bannerPrismatic) _banner.color = Color.HSVToRGB(Mathf.Repeat(Time.unscaledTime * 0.5f, 1f), 0.5f, 1f);
        }

        void RefreshVoteCards()
        {
            for (int c = 0; c < _voteCardCount; c++)
            {
                var cv = _voteCards[c];
                bool lit = c == _voteHighlight;
                cv.Lit = lit;
                cv.Dimmed = _voteHighlight >= 0 && !lit;
                var frame = _voteIsMalus[c] && cv.FrameRarity == null ? UiStyle.MalusColor : UiStyle.Frame(cv.FrameRarity, Time.unscaledTime);
                if (lit) frame = UiStyle.Text;
                cv.Border.color = cv.Dimmed ? frame * UiStyle.Dimmed : frame;
                cv.Background.color = lit ? UiStyle.CardChosen : UiStyle.Card;
                float inset = UiStyle.CardBorder;
                cv.Background.rectTransform.offsetMin = new Vector2(inset, inset);
                cv.Background.rectTransform.offsetMax = new Vector2(-inset, -inset);
            }
        }

        void UpdateHeader(RoundPhase phase)
        {
            int sig = ((int)phase * 1000 + _round.RoundNumber) * 1000 + Mathf.FloorToInt(_round.PhaseTime);
            if (phase != RoundPhase.Countdown && phase != RoundPhase.RoundEnd) sig = (int)phase * 1000 + _round.RoundNumber; // seconds only matter in short phases
            if (sig == _headerSig) return;
            _headerSig = sig;
            _sb.Clear().Append(UiStrings.Round).Append(' ').Append(_round.RoundNumber).Append("  -  ").Append(PhaseLabel(phase));
            _header.text = _sb.ToString();
        }

        static string PhaseLabel(RoundPhase phase)
        {
            switch (phase)
            {
                case RoundPhase.Countdown: return UiStrings.PhaseCountdown;
                case RoundPhase.Active: return UiStrings.PhaseActive;
                case RoundPhase.SuddenDeath: return UiStrings.PhaseSuddenDeath;
                case RoundPhase.RoundEnd: return UiStrings.PhaseRoundEnd;
                case RoundPhase.Vote: return UiStrings.PhaseVote;
                case RoundPhase.Draft: return UiStrings.PhaseDraft;
                case RoundPhase.MatchEnd: return UiStrings.PhaseMatchEnd;
                default: return "";
            }
        }

        // Provisional: the spells of a player with their button and their cooldown.
        void UpdateSpells(PlayerView v)
        {
            if (v.SpellsText == null || v.Sim.Kit == null) return;
            _sb.Clear();
            if (v.Sim.Kit.Weapon != null) { AugmentationTexts.AppendName(_sb, v.Sim.Kit.Weapon.id); _sb.Append('\n'); }
            for (int slot = 0; slot < Carriers.SpellSlots; slot++)
            {
                var spell = v.Sim.Kit.Spell(slot);
                if (spell == null) continue;
                _sb.Append(PadButtons[3 + slot]).Append(' ');
                AugmentationTexts.AppendName(_sb, spell.id);
                float cd = v.Sim.SpellCooldown(slot);
                _sb.Append(cd > 0.05f ? "  " + cd.ToString("0.0") + " s" : "  prêt").Append('\n');
            }
            var text = _sb.ToString();
            if (text != v.SpellsText.text) v.SpellsText.text = text;
        }

        void UpdateScoresAndLoadouts()
        {
            for (int i = 0; i < _views.Length; i++)
            {
                var v = _views[i];
                UpdateSpells(v);
                int score = _round.GetScore(v.Sim.Id);
                if (score != v.ScoreSig)
                {
                    v.ScoreSig = score;
                    _sb.Clear().AppendFormat(UiStrings.ScoreFormat, v.Name, score);
                    v.Score.text = _sb.ToString();
                }

                var instances = v.Sim.Loadout.Instances;
                int sig = instances.Count;
                for (int k = 0; k < instances.Count; k++) sig = sig * 31 + instances[k].Definition.GetInstanceID() * 7 + instances[k].Level;
                if (sig == v.LoadoutSig) continue;
                v.LoadoutSig = sig;
                _sb.Clear().Append(UiStrings.OwnedPrefix);
                if (instances.Count == 0) _sb.Append(UiStrings.OwnsNothing);
                for (int k = 0; k < instances.Count; k++)
                {
                    if (k > 0) _sb.Append(", ");
                    AugmentationTexts.AppendName(_sb, instances[k].Definition.id);
                    if (instances[k].Level > 1) _sb.Append(" x").Append(instances[k].Level);
                }
                v.Loadout.text = _sb.ToString();
            }
        }

        void UpdateDraft()
        {
            int seconds = Mathf.CeilToInt(_round.DraftTimeLeft);
            bool newSecond = seconds != _timerSig;
            _timerSig = seconds;
            if (newSecond) _sb.Clear().Append(seconds).Append(UiStrings.DraftSecondsSuffix);
            string timerText = newSecond ? _sb.ToString() : null;

            for (int i = 0; i < _views.Length; i++)
            {
                var v = _views[i];
                bool visible = _draftViewer < 0 || _draftViewer == v.Sim.Id;
                if (v.Quad.gameObject.activeSelf != visible) v.Quad.gameObject.SetActive(visible);
                if (!visible) continue;
                if (timerText != null) v.DraftTimer.text = timerText;
                var draft = _round.GetDraft(v.Sim.Id);
                var step = draft != null ? draft.Step : DraftStep.Card;
                bool question = draft != null && (step == DraftStep.Carrier || step == DraftStep.SpellSlot);
                bool offers = draft != null && (step == DraftStep.Weapon || step == DraftStep.Spell);
                int count = draft == null ? 0 : question ? 0 : offers ? draft.Offers.Count : draft.Cards.Count;
                int sig = draft == null ? 0 : draft.ChosenIndex + 2;
                sig = sig * 31 + v.Focus;
                sig = sig * 31 + (int)step;
                if (draft != null && !question) for (int c = 0; c < count; c++) sig = sig * 31 + ((offers || draft.Cards[c] == null) ? (draft.Offers[c].Id ?? "").GetHashCode() : draft.Cards[c].GetInstanceID());
                if (sig == v.DraftSig) continue;
                v.DraftSig = sig;

                _sb.Clear().Append(v.Name);
                if (v.Sim.Id == _keyboardPlayerId) _sb.Append("  (").Append(UiStrings.KeyboardHint).Append(')');
                v.DraftHeader.text = _sb.ToString();

                v.KitText.gameObject.SetActive(question);
                if (question)
                {
                    for (int c = 0; c < CardsPerRow; c++) if (v.Cards[c] != null) v.Cards[c].Border.gameObject.SetActive(false);
                    v.KitText.text = QuestionText(v, draft);
                    continue;
                }

                for (int c = 0; c < CardsPerRow; c++)
                {
                    var cv = v.Cards[c];
                    bool has = draft != null && c < count;
                    cv.Border.gameObject.SetActive(has);
                    if (!has) continue;
                    // the visible cards (3 per round, 4 with a bonus) are centred in the quarter
                    float cardW = (UiStyle.QuadWidth - 2f * UiStyle.QuadPad - (CardsPerRow - 1) * UiStyle.CardGap) / CardsPerRow;
                    float rowW = count * cardW + (count - 1) * UiStyle.CardGap;
                    cv.Border.rectTransform.anchoredPosition = new Vector2((UiStyle.QuadWidth - rowW) * 0.5f + c * (cardW + UiStyle.CardGap), -UiStyle.QuadHeaderHeight);
                    // a weapon or a spell offer (opening, or the spell among the cards) shows its own name and text, neutral
                    string kitId = offers ? draft.Offers[c].Id : (c < draft.Offers.Count && draft.Offers[c].Spell != null ? draft.Offers[c].Id : null);
                    var def = offers ? null : draft.Cards[c];
                    bool chosen = draft.ChosenIndex == c;
                    bool dimmed = draft.HasChosen && !chosen;
                    bool focused = !draft.HasChosen && v.Focus == c;
                    var rarity = def != null && kitId == null ? def.rarity : null;
                    var border = focused || chosen ? UiStyle.Text : rarity != null ? UiStyle.Frame(rarity, Time.unscaledTime) : UiStyle.TextDim;
                    float inset = UiStyle.CardBorder;
                    cv.FrameRarity = rarity;
                    cv.Lit = focused || chosen;
                    cv.Dimmed = dimmed;
                    cv.Border.color = dimmed ? border * UiStyle.Dimmed : border;
                    cv.Background.color = chosen ? UiStyle.CardChosen : UiStyle.Card;
                    cv.Background.rectTransform.offsetMin = new Vector2(inset, inset);
                    cv.Background.rectTransform.offsetMax = new Vector2(-inset, -inset);
                    string nameId = kitId ?? def.id;
                    _sb.Clear();
                    AugmentationTexts.AppendName(_sb, nameId);
                    cv.Label.text = _sb.ToString();
                    cv.Label.color = dimmed ? UiStyle.TextDim : v.Color;
                    cv.Icon.sprite = def != null && kitId == null ? AugmentationIcons.Get(def.id, def) : AugmentationIcons.Get(nameId);
                    cv.Icon.color = dimmed ? UiStyle.TextDim : v.Color;
                    _sb.Clear();
                    if (kitId != null) _sb.Append(nameId.StartsWith("WEAPON_") ? "Arme" : "Sort");
                    else
                    {
                        AugmentationTexts.AppendRarityName(_sb, def.rarity);
                        int owned = OwnedLevel(v.Sim, def);
                        if (owned > 0) _sb.Append(UiStrings.RarityLevelSeparator).AppendFormat(UiStrings.LevelFormat, owned + 1);
                    }
                    cv.Rarity.text = _sb.ToString();
                    _sb.Clear();
                    AugmentationTexts.AppendDescription(_sb, nameId);
                    cv.Desc.text = _sb.ToString();
                    cv.Desc.color = dimmed ? UiStyle.TextDim : UiStyle.Text;
                    cv.Number.text = v.Sim.Id == _keyboardPlayerId ? (c + 1).ToString() : "";
                }
            }
        }

        static readonly Carrier[] AllCarriers = { Carrier.Strike, Carrier.Dash, Carrier.Parry, Carrier.Spell1, Carrier.Spell2, Carrier.Spell3, Carrier.Spell4 };
        static readonly string[] PadButtons = { "Carré", "Croix", "Rond", "L1", "R1", "L2", "R2" };
        static readonly string[] KeyButtons = { "J", "Espace", "F", "K", "Q", "E", "R" };
        static readonly string[] CarrierNames = { "Frappe", "Dash", "Parade", "Sort 1", "Sort 2", "Sort 3", "Sort 4" };

        // "Sur quoi ?" (neutral, provisional): every action with its button, and whether the card can go there.
        string QuestionText(PlayerView v, PlayerDraft draft)
        {
            var offer = draft.ChosenIndex >= 0 && draft.ChosenIndex < draft.Offers.Count ? draft.Offers[draft.ChosenIndex] : default;
            _sb.Clear().Append("Sur quoi ?  ");
            AugmentationTexts.AppendName(_sb, offer.Id ?? "");
            _sb.Append('\n');
            bool spell = draft.Step == DraftStep.SpellSlot;
            for (int c = 0; c < AllCarriers.Length; c++)
            {
                var carrier = AllCarriers[c];
                if (spell && !Carriers.IsSpell(carrier)) continue;
                bool ok = spell ? true : v.Sim.Kit.CanPlace(offer.Card, carrier);
                _sb.Append(PadButtons[c]).Append(" / ").Append(KeyButtons[c]).Append("  ").Append(CarrierNames[c]);
                if (Carriers.IsSpell(carrier))
                {
                    var held = v.Sim.Kit.Spell(Carriers.SpellSlot(carrier));
                    if (held != null) { _sb.Append(" ("); AugmentationTexts.AppendName(_sb, held.id); _sb.Append(')'); }
                    else if (!spell) _sb.Append(" (vide)");
                }
                if (!ok) _sb.Append("   - impossible");
                _sb.Append('\n');
            }
            _sb.Append("Triangle : retour");
            return _sb.ToString();
        }

        void UpdateEnd()
        {
            int winner = _round.MatchWinnerId;
            int sig = winner + 1;
            for (int i = 0; i < _views.Length; i++) sig = sig * 31 + _round.GetScore(_views[i].Sim.Id);
            if (sig == _endSig) return;
            _endSig = sig;

            if (winner >= 0)
            {
                _sb.Clear().AppendFormat(UiStrings.MatchWinnerFormat, PlayerPalette.Name(winner));
                _endTitle.text = _sb.ToString();
                _endTitle.color = PlayerPalette.Get(winner);
            }
            else
            {
                _endTitle.text = UiStrings.MatchDraw;
                _endTitle.color = UiStyle.Text;
            }
            _sb.Clear();
            for (int i = 0; i < _views.Length; i++)
            {
                if (i > 0) _sb.Append("   ");
                _sb.AppendFormat(UiStrings.ScoreFormat, _views[i].Name, _round.GetScore(_views[i].Sim.Id));
            }
            _endScore.text = _sb.ToString();
        }

        /// <summary>
        /// Who sees the draft: -1 = every player (local: 4 quarters of the screen); a player id = only that player's
        /// augmentations, centred (online: each client shows only its own offer). Display only, no network here.
        /// </summary>
        public void SetDraftViewer(int playerId)
        {
            if (_views == null || _draftViewer == playerId) return;
            _draftViewer = playerId;
            for (int i = 0; i < _views.Length; i++)
            {
                var v = _views[i];
                bool single = playerId >= 0;
                var rect = QuadRect(i, _views.Length, single);
                v.Quad.anchoredPosition = rect.Position;
                v.DraftSig = int.MinValue;
            }
        }

        /// <summary>Highlights the card <paramref name="cardIndex"/> a player is aiming at (not yet confirmed); -1 clears it.</summary>
        public void SetDraftFocus(int playerId, int cardIndex)
        {
            if (_views == null) return;
            for (int i = 0; i < _views.Length; i++)
            {
                var v = _views[i];
                if (v.Sim.Id != playerId) continue;
                if (v.Focus == cardIndex) return;
                v.Focus = cardIndex;
                v.DraftSig = int.MinValue; // forces a redraw of this row
                return;
            }
        }

        // ---- Crown, vote, banner, podium (called by MatchHost, which owns the input) ---------------------------

        static int OwnedLevel(PlayerSimulation sim, AugmentationDefinition def)
        {
            var instances = sim.Loadout.Instances;
            for (int k = 0; k < instances.Count; k++)
                if (instances[k].Definition == def) return instances[k].Level;
            return 0;
        }

        PlayerView FindView(int playerId)
        {
            if (_views == null) return null;
            for (int i = 0; i < _views.Length; i++) if (_views[i].Sim.Id == playerId) return _views[i];
            return null;
        }

        /// <summary>Opens the vote panel: 4 common cards (augmentations of the crowned player or maluses). Resets cursors and result.</summary>
        public void SetVoteCards(int crownedId, string[] augmentationIds, bool[] isMalus)
        {
            if (_views == null || augmentationIds == null) return;
            if (_registry == null) _registry = AugmentationRegistry.Discover();
            _voteCardCount = Mathf.Min(augmentationIds.Length, VoteSlots);
            _voteHighlight = _voteResult = -1;
            _voteTie = false;
            _voteTimerSig = int.MinValue;
            for (int i = 0; i < _views.Length; i++) { _views[i].VoteCursorCard = -1; _views[i].VoteCursor.gameObject.SetActive(false); }

            var crowned = FindView(crownedId);
            _sb.Clear().AppendFormat(UiStrings.CrownedFormat, crowned != null ? crowned.Name : PlayerPalette.Name(crownedId));
            _voteTitle.text = _sb.ToString();
            _voteTitle.color = crowned != null ? crowned.Color : PlayerPalette.Get(crownedId);

            for (int c = 0; c < VoteSlots; c++)
            {
                var cv = _voteCards[c];
                bool has = c < _voteCardCount;
                cv.Border.gameObject.SetActive(has);
                if (!has) continue;
                string id = augmentationIds[c];
                bool malus = isMalus != null && c < isMalus.Length && isMalus[c];
                _voteIsMalus[c] = malus;
                RarityDefinition rarity = null;
                if (_registry.TryGet(id, out var def)) rarity = def.rarity;
                cv.FrameRarity = rarity;
                cv.Lit = false;
                cv.Dimmed = false;
                _sb.Clear();
                AugmentationTexts.AppendName(_sb, id);
                cv.Label.text = _sb.ToString();
                cv.Label.color = malus ? UiStyle.MalusColor : UiStyle.Text;
                cv.Icon.sprite = AugmentationIcons.Get(id, def);
                cv.Icon.color = cv.Label.color;
                _sb.Clear();
                AugmentationTexts.AppendRarityName(_sb, rarity);
                cv.Rarity.text = _sb.ToString();
                _sb.Clear();
                AugmentationTexts.AppendDescription(_sb, id);
                cv.Desc.text = _sb.ToString();
            }
            RefreshVoteCards();
            _votePanel.SetActive(true);
        }

        /// <summary>Puts the cursor of <paramref name="voterId"/> under card <paramref name="cardIndex"/> (-1 = no vote).</summary>
        public void SetVoteCursor(int voterId, int cardIndex)
        {
            var v = FindView(voterId);
            if (v == null || v.VoteCursor == null || v.VoteCursorCard == cardIndex) return;
            v.VoteCursorCard = cardIndex;
            bool show = cardIndex >= 0 && cardIndex < VoteSlots;
            v.VoteCursor.gameObject.SetActive(show);
            if (!show) return;
            int slot = System.Array.IndexOf(_views, v);
            float x = Margin + cardIndex * (VoteCardWidth + VoteCardGap) + slot * (VoteCardWidth / 4f);
            v.VoteCursor.rectTransform.anchoredPosition = new Vector2(x, -110f - VoteCardHeight - 8f);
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

        /// <summary>Crown marker next to the score of <paramref name="playerId"/>; -1 clears it.</summary>
        public void SetCrown(int playerId)
        {
            if (_views == null) return;
            for (int i = 0; i < _views.Length; i++)
            {
                bool on = _views[i].Sim.Id == playerId;
                if (_views[i].CrownText.gameObject.activeSelf != on) _views[i].CrownText.gameObject.SetActive(on);
            }
        }

        /// <summary>Names of the active maluses under the score of a player (null or empty clears them).</summary>
        public void SetMalusTags(int playerId, string[] malusIds)
        {
            var v = FindView(playerId);
            if (v == null) return;
            _sb.Clear();
            if (malusIds != null)
                for (int i = 0; i < malusIds.Length; i++)
                {
                    if (i > 0) _sb.Append(UiStrings.MalusSeparator);
                    AugmentationTexts.AppendName(_sb, malusIds[i]);
                }
            v.MalusText.text = _sb.ToString();
        }

        /// <summary>"Reroll x N" in the draft row of a player.</summary>
        public void SetRerolls(int playerId, int count)
        {
            var v = FindView(playerId);
            if (v == null || v.Rerolls == count) return;
            v.Rerolls = count;
            _sb.Clear().AppendFormat(UiStrings.RerollFormat, count);
            v.RerollText.text = _sb.ToString();
            v.RerollText.color = count > 0 ? UiStyle.Text : UiStyle.TextDim;
        }

        /// <summary>"A to replay" under the podium (hidden when the menu flow offers its own choices).</summary>
        public void ShowReplayHint(bool visible)
        {
            if (_endHint != null) _endHint.gameObject.SetActive(visible);
        }

        /// <summary>Banner of 1.5 s at the top of the screen ("Round prismatique !", "Prime !"); rainbow when <paramref name="prismatic"/>.</summary>
        public void ShowBanner(string text, bool prismatic)
        {
            if (_banner == null) return;
            _banner.text = text ?? "";
            _banner.color = UiStyle.Text;
            _bannerPrismatic = prismatic;
            _bannerTimeLeft = BannerDuration;
            _banner.gameObject.SetActive(true);
        }

        /// <summary>Ranking on the end screen: ids from first to last and their scores (same order).</summary>
        public void ShowPodium(int[] playerIdsRanked, int[] scores)
        {
            if (_podium == null || playerIdsRanked == null) return;
            _sb.Clear();
            for (int i = 0; i < playerIdsRanked.Length; i++)
            {
                int id = playerIdsRanked[i];
                var c = PlayerPalette.Get(id);
                int score = scores != null && i < scores.Length ? scores[i] : 0;
                string rank = i < UiStrings.RankLabels.Length ? UiStrings.RankLabels[i] : (i + 1).ToString();
                if (i > 0) _sb.Append('\n');
                _sb.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(c)).Append('>')
                   .AppendFormat(UiStrings.PodiumLineFormat, rank, PlayerPalette.Name(id), score).Append("</color>");
            }
            _podium.text = _sb.ToString();
            _podium.gameObject.SetActive(true);
            _endScore.gameObject.SetActive(false);
            _podiumShown = true;
        }

        void ClearPodium()
        {
            _podiumShown = false;
            _podium.gameObject.SetActive(false);
            _endScore.gameObject.SetActive(true);
            _endSig = int.MinValue;
        }

        // Shrinks a long text into its box instead of spilling out of the card.
        static void BestFit(Text text, int min, int max)
        {
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = min;
            text.resizeTextMaxSize = max;
        }

        // ---- uGUI helpers --------------------------------------------------------------------------------------

        struct Rect2
        {
            public Vector2 AnchorMin, AnchorMax, Pivot, Position, Size;
            public bool StretchInset;
            public float Inset;
        }

        static Rect2 TopLeft(float x, float y, float w, float h) => new Rect2
        { AnchorMin = new Vector2(0f, 1f), AnchorMax = new Vector2(0f, 1f), Pivot = new Vector2(0f, 1f), Position = new Vector2(x, y), Size = new Vector2(w, h) };

        static Rect2 BottomLeft(float x, float y, float w, float h) => new Rect2
        { AnchorMin = Vector2.zero, AnchorMax = Vector2.zero, Pivot = Vector2.zero, Position = new Vector2(x, y), Size = new Vector2(w, h) };

        static Rect2 Centered(float w, float h) => new Rect2
        { AnchorMin = new Vector2(0.5f, 0.5f), AnchorMax = new Vector2(0.5f, 0.5f), Pivot = new Vector2(0.5f, 0.5f), Position = Vector2.zero, Size = new Vector2(w, h) };

        static Rect2 CenteredAt(float x, float y, float w, float h) => new Rect2
        { AnchorMin = new Vector2(0.5f, 0.5f), AnchorMax = new Vector2(0.5f, 0.5f), Pivot = new Vector2(0.5f, 0.5f), Position = new Vector2(x, y), Size = new Vector2(w, h) };

        static Rect2 Stretch(float inset) => new Rect2 { StretchInset = true, Inset = inset };

        static void Apply(RectTransform rt, Rect2 r)
        {
            if (r.StretchInset)
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = new Vector2(r.Inset, r.Inset);
                rt.offsetMax = new Vector2(-r.Inset, -r.Inset);
                return;
            }
            rt.anchorMin = r.AnchorMin;
            rt.anchorMax = r.AnchorMax;
            rt.pivot = r.Pivot;
            rt.anchoredPosition = r.Position;
            rt.sizeDelta = r.Size;
        }

        static Image MakeImage(Transform parent, string name, Color color, Rect2 rect)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Apply((RectTransform)go.transform, rect);
            var img = go.GetComponent<Image>();
            img.sprite = UiStyle.BoxSprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        Text MakeText(Transform parent, string name, int size, TextAnchor anchor, Color color, Rect2 rect)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            Apply((RectTransform)go.transform, rect);
            var t = go.GetComponent<Text>();
            t.font = UiStyle.BodyFont;
            t.fontStyle = UiStyle.BodyStyle;
            t.fontSize = size;
            t.alignment = anchor;
            t.color = color;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }
    }
}
