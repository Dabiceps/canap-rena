using CanapRena.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CanapRena.UI
{
    /// <summary>
    /// "Press to join" screen (uGUI built in code): 4 slots in the player colours. An empty slot invites to join, a joined
    /// slot shows the colour name and the device, and a hint appears once the match can start. Texts change only when the value changes.
    /// </summary>
    public sealed class LobbyScreen : MonoBehaviour
    {
        public const int SlotCount = 4;
        const float SlotWidth = UiStyle.SlotWidth, SlotHeight = UiStyle.SlotHeight, SlotGap = UiStyle.SlotGap;

        sealed class SlotView
        {
            public Image Border, Background;
            public Text Title, Device;
            public bool Joined = true;
            public string DeviceLabel = "\u0001";
        }

        readonly SlotView[] _slots = new SlotView[SlotCount];
        Text _hint;
        GameObject _root;
        int _ready = -1;

        /// <summary>Creates the (hidden) lobby under <paramref name="parent"/>.</summary>
        public static LobbyScreen Create(Transform parent)
        {
            var go = new GameObject("LobbyScreen", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var screen = go.AddComponent<LobbyScreen>();
            screen.Build();
            return screen;
        }

        public void Show(bool visible)
        {
            if (_root != null && _root.activeSelf != visible) _root.SetActive(visible);
        }

        public void SetSlot(int slot, bool joined, string deviceLabel)
        {
            if (slot < 0 || slot >= SlotCount) return;
            var v = _slots[slot];
            if (v == null) return;
            string label = deviceLabel ?? "";
            if (v.Joined == joined && v.DeviceLabel == label) return;
            v.Joined = joined;
            v.DeviceLabel = label;
            var color = PlayerPalette.Get(slot);
            v.Border.color = joined ? color : color * UiStyle.Dimmed;
            v.Background.color = joined ? UiStyle.CardChosen : UiStyle.Card;
            v.Title.color = joined ? color : UiStyle.TextDim;
            v.Title.text = joined ? PlayerPalette.Name(slot) : UiStrings.LobbyJoinPrompt;
            v.Device.text = joined ? label : "";
        }

        /// <summary>Free hint line (menu flow: continue / back).</summary>
        public void SetHint(string text, bool active)
        {
            _ready = -1;
            _hint.text = text ?? "";
            _hint.color = active ? UiStyle.Text : UiStyle.TextDim;
        }

        public void SetReady(bool canStart)
        {
            int sig = canStart ? 1 : 0;
            if (sig == _ready) return;
            _ready = sig;
            _hint.text = canStart ? UiStrings.LobbyStartHint : UiStrings.LobbyNeedPlayers;
            _hint.color = canStart ? UiStyle.Text : UiStyle.TextDim;
        }

        void Build()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 110;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = UiStyle.ReferenceResolution;
            scaler.matchWidthOrHeight = 0.5f;

            _root = new GameObject("Root", typeof(RectTransform), typeof(Image));
            _root.transform.SetParent(transform, false);
            var rootRt = (RectTransform)_root.transform;
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = rootRt.offsetMax = Vector2.zero;
            var bg = _root.GetComponent<Image>();
            bg.color = UiStyle.LobbyDim;
            bg.raycastTarget = false;

            var title = MakeText(rootRt, "Title", UiStyle.SizeLobbyTitle, TextAnchor.MiddleCenter, UiStyle.Text, Anchored(new Vector2(0.5f, 0.5f), new Vector2(0f, 230f), new Vector2(1400f, 110f)));
            title.text = UiStrings.LobbyTitle;

            float total = SlotCount * SlotWidth + (SlotCount - 1) * SlotGap;
            for (int i = 0; i < SlotCount; i++)
            {
                var v = new SlotView();
                float x = -total * 0.5f + SlotWidth * 0.5f + i * (SlotWidth + SlotGap);
                var border = new GameObject("Slot" + i, typeof(RectTransform), typeof(Image));
                border.transform.SetParent(rootRt, false);
                Place((RectTransform)border.transform, Anchored(new Vector2(0.5f, 0f), new Vector2(x, UiStyle.SlotBottom), new Vector2(SlotWidth, SlotHeight)));
                v.Border = border.GetComponent<Image>();
                v.Border.raycastTarget = false;

                var back = new GameObject("Bg", typeof(RectTransform), typeof(Image));
                back.transform.SetParent(border.transform, false);
                var brt = (RectTransform)back.transform;
                brt.anchorMin = Vector2.zero;
                brt.anchorMax = Vector2.one;
                brt.offsetMin = new Vector2(6f, 6f);
                brt.offsetMax = new Vector2(-6f, -6f);
                v.Background = back.GetComponent<Image>();
                v.Background.sprite = UiStyle.BoxSprite;
                v.Background.raycastTarget = false;

                v.Title = MakeText(back.transform, "Title", UiStyle.SizeSlotName, TextAnchor.MiddleCenter, UiStyle.TextDim, Anchored(new Vector2(0.5f, 0.5f), new Vector2(0f, 30f), new Vector2(SlotWidth - 40f, 130f)));
                v.Device = MakeText(back.transform, "Device", UiStyle.SizeSlotDevice, TextAnchor.MiddleCenter, UiStyle.TextDim, Anchored(new Vector2(0.5f, 0.5f), new Vector2(0f, -70f), new Vector2(SlotWidth - 40f, 60f)));
                _slots[i] = v;
                SetSlot(i, false, "");
            }

            _hint = MakeText(rootRt, "Hint", UiStyle.SizeLobbyHint, TextAnchor.MiddleCenter, UiStyle.TextDim, Anchored(new Vector2(0.5f, 0f), new Vector2(0f, UiStyle.SlotBottom + SlotHeight + 30f), new Vector2(1600f, 80f)));
            SetReady(false);
            _root.SetActive(false);
        }

        struct Rect2 { public Vector2 Anchor, Position, Size; }

        static Rect2 Anchored(Vector2 anchor, Vector2 position, Vector2 size) => new Rect2 { Anchor = anchor, Position = position, Size = size };

        static void Place(RectTransform rt, Rect2 r)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = r.Anchor;
            rt.anchoredPosition = r.Position;
            rt.sizeDelta = r.Size;
        }

        Text MakeText(Transform parent, string name, int size, TextAnchor anchor, Color color, Rect2 rect)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            Place((RectTransform)go.transform, rect);
            var t = go.GetComponent<Text>();
            t.font = UiStyle.Font;
            t.fontStyle = UiStyle.TextStyle;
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
