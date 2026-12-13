using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>Ground = any non-trigger collider below the position that does not belong to a PlayerAgent.</summary>
    public sealed class PhysicsGroundProbe : IGroundProbe
    {
        readonly RaycastHit[] _hits = new RaycastHit[8];
        readonly LayerMask _mask;
        readonly float _height;
        readonly float _depth;

        public PhysicsGroundProbe(LayerMask mask, float height, float depth)
        {
            _mask = mask;
            _height = height;
            _depth = depth;
        }

        public bool HasGround(Vector3 position)
        {
            int count = Physics.RaycastNonAlloc(position + Vector3.up * _height, Vector3.down, _hits, _height + _depth,
                _mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (_hits[i].collider.GetComponentInParent<PlayerAgent>() == null) return true;
            return false;
        }
    }
}
