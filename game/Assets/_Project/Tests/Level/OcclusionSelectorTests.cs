using System.Collections.Generic;
using CanapRena.Level;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Level
{
    public class OcclusionSelectorTests
    {
        // Iso-like camera up and to the south of the player at the origin.
        static readonly Vector3 Cam = new Vector3(0f, 10f, -10f);
        readonly List<int> _res = new List<int>();

        static Bounds Box(Vector3 centre, Vector3 size) => new Bounds(centre, size);

        [Test]
        public void BlockBetweenCameraAndPlayer_IsSelected()
        {
            // On the segment from (0,10,-10) to (0,0.8,0), at t = 0.5: (0,5.4,-5).
            var blocks = new List<Bounds> { Box(new Vector3(0f, 5.4f, -5f), new Vector3(2f, 2f, 2f)) };
            OcclusionSelector.Select(Cam, new List<Vector3> { Vector3.zero }, blocks, _res);
            CollectionAssert.AreEqual(new[] { 0 }, _res);
        }

        [Test]
        public void BlockBesideTheSegment_IsNotSelected()
        {
            var blocks = new List<Bounds> { Box(new Vector3(6f, 5.4f, -5f), new Vector3(2f, 2f, 2f)) };
            OcclusionSelector.Select(Cam, new List<Vector3> { Vector3.zero }, blocks, _res);
            Assert.IsEmpty(_res);
        }

        [Test]
        public void BlockLowerThanPlayer_IsNotSelected()
        {
            // Floor slab under the feet of a player standing at y = 1.
            var blocks = new List<Bounds> { Box(new Vector3(0f, 0.5f, 0f), new Vector3(4f, 1f, 4f)) };
            OcclusionSelector.Select(Cam, new List<Vector3> { new Vector3(0f, 1f, 0f) }, blocks, _res);
            Assert.IsEmpty(_res);
        }

        [Test]
        public void BlockBehindThePlayer_IsNotSelected()
        {
            var blocks = new List<Bounds> { Box(new Vector3(0f, 0.8f, 5f), new Vector3(2f, 2f, 2f)) };
            OcclusionSelector.Select(Cam, new List<Vector3> { Vector3.zero }, blocks, _res);
            Assert.IsEmpty(_res);
        }

        [Test]
        public void NoPlayer_NoSelection()
        {
            var blocks = new List<Bounds> { Box(new Vector3(0f, 5.4f, -5f), new Vector3(2f, 2f, 2f)) };
            OcclusionSelector.Select(Cam, new List<Vector3>(), blocks, _res);
            Assert.IsEmpty(_res);
        }
    }
}
