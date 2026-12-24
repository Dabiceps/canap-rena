using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using CanapRena.Core;
using CanapRena.Gameplay;
using CanapRena.MapArt;
using CanapRena.Match;
using CanapRena.Match.Lobby;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace CanapRena.Tests.PlayMode
{
    /// <summary>What the client saw while playing (coordination/RETOURS_V8.md). V8_FILM = folder: the images of each check.</summary>
    public class RetoursV8Tests : MatchTestBase
    {
        const string ScenePath = "Assets/_Project/Scenes/Dev/RueTest.unity";

        sealed class Scripted : PlayerCommandSource
        {
            public Vector2 Aim = Vector2.up, Move;
            public bool Strike, Parry, Dash, Spell, Spell2, Held;
            public override PlayerCommand ReadCommand()
            {
                var c = new PlayerCommand { Aim = Aim, Move = Move, Strike = Strike, Parry = Parry, Dash = Dash, Spell = Spell, Spell2 = Spell2, StrikeHeld = Held };
                Strike = Parry = Dash = Spell = Spell2 = false;
                return c;
            }
        }

        readonly Scripted[] _hands = new Scripted[4];
        GameplayWorld _world;
        ITerrain _terrain;
        static string Film { get { string f = Environment.GetEnvironmentVariable("V8_FILM"); return string.IsNullOrEmpty(f) ? null : f; } }
        protected override string CaptureFolder => null;

        [TearDown]
        public void Forget() { MatchSettings.Reset(); Time.captureFramerate = 0; Time.timeScale = 1f; }

        IEnumerator Begin(string map)
        {
            AudioListener.volume = 0f;
            MatchSettings.MapId = map;
            yield return StartMatch(ScenePath, new Gamepad[3]);
            _world = GameplayWorldHost.Instance.World;
            _terrain = _world.Terrain;
            var round = Object.FindAnyObjectByType<MatchHost>().Round;
            var field = typeof(RoundController).GetField("_tuning", BindingFlags.NonPublic | BindingFlags.Instance);
            var calm = Object.Instantiate((RoundTuning)field.GetValue(round)); // a copy: the asset is not touched
            calm.suddenDeathStart = 100000f; calm.hardCapSeconds = 0f;
            field.SetValue(round, calm);
            foreach (var agent in Object.FindObjectsByType<PlayerAgent>(FindObjectsSortMode.None))
            {
                int id = agent.Simulation.Id;
                _hands[id] = agent.gameObject.AddComponent<Scripted>();
                typeof(PlayerAgent).GetField("commandSource", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(agent, _hands[id]);
            }
            Time.captureFramerate = 60;
        }

        static PlayerAgent AgentOf(int id) => Object.FindObjectsByType<PlayerAgent>(FindObjectsSortMode.None).First(a => a.Simulation != null && a.Simulation.Id == id);
        static WeaponDefinition Weapon(string id) => KitCatalog.Weapons().First(w => w.id == id);
        static SpellDefinition Spell(string id) => KitCatalog.Spells().First(s => s.id == id);

        void Place(params Vector3[] at) { for (int i = 0; i < at.Length; i++) { _world.Players[i].Respawn(at[i]); _world.Players[i].Teleport(at[i]); } }

        bool Stands(float x, float z, float y, float room)
            => _terrain.TryGetGroundHeight(x, z, out float h) && Mathf.Abs(h - y) < 0.05f && !_terrain.IsBlockedAt(x, z, y + 0.1f, y + 2f, out _)
            && (room <= 0f || Enumerable.Range(0, 12).All(i => Stands(x + Mathf.Cos(i * 0.5236f) * room, z + Mathf.Sin(i * 0.5236f) * room, y, 0f)));

        /// <summary>The place nearest to the middle of the map that fits.</summary>
        bool Find(Func<float, float, float, bool> fits, out Vector3 at)
        {
            at = default; float best = float.MaxValue, mx = _terrain.Width * 0.5f, mz = _terrain.Depth * 0.5f;
            for (float x = 1f; x < _terrain.Width - 1f; x += 0.25f)
                for (float z = 1f; z < _terrain.Depth - 1f; z += 0.25f)
                {
                    if (!_terrain.TryGetGroundHeight(x, z, out float y)) continue;
                    float far = (x - mx) * (x - mx) + (z - mz) * (z - mz);
                    if (far >= best || !fits(x, z, y)) continue;
                    best = far; at = new Vector3(x, y, z);
                }
            return best < float.MaxValue;
        }

        static Color32[] Picture(int w, int h, Vector3 look = default, float zoom = 1f, string save = null)
        {
            var cam = Camera.main; var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            var p = cam.projectionMatrix;
            if (zoom > 1f)
            {
                var at = p * cam.worldToCameraMatrix * new Vector4(look.x, look.y, look.z, 1f);
                cam.projectionMatrix = Matrix4x4.Scale(new Vector3(zoom, zoom, 1f)) * Matrix4x4.Translate(new Vector3(-at.x / at.w, -at.y / at.w, 0f)) * p;
            }
            cam.Render();
            if (zoom > 1f) cam.ResetProjectionMatrix();
            cam.targetTexture = null;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = null; RenderTexture.ReleaseTemporary(rt);
            var all = tex.GetPixels32();
            if (save != null) File.WriteAllBytes(save, tex.EncodeToJPG(93));
            Object.Destroy(tex);
            return all;
        }

        static void Save(string name, Vector3 look = default, float zoom = 1f, int w = 1280, int h = 720)
        {
            if (Film == null) return;
            Directory.CreateDirectory(Film);
            Picture(w, h, look, zoom, Path.Combine(Film, name + ".jpg"));
        }

        // ---- 2. the Giant ----

        /// <summary>What is wrong with a body, null when it is shown where its player is.</summary>
        static string Lost(PlayerAgent agent)
        {
            var motion = agent.GetComponentInChildren<HeroMotion>();
            if (motion == null) return "no hero";
            var skin = motion.GetComponentInChildren<SkinnedMeshRenderer>();
            if (skin == null || !skin.enabled || !skin.gameObject.activeInHierarchy || skin.forceRenderingOff) return "not drawn";
            float size = agent.transform.localScale.x;
            foreach (var b in skin.bones)
            {
                var p = b.position; var q = b.rotation;
                if (float.IsNaN(p.x + p.y + p.z + q.x + q.y + q.z + q.w) || float.IsInfinity(p.x + p.y + p.z)) return "NaN " + b.name;
                if ((p - agent.transform.position).magnitude > 2.6f * size) return $"{b.name} at {p - agent.transform.position}";
            }
            return null;
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator Giant_StaysVisible_WhateverHappens([Values("WEAPON_DAGGER", "WEAPON_HEAVY")] string weapon)
        {
            yield return Begin("RUE");
            var round = Object.FindAnyObjectByType<MatchHost>().Round;
            for (int i = 0; i < 4; i++) { round.SetDraftManual(i, false); _world.Players[i].Kit.SetWeapon(Weapon(weapon)); _world.Players[i].Kit.SetSpell(0, Spell(i % 2 == 0 ? "SPELL_ICE_BLOCK" : "SPELL_TORNADO")); }
            _world.Players[0].Kit.SetMorph(MorphCatalog.Get(MorphKind.Giant)); _world.Players[1].Kit.SetMorph(MorphCatalog.Get(MorphKind.Giant));
            var dice = new System.Random(5); var agents = Enumerable.Range(0, 4).Select(AgentOf).ToArray();
            var wrong = new Dictionary<string, int>(); string first = null; float least = 9f; int deaths = 0, longest = 0; var was = new PlayerLifeState[4]; var row = new int[4];
            for (int f = 0; f < 60 * 75; f++)
            {
                for (int i = 0; i < 4; i++)
                {
                    var h = _hands[i];
                    if (f % 25 == i * 3) { float a = (float)dice.NextDouble() * 6.28f; h.Move = dice.Next(4) == 0 ? Vector2.zero : new Vector2(Mathf.Cos(a), Mathf.Sin(a)); }
                    var near = _world.Players.Where(p => p.Id != i && p.State == PlayerLifeState.Alive).OrderBy(p => (p.Position - _world.Players[i].Position).sqrMagnitude).FirstOrDefault();
                    if (near != null) { var d = near.Position - _world.Players[i].Position; h.Aim = new Vector2(d.x, d.z).normalized; if (f % 90 < 50) h.Move = h.Aim; }
                    int what = dice.Next(60);
                    h.Strike = what < 4; h.Dash = what == 5; h.Parry = what == 6; h.Spell = what == 7;
                }
                yield return null;
                for (int i = 0; i < 4; i++)
                {
                    var s = _world.Players[i].State;
                    if (s != was[i] && s == PlayerLifeState.Dead) deaths++;
                    was[i] = s;
                    if (i < 2 && s == PlayerLifeState.Alive && f > 60) least = Mathf.Min(least, agents[i].GetComponentsInChildren<Transform>().First(t => t.name == "Head").position.y - agents[i].transform.position.y);
                    string lost = Lost(agents[i]);
                    if (lost == null || f < 60) { row[i] = 0; continue; }
                    longest = Mathf.Max(longest, ++row[i]);
                    string key = i + " " + lost.Split(' ')[0]; wrong.TryGetValue(key, out int n); wrong[key] = n + 1;
                    if (first == null && row[i] >= 6) // the image of a respawn is not a disappearance
                    { first = $"image {f}, joueur {i}, {s}, {_world.Players[i].Action}, manche {round.Phase} : {lost}"; Save("geant-perdu", agents[i].transform.position, 4f); }
                }
                if (Film != null && f % 300 == 0) { Save($"geant-{weapon}-{f:0000}"); Save($"geant-{weapon}-{f:0000}-proche", agents[0].transform.position + Vector3.up, 4f); }
            }
            Debug.Log($"[V8] geant {weapon} : {deaths} morts, tete la plus basse {least:0.00}, au plus {longest} images de suite, ennuis : {string.Join(", ", wrong.Select(k => k.Key + " x" + k.Value))} | premier : {first}");
            Assert.IsNull(first);
        }

        /// <summary>The cards the client had when his Giant vanished (journal of 24 December), on every map: how long is a living player not drawn at all?</summary>
        [UnityTest, Timeout(900000), Explicit]
        public IEnumerator Giant_SeenEverywhere([Values("ILOT", "RUE", "BARRAGE", "CARRIERE", "DRAGON", "EPAVE", "MAIN", "RUCHE")] string map)
        {
            yield return Begin(map);
            var round = Object.FindAnyObjectByType<MatchHost>().Round;
            round.SetLaw(LawKind.Flipper);
            var registry = CanapRena.Core.Augmentations.AugmentationRegistry.Discover();
            for (int i = 0; i < 4; i++)
            {
                round.SetDraftManual(i, false); var kit = _world.Players[i].Kit;
                kit.SetWeapon(Weapon("WEAPON_DAGGER")); kit.SetSpell(0, Spell("SPELL_ICE_MIRROR")); kit.SetSpell(1, Spell("SPELL_TORNADO"));
                foreach (var id in new[] { "AUG_PRISM_ECHO", "AUG_GLOBAL_CLOSE", "AUG_PROJ_BOUNCE", "AUG_MELEE_BAT" })
                    if (registry.TryGet(id, out var card)) { var at = kit.FirstFree(card); if (at != CanapRena.Core.Augmentations.Carrier.None) kit.Place(card, at); }
            }
            var dice = new System.Random(11); var agents = Enumerable.Range(0, 4).Select(AgentOf).ToArray();
            var hidden = new int[4]; var longest = new int[4]; var told = new string[4]; var total = new int[4]; var looked = new int[4];
            for (int f = 0; f < 60 * 100; f++)
            {
                if (f == 300) for (int i = 0; i < 2; i++) _world.Players[i].Kit.SetMorph(MorphCatalog.Get(MorphKind.Giant));
                for (int i = 0; i < 4; i++)
                {
                    var h = _hands[i];
                    if (f % 25 == i * 3) { float a = (float)dice.NextDouble() * 6.28f; h.Move = dice.Next(4) == 0 ? Vector2.zero : new Vector2(Mathf.Cos(a), Mathf.Sin(a)); }
                    var near = _world.Players.Where(p => p.Id != i && p.State == PlayerLifeState.Alive).OrderBy(p => (p.Position - _world.Players[i].Position).sqrMagnitude).FirstOrDefault();
                    if (near != null) { var d = near.Position - _world.Players[i].Position; h.Aim = new Vector2(d.x, d.z).normalized; if (f % 90 < 50) h.Move = h.Aim; }
                    int what = dice.Next(60);
                    h.Strike = what < 4; h.Dash = what == 5; h.Parry = what == 6; h.Spell = what == 7; h.Spell2 = what == 8;
                }
                yield return null;
                if (f % 8 != 0) continue;
                for (int i = 0; i < 4; i++)
                {
                    if (_world.Players[i].State != PlayerLifeState.Alive || round.Phase != RoundPhase.Active) { hidden[i] = 0; continue; }
                    var body = agents[i].GetComponentsInChildren<Renderer>().Where(r => r is SkinnedMeshRenderer || r is MeshRenderer).ToArray();
                    var with = Picture(480, 270); foreach (var r in body) r.forceRenderingOff = true;
                    var without = Picture(480, 270); foreach (var r in body) r.forceRenderingOff = false;
                    int n = 0; for (int k = 0; k < with.Length; k++) if (Mathf.Abs(with[k].r - without[k].r) + Mathf.Abs(with[k].g - without[k].g) + Mathf.Abs(with[k].b - without[k].b) > 24) n++;
                    looked[i]++;
                    if (n >= 12) { hidden[i] = 0; continue; }
                    total[i]++;
                    if (++hidden[i] <= longest[i]) continue;
                    longest[i] = hidden[i];
                    var skin = agents[i].GetComponentInChildren<SkinnedMeshRenderer>();
                    told[i] = $"image {f}, {_world.Players[i].Action}, sim {_world.Players[i].Position}, vu {agents[i].transform.position}, taille {agents[i].transform.localScale.x:0.0}, {Lost(agents[i])}, boite {(skin != null ? skin.bounds.ToString() : "-")}";
                    if (hidden[i] == 4) { Save($"cache-{map}-{i}-{f}"); Save($"cache-{map}-{i}-{f}-proche", _world.Players[i].Position + Vector3.up, 4f); }
                }
            }
            for (int i = 0; i < 4; i++) Debug.Log($"[V8] {map} joueur {i}{(i < 2 ? " geant" : "")} : cache {total[i]}/{looked[i]}, au plus {longest[i] * 8} images de suite | {told[i]}");
        }

        /// <summary>The match of the client: the scene of the menus, two players, the real choices, the sudden death, the falls. The Giant comes at the choice after round 1.</summary>
        [UnityTest, Timeout(900000), Explicit]
        public IEnumerator Giant_InARealMatch([Values("RUE", "DRAGON", "MAIN", "EPAVE", "RUCHE", "CARRIERE", "BARRAGE")] string map)
        {
            AudioListener.volume = 0f; MatchSettings.MapId = map; MatchSettings.KitEnabled = true; MatchSettings.TargetScore = 9;
            var kb = InputSystem.AddDevice<Keyboard>(); var pad = InputSystem.AddDevice<Gamepad>();
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_Project/Scenes/Dev/IlotTest.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#endif
            for (int i = 0; i < 5; i++) yield return null;
            Press(kb.enterKey); yield return null; Release(kb.enterKey); yield return null; Press(pad.buttonSouth); yield return null; Release(pad.buttonSouth);
            for (int i = 0; i < 5; i++) yield return null;
            Press(kb.enterKey); yield return null; Release(kb.enterKey);
            var host = Object.FindAnyObjectByType<MatchHost>();
            yield return Until(() => host.Round != null && host.Round.Phase == RoundPhase.Draft, 40f);
            Object.FindAnyObjectByType<CanapRena.UI.MatchHud>()?.DismissLaw(); yield return null;
            var round = host.Round; _world = GameplayWorldHost.Instance.World; _terrain = _world.Terrain;
            var agents = new[] { AgentOf(0), AgentOf(1) };
            for (int i = 0; i < 2; i++)
            {
                _hands[i] = agents[i].gameObject.AddComponent<Scripted>();
                typeof(PlayerAgent).GetField("commandSource", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(agents[i], _hands[i]);
            }
            Time.captureFramerate = 60;
            var dice = new System.Random(3); int hidden = 0, longest = 0, looked = 0, total = 0, lastRound = 0, fell = 0; string told = null; bool given = false, dead = false;
            for (int f = 0; f < 60 * 200 && round.Phase != RoundPhase.MatchEnd; f++)
            {
                for (int i = 0; i < 2; i++)
                {
                    var draft = round.Phase == RoundPhase.Draft ? round.GetDraft(i) : null;
                    if (draft != null && f % 20 == 0)
                    {
                        if (draft.Step == DraftStep.Carrier || draft.Step == DraftStep.SpellSlot) { foreach (var c in new[] { CanapRena.Core.Augmentations.Carrier.Strike, CanapRena.Core.Augmentations.Carrier.Spell1, CanapRena.Core.Augmentations.Carrier.Spell2, CanapRena.Core.Augmentations.Carrier.Dash, CanapRena.Core.Augmentations.Carrier.Parry, CanapRena.Core.Augmentations.Carrier.Spell3 }) if (round.ChooseCarrier(i, c)) break; }
                        else { int n = Mathf.Max(1, Mathf.Max(draft.Offers.Count, draft.Cards.Count)); round.ChooseDraftCard(i, dice.Next(n)); }
                        if (round.RoundNumber == 1 && !given) { given = true; _world.Players[0].Kit.SetMorph(MorphCatalog.Get(MorphKind.Giant)); _world.Players[1].Kit.SetMorph(MorphCatalog.Get(MorphKind.Altar)); _world.Players[0].Kit.SetWeapon(Weapon("WEAPON_DAGGER")); }
                    }
                    var h = _hands[i]; var d = _world.Players[1 - i].Position - _world.Players[i].Position; h.Aim = new Vector2(d.x, d.z).normalized;
                    if (f % 25 == i * 3) { float a = (float)dice.NextDouble() * 6.28f; h.Move = dice.Next(4) == 0 ? Vector2.zero : new Vector2(Mathf.Cos(a), Mathf.Sin(a)); }
                    if (f % 90 < 50) h.Move = h.Aim;
                    int what = dice.Next(60); h.Strike = what < 4; h.Dash = what == 5 || what == 9; h.Parry = what == 6; h.Spell = what == 7; h.Spell2 = what == 8;
                }
                yield return null;
                var hero = _world.Players[0]; bool gone = hero.State == PlayerLifeState.Dead; if (gone && !dead && hero.LastDeathCause == DeathCause.Fall) fell++; dead = gone; lastRound = round.RoundNumber;
                if (f % 6 != 0 || !given || hero.State != PlayerLifeState.Alive || round.Phase != RoundPhase.Active && round.Phase != RoundPhase.SuddenDeath) { if (hero.State != PlayerLifeState.Alive) hidden = 0; continue; }
                var body = agents[0].GetComponentsInChildren<Renderer>().Where(r => r is SkinnedMeshRenderer || r is MeshRenderer).ToArray();
                var with = Picture(480, 270); foreach (var r in body) r.forceRenderingOff = true; var without = Picture(480, 270); foreach (var r in body) r.forceRenderingOff = false;
                int seen = 0; for (int k = 0; k < with.Length; k++) if (Mathf.Abs(with[k].r - without[k].r) + Mathf.Abs(with[k].g - without[k].g) + Mathf.Abs(with[k].b - without[k].b) > 24) seen++;
                looked++; if (seen >= 25) { hidden = 0; continue; }
                total++; hidden++; if (hidden > longest) { longest = hidden; told = $"image {f}, manche {round.RoundNumber}, {hero.Action}, vu {seen} points, sim {hero.Position}, image {agents[0].transform.position}, taille {agents[0].transform.localScale.x:0.0}, {Lost(agents[0])}"; }
                if (hidden == 4) { Save($"match-{map}-{f}"); Save($"match-{map}-{f}-proche", hero.Position + Vector3.up, 4f); }
            }
            Debug.Log($"[V8] match {map} : {lastRound} manches, {fell} chutes, cache {total}/{looked}, au plus {longest * 6} images de suite | {told}");
        }

        static float Above(PlayerAgent agent, string bone) => agent.GetComponentInChildren<HeroMotion>().GetComponentsInChildren<Transform>().First(t => t.name == bone).position.y - agent.transform.position.y;

        /// <summary>The Giant has the proportions of everybody, only bigger: standing and running, he is not folded.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator Giant_StandsAsTallAsHeIsBig()
        {
            yield return Begin("RUE");
            Assert.IsTrue(Find((x, z, y) => Stands(x, z, y, 2.5f), out var at));
            for (int i = 0; i < 4; i++) _world.Players[i].Kit.SetWeapon(Weapon("WEAPON_DAGGER"));
            _world.Players[0].Kit.SetMorph(MorphCatalog.Get(MorphKind.Giant));
            Place(at + Vector3.left * 1.2f, at + Vector3.right * 1.2f, at + Vector3.forward * 40f, at + Vector3.forward * 42f);
            for (int i = 0; i < 2; i++) _hands[i].Aim = Vector2.down;
            for (int f = 0; f < 90; f++) yield return null;
            var giant = AgentOf(0); var other = AgentOf(1); float size = giant.transform.localScale.x / other.transform.localScale.x;
            Save("geant-debout", at + Vector3.up, 4f);
            float head = 0f, normal = 0f, hips = 0f, normalHips = 0f;
            for (int f = 0; f < 60; f++) { yield return null; head += Above(giant, "Head"); normal += Above(other, "Head"); hips += Above(giant, "Hips"); normalHips += Above(other, "Hips"); }
            Debug.Log($"[V8] geant debout : taille {size:0.00}, tete {head / normal:0.00}, bassin {hips / normalHips:0.00}");
            Assert.Greater(size, 1.3f, "he has grown");
            Assert.AreEqual(size, head / normal, 0.08f, "the head"); Assert.AreEqual(size, hips / normalHips, 0.08f, "the hips");
            head = normal = 0f;
            for (int f = 0; f < 90; f++)
            {
                for (int i = 0; i < 2; i++) _hands[i].Move = f / 15 % 2 == 0 ? Vector2.up : Vector2.down;
                yield return null;
                if (f == 40) Save("geant-course", giant.transform.position + Vector3.up, 4f);
                if (f >= 30) { head += Above(giant, "Head"); normal += Above(other, "Head"); }
            }
            Assert.AreEqual(size, head / normal, 0.12f, "the head, running");
        }

        /// <summary>The same fight with the mace in two places, each against the same opponent: alive, the Giant bends as much as the others, for his size.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator Giant_BendsLikeTheOthers_StrikingAndStruck()
        {
            yield return Begin("RUE");
            Assert.IsTrue(Find((x, z, y) => Stands(x, z, y, 2f), out var a));
            Assert.IsTrue(Find((x, z, y) => Stands(x, z, y, 2f) && (new Vector2(x, z) - new Vector2(a.x, a.z)).magnitude > 7f, out var b));
            for (int i = 0; i < 4; i++) _world.Players[i].Kit.SetWeapon(Weapon("WEAPON_HEAVY"));
            _world.Players[0].Kit.SetMorph(MorphCatalog.Get(MorphKind.Giant));
            for (int f = 0; f < 90; f++) yield return null;
            var low = new[] { 9f, 9f }; var kept = new[] { "", "" }; int seen = 0, struck = 0;
            for (int f = 0; f < 1200; f++)
            {
                int t = f % 100;
                if (t == 0) Place(a, b, a + Vector3.right * 1.6f, b + Vector3.right * 1.6f);
                for (int i = 0; i < 4; i++)
                {
                    _hands[i].Aim = i < 2 ? Vector2.right : Vector2.left; _hands[i].Move = f / 100 % 2 == 1 && t % 40 < 20 ? _hands[i].Aim : Vector2.zero;
                    _hands[i].Strike = t % 20 == 5 && (i < 2 || f / 100 % 3 != 0);
                }
                yield return null;
                if (t < 20) continue; // up again
                for (int i = 0; i < 2; i++)
                {
                    var p = _world.Players[i]; if (p.State != PlayerLifeState.Alive) continue;
                    seen++; if (p.Health < p.Tuning.maxHealth) struck++;
                    var agent = AgentOf(i); float head = Above(agent, "Head") / agent.transform.localScale.x;
                    if (head >= low[i]) continue;
                    low[i] = head; kept[i] = $"image {f}, {p.Action}"; if (head < 0.6f) Save("geant-masse-" + i, agent.transform.position + Vector3.up, 4f);
                }
            }
            Debug.Log($"[V8] masse, tete la plus basse pour sa taille : geant {low[0]:0.00} ({kept[0]}), normal {low[1]:0.00} ({kept[1]}), {seen} controles dont {struck} blesses");
            Assert.Greater(struck, 50); Assert.Greater(low[0], low[1] - 0.08f);
        }

        // ---- 4. the disc out of the hand ----

        [UnityTest, Timeout(300000)]
        public IEnumerator Disc_OutOfTheHand_TheArmsAreFree_UntilItIsBack()
        {
            yield return Begin("RUE");
            Vector2 way = default; // room to run, and a free way for the disc
            Assert.IsTrue(Find((x, z, y) =>
            {
                if (!Stands(x, z, y, 2.2f)) return false;
                foreach (var d in new[] { Vector2.right, Vector2.left, Vector2.up, Vector2.down })
                    if (Enumerable.Range(1, 14).All(k => Stands(x + d.x * k * 0.5f, z + d.y * k * 0.5f, y, 0.4f))) { way = d; return true; }
                return false;
            }, out var at));
            for (int i = 0; i < 4; i++) _world.Players[i].Kit.SetWeapon(Weapon("WEAPON_DISC"));
            Place(at, at + Vector3.forward * 40f, at + Vector3.forward * 42f, at + Vector3.forward * 44f);
            _hands[0].Aim = way;
            for (int f = 0; f < 60; f++) yield return null;
            var agent = AgentOf(0); var motion = agent.GetComponentInChildren<HeroMotion>(); string held = motion.GuardShown;
            Save("disque-1-en-main", at + Vector3.up, 5f);
            _hands[0].Strike = true;
            int bareRest = 0, bareRun = 0, rest = 0, run = 0; bool restSaved = false, runSaved = false, wasOut = false; int back = -1; string held1 = "";
            for (int f = 0; f < 600 && back < 40; f++)
            {
                bool flying = _world.DiscOf(0) != null; wasOut |= flying;
                _hands[0].Move = flying && f / 20 % 2 == 1 ? new Vector2(-way.y, way.x) * (f / 40 % 2 == 0 ? 1f : -1f) : Vector2.zero;
                yield return null;
                if (wasOut && _world.DiscOf(0) == null) { back++; continue; }
                if (!wasOut || f < 45) continue;
                bool bare = motion.GuardShown != held; var disc = _world.DiscOf(0);
                if (!bare) held1 += $" {f}:{disc.Phase}";
                if (disc.Phase != DiscPhase.Planted || f < 75) continue; // the end of the throw, and the hand that goes to meet the disc
                var v = _world.Players[0].MoveVelocity; bool runs = new Vector2(v.x, v.z).magnitude > 2f;
                if (runs) { run++; if (bare) bareRun++; if (!runSaved && f % 20 == 14) { runSaved = true; Save("disque-3-course", agent.transform.position + Vector3.up, 5f); } }
                else { rest++; if (bare) bareRest++; if (!restSaved && f % 20 == 18) { restSaved = true; Save("disque-2-repos", agent.transform.position + Vector3.up, 5f); } }
            }
            Save("disque-4-revenu", agent.transform.position + Vector3.up, 5f);
            Debug.Log($"[V8] disque : repos libre {bareRest}/{rest}, course libre {bareRun}/{run}, revenu {back}, tenue pendant qu'il est dehors :{held1}");
            Assert.IsTrue(wasOut, "the disc was thrown"); Assert.Greater(rest + run, 10);
            Assert.AreEqual(rest + run, bareRest + bareRun, "free arms as long as it is out");
            Assert.AreEqual(held, motion.GuardShown, "the hold of the disc is back with it");
        }

        // ---- 5. the parry that dazes ----

        [UnityTest, Timeout(300000)]
        public IEnumerator Parry_TheOneWhoStruck_IsSeenDazed()
        {
            yield return Begin("RUE");
            Assert.IsTrue(Find((x, z, y) => Stands(x, z, y, 2.5f), out var at));
            for (int i = 0; i < 4; i++) _world.Players[i].Kit.SetWeapon(Weapon("WEAPON_LIGHT"));
            Place(at + Vector3.left * 0.75f, at + Vector3.right * 0.75f, at + Vector3.forward * 40f, at + Vector3.forward * 42f);
            _hands[0].Aim = Vector2.right; _hands[1].Aim = Vector2.left;
            for (int f = 0; f < 60; f++) yield return null;
            _hands[0].Strike = true; _hands[1].Parry = true;
            int dazed = 0, shown = 0, longest = 0;
            for (int f = 0; f < 120; f++)
            {
                yield return null;
                if (!_world.Players[0].IsStunned) continue;
                dazed++; longest = dazed;
                var stars = AgentOf(0).GetComponentsInChildren<MeshRenderer>().Count(r => r.name.StartsWith("Star"));
                if (stars == 4) shown++;
                if (dazed == 3 || dazed == 14 || dazed == 26) { Save($"parade-{dazed:00}"); Save($"parade-{dazed:00}-proche", at + Vector3.up, 4f); }
            }
            Debug.Log($"[V8] parade : etourdi {dazed} images, etoiles {shown}");
            Assert.Greater(dazed, 25, "about 0.6 s"); Assert.GreaterOrEqual(shown, dazed - 2, "the stars turn as long as he is dazed");
            for (int f = 0; f < 30; f++) yield return null;
            Assert.IsFalse(AgentOf(0).GetComponentsInChildren<MeshRenderer>().Any(r => r.name.StartsWith("Star")), "and go with it");
        }

        // ---- 6. the Tornado that rebounds ----

        [UnityTest, Timeout(300000)]
        public IEnumerator Tornado_WithRicochet_TurnsBackOnTheMap()
        {
            yield return Begin("RUE");
            Assert.IsTrue(CanapRena.Core.Augmentations.AugmentationRegistry.Discover().TryGet("AUG_PROJ_BOUNCE", out var card));
            // a place with a wall 3 m in front of it
            Vector2 way = default;
            Assert.IsTrue(Find((x, z, y) =>
            {
                if (!Stands(x, z, y, 1f)) return false;
                foreach (var d in new[] { Vector2.right, Vector2.left, Vector2.up, Vector2.down })
                {
                    bool free = true; for (float s = 0.5f; s <= 2.5f && free; s += 0.5f) free = Stands(x + d.x * s, z + d.y * s, y, 0.6f);
                    if (free && _terrain.IsBlockedAt(x + d.x * 4f, z + d.y * 4f, y + 0.1f, y + 1.5f, out _)) { way = d; return true; }
                }
                return false;
            }, out var at), "a wall to throw it at");
            var kit = _world.Players[0].Kit; kit.SetSpell(0, Spell("SPELL_TORNADO"));
            Assert.IsTrue(kit.Place(card, CanapRena.Core.Augmentations.Carrier.Spell1));
            Place(at, at + Vector3.forward * 40f, at + Vector3.forward * 42f, at + Vector3.forward * 44f);
            _hands[0].Aim = way;
            for (int f = 0; f < 40; f++) yield return null;
            _hands[0].Spell = true;
            Vector3 first = default; int turns = 0, n = 0; Vector3 before = default;
            for (int f = 0; f < 300; f++)
            {
                yield return null;
                if (_world.Tornadoes.Count == 0) { if (n > 0) break; continue; }
                var t = _world.Tornadoes[0]; if (n++ == 0) first = before = t.Direction;
                if (Vector3.Dot(before, t.Direction) < 0.5f) { turns++; Save($"tornade-rebond-{turns}"); }
                before = t.Direction;
                if (n % 12 == 0) Save($"tornade-{n:000}");
            }
            Debug.Log($"[V8] tornade : {n} images, {turns} rebonds");
            Assert.Greater(turns, 0, "it comes back from the wall");
        }

        // ---- 8. the logo ----

        [UnityTest, Timeout(300000)]
        public IEnumerator Logo_HasItsIceFireAndLightning_AtTheLaunchAndOnTheTitle()
        {
            AudioListener.volume = 0f; CanapRena.UI.ScreenCut.Skip = true; BootMenu.ResetIntro();
            bool flashes = GameOptions.ReducedFlashes; GameOptions.ReducedFlashes = false;
            var kb = InputSystem.AddDevice<Keyboard>();
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_Project/Scenes/Boot.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#endif
            for (int i = 0; i < 5; i++) yield return null;
            var menu = Object.FindAnyObjectByType<BootMenu>();
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (c.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = Camera.main; c.planeDistance = Camera.main.nearClipPlane + 0.5f;
            }
            Time.captureFramerate = 60;
            foreach (string page in new[] { "lancement", "titre" })
            {
                if (page == "titre") { Press(kb.enterKey); yield return null; Release(kb.enterKey); for (int f = 0; f < 60; f++) yield return null; Assert.AreEqual(BootMenu.Page.Title, menu.Current); }
                var names = new[] { "glace", "flamme", "electricite" };
                for (int k = 0; k < 3; k++)
                {
                    float at = 0.9f + 3f * (k + 3); int most = 0;
                    foreach (float after in new[] { 0.06f, 0.16f, 0.28f })
                    {
                        menu.Logo.SeekTo(at + after); Canvas.ForceUpdateCanvases(); most = Mathf.Max(most, menu.Logo.Sparks.Points);
                        Save($"logo-{page}-{names[k]}-{after * 100:00}", default, 1f, 1920, 1080);
                    }
                    Assert.Greater(most, 250, $"{names[k]}, {page}: more than the blade comes out of the cut");
                    menu.Logo.SeekTo(at + 2f); Canvas.ForceUpdateCanvases(); Assert.AreEqual(0, menu.Logo.Sparks.Points, "calm between two changes");
                }
            }
            GameOptions.ReducedFlashes = flashes;
        }
    }
}
