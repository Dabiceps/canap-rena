using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using UnityEngine;

namespace CanapRena.UI
{
    /// <summary>
    /// The mouse side of the choice screens (draft, "Sur quoi ?", crown vote): where a screen point lands. Geometry only: the host reads the
    /// mouse and decides what a click does, for the keyboard-and-mouse player's own quarter and nobody else's.
    /// </summary>
    public sealed partial class MatchHud
    {
        const float CardGrow = 8f, PortGrow = 6f, VoteGrow = 10f;

        Canvas _hudCanvas;
        Canvas HudCanvas => _hudCanvas != null ? _hudCanvas : (_hudCanvas = GetComponent<Canvas>());

        /// <summary>The offer under a screen point in a player's quarter (0-based, in the order shown), -1 for none.</summary>
        public int DraftCardAt(int playerId, Vector2 screen)
        {
            var q = FindQuarter(playerId);
            if (q == null || !q.Root.gameObject.activeInHierarchy) return -1;
            for (int c = 0; c < QCards; c++)
                if (UiPointer.Over(q.Cards[c].Root, HudCanvas, screen, CardGrow)) return c;
            return -1;
        }

        /// <summary>The action ("Sur quoi ?") under a screen point in a player's quarter; false when none.</summary>
        public bool DraftPortAt(int playerId, Vector2 screen, out Carrier carrier)
        {
            carrier = Carrier.Strike;
            var q = FindQuarter(playerId);
            if (q == null || !q.Root.gameObject.activeInHierarchy) return false;
            for (int p = 0; p < QPorts; p++)
            {
                if (!UiPointer.Over(q.Ports[p].Root, HudCanvas, screen, PortGrow)) continue;
                carrier = PortCarrier[p];
                return true;
            }
            return false;
        }

        /// <summary>Lights the action under the mouse a little; a negative index puts them all back.</summary>
        public void SetPortHover(int playerId, int portIndex)
        {
            var q = FindQuarter(playerId);
            if (q == null) return;
            for (int p = 0; p < QPorts; p++) q.Ports[p].Root.localScale = p == portIndex ? new Vector3(1.04f, 1.04f, 1f) : Vector3.one;
        }

        /// <summary>The index in <see cref="PortCarrier"/> order of an action (for <see cref="SetPortHover"/>); -1 when none.</summary>
        public static int PortIndexOf(Carrier carrier) => System.Array.IndexOf(PortCarrier, carrier);

        /// <summary>The item of the hint line of a quarter under a screen point (the way back, "Relancer"), -1 for none.</summary>
        public int DraftHintAt(int playerId, Vector2 screen)
        {
            var q = FindQuarter(playerId);
            if (q == null || !q.Root.gameObject.activeInHierarchy || q.Hint == null) return -1;
            return q.Hint.ItemAt(screen, HudCanvas);
        }

        /// <summary>The card of the crown vote under a screen point, -1 for none.</summary>
        public int VoteCardAt(Vector2 screen)
        {
            if (_votePanel == null || !_votePanel.activeInHierarchy) return -1;
            for (int c = 0; c < _voteCardCount; c++)
                if (UiPointer.Over(_voteCards[c].Card.rectTransform, HudCanvas, screen, VoteGrow)) return c;
            return -1;
        }

        // ---- positions for tests and tools (screen pixels) -----------------------------------------------------------

        public Vector2 DraftCardCentre(int playerId, int index) => UiPointer.CentreOf(FindQuarter(playerId).Cards[index].Root, HudCanvas);
        public Vector2 DraftPortCentre(int playerId, Carrier carrier) => UiPointer.CentreOf(FindQuarter(playerId).Ports[PortIndexOf(carrier)].Root, HudCanvas);
        public Vector2 DraftHintCentre(int playerId, int item)
        {
            var q = FindQuarter(playerId);
            var rect = UiPointer.ScreenRect((RectTransform)q.Hint.transform, HudCanvas);
            return q.Hint.ItemCentre(item, rect, HudCanvas);
        }
        public Vector2 VoteCardCentre(int index) => UiPointer.CentreOf(_voteCards[index].Card.rectTransform, HudCanvas);
        public bool DraftVisible(int playerId) { var q = FindQuarter(playerId); return q != null && q.Root.gameObject.activeInHierarchy; }
    }
}
