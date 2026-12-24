using System;
using System.Collections;
using System.IO;
using System.Linq;
using CanapRena.Gameplay;
using CanapRena.MapArt;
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

        /// <summary>
        /// What only a measure can settle, each with its pictures: the bend of the straight run of the seven weapons, a weapon changed on the run,
        /// the lying bow from eight sides, and how deep a blow takes the body into a wall or a crate.
        /// </summary>
        [UnityTest, Timeout(400000)]
        public IEnumerator Board_Doubts()
        {
            if (string.IsNullOrEmpty(CaptureFolder)) Assert.Ignore("HERO_BOARD is not set");
            var pads = new Gamepad[3];
            yield return StartMatch(ScenePath, pads);
            var world = GameplayWorldHost.Instance.World;
            var terrain = world.Terrain;
            var hero = world.GetPlayer(1);
            for (int i = 0; i < 3; i++) world.GetPlayer(i == 1 ? 3 : i).Teleport(new Vector3(9f + i * 2f, 1f, 11.5f));
            hero.Teleport(Start);
            yield return new WaitForSeconds(2f);
            var body = Object.FindObjectsByType<PlayerAgent>(FindObjectsSortMode.None).First(a => a.Simulation == hero).transform;
            var bones = body.GetComponentsInChildren<Transform>().GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
            Vector3 camRight = Camera.main.transform.right, camUp = Vector3.Cross(camRight, Vector3.up);
            Vector2 Stick(Vector3 way) => new Vector2(Vector3.Dot(way, camRight), Vector3.Dot(way, camUp)).normalized;
            void Weapon(string id) => hero.Kit.SetWeapon(KitCatalog.Weapons().First(w => w.id == id));
            Time.captureFramerate = 60;
            try
            {
                foreach (string id in Order)
                {
                    Weapon(id); hero.Teleport(Start); Set(pads[0].leftStick, Stick(Vector3.right)); yield return Wait(30);
                    var bends = new System.Collections.Generic.List<float>();
                    for (int i = 0; i < 56; i++) // one whole cycle
                    {
                        yield return null;
                        var up = bones["Neck"].position - bones["Hips"].position;
                        bends.Add(Mathf.Atan2(Vector3.Dot(up, body.forward), up.y) * Mathf.Rad2Deg);
                    }
                    Debug.Log($"[HeroDoubt] straight run {id}: bend mean {bends.Average():0}, {bends.Min():0} to {bends.Max():0}");
                    Set(pads[0].leftStick, Vector2.zero); yield return Wait(20);
                }
                // another weapon every 16 images, on the run
                foreach (bool change in new[] { false, true })
                {
                hero.Teleport(Start); Weapon("WEAPON_LIGHT"); Set(pads[0].leftStick, Stick(Vector3.right)); yield return Wait(12);
                float slide = 0f, jump = 0f; int planted = 0;
                Vector3 lastL = bones["Toes.L"].position, lastR = bones["Toes.R"].position; var lastTurn = bones["Hips"].rotation;
                for (int i = 0; i < 64; i++)
                {
                    if (change && i % 16 == 0) Weapon(Order[1 + i / 16]);
                    yield return null;
                    foreach (var (now, last) in new[] { (bones["Toes.L"].position, lastL), (bones["Toes.R"].position, lastR) })
                        if (Mathf.Max(now.y, last.y) - body.position.y < 0.035f) { planted++; slide += new Vector2(now.x - last.x, now.z - last.z).magnitude * 60f; }
                    jump = Mathf.Max(jump, Quaternion.Angle(lastTurn, bones["Hips"].rotation));
                    lastL = bones["Toes.L"].position; lastR = bones["Toes.R"].position; lastTurn = bones["Hips"].rotation;
                    if (change && i % 16 == 1 || change && i % 16 == 5) Shoot(body, $"d1-change-{i:00}");
                }
                Debug.Log($"[HeroDoubt] {(change ? "another weapon every 16 images" : "same weapon")} on the run: planted foot {planted} images, slide mean {slide / Mathf.Max(1, planted):0.00} m/s, hips turn at most {jump:0} deg in an image");
                Set(pads[0].leftStick, Vector2.zero); yield return Wait(30);
                }

                Weapon("WEAPON_BOW");
                for (int k = 0; k < 8; k++)
                {
                    var way = Quaternion.AngleAxis(45f * k, Vector3.up) * Vector3.ProjectOnPlane(camRight, Vector3.up).normalized;
                    hero.Teleport(Start); Set(pads[0].leftStick, Stick(way)); yield return Wait(8); Shoot(body, $"d2-arc-course-{k}");
                    Set(pads[0].leftStick, Vector2.zero); yield return Wait(40); Shoot(body, $"d2-arc-repos-{k}");
                    var limbs = body.GetComponentsInChildren<Transform>().First(t => t.name == WeaponModels.Bow).up; // the limbs of the model
                    var seen = Camera.main.transform.InverseTransformDirection(limbs);
                    Debug.Log($"[HeroDoubt] bow at rest, facing {45 * k} deg clockwise from the right of the screen: limbs {Mathf.Asin(Mathf.Abs(limbs.y)) * Mathf.Rad2Deg:0} deg from level, on the screen {Mathf.Atan2(Mathf.Abs(seen.y), Mathf.Abs(seen.x)) * Mathf.Rad2Deg:0} deg from horizontal");
                }

                // the nearest wall (higher than the head) and crate (lower than the chest) with flat ground before it
                var breaks = (bool[])typeof(Core.GridTerrain).GetField("_destructible", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(terrain);
                bool Hard(Vector3 w) => !breaks[Mathf.FloorToInt(w.z) * terrain.Width + Mathf.FloorToInt(w.x)]; // a blow opens the others before the head is there
                foreach (bool tall in new[] { true, false })
                {
                    Vector3 spot = default, face = default; float best = float.MaxValue;
                    foreach (var d in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
                        for (float x = 1.5f; x < terrain.Width - 1; x += 0.5f)
                            for (float z = 1.5f; z < terrain.Depth - 1; z += 0.5f)
                            {
                                var p = new Vector3(x, 0f, z);
                                if (!terrain.TryGetGroundHeight(x, z, out float y)) continue;
                                bool free = true;
                                for (float b = 0f; b <= 2f && free; b += 0.5f)
                                    for (float a = -0.5f; a <= 0.5f && free; a += 0.5f)
                                    {
                                        var q = p - d * b + new Vector3(d.z, 0f, d.x) * a;
                                        free = terrain.TryGetGroundHeight(q.x, q.z, out float h) && Mathf.Abs(h - y) < 0.05f && !terrain.IsBlockedAt(q.x, q.z, y + 0.1f, y + 2f, out _);
                                    }
                                var w = p + d * 0.75f;
                                if (!free || !Hard(w) || !terrain.IsBlockedAt(w.x, w.z, y + 0.5f, y + 0.6f, out _) || terrain.IsBlockedAt(w.x, w.z, y + 1.3f, y + 1.8f, out _) != tall) continue;
                                p.y = y;
                                float far = (p - Start).magnitude + (Vector3.Dot(d, Camera.main.transform.forward) < -0.1f ? 8f : 0f);
                                if (far < best) { best = far; spot = p; face = d; }
                            }
                    if (best == float.MaxValue) { Debug.Log($"[HeroDoubt] no {(tall ? "wall" : "crate")}"); continue; }
                    foreach (string id in Order.Where(o => o != "WEAPON_BOW"))
                    {
                        Weapon(id); hero.Teleport(spot - face * 1f); Set(pads[0].leftStick, Stick(face)); yield return Wait(30); // against it
                        Set(pads[0].leftStick, Vector2.zero); yield return Wait(30);
                        float head = 0f, chest = 0f;
                        Press(pads[0].buttonWest);
                        for (int i = 0; i < 40; i++)
                        {
                            yield return null;
                            if (i == 2) Release(pads[0].buttonWest);
                            head = Mathf.Max(head, Deep(bones["Head"].position + Vector3.up * 0.1f)); chest = Mathf.Max(chest, Deep(bones["Chest"].position));
                            if (i % 6 == 5) Shoot(body, $"d3-{(tall ? "mur" : "caisse")}-{id.Substring(7).ToLowerInvariant()}-{i / 6}");
                        }
                        Debug.Log($"[HeroDoubt] {(tall ? "wall" : "crate")} at {spot + face * 0.75f}, player {hero.Position}, {id}: head {head * 100f:0} cm inside, chest {chest * 100f:0} cm");
                        yield return Wait(60);
                    }
                    float Deep(Vector3 p)
                    {
                        for (float back = 0f; back < 1.5f; back += 0.02f)
                        {
                            var q = p - face * back;
                            if (!terrain.IsBlockedAt(q.x, q.z, p.y - 0.05f, p.y + 0.05f, out _)) return back;
                        }
                        return 1.5f;
                    }
                }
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
