using System;
using System.Collections;
using System.IO;
using System.Linq;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace CanapRena.Tests.PlayMode
{
    /// <summary>
    /// Pictures of the hero for the eye, at the angle of the game camera and from the side: the seven weapons at rest, running, striking,
    /// striking on the run. HERO_BOARD = folder (without it, the test is skipped). Uses only what every version of the hero has.
    /// </summary>
    public sealed class HeroBoardTests : MatchTestBase
    {
        const string ScenePath = "Assets/_Project/Scenes/Dev/RueTest.unity";
        static readonly string[] Order = { "WEAPON_LIGHT", "WEAPON_HEAVY", "WEAPON_DAGGER", "WEAPON_SPEAR", "WEAPON_BOW", "WEAPON_CROSSBOW", "WEAPON_DISC" };
        protected override string CaptureFolder => Environment.GetEnvironmentVariable("HERO_BOARD");
        static readonly Vector3 Start = new Vector3(9.2f, 1f, 7.4f);
        Camera _lens;
        Texture2D _texture;

        [UnityTest, Timeout(400000)]
        public IEnumerator Board_SevenWeapons()
        {
            if (string.IsNullOrEmpty(CaptureFolder)) Assert.Ignore("HERO_BOARD is not set");
            var pads = new Gamepad[3];
            yield return StartMatch(ScenePath, pads);
            var world = GameplayWorldHost.Instance.World;
            var hero = world.GetPlayer(1);
            for (int i = 0; i < 3; i++) world.GetPlayer(i == 1 ? 3 : i).Teleport(new Vector3(9f + i * 2f, 1f, 11.5f));
            hero.Teleport(Start);
            yield return new WaitForSeconds(2f);
            var body = Object.FindObjectsByType<PlayerAgent>(FindObjectsSortMode.None).First(a => a.Simulation == hero).transform;
            Vector3 camRight = Camera.main.transform.right, camUp = Vector3.Cross(camRight, Vector3.up);
            var along = new Vector2(Vector3.Dot(Vector3.right, camRight), Vector3.Dot(Vector3.right, camUp)).normalized;
            Time.captureFramerate = 60;
            try
            {
                foreach (string id in Order)
                {
                    var weapon = KitCatalog.Weapons().First(w => w.id == id);
                    string name = Array.IndexOf(Order, id) + "-" + id.Substring(7).ToLowerInvariant();
                    hero.Kit.SetWeapon(weapon);
                    foreach (bool running in new[] { false, true })
                    {
                        hero.Teleport(Start);
                        Set(pads[0].leftStick, along);
                        yield return Wait(running ? 24 : 4);
                        if (!running) { Set(pads[0].leftStick, Vector2.zero); yield return Wait(40); Shoot(body, name + "-a-repos"); }
                        else for (int k = 0; k < 4; k++) { Shoot(body, $"{name}-b-course{k}"); yield return Wait(7); }
                        if (running) { hero.Teleport(Start); yield return Wait(3); }
                        Press(pads[0].buttonWest);
                        if (weapon.kind == WeaponKind.Bow) yield return Wait(Mathf.CeilToInt((weapon.startup + weapon.chargeSeconds) * 60f));
                        else yield return Wait(2);
                        // five moments of the blow: half of the startup, the damage, the end of the blow, and twice in the recovery
                        string shot = name + (running ? "-d-coup-course" : "-c-coup");
                        float[] at = { weapon.startup * 0.6f, weapon.startup + 0.01f, weapon.startup + weapon.active, weapon.startup + weapon.active + weapon.recovery * 0.4f, weapon.startup + weapon.active + weapon.recovery * 0.8f };
                        if (weapon.kind == WeaponKind.Bow) { Shoot(body, shot + 0); Release(pads[0].buttonWest); at = new[] { 0f, 0.03f, 0.08f, 0.2f, 0.35f }; }
                        float t = weapon.kind == WeaponKind.Bow ? 0f : 2f / 60f;
                        for (int k = weapon.kind == WeaponKind.Bow ? 1 : 0; k < 5; k++)
                        {
                            while (t < at[k] - 0.008f) { yield return null; t += 1f / 60f; if (t > 0.05f) Release(pads[0].buttonWest); }
                            Shoot(body, shot + k);
                        }
                        Release(pads[0].buttonWest);
                        Set(pads[0].leftStick, Vector2.zero);
                        yield return Wait(weapon.kind == WeaponKind.Disc ? 80 : 40);
                        if (weapon.kind == WeaponKind.Disc) { Press(pads[0].buttonWest); yield return Wait(2); Release(pads[0].buttonWest); for (int i = 0; i < 120 && world.DiscOf(hero.Id) != null; i++) yield return null; yield return Wait(30); }
                    }
                }
            }
            finally { Time.captureFramerate = 0; }
            yield return Unload();
        }

        /// <summary>The movements of the body: dash, hits from the four sides (light, heavy), parry, blow parried, spells, deaths, fall, winner.</summary>
        [UnityTest, Timeout(400000)]
        public IEnumerator Board_Body()
        {
            if (string.IsNullOrEmpty(CaptureFolder)) Assert.Ignore("HERO_BOARD is not set");
            var pads = new Gamepad[3];
            yield return StartMatch(ScenePath, pads);
            var host = GameplayWorldHost.Instance;
            var world = host.World;
            var hero = world.GetPlayer(1);
            for (int i = 0; i < 3; i++) world.GetPlayer(i == 1 ? 3 : i).Teleport(new Vector3(9f + i * 2f, 1f, 11.5f));
            hero.Teleport(Start);
            yield return new WaitForSeconds(2f);
            var body = Object.FindObjectsByType<PlayerAgent>(FindObjectsSortMode.None).First(a => a.Simulation == hero).transform;
            Vector3 camRight = Camera.main.transform.right, camUp = Vector3.Cross(camRight, Vector3.up);
            var along = new Vector2(Vector3.Dot(Vector3.right, camRight), Vector3.Dot(Vector3.right, camUp)).normalized;
            IEnumerator Film(string name, params int[] at)
            {
                int image = 0;
                for (int k = 0; k < at.Length; k++) { while (image < at[k]) { yield return null; image++; } Shoot(body, $"{name}-{k}"); }
            }
            IEnumerator Ready(string weapon)
            {
                // one change per image: two in the same one, and the second brings the first back
                Release(pads[0].buttonWest); yield return null; Release(pads[0].leftShoulder); yield return null; Set(pads[0].leftTrigger, 0f); yield return null;
                hero.Kit.SetWeapon(KitCatalog.Weapons().First(w => w.id == weapon));
                hero.Respawn(Start);
                Set(pads[0].leftStick, along); yield return Wait(4); Set(pads[0].leftStick, Vector2.zero); yield return Wait(60);
            }
            void Tell(GameplayEventKind kind, int player, int other, Vector3 direction, float amount) => host.OnGameplayEvent(new GameplayEvent(kind, player, other, 0, Core.Augmentations.AugTag.MELEE, hero.Position, direction, amount));
            Time.captureFramerate = 60;
            try
            {
                foreach (string weapon in new[] { "WEAPON_LIGHT", "WEAPON_CROSSBOW" })
                {
                    string w = weapon.Substring(7).ToLowerInvariant();
                    yield return Ready(weapon);
                    Set(pads[0].leftStick, along); yield return null; Press(pads[0].buttonSouth);
                    yield return Film("m0-dash-" + w, 2, 4, 7, 10, 13, 17, 21);
                    Release(pads[0].buttonSouth); yield return null; Set(pads[0].leftStick, Vector2.zero); yield return null;
                    for (int side = 0; side < 4; side++)
                        foreach (bool heavy in new[] { false, true })
                        {
                            yield return Ready(weapon);
                            var push = Quaternion.AngleAxis(90f * side, Vector3.up) * -body.forward; // struck from the front, its right, behind, its left
                            Tell(GameplayEventKind.Hit, 0, hero.Id, push, heavy ? 26f : 12f);
                            yield return Film($"m{(heavy ? 2 : 1)}{side}-{w}", 2, 6, 9, 13, 18, 25, 34);
                        }
                    yield return Ready(weapon);
                    Set(pads[0].leftTrigger, 1f);
                    yield return Film("m3-parade-" + w, 2, 5, 9, 14, 18, 23, 29);
                    yield return Ready(weapon);
                    Set(pads[0].leftTrigger, 1f);
                    yield return Wait(8);
                    Tell(GameplayEventKind.Parried, hero.Id, 0, body.forward, 0f);
                    yield return Film("m4-contre-" + w, 1, 3, 5, 8, 12, 17, 22);
                }
                foreach (string weapon in new[] { "WEAPON_LIGHT", "WEAPON_HEAVY", "WEAPON_DAGGER", "WEAPON_SPEAR" })
                {
                    yield return Ready(weapon);
                    Press(pads[0].buttonWest);
                    for (int i = 0; i < 60 && hero.Action != PlayerAction.StrikeActive; i++) yield return null;
                    Tell(GameplayEventKind.Parried, 0, hero.Id, -body.forward, 0f);
                    yield return Film("m5-paree-" + weapon.Substring(7).ToLowerInvariant(), 1, 4, 7, 11, 16, 22, 30);
                }
                foreach (string weapon in new[] { "WEAPON_LIGHT", "WEAPON_HEAVY", "WEAPON_SPEAR" })
                {
                    string w = weapon.Substring(7).ToLowerInvariant();
                    yield return Ready(weapon);
                    Set(pads[0].leftStick, along);
                    yield return Film("n0-depart-" + w, 2, 4, 6, 9, 12, 16, 24);
                    Set(pads[0].leftStick, -along);
                    yield return Film("n1-demitour-" + w, 2, 4, 6, 9, 12, 16, 24);
                    Set(pads[0].leftStick, Vector2.zero);
                    yield return Film("n2-arret-" + w, 2, 5, 8, 11, 15, 21, 30);
                    yield return Ready(weapon);
                    Set(pads[0].leftStick, along); yield return Wait(24);
                    Press(pads[0].buttonWest); yield return Wait(2); Release(pads[0].buttonWest);
                    yield return Film("n3-coup-course-" + w, 1, 5, 9, 14, 18, 26, 34);
                    Set(pads[0].leftStick, Vector2.zero);
                }
                foreach (bool ground in new[] { false, true })
                    foreach (string weapon in new[] { "WEAPON_LIGHT", "WEAPON_SPEAR" })
                    {
                        yield return Ready(weapon);
                        hero.Kit.SetSpell(0, KitCatalog.Spells().First(s => ground ? (s.form & (SpellForm.Zone | SpellForm.Wall)) != 0 : s.form == SpellForm.Projectile));
                        int cast = hero.SpellsCast;
                        Press(pads[0].leftShoulder); yield return Wait(2); Release(pads[0].leftShoulder);
                        for (int i = 0; i < 40 && hero.SpellsCast == cast; i++) yield return null;
                        yield return Film($"m6-sort{(ground ? "-sol" : "")}-{weapon.Substring(7).ToLowerInvariant()}", 1, 4, 7, 10, 14, 18, 23);
                        world.ClearProjectiles();
                    }
                foreach (bool behind in new[] { false, true })
                {
                    yield return Ready("WEAPON_LIGHT");
                    world.GetPlayer(0).Teleport(hero.Position + body.forward * (behind ? -1.6f : 1.6f));
                    world.DealDirectDamage(0, hero.Id, 10000f, Core.Augmentations.AugTag.MELEE, 6f);
                    yield return Film(behind ? "m7-mort-dos" : "m7-mort-face", 3, 12, 20, 28, 36, 48, 80);
                    Assert.AreEqual(PlayerLifeState.Dead, hero.State);
                }
                yield return Ready("WEAPON_LIGHT");
                hero.Teleport(new Vector3(-30f, 1f, 8f));
                yield return Film("m8-chute", 6, 12, 18, 24, 30, 36, 42);
                yield return Ready("WEAPON_LIGHT");
                foreach (int id in new[] { 0, 2, 3 }) world.DealDirectDamage(hero.Id, id, 10000f, Core.Augmentations.AugTag.None);
                yield return Film("m9-victoire", 24, 60, 80, 100, 120, 150, 200);
            }
            finally { Time.captureFramerate = 0; }
            yield return Unload();
        }

        static IEnumerator Wait(int images) { for (int i = 0; i < images; i++) yield return null; }

        /// <summary>Two square pictures: the angle of the game (j-), and the profile (c-).</summary>
        void Shoot(Transform body, string name)
        {
            Directory.CreateDirectory(CaptureFolder);
            var main = Camera.main;
            if (_lens == null)
            {
                _lens = new GameObject("Lens").AddComponent<Camera>();
                _lens.enabled = false;
                _lens.clearFlags = main.clearFlags; _lens.backgroundColor = main.backgroundColor; _lens.cullingMask = main.cullingMask;
                _lens.fieldOfView = 9f; _lens.nearClipPlane = 0.5f;
                _texture = new Texture2D(360, 360, TextureFormat.RGB24, false);
            }
            var centre = body.position + Vector3.up * 0.95f;
            foreach (bool game in new[] { true, false })
            {
                // the other side of the street would hide the profile: a little above
                var back = game ? -main.transform.forward : (Quaternion.AngleAxis(75f, Vector3.up) * body.forward + Vector3.up * 0.35f).normalized;
                _lens.transform.position = centre + back * (game ? 20f : 18f);
                _lens.transform.LookAt(centre);
                _lens.nearClipPlane = game ? 0.5f : 16.8f; // cuts away what stands between the profile and the lens
                var rt = RenderTexture.GetTemporary(360, 360, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 4);
                _lens.targetTexture = rt; _lens.Render(); _lens.targetTexture = null;
                RenderTexture.active = rt;
                _texture.ReadPixels(new Rect(0, 0, 360, 360), 0, 0);
                RenderTexture.active = null;
                RenderTexture.ReleaseTemporary(rt);
                File.WriteAllBytes(Path.Combine(CaptureFolder, (game ? "j-" : "c-") + name + ".png"), _texture.EncodeToPNG());
            }
        }
    }
}
