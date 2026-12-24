using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using CanapRena.MapArt;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace CanapRena.EditorTools
{
    /// <summary>
    /// Menu CanapRena/Build hero character: imports heros-homme.fbx as a Humanoid (the model is bound in an A pose, the avatar is
    /// described in a T pose), makes its toon material, its animator (one guard and one run per weapon: "heros-homme-garde-lance.fbx"; the common
    /// ones when a file is missing), the prefab Resources/HerosHomme used by PlayerLook and Resources/HerosHommeClips read by HeroMotion.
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
            var clips = new List<AnimationClip> { guard, run, strike, dash, spell, fall, death };
            AnimationClip Extra(string file, string name, bool loop, AnimationClip instead) // a clip that may not exist yet
            {
                if (!File.Exists($"{Dir}/heros-homme-{file}.fbx")) return instead;
                var clip = Clip(file, name, loop, avatar);
                clips.Add(clip);
                return clip;
            }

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
            AnimatorState State(int layer, string name, Motion motion) { var state = controller.layers[layer].stateMachine.AddState(name); state.motion = motion; return state; }
            State(6, "MortAvant", Extra("mort-avant", "MortAvant", false, death));
            State(7, "SortSol", Extra("sort-sol", "SortSol", false, spell));
            var stances = new Dictionary<string, AnimationClip>();
            foreach (var weapon in HeroStance.Models)
            {
                string file = HeroStance.FileOf(weapon);
                stances[HeroStance.GuardOf(weapon)] = Extra("garde-" + file, HeroStance.GuardOf(weapon), true, guard);
                stances[HeroStance.RunOf(weapon)] = Extra("course-" + file, HeroStance.RunOf(weapon), true, run);
                State(0, HeroStance.GuardOf(weapon), stances[HeroStance.GuardOf(weapon)]);
                State(1, HeroStance.RunOf(weapon), stances[HeroStance.RunOf(weapon)]);
            }
            foreach (var s in new[] { ("parade", "Parade"), ("contre", "Contre"), ("paree", "Paree"), ("victoire", "Victoire") })
            {
                var clip = Extra(s.Item1, s.Item2, false, null);
                if (clip != null) { State(2, s.Item2, clip); State(3, s.Item2, clip); }
            }
            // the reactions have no layer: HeroPose adds them to the pose
            var reactions = new HashSet<string> { "Sort", "SortSol" };
            foreach (var s in new[] { "avant", "droite", "arriere", "gauche" }.SelectMany(d => new[] { ("touche-" + d, "Touche" + Capital(d)), ("touche-lourd-" + d, "ToucheLourd" + Capital(d)) }))
                if (Extra(s.Item1, s.Item2, false, null) != null) reactions.Add(s.Item2);

            // the gestures of the weapons (gestes.py): more states on the two layers of the strike
            var gestures = new[] { "Lance", "Lourde", "Arc", "Arbalete", "Recharge", "Disque", "Rattrape", "Dague", "Dague-ouvre", "Dague-a", "Dague-b", "Dague-c", "Dague-d", "Dague-ouvre-fin", "Dague-fin-a", "Dague-fin-b", "Dague-c-fin", "Dague-d-fin", "Frappe-b", "Frappe-c", "Frappe-fin", "Frappe-b-fin", "Frappe-c-fin" }.Select(n => Clip(n.ToLowerInvariant(), n, false, avatar)).ToArray();
            foreach (var layer in controller.layers)
                if (layer.name.StartsWith("Frappe"))
                    foreach (var gesture in gestures) layer.stateMachine.AddState(gesture.name).motion = gesture;
            clips.AddRange(gestures);
            Debug.Log("[Hero] own stances: " + string.Join(", ", stances.Where(p => p.Value.name == p.Key).Select(p => p.Key)));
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
            Read(clips, stances, reactions);
            AssetDatabase.SaveAssets();
        }

        static string Capital(string s) => char.ToUpperInvariant(s[0]) + s.Substring(1);

        // ---- what HeroMotion needs to know of the clips (HeroClips) ----

        /// <summary>Which weapon is in the hand during a gesture held with both hands.</summary>
        static readonly Dictionary<string, string> Weapons = new Dictionary<string, string>
        {
            { "Lance", WeaponModels.Spear }, { "Lourde", WeaponModels.Heavy }, { "Arc", WeaponModels.Bow }, { "Arbalete", WeaponModels.Crossbow }, { "Recharge", WeaponModels.Crossbow },
        };

        static void Read(List<AnimationClip> clips, Dictionary<string, AnimationClip> stances, HashSet<string> reactions)
        {
            string path = PrefabDir + "/" + HeroClips.ResourceName + ".asset";
            var asset = AssetDatabase.LoadAssetAtPath<HeroClips>(path);
            if (asset == null) AssetDatabase.CreateAsset(asset = ScriptableObject.CreateInstance<HeroClips>(), path);
            var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/HerosHomme.prefab"));
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var tracks = new List<HeroClips.Track>();
            var log = new System.Text.StringBuilder();
            foreach (var clip in clips.Where(c => c.name != "Garde" && c.name != "Course" && !HeroStance.Models.Any(m => c.name == HeroStance.GuardOf(m) || c.name == HeroStance.RunOf(m))))
                tracks.Add(Track(go, clip, clip.name, Weapons.TryGetValue(clip.name, out var w) ? w : null, reactions.Contains(clip.name), log));
            foreach (var s in stances)
                tracks.Add(Track(go, s.Value, s.Key, HeroStance.Models.First(m => s.Key == HeroStance.GuardOf(m) || s.Key == HeroStance.RunOf(m)), false, log));
            Object.DestroyImmediate(go);
            asset.tracks = tracks.ToArray();
            EditorUtility.SetDirty(asset);
            Debug.Log("[Hero] left hand on the weapon (share of the clip, farthest cm while held):" + log);
        }

        /// <summary>Plays a clip on the hero, 30 images per second (60 for the short ones), and writes down what several clips share at run time.</summary>
        static HeroClips.Track Track(GameObject go, AnimationClip clip, string name, string weapon, bool reaction, System.Text.StringBuilder log)
        {
            var bones = go.GetComponentsInChildren<Transform>().ToLookup(t => t.name);
            Transform hips = bones["Hips"].First(), left = bones["Hand.L"].First(), fist = bones[HeroBody.WeaponBone].First();
            var upper = HeroClips.Upper.Select(n => bones[n].First()).ToArray();
            int count = Mathf.Max(2, Mathf.CeilToInt(clip.length * (clip.length <= 1f ? 60f : 30f)) + 1);
            var track = new HeroClips.Track { name = name, length = clip.length, hips = new Quaternion[count], hipsAt = new Vector3[count] };
            bool both = weapon != null && HeroStance.BothHands(weapon);
            Vector3[] steel = null;
            if (both)
            {
                track.handAt = new Vector3[count]; track.handTurn = new Quaternion[count]; track.grip = new float[count];
                var model = Resources.Load<GameObject>(weapon);
                var root = model.transform.worldToLocalMatrix;
                steel = model.GetComponentsInChildren<MeshFilter>(true).Where(f => !f.name.EndsWith(WeaponModels.OutlineSuffix)).SelectMany(f => Dense(f, root * f.transform.localToWorldMatrix)).ToArray();
            }
            if (reaction) track.turns = new Quaternion[count * upper.Length];
            var first = new Quaternion[upper.Length];
            var away = new float[count];
            var graph = PlayableGraph.Create("Read");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var playable = AnimationClipPlayable.Create(graph, clip);
            playable.SetApplyFootIK(false);
            AnimationPlayableOutput.Create(graph, "Read", go.GetComponent<Animator>()).SetSourcePlayable(playable);
            for (int i = 0; i < count; i++)
            {
                playable.SetTime(Mathf.Min(clip.length * i / (count - 1), clip.length * 0.9999f));
                graph.Evaluate(0f);
                track.hips[i] = hips.rotation;
                track.hipsAt[i] = hips.position;
                if (both)
                {
                    // the frame of the weapon as it is shown: moved and turned from the bone by HeroWeapon
                    var turn = fist.rotation * HeroWeapon.HeldTurn(weapon);
                    var origin = fist.position + fist.rotation * HeroWeapon.HeldAt(weapon);
                    track.handAt[i] = Quaternion.Inverse(turn) * (left.position - origin);
                    track.handTurn[i] = Quaternion.Inverse(turn) * left.rotation;
                    var palm = Quaternion.Inverse(turn) * (left.TransformPoint(HeroWeapon.LeftGrip) - origin);
                    away[i] = steel.Min(v => (v - palm).magnitude);
                    track.grip[i] = 1f - Mathf.SmoothStep(0f, 1f, (away[i] - 0.055f) / 0.045f);
                }
                if (reaction)
                    for (int b = 0; b < upper.Length; b++)
                    {
                        if (i == 0) first[b] = upper[b].localRotation;
                        track.turns[i * upper.Length + b] = upper[b].localRotation * Quaternion.Inverse(first[b]);
                    }
            }
            graph.Destroy();
            if (both) log.Append($" {name} {track.grip.Average() * 100f:0}% {(track.grip.Any(g => g > 0.5f) ? away.Where((_, i) => track.grip[i] > 0.5f).Max() * 100f : 0f):0.0}/{away.Min() * 100f:0.0};");
            return track;
        }

        /// <summary>The corners and the middles of the edges: the long triangles of a shaft have few corners.</summary>
        static IEnumerable<Vector3> Dense(MeshFilter filter, Matrix4x4 to)
        {
            var v = filter.sharedMesh.vertices;
            var t = filter.sharedMesh.triangles;
            for (int i = 0; i < t.Length; i += 3)
                for (int e = 0; e < 3; e++)
                {
                    Vector3 a = to.MultiplyPoint3x4(v[t[i + e]]), b = to.MultiplyPoint3x4(v[t[i + (e + 1) % 3]]);
                    int parts = Mathf.Clamp(Mathf.CeilToInt((b - a).magnitude / 0.03f), 1, 40);
                    for (int k = 0; k < parts; k++) yield return Vector3.Lerp(a, b, (float)k / parts);
                }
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
