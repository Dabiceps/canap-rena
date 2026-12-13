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
    }
}
