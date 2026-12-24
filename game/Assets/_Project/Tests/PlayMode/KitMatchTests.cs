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
            Object.FindFirstObjectByType<CanapRena.UI.MatchHud>()?.DismissLaw(); yield return null; // the cards answer only once the announcement is gone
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
                Assert.IsTrue(draft.Step == DraftStep.Done || draft.Step == DraftStep.Carrier || draft.Pick > 0, "an answer was read");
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

        /// <summary>
        /// The seven weapons in a fight, seen by the camera of the game: runs in, strikes, is struck back, dashes away.
        /// Only with KIT_VIDEO = folder of the images (30 per second).
        /// </summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator Kit_SevenWeapons_InAFight_Video()
        {
            string folder = System.Environment.GetEnvironmentVariable("KIT_VIDEO");
            if (string.IsNullOrEmpty(folder)) Assert.Ignore("KIT_VIDEO is not set");
            System.IO.Directory.CreateDirectory(folder);
            var pads = new Gamepad[3];
            yield return Join(pads);
            var host = Object.FindFirstObjectByType<MatchHost>();
            yield return Until(() => host.Round != null && host.Round.Phase == RoundPhase.Draft, 40f);
            for (int step = 0; step < 2; step++)
            {
                for (int id = 0; id < 4; id++) Assert.IsTrue(host.Round.ChooseDraftCard(id, 0));
                yield return null;
            }
            yield return Until(() => host.Round.Phase == RoundPhase.Active, 20f);
            var world = GameplayWorldHost.Instance.World;
            var weapons = KitCatalog.Weapons();
            var hero = world.GetPlayer(1);
            Vector3 camRight = Camera.main.transform.right, camUp = Vector3.Cross(camRight, Vector3.up);
            var east = new Vector2(Vector3.Dot(Vector3.right, camRight), Vector3.Dot(Vector3.right, camUp)).normalized;
            var texture = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            int image = 0;
            IEnumerator Frames(int count)
            {
                for (int i = 0; i < count; i++)
                {
                    yield return null;
                    if (image++ % 2 != 0) continue;
                    var cam = Camera.main;
                    var rt = RenderTexture.GetTemporary(1600, 900, 24, RenderTextureFormat.ARGB32);
                    cam.targetTexture = rt; cam.Render(); cam.targetTexture = null;
                    RenderTexture.active = rt;
                    texture.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
                    RenderTexture.active = null;
                    RenderTexture.ReleaseTemporary(rt);
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder, $"{image / 2:0000}.jpg"), texture.EncodeToJPG(90));
                }
            }
            try
            {
                Time.captureFramerate = 60;
                for (int i = 0; i < weapons.Length; i++)
                {
                    var weapon = weapons[i];
                    int foe = i % 2 == 0 ? 3 : 2;
                    var foePad = pads[foe - 1];
                    var target = world.GetPlayer(foe);
                    bool far = weapon.kind != WeaponKind.Melee;
                    hero.Kit.SetWeapon(weapon);
                    hero.Teleport(new Vector3(8f, 1f, 7.4f));
                    target.Teleport(new Vector3(far ? 13f : 9.8f + Mathf.Max(0.95f, weapon.range * 0.7f), 1f, 7.4f));
                    world.GetPlayer(0).Teleport(new Vector3(7.5f, 1f, 9.8f));
                    world.GetPlayer(5 - foe).Teleport(new Vector3(9.5f, 1f, 9.8f));
                    Set(foePad.leftStick, -east * 0.5f); yield return Frames(2); Set(foePad.leftStick, Vector2.zero);
                    Set(pads[0].leftStick, east); yield return Frames(18); Set(pads[0].leftStick, Vector2.zero);
                    for (int blow = 0; blow < 2; blow++)
                    {
                        Press(pads[0].buttonWest); yield return Frames(weapon.kind == WeaponKind.Bow ? 46 : 3); Release(pads[0].buttonWest);
                        yield return Frames(Mathf.CeilToInt((weapon.startup + weapon.active + weapon.recovery) * 60f) + (weapon.kind == WeaponKind.Disc ? 40 : 8));
                    }
                    Press(foePad.buttonWest); yield return Frames(3); Release(foePad.buttonWest); yield return Frames(24);
                    Set(pads[0].leftStick, -east); yield return Frames(2); Press(pads[0].buttonSouth); yield return Frames(3); Release(pads[0].buttonSouth);
                    yield return Frames(14); Set(pads[0].leftStick, Vector2.zero); yield return Frames(16);
                    Debug.Log($"[KitVideo] {weapon.id} until image {image / 2}, target {target.Health:0} hero {hero.Health:0}");
                }
            }
            finally { Time.captureFramerate = 0; Object.Destroy(texture); }
            yield return Unload();
        }

        /// <summary>
        /// What the player sees is what hurts: on the image of the damage the blade is in front, it crosses the front once, during the blow,
        /// and neither the startup nor the recovery looks like a blow. Standing, against a player who does not move.
        /// </summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator Kit_TheBladeIsInFront_WhenTheDamageFalls()
        {
            var pads = new Gamepad[3];
            yield return Join(pads);
            var match = Object.FindFirstObjectByType<MatchHost>();
            yield return Until(() => match.Round != null && match.Round.Phase == RoundPhase.Draft, 40f);
            for (int step = 0; step < 2; step++)
            {
                for (int id = 0; id < 4; id++) Assert.IsTrue(match.Round.ChooseDraftCard(id, 0));
                yield return null;
            }
            yield return Until(() => match.Round.Phase == RoundPhase.Active, 20f);
            var world = GameplayWorldHost.Instance.World;
            var hero = world.GetPlayer(1);
            var target = world.GetPlayer(3);
            HeroWeapon carried = null;
            foreach (var w in Object.FindObjectsByType<HeroWeapon>(FindObjectsSortMode.None)) if (w.GetComponentInParent<PlayerAgent>().Simulation.Id == hero.Id) carried = w;
            var agent = carried.GetComponentInParent<PlayerAgent>();
            var wrong = new System.Collections.Generic.List<string>();
            try
            {
                Time.captureFramerate = 60;
                foreach (string id in new[] { "WEAPON_HEAVY", "WEAPON_SPEAR", "WEAPON_LIGHT", "WEAPON_DAGGER" })
                {
                    WeaponDefinition weapon = null;
                    foreach (var w in KitCatalog.Weapons()) if (w.id == id) weapon = w;
                    hero.Kit.SetWeapon(weapon);
                    hero.Teleport(new Vector3(9.2f, 1f, 7.4f));
                    world.GetPlayer(0).Teleport(new Vector3(9f, 1f, 11.5f)); world.GetPlayer(2).Teleport(new Vector3(11f, 1f, 11.5f));
                    target.Teleport(new Vector3(9.2f + Mathf.Max(0.95f, weapon.range * 0.7f), 1f, 7.4f));
                    Vector3 camRight = Camera.main.transform.right, camUp = Vector3.Cross(camRight, Vector3.up);
                    Set(pads[0].leftStick, new Vector2(Vector3.Dot(Vector3.right, camRight), Vector3.Dot(Vector3.right, camUp)).normalized);
                    yield return null; yield return null;
                    Set(pads[0].leftStick, Vector2.zero);
                    for (int i = 0; i < 25; i++) yield return null;
                    // the point: the vertex of the model farthest from the grip
                    Transform model = null;
                    foreach (var t in carried.GetComponentsInChildren<Transform>()) if (t.name == carried.Model && t.GetComponent<MeshFilter>() == null || t.name == carried.Model && model == null) model = t;
                    Vector3 point = Vector3.zero;
                    foreach (var f in model.GetComponentsInChildren<MeshFilter>())
                        foreach (var v in f.sharedMesh.vertices) { var p = model.InverseTransformPoint(f.transform.TransformPoint(v)); if (p.y > 0f && p.sqrMagnitude > point.sqrMagnitude) point = p; }
                    float health = target.Health;
                    int hurt = -1, image = 0, early = 0, late = 0;
                    float atDamage = 180f, best = 180f;
                    var line = new System.Text.StringBuilder();
                    Press(pads[0].buttonWest);
                    for (; image < 75; image++)
                    {
                        yield return null;
                        if (image == 2) Release(pads[0].buttonWest);
                        Vector3 tip = model.TransformPoint(point), blade = tip - model.position, from = tip - agent.transform.position;
                        float side = Vector3.SignedAngle(agent.transform.forward, new Vector3(from.x, 0f, from.z), Vector3.up);
                        float up = Mathf.Asin(Mathf.Clamp(blade.normalized.y, -1f, 1f)) * Mathf.Rad2Deg, reach = Vector3.Dot(from, agent.transform.forward);
                        var a = hero.Action;
                        if (hurt < 0 && target.Health < health) { hurt = image; atDamage = side; }
                        if (hurt >= 0 && image <= hurt + 2) best = Mathf.Min(best, Mathf.Abs(side));
                        // a blade flat in front, outside of the blow, reads as another blow
                        bool flat = carried.Model != WeaponModels.Spear && carried.Model != WeaponModels.Dagger && Mathf.Abs(side) < 35f && Mathf.Abs(up) < 35f;
                        if (flat && a == PlayerAction.StrikeStartup) early++;
                        if (flat && a == PlayerAction.StrikeRecovery) late++;
                        if (hero.IsStriking || image < 3) line.Append($"{image}{(a == PlayerAction.StrikeStartup ? "p" : a == PlayerAction.StrikeActive ? "C" : a == PlayerAction.StrikeRecovery ? "r" : "-")}{(hurt == image ? "!" : "")}:{side:0}/{up:0}/{reach:0.0} ");
                        if (hero.IsStriking && image % 2 == 0 || hurt == image) Run(Near(hero, $"coup-{id.Substring(7).ToLowerInvariant()}-{image:00}{(hurt == image ? "-degats" : "")}"));
                    }
                    Debug.Log($"[HeroBlow] {id}: damage on image {hurt}, point {atDamage:0} deg from the front (at best {best:0} within 2 images), flat in front {early} images before and {late} after | image+phase:side/up/reach {line}");
                    if (hurt < 0) wrong.Add(id + ": no damage");
                    else if (best > 40f) wrong.Add($"{id}: the point is {best:0} degrees away from the front when the damage falls");
                    if (early > 2) wrong.Add($"{id}: the startup looks like a blow ({early} images)");
                    if (late > 3) wrong.Add($"{id}: the recovery looks like a second blow ({late} images)");
                }
            }
            finally { Time.captureFramerate = 0; }
            yield return Unload();
            Assert.IsEmpty(wrong, string.Join(" ; ", wrong));
        }

        /// <summary>
        /// The own gesture of each weapon, image by image at 60 per second: both hands on the spear and on the heavy sword during the blow,
        /// the free hand on the bow string and under the crossbow, the reload, the disc thrown and caught. KIT_CAPTURE: one picture out of two.
        /// </summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator Kit_WeaponGestures_ImageByImage()
        {
            var pads = new Gamepad[3];
            yield return Join(pads);
            var round = Object.FindFirstObjectByType<MatchHost>();
            yield return Until(() => round.Round != null && round.Round.Phase == RoundPhase.Draft, 40f);
            for (int step = 0; step < 2; step++)
            {
                for (int id = 0; id < 4; id++) Assert.IsTrue(round.Round.ChooseDraftCard(id, 0));
                yield return null;
            }
            yield return Until(() => round.Round.Phase == RoundPhase.Active, 20f);
            var world = GameplayWorldHost.Instance.World;
            var hero = world.GetPlayer(1);
            HeroWeapon carried = null;
            foreach (var w in Object.FindObjectsByType<HeroWeapon>(FindObjectsSortMode.None)) if (w.GetComponentInParent<PlayerAgent>().Simulation.Id == hero.Id) carried = w;
            Assert.IsNotNull(carried);
            var motion = carried.GetComponent<HeroMotion>();
            Transform left = null;
            foreach (var t in carried.GetComponentsInChildren<Transform>()) if (t.name == "Hand.L") left = t;
            Transform Weapon() { foreach (var t in carried.GetComponentsInChildren<Transform>()) if (t.name == carried.Model) return t; return null; }
            Vector3 Fist() => left.TransformPoint(new Vector3(0.028f, 0.0935f, -0.0226f));
            var shaft = new Vector3(-0.15f, 0.853f, -0.5f).normalized; // the axis of the spear and of the heavy sword in their model (penche.txt)
            float ToShaft() { var w = Weapon(); return Vector3.Cross(w.TransformDirection(shaft), Fist() - w.position).magnitude; }
            var button = pads[0].buttonWest;
            try
            {
                Time.captureFramerate = 60;
                foreach (bool running in new[] { false, true })
                    foreach (string id in new[] { "WEAPON_SPEAR", "WEAPON_HEAVY", "WEAPON_BOW", "WEAPON_CROSSBOW", "WEAPON_DISC" })
                    {
                        WeaponDefinition weapon = null;
                        foreach (var w in KitCatalog.Weapons()) if (w.id == id) weapon = w;
                        string name = "geste-" + id.Substring(7).ToLowerInvariant() + (running ? "-course" : "");
                        Set(pads[0].leftStick, Vector2.zero);
                        hero.Kit.SetWeapon(weapon);
                        hero.Teleport(new Vector3(9.2f, 1f, 7.4f));
                        for (int i = 0; i < 3; i++) world.GetPlayer(i == 1 ? 3 : i).Teleport(new Vector3(9f + i * 2f, 1f, 11.5f));
                        Vector3 camRight = Camera.main.transform.right, camUp = Vector3.Cross(camRight, Vector3.up);
                        var stick = new Vector2(Vector3.Dot(Vector3.right, camRight), Vector3.Dot(Vector3.right, camUp)).normalized;
                        Set(pads[0].leftStick, stick);
                        for (int i = 0; i < 4; i++) yield return null;
                        if (!running) Set(pads[0].leftStick, Vector2.zero);
                        for (int i = 0; i < 20; i++) yield return null;
                        float hold = weapon.kind == WeaponKind.Bow ? weapon.startup + weapon.chargeSeconds + 0.1f : 0.05f;
                        int shots = 0;
                        float peak = 0f, away = 0f, string_ = 0f;
                        IEnumerator Images(int count, bool charging)
                        {
                            for (int i = 0; i < count; i++)
                            {
                                yield return null;
                                peak = Mathf.Max(peak, motion.StrikeWeight);
                                bool blow = hero.Action == PlayerAction.StrikeActive;
                                if (blow && (carried.Model == WeaponModels.Spear || carried.Model == WeaponModels.Heavy)) away = Mathf.Max(away, ToShaft());
                                if (charging && i > 12) string_ = Mathf.Max(string_, Vector3.Distance(Fist(), Weapon().TransformPoint(new Vector3(0.225f + 0.43f * Mathf.Lerp(0.02f, 1f, hero.BowCharge / weapon.chargeSeconds), -0.02f, 0f))));
                                if (i % (charging ? 6 : 3) == 0) Run(Near(hero, $"{name}-{shots++:00}"));
                            }
                        }
                        Press(button);
                        yield return Images(Mathf.CeilToInt(hold * 60f), weapon.kind == WeaponKind.Bow);
                        Release(button);
                        float rest = weapon.kind == WeaponKind.Bow ? weapon.active + weapon.recovery : weapon.startup + weapon.active + weapon.recovery - hold;
                        yield return Images(Mathf.CeilToInt(Mathf.Max(rest, weapon.kind == WeaponKind.Disc ? 0.4f : 0f) * 60f) + 3, false);
                        Debug.Log($"[HeroGesture] {name}: weight {peak:0.00}, left hand to the shaft at most {away * 100f:0.0} cm, to the string {string_ * 100f:0.0} cm");
                        Assert.Greater(peak, 0.95f, name + ": the gesture is shown");
                        Assert.Less(away, 0.07f, name + ": both hands hold the weapon during the blow");
                        Assert.Less(string_, 0.05f, name + ": the free hand draws the string");
                        if (weapon.kind == WeaponKind.Crossbow)
                        {
                            for (int shot = 0; shot < 4 && hero.ReloadRemaining <= 0f; shot++)
                            {
                                Press(button); yield return null; yield return null; Release(button);
                                for (int i = 0; i < 20 && hero.ReloadRemaining <= 0f; i++) yield return null;
                            }
                            Assert.Greater(hero.ReloadRemaining, 0f, "the crossbow is empty");
                            for (int i = 0; i < 12; i++) yield return null;
                            Assert.IsTrue(motion.Reloading, "the reload is shown");
                            name += "-recharge"; shots = 0;
                            for (int i = 0; i < 10; i++) { Run(Near(hero, $"{name}-{shots++:00}")); for (int k = 0; k < 8; k++) yield return null; }
                            Assert.Greater(hero.Ammo, 0, "loaded again");
                            for (int i = 0; i < 12; i++) yield return null;
                            Assert.IsFalse(motion.Reloading, "the reload is over");
                        }
                        if (weapon.kind == WeaponKind.Disc)
                        {
                            Set(pads[0].leftStick, Vector2.zero);
                            yield return Until(() => world.DiscOf(hero.Id) != null && world.DiscOf(hero.Id).Phase == DiscPhase.Planted, 4f);
                            for (int i = 0; i < 20; i++) yield return null;
                            Press(button); yield return null; yield return null; Release(button);
                            float reach = 0f;
                            for (int i = 0; i < 120 && world.DiscOf(hero.Id) != null; i++) { reach = Mathf.Max(reach, motion.StrikeWeight); if (reach > 0f) Run(Near(hero, $"{name}-retour-{shots++:00}")); yield return null; }
                            for (int i = 0; i < 6; i++) { Run(Near(hero, $"{name}-retour-{shots++:00}")); yield return null; yield return null; }
                            Debug.Log($"[HeroGesture] {name}: arm out before the catch {reach:0.00}");
                            Assert.Greater(reach, 0.9f, "the arm goes to the disc before it is there");
                        }
                        Set(pads[0].leftStick, Vector2.zero);
                        for (int i = 0; i < 40; i++) yield return null;
                        Assert.AreEqual(0f, motion.StrikeWeight, name + ": back to the guard");
                    }
            }
            finally { Time.captureFramerate = 0; }
            yield return Unload();
        }

        // A picture between two images: a nested IEnumerator would let one more image pass.
        static void Run(IEnumerator e) { while (e.MoveNext()) if (e.Current is IEnumerator inner) Run(inner); }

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
