using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace CanapRena.UI
{
    /// <summary>
    /// A diagonal slab with a steel edge (the "tranchant" of La lame). Used full screen for the change of screen and, anchored,
    /// behind the pause menu. Built from plain rectangles, no sprite.
    /// </summary>
    public static class UiSlab
    {
        public const float Tilt = -14f; // degrees: the edge leans like the blade's cut

        /// <param name="edgeRight">Steel edge on the right side (the leading edge when it moves right).</param>
        /// <param name="edgeLeft">Steel edge on the left side.</param>
        public static RectTransform Create(Transform parent, string name, float width, float height, bool edgeRight, bool edgeLeft)
        {
            var slab = Rect(parent, name, width, height, UiStyle.Night);
            slab.anchorMin = slab.anchorMax = new Vector2(0f, 0.5f);
            slab.pivot = new Vector2(1f, 0.5f);
            slab.localRotation = Quaternion.Euler(0f, 0f, Tilt);
            if (edgeRight) Edge(slab, true, height);
            if (edgeLeft) Edge(slab, false, height);
            return slab;
        }

        static void Edge(RectTransform slab, bool right, float height)
        {
            float side = right ? 1f : 0f;
            var ink = Rect(slab, "Ink", 38f, height, UiStyle.Ink);
            ink.anchorMin = ink.anchorMax = new Vector2(side, 0.5f);
            ink.pivot = new Vector2(side, 0.5f);
            var steel = Rect(slab, "Steel", 26f, height, UiStyle.Steel);
            steel.anchorMin = steel.anchorMax = new Vector2(side, 0.5f);
            steel.pivot = new Vector2(side, 0.5f);
            steel.anchoredPosition = new Vector2(right ? -6f : 6f, 0f);
        }

        static RectTransform Rect(Transform parent, string name, float w, float h, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(w, h);
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return rt;
        }
    }

    /// <summary>
    /// The change of screen: the blade cuts across the screen (0.23 s), the new screen is set up while it covers everything.
    /// Lives across scene loads. Menus ignore input while <see cref="Busy"/>. Tests switch it off with <see cref="Skip"/>.
    /// </summary>
    public sealed class ScreenCut : MonoBehaviour
    {
        const float Width = 3000f, Height = 3600f, Start = -400f, Covered = 2600f, End = 5600f;

        static ScreenCut _instance;

        /// <summary>Instant change, no animation (tests).</summary>
        public static bool Skip;
        public static bool Busy => _instance != null && _instance._busy;

        RectTransform _slab;
        bool _busy;

        /// <summary>Runs <paramref name="whileCovered"/> once the screen is covered (a page change, or a scene load).</summary>
        public static void Run(Action whileCovered)
        {
            if (Skip) { whileCovered?.Invoke(); return; }
            if (_instance == null)
            {
                var go = new GameObject("ScreenCut");
                DontDestroyOnLoad(go);
                var canvas = go.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 5000;
                var scaler = go.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = UiStyle.ReferenceResolution;
                scaler.matchWidthOrHeight = 0.5f;
                _instance = go.AddComponent<ScreenCut>();
                _instance._slab = UiSlab.Create(go.transform, "Slab", Width, Height, true, true);
                _instance._slab.gameObject.SetActive(false);
            }
            if (_instance._busy) { whileCovered?.Invoke(); return; }
            _instance.StartCoroutine(_instance.Cut(whileCovered));
        }

        IEnumerator Cut(Action whileCovered)
        {
            _busy = true;
            _slab.gameObject.SetActive(true);
            float half = UiStyle.CutTime * 0.5f;
            for (float t = 0f; t < half; t += Time.unscaledDeltaTime)
            {
                Place(Mathf.Lerp(Start, Covered, Smooth(t / half)));
                yield return null;
            }
            Place(Covered);
            // a change that fails must not leave the menus deaf: the cut always ends, and with it Busy
            try { whileCovered?.Invoke(); }
            catch (Exception e) { Debug.LogException(e); }
            yield return null; // a scene load finishes on the next frame
            yield return null;
            for (float t = 0f; t < half; t += Time.unscaledDeltaTime)
            {
                Place(Mathf.Lerp(Covered, End, Smooth(t / half)));
                yield return null;
            }
            _slab.gameObject.SetActive(false);
            _busy = false;
        }

        void Place(float x) => _slab.anchoredPosition = new Vector2(x, 0f);

        static float Smooth(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * (3f - 2f * x);
        }
    }
}
