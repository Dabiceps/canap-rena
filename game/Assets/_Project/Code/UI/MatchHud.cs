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
    public sealed partial class MatchHud : MonoBehaviour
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
        GameObject _endPanel, _votePanel;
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
            BuildQuarters(n);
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
            }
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
            if (_quarters.activeSelf != draft) _quarters.SetActive(draft);
            if (_top.activeSelf == draft) _top.SetActive(!draft); // the quarters cover the screen: round and scores step aside
            if (draft) UpdateQuarters();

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

                if (v.Loadout == null) continue; // the loadout line went with the old draft rows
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
