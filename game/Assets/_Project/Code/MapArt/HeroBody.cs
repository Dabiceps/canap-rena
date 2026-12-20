using CanapRena.Core;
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

        static readonly Material[] Outlines = new Material[4];
        static GameObject _prefab;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Mask = ~0;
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
            animator.Play(0, 0, id * 0.27f); // four players do not breathe in step
            return true;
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
