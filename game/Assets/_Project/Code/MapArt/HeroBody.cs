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

        /// <summary>The light sword (weapons art, style "Large") in the hand. Looks only: the reach stays the simulation's.</summary>
        public static bool TrainingBlade = true;
        public const string SwordName = "EpeeLegere";

        static GameObject _sword;
        static Material _steel;
        static readonly Material[] Guards = new Material[4];
        static readonly Material[] Outlines = new Material[4], Skins = new Material[4];
        static GameObject _prefab;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Mask = ~0;
            TrainingBlade = true;
            _sword = null;
            _steel = null;
            System.Array.Clear(Guards, 0, 4);
            System.Array.Clear(Skins, 0, 4);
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
            var body = Skin(id, skin.sharedMaterial);
            // sub meshes: the features of the face, then the rest. The extra material draws the last one again: no outline inside the face
            skin.sharedMaterials = new[] { body, body, Outline(id) };
            var animator = go.GetComponent<Animator>();
            animator.Play("Garde", 0, id * 0.27f); // four players do not breathe in step
            go.AddComponent<HeroCloth>(); // reads the bind pose: before the first frame of the animator
            go.AddComponent<HeroMotion>().Init(agent.GetComponent<PlayerAgent>());
            if (TrainingBlade) AddSword(go, id);
            return true;
        }

        /// <summary>
        /// The hero for a menu: the model of Resources/<paramref name="model"/> in its guard pose (the rest animation), no weapon, no motion
        /// script, tunic and outline in the colour of the player. Null when the model does not exist. The caller places and destroys it.
        /// </summary>
        public static GameObject CreatePuppet(string model, Color color, float phase)
        {
            var prefab = Resources.Load<GameObject>(model);
            if (prefab == null) return null;
            var go = Object.Instantiate(prefab);
            go.name = "Puppet";
            var skin = go.GetComponentInChildren<SkinnedMeshRenderer>();
            if (skin != null)
            {
                var body = PuppetSkin(color, skin.sharedMaterial);
                skin.sharedMaterials = new[] { body, body, OutlineOf(color) }; // as in Wear
            }
            var animator = go.GetComponent<Animator>();
            if (animator != null) animator.Play("Garde", 0, Mathf.Repeat(phase, 1f));
            go.AddComponent<HeroCloth>(); // reads the bind pose: before the first frame of the animator
            return go;
        }

        static readonly System.Collections.Generic.Dictionary<Color, Material> PuppetOutlines = new System.Collections.Generic.Dictionary<Color, Material>(), PuppetSkins = new System.Collections.Generic.Dictionary<Color, Material>();

        static Material PuppetSkin(Color c, Material source)
            => PuppetSkins.TryGetValue(c, out var m) && m != null ? m : PuppetSkins[c] = Dyed(c, source, "Puppet_Skin");

        static Material OutlineOf(Color c)
        {
            if (PuppetOutlines.TryGetValue(c, out var m) && m != null) return m;
            m = new Material(Resources.Load<Material>("LookTestShader_Outline").shader) { name = "Puppet_Outline" };
            m.SetColor("_OutlineColor", Color.Lerp(new Color(c.r * 0.3f, c.g * 0.3f, c.b * 0.3f), new Color32(0x1A, 0x14, 0x20, 0xFF), 0.5f));
            m.SetFloat("_OutlineWidth", 1.1f);
            m.SetFloat("_Radial", 0f);
            m.SetFloat("_Behind", 0.04f);
            return PuppetOutlines[c] = m;
        }

        /// <summary>
        /// Resources/EpeeLegere (docs/art/armes/blender/epee.py): the sword, origin in the grip, blade along the Y axis of the bone, already
        /// tilted in the hand so that it clears the head on the run. Two parts: "EpeeLegere" (steel and leather, then the player colour on
        /// the guard plate and the laces) and "EpeeLegere_Contour", the same shape with smoothed normals, drawn only as the outline.
        /// </summary>
        static void AddSword(GameObject hero, int id)
        {
            var bone = hero.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == WeaponBone);
            if (bone == null) return;
            if (_sword == null) _sword = Resources.Load<GameObject>(SwordName);
            if (_sword == null) return;
            if (_steel == null)
            {
                _steel = new Material(Resources.Load<Material>("LookTestShader_B").shader) { name = "EpeeLegere_Acier" };
                _steel.SetTexture("_BaseMap", Resources.Load<Texture2D>("EpeeLegereCouleurs"));
                _steel.SetColor("_BaseColor", Color.white);
                _steel.SetColor("_ShadowTint", new Color(0.70f, 0.72f, 0.95f));
                _steel.SetFloat("_SideDarken", 0f);
            }
            if (Guards[id] == null)
            {
                Guards[id] = new Material(_steel) { name = "EpeeLegere_Joueur" + id };
                Guards[id].SetColor("_BaseColor", PlayerPalette.Get(id));
            }
            var go = Object.Instantiate(_sword, bone, false);
            go.name = SwordName;
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                if (r.name.EndsWith("_Contour")) { r.sharedMaterials = new[] { Outline(id) }; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
                else r.sharedMaterials = new[] { _steel, Guards[id] };
            }
        }

        /// <summary>The albedo holds everything but the player colour: the tunic and its skirt take it from the palette.</summary>
        static Material Skin(int id, Material source)
        {
            if (Skins[id] != null) return Skins[id];
            return Skins[id] = Dyed(PlayerPalette.Get(id), source, "HerosHomme_Joueur" + id);
        }

        static Material Dyed(Color c, Material source, string name)
        {
            var skin = new Material(source) { name = name };
            skin.SetColor("_TeamColor", c);
            // golden trims get lost on a golden tunic: dark bronze there
            Color.RGBToHSV(c, out float hue, out float saturation, out _);
            if (saturation > 0.4f && hue > 0.08f && hue < 0.19f) skin.SetColor("_TrimTint", new Color32(0x86, 0x5C, 0x50, 0xFF));
            return skin;
        }

        static Material Outline(int id)
        {
            if (Outlines[id] != null) return Outlines[id];
            var c = PlayerPalette.Get(id);
            var line = new Material(Resources.Load<Material>("LookTestShader_Outline").shader) { name = "Hero_Outline" + id };
            line.SetColor("_OutlineColor", Color.Lerp(new Color(c.r * 0.3f, c.g * 0.3f, c.b * 0.3f), new Color32(0x1A, 0x14, 0x20, 0xFF), 0.5f));
            line.SetFloat("_OutlineWidth", 1.1f); // thinner than the objects (1.7): from far, a thick line eats the small shapes
            line.SetFloat("_Radial", 0f);
            line.SetFloat("_Behind", 0.04f); // seen small, the line came through the lips and the nose
            return Outlines[id] = line;
        }
    }
}
