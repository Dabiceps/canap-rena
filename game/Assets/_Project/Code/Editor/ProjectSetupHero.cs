using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace CanapRena.EditorTools
{
    /// <summary>
    /// Menu CanapRena/Build hero character: imports heros-homme.fbx as a Humanoid (the model is bound in an A pose, the avatar is
    /// described in a T pose), makes its toon material, its guard animation and the prefab Resources/HerosHomme used by PlayerLook.
    /// </summary>
    public static class ProjectSetupHero
    {
        const string Dir = "Assets/_Project/Art/Models/Characters/HerosHomme";
        const string Model = Dir + "/heros-homme.fbx", Guard = Dir + "/heros-homme-garde.fbx", Albedo = Dir + "/heros-homme-couleur.png";
        const string PrefabDir = "Assets/_Project/Art/Models/Characters/Resources";

        static readonly (string human, string bone)[] Bones =
        {
            ("Hips", "Hips"), ("Spine", "Spine"), ("Chest", "Chest"), ("Neck", "Neck"), ("Head", "Head"),
        };

        static readonly (string human, string bone)[] SideBones =
        {
            ("Shoulder", "Shoulder"), ("UpperArm", "UpperArm"), ("LowerArm", "LowerArm"), ("Hand", "Hand"),
            ("UpperLeg", "UpperLeg"), ("LowerLeg", "LowerLeg"), ("Foot", "Foot"), ("Toes", "Toes"),
            // the four fingers move together: one chain, mapped on the middle finger
            (" Middle Proximal", "Fingers1"), (" Middle Intermediate", "Fingers2"), (" Thumb Proximal", "Thumb1"), (" Thumb Intermediate", "Thumb2"),
        };

        [MenuItem("CanapRena/Build hero character")]
        public static void Create()
        {
            AssetDatabase.Refresh();
            var tex = (TextureImporter)AssetImporter.GetAtPath(Albedo);
            tex.maxTextureSize = 1024;
            tex.sRGBTexture = true;
            tex.mipmapEnabled = true;
            tex.alphaSource = TextureImporterAlphaSource.None;
            tex.SaveAndReimport();

            var model = Importer(Model);
            model.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            model.importAnimation = false;
            model.animationType = ModelImporterAnimationType.Generic;
            model.SaveAndReimport();
            var description = TPose(AssetDatabase.LoadAssetAtPath<GameObject>(Model));
            model.animationType = ModelImporterAnimationType.Human;
            model.humanDescription = description;
            model.SaveAndReimport();
            var avatar = AssetDatabase.LoadAllAssetsAtPath(Model).OfType<Avatar>().FirstOrDefault();
            if (avatar == null || !avatar.isValid || !avatar.isHuman) { Debug.LogError("[Hero] the avatar is not a valid humanoid."); return; }

            var guard = Importer(Guard);
            guard.animationType = ModelImporterAnimationType.Human;
            guard.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
            guard.sourceAvatar = avatar;
            guard.importAnimation = true;
            var clips = guard.defaultClipAnimations;
            foreach (var c in clips)
            {
                c.name = "Garde";
                c.loopTime = true;
                c.lockRootRotation = c.lockRootHeightY = c.lockRootPositionXZ = true;
                c.keepOriginalOrientation = c.keepOriginalPositionY = c.keepOriginalPositionXZ = true;
            }
            guard.clipAnimations = clips;
            guard.SaveAndReimport();
            var clip = AssetDatabase.LoadAllAssetsAtPath(Guard).OfType<AnimationClip>().First(c => !c.name.StartsWith("__"));

            string controllerPath = Dir + "/HerosHomme.controller";
            AssetDatabase.DeleteAsset(controllerPath);
            var controller = AnimatorController.CreateAnimatorControllerAtPathWithClip(controllerPath, clip);

            string materialPath = Dir + "/HerosHomme.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("CanapRena/LookTest/B Toon"));
                AssetDatabase.CreateAsset(material, materialPath);
            }
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Albedo));
            material.SetColor("_BaseColor", new Color(1.3f, 1.3f, 1.3f)); // the albedo already holds painted shadows
            material.SetColor("_ShadowTint", new Color(0.74f, 0.72f, 0.92f)); // readable in the shade, from far
            material.SetFloat("_SideDarken", 0f);
            material.SetFloat("_RimStrength", 0.3f);
            material.SetColor("_RimColor", new Color32(0xFF, 0xC7, 0x7A, 0xFF));
            material.SetFloat("_SpecStrength", 0f);
            EditorUtility.SetDirty(material);

            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Model));
            go.name = "HerosHomme";
            var skin = go.GetComponentInChildren<SkinnedMeshRenderer>();
            skin.sharedMaterial = material;
            skin.quality = SkinQuality.Bone4;
            var animator = go.GetComponent<Animator>();
            animator.avatar = avatar;
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            Directory.CreateDirectory(PrefabDir);
            PrefabUtility.SaveAsPrefabAsset(go, PrefabDir + "/HerosHomme.prefab");
            Debug.Log($"[Hero] prefab saved: {skin.sharedMesh.triangles.Length / 3} triangles, {skin.sharedMesh.vertexCount} vertices, {skin.bones.Length} bones, bounds {skin.bounds.size}, guard {clip.length:0.00} s, human {clip.isHumanMotion}");
            animator.Rebind();
            animator.Update(0.01f);
            foreach (var n in new[] { "HerosHomme", "Hips", "Head", "Foot.L", "Hand.R", "Weapon.R" })
            {
                var b = go.GetComponentsInChildren<Transform>().FirstOrDefault(x => x.name == n);
                if (b != null) Debug.Log($"[Hero] guard, {n}: {b.position:0.000}, scale {b.lossyScale:0.00}");
            }
            Object.DestroyImmediate(go);
            AssetDatabase.SaveAssets();
        }

        static ModelImporter Importer(string path)
        {
            var m = (ModelImporter)AssetImporter.GetAtPath(path);
            m.materialImportMode = ModelImporterMaterialImportMode.None;
            m.importBlendShapes = false;
            m.importCameras = m.importLights = false;
            m.meshCompression = ModelImporterMeshCompression.Off;
            m.importTangents = ModelImporterTangents.None;
            m.maxBonesPerVertex = 4;
            return m;
        }

        static HumanDescription TPose(GameObject source)
        {
            var go = Object.Instantiate(source);
            go.name = source.name;
            var all = go.GetComponentsInChildren<Transform>().ToDictionary(t => t.name);
            foreach (var (s, x) in new[] { (".L", -1f), (".R", 1f) }) // the model looks along +Z: its left is -X
            {
                var chain = new[] { "UpperArm", "LowerArm", "Hand", "Fingers1", "Fingers2" };
                for (int i = 0; i < chain.Length - 1; i++) Aim(all[chain[i] + s], all[chain[i + 1] + s], new Vector3(x, 0f, 0f));
                Aim(all["UpperLeg" + s], all["LowerLeg" + s], Vector3.down);
                Aim(all["LowerLeg" + s], all["Foot" + s], Vector3.down);
            }
            var human = new List<HumanBone>();
            void Map(string h, string b) => human.Add(new HumanBone { humanName = h, boneName = b, limit = new HumanLimit { useDefaultValues = true } });
            foreach (var (h, b) in Bones) Map(h, b);
            foreach (var (h, b) in SideBones)
            {
                Map("Left" + h, b + ".L");
                Map("Right" + h, b + ".R");
            }
            var skeleton = go.GetComponentsInChildren<Transform>().Select(t => new SkeletonBone { name = t.name, position = t.localPosition, rotation = t.localRotation, scale = t.localScale }).ToArray();
            Object.DestroyImmediate(go);
            return new HumanDescription
            {
                human = human.ToArray(), skeleton = skeleton, upperArmTwist = 0.5f, lowerArmTwist = 0.5f, upperLegTwist = 0.5f, lowerLegTwist = 0.5f,
                armStretch = 0.05f, legStretch = 0.05f, feetSpacing = 0f, hasTranslationDoF = false,
            };
        }

        static void Aim(Transform bone, Transform child, Vector3 direction)
            => bone.rotation = Quaternion.FromToRotation(child.position - bone.position, direction) * bone.rotation;
    }
}
