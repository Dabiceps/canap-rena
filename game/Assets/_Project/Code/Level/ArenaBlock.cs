using UnityEngine;

namespace CanapRena.Level
{
    /// <summary>Marks a built block with its grid cell (for later destruction / sudden death).</summary>
    public sealed class ArenaBlock : MonoBehaviour
    {
        public CellKind Kind;
        public int X;
        public int Z;
        public bool Destructible;
        public bool Bounces;
        /// <summary>Pooled block shown for a temporary cell (pillar, slab); never part of the baked arena.</summary>
        public bool Temporary;
    }
}
