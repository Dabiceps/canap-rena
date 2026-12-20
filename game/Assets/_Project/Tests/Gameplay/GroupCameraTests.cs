using System.Collections.Generic;
using CanapRena.MapArt;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>Framing of the GDD: everyone in view with a margin, closer when they are close, never closer than 60 % of the wide shot.</summary>
    public sealed class GroupCameraTests
    {
        const float Fov = 28f, Aspect = 16f / 9f;
        static readonly Quaternion Rotation = Quaternion.Euler(50f, -14f, 0f);
        static readonly List<Vector3> Arena = new List<Vector3> { new Vector3(0, 0, 0), new Vector3(37, 3, 0), new Vector3(0, 2, 26), new Vector3(37, 5, 26) };

        static Vector3 Frame(List<Vector3> points, out float distance) => GroupCamera.Frame(points, Arena, Rotation, Fov, Aspect, out distance);

        // Viewport position (0-1) of a point.
        static Vector2 See(Vector3 camera, Vector3 p)
        {
            var v = Quaternion.Inverse(Rotation) * (p - camera);
            float ty = Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad);
            return new Vector2(0.5f + v.x / (v.z * ty * Aspect) * 0.5f, 0.5f + v.y / (v.z * ty) * 0.5f);
        }

        [Test]
        public void EveryPlayer_IsInside_WithTheMargin()
        {
            var players = new List<Vector3> { new Vector3(8, 0, 6), new Vector3(24, 3, 9), new Vector3(14, 2, 17), new Vector3(20, 4, 15) };
            var cam = Frame(players, out _);
            foreach (var p in players)
            {
                var v = See(cam, p);
                Assert.That(v.x, Is.InRange(GroupCamera.Margin - 0.001f, 1f - GroupCamera.Margin + 0.001f));
                Assert.That(v.y, Is.InRange(GroupCamera.Margin - 0.001f, 1f - GroupCamera.Margin + 0.001f));
            }
        }

        [Test]
        public void CloserWhenTheyAreClose_WithinLimits()
        {
            var wide = Frame(new List<Vector3>(), out float widest);
            foreach (var p in Arena) Assert.That(See(wide, p).x, Is.InRange(0f, 1f));
            Frame(new List<Vector3> { new Vector3(18, 2, 12), new Vector3(19, 2, 12) }, out float close);
            Assert.AreEqual(widest * GroupCamera.ClosestFraction, close, 0.01f);
            Frame(new List<Vector3> { new Vector3(6, 0, 4), new Vector3(28, 3, 18) }, out float middle);
            Assert.Greater(middle, close);
            Assert.LessOrEqual(middle, widest + 0.01f);
            var all = Frame(new List<Vector3>(Arena), out float far);
            Assert.AreEqual(widest, far, 0.01f);
            Assert.Less(Vector3.Distance(all, wide), 0.01f, "players in the four corners: the whole arena");
        }
    }
}
