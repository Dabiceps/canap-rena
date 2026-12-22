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
        const string Model = Dir + "/heros-homme.fbx", Albedo = Dir + "/heros-homme-couleur.png";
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
            tex.maxTextureSize = 2048; // one texture for the four players, and the lobby shows the face up close
            tex.sRGBTexture = true;
            tex.mipmapEnabled = true;
            tex.alphaSource = TextureImporterAlphaSource.FromInput; // mask of the player colour: 1 cloth, 0.5 trims, 0 the rest
            tex.alphaIsTransparency = false;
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

            var guard = Clip("garde", "Garde", true, avatar);
            var run = Clip("course", "Course", true, avatar);
            var strike = Clip("frappe", "Frappe", false, avatar);
            var dash = Clip("dash", "Dash", false, avatar);
            var spell = Clip("sort", "Sort", false, avatar);
            var fall = Clip("chute", "Chute", false, avatar);
            var death = Clip("mort", "Mort", false, avatar);

            string controllerPath = Dir + "/HerosHomme.controller";
            AssetDatabase.DeleteAsset(controllerPath);
            string maskPath = Dir + "/HautDuCorps.mask";
            AssetDatabase.DeleteAsset(maskPath);
            var mask = new AvatarMask();
            foreach (var part in new[] { AvatarMaskBodyPart.Root, AvatarMaskBodyPart.LeftLeg, AvatarMaskBodyPart.RightLeg, AvatarMaskBodyPart.LeftFootIK, AvatarMaskBodyPart.RightFootIK, AvatarMaskBodyPart.LeftHandIK, AvatarMaskBodyPart.RightHandIK })
                mask.SetHumanoidBodyPartActive(part, false);
            AssetDatabase.CreateAsset(mask, maskPath);
            // the spell: the free hand only, so it plays over the run and over a strike
            string handPath = Dir + "/MainLibre.mask";
            AssetDatabase.DeleteAsset(handPath);
            var hand = new AvatarMask();
            for (var part = AvatarMaskBodyPart.Root; part < AvatarMaskBodyPart.LastBodyPart; part++)
                hand.SetHumanoidBodyPartActive(part, part == AvatarMaskBodyPart.LeftArm || part == AvatarMaskBodyPart.LeftFingers);
            AssetDatabase.CreateAsset(hand, handPath);
            // the weights and the times of the layers are driven by HeroMotion
            var controller = AnimatorController.CreateAnimatorControllerAtPathWithClip(controllerPath, guard);
            AddLayer(controller, "Course", run, null);
            AddLayer(controller, "Frappe", strike, null);
            AddLayer(controller, "FrappeHaut", strike, mask);
            AddLayer(controller, "Dash", dash, null);
            AddLayer(controller, "Chute", fall, null);
            AddLayer(controller, "Mort", death, null);
            AddLayer(controller, "Sort", spell, hand);

            // the gestures of the weapons (gestes.py): more states on the two layers of the strike
            var gestures = new[] { "Lance", "Lourde", "Arc", "Arbalete", "Recharge", "Disque", "Rattrape", "Dague" }.Select(n => Clip(n.ToLowerInvariant(), n, false, avatar)).ToArray();
            foreach (var layer in controller.layers)
                if (layer.name.StartsWith("Frappe"))
                    foreach (var gesture in gestures) layer.stateMachine.AddState(gesture.name).motion = gesture;
            Debug.Log("[Hero] gestures " + string.Join(", ", gestures.Select(g => $"{g.name} {g.length:0.000} s human {g.isHumanMotion}")));

            string materialPath = Dir + "/HerosHomme.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("CanapRena/LookTest/B Toon"));
                AssetDatabase.CreateAsset(material, materialPath);
            }
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Albedo));
            material.SetColor("_BaseColor", Color.white);
            material.SetColor("_ShadowTint", new Color(0.70f, 0.66f, 0.88f)); // readable in the shade, from far
            material.SetFloat("_SideDarken", 0f);
            material.SetFloat("_RimStrength", 0f);
            material.SetColor("_RimColor", new Color32(0xFF, 0xC7, 0x7A, 0xFF));
            material.SetFloat("_SpecStrength", 0f);
            EditorUtility.SetDirty(material);

            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Model));
            go.name = "HerosHomme";
            var skin = go.GetComponentInChildren<SkinnedMeshRenderer>();
            if (skin.sharedMesh.subMeshCount != 2) Debug.LogError("[Hero] two sub meshes expected: the face, then the rest.");
            skin.sharedMaterials = new[] { material, material };
            skin.quality = SkinQuality.Bone4;
            var animator = go.GetComponent<Animator>();
            animator.avatar = avatar;
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            Directory.CreateDirectory(PrefabDir);
            PrefabUtility.SaveAsPrefabAsset(go, PrefabDir + "/HerosHomme.prefab");
            Debug.Log($"[Hero] prefab saved: {skin.sharedMesh.triangles.Length / 3} triangles, {skin.sharedMesh.vertexCount} vertices, {skin.bones.Length} bones, bounds {skin.bounds.size}, guard {guard.length:0.000} s, run {run.length:0.000} s, strike {strike.length:0.000} s, dash {dash.length:0.000} s, spell {spell.length:0.000} s, fall {fall.length:0.000} s, death {death.length:0.000} s, human {new[] { guard, run, strike, dash, spell, fall, death }.All(c => c.isHumanMotion)}");
            Object.DestroyImmediate(go);
            AssetDatabase.SaveAssets();
        }

        static void AddLayer(AnimatorController controller, string name, AnimationClip clip, AvatarMask mask)
        {
            controller.AddLayer(name);
            var layers = controller.layers;
            var layer = layers[layers.Length - 1];
            layer.defaultWeight = 0f;
            layer.avatarMask = mask;
            var state = layer.stateMachine.AddState(clip.name);
            state.motion = clip;
            layer.stateMachine.defaultState = state;
            controller.layers = layers;
        }

        /// <summary>One clip on the avatar of the model. In place: the whole movement stays in the pose.</summary>
        static AnimationClip Clip(string file, string name, bool loop, Avatar avatar)
        {
            string path = $"{Dir}/heros-homme-{file}.fbx";
            var importer = Importer(path);
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
            importer.sourceAvatar = avatar;
            importer.importAnimation = true;
            importer.animationCompression = ModelImporterAnimationCompression.Off; // short clips: the planted foot matters more than the size
            var clips = importer.defaultClipAnimations;
            foreach (var c in clips)
            {
                c.name = name;
                c.loopTime = loop;
                c.lockRootRotation = c.lockRootHeightY = c.lockRootPositionXZ = true;
                c.keepOriginalOrientation = c.keepOriginalPositionY = c.keepOriginalPositionXZ = true;
            }
            importer.clipAnimations = clips;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c => !c.name.StartsWith("__"));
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
