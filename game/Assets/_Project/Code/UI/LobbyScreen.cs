using CanapRena.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CanapRena.UI
{
    /// <summary>
    /// "Who fights" screen (uGUI built in code) on the floor: a title and a count at the top left, a hint line at the top right, and
    /// 4 seats standing on the floor. A taken seat has its ring in the player colour with the 3D hero in it, the colour name and "Prêt"
    /// under it; a free seat has a dashed ring, no hero, and the key that joins. Under each name two lines are kept free (colour and
    /// skin to choose later, see <see cref="SetDetails"/>): nothing is shown in them yet. Texts change only when the value changes.
    /// </summary>
    public sealed partial class LobbyScreen : MonoBehaviour
    {
        public const int SlotCount = 4;
        // the seats: ring centres on the 1080p canvas (the floor of docs/art/ui/fonds.js, "sol"), 130 px half width
        static readonly Vector2[] Rings = { new Vector2(390f, 720f), new Vector2(770f, 720f), new Vector2(1150f, 720f), new Vector2(1530f, 720f) };
        const int RingRx = 130;
        const float NameTop = 800f, StatusTop = 868f, DetailTop = 922f, DetailStep = 44f, HeroScale = 180f;

        sealed class SlotView
        {
            public Image Mark;
            public Text Name, Status, MarkNumber, Detail1, Detail2, ArrowL, ArrowR;
            public HintBar Join;
            public bool Joined = true;
            public int ColorIndex = -1;
            public string DeviceLabel = "\u0001";
            public InputFamily Family = (InputFamily)(-1);
        }

        readonly SlotView[] _slots = new SlotView[SlotCount];
        Text _title, _sub;
        HintBar _hint;
        GameObject _root;
        MenuDecor _decor;
        int _ready = -1;
        InputFamily _family;
        HintItem[] _hintItems;

        public string Subtitle => _sub.text;
        public string HintText => _hint.Plain;
        /// <summary>The floor, rings and heroes of this screen.</summary>
        public MenuDecor Decor => _decor;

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
            int colorIndex = PlayerPalette.IndexOf(slot);
            if (v.Joined == joined && v.DeviceLabel == label && v.Family == family && v.ColorIndex == colorIndex) return;
            v.ColorIndex = colorIndex;
            v.Joined = joined;
            v.DeviceLabel = label;
            v.Family = family;
            var color = PlayerPalette.Get(slot);
            _decor.SetSeat(slot, Rings[slot], RingRx, joined ? color : (Color?)null, joined ? SeatLook.Of(slot) : (SeatLook?)null);
            v.Name.text = PlayerPalette.Name(slot); // the colour and its name follow the choice of the player
            v.Name.color = joined ? UiStyle.Bone : UiStyle.SteelDeep;
            float half = v.Name.preferredWidth * 0.5f;
            var markRt = (RectTransform)v.Mark.transform;
            markRt.anchoredPosition = new Vector2(190f - half - 52f, markRt.anchoredPosition.y);
            // the colour can be changed while the player is on the seat: two discreet arrows around the name (the name itself stays centred)
            v.ArrowL.gameObject.SetActive(joined);
            v.ArrowR.gameObject.SetActive(joined);
            ((RectTransform)v.ArrowL.transform).anchoredPosition = new Vector2(190f - half - 52f - 44f, -4f);
            ((RectTransform)v.ArrowR.transform).anchoredPosition = new Vector2(190f + half + 18f, -4f);
            v.Status.gameObject.SetActive(joined);
            v.Status.text = UiStrings.LobbyReady;
            v.Join.gameObject.SetActive(!joined);
            if (!joined)
            {
                v.Join.Set(family, new HintItem(HintAction.Confirm, UiStrings.LobbyJoinLine));
                v.Join.AlignCentre(Rings[slot].x);
            }
            v.Mark.color = color;
        }

        /// <summary>The two lines kept under the name of a seat (colour and skin, later). Empty text hides a line. Not used yet.</summary>
        public void SetDetails(int slot, string line1, string line2)
        {
            if (slot < 0 || slot >= SlotCount) return;
            var v = _slots[slot];
            v.Detail1.text = line1 ?? "";
            v.Detail2.text = line2 ?? "";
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

            _decor = MenuDecor.Create(rootRt);
            _decor.SetFloor(960f, 720f, 1100f);
            _decor.SetScale(HeroScale);

            _title = MakeText(rootRt, "Title", UiStyle.SizeMenuTitle, TextAnchor.MiddleLeft, UiStyle.Bone, 96f, 64f, 1400f, 124f);
            _title.font = UiStyle.TitleFont;
            _title.fontStyle = UiStyle.TitleStyle;
            _title.text = UiStrings.LobbyWho;
            _sub = MakeText(rootRt, "Sub", 32, TextAnchor.MiddleLeft, UiStyle.SteelShade, 98f, 176f, 1200f, 48f);
            _hint = HintBar.Create(rootRt, new Vector2(1840f, 96f));

            for (int i = 0; i < SlotCount; i++)
            {
                var v = new SlotView();
                float cx = Rings[i].x;
                var seat = new GameObject("Seat" + i, typeof(RectTransform));
                seat.transform.SetParent(rootRt, false);
                var seatRt = (RectTransform)seat.transform;
                Place(seatRt, cx - 190f, NameTop, 380f, 300f);
                var parent = seat.transform;

                // the name is centred under the ring, its number plate sits just before it
                v.Name = MakeText(parent, "Name", 52, TextAnchor.MiddleCenter, UiStyle.Bone, 0f, 0f, 380f, 60f);
                v.Name.text = PlayerPalette.Name(i);
                var mark = new GameObject("Mark", typeof(RectTransform), typeof(Image));
                mark.transform.SetParent(parent, false);
                float markX = 190f - v.Name.preferredWidth * 0.5f - 52f;
                Place((RectTransform)mark.transform, markX, 10f, 40f, 40f);
                v.Mark = mark.GetComponent<Image>();
                v.Mark.raycastTarget = false;
                v.MarkNumber = MakeText(mark.transform, "N", 26, TextAnchor.MiddleCenter, UiStyle.Ink, 0f, 0f, 40f, 40f);
                v.MarkNumber.text = (i + 1).ToString();
                // "Prêt" is centred under the name (the mockup had it on the left)
                v.Status = MakeText(parent, "Status", 34, TextAnchor.MiddleCenter, UiStyle.Bone, 0f, StatusTop - NameTop, 380f, 44f);
                v.Join = HintBar.Create(rootRt, new Vector2(cx, StatusTop + 26f));
                v.ArrowL = MakeText(parent, "ArrowL", 40, TextAnchor.MiddleCenter, UiStyle.SteelDeep, 0f, 0f, 34f, 60f);
                v.ArrowL.text = "<";
                v.ArrowR = MakeText(parent, "ArrowR", 40, TextAnchor.MiddleCenter, UiStyle.SteelDeep, 0f, 0f, 34f, 60f);
                v.ArrowR.text = ">";
                v.Detail1 = MakeText(parent, "Detail1", 30, TextAnchor.MiddleCenter, UiStyle.SteelDeep, 0f, DetailTop - NameTop, 380f, 40f);
                v.Detail2 = MakeText(parent, "Detail2", 30, TextAnchor.MiddleCenter, UiStyle.SteelDeep, 0f, DetailTop - NameTop + DetailStep, 380f, 40f);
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
