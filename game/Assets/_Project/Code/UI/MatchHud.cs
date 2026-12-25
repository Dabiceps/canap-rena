using System.Linq;
using System.Text;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace CanapRena.UI
{
    /// <summary>
    /// The in-match uGUI of "La lame", built in code. In a fight it shows almost nothing (a timer; the bars and notches over the characters are
    /// PlayerMarkers). Between the fights: the score (MatchHud.Round.cs), the four quarters of the draft (MatchHud.Draft.cs), the crown vote
    /// (MatchHud.Vote.cs) and the podium. Backgrounds are plain night: no map, no character.
    /// The host (MatchHost) owns the input: this class only shows state.
    /// </summary>
    public sealed partial class MatchHud : MonoBehaviour
    {
        const float BannerDuration = 1.5f;

        sealed class PlayerView
        {
            public PlayerSimulation Sim;
            public Color Color;
            public string Name;
            public Image Chip;       // vote: the marker of this player under the card they aim at
            public int ChipCard = -1;
        }

        RoundController _round;
        PlayerView[] _views;
        int _keyboardPlayerId = -1;
        int _draftViewer = -1;
        int _crownId = -1;
        Text _banner;
        Image _bannerPlate;
        float _bannerTimeLeft;
        bool _bannerPrismatic;
        AugmentationRegistry _registry;
        readonly StringBuilder _sb = new StringBuilder(128);

        /// <summary>Creates the HUD under <paramref name="parent"/> (destroyed with it). Players are the simulations of the match, in display order.</summary>
        public static MatchHud Create(Transform parent, RoundController round, PlayerSimulation[] players, int keyboardPlayerId)
        {
            var go = new GameObject("MatchHud", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var hud = go.AddComponent<MatchHud>();
            hud.Build(round, players, keyboardPlayerId);
            return hud;
        }

        void Build(RoundController round, PlayerSimulation[] players, int keyboardPlayerId)
        {
            _round = round;
            _keyboardPlayerId = keyboardPlayerId;

            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = UiStyle.ReferenceResolution;
            scaler.matchWidthOrHeight = 0.5f;

            int n = 0;
            for (int i = 0; i < players.Length; i++) if (players[i] != null) n++;
            _views = new PlayerView[n];
            for (int i = 0, v = 0; i < players.Length; i++)
            {
                if (players[i] == null) continue;
                _views[v++] = new PlayerView
                {
                    Sim = players[i],
                    Color = PlayerPalette.Get(players[i].Id),
                    Name = PlayerPalette.Name(players[i].Id),
                };
            }

            PrepareForPlayers();
            BuildChrono();
            PlayerMarkers.Create(canvas, players.Where(p => p != null).ToArray());
            BuildScore();
            BuildQuarters(n);
            BuildVote(n);
            BuildEnd();
            BuildBanner();
            BuildLaw();
            BuildOverview(n);
        }

        // ---- per frame -----------------------------------------------------------------------------------------------

        void Update()
        {
            SpriteStore.Advance();
            if (_round == null) return;
            var phase = _round.Phase;
            UpdateChrono(phase);
            UpdateScore(phase);

            bool draft = phase == RoundPhase.Draft;
            if (_quarters.activeSelf != draft) _quarters.SetActive(draft);
            if (draft) UpdateQuarters();

            if (_votePanel.activeSelf) UpdateVote();
            UpdateBanner();
            UpdateEnd(phase);
            UpdateLaw();
            UpdateOverview();
        }

        // ---- the banner of 1.5 s ("Round prismatique !", "Prime !") ----------------------------------------------------

        void BuildBanner()
        {
            _bannerPlate = MakeImage(transform, "BannerPlate", UiStyle.Night, CenteredAt(0f, 0f, 1240f, 120f));
            _banner = MakeText(_bannerPlate.transform, "Banner", UiStyle.SizeBanner, TextAnchor.MiddleCenter, UiStyle.Bone, Stretch(0f));
            _banner.font = UiStyle.TitleFont;
            _banner.fontStyle = UiStyle.TitleStyle;
            _bannerPlate.gameObject.SetActive(false);
        }

        void UpdateBanner()
        {
            if (_bannerTimeLeft <= 0f) return;
            _bannerTimeLeft -= Time.unscaledDeltaTime;
            if (_bannerTimeLeft <= 0f) { _bannerPlate.gameObject.SetActive(false); return; }
            if (_bannerPrismatic) _banner.color = Color.HSVToRGB(Mathf.Repeat(Time.unscaledTime * 0.5f, 1f), 0.5f, 1f);
        }

        /// <summary>Banner of 1.5 s ("Round prismatique !", "Prime !"); rainbow when <paramref name="prismatic"/>. At the top in a fight, at the centre over the quarters.</summary>
        public void ShowBanner(string text, bool prismatic, int playerId = -1)
        {
            if (_banner == null) return;
            if (_round != null && _round.Phase == RoundPhase.Draft && _quarterViews != null) { ShowQuarterBanner(text, prismatic, playerId); return; }
            _banner.text = text ?? "";
            _banner.color = UiStyle.Bone;
            _bannerPrismatic = prismatic;
            _bannerTimeLeft = BannerDuration;
            bool over = _round != null && _round.Phase == RoundPhase.Vote;
            _bannerPlate.rectTransform.anchoredPosition = new Vector2(0f, over ? -420f : 300f);
            _bannerPlate.gameObject.SetActive(true);
        }

        // ---- the crown and the maluses: shown by the vote only (nothing else in a fight) ------------------------------

        /// <summary>The crowned player (-1 = nobody). Shown in the title of the vote, no marker in a fight.</summary>
        public void SetCrown(int playerId) => _crownId = playerId;

        /// <summary>The colour the HUD shows for a player (tests).</summary>
        public Color ViewColorOf(int playerId)
        {
            foreach (var v in _views) if (v.Sim.Id == playerId) return v.Color;
            return Color.clear;
        }

        /// <summary>Kept for the host; the active maluses are not drawn in a fight (KIT §9: nothing but the bar, the notches and the timer).</summary>
        public void SetMalusTags(int playerId, string[] malusIds) { }

        static int OwnedLevel(PlayerSimulation sim, AugmentationDefinition def)
        {
            var instances = sim.Loadout.Instances;
            for (int k = 0; k < instances.Count; k++)
                if (instances[k].Definition == def) return instances[k].Level;
            return 0;
        }

        PlayerView FindView(int playerId)
        {
            if (_views == null) return null;
            for (int i = 0; i < _views.Length; i++) if (_views[i].Sim.Id == playerId) return _views[i];
            return null;
        }

        // Shrinks a long text into its box instead of spilling out of the card.
        static void BestFit(Text text, int min, int max)
        {
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = min;
            text.resizeTextMaxSize = max;
        }

        // ---- uGUI helpers --------------------------------------------------------------------------------------------

        struct Rect2
        {
            public Vector2 AnchorMin, AnchorMax, Pivot, Position, Size;
            public bool StretchInset;
            public float Inset;
        }

        static Rect2 TopLeft(float x, float y, float w, float h) => new Rect2
        { AnchorMin = new Vector2(0f, 1f), AnchorMax = new Vector2(0f, 1f), Pivot = new Vector2(0f, 1f), Position = new Vector2(x, y), Size = new Vector2(w, h) };

        static Rect2 TopCentre(float y, float w, float h) => new Rect2
        { AnchorMin = new Vector2(0.5f, 1f), AnchorMax = new Vector2(0.5f, 1f), Pivot = new Vector2(0.5f, 1f), Position = new Vector2(0f, y), Size = new Vector2(w, h) };

        static Rect2 Centered(float w, float h) => CenteredAt(0f, 0f, w, h);

        static Rect2 BottomLeft(float x, float y, float w, float h) => new Rect2
        { AnchorMin = Vector2.zero, AnchorMax = Vector2.zero, Pivot = Vector2.zero, Position = new Vector2(x, y), Size = new Vector2(w, h) };

        static Rect2 CenteredAt(float x, float y, float w, float h) => new Rect2
        { AnchorMin = new Vector2(0.5f, 0.5f), AnchorMax = new Vector2(0.5f, 0.5f), Pivot = new Vector2(0.5f, 0.5f), Position = new Vector2(x, y), Size = new Vector2(w, h) };

        static Rect2 Stretch(float inset) => new Rect2 { StretchInset = true, Inset = inset };

        static void Apply(RectTransform rt, Rect2 r)
        {
            if (r.StretchInset)
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = new Vector2(r.Inset, r.Inset);
                rt.offsetMax = new Vector2(-r.Inset, -r.Inset);
                return;
            }
            rt.anchorMin = r.AnchorMin;
            rt.anchorMax = r.AnchorMax;
            rt.pivot = r.Pivot;
            rt.anchoredPosition = r.Position;
            rt.sizeDelta = r.Size;
        }

        static Image MakeImage(Transform parent, string name, Color color, Rect2 rect)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Apply((RectTransform)go.transform, rect);
            var img = go.GetComponent<Image>();
            img.sprite = UiStyle.BoxSprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        Text MakeText(Transform parent, string name, int size, TextAnchor anchor, Color color, Rect2 rect)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            Apply((RectTransform)go.transform, rect);
            var t = go.GetComponent<Text>();
            t.font = UiStyle.BodyFont;
            t.fontStyle = UiStyle.BodyStyle;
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
