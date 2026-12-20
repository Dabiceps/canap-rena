using CanapRena.Core;
using CanapRena.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace CanapRena.UI
{
    /// <summary>
    /// In-world player markers, both kept (client choice): a ring on the ground under each character (player colour, its
    /// lit arc is the health) and a health bar above the character (uGUI projected from the world position).
    /// Reads the simulation only; all sizes and colours come from <see cref="UiStyle"/>.
    /// </summary>
    [DefaultExecutionOrder(100)] // after the group camera (50): the bars follow the camera of this frame
    public sealed class PlayerMarkers : MonoBehaviour
    {
        sealed class Marker
        {
            public PlayerSimulation Sim;
            public Color Color;
            public Transform Root;
            public LineRenderer Back, Arc;
            public RectTransform Bar;
            public RectTransform FillRect;
            public Image Fill;
            public float Shown = -1f;
        }

        Marker[] _markers;
        RectTransform _canvasRect;
        Canvas _canvas;
        Material _material;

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
            var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color");
            _material = new Material(shader) { name = "PlayerRingMat" };
            _markers = new Marker[players.Length];
            for (int i = 0; i < players.Length; i++)
            {
                var sim = players[i];
                var m = new Marker { Sim = sim, Color = PlayerPalette.Get(sim.Id) };
                var root = new GameObject("Ring" + sim.Id);
                m.Root = root.transform;
                m.Back = MakeLine(root.transform, "Back", UiStyle.RingBack, UiStyle.RingSegments + 1);
                m.Arc = MakeLine(root.transform, "Arc", m.Color, UiStyle.RingSegments + 1);
                m.Arc.sortingOrder = 1;
                SetArc(m.Back, 1f);
                SetArc(m.Arc, 1f);

                var bar = new GameObject("Bar" + sim.Id, typeof(RectTransform), typeof(Image));
                bar.transform.SetParent(transform, false);
                m.Bar = (RectTransform)bar.transform;
                m.Bar.anchorMin = m.Bar.anchorMax = Vector2.zero;
                m.Bar.pivot = new Vector2(0.5f, 0.5f);
                m.Bar.sizeDelta = new Vector2(UiStyle.BarWidth + 2f * UiStyle.BarBorder, UiStyle.BarHeight + 2f * UiStyle.BarBorder);
                var back = bar.GetComponent<Image>();
                back.sprite = UiStyle.BarSprite;
                back.color = UiStyle.BarBack;
                back.raycastTarget = false;
                var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
                fill.transform.SetParent(bar.transform, false);
                var frt = (RectTransform)fill.transform;
                frt.anchorMin = new Vector2(0f, 0f);
                frt.anchorMax = new Vector2(1f, 1f);
                frt.pivot = new Vector2(0f, 0.5f);
                frt.offsetMin = new Vector2(UiStyle.BarBorder, UiStyle.BarBorder);
                frt.offsetMax = new Vector2(-UiStyle.BarBorder, -UiStyle.BarBorder);
                m.Fill = fill.GetComponent<Image>();
                m.Fill.sprite = UiStyle.BarSprite;
                m.FillRect = frt;
                m.Fill.color = m.Color;
                m.Fill.raycastTarget = false;
                _markers[i] = m;
            }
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

        // The arc starts at the top of the screen-facing side and shrinks with the health fraction (1 = full circle).
        static void SetArc(LineRenderer lr, float fraction)
        {
            int count = lr.positionCount;
            float span = Mathf.Clamp01(fraction) * Mathf.PI * 2f;
            for (int i = 0; i < count; i++)
            {
                float a = Mathf.PI * 0.5f + span * i / (count - 1);
                lr.SetPosition(i, new Vector3(Mathf.Cos(a) * UiStyle.RingRadius, Mathf.Sin(a) * UiStyle.RingRadius, 0f));
            }
        }

        void LateUpdate()
        {
            if (_markers == null) return;
            var cam = Camera.main;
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
                float max = Mathf.Max(1f, m.Sim.MaxHealth);
                float fraction = Mathf.Clamp01(m.Sim.Health / max);
                if (!Mathf.Approximately(fraction, m.Shown))
                {
                    m.Shown = fraction;
                    SetArc(m.Arc, fraction);
                    m.FillRect.anchorMax = new Vector2(fraction, 1f); // width follows the health (works without a sprite)
                }
                if (cam == null) continue;
                Vector3 s = cam.WorldToScreenPoint(feet + Vector3.up * UiStyle.BarHeadHeight);
                m.Bar.anchoredPosition = new Vector2(s.x, s.y) / scale;
            }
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
