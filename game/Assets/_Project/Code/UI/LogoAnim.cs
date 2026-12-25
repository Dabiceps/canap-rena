using System.Collections.Generic;
using System.Globalization;
using CanapRena.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CanapRena.UI
{
    /// <summary>
    /// The Respell logo ("la coupe"): the word arrives from the right, the blade cuts it, the two halves part and settle, then the
    /// lower half lights up in the colour of an element, one new element every 3 s, each with what comes out of the cut: ice, flames,
    /// lightning (LogoFx). A port of docs/art/ui/logo-anim.js, the same at the launch and on the title. Real-time, so it also plays while the game is paused.
    /// </summary>
    public sealed class LogoAnim : MonoBehaviour
    {
        const float Arrive = 0.26f, Cut = LogoFx.Cut, Quality = 2f; // texture pixels per logo unit

        static Sprite _upper, _lower;

        RectTransform _root, _up, _low;
        LogoLower _lowPaint;
        LogoSparks _sparks;
        float _time;
        float _x = 960f, _foot = 870f, _width = 1560f;
        float _fromX, _fromFoot, _fromWidth, _toX, _toFoot, _toWidth, _move = -1f;

        /// <summary>Seconds since the logo started (tests drive it).</summary>
        public float Time01 => _time;
        public bool Cut01 => _time >= Cut;
        public bool IsMoving => _move >= 0f;
        /// <summary>What comes out of the cut, for the tests.</summary>
        public LogoSparks Sparks => _sparks;
        /// <summary>Puts the clock there (captures and tests).</summary>
        public void SeekTo(float seconds) { _time = seconds; Place(); }

        public static LogoAnim Create(Transform parent)
        {
            var go = new GameObject("Logo", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var logo = go.AddComponent<LogoAnim>();
            logo.Build();
            return logo;
        }

        void Build()
        {
            EnsureSprites();
            _root = (RectTransform)transform;
            _root.anchorMin = _root.anchorMax = new Vector2(0f, 1f);
            _root.pivot = new Vector2(0.5f, 0f);
            _low = Part<LogoLower>("Lower", out _lowPaint);
            _lowPaint.Dress(_lower.texture);
            _up = Part<Image>("Upper", out var upper);
            upper.sprite = _upper;
            upper.color = UiStyle.Bone;
            Part<LogoSparks>("Sparks", out _sparks);
            Place();
        }

        RectTransform Part<T>(string name, out T graphic) where T : Graphic
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
            go.transform.SetParent(transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            graphic = go.AddComponent<T>();
            graphic.raycastTarget = false;
            return rt;
        }

        /// <summary>Middle x, baseline y (from the top of the 1080p canvas) and width of the word.</summary>
        public void SetPlace(float x, float foot, float width)
        {
            _x = x; _foot = foot; _width = width; _move = -1f;
            Place();
        }

        /// <summary>Slides to a new place in 0.42 s (title to menu).</summary>
        public void MoveTo(float x, float foot, float width)
        {
            _fromX = _x; _fromFoot = _foot; _fromWidth = _width;
            _toX = x; _toFoot = foot; _toWidth = width;
            _move = 0f;
        }

        public void Skip()
        {
            _time = Cut + 1f;
            Place();
        }

        void Update()
        {
            float before = _time;
            _time += Mathf.Min(UnityEngine.Time.unscaledDeltaTime, 0.05f); // the long image of the loading does not eat the arrival
            if (before <= 0f) UiCue.Raise(Cue.LogoArrive);
            if (before < Cut && _time >= Cut) UiCue.Raise(Cue.LogoCut);
            LogoFx.Clock(before, out _, out int last, out _);
            LogoFx.Clock(_time, out _, out int turn, out _);
            if (turn > last) UiCue.Raise(Cue.LogoIce + turn % LogoFx.Elements.Length); // the image where the element comes out of the cut
            if (_move >= 0f)
            {
                _move += UnityEngine.Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(_move / UiStyle.LogoMoveTime);
                k = k * k * (3f - 2f * k);
                _x = Mathf.Lerp(_fromX, _toX, k);
                _foot = Mathf.Lerp(_fromFoot, _toFoot, k);
                _width = Mathf.Lerp(_fromWidth, _toWidth, k);
                if (_move >= UiStyle.LogoMoveTime) _move = -1f;
            }
            Place();
        }

        void Place()
        {
            float s = _width / LogoPaths.Width;
            float h = (LogoPaths.Bottom - LogoPaths.Top) * s;
            var size = new Vector2(LogoPaths.Width * s, h);
            _root.anchoredPosition = new Vector2(_x, -_foot + LogoPaths.Bottom * s);
            _root.sizeDelta = size;
            foreach (var rt in new[] { _up, _low, _sparks.rectTransform })
            {
                rt.sizeDelta = size;
                rt.anchoredPosition = new Vector2(0f, h * 0.5f);
            }

            // arrival: the word slides in from the right and settles with a small lean
            float e = 1f - Mathf.Pow(1f - Mathf.Clamp01(_time / Arrive), 3f);
            float arrive = (1f - e) * 1750f * (_width / 1560f);
            // the cut: a held image, then the halves part along the slash, overshoot, settle; each new element shakes them a little
            LogoFx.Clock(_time, out float cut, out int turn, out float since);
            float open = 0f, apart = 0f, shake = _time > Arrive ? 7f * Mathf.Exp(-16f * (_time - Arrive)) : 0f;
            if (turn > 0)
            {
                open = 1f + 0.25f * Mathf.Exp(-6f * since) * Mathf.Sin(Mathf.Min(since * 14f, Mathf.PI * 3f));
                apart = 1.6f * Mathf.Exp(-9f * since) * LogoFx.Smooth(since / 0.03f);
            }
            else if (turn == 0)
            {
                open = 1f - Mathf.Exp(-8f * since) * Mathf.Cos(17f * since) + 1.9f * Mathf.Exp(-9f * since) * LogoFx.Smooth(since / 0.03f);
                apart = 3.4f * Mathf.Exp(-8f * since) * LogoFx.Smooth(since / 0.03f);
            }
            if (cut >= 0f) shake += (turn > 0 ? 9f : 20f) * Mathf.Exp(-9f * since) * (cut < LogoFx.Freeze ? 0.35f : 1f);
            if (GameOptions.ReducedFlashes) shake = 0f;
            var place = new Vector2(arrive + Mathf.Sin(_time * 95f) * shake * _width / 1560f, Mathf.Cos(_time * 81f) * shake * 0.6f * _width / 1560f);
            var tangent = new Vector2(LogoPaths.TangentX, -LogoPaths.TangentY).normalized; // canvas y goes up
            var normal = new Vector2(-tangent.y, tangent.x);
            float dx = 4.5f * open * s, dn = (2.2f * open + apart) * s;
            _up.anchoredPosition += place + tangent * dx + normal * dn;
            _low.anchoredPosition += place - tangent * dx - normal * dn;
            _sparks.rectTransform.anchoredPosition += place;
            _sparks.Show(_time, s);

            int count = LogoFx.Elements.Length;
            var now = LogoFx.Elements[Mathf.Max(0, turn) % count];
            Color before = turn > 0 ? (Color)LogoFx.Elements[(turn - 1) % count].B : UiStyle.Bone;
            _lowPaint.Show(before, now.B, now.M, now.C, turn < 0 ? -200f : since >= 0.42f ? 2000f : Mathf.Lerp(-60f, LogoFx.Word + 90f, LogoFx.Out(since / 0.42f)));
        }

        static void EnsureSprites()
        {
            if (_upper != null && _lower != null) return;
            _upper = Raster(LogoPaths.Upper);
            _lower = Raster(LogoPaths.Lower);
        }

        static Sprite Raster(string path)
        {
            int w = Mathf.CeilToInt(LogoPaths.Width * Quality), h = Mathf.CeilToInt((LogoPaths.Bottom - LogoPaths.Top) * Quality);
            var canvas = new SpriteCanvas(w, h);
            canvas.FillPaths(Parse(path), Color.white, Quality, new Vector2(0f, -LogoPaths.Top * Quality));
            return canvas.ToSprite();
        }

        /// <summary>Parses "Mx,yLx,y...Z" outlines (the only commands the logo uses).</summary>
        static List<Vector2[]> Parse(string d)
        {
            var paths = new List<Vector2[]>();
            var cur = new List<Vector2>();
            foreach (var token in d.Replace("M", "|M").Replace("L", "|L").Replace("Z", "|Z").Split('|'))
            {
                if (token.Length == 0) continue;
                char c = token[0];
                string rest = token;
                if (c == 'Z') { if (cur.Count > 2) paths.Add(cur.ToArray()); cur = new List<Vector2>(); continue; }
                if (c == 'M' || c == 'L') rest = token.Substring(1);
                var xy = rest.Split(',');
                if (xy.Length == 2) cur.Add(new Vector2(float.Parse(xy[0], CultureInfo.InvariantCulture), float.Parse(xy[1], CultureInfo.InvariantCulture)));
            }
            if (cur.Count > 2) paths.Add(cur.ToArray());
            return paths;
        }
    }
}
