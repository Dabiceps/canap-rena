using System.Linq;
using CanapRena.Core;
using CanapRena.Gameplay;
using UnityEngine;

namespace CanapRena.MapArt
{
    /// <summary>
    /// Puts the hero model (Resources/HerosHomme) on an agent in place of its placeholder block. Looks only: the collisions and
    /// the hit boxes stay those of the simulation. The sword goes on the bone "Weapon.R".
    /// </summary>
    public static class HeroBody
    {
        public const string ObjectName = "HeroBody", WeaponBone = "Weapon.R";

        /// <summary>One bit per player: who wears the hero model (all of them by default; a capture can compare with the block).</summary>
        public static int Mask = ~0;

        /// <summary>Plain blade in the hand, only there to read the strike until the real sword comes.</summary>
        public static bool TrainingBlade = true;
        const float BladeLength = 1.05f;

        static Mesh _blade;
        static Material _steel;
        static readonly Material[] Outlines = new Material[4];
        static GameObject _prefab;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Mask = ~0;
            TrainingBlade = true;
            _blade = null;
            _steel = null;
            _prefab = null;
            System.Array.Clear(Outlines, 0, 4);
        }

        /// <summary>False when this player keeps the placeholder look.</summary>
        internal static bool Wear(Transform agent, int id, string ring)
        {
            if ((Mask & (1 << id)) == 0) return false;
            if (agent.Find(ObjectName) != null) return true;
            if (_prefab == null) _prefab = Resources.Load<GameObject>("HerosHomme");
            if (_prefab == null) return false;
            foreach (var r in agent.GetComponentsInChildren<MeshRenderer>(true))
                if (r.name != ring) r.enabled = false;
            var go = Object.Instantiate(_prefab, agent, false);
            go.name = ObjectName;
            var skin = go.GetComponentInChildren<SkinnedMeshRenderer>();
            skin.sharedMaterials = new[] { skin.sharedMaterial, Outline(id) }; // one sub mesh: the second material draws it again
            var animator = go.GetComponent<Animator>();
            animator.Play("Garde", 0, id * 0.27f); // four players do not breathe in step
            go.AddComponent<HeroMotion>().Init(agent.GetComponent<PlayerAgent>());
            if (TrainingBlade) AddBlade(go);
            return true;
        }

        static void AddBlade(GameObject hero)
        {
            var bone = hero.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == WeaponBone);
            if (bone == null) return;
            if (_blade == null)
            {
                // a flat diamond, its length along the Y axis of the bone
                const float w = 0.035f, t = 0.012f, tip = BladeLength, neck = BladeLength - 0.12f;
                var ring = new[] { new Vector3(w, 0, 0), new Vector3(0, 0, t), new Vector3(-w, 0, 0), new Vector3(0, 0, -t) };
                var v = ring.Select(p => p - new Vector3(0, 0.12f, 0)).Concat(ring.Select(p => p + new Vector3(0, neck, 0))).Append(new Vector3(0, tip, 0)).ToArray();
                var tri = new System.Collections.Generic.List<int>();
                for (int i = 0; i < 4; i++) { int j = (i + 1) % 4; tri.AddRange(new[] { i, i + 4, j + 4, i, j + 4, j, i + 4, 8, j + 4 }); }
                tri.AddRange(new[] { 0, 1, 2, 0, 2, 3 });
                _blade = new Mesh { name = "TrainingBlade", vertices = v, triangles = tri.ToArray() };
                _blade.RecalculateNormals();
                _blade.RecalculateBounds();
                _steel = new Material(Resources.Load<Material>("LookTestShader_B").shader) { name = "TrainingBlade" };
                _steel.SetColor("_BaseColor", new Color(0.80f, 0.86f, 0.95f));
                _steel.SetColor("_ShadowTint", new Color(0.70f, 0.72f, 0.95f));
                _steel.SetFloat("_SideDarken", 0f);
            }
            var go = new GameObject("TrainingBlade");
            go.transform.SetParent(bone, false);
            go.AddComponent<MeshFilter>().sharedMesh = _blade;
            go.AddComponent<MeshRenderer>().sharedMaterials = new[] { _steel, hero.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterials[1] };
        }

        static Material Outline(int id)
        {
            if (Outlines[id] != null) return Outlines[id];
            var c = PlayerPalette.Get(id);
            var line = new Material(Resources.Load<Material>("LookTestShader_Outline").shader) { name = "Hero_Outline" + id };
            line.SetColor("_OutlineColor", Color.Lerp(new Color(c.r * 0.3f, c.g * 0.3f, c.b * 0.3f), new Color32(0x1A, 0x14, 0x20, 0xFF), 0.5f));
            line.SetFloat("_OutlineWidth", 1.1f); // thinner than the objects (1.7): from far, a thick line eats the small shapes
            line.SetFloat("_Radial", 0f);
            return Outlines[id] = line;
        }
    }
}
