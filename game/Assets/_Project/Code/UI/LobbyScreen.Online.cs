using CanapRena.Core;
using UnityEngine;

namespace CanapRena.UI
{
    /// <summary>The online side of the lobby: the same four seats, with the pseudo of whoever sits there and whether they are ready.</summary>
    public sealed partial class LobbyScreen
    {
        string[] _onlineSig = new string[SlotCount];
        UnityEngine.UI.Text _note;

        /// <summary>One line under the code (who is missing, who left, who is waiting for whom). Empty hides it.</summary>
        public void SetNote(string text)
        {
            if (_note == null)
            {
                _note = MakeText(_root.transform, "Note", 30, TextAnchor.MiddleLeft, UiStyle.SteelDeep, 98f, 224f, 1500f, 44f);
            }
            _note.text = text ?? "";
            _note.gameObject.SetActive(!string.IsNullOrEmpty(text));
        }

        /// <summary>
        /// A seat of an online lobby. <paramref name="pseudo"/> replaces the colour name; the line under it says "Prêt", "Pas prêt", the host,
        /// or invites a friend when nobody sits there. Redrawn only when something changed.
        /// </summary>
        public void SetOnlineSeat(int slot, bool present, string pseudo, bool ready, bool host, bool local)
        {
            if (slot < 0 || slot >= SlotCount) return;
            var v = _slots[slot];
            if (v == null) return;
            string sig = present + "|" + pseudo + "|" + ready + "|" + host + "|" + local + "|" + PlayerPalette.IndexOf(slot);
            if (_onlineSig[slot] == sig) return;
            _onlineSig[slot] = sig;
            var color = PlayerPalette.Get(slot);
            v.DeviceLabel = "\u0002";
            v.Joined = present;
            _decor.SetSeat(slot, Rings[slot], RingRx, present ? color : (Color?)null, present ? SeatLook.Of(slot) : (SeatLook?)null);
            v.Name.text = present ? pseudo : "";
            v.Name.color = UiStyle.Bone;
            float half = v.Name.preferredWidth * 0.5f;
            var markRt = (RectTransform)v.Mark.transform;
            markRt.anchoredPosition = new Vector2(190f - half - 52f, markRt.anchoredPosition.y);
            v.Mark.gameObject.SetActive(present);
            v.Mark.color = color;
            v.ArrowL.gameObject.SetActive(false);
            v.ArrowR.gameObject.SetActive(false);
            v.Join.gameObject.SetActive(false);
            v.Status.gameObject.SetActive(true);
            v.Status.text = !present ? UiStrings.OnlineInviteSeat : ready ? UiStrings.LobbyReady : UiStrings.LobbyNotReady;
            v.Status.color = !present ? UiStyle.SteelDeep : ready ? UiStyle.Bone : UiStyle.SteelShade;
            v.Detail1.text = present && host ? UiStrings.OnlineHost : present && local ? UiStrings.OnlineYou : "";
            v.Detail2.text = "";
        }

        /// <summary>Forgets the online drawing of the seats (the local lobby draws them again with SetSlot).</summary>
        public void ClearOnlineSeats()
        {
            for (int i = 0; i < SlotCount; i++)
            {
                _onlineSig[i] = null;
                var v = _slots[i];
                if (v == null) continue;
                v.Detail1.text = "";
                v.Mark.gameObject.SetActive(true);
                v.DeviceLabel = "\u0001";
            }
        }
    }
}
