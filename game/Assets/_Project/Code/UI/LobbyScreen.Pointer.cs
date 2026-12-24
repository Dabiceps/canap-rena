using UnityEngine;

namespace CanapRena.UI
{
    /// <summary>The mouse side of the lobby: which seat a point is on, which colour arrow, and a lit arrow under the pointer.</summary>
    public sealed partial class LobbyScreen
    {
        // a seat is the ring, the hero standing in it and the name under it (1080p canvas units, from the top left)
        const float SeatTop = 470f, SeatBottom = 970f, SeatHalfWidth = 190f, ArrowGrow = 26f;

        Canvas _canvas;
        int _hoverSlot = -1, _hoverDir;

        Canvas CanvasOf => _canvas != null ? _canvas : (_canvas = GetComponent<Canvas>());

        /// <summary>The seat under a screen point, -1 for none.</summary>
        public int SeatAt(Vector2 screen)
        {
            if (_root == null || !_root.activeInHierarchy) return -1;
            var p = UiPointer.ToCanvas((RectTransform)_root.transform, CanvasOf, screen);
            if (p.y < SeatTop || p.y > SeatBottom) return -1;
            for (int i = 0; i < SlotCount; i++)
                if (Mathf.Abs(p.x - Rings[i].x) <= SeatHalfWidth) return i;
            return -1;
        }

        /// <summary>The colour arrow of a seat that has a player, under a screen point: its seat, and -1 (left) or +1 (right); -1 / 0 for none.</summary>
        public int ArrowAt(Vector2 screen, out int dir)
        {
            dir = 0;
            if (_root == null || !_root.activeInHierarchy) return -1;
            for (int i = 0; i < SlotCount; i++)
            {
                var v = _slots[i];
                if (v == null || !v.Joined) continue;
                if (UiPointer.Over((RectTransform)v.ArrowL.transform, CanvasOf, screen, ArrowGrow)) { dir = -1; return i; }
                if (UiPointer.Over((RectTransform)v.ArrowR.transform, CanvasOf, screen, ArrowGrow)) { dir = 1; return i; }
            }
            return -1;
        }

        /// <summary>The seat whose arrow is lit (the mouse is on it); -1 puts every arrow back to its quiet colour.</summary>
        public void SetArrowHover(int slot, int dir)
        {
            if (slot == _hoverSlot && dir == _hoverDir) return;
            _hoverSlot = slot;
            _hoverDir = dir;
            for (int i = 0; i < SlotCount; i++)
            {
                var v = _slots[i];
                if (v == null) continue;
                v.ArrowL.color = i == slot && dir < 0 ? UiStyle.Bone : UiStyle.SteelDeep;
                v.ArrowR.color = i == slot && dir > 0 ? UiStyle.Bone : UiStyle.SteelDeep;
            }
        }

        /// <summary>Centre of a seat's arrow in screen pixels (tests, tools).</summary>
        public Vector2 ArrowCentre(int slot, int dir) => UiPointer.CentreOf((RectTransform)(dir < 0 ? _slots[slot].ArrowL : _slots[slot].ArrowR).transform, CanvasOf);

        /// <summary>Centre of a seat in screen pixels (tests, tools).</summary>
        public Vector2 SeatCentre(int slot) => UiPointer.ToScreen((RectTransform)_root.transform, CanvasOf, new Vector2(Rings[slot].x, (SeatTop + SeatBottom) * 0.5f));
    }
}
