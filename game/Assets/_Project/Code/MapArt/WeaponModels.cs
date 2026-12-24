using System.Collections.Generic;
using CanapRena.Core;
using CanapRena.Gameplay;
using UnityEngine;
using UnityEngine.Rendering;

namespace CanapRena.MapArt
{
    /// <summary>
    /// The seven weapon models (Resources/&lt;name&gt;, made by docs/art/armes/blender). Same frame for all: origin in the grip, grip axis along
    /// +Y, front (cutting edge, shot) along <see cref="Front"/>. Materials by name: "Acier" (painted steel, leather, wood), "Joueur" (the
    /// player colour) and "Tranchant" (cutting edges and points: neutral steel, its own material per player so that an element can light it).
    /// The parts "_Contour" are the same shapes with smoothed normals, drawn only as the outline.
    /// </summary>
    public static class WeaponModels
    {
        public const string Light = "EpeeLegere", Heavy = "EpeeLourde", Dagger = "Dague", Spear = "Lance", Bow = "Arc", Crossbow = "Arbalete", Disc = "Disque";
        public const string Arrow = "Arc_Fleche", Bolt = "Arbalete_Carreau", BowString = "Arc_Corde", OutlineSuffix = "_Contour";
        public static readonly Vector3 Front = Vector3.left;

        static readonly Dictionary<string, GameObject> Prefabs = new Dictionary<string, GameObject>();
        static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Prefabs.Clear(); Materials.Clear(); }

        /// <summary>The model of a weapon. No weapon = the light sword, like the simulation.</summary>
        public static string NameOf(WeaponDefinition weapon)
        {
            if (weapon == null) return Light;
            switch (weapon.kind)
            {
                case WeaponKind.Crossbow: return Crossbow;
                case WeaponKind.Bow: return Bow;
                case WeaponKind.Disc: return Disc;
            }
            switch (weapon.id)
            {
                case "WEAPON_HEAVY": return Heavy;
                case "WEAPON_DAGGER": return Dagger;
                case "WEAPON_SPEAR": return Spear;
                default: return Light;
            }
        }

        /// <summary>A dressed copy, or null when the model is missing.</summary>
        public static GameObject Create(string model, int id, Transform parent)
        {
            id = ((id % 4) + 4) % 4;
            if (!Prefabs.TryGetValue(model, out var prefab) || prefab == null) Prefabs[model] = prefab = Resources.Load<GameObject>(model);
            if (prefab == null) return null;
            var go = Object.Instantiate(prefab, parent, false);
            go.name = model;
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            string paint = model == Light ? "EpeeLegereCouleurs" : "ArmesCouleurs";
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                bool outline = r.name.EndsWith(OutlineSuffix);
                r.shadowCastingMode = outline ? ShadowCastingMode.Off : ShadowCastingMode.On;
                var list = r.sharedMaterials;
                for (int i = 0; i < list.Length; i++)
                    list[i] = outline ? HeroBody.Outline(id) : Dress(paint, list[i] != null ? list[i].name : "", id);
                r.sharedMaterials = list;
            }
            return go;
        }

        /// <summary>One part of a model alone (an arrow, a bolt, the disc), centred on its own middle: for the flight.</summary>
        public static GameObject CreateCentred(string model, string part, int id, Transform parent)
        {
            var root = new GameObject(part);
            var go = Create(model, id, root.transform);
            if (go == null) { Object.Destroy(root); return null; }
            var bounds = new Bounds();
            bool any = false;
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                bool wanted = r.name == part || r.name == part + OutlineSuffix;
                r.enabled = wanted;
                if (!wanted) continue;
                if (any) bounds.Encapsulate(r.bounds); else bounds = r.bounds;
                any = true;
            }
            go.transform.localPosition = -bounds.center; // the root is still at the world origin
            root.transform.SetParent(parent, false);
            return root;
        }

        static Material Dress(string paint, string slot, int id)
        {
            bool player = slot.StartsWith("Joueur"), edge = slot.StartsWith("Tranchant");
            int ci = PlayerPalette.IndexOf(id);
            string key = paint + (player ? "_Joueur" + ci : edge ? "_Tranchant" + ci : "_Acier");
            if (Materials.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Resources.Load<Material>("LookTestShader_B").shader) { name = key };
            m.SetTexture("_BaseMap", Resources.Load<Texture2D>(paint));
            m.SetColor("_BaseColor", player ? PlayerPalette.Get(id) : Color.white);
            m.SetColor("_ShadowTint", new Color(0.70f, 0.72f, 0.95f));
            m.SetFloat("_SideDarken", 0f);
            return Materials[key] = m;
        }
    }
}
