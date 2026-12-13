using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>Tells the simulation whether there is ground under a position (void = fall after coyote time).</summary>
    public interface IGroundProbe
    {
        bool HasGround(Vector3 position);
    }

    /// <summary>Ground everywhere.</summary>
    public sealed class InfiniteGroundProbe : IGroundProbe
    {
        public bool HasGround(Vector3 position) => true;
    }

    /// <summary>A flat rectangle on the XZ plane, void around (tests, flat test scene).</summary>
    public sealed class RectGroundProbe : IGroundProbe
    {
        readonly Vector2 _min;
        readonly Vector2 _max;

        public RectGroundProbe(Vector2 min, Vector2 max)
        {
            _min = min;
            _max = max;
        }

        public bool HasGround(Vector3 p) => p.x >= _min.x && p.x <= _max.x && p.z >= _min.y && p.z <= _max.y;
    }
}
