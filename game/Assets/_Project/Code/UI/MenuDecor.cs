using UnityEngine;
using UnityEngine.UI;

namespace CanapRena.UI
{
    /// <summary>
    /// The common background of the menus: the floor in fine lines (<see cref="MenuFloor"/>), the rings of the seats and the 3D heroes in
    /// them. A screen picks the floor and puts the seats it needs; no picture is involved. Rings are drawn under the heroes.
    /// </summary>
    public sealed class MenuDecor : MonoBehaviour
    {
        public const int Seats = 4;

        sealed class Seat
        {
            public Image Ring;
            public int Rx;
            public bool Taken;
        }

        Image _floor;
        SeatStage _stage;
        readonly Seat[] _seat = new Seat[Seats];

        public SeatStage Stage => _stage;

        /// <summary>Creates the decor as the first child of <paramref name="parent"/> (behind the rest).</summary>
        public static MenuDecor Create(Transform parent, bool behind = true)
        {
            var go = new GameObject("Decor", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            if (behind) go.transform.SetAsFirstSibling();
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var decor = go.AddComponent<MenuDecor>();
            decor.Build(rt);
            return decor;
        }

        void Build(RectTransform rt)
        {
            _floor = NewImage(rt, "Floor");
            _floor.rectTransform.anchorMin = Vector2.zero;
            _floor.rectTransform.anchorMax = Vector2.one;
            _floor.rectTransform.offsetMin = _floor.rectTransform.offsetMax = Vector2.zero;
            for (int i = 0; i < Seats; i++)
            {
                var ring = NewImage(rt, "Ring" + i);
                ring.rectTransform.anchorMin = ring.rectTransform.anchorMax = new Vector2(0f, 1f);
                ring.gameObject.SetActive(false);
                _seat[i] = new Seat { Ring = ring };
            }
            _stage = SeatStage.Create(rt);
            _floor.gameObject.SetActive(false);
        }

        static Image NewImage(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.raycastTarget = false;
            return img;
        }

        /// <summary>The floor lines around a centre (1080p pixels), fading out at <paramref name="radius"/>.</summary>
        public void SetFloor(float cx, float cy, float radius)
        {
            _floor.sprite = MenuFloor.Floor(cx, cy, radius);
            _floor.gameObject.SetActive(true);
        }

        public void HideFloor() => _floor.gameObject.SetActive(false);

        /// <summary>Scale of the heroes (pixels per unit): 180 is the lobby, about 280 px high.</summary>
        public void SetScale(float pixelsPerUnit) => _stage.SetView(pixelsPerUnit);

        /// <summary>
        /// A seat: its ring (centre and half width in 1080p pixels), taken or free, in a colour, with a hero standing in it or not.
        /// A free seat has a dashed grey ring when <paramref name="color"/> is null.
        /// </summary>
        public void SetSeat(int slot, Vector2 centre, int ringRx, Color? color, SeatLook? hero)
        {
            if (slot < 0 || slot >= Seats) return;
            var s = _seat[slot];
            bool taken = color != null;
            if (s.Rx != ringRx || s.Taken != taken || s.Ring.sprite == null)
            {
                s.Rx = ringRx;
                s.Taken = taken;
                s.Ring.sprite = MenuFloor.Ring(ringRx, taken);
                s.Ring.rectTransform.sizeDelta = new Vector2(s.Ring.sprite.rect.width, s.Ring.sprite.rect.height);
            }
            s.Ring.color = taken ? color.Value : MenuFloor.FreeRing;
            s.Ring.rectTransform.anchoredPosition = new Vector2(centre.x, -centre.y);
            s.Ring.gameObject.SetActive(true);
            _stage.SetHero(slot, centre + new Vector2(0f, 8f), hero);
        }

        public void HideSeats()
        {
            for (int i = 0; i < Seats; i++) _seat[i].Ring.gameObject.SetActive(false);
            _stage.Clear();
        }

        public void HideAll()
        {
            HideFloor();
            HideSeats();
        }
    }
}
