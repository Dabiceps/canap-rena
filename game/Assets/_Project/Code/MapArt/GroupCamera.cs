using System.Collections.Generic;
using CanapRena.Gameplay;
using CanapRena.Level;
using UnityEngine;

namespace CanapRena.MapArt
{
    /// <summary>
    /// Shared camera of the GDD (§2.2): frames every living player with a 15 % margin, closer when they are close, between
    /// <see cref="ClosestFraction"/> of the distance that shows the whole arena and that distance. Fixed angle, 0.35 s smoothing.
    /// Nobody alive, or no match yet: the whole arena. Runs after the player poses, before the CameraShaker.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public sealed class GroupCamera : MonoBehaviour
    {
        public const float Margin = 0.15f;
        public const float ClosestFraction = 0.6f;
        const float DefaultFov = 28f; // maps without their own, picked from the menus
        const float ArenaMargin = 0.03f;
        const float SmoothTime = 0.35f;
        const float PlayerHeight = 2f;

        readonly List<Vector3> _arena = new List<Vector3>();
        readonly List<Vector3> _points = new List<Vector3>();
        readonly List<Vector3> _outline = new List<Vector3>(6); // the cells of the arena that decide its frame: the others are not looked at again
        float _outlineFor = -1f; // screen shape it was made for
        Camera _cam;
        Quaternion _rotation;
        float _fov;
        Vector3 _position, _velocity;
        bool _placed;

        /// <summary>Distance from the camera to the middle of what it frames (metres).</summary>
        public float Distance { get; private set; }

        public static GroupCamera Create(Transform parent, ArenaMap map)
        {
            var c = new GameObject("GroupCamera").AddComponent<GroupCamera>();
            c.transform.SetParent(parent, false);
            c._rotation = Quaternion.Euler(map.CameraPitchDegrees, map.CameraYawDegrees, 0f);
            c._fov = map.CameraFov > 0f ? map.CameraFov : DefaultFov;
            for (int z = 0; z < map.Depth; z++)
                for (int x = 0; x < map.Width; x++)
                {
                    var cell = map.GetCell(x, z);
                    if (cell.Kind == CellKind.Void) continue;
                    c._arena.Add(new Vector3(x + 0.5f, cell.Level, z + 0.5f));
                }
            return c;
        }

        void LateUpdate() => Tick(Time.unscaledDeltaTime);

        /// <summary>Jumps to the wanted pose at the next frame (captures, new match).</summary>
        public void Snap() => _placed = false;

        public void Tick(float dt)
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;
            _cam.fieldOfView = _fov;
            var world = GameplayWorldHost.Instance.World;
            _points.Clear();
            var players = world.Players;
            for (int i = 0; i < players.Count; i++)
            {
                var p = players[i];
                if (p == null || p.IsRemoved || p.State != PlayerLifeState.Alive) continue;
                _points.Add(p.Position);
                _points.Add(p.Position + Vector3.up * PlayerHeight);
            }
            if (_outlineFor != _cam.aspect) { _outlineFor = _cam.aspect; Outline(_arena, _rotation, _fov, _cam.aspect, _outline); }
            var target = Frame(_points, _outline, _rotation, _fov, _cam.aspect, out float distance);
            Distance = distance;
            if (!_placed) { _position = target; _velocity = Vector3.zero; _placed = true; }
            else if (dt > 0f) _position = Vector3.SmoothDamp(_position, target, ref _velocity, SmoothTime, Mathf.Infinity, dt);
            _cam.transform.SetPositionAndRotation(_position, _rotation);
        }

        /// <summary>Pure framing: camera position that shows <paramref name="points"/> (empty = the arena) within the distance limits.</summary>
        public static Vector3 Frame(IReadOnlyList<Vector3> points, IReadOnlyList<Vector3> arena, Quaternion rotation, float fov, float aspect, out float distance)
        {
            float ty = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad), tx = ty * aspect;
            var wide = Fit(arena, rotation, tx * (1f - 2f * ArenaMargin), ty * (1f - 2f * ArenaMargin), null, out float widest);
            distance = widest;
            if (points == null || points.Count == 0) return rotation * wide;
            var c = Fit(points, rotation, tx * (1f - 2f * Margin), ty * (1f - 2f * Margin), null, out float d);
            distance = Mathf.Clamp(d, widest * ClosestFraction, widest);
            c.z += d - distance;
            // spread over the whole arena: show it all, and the heads of those who stand at its edge
            if (d > widest) return rotation * Fit(arena, rotation, tx * (1f - 2f * ArenaMargin), ty * (1f - 2f * ArenaMargin), points, out distance);
            return rotation * c;
        }

        /// <summary>The few points of <paramref name="arena"/> (six at most) that give the same frame as all of them.</summary>
        public static void Outline(IReadOnlyList<Vector3> arena, Quaternion rotation, float fov, float aspect, List<Vector3> kept)
        {
            kept.Clear();
            if (arena.Count == 0) return;
            float ty = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad), tx = ty * aspect * (1f - 2f * ArenaMargin);
            ty *= 1f - 2f * ArenaMargin;
            var inv = Quaternion.Inverse(rotation);
            System.Span<float> best = stackalloc float[6];
            System.Span<int> who = stackalloc int[6];
            best.Fill(float.MinValue);
            for (int i = 0; i < arena.Count; i++)
            {
                var p = inv * arena[i];
                Keep(best, who, 0, p.x - tx * p.z, i); Keep(best, who, 1, -(p.x + tx * p.z), i);
                Keep(best, who, 2, p.y - ty * p.z, i); Keep(best, who, 3, -(p.y + ty * p.z), i);
                Keep(best, who, 4, -p.z, i); Keep(best, who, 5, p.z, i);
            }
            for (int k = 0; k < 6; k++) kept.Add(arena[who[k]]);
        }

        static void Keep(System.Span<float> best, System.Span<int> who, int k, float value, int i) { if (value > best[k]) { best[k] = value; who[k] = i; } }

        // Camera-space position (x right, y up, z forward) of the closest camera that keeps every point in the frustum.
        static Vector3 Fit(IReadOnlyList<Vector3> points, Quaternion rotation, float tx, float ty, IReadOnlyList<Vector3> more, out float distance)
        {
            var inv = Quaternion.Inverse(rotation);
            float ax = float.MinValue, bx = float.MaxValue, ay = float.MinValue, by = float.MaxValue, near = float.MaxValue, far = float.MinValue;
            int count = points.Count, all = count + (more != null ? more.Count : 0);
            for (int i = 0; i < all; i++)
            {
                var p = inv * (i < count ? points[i] : more[i - count]);
                ax = Mathf.Max(ax, p.x - tx * p.z); bx = Mathf.Min(bx, p.x + tx * p.z);
                ay = Mathf.Max(ay, p.y - ty * p.z); by = Mathf.Min(by, p.y + ty * p.z);
                near = Mathf.Min(near, p.z); far = Mathf.Max(far, p.z);
            }
            float z = Mathf.Min((bx - ax) / (2f * tx), (by - ay) / (2f * ty));
            distance = (near + far) * 0.5f - z;
            return new Vector3((ax + bx) * 0.5f, (ay + by) * 0.5f, z);
        }
    }
}
