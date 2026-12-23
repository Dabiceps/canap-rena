using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>Grey shapes of the first lot of spells (SORTS_V3 §1 and §7): one silhouette per family, at the real size of what hurts. Never a player's colour.</summary>
    public sealed partial class PlaceholderView
    {
        static readonly Color IceDark = new Color32(0x3E, 0x92, 0xB8, 0xFF);

        // ---- ice: matte facets at ground level, no curve ----

        /// <summary>The spike is one long point, a shard a short one.</summary>
        bool DrawSpike(ProjectileState p)
        {
            if (p.SplitShards <= 0 && !p.Shard) return false;
            var look = Quaternion.LookRotation(Planar(p.Direction), Vector3.up);
            float length = p.Shard ? 0.7f : 1.3f, height = p.Shard ? 0.35f : 0.55f, width = Mathf.Max(0.3f, p.Radius * 2f);
            var at = p.Position + Vector3.up * (height * 0.5f + GroundOffset);
            Draw(Shape.Spike, at, look, new Vector3(width, height, length), Frost);
            if (!p.Shard) Draw(Shape.Spike, at - p.Direction * 0.5f + Vector3.up * 0.1f, look * Quaternion.Euler(-24f, 0f, 0f), new Vector3(width * 0.8f, height, 0.8f), IceDark);
            return true;
        }

        void OnSpellMoment(GameplayEvent e)
        {
            if ((e.Tags & AugTag.FROST) != 0)
                for (int i = -1; i <= 1; i++) // the break: points standing up behind the target
                    Add(Shape.Spike, Ground(e.Position) + Vector3.up * 0.3f, Quaternion.LookRotation(Planar(e.Direction), Vector3.up) * Quaternion.Euler(-35f, i * 35f, 0f),
                        new Vector3(0.25f, 0.25f, 0.8f), i == 0 ? White : Frost, 0.18f);
        }

        // ---- meshes ----

        /// <summary>A four-sided point along +Z, one unit long, wide and high: flat facets.</summary>
        static Mesh SpikeMesh()
        {
            Vector3 tip = new Vector3(0f, 0f, 0.5f), tail = new Vector3(0f, 0f, -0.5f);
            Vector3[] ring = { new Vector3(0.5f, 0f, -0.2f), new Vector3(0f, 0.5f, -0.2f), new Vector3(-0.5f, 0f, -0.2f), new Vector3(0f, -0.5f, -0.2f) };
            var vertices = new Vector3[24];
            int n = 0;
            for (int i = 0; i < 4; i++)
            {
                Vector3 a = ring[i], b = ring[(i + 1) % 4];
                vertices[n++] = tip; vertices[n++] = a; vertices[n++] = b;
                vertices[n++] = tail; vertices[n++] = b; vertices[n++] = a;
            }
            return Facets(vertices);
        }

        /// <summary>A mesh of separate triangles (one flat normal each).</summary>
        static Mesh Facets(Vector3[] vertices)
        {
            var triangles = new int[vertices.Length];
            for (int i = 0; i < triangles.Length; i++) triangles[i] = i;
            var mesh = new Mesh { name = "Placeholder", vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
