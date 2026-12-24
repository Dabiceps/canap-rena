using UnityEngine;

namespace CanapRena.MapArt
{
    /// <summary>Four golden stars that turn around the head of who struck a parry, as long as he is dazed. Looks only; HeroMotion places them.</summary>
    sealed class HeroDaze : MonoBehaviour
    {
        const int Count = 4;
        const float Around = 0.46f, Above = 0.34f, Size = 0.19f, Turns = 1.15f;
        static Mesh _star;
        static Material _gold;
        readonly Transform[] _stars = new Transform[Count];
        float _angle;

        public static HeroDaze Create(Transform hero)
        {
            var daze = new GameObject("Daze").AddComponent<HeroDaze>();
            daze.transform.SetParent(hero, false);
            if (_star == null) _star = Star();
            if (_gold == null)
            {
                _gold = new Material(Resources.Load<Material>("LookTestShader_B").shader) { name = "DazeStar", hideFlags = HideFlags.DontSave };
                _gold.SetColor("_BaseColor", new Color32(0xFF, 0xC4, 0x3C, 0xFF));
                _gold.SetColor("_ShadowTint", new Color(0.95f, 0.72f, 0.55f));
                _gold.SetFloat("_SideDarken", 0f);
                _gold.SetColor("_HitColor", new Color(1f, 0.93f, 0.55f)); // a light of their own: read at once, at night too
                _gold.SetFloat("_HitFlash", 0.45f);
            }
            for (int i = 0; i < Count; i++)
            {
                var star = new GameObject("Star" + i);
                star.AddComponent<MeshFilter>().sharedMesh = _star;
                var r = star.AddComponent<MeshRenderer>();
                r.sharedMaterial = _gold;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                daze._stars[i] = star.transform;
                star.transform.SetParent(daze.transform, false);
            }
            return daze;
        }

        /// <summary><paramref name="weight"/> 0-1: they come out of the head and go back into it. <paramref name="size"/>: of the body (the Giant).</summary>
        public void Show(Vector3 head, float size, float weight)
        {
            if (gameObject.activeSelf != weight > 0f) gameObject.SetActive(weight > 0f);
            if (weight <= 0f) return;
            _angle += Time.deltaTime * Turns * 360f;
            float parent = Mathf.Max(0.01f, transform.parent.lossyScale.x);
            for (int i = 0; i < Count; i++)
            {
                float a = (_angle + i * 360f / Count) * Mathf.Deg2Rad;
                _stars[i].position = head + new Vector3(Mathf.Cos(a) * Around * weight, Above + 0.05f * Mathf.Sin(a * 2f + i), Mathf.Sin(a) * Around * weight) * size;
                _stars[i].rotation = Quaternion.Euler(-35f, 90f - a * Mathf.Rad2Deg, _angle * 0.5f + i * 40f);
                _stars[i].localScale = Vector3.one * (Size * weight * size / parent);
            }
        }

        static Mesh Star()
        {
            var points = new Vector3[60];
            var faces = new int[60];
            Vector3 Rim(int i) { float a = i * Mathf.PI / 5f, r = i % 2 == 0 ? 1f : 0.48f; return new Vector3(Mathf.Sin(a) * r, Mathf.Cos(a) * r, 0f); }
            for (int i = 0; i < 10; i++)
            {
                points[i * 6] = new Vector3(0f, 0f, -0.38f); points[i * 6 + 1] = Rim(i); points[i * 6 + 2] = Rim(i + 1);
                points[i * 6 + 3] = new Vector3(0f, 0f, 0.38f); points[i * 6 + 4] = Rim(i + 1); points[i * 6 + 5] = Rim(i);
            }
            for (int i = 0; i < 60; i++) faces[i] = i;
            var mesh = new Mesh { name = "DazeStar", hideFlags = HideFlags.DontSave, vertices = points, triangles = faces, uv = new Vector2[60] };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
