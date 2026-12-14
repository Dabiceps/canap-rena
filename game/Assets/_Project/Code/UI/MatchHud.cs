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
        const int CardsPerRow = 3;
        const float RowHeight = 220f, CardWidth = 480f, CardHeight = 160f, CardGap = 20f, Margin = 30f;

        sealed class CardView
        {
            public Image Border, Background;
            public Text Label, Rarity, Desc, Number;
        }

        sealed class PlayerView
        {
            public PlayerSimulation Sim;
            public Color Color;
            public string Name;
            public Text Score, Loadout, DraftHeader;
            public CardView[] Cards = new CardView[CardsPerRow];
            public int ScoreSig = int.MinValue, LoadoutSig = int.MinValue, DraftSig = int.MinValue;
            public int Focus = -1;
        }

        RoundController _round;
        PlayerView[] _views;
        int _keyboardPlayerId = -1;
        Font _font;
        Text _header, _draftTitle, _draftTimer, _endTitle, _endScore, _endHint;
        GameObject _draftPanel, _endPanel;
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
            BuildEnd();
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
                for (int c = 0; c < CardsPerRow; c++)
                {
                    float x = Margin + c * (CardWidth + CardGap);
                    var cv = new CardView();
                    cv.Border = MakeImage(panel, "Card" + i + "_" + c, UiStyle.Text, TopLeft(x, top - 38f, CardWidth, CardHeight));
                    cv.Background = MakeImage(cv.Border.transform, "Bg", UiStyle.Card, Stretch(6f));
                    cv.Label = MakeText(cv.Background.transform, "Label", 30, TextAnchor.UpperCenter, UiStyle.Text, TopLeft(50f, -8f, CardWidth - 130f, 40f));
                    cv.Rarity = MakeText(cv.Background.transform, "Rarity", 18, TextAnchor.UpperRight, UiStyle.TextDim, TopLeft(CardWidth - 190f, -10f, 170f, 26f));
                    cv.Desc = MakeText(cv.Background.transform, "Desc", 22, TextAnchor.UpperCenter, UiStyle.Text, TopLeft(16f, -58f, CardWidth - 44f, 90f));
                    cv.Number = MakeText(cv.Background.transform, "Number", 24, TextAnchor.UpperLeft, UiStyle.TextDim, TopLeft(10f, -6f, 60f, 30f));
                    v.Cards[c] = cv;
                }
            }
            _draftPanel.SetActive(false);
        }

        void BuildEnd()
        {
            _endPanel = MakeImage(transform, "EndPanel", UiStyle.Panel, Centered(1000f, 360f)).gameObject;
            var panel = (RectTransform)_endPanel.transform;
            _endTitle = MakeText(panel, "Title", 64, TextAnchor.MiddleCenter, UiStyle.Text, TopLeft(0f, -30f, 1000f, 110f));
            _endScore = MakeText(panel, "Score", 40, TextAnchor.MiddleCenter, UiStyle.Text, TopLeft(0f, -150f, 1000f, 80f));
            _endHint = MakeText(panel, "Hint", 32, TextAnchor.MiddleCenter, UiStyle.TextDim, TopLeft(0f, -260f, 1000f, 60f));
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
            if (draft) UpdateDraft();

            bool end = phase == RoundPhase.MatchEnd;
            if (_endPanel.activeSelf != end) _endPanel.SetActive(end);
            if (end) UpdateEnd();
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
                    var border = focused ? UiStyle.Text : UiStyle.Rarity(def.rarity);
                    cv.Border.color = dimmed ? border * UiStyle.Dimmed : border;
                    cv.Background.color = chosen || focused ? UiStyle.CardChosen : UiStyle.Card;
                    cv.Background.rectTransform.offsetMin = new Vector2(chosen || focused ? 0f : 6f, chosen || focused ? 0f : 6f);
                    cv.Background.rectTransform.offsetMax = new Vector2(chosen || focused ? 0f : -6f, chosen || focused ? 0f : -6f);
                    _sb.Clear();
                    AugmentationTexts.AppendName(_sb, def.id);
                    cv.Label.text = _sb.ToString();
                    cv.Label.color = dimmed ? UiStyle.TextDim : v.Color;
                    _sb.Clear();
                    if (def.rarity != null) AugmentationTexts.AppendReadable(_sb, def.rarity.id, UiStrings.RarityIdPrefix);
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
