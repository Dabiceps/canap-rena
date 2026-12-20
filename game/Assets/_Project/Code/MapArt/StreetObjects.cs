using System;
using CanapRena.Level;
using UnityEngine;

namespace CanapRena.MapArt
{
    /// <summary>
    /// The things standing on the street: crates, bells, lamp posts, garlands. Each has its own mesh with hard edges and never goes
    /// through <see cref="SurfaceNets"/>, which is for the ground and the houses. The footprint stays the one of the map cells.
    /// </summary>
    public static class StreetObjects
    {
        /// <summary>The object as it stands now; <paramref name="stands"/>(cell) = this cell is not broken yet.</summary>
        public static void Build(MeshBuffer b, StreetProp p, int mapWidth, Func<int, bool> stands)
        {
            if (p.Look == "bell")
            {
                if (stands(p.Cells[0])) Bell(b, new Vector3((p.X0 + p.X1 + 1) * 0.5f, p.Level, (p.Z0 + p.Z1 + 1) * 0.5f));
                return;
            }
            foreach (int i in p.Cells)
                if (stands(i)) Crate(b, new Vector3(i % mapWidth, p.Level, i / mapWidth));
        }

        // One crate per cell, 1 m. Plain box: the style comes from the art direction.
        static void Crate(MeshBuffer b, Vector3 corner) => b.Box(corner, corner + Vector3.one, Paint.Crate);

        static void Bell(MeshBuffer b, Vector3 foot)
        {
            b.Lathe(foot, new[]
            {
                new Vector2(1.04f, 0f), new Vector2(1.06f, 0.12f), new Vector2(0.92f, 0.2f), new Vector2(0.9f, 0.36f), new Vector2(0.95f, 0.42f), new Vector2(0.88f, 0.48f),
                new Vector2(0.78f, 0.9f), new Vector2(0.82f, 0.96f), new Vector2(0.74f, 1.02f), new Vector2(0.68f, 1.2f), new Vector2(0.45f, 1.5f), new Vector2(0f, 1.6f),
            }, 28, Paint.Bronze);
            const int n = 24; // crown ring
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                b.Sphere(foot + new Vector3(Mathf.Cos(a) * 0.2f, 1.72f + Mathf.Sin(a) * 0.17f, 0f), 0.075f, 1f, Paint.Bronze);
            }
        }

        public static void LampPost(MeshBuffer b, Vector3 foot)
        {
            b.Lathe(foot, new[] { new Vector2(0.08f, 0f), new Vector2(0.06f, 1.5f) }, 8, Paint.Post);
            b.Box(foot + new Vector3(-0.18f, 1.44f, -0.18f), foot + new Vector3(0.18f, 1.86f, 0.18f), Paint.Lantern);
            b.Lathe(foot + Vector3.up * 1.87f, new[] { new Vector2(0.28f, 0f), new Vector2(0f, 0.22f) }, 4, Paint.RoofBlue);
        }

        public static void Garland(MeshBuffer b, in ArenaProp p)
        {
            const int n = 16;
            for (int i = 0; i < n; i++)
            {
                Vector3 a = StreetMeshes.GarlandPoint(p, i / (float)n), c = StreetMeshes.GarlandPoint(p, (i + 1) / (float)n);
                var d = (c - a).normalized;
                var u = Vector3.Cross(d, Vector3.up).normalized * 0.02f;
                var v = Vector3.Cross(u, d).normalized * 0.02f;
                if (v.y < 0f) v = -v;
                b.Face(Paint.Post, a - u, c - u, c + v, a + v);
                b.Face(Paint.Post, a + v, c + v, c - u, a - u);
                b.Face(Paint.Post, a + v, c + v, c + u, a + u);
                b.Face(Paint.Post, a + u, c + u, c + v, a + v);
            }
            b.Sphere(StreetMeshes.GarlandPoint(p, 0.22f) + Vector3.down * 0.26f, 0.2f, 1.2f, Paint.Lantern);
            b.Sphere(StreetMeshes.GarlandPoint(p, 0.5f) + Vector3.down * 0.26f, 0.2f, 1.2f, Paint.Lantern);
            b.Sphere(StreetMeshes.GarlandPoint(p, 0.78f) + Vector3.down * 0.26f, 0.2f, 1.2f, Paint.Lantern);
        }
    }
}
