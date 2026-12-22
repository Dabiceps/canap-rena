using CanapRena.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CanapRena.UI
{
    /// <summary>
    /// "Who fights" screen in the La lame style (uGUI built in code): a title and a count at the top left, a hint line at the top
    /// right, and 4 slots at the bottom. A free slot invites to join (with the key of the device in use), a taken slot is steel and
    /// shows the colour name, the device and "Prêt". Texts change only when the value changes.
    /// </summary>
    public sealed class LobbyScreen : MonoBehaviour
    {
        public const int SlotCount = 4;
        const float SlotWidth = 408f, SlotHeight = 196f, SlotStep = 456f, SlotLeft = 72f, SlotTop = 836f;

        sealed class SlotView
        {
            public Image Plate, Mark;
            public Text Name, Device, Status, MarkNumber;
            public HintBar Join;
            public bool Joined = true;
            public string DeviceLabel = "\u0001";
            public InputFamily Family = (InputFamily)(-1);
        }

        readonly SlotView[] _slots = new SlotView[SlotCount];
        Text _title, _sub;
        HintBar _hint;
        GameObject _root;
        int _ready = -1;
        InputFamily _family;
        HintItem[] _hintItems;

        public string Subtitle => _sub.text;
        public string HintText => _hint.Plain;

        /// <summary>Creates the (hidden) lobby under <paramref name="parent"/>. Solid = night background (menu flow); otherwise a veil over the game.</summary>
        public static LobbyScreen Create(Transform parent, bool solid = false)
        {
            var go = new GameObject("LobbyScreen", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var screen = go.AddComponent<LobbyScreen>();
            screen.Build(solid);
            return screen;
        }

        public void Show(bool visible)
        {
            if (_root != null && _root.activeSelf != visible) _root.SetActive(visible);
        }

        public void SetSlot(int slot, bool joined, string deviceLabel) => SetSlot(slot, joined, deviceLabel, _family);

        /// <param name="family">Keys to show on this slot: its own device once joined, the device in use while free.</param>
        public void SetSlot(int slot, bool joined, string deviceLabel, InputFamily family)
        {
            if (slot < 0 || slot >= SlotCount) return;
            var v = _slots[slot];
            if (v == null) return;
            string label = deviceLabel ?? "";
            if (v.Joined == joined && v.DeviceLabel == label && v.Family == family) return;
            v.Joined = joined;
            v.DeviceLabel = label;
            v.Family = family;
            var color = PlayerPalette.Get(slot);
            v.Plate.sprite = UiShapes.SlotPlate(Mathf.RoundToInt(SlotWidth), Mathf.RoundToInt(SlotHeight), joined);
            v.Name.color = joined ? UiStyle.Ink : UiStyle.Bone;
            v.Device.color = joined ? UiStyle.Ink : UiStyle.SteelDeep;
            v.Device.text = joined ? label : UiStrings.LobbyFree;
            v.Status.gameObject.SetActive(joined);
            v.Status.text = UiStrings.LobbyReady;
            v.Join.gameObject.SetActive(!joined);
            if (!joined) v.Join.Set(family, new HintItem(HintAction.Confirm, UiStrings.LobbyJoinLine));
            v.Mark.color = color;
        }

        /// <summary>Title and count of the page (menu flow).</summary>
        public void SetHeader(string title, string sub)
        {
            _title.text = title ?? "";
            _sub.text = sub ?? "";
        }

        /// <summary>Free hint line at the top right (menu flow: continue / leave).</summary>
        public void SetHint(InputFamily family, params HintItem[] items)
        {
            _ready = -1;
            _family = family;
            _hintItems = items;
            _hint.Set(family, items);
            _hint.AlignRight(1840f);
        }

        public void SetFamily(InputFamily family)
        {
            if (family == _family || _hintItems == null) return;
            SetHint(family, _hintItems);
        }

        /// <summary>Dev lobby: the hint says whether the match can start.</summary>
        public void SetReady(bool canStart)
        {
            int sig = canStart ? 1 : 0;
            if (sig == _ready) return;
            _ready = sig;
            _sub.text = canStart ? UiStrings.LobbyStartHint : UiStrings.LobbyNeedPlayers;
        }

        void Build(bool solid)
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
            bg.color = solid ? UiStyle.Night : UiStyle.LobbyDim;
            bg.raycastTarget = false;

            _title = MakeText(rootRt, "Title", UiStyle.SizeMenuTitle, TextAnchor.MiddleLeft, UiStyle.Bone, 96f, 64f, 1400f, 124f);
            _title.font = UiStyle.TitleFont;
            _title.fontStyle = UiStyle.TitleStyle;
            _title.text = UiStrings.LobbyWho;
            _sub = MakeText(rootRt, "Sub", 32, TextAnchor.MiddleLeft, UiStyle.SteelShade, 98f, 176f, 1200f, 48f);
            _hint = HintBar.Create(rootRt, new Vector2(1840f, 96f));

            for (int i = 0; i < SlotCount; i++)
            {
                var v = new SlotView();
                float x = SlotLeft + i * SlotStep;
                var plate = new GameObject("Slot" + i, typeof(RectTransform), typeof(Image));
                plate.transform.SetParent(rootRt, false);
                Place((RectTransform)plate.transform, x, SlotTop, SlotWidth, SlotHeight);
                v.Plate = plate.GetComponent<Image>();
                v.Plate.raycastTarget = false;
                var parent = plate.transform;

                var mark = new GameObject("Mark", typeof(RectTransform), typeof(Image));
                mark.transform.SetParent(parent, false);
                Place((RectTransform)mark.transform, 28f, 52f, 40f, 40f);
                v.Mark = mark.GetComponent<Image>();
                v.Mark.raycastTarget = false;
                v.MarkNumber = MakeText(mark.transform, "N", 26, TextAnchor.MiddleCenter, UiStyle.Ink, 0f, 0f, 40f, 40f);
                v.MarkNumber.text = (i + 1).ToString();
                v.Name = MakeText(parent, "Name", UiStyle.SizeSlotName, TextAnchor.MiddleLeft, UiStyle.Bone, 82f, 46f, 310f, 52f);
                v.Name.text = PlayerPalette.Name(i);
                v.Device = MakeText(parent, "Device", UiStyle.SizeSlotDevice - 4, TextAnchor.MiddleLeft, UiStyle.SteelDeep, 28f, 104f, 360f, 36f);
                v.Status = MakeText(parent, "Status", 32, TextAnchor.MiddleLeft, UiStyle.Ink, 28f, 142f, 360f, 44f);
                v.Join = HintBar.Create(parent, new Vector2(28f, 164f));
                _slots[i] = v;
                SetSlot(i, false, "", InputFamily.Keyboard);
            }

            _family = InputFamily.Keyboard;
            _sub.text = UiStrings.LobbyNeedPlayers;
            _root.SetActive(false);
        }

        static void Place(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
        }

        static Text MakeText(Transform parent, string name, int size, TextAnchor anchor, Color color, float x, float y, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            Place((RectTransform)go.transform, x, y, w, h);
            var t = go.GetComponent<Text>();
            t.font = UiStyle.BodyFont;
            t.fontStyle = UiStyle.BodyStyle;
            t.fontSize = size;
            t.alignment = anchor;
            t.color = color;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }
    }
}
