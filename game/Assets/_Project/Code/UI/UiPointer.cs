using UnityEngine;

namespace CanapRena.UI
{
    /// <summary>
    /// Where a mouse position lands on a uGUI element, whatever the resolution, the window size or the canvas mode (overlay in the game,
    /// camera in the captures). Geometry only: nothing here reads a device, so the menus and the match share it.
    /// </summary>
    public static class UiPointer
    {
        static readonly Vector3[] Corners = new Vector3[4];

        public static Camera CameraOf(Canvas canvas)
        {
            if (canvas == null) return null;
            canvas = canvas.rootCanvas;
            return canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        }

        /// <summary>The rectangle of an element in screen pixels.</summary>
        public static Rect ScreenRect(RectTransform rt, Canvas canvas)
        {
            var cam = CameraOf(canvas);
            rt.GetWorldCorners(Corners);
            var min = new Vector2(float.MaxValue, float.MaxValue);
            var max = new Vector2(float.MinValue, float.MinValue);
            for (int i = 0; i < 4; i++)
            {
                Vector2 p = RectTransformUtility.WorldToScreenPoint(cam, Corners[i]);
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        /// <summary>Screen pixels per canvas unit (the canvas scales with the window).</summary>
        public static float Scale(Canvas canvas) => canvas == null ? 1f : Mathf.Max(0.01f, canvas.rootCanvas.scaleFactor);

        /// <summary>True when the point is over the element, which is grown by <paramref name="grow"/> canvas units on every side (a generous target).</summary>
        public static bool Over(RectTransform rt, Canvas canvas, Vector2 screen, float grow = 0f)
        {
            if (rt == null || !rt.gameObject.activeInHierarchy) return false;
            var r = ScreenRect(rt, canvas);
            float g = grow * Scale(canvas);
            r.xMin -= g; r.xMax += g; r.yMin -= g; r.yMax += g;
            return r.Contains(screen);
        }

        /// <summary>The point in canvas units from the top left of <paramref name="root"/> (the 1080p layout the screens are built in).</summary>
        public static Vector2 ToCanvas(RectTransform root, Canvas canvas, Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, CameraOf(canvas), out var local);
            var rect = root.rect;
            return new Vector2(local.x - rect.xMin, rect.yMax - local.y);
        }

        /// <summary>The screen position (pixels) of a point given in canvas units from the top left of <paramref name="root"/> (tests, tools).</summary>
        public static Vector2 ToScreen(RectTransform root, Canvas canvas, Vector2 topLeft)
        {
            var rect = root.rect;
            Vector3 world = root.TransformPoint(new Vector3(rect.xMin + topLeft.x, rect.yMax - topLeft.y, 0f));
            return RectTransformUtility.WorldToScreenPoint(CameraOf(canvas), world);
        }

        /// <summary>The centre of an element in screen pixels (tests, tools).</summary>
        public static Vector2 CentreOf(RectTransform rt, Canvas canvas) => ScreenRect(rt, canvas).center;
    }
}
