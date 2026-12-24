using System.Collections.Generic;
using CanapRena.Core;
using CanapRena.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace CanapRena.UI
{
    /// <summary>The timer of a fight, the score between the rounds and the podium: "La lame" (docs/art/ui: combat, podium).</summary>
    public sealed partial class MatchHud
    {
        const float RowStepY = 98f, RowBladeH = 80f, RowMinW = 320f, RowMaxExtra = 560f;

        sealed class ScoreRow
        {
            public RectTransform Root;
            public Image Guard, Blade;
            public Text Label;
        }

        // ---- the timer ---------------------------------------------------------------------------------------------

        Image _chronoPlate;
        Text _chronoText;
        int _chronoSig = int.MinValue;

        void BuildChrono()
        {
            _chronoPlate = MakeImage(transform, "Chrono", Color.white, TopCentre(0f, 260f, 66f));
            _chronoPlate.sprite = UiShapes.Chrono(260, 66);
            _chronoText = MakeText(_chronoPlate.transform, "Time", 40, TextAnchor.MiddleCenter, UiStyle.Bone, TopLeft(0f, -2f, 260f, 52f));
            _chronoText.font = UiStyle.TitleFont;
            _chronoText.fontStyle = UiStyle.TitleStyle;
            _chronoText.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        void UpdateChrono(RoundPhase phase)
        {
            bool show = phase == RoundPhase.Countdown || phase == RoundPhase.Active || phase == RoundPhase.SuddenDeath || phase == RoundPhase.RoundEnd;
            if (_chronoPlate.gameObject.activeSelf != show) _chronoPlate.gameObject.SetActive(show);
            if (!show) return;
            int seconds = Mathf.FloorToInt(Mathf.Max(0f, _round.RoundTime));
            int sig = (int)phase * 100000 + (phase == RoundPhase.Active || phase == RoundPhase.RoundEnd ? seconds : 0);
            if (sig == _chronoSig) return;
            _chronoSig = sig;
            if (phase == RoundPhase.Countdown) _chronoText.text = UiStrings.PhaseCountdown;
            else if (phase == RoundPhase.SuddenDeath) _chronoText.text = UiStrings.PhaseSuddenDeath;
            else _chronoText.text = (seconds / 60) + ":" + (seconds % 60).ToString("00");
        }

        // ---- rows of blades (the score and the podium use the same) --------------------------------------------------

        ScoreRow[] BuildRows(Transform parent, float x, float y)
        {
            var rows = new ScoreRow[_views.Length];
            for (int i = 0; i < rows.Length; i++)
            {
                var row = new ScoreRow();
                var go = new GameObject("Row" + i, typeof(RectTransform));
                go.transform.SetParent(parent, false);
                row.Root = (RectTransform)go.transform;
                Apply(row.Root, TopLeft(x, -(y + i * RowStepY), 10f, RowBladeH));
                row.Guard = MakeImage(row.Root, "Guard", Color.white, TopLeft(-132f, 18f, 136f, RowBladeH + 36f));
                row.Blade = MakeImage(row.Root, "Blade", Color.white, TopLeft(0f, 0f, RowMinW, RowBladeH));
                row.Label = MakeText(row.Blade.transform, "Label", 42, TextAnchor.MiddleLeft, UiStyle.Ink, TopLeft(36f, -2f, 600f, RowBladeH));
                row.Label.font = UiStyle.TitleFont;
                row.Label.fontStyle = UiStyle.TitleStyle;
                row.Label.horizontalOverflow = HorizontalWrapMode.Overflow;
                go.SetActive(false);
                rows[i] = row;
            }
            return rows;
        }

        // The first row is the brightest steel; the length of a blade grows with the rounds won.
        void FillRows(ScoreRow[] rows, int[] ids, int[] scores)
        {
            int target = Mathf.Max(1, _round.RoundsToWin);
            for (int i = 0; i < rows.Length; i++)
            {
                var row = rows[i];
                bool has = ids != null && i < ids.Length;
                row.Root.gameObject.SetActive(has);
                if (!has) continue;
                var view = FindView(ids[i]);
                var color = view != null ? view.Color : PlayerPalette.Get(ids[i]);
                int score = scores[i];
                float w = RowMinW + RowMaxExtra * Mathf.Clamp01(score / (float)target);
                row.Guard.sprite = UiShapes.Guard((int)RowBladeH, color);
                row.Blade.sprite = UiShapes.Blade(Mathf.RoundToInt(w), (int)RowBladeH, i == 0 ? UiStyle.Steel : UiStyle.SteelShade, i == 0 ? UiStyle.SteelShade : UiStyle.SteelDeep);
                row.Blade.rectTransform.sizeDelta = new Vector2(w, RowBladeH);
                row.Label.text = (view != null ? view.Name : PlayerPalette.Name(ids[i])) + "   " + score;
            }
        }

        // Players from the best score to the worst (ties: lower id first); the winner of the match first when there is one.
        void Rank(int winnerId, out int[] ids, out int[] scores)
        {
            var list = new List<int>(_views.Length);
            for (int i = 0; i < _views.Length; i++) list.Add(_views[i].Sim.Id);
            list.Sort((a, b) =>
            {
                int sa = a == winnerId ? int.MaxValue : _round.GetScore(a);
                int sb = b == winnerId ? int.MaxValue : _round.GetScore(b);
                return sa != sb ? sb.CompareTo(sa) : a.CompareTo(b);
            });
            ids = list.ToArray();
            scores = new int[ids.Length];
            for (int i = 0; i < ids.Length; i++) scores[i] = _round.GetScore(ids[i]);
        }

        // ---- the score between the rounds ---------------------------------------------------------------------------

        GameObject _scorePanel;
        Text _scoreTitle, _scoreSub;
        ScoreRow[] _scoreRows;
        int _scoreSig = int.MinValue;
        int[] _scoresAtStart;

        void BuildScore()
        {
            _scorePanel = MakeImage(transform, "Score", UiStyle.Night, Stretch(0f)).gameObject;
            _scoreTitle = MakeText(_scorePanel.transform, "Title", 84, TextAnchor.UpperLeft, UiStyle.Bone, TopLeft(96f, -56f, 1080f, 110f));
            _scoreTitle.font = UiStyle.TitleFont;
            _scoreTitle.fontStyle = UiStyle.TitleStyle;
            _scoreSub = MakeText(_scorePanel.transform, "Sub", 32, TextAnchor.UpperLeft, UiStyle.TextDim, TopLeft(98f, -158f, 1000f, 44f));
            _scoreRows = BuildRows(_scorePanel.transform, 196f, 236f);
            _scoresAtStart = new int[Mathf.Max(8, _views.Length + 4)];
            _scorePanel.SetActive(false);
        }

        float _roundEndSince = -1f;
        const float RoundEndSlowMoSeconds = 0.6f;

        void UpdateScore(RoundPhase phase)
        {
            if (phase == RoundPhase.Countdown || phase == RoundPhase.Active)
                for (int i = 0; i < _views.Length; i++) if (_views[i].Sim.Id < _scoresAtStart.Length) _scoresAtStart[_views[i].Sim.Id] = _round.GetScore(_views[i].Sim.Id);
            // the score comes after the slow motion (0.6 s of real time): the last blow and the fall stay in view
            if (phase != RoundPhase.RoundEnd) _roundEndSince = -1f;
            else if (_roundEndSince < 0f) _roundEndSince = Time.unscaledTime;
            bool show = phase == RoundPhase.RoundEnd && _round.MatchWinnerId < 0 && Time.unscaledTime - _roundEndSince >= RoundEndSlowMoSeconds;
            if (_scorePanel.activeSelf != show) { _scorePanel.SetActive(show); _scoreSig = int.MinValue; }
            if (!show) return;
            int sig = _round.RoundNumber;
            for (int i = 0; i < _views.Length; i++) sig = sig * 31 + _round.GetScore(_views[i].Sim.Id);
            if (sig == _scoreSig) return;
            _scoreSig = sig;
            int winner = -1;
            for (int i = 0; i < _views.Length; i++)
            {
                int id = _views[i].Sim.Id;
                if (id < _scoresAtStart.Length && _round.GetScore(id) > _scoresAtStart[id]) winner = id;
            }
            var view = FindView(winner);
            _sb.Clear();
            if (view != null) _sb.AppendFormat(UiStrings.RoundWonFormat, view.Name); else _sb.Append(UiStrings.RoundDrawn);
            _scoreTitle.text = _sb.ToString();
            _sb.Clear().AppendFormat(UiStrings.ScoreTargetFormat, _round.RoundsToWin);
            _scoreSub.text = _sb.ToString();
            Rank(-1, out var ids, out var scores);
            FillRows(_scoreRows, ids, scores);
        }

        // ---- the podium ------------------------------------------------------------------------------------------------

        GameObject _endPanel;
        Text _endTitle;
        HintBar _endHint;
        bool _endHintVisible = true;
        InputFamily _endHintFamily = (InputFamily)(-1);
        ScoreRow[] _endRows;
        RectTransform _trophy;
        Image _trophyGuard;
        int _endSig = int.MinValue;

        void BuildEnd()
        {
            _endPanel = MakeImage(transform, "EndPanel", UiStyle.Night, Stretch(0f)).gameObject;
            var panel = (RectTransform)_endPanel.transform;
            _endTitle = MakeText(panel, "Title", 104, TextAnchor.UpperLeft, UiStyle.Bone, TopLeft(96f, -48f, 1700f, 140f));
            _endTitle.font = UiStyle.TitleFont;
            _endTitle.fontStyle = UiStyle.TitleStyle;
            _endRows = BuildRows(panel, 196f, 230f);
            // a big blade stands on the right, its guard in the colour of the winner
            var go = new GameObject("Trophy", typeof(RectTransform));
            go.transform.SetParent(panel, false);
            _trophy = (RectTransform)go.transform;
            _trophy.anchorMin = _trophy.anchorMax = new Vector2(0.5f, 0.5f);
            _trophy.pivot = new Vector2(0f, 0.5f);
            _trophy.sizeDelta = new Vector2(1000f, 140f);
            _trophy.anchoredPosition = new Vector2(520f, -520f);
            _trophy.localRotation = Quaternion.Euler(0f, 0f, 76f);
            _trophyGuard = MakeImage(_trophy, "Guard", Color.white, TopLeft(0f, 0f, 136f, 176f));
            var blade = MakeImage(_trophy, "Blade", Color.white, TopLeft(130f, -18f, 870f, 140f));
            blade.sprite = UiShapes.Blade(870, 140);
            _endHint = HintBar.Create(panel, new Vector2(96f, 1004f));
            _endPanel.SetActive(false);
        }

        /// <summary>"Entrée ou A : rejouer" under the podium (hidden when the menu flow offers its own choices).</summary>
        public void ShowReplayHint(bool visible)
        {
            _endHintVisible = visible;
            if (_endHint != null) _endHint.gameObject.SetActive(visible);
        }

        /// <summary>Called by the host when the match is won; the ranking is also rebuilt here from the scores, so this only makes sure the podium is fresh.</summary>
        public void ShowPodium(int[] playerIdsRanked, int[] scores) => _endSig = int.MinValue;

        // The keys of whoever plays with a pad (the keyboard when nobody does): the line says "Croix", "A" or "Entrée" as the other menus do.
        InputFamily ReplayFamily()
        {
            if (_quarterViews != null)
                for (int i = 0; i < _quarterViews.Length; i++)
                    if (_quarterViews[i].Family != InputFamily.Keyboard && _quarterViews[i].Family != InputFamily.Mouse) return _quarterViews[i].Family;
            return InputFamily.Keyboard;
        }

        void UpdateEnd(RoundPhase phase)
        {
            bool end = phase == RoundPhase.MatchEnd;
            if (_endPanel.activeSelf != end) { _endPanel.SetActive(end); _endSig = int.MinValue; }
            if (!end) return;
            if (_endHintVisible && ReplayFamily() != _endHintFamily) { _endHintFamily = ReplayFamily(); _endHint.Set(_endHintFamily, new HintItem(HintAction.Confirm, UiStrings.EndReplay)); }
            int winner = _round.MatchWinnerId;
            int sig = winner + 1;
            for (int i = 0; i < _views.Length; i++) sig = sig * 31 + _round.GetScore(_views[i].Sim.Id);
            if (sig == _endSig) return;
            _endSig = sig;
            var view = FindView(winner);
            _sb.Clear();
            if (view != null) _sb.AppendFormat(UiStrings.MatchWinnerFormat, view.Name); else _sb.Append(UiStrings.MatchDraw);
            _endTitle.text = _sb.ToString();
            Rank(winner, out var ids, out var scores);
            FillRows(_endRows, ids, scores);
            _trophyGuard.sprite = UiShapes.Guard(140, view != null ? view.Color : UiStyle.SteelShade);
        }
    }
}
