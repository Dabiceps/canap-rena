using CanapRena.Core;
using NUnit.Framework;

namespace CanapRena.Tests.Core
{
    public class GridTerrainTests
    {
        const TerrainCellKind V = TerrainCellKind.Void, F = TerrainCellKind.Floor, B = TerrainCellKind.Block, R = TerrainCellKind.Ramp;

        // 5x5: floor everywhere level 0; (2,2) mound level 1; (1,2) ramp rising +x from 0 to 1;
        // (3,3) destructible cover h1 (no bounce); (0,0) low wall h1 (bounces); (4,4) void.
        static GridTerrain Build()
        {
            const int w = 5, d = 5, n = w * d;
            var kinds = new TerrainCellKind[n];
            var levels = new int[n];
            var heights = new float[n];
            var bounces = new bool[n];
            var destructible = new bool[n];
            var riseX = new sbyte[n];
            var riseZ = new sbyte[n];
            for (int i = 0; i < n; i++) kinds[i] = F;
            levels[2 * w + 2] = 1;
            kinds[2 * w + 1] = R; riseX[2 * w + 1] = 1;
            kinds[3 * w + 3] = B; heights[3 * w + 3] = 1f; destructible[3 * w + 3] = true;
            kinds[0] = B; heights[0] = 1f; bounces[0] = true;
            kinds[4 * w + 4] = V;
            return new GridTerrain(w, d, kinds, levels, heights, bounces, destructible, riseX, riseZ);
        }

        [Test]
        public void FlatGroundHeight()
        {
            var t = Build();
            Assert.IsTrue(t.TryGetGroundHeight(3.5f, 0.5f, out float y));
            Assert.AreEqual(0f, y, 1e-5f);
        }

        [Test]
        public void MoundIsRaised()
        {
            Assert.IsTrue(Build().TryGetGroundHeight(2.5f, 2.5f, out float y));
            Assert.AreEqual(1f, y, 1e-5f);
        }

        [Test]
        public void RampRisesAlongItsAxis()
        {
            var t = Build();
            Assert.IsTrue(t.TryGetGroundHeight(1.0f, 2.5f, out float lo));
            Assert.IsTrue(t.TryGetGroundHeight(1.5f, 2.5f, out float mid));
            Assert.IsTrue(t.TryGetGroundHeight(1.99f, 2.5f, out float hi));
            Assert.AreEqual(0f, lo, 1e-5f);
            Assert.AreEqual(0.5f, mid, 1e-5f);
            Assert.AreEqual(0.99f, hi, 1e-4f);
            Assert.IsFalse(t.IsBlocked(1, 2, 0f, 1.8f, out _), "a ramp never blocks");
        }

        [Test]
        public void VoidAndOutsideHaveNoGround()
        {
            var t = Build();
            Assert.IsFalse(t.TryGetGroundHeight(4.5f, 4.5f, out _));
            Assert.IsFalse(t.TryGetGroundHeight(-0.1f, 1f, out _));
            Assert.IsFalse(t.TryGetGroundHeight(5.0f, 1f, out _));
        }

        [Test]
        public void BlockBlocksOnlyOverlappingSpans()
        {
            var t = Build();
            Assert.IsTrue(t.IsBlocked(3, 3, 0f, 1.8f, out bool bounces));
            Assert.IsFalse(bounces);
            Assert.IsFalse(t.IsBlocked(3, 3, 1f, 2.8f, out _), "standing on top: not blocked");
            Assert.IsFalse(t.IsBlocked(3, 2, 0f, 1.8f, out _), "plain floor never blocks");
            Assert.IsTrue(t.IsBlockedAt(3.4f, 3.9f, 0f, 1.8f, out _));
            Assert.IsTrue(t.TryGetGroundHeight(3.5f, 3.5f, out float top));
            Assert.AreEqual(1f, top, 1e-5f, "ground on a block is its top");
        }

        [Test]
        public void LowWallBounces()
        {
            Assert.IsTrue(Build().IsBlocked(0, 0, 0f, 1.8f, out bool bounces));
            Assert.IsTrue(bounces);
        }

        [Test]
        public void DestroyReleasesPassageOnlyForDestructible()
        {
            var t = Build();
            Assert.IsFalse(t.DestroyBlock(0, 0), "the low wall is fixed");
            Assert.IsTrue(t.IsBlocked(0, 0, 0f, 1.8f, out _));
            Assert.IsTrue(t.DestroyBlock(3, 3));
            Assert.IsFalse(t.IsBlocked(3, 3, 0f, 1.8f, out _));
            Assert.IsTrue(t.TryGetGroundHeight(3.5f, 3.5f, out float y));
            Assert.AreEqual(0f, y, 1e-5f);
            Assert.IsFalse(t.DestroyBlock(3, 3), "already gone");
        }

        [Test]
        public void CollapseRingZeroThenOne()
        {
            var t = Build();
            int c0 = t.CollapseRing(0);
            Assert.AreEqual(15, c0, "ring 0 of 5x5 = 16 cells, minus the already-void (4,4)");
            Assert.IsFalse(t.TryGetGroundHeight(0.5f, 0.5f, out _));
            Assert.IsFalse(t.IsBlocked(0, 0, 0f, 1.8f, out _), "a collapsed wall no longer blocks");
            Assert.IsTrue(t.TryGetGroundHeight(1.5f, 1.5f, out _), "ring 1 still stands");
            t.CollapseRing(1);
            Assert.IsFalse(t.TryGetGroundHeight(1.5f, 1.5f, out _));
            Assert.IsFalse(t.TryGetGroundHeight(1.5f, 2.5f, out _), "ramp on ring 1 collapses too");
            Assert.IsTrue(t.TryGetGroundHeight(2.5f, 2.5f, out _), "centre (ring 2) stays");
        }

        [Test]
        public void VersionChangesOnMutationOnly()
        {
            var t = Build();
            int v = t.Version;
            t.TryGetGroundHeight(1f, 1f, out _);
            Assert.AreEqual(v, t.Version);
            t.DestroyBlock(3, 3);
            Assert.Greater(t.Version, v);
            v = t.Version;
            t.CollapseRing(0);
            Assert.Greater(t.Version, v);
            v = t.Version;
            t.CollapseRing(0);
            Assert.AreEqual(v, t.Version, "nothing left to collapse: no change");
        }

        [Test]
        public void ResetRestoresInitialState()
        {
            var t = Build();
            t.DestroyBlock(3, 3);
            t.CollapseRing(0);
            int v = t.Version;
            t.Reset();
            Assert.Greater(t.Version, v);
            Assert.IsTrue(t.IsBlocked(3, 3, 0f, 1.8f, out _));
            Assert.IsTrue(t.IsBlocked(0, 0, 0f, 1.8f, out _));
            Assert.IsTrue(t.TryGetGroundHeight(0.5f, 4.5f, out _));
        }
    }
}
