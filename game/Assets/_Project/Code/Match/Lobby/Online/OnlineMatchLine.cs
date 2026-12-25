using System;
using CanapRena.UI;
using UnityEngine;
using UnityEngine.UI;

namespace CanapRena.Match.Lobby
{
    /// <summary>The one line of an online match: who is awaited, who left, who is the host now, and who decides on the podium.</summary>
    public sealed class OnlineMatchLine : MonoBehaviour
    {
        const float UsualY = 250f, PodiumY = 1000f;

        Func<bool> _podium;
        GameObject _plate;
        Text _text;

        /// <summary>What it shows ("" = hidden).</summary>
        public string Shown { get; private set; } = "";

        public static OnlineMatchLine Create(Transform parent, Func<bool> podium)
        {
            var go = new GameObject("OnlineLine");
            go.transform.SetParent(parent, false);
            var line = go.AddComponent<OnlineMatchLine>();
            line._podium = podium;
            line.Build();
            return line;
        }

        void Build()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 130; // over the match, under the pause
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = UiStyle.ReferenceResolution;
            scaler.matchWidthOrHeight = 0.5f;
            _plate = new GameObject("Plate", typeof(RectTransform), typeof(Image));
            _plate.transform.SetParent(transform, false);
            var plate = _plate.GetComponent<Image>();
            plate.color = UiStyle.ScoreBack;
            plate.raycastTarget = false;
            var rt = (RectTransform)_plate.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(_plate.transform, false);
            _text = go.GetComponent<Text>();
            _text.font = UiStyle.BodyFont;
            _text.fontStyle = UiStyle.BodyStyle;
            _text.fontSize = 34;
            _text.alignment = TextAnchor.MiddleCenter;
            _text.color = UiStyle.Bone;
            _text.supportRichText = false; // a player's name is only text
            _text.horizontalOverflow = HorizontalWrapMode.Overflow;
            _text.verticalOverflow = VerticalWrapMode.Overflow;
            _text.raycastTarget = false;
            _plate.SetActive(false);
        }

        void Update()
        {
            var net = OnlineServices.Current;
            bool podium = _podium();
            string line = "";
            if (net.Phase == OnlinePhase.Loading) { string who = net.WaitingFor; if (who != "") line = string.Format(UiStrings.OnlineWaitingFormat, who); }
            else if (net.Phase == OnlinePhase.Playing) line = net.Notice != "" ? net.Notice : podium ? net.IsHost ? UiStrings.OnlineBackToLobby : UiStrings.OnlineHostChooses : "";
            if (line == Shown) return;
            Shown = line;
            _text.text = line;
            _plate.SetActive(line != "");
            var rt = (RectTransform)_plate.transform;
            rt.anchoredPosition = new Vector2(0f, -(podium ? PodiumY : UsualY));
            rt.sizeDelta = new Vector2(_text.preferredWidth + 56f, 60f);
        }
    }
}
