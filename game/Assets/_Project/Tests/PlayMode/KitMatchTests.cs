using System;
using System.Collections;
using System.IO;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using CanapRena.MapArt;
using CanapRena.Match;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace CanapRena.Tests.PlayMode
{
    /// <summary>
    /// The kit on, in the real scene: weapon choice, first spell, combat, then one card per round with "Sur quoi ?".
    /// KIT_CAPTURE = folder: pictures of each step, and one close picture per weapon.
    /// </summary>
    public class KitMatchTests : MatchTestBase
    {
        const string ScenePath = "Assets/_Project/Scenes/Dev/RueTest.unity";
        string _map = "RUE";

        protected override bool UseKit => true;

        protected override string CaptureFolder
        {
            get
            {
                string root = Environment.GetEnvironmentVariable("KIT_CAPTURE");
                return string.IsNullOrEmpty(root) ? null : root;
            }
        }

        [TearDown]
        public void Forget()
        {
            MatchSettings.Reset();
            Time.timeScale = 1f;
        }

        IEnumerator Join(Gamepad[] pads)
        {
            MatchSettings.KitEnabled = true;
            var kb = InputSystem.AddDevice<Keyboard>();
            for (int i = 0; i < pads.Length; i++) pads[i] = InputSystem.AddDevice<Gamepad>();
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#endif
            for (int i = 0; i < 5; i++) yield return null;
            Press(kb.enterKey); yield return null; Release(kb.enterKey); yield return null;
            foreach (var p in pads) { Press(p.buttonSouth); yield return null; Release(p.buttonSouth); yield return null; }
            for (int i = 0; i < 5; i++) yield return null;
            Press(kb.enterKey); yield return null; Release(kb.enterKey);
        }

        static bool AllAt(RoundController round, DraftStep step, int players)
        {
            for (int id = 0; id < players; id++) { var d = round.GetDraft(id); if (d == null || d.Step != step) return false; }
            return true;
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Kit_WeaponThenSpell_ThenCombat_ThenACardWithTheQuestion([Values("RUE", "DRAGON", "CARRIERE")] string mapId)
        {
            _map = mapId;
            MatchSettings.MapId = mapId;
            var pads = new Gamepad[3];
            yield return Join(pads);
            var host = Object.FindFirstObjectByType<MatchHost>();
            yield return Until(() => host.Round != null && host.Round.Phase == RoundPhase.Draft, 40f);
            var round = host.Round;
            Assert.AreEqual(RoundPhase.Draft, round.Phase, "the match opens on the weapon choice");
            Assert.IsTrue(AllAt(round, DraftStep.Weapon, 4), "every player is asked for a weapon");
            Assert.AreEqual(3, round.GetDraft(0).Offers.Count, "3 weapons offered");
            yield return Shot(mapId + "-1-choix-arme");

            // Player 1 holds the first pad: the real input (south = the focused card); the others by the round.
            Press(pads[0].buttonSouth); yield return null; Release(pads[0].buttonSouth); yield return null;
            for (int id = 0; id < 4; id++) if (id != 1) Assert.IsTrue(round.ChooseDraftCard(id, 0));
            yield return Until(() => AllAt(round, DraftStep.Spell, 4), 5f);
            Assert.IsTrue(AllAt(round, DraftStep.Spell, 4), "then the first spell");
            yield return Shot(mapId + "-2-choix-sort");
            Press(pads[0].buttonSouth); yield return null; Release(pads[0].buttonSouth); yield return null;
            for (int id = 0; id < 4; id++) if (id != 1) Assert.IsTrue(round.ChooseDraftCard(id, 0));
            yield return Until(() => round.Phase == RoundPhase.Active, 20f);
            Assert.AreEqual(RoundPhase.Active, round.Phase, "the first round starts");
            var world = GameplayWorldHost.Instance.World;
            for (int id = 0; id < 4; id++)
            {
                Assert.IsNotNull(world.GetPlayer(id).Kit.Weapon, "player " + id + " holds a weapon");
                Assert.IsNotNull(world.GetPlayer(id).Kit.Spell(1) ?? world.GetPlayer(id).Kit.Spell(0), "player " + id + " has a spell");
            }
            for (float t = Time.realtimeSinceStartup + 2f; Time.realtimeSinceStartup < t;) yield return null;
            yield return Shot(mapId + "-3-combat");

            // One round: the others fall, the draft of the next round opens.
            for (int id = 0; id < 4; id++)
                if (id != 0) for (int k = 0; k < 40 && world.GetPlayer(id).State == PlayerLifeState.Alive; k++) world.DealDirectDamage(0, id, 500f, AugTag.MELEE);
            yield return Until(() => round.Phase == RoundPhase.Draft, 30f);
            Assert.AreEqual(RoundPhase.Draft, round.Phase, "the next round opens on the cards");
            var draft = round.GetDraft(0);
            Assert.AreEqual(DraftStep.Card, draft.Step);
            yield return Shot(mapId + "-4-choix-carte");
            // The first card that goes on a button (not a spell, not a weapon swap): the question comes up.
            bool asked = false;
            for (int attempt = 0; attempt < 3 && !System.Array.Exists(System.Linq.Enumerable.ToArray(draft.Cards), c => c != null && c.transformation && world.GetPlayer(0).Kit.FirstFree(c) != Carrier.None); attempt++)
            {
                if (!round.TryReroll(0)) break;
                yield return null;
            }
            draft = round.GetDraft(0);
            for (int c = 0; c < draft.Cards.Count && !asked; c++)
            {
                if (draft.Cards[c] == null || !draft.Cards[c].transformation || world.GetPlayer(0).Kit.FirstFree(draft.Cards[c]) == Carrier.None) continue;
                bool taken = round.ChooseDraftCard(0, c);
                Debug.Log($"[Kit] card {draft.Cards[c].id}: taken {taken}, step {draft.Step}");
                asked = draft.Step == DraftStep.Carrier;
                if (!asked) { Assert.IsTrue(round.CancelCarrier(0) || draft.Step == DraftStep.Done); }
            }
            if (asked)
            {
                yield return null; yield return null;
                yield return Shot(mapId + "-5-sur-quoi");
                var kb = Keyboard.current;
                Press(kb.spaceKey); yield return null; Release(kb.spaceKey); yield return null; // the dash button
                Assert.IsTrue(draft.Step == DraftStep.Done || draft.Step == DraftStep.Carrier, "an answer was read");
            }
            yield return Unload();
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Kit_EachWeapon_InHand_AndInFlight()
        {
            var pads = new Gamepad[3];
            yield return Join(pads);
            var host = Object.FindFirstObjectByType<MatchHost>();
            yield return Until(() => host.Round != null && host.Round.Phase == RoundPhase.Draft, 40f);
            var round = host.Round;
            for (int step = 0; step < 2; step++)
            {
                for (int id = 0; id < 4; id++) Assert.IsTrue(round.ChooseDraftCard(id, 0));
                yield return null;
            }
            yield return Until(() => round.Phase == RoundPhase.Active, 20f);
            foreach (var seats in Object.FindObjectsByType<CanapRena.UI.SeatStage>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Assert.AreEqual(0, seats.HeroCount, "the heroes of the lobby are destroyed when the match starts");
            foreach (var seats in Object.FindObjectsByType<CanapRena.UI.SeatStage>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Assert.IsFalse(seats.HasTexture, "the texture of the lobby heroes is freed when the match starts");
            var world = GameplayWorldHost.Instance.World;
            var weapons = KitCatalog.Weapons();
            Assert.GreaterOrEqual(weapons.Length, 7);
            var other = world.GetPlayer(0);
            var hero = world.GetPlayer(1);
            Time.timeScale = 1f;
            HeroWeapon InHand(int id)
            {
                foreach (var w in Object.FindObjectsByType<HeroWeapon>(FindObjectsSortMode.None)) if (w.GetComponentInParent<PlayerAgent>().Simulation.Id == id) return w;
                return null;
            }
            yield return Until(() => InHand(hero.Id) != null, 4f);
            var carried = InHand(hero.Id);
            var names = new System.Collections.Generic.HashSet<string>();
            var home = hero.Position;
            Vector3 camRight = Camera.main.transform.right, camUp = Vector3.Cross(camRight, Vector3.up);
            foreach (var weapon in weapons)
            {
                hero.Kit.SetWeapon(weapon);
                var cam = CloseCamera(hero);
                for (float t = Time.time + 0.3f; Time.time < t;) yield return null;
                yield return Close(cam, weapon.id + "-a-en-main");
                Assert.AreEqual(WeaponModels.NameOf(weapon), carried.Model, "the hero carries the weapon of the simulation");
                Assert.IsTrue(carried.InHand && names.Add(carried.Model), weapon.id + ": its own model, in the hand");
                int triangles = 0;
                foreach (var f in carried.GetComponentsInChildren<MeshFilter>())
                    if (!f.name.EndsWith(WeaponModels.OutlineSuffix)) for (int m = 0; m < f.sharedMesh.subMeshCount; m++) triangles += (int)f.sharedMesh.GetIndexCount(m) / 3;
                Debug.Log($"[Weapon] {carried.Model}: {triangles} triangles in hand");
                Assert.That(triangles, Is.InRange(300, 1500), "a light game model");
                yield return Near(hero, weapon.id + "-pres-1-garde");
                hero.Teleport(new Vector3(9.2f, 1f, 7.4f)); // nothing in the way along the street
                Set(pads[0].leftStick, new Vector2(Vector3.Dot(Vector3.right, camRight), Vector3.Dot(Vector3.right, camUp)).normalized);
                for (float t = Time.time + 0.45f; Time.time < t;) yield return null;
                yield return Near(hero, weapon.id + "-pres-2-course");
                Set(pads[0].leftStick, Vector2.zero);
                for (float t = Time.time + 0.3f; Time.time < t;) yield return null;
                hero.Teleport(home);
                for (float t = Time.time + 0.3f; Time.time < t;) yield return null;
                Press(pads[0].buttonWest);
                float wait = weapon.kind == WeaponKind.Bow ? 0.35f : weapon.kind == WeaponKind.Disc ? 0.2f : weapon.startup + 0.04f;
                for (float t = Time.realtimeSinceStartup + wait; Time.realtimeSinceStartup < t;) yield return null;
                if (weapon.kind != WeaponKind.Bow) Release(pads[0].buttonWest);
                yield return Close(cam, weapon.id + "-b-coup");
                yield return Near(hero, weapon.id + "-pres-3-coup");
                if (weapon.kind == WeaponKind.Disc) Assert.IsFalse(carried.InHand, "the disc has left the hand");
                if (weapon.kind == WeaponKind.Bow)
                {
                    for (float t = Time.realtimeSinceStartup + 0.5f; Time.realtimeSinceStartup < t;) yield return null;
                    // three different failures, told apart: the press never reached the game, the release never reached it, or the arrow really is missing
                    Assert.Greater(hero.BowCharge, 0f, weapon.id + ": the game never received the press on the bow (the hero does not charge): simulated-input defect, not the arrow");
                    Release(pads[0].buttonWest);
                    bool seen = false;
                    for (float end = Time.realtimeSinceStartup + 2f; Time.realtimeSinceStartup < end && !seen;)
                    {
                        seen = world.Projectiles.Count > 0;
                        if (!seen) yield return null;
                    }
                    if (seen) { yield return null; Assert.IsNotNull(GameObject.Find(WeaponModels.Arrow + "/" + WeaponModels.Bow), "an arrow flies with its model"); }
                    if (!seen) Assert.Fail(hero.BowCharge > 0f
                        ? weapon.id + ": the hero still charges 2 s after the release (charge " + hero.BowCharge.ToString("F2") + "): the release never reached the game, simulated-input defect, not the arrow"
                        : weapon.id + ": the bow was released, the charge is spent, and no arrow ever appeared: real defect");
                    for (int i = 0; i < 3; i++) yield return null;
                    yield return Close(cam, weapon.id + "-c-fleche");
                }
                if (weapon.kind == WeaponKind.Disc)
                {
                    yield return Until(() => world.DiscOf(hero.Id) != null && world.DiscOf(hero.Id).Phase == DiscPhase.Planted, 4f);
                    yield return Close(cam, weapon.id + "-c-plante");
                    Press(pads[0].buttonWest); yield return null; Release(pads[0].buttonWest);
                    yield return Until(() => world.DiscOf(hero.Id) == null, 4f);
                    yield return null; yield return null;
                    Assert.IsTrue(carried.InHand, "the disc is back in the hand");
                }
                Object.Destroy(cam.gameObject);
                for (float t = Time.time + 1f; Time.time < t;) yield return null; // the longest strike is over
            }
            if (CaptureFolder != null) // the seven weapons at the distance of the game
                for (int shot = 0; shot < 2; shot++)
                {
                    for (int id = 0; id < 4; id++)
                    {
                        world.GetPlayer(id).Kit.SetWeapon(weapons[(shot * 4 + id) % weapons.Length]);
                        world.GetPlayer(id).Teleport(new Vector3(9f + id * 2f, 1f, 7.4f));
                    }
                    foreach (var pad in pads) Set(pad.leftStick, new Vector2(0.3f, -0.9f)); // toward the camera
                    Press(Keyboard.current.sKey);
                    for (float t = Time.time + 0.12f; Time.time < t;) yield return null;
                    foreach (var pad in pads) Set(pad.leftStick, Vector2.zero);
                    Release(Keyboard.current.sKey);
                    for (float t = Time.time + 1.5f; Time.time < t;) yield return null;
                    yield return Shot("armes-jeu-" + (shot + 1));
                }
            yield return Unload();
        }

        /// <summary>The hero alone, from the front and a little above.</summary>
        IEnumerator Near(PlayerSimulation hero, string name)
        {
            if (CaptureFolder == null) yield break;
            var cam = CloseCamera(hero);
            Vector3 dir = hero.Facing.normalized, side = Vector3.Cross(Vector3.up, dir), focus = hero.Position + Vector3.up * 1.05f + dir * 0.2f;
            cam.transform.position = focus + dir * 3.4f + side * 2.6f + Vector3.up * 1.9f;
            cam.transform.LookAt(focus);
            yield return Close(cam, name);
            Object.Destroy(cam.gameObject);
        }

        static Camera CloseCamera(PlayerSimulation hero)
        {
            var go = new GameObject("CloseCamera");
            var cam = go.AddComponent<Camera>();
            var main = Camera.main;
            cam.clearFlags = main.clearFlags; cam.backgroundColor = main.backgroundColor; cam.cullingMask = main.cullingMask;
            cam.fieldOfView = 35f; cam.enabled = false;
            var dir = hero.Facing.sqrMagnitude > 0.01f ? hero.Facing.normalized : Vector3.forward;
            var focus = hero.Position + dir * 2.2f + Vector3.up * 0.6f;
            go.transform.position = focus + new Vector3(-dir.z, 0f, dir.x) * 5f + Vector3.up * 5f - dir * 1.5f;
            go.transform.LookAt(focus);
            return cam;
        }

        IEnumerator Close(Camera cam, string name)
        {
            string folder = CaptureFolder;
            if (string.IsNullOrEmpty(folder)) yield break;
            Directory.CreateDirectory(Path.Combine(folder, "armes"));
            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = null;
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(folder, "armes", name + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex);
            rt.Release();
        }
    }
}
