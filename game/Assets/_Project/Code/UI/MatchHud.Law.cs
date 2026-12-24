using System.Text;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace CanapRena.UI
{
    /// <summary>
    /// The announcement of the match (ROGUELITE.md §1): its law and its 4 families, on the night background of the other full screens.
    /// It stays at least <see cref="MinSeconds"/>, then any key or button passes it; it leaves by itself after <see cref="MaxSeconds"/>.
    /// The host holds the simulation while it is up, so the 30 s of the first choices start after it.
    /// </summary>
    public sealed partial class MatchHud
    {
        public const float LawMinSeconds = 4f, LawMaxSeconds = 9f;

        GameObject _lawPanel;
        Text _lawLabel, _lawTitle, _lawDesc, _lawFamilies, _lawHint;
        float _lawShownAt;

        /// <summary>True while the announcement is on screen.</summary>
        public bool LawPanelVisible => _lawPanel != null && _lawPanel.activeSelf;

        void BuildLaw()
        {
            _lawPanel = MakeImage(transform, "LawPanel", UiStyle.Night, Stretch(0f)).gameObject;
            var panel = (RectTransform)_lawPanel.transform;
            _lawLabel = MakeText(panel, "Label", 44, TextAnchor.UpperLeft, UiStyle.SteelShade, TopLeft(120f, -150f, 1600f, 70f));
            _lawTitle = MakeText(panel, "Law", 130, TextAnchor.UpperLeft, UiStyle.Bone, TopLeft(120f, -230f, 1700f, 180f));
            _lawTitle.font = UiStyle.TitleFont;
            _lawTitle.fontStyle = UiStyle.TitleStyle;
            _lawDesc = MakeText(panel, "Desc", 50, TextAnchor.UpperLeft, UiStyle.Bone, TopLeft(120f, -430f, 1500f, 220f));
            _lawFamilies = MakeText(panel, "Families", 56, TextAnchor.UpperLeft, UiStyle.Bone, TopLeft(120f, -700f, 1700f, 140f));
            _lawFamilies.font = UiStyle.TitleFont;
            _lawFamilies.fontStyle = UiStyle.TitleStyle;
            _lawHint = MakeText(panel, "Hint", 36, TextAnchor.LowerLeft, UiStyle.SteelShade, TopLeft(120f, -960f, 1500f, 60f));
            _lawPanel.SetActive(false);
        }

        /// <summary>Shows the announcement of a new match.</summary>
        public void ShowLaw(MatchRules rules)
        {
            if (_lawPanel == null || rules == null) return;
            var sb = new StringBuilder();
            _lawLabel.text = rules.Law == LawKind.None ? UiStrings.LawLabelNone : UiStrings.LawLabel;
            sb.Clear();
            string id = LawCatalog.IdOf(rules.Law);
            if (id != null) AugmentationTexts.AppendName(sb, id);
            _lawTitle.text = sb.ToString();
            sb.Clear();
            if (id != null) AugmentationTexts.AppendDescription(sb, id);
            _lawDesc.text = sb.ToString();
            sb.Clear();
            sb.Append(UiStrings.LawFamilies);
            var families = rules.Families;
            for (int i = 0; i < families.Count; i++)
            {
                if (i > 0) sb.Append("   ·   ");
                AugmentationTexts.AppendName(sb, FamilyId(families[i]));
            }
            _lawFamilies.text = sb.ToString();
            _lawHint.text = "";
            _lawShownAt = Time.unscaledTime;
            _lawPanel.SetActive(true);
        }

        /// <summary>Text id of a family ("FAMILY_FIRE").</summary>
        public static string FamilyId(AugTag family) => "FAMILY_" + family.ToString().ToUpperInvariant();

        /// <summary>True once the announcement has been up long enough to be passed.</summary>
        public bool LawCanBePassed => LawPanelVisible && Time.unscaledTime - _lawShownAt >= LawMinSeconds;

        /// <summary>Closes the announcement (the host calls it on a key or button press, once <see cref="LawCanBePassed"/>).</summary>
        public void DismissLaw() { if (_lawPanel != null) _lawPanel.SetActive(false); }

        void UpdateLaw()
        {
            if (_lawPanel == null || !_lawPanel.activeSelf) return;
            float shown = Time.unscaledTime - _lawShownAt;
            if (shown >= LawMinSeconds && _lawHint.text.Length == 0) _lawHint.text = UiStrings.LawContinue;
            if (shown >= LawMaxSeconds) _lawPanel.SetActive(false);
        }
    }
}
