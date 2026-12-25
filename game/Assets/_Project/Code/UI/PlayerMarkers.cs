using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace CanapRena.UI
{
    /// <summary>
    /// What a fight shows (KIT §9, the client found there were "bcp trop de trucs"): the health bar above each character as a small blade, four
    /// recharge notches over it in the order L2, L1, R1, R2, and the icon of a spell for 0.6 s when its button is pressed during its recharge.
    /// Plus the ring on the ground under the feet (player colour, its lit arc is the health), kept by the client's choice.
    /// Reads the simulation only; all sizes and colours come from <see cref="UiStyle"/>.
    /// </summary>
    [DefaultExecutionOrder(100)] // after the group camera (50): the bars follow the camera of this frame
    public sealed class PlayerMarkers : MonoBehaviour
    {
        const int Notches = 3;
        const float BarW = 150f, BarH = 24f, NotchW = 33f, NotchH = 11f, NotchGap = 5f, PopTime = 0.6f;

        internal static Sprite FullBar(Color player) => UiShapes.Blade((int)BarW, (int)BarH, player, player * 0.78f + new Color(0f, 0f, 0f, 0.22f));
        internal static Sprite EmptyBar() => UiShapes.Blade((int)BarW, (int)BarH, UiStyle.CardOff, UiStyle.CardOffShade);
        // Left to right: L1, R1, R2.
        static readonly int[] SlotOfNotch = { 0, 1, 2 };

        sealed class Marker
        {
            public PlayerSimulation Sim;
            public Color Color;
            public Transform Root;
            public LineRenderer Back, Arc;
            public RectTransform Bar;
            public Image Fill;
            public Image[] NotchBack = new Image[Notches], NotchFill = new Image[Notches];
            public float[] NotchShown = new float[Notches];
            public float[] Longest = new float[Notches];
            public RectTransform Pop;
            public CanvasGroup PopGroup;
            public Image PopIcon;
            public Text PopText;
            public float PopUntil;
            public int SeenRefused, PopSlot, PopSeconds = -1;
            public float Shown = -1f;
            public float HurtAt = -10f;
        }

        Marker[] _markers;
        RectTransform _canvasRect;
        Canvas _canvas;
        Material _material;

        void OnEnable() => HitReact.Hurt += OnHurt;
        void OnDisable() => HitReact.Hurt -= OnHurt;

        void OnHurt(int victimId)
        {
            if (_markers == null) return;
            for (int i = 0; i < _markers.Length; i++) if (_markers[i].Sim != null && _markers[i].Sim.Id == victimId) _markers[i].HurtAt = Time.unscaledTime;
        }

        public static PlayerMarkers Create(Canvas canvas, PlayerSimulation[] players)
        {
            var go = new GameObject("PlayerMarkers", typeof(RectTransform));
            go.transform.SetParent(canvas.transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var m = go.AddComponent<PlayerMarkers>();
            m._canvas = canvas;
            m._canvasRect = (RectTransform)canvas.transform;
            m.Build(players);
            return m;
        }

        void Build(PlayerSimulation[] players)
        {
            _material = new Material(Resources.Load<Shader>("GroundRing")) { name = "PlayerRingMat" };
            _markers = new Marker[players.Length];
            for (int i = 0; i < players.Length; i++)
            {
                var sim = players[i];
                var m = new Marker { Sim = sim, Color = PlayerPalette.Get(sim.Id), SeenRefused = sim.RefusedCount };
                var root = new GameObject("Ring" + sim.Id);
                m.Root = root.transform;
                m.Back = MakeLine(root.transform, "Back", UiStyle.RingBack, UiStyle.RingSegments + 1);
                m.Arc = MakeLine(root.transform, "Arc", m.Color, UiStyle.RingSegments + 1);
                m.Arc.sortingOrder = 1;
                BuildBar(m, sim.Id);
                _markers[i] = m;
            }
        }

        void BuildBar(Marker m, int id)
        {
            var bar = new GameObject("Bar" + id, typeof(RectTransform));
            bar.transform.SetParent(transform, false);
            m.Bar = (RectTransform)bar.transform;
            m.Bar.anchorMin = m.Bar.anchorMax = Vector2.zero;
            m.Bar.pivot = new Vector2(0.5f, 0.5f);
            m.Bar.sizeDelta = new Vector2(BarW, BarH);
            Image Piece(string name, Transform parent, Sprite sprite, Color color, Vector2 pos, Vector2 size)
            {
                var go = new GameObject(name, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(parent, false);
                var rt = (RectTransform)go.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = pos;
                rt.sizeDelta = size;
                var img = go.GetComponent<Image>();
                img.sprite = sprite;
                img.color = color;
                img.raycastTarget = false;
                return img;
            }
            Piece("Back", m.Bar, EmptyBar(), Color.white, Vector2.zero, new Vector2(BarW, BarH));
            var fill = Piece("Fill", m.Bar, FullBar(m.Color), Color.white, Vector2.zero, new Vector2(BarW, BarH));
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = 0;
            m.Fill = fill;
            float row = (Notches * NotchW + (Notches - 1) * NotchGap) * 0.5f - NotchW * 0.5f;
            for (int k = 0; k < Notches; k++)
            {
                var pos = new Vector2(-row + k * (NotchW + NotchGap), BarH * 0.5f + NotchH * 0.5f + 5f);
                m.NotchBack[k] = Piece("NotchBack" + k, m.Bar, UiShapes.Notch((int)NotchW + 4, (int)NotchH + 4), UiStyle.Ink, pos, new Vector2(NotchW + 4f, NotchH + 4f));
                var f = Piece("NotchFill" + k, m.Bar, UiShapes.Notch((int)NotchW, (int)NotchH), UiStyle.Bone, pos, new Vector2(NotchW, NotchH));
                f.type = Image.Type.Filled;
                f.fillMethod = Image.FillMethod.Horizontal;
                f.fillOrigin = 0;
                m.NotchFill[k] = f;
                m.NotchShown[k] = -1f;
                m.NotchBack[k].gameObject.SetActive(false);
                f.gameObject.SetActive(false);
            }
            // the icon of a spell pressed during its recharge, with the seconds left
            var pop = new GameObject("Pop", typeof(RectTransform), typeof(CanvasGroup));
            pop.transform.SetParent(m.Bar, false);
            m.Pop = (RectTransform)pop.transform;
            m.Pop.anchorMin = m.Pop.anchorMax = new Vector2(0.5f, 0.5f);
            m.Pop.pivot = new Vector2(0.5f, 0f);
            m.Pop.anchoredPosition = new Vector2(0f, BarH * 0.5f + NotchH + 16f);
            m.Pop.sizeDelta = new Vector2(124f, 64f);
            m.PopGroup = pop.GetComponent<CanvasGroup>();
            var plate = Piece("Plate", m.Pop, UiShapes.Chrono(124, 64), Color.white, new Vector2(0f, 32f), new Vector2(124f, 64f));
            plate.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 180f);
            m.PopIcon = Piece("Icon", m.Pop, null, Color.white, new Vector2(-30f, 32f), new Vector2(44f, 44f));
            m.PopIcon.preserveAspect = true;
            var tgo = new GameObject("Seconds", typeof(RectTransform), typeof(Text));
            tgo.transform.SetParent(m.Pop, false);
            var trt = (RectTransform)tgo.transform;
            trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 0.5f);
            trt.pivot = new Vector2(0.5f, 0.5f);
            trt.anchoredPosition = new Vector2(24f, 32f);
            trt.sizeDelta = new Vector2(64f, 52f);
            m.PopText = tgo.GetComponent<Text>();
            m.PopText.font = UiStyle.TitleFont;
            m.PopText.fontStyle = UiStyle.TitleStyle;
            m.PopText.fontSize = 36;
            m.PopText.alignment = TextAnchor.MiddleCenter;
            m.PopText.color = UiStyle.Bone;
            m.PopText.raycastTarget = false;
            m.PopGroup.alpha = 0f;
            m.Pop.gameObject.SetActive(false);
            m.Bar.gameObject.SetActive(false);
        }

        LineRenderer MakeLine(Transform parent, string name, Color color, int points)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = _material;
            lr.useWorldSpace = false;
            lr.loop = false;
            lr.positionCount = points;
            lr.widthMultiplier = UiStyle.RingWidth;
            lr.alignment = LineAlignment.TransformZ;
            lr.startColor = lr.endColor = color;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); // lies flat: the line faces up
            return lr;
        }

        static readonly float[] Reach = new float[GroundRing.Ways];
        static readonly Vector3[] Points = new Vector3[UiStyle.RingSegments + 1];

        // The arc starts at the top of the screen-facing side and shrinks with the health fraction (1 = full circle).
        static void SetArc(LineRenderer lr, float fraction, ITerrain terrain, Vector3 feet)
        {
            int count = lr.positionCount;
            float span = Mathf.Clamp01(fraction) * Mathf.PI * 2f;
            for (int i = 0; i < count; i++)
            {
                float a = Mathf.PI * 0.5f + span * i / (count - 1);
                float x = Mathf.Cos(a), z = Mathf.Sin(a), r = GroundRing.At(Reach, a) - UiStyle.RingWidth * 0.5f;
                Points[i] = new Vector3(x * r, z * r, -GroundRing.Height(terrain, feet, x * r, z * r)); // the line lies on its back: -z is up
            }
            lr.SetPositions(Points);
        }

        void LateUpdate()
        {
            if (_markers == null) return;
            var cam = Camera.main;
            var host = GameplayWorldHost.Instance;
            var terrain = host != null && host.World != null ? host.World.Terrain : null;
            float scale = _canvas.scaleFactor > 0f ? _canvas.scaleFactor : 1f;
            for (int i = 0; i < _markers.Length; i++)
            {
                var m = _markers[i];
                bool alive = m.Sim != null && !m.Sim.IsRemoved && m.Sim.State != PlayerLifeState.Dead;
                if (m.Root.gameObject.activeSelf != alive) m.Root.gameObject.SetActive(alive);
                if (m.Bar.gameObject.activeSelf != (alive && cam != null)) m.Bar.gameObject.SetActive(alive && cam != null);
                if (!alive) continue;

                var feet = m.Sim.Position;
                m.Root.position = new Vector3(feet.x, feet.y + UiStyle.RingLift, feet.z);
                float sinceHurt = Time.unscaledTime - m.HurtAt;
                float max = Mathf.Max(1f, m.Sim.MaxHealth);
                float fraction = Mathf.Clamp01(m.Sim.Health / max);
                if (!Mathf.Approximately(fraction, m.Shown))
                {
                    m.Shown = fraction;
                    m.Fill.fillAmount = fraction;
                }
                GroundRing.Fill(terrain, feet, UiStyle.RingRadius + UiStyle.RingWidth * 0.5f, Reach);
                SetArc(m.Back, 1f, terrain, feet);
                SetArc(m.Arc, fraction, terrain, feet);
                UpdateNotches(m);
                UpdatePop(m);
                if (cam == null) continue;
                Vector3 s = cam.WorldToScreenPoint(feet + Vector3.up * UiStyle.BarHeadHeight);
                var barAt = new Vector2(s.x, s.y) / scale;
                if (sinceHurt >= 0f && sinceHurt < HitReact.BarShakeSeconds) barAt += Random.insideUnitCircle * (6f * (1f - sinceHurt / HitReact.BarShakeSeconds)); // the bar shakes
                m.Bar.anchoredPosition = barAt;
            }
        }

        // A notch is full when the spell is ready and fills up while it recharges; a slot without a spell has none.
        void UpdateNotches(Marker m)
        {
            var kit = m.Sim.Kit;
            for (int k = 0; k < Notches; k++)
            {
                int slot = SlotOfNotch[k];
                bool has = kit != null && kit.Spell(slot) != null;
                if (m.NotchBack[k].gameObject.activeSelf != has) { m.NotchBack[k].gameObject.SetActive(has); m.NotchFill[k].gameObject.SetActive(has); m.NotchShown[k] = -1f; }
                if (!has) continue;
                float cd = m.Sim.SpellCooldown(slot);
                if (cd <= 0f) m.Longest[k] = 0f;
                else m.Longest[k] = Mathf.Max(m.Longest[k], cd, m.Sim.SpellCooldownTotal(slot));
                float ready = cd <= 0f ? 1f : 1f - Mathf.Clamp01(cd / Mathf.Max(0.01f, m.Longest[k]));
                if (Mathf.Approximately(ready, m.NotchShown[k])) continue;
                m.NotchShown[k] = ready;
                m.NotchFill[k].fillAmount = ready;
                m.NotchFill[k].color = cd <= 0f ? UiStyle.Bone : UiStyle.Cooling;
            }
        }

        void UpdatePop(Marker m)
        {
            if (m.Sim.RefusedCount != m.SeenRefused)
            {
                m.SeenRefused = m.Sim.RefusedCount;
                int slot = m.Sim.LastRefused - 1; // 0 = the dash, which shows nothing
                var spell = slot >= 0 && m.Sim.Kit != null ? m.Sim.Kit.Spell(slot) : null;
                if (spell != null)
                {
                    var logo = SpellIcons.Get(spell.id, false);
                    m.PopIcon.sprite = logo != null ? logo : AugmentationIcons.Get(spell.id);
                    m.PopUntil = Time.unscaledTime + PopTime;
                    m.Pop.gameObject.SetActive(true);
                    m.PopSlot = slot;
                }
            }
            if (!m.Pop.gameObject.activeSelf) return;
            float left = m.PopUntil - Time.unscaledTime;
            if (left <= 0f) { m.Pop.gameObject.SetActive(false); return; }
            m.PopGroup.alpha = Mathf.Clamp01(left / 0.15f);
            float pop = 1f + 0.18f * Mathf.Clamp01((PopTime - left) < 0.1f ? 1f - (PopTime - left) / 0.1f : 0f);
            m.Pop.localScale = new Vector3(pop, pop, 1f);
            int seconds = Mathf.CeilToInt(m.Sim.SpellCooldown(m.PopSlot));
            if (seconds != m.PopSeconds) { m.PopSeconds = seconds; m.PopText.text = seconds.ToString(); }
        }

        void OnDestroy()
        {
            if (_markers != null)
                for (int i = 0; i < _markers.Length; i++)
                    if (_markers[i] != null && _markers[i].Root != null) Destroy(_markers[i].Root.gameObject);
            if (_material != null) Destroy(_material);
        }
    }
}
