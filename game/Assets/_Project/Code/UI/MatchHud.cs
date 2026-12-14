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
        const int CardsPerRow = 4, VoteSlots = 4;
        const float RowHeight = 220f, CardWidth = 410f, CardHeight = 160f, CardGap = 20f, Margin = 30f;

        const float VoteCardWidth = 420f, VoteCardHeight = 250f, VoteCardGap = 20f, TieDuration = 1f, TieStep = 0.1f, BannerDuration = 1.5f;

        sealed class CardView
        {
            public Image Border, Background;
            public Text Label, Rarity, Desc, Number;
            public RarityDefinition FrameRarity; // animated frames are recoloured per frame
            public bool Dimmed, Lit;
        }

        sealed class PlayerView
        {
            public PlayerSimulation Sim;
            public Color Color;
            public string Name;
            public Text Score, Loadout, DraftHeader, CrownText, MalusText, RerollText;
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
        Font _font;
        Text _header, _draftTitle, _draftTimer, _endTitle, _endScore, _endHint;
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
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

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
            BuildDraft(n);
            BuildVote(n);
            BuildEnd();
            _banner = MakeText(transform, "Banner", 64, TextAnchor.MiddleCenter, UiStyle.Text, Centered(1400f, 100f));
            _banner.rectTransform.anchoredPosition = new Vector2(0f, 330f);
            _banner.gameObject.SetActive(false);
        }

        // ---- construction --------------------------------------------------------------------------------------

        void BuildHud(int n)
        {
            var root = (RectTransform)transform;
            _header = MakeText(root, "Header", 30, TextAnchor.UpperLeft, UiStyle.Text, TopLeft(24f, -12f, 520f, 44f));
            for (int i = 0; i < n; i++)
            {
                var v = _views[i];
                float x = UiStyle.ReferenceResolution.x * 0.5f - n * 105f + i * 210f;
                v.Score = MakeText(root, "Score" + i, 34, TextAnchor.UpperCenter, v.Color, TopLeft(x, -10f, 200f, 48f));
                v.CrownText = MakeText(root, "Crown" + i, 18, TextAnchor.UpperCenter, UiStyle.CrownColor, TopLeft(x, -54f, 200f, 24f));
                v.CrownText.text = UiStrings.CrownMarker;
                v.CrownText.gameObject.SetActive(false);
                v.MalusText = MakeText(root, "Malus" + i, 16, TextAnchor.UpperCenter, UiStyle.MalusColor, TopLeft(x, -78f, 200f, 44f));
                v.Loadout = MakeText(root, "Loadout" + i, 20, TextAnchor.LowerLeft, v.Color, BottomLeft(24f, 18f + (n - 1 - i) * 28f, 1500f, 28f));
            }
        }

        void BuildDraft(int n)
        {
            float width = Margin * 2f + CardsPerRow * CardWidth + (CardsPerRow - 1) * CardGap;
            float height = 80f + n * RowHeight;
            _draftPanel = MakeImage(transform, "DraftPanel", UiStyle.Panel, Centered(width, height)).gameObject;
            var panel = (RectTransform)_draftPanel.transform;
            _draftTitle = MakeText(panel, "Title", 34, TextAnchor.UpperLeft, UiStyle.Text, TopLeft(Margin, -14f, 700f, 48f));
            _draftTitle.text = UiStrings.DraftTitle;
            _draftTimer = MakeText(panel, "Timer", 34, TextAnchor.UpperRight, UiStyle.Text, TopLeft(width - Margin - 300f, -14f, 300f, 48f));
            for (int i = 0; i < n; i++)
            {
                var v = _views[i];
                float top = -70f - i * RowHeight;
                v.DraftHeader = MakeText(panel, "Header" + i, 26, TextAnchor.UpperLeft, v.Color, TopLeft(Margin, top, 900f, 34f));
                v.RerollText = MakeText(panel, "Reroll" + i, 24, TextAnchor.UpperRight, UiStyle.TextDim, TopLeft(width - Margin - 300f, top, 300f, 34f));
                for (int c = 0; c < CardsPerRow; c++)
                {
                    float x = Margin + c * (CardWidth + CardGap);
                    var cv = new CardView();
                    cv.Border = MakeImage(panel, "Card" + i + "_" + c, UiStyle.Text, TopLeft(x, top - 38f, CardWidth, CardHeight));
                    cv.Background = MakeImage(cv.Border.transform, "Bg", UiStyle.Card, Stretch(6f));
                    cv.Label = MakeText(cv.Background.transform, "Label", 30, TextAnchor.UpperCenter, UiStyle.Text, TopLeft(50f, -8f, CardWidth - 130f, 40f));
                    cv.Rarity = MakeText(cv.Background.transform, "Rarity", 18, TextAnchor.UpperCenter, UiStyle.TextDim, TopLeft(16f, -46f, CardWidth - 44f, 26f));
                    cv.Desc = MakeText(cv.Background.transform, "Desc", 22, TextAnchor.UpperCenter, UiStyle.Text, TopLeft(16f, -76f, CardWidth - 44f, 76f));
                    cv.Number = MakeText(cv.Background.transform, "Number", 24, TextAnchor.UpperLeft, UiStyle.TextDim, TopLeft(10f, -6f, 60f, 30f));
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
            _voteTitle = MakeText(panel, "Title", 38, TextAnchor.UpperLeft, UiStyle.Text, TopLeft(Margin, -14f, width - 2f * Margin - 200f, 50f));
            _voteTimer = MakeText(panel, "Timer", 38, TextAnchor.UpperRight, UiStyle.Text, TopLeft(width - Margin - 180f, -14f, 180f, 50f));
            var sub = MakeText(panel, "Subtitle", 24, TextAnchor.UpperLeft, UiStyle.TextDim, TopLeft(Margin, -66f, width - 2f * Margin, 34f));
            sub.text = UiStrings.VoteTitle;
            for (int c = 0; c < VoteSlots; c++)
            {
                float x = Margin + c * (VoteCardWidth + VoteCardGap);
                var cv = new CardView();
                cv.Border = MakeImage(panel, "VoteCard" + c, UiStyle.Text, TopLeft(x, -110f, VoteCardWidth, VoteCardHeight));
                cv.Background = MakeImage(cv.Border.transform, "Bg", UiStyle.Card, Stretch(6f));
                cv.Label = MakeText(cv.Background.transform, "Label", 32, TextAnchor.UpperCenter, UiStyle.Text, TopLeft(50f, -10f, VoteCardWidth - 100f, 44f));
                cv.Rarity = MakeText(cv.Background.transform, "Rarity", 20, TextAnchor.UpperCenter, UiStyle.TextDim, TopLeft(16f, -58f, VoteCardWidth - 44f, 28f));
                cv.Desc = MakeText(cv.Background.transform, "Desc", 24, TextAnchor.UpperCenter, UiStyle.Text, TopLeft(16f, -96f, VoteCardWidth - 44f, 130f));
                cv.Number = MakeText(cv.Background.transform, "Number", 26, TextAnchor.UpperLeft, UiStyle.TextDim, TopLeft(12f, -8f, 50f, 34f));
                cv.Number.text = (c + 1).ToString();
                _voteCards[c] = cv;
            }
            for (int i = 0; i < n; i++)
            {
                var v = _views[i];
                v.VoteCursor = MakeImage(panel, "Cursor" + i, v.Color, TopLeft(0f, -110f - VoteCardHeight - 8f, VoteCardWidth / 4f - 4f, 34f));
                var label = MakeText(v.VoteCursor.transform, "Name", 20, TextAnchor.MiddleCenter, UiStyle.Panel, Stretch(0f));
                label.text = v.Name;
                v.VoteCursor.gameObject.SetActive(false);
            }
            _votePanel.SetActive(false);
        }

        void BuildEnd()
        {
            _endPanel = MakeImage(transform, "EndPanel", UiStyle.Panel, Centered(1000f, 540f)).gameObject;
            var panel = (RectTransform)_endPanel.transform;
            _endTitle = MakeText(panel, "Title", 64, TextAnchor.MiddleCenter, UiStyle.Text, TopLeft(0f, -30f, 1000f, 110f));
            _endScore = MakeText(panel, "Score", 40, TextAnchor.MiddleCenter, UiStyle.Text, TopLeft(0f, -150f, 1000f, 80f));
            _podium = MakeText(panel, "Podium", 40, TextAnchor.UpperCenter, UiStyle.Text, TopLeft(0f, -140f, 1000f, 280f));
            _podium.supportRichText = true;
            _podium.gameObject.SetActive(false);
            _endHint = MakeText(panel, "Hint", 32, TextAnchor.MiddleCenter, UiStyle.TextDim, TopLeft(0f, -440f, 1000f, 60f));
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
                float inset = lit ? 0f : 6f;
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

        void UpdateScoresAndLoadouts()
        {
            for (int i = 0; i < _views.Length; i++)
            {
                var v = _views[i];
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
                _sb.Clear().Append(v.Name).Append(" - ").Append(UiStrings.OwnedPrefix);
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
            if (seconds != _timerSig)
            {
                _timerSig = seconds;
                _sb.Clear().Append(seconds).Append(UiStrings.DraftSecondsSuffix);
                _draftTimer.text = _sb.ToString();
            }

            for (int i = 0; i < _views.Length; i++)
            {
                var v = _views[i];
                var draft = _round.GetDraft(v.Sim.Id);
                int sig = draft == null ? 0 : draft.ChosenIndex + 2;
                sig = sig * 31 + v.Focus;
                if (draft != null) for (int c = 0; c < draft.Cards.Count; c++) sig = sig * 31 + draft.Cards[c].GetInstanceID();
                if (sig == v.DraftSig) continue;
                v.DraftSig = sig;

                _sb.Clear().Append(v.Name);
                if (v.Sim.Id == _keyboardPlayerId) _sb.Append("  (").Append(UiStrings.KeyboardHint).Append(')');
                v.DraftHeader.text = _sb.ToString();

                for (int c = 0; c < CardsPerRow; c++)
                {
                    var cv = v.Cards[c];
                    bool has = draft != null && c < draft.Cards.Count;
                    cv.Border.gameObject.SetActive(has);
                    if (!has) continue;
                    var def = draft.Cards[c];
                    bool chosen = draft.ChosenIndex == c;
                    bool dimmed = draft.HasChosen && !chosen;
                    bool focused = !draft.HasChosen && v.Focus == c;
                    var border = focused ? UiStyle.Text : UiStyle.Frame(def.rarity, Time.unscaledTime);
                    cv.FrameRarity = def.rarity;
                    cv.Lit = focused;
                    cv.Dimmed = dimmed;
                    cv.Border.color = dimmed ? border * UiStyle.Dimmed : border;
                    cv.Background.color = chosen || focused ? UiStyle.CardChosen : UiStyle.Card;
                    cv.Background.rectTransform.offsetMin = new Vector2(chosen || focused ? 0f : 6f, chosen || focused ? 0f : 6f);
                    cv.Background.rectTransform.offsetMax = new Vector2(chosen || focused ? 0f : -6f, chosen || focused ? 0f : -6f);
                    _sb.Clear();
                    AugmentationTexts.AppendName(_sb, def.id);
                    cv.Label.text = _sb.ToString();
                    cv.Label.color = dimmed ? UiStyle.TextDim : v.Color;
                    _sb.Clear();
                    AugmentationTexts.AppendRarityName(_sb, def.rarity);
                    int owned = OwnedLevel(v.Sim, def);
                    if (owned > 0) _sb.Append(UiStrings.RarityLevelSeparator).AppendFormat(UiStrings.LevelFormat, owned + 1);
                    cv.Rarity.text = _sb.ToString();
                    _sb.Clear();
                    AugmentationTexts.AppendDescription(_sb, def.id);
                    cv.Desc.text = _sb.ToString();
                    cv.Desc.color = dimmed ? UiStyle.TextDim : UiStyle.Text;
                    cv.Number.text = v.Sim.Id == _keyboardPlayerId ? (c + 1).ToString() : "";
                }
            }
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
            t.font = _font;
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
