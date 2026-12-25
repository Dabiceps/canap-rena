using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using CanapRena.AI;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using CanapRena.Match;
using NUnit.Framework;
using Unity.Profiling;
#if UNITY_EDITOR
using UnityEditor.Profiling;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
#endif
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace CanapRena.Tests.PlayMode
{
    /// <summary>
    /// Where the hitches of a real game come from: four bots, kit, cards, spells, rounds, always the same match (fixed seed, fixed step of 1/60 s: the
    /// images are the same however long each one takes). Played twice in the same run: the first one is cold (first use of everything), the second warm.
    /// MATCH_PERF = file (nothing is measured without it). MATCH_SECONDS = length of a match in game time (120). MATCH_MAP = maps of Resources/Maps, with commas between them.
    /// MATCH_TRACE = 1: the profiler is on (times are then a little longer) and each hitch says what it was made of.
    /// MATCH_CARDS = cards each player holds on its three spells, dealt again at each round (0). MATCH_GAMES = matches played in a row (2). MATCH_SHOTS = folder: one image in
    /// MATCH_SHOTS_EVERY (300) is kept, to compare before and after a change (their images are left out of the times).
    /// Cost of an image = scripts, simulation, interface, drawing in 1920 x 1080, then one pixel read back, which waits for the graphics card.
    /// </summary>
    public class MatchPerfTests : MatchTestBase
    {
        const string ScenePath = "Assets/_Project/Scenes/Dev/RueTest.unity";
        const int Seed = 20261224;
        protected override string CaptureFolder => null;
        protected override bool UseKit => true;

        struct Image { public double Ms, Wait; public long Bytes; public int Collections; public string What; public float At; public RoundPhase Phase; }

        string _file;
        bool _trace;
        int _cards, _every;
        string _shots;

        // The same cards every time: the spells of the round, then the cards in the order of a seed, each on the first spell that takes it.
        void Deal(GameplayWorld world, List<SpellDefinition> spells, int round)
        {
            var all = AugmentationRegistry.Discover().All.Where(a => a.transformation && (a.accepts & CarrierMask.Spell) != 0).OrderBy(a => a.id, StringComparer.Ordinal).ToList();
            for (int p = 0; p < 4; p++)
            {
                var kit = world.Players[p].Kit; var draw = new System.Random(Seed + round * 31 + p);
                for (int s = 0; s < 3; s++) { kit.ClearCards(Carriers.Spell(s)); kit.SetSpell(s, spells[(p * 3 + s + round * 5) % spells.Count]); }
                int put = 0; var said = new StringBuilder();
                foreach (var card in all.OrderBy(_ => draw.Next()).ToList())
                {
                    if (put >= _cards) break;
                    for (int s = 0; s < 3; s++) { var on = Carriers.Spell((put + s) % 3); if (kit.Place(card, on)) { put++; said.Append(' ').Append(card.id).Append('@').Append(kit.Spell(Carriers.SpellSlot(on)).id); break; } }
                }
                Say($"  round {round}, joueur {p} :{said}");
            }
        }

        [TearDown]
        public void Forget() { MatchSettings.Reset(); Time.captureFramerate = 0; Time.timeScale = 1f; }

        static object Field(object of, string name) => of.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(of);
        static void SetField(object of, string name, object value) => of.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(of, value);
        void Say(string line) { File.AppendAllText(_file, line + "\n"); Debug.Log("[Perf] " + line); }

        [UnityTest, Timeout(900000)]
        public IEnumerator FourBots_SameMatch_ColdThenWarm()
        {
            _file = Environment.GetEnvironmentVariable("MATCH_PERF");
            if (string.IsNullOrEmpty(_file)) yield break;
            _trace = Environment.GetEnvironmentVariable("MATCH_TRACE") == "1";
            if (!float.TryParse(Environment.GetEnvironmentVariable("MATCH_SECONDS"), out float seconds)) seconds = 120f;
            string map = Environment.GetEnvironmentVariable("MATCH_MAP") ?? "RUE";
            AudioListener.volume = 0f;
            Say($"{SystemInfo.graphicsDeviceName} | {SystemInfo.processorType} | {SystemInfo.graphicsDeviceType} | {map} | {seconds} s{(_trace ? " | trace" : "")}");
            InputSystem.AddDevice<Keyboard>();
            int.TryParse(Environment.GetEnvironmentVariable("MATCH_CARDS"), out _cards);
            if (!int.TryParse(Environment.GetEnvironmentVariable("MATCH_GAMES"), out int games)) games = 2;
            _shots = Environment.GetEnvironmentVariable("MATCH_SHOTS");
            if (!int.TryParse(Environment.GetEnvironmentVariable("MATCH_SHOTS_EVERY"), out _every)) _every = 300;
            Say($"{_cards} cartes par joueur en plus de celles du tirage");
            for (int g = 1; g <= games; g++) foreach (string m in map.Split(',')) yield return Play(m, seconds, (g == 1 ? "1re partie " : g + "e partie ") + m);
        }

        IEnumerator Play(string map, float seconds, string label)
        {
            MatchSettings.MapId = map; MatchSettings.BotCount = 3; MatchSettings.KitEnabled = true;
            UnityEngine.Random.InitState(Seed);
            Time.captureFramerate = 60;
            var kb = Keyboard.current;
#if UNITY_EDITOR
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            for (int i = 0; i < 5; i++) yield return null;
            var host = Object.FindFirstObjectByType<MatchHost>();
            SetField(host, "matchSeed", Seed); // a real game draws its own: the same one here, for the bots, the cards and the law
            var calm = Object.Instantiate((RoundTuning)Field(host.Round, "_tuning")); calm.draftTimeout = 1f; SetField(host.Round, "_tuning", calm); // nobody is there to choose: the time goes to the fights
            typeof(MatchHost).GetMethod("ConfigureDraft", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(host, null);
            Press(kb.enterKey); yield return null; Release(kb.enterKey); yield return null; yield return null;

            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32); var pixel = new Texture2D(1, 1, TextureFormat.RGB24, false);
            var cam = Camera.main; cam.targetTexture = rt;
            void Flush() { RenderTexture.active = rt; pixel.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); RenderTexture.active = null; }
            for (int i = 0; i < 20; i++) { yield return null; Flush(); }

            var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            var draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            var passes = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            var images = new List<Image>((int)(seconds * 60) + 60);
            var said = new StringBuilder();
            GameplayWorldHost world = null;
            void OnPlay(GameplayEvent e) { if (e.Kind != GameplayEventKind.StatusApplied && said.Length < 160) said.Append(e.Kind).Append(e.Tags != 0 ? "(" + e.Tags + ") " : " "); }
            void OnRound(RoundEvent e) { said.Append('#').Append(e.Kind).Append(' '); }
            host.RoundEventRaised += OnRound;
            var spells = KitCatalog.DraftSpells().ToList();
            Assert.Greater(spells.Count, 7);

            Press(kb.enterKey); yield return null; Release(kb.enterKey);
#if UNITY_EDITOR
            if (_trace) { ProfilerDriver.ClearAllFrames(); ProfilerDriver.profileEditor = false; ProfilerDriver.enabled = true; UnityEngine.Profiling.Profiler.enabled = true; }
            int traced = -1;
#endif
            var sums = new Dictionary<string, (double ms, long bytes)>(); int summed = 0;
            _slow.Clear(); _slowCount = 0; _whole.Clear(); _wholeSlow.Clear();
            bool dark = Environment.GetEnvironmentVariable("MATCH_DARK") == "1"; // without the point lights: what they cost
            Light[] lamps = null;
            bool taken = false; var last = (RoundPhase)(-1); float start = Time.time; long drawSum = 0, passSum = 0, drawMost = 0; int fights = 0;
            // what the spells ask for in the images with the most draws
            int crowded = 0; int[] asked = null; string[] looks = null; object pool = null;
            void Census()
            {
                if (pool == null)
                {
                    var director = Object.FindFirstObjectByType<CanapRena.Presentation.PresentationDirector>(); if (director == null) return;
                    pool = Field(((CanapRena.Presentation.PlaceholderView)Field(director, "_placeholders")).Magie, "_pool"); looks = Enum.GetNames(pool.GetType().Assembly.GetType("CanapRena.Presentation.Look")); asked = new int[looks.Length];
                }
                var used = (int[])Field(pool, "_used"); crowded++;
                for (int k = 0; k < used.Length; k++) asked[k] += used[k];
            }
            // MATCH_TWICE = 1: the same image drawn again with every spell shape sent alone, then sent together: not one pixel may change
            bool twice = Environment.GetEnvironmentVariable("MATCH_TWICE") == "1"; int compared = 0, most = 0, off = 0; int[] seen = null;
            void Twice()
            {
                if (pool == null) { Census(); if (pool == null) return; }
                var used = (int[])Field(pool, "_used"); if (used.Sum() < 3) return;
                seen ??= new int[used.Length]; for (int k = 0; k < used.Length; k++) seen[k] = Math.Max(seen[k], used[k]);
                var materials = (Material[])Field(pool, "_materials");
                Color32[] Shot(bool together)
                {
                    foreach (var m in materials) m.enableInstancing = together;
                    cam.Render(); var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                    RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); RenderTexture.active = null;
                    var got = tex.GetPixels32(); Object.Destroy(tex); return got;
                }
                var alone = Shot(false); var grouped = Shot(true); int worst = 0, count = 0;
                for (int i = 0; i < alone.Length; i++) { int d = Math.Max(Math.Abs(alone[i].r - grouped[i].r), Math.Max(Math.Abs(alone[i].g - grouped[i].g), Math.Abs(alone[i].b - grouped[i].b))); if (d > worst) worst = d; if (d > 2) count++; }
                compared++; most = Math.Max(most, worst); off = Math.Max(off, count);
                if (count > 0 && !string.IsNullOrEmpty(_shots)) { Say($"    image {images.Count} : ecart {worst}, {count} pixels"); foreach (bool t in new[] { false, true }) { Shot(t); Keep(rt, Path.Combine(_shots, $"{map}-{images.Count:00000}-{(t ? "ensemble" : "seul")}.png")); } }
            }
            int collections = GC.CollectionCount(0);
            var sw = System.Diagnostics.Stopwatch.StartNew();
            while (Time.time - start < seconds && (host.Round == null || host.Round.Phase != RoundPhase.MatchEnd))
            {
                yield return null;
                if (dark) { if (lamps == null || images.Count % 120 == 0) lamps = Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(l => l.type == LightType.Point).ToArray(); foreach (var l in lamps) if (l != null) l.enabled = false; }
                double script = sw.Elapsed.TotalMilliseconds;
                Flush();
                double ms = sw.Elapsed.TotalMilliseconds;
                int c = GC.CollectionCount(0);
                var phase = host.Round != null ? host.Round.Phase : RoundPhase.Idle;
                images.Add(new Image { Ms = ms, Wait = ms - script, Bytes = gc.LastValue, Collections = c - collections, What = said.ToString(), At = Time.time - start, Phase = phase });
                collections = c; said.Clear();
                if (phase == RoundPhase.Active || phase == RoundPhase.SuddenDeath) { fights++; drawSum += draws.LastValue; passSum += passes.LastValue; drawMost = Math.Max(drawMost, draws.LastValue); if (draws.LastValue > 600) Census(); }
#if UNITY_EDITOR
                if (_trace) traced = Look(traced, images, sums, ref summed);
#endif
                if (world == null && GameplayWorldHost.Instance != null && GameplayWorldHost.Instance.World.Players.Count == 4) { world = GameplayWorldHost.Instance; world.GameplayEventRaised += OnPlay; }
                if (!taken && world != null)
                {   // the player of the keyboard is a bot too
                    var agent = Object.FindObjectsByType<PlayerAgent>(FindObjectsSortMode.None).FirstOrDefault(a => a.Simulation == world.World.Players[0]);
                    if (agent != null && host.Round.Phase != RoundPhase.Idle)
                    {
                        var bot = agent.gameObject.AddComponent<BotCommandSource>(); bot.Configure(Seed + 5);
                        SetField(agent, "commandSource", bot);
                        host.Round.SetDraftManual(agent.Simulation.Id, false);
                        taken = true;
                    }
                }
                var hud = (CanapRena.UI.MatchHud)Field(host, "_hud");
                if (hud != null && hud.LawPanelVisible) hud.DismissLaw(); // it waits in real seconds, which would change the match
                if (phase != last)
                {
                    last = phase;
                    foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                        if (canvas.isRootCanvas && canvas.renderMode == RenderMode.ScreenSpaceOverlay) { canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = cam.nearClipPlane + 0.5f; }
                    if (phase == RoundPhase.Active && _cards > 0) Deal(world.World, spells, host.Round.RoundNumber);
                    else if (phase == RoundPhase.Active) // three spells each from the first round: all of them are seen
                        for (int p = 0; p < 4; p++) for (int s = 0; s < 3; s++) if (!world.World.Players[p].Kit.HasSpell(s)) world.World.Players[p].Kit.SetSpell(s, spells[(p * 3 + s + host.Round.RoundNumber) % spells.Count]);
                }
                if (!string.IsNullOrEmpty(_shots) && images.Count % _every == 0) Keep(rt, Path.Combine(_shots, $"{map}-{label.Substring(0, 1)}-{images.Count:00000}.png"));
                if (twice && images.Count % 45 == 0) Twice();
                sw.Restart();
            }
            if (compared > 0) Say($"  {compared} images dessinees deux fois : plus grand ecart {most} sur 255, {off} pixels au plus ; formes vues : " + string.Join(", ", Enumerable.Range(0, seen.Length).Where(k => seen[k] > 0).Select(k => looks[k] + " " + seen[k])));
#if UNITY_EDITOR
            if (_trace) { UnityEngine.Profiling.Profiler.enabled = false; ProfilerDriver.enabled = false; }
#endif
            Report(label, images, fights == 0 ? 0 : drawSum / fights, drawMost, fights == 0 ? 0 : passSum / fights);
            if (summed > 0)
            {
                Say($"  moyenne de {summed} images de combat, temps propre :");
                foreach (var s in sums.OrderByDescending(v => v.Value.ms).Take(40)) Say(FormattableString.Invariant($"    {s.Value.ms / summed,7:0.000} ms {s.Value.bytes / summed,7} o  {s.Key}"));
                Say("  allocations :");
                foreach (var s in sums.Where(v => v.Value.bytes > 0).OrderByDescending(v => v.Value.bytes).Take(20)) Say(FormattableString.Invariant($"    {s.Value.bytes / summed,7} o  {s.Key}"));
            }
            if (crowded > 0) Say($"  {crowded} images de plus de 600 dessins, formes des sorts : " + string.Join(", ", Enumerable.Range(0, asked.Length).Where(k => asked[k] >= crowded).OrderByDescending(k => asked[k]).Select(k => looks[k] + " " + asked[k] / crowded)));
            if (_slowCount > 0)
            {
                Say($"  moyenne des {_slowCount} images de combat de plus de {SlowMs} ms, temps propre :");
                foreach (var s in _slow.OrderByDescending(v => v.Value).Take(30)) Say(FormattableString.Invariant($"    {s.Value / _slowCount,7:0.000} ms  {s.Key}"));
            }
            if (summed > 0)
            {
                Say("  postes entiers (avec ce qu'ils appellent) : moyenne, puis images lentes :");
                foreach (var s in _whole.OrderByDescending(v => v.Value).Take(32)) { _wholeSlow.TryGetValue(s.Key, out double w); Say(FormattableString.Invariant($"    {s.Value / summed,7:0.000} ms {w / Math.Max(1, _slowCount),7:0.000} ms  {s.Key}")); }
            }
            gc.Dispose(); draws.Dispose(); passes.Dispose();
            if (world != null) world.GameplayEventRaised -= OnPlay;
            cam.targetTexture = null; rt.Release();
            Time.captureFramerate = 0;
            yield return Unload();
        }

        static void Keep(RenderTexture from, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var tex = new Texture2D(from.width, from.height, TextureFormat.RGB24, false);
            RenderTexture.active = from; tex.ReadPixels(new Rect(0, 0, from.width, from.height), 0, 0); RenderTexture.active = null;
            File.WriteAllBytes(path, tex.EncodeToPNG()); Object.Destroy(tex);
        }

        void Report(string label, List<Image> all, long draws, long drawMost, long passes)
        {
            void Line(string what, List<Image> some)
            {
                if (some.Count == 0) return;
                var ms = some.Select(i => i.Ms).OrderBy(v => v).ToList();
                Say(FormattableString.Invariant($"{label} | {what} | {some.Count} images | moyenne {ms.Average():0.00} ms (attente carte graphique {some.Average(i => i.Wait):0.00}) | mediane {ms[ms.Count / 2]:0.00} | 99 % sous {ms[(int)(ms.Count * 0.99)]:0.00} | 1 % les plus lentes {ms.Skip((int)(ms.Count * 0.99)).Average():0.00} | pire {ms[ms.Count - 1]:0.0} | au-dela de 16,7 ms : {ms.Count(v => v > 16.7)} | au-dela de 33 ms : {ms.Count(v => v > 33.3)} | {some.Average(i => i.Bytes) / 1024:0.0} Ko par image | ramasse-miettes {some.Sum(i => i.Collections)}"));
            }
            Line("tout", all);
            var fight = all.Where(i => i.Phase == RoundPhase.Active || i.Phase == RoundPhase.SuddenDeath).ToList();
            Line("combat", fight);
            Say($"  appels de dessin en combat : {draws} en moyenne, {drawMost} au plus ; changements de materiau {passes}");
            double half = all.Select(i => i.Ms).OrderBy(v => v).ElementAt(all.Count / 2);
            foreach (var i in all.Where(v => v.Ms > Math.Max(half * 2.2, 11)).OrderByDescending(v => v.Ms).Take(15))
                Say(FormattableString.Invariant($"  a-coup {i.Ms,6:0.0} ms (attente {i.Wait:0.0}) a {i.At:0.00} s, {i.Phase}, {i.Bytes / 1024} Ko{(i.Collections > 0 ? ", RAMASSE-MIETTES" : "")} : {i.What}"));
        }

#if UNITY_EDITOR
        // The images the profiler has finished: a hitch is opened, one image in seven is added to the mean.
        const float SlowMs = 9f;
        readonly Dictionary<string, double> _slow = new Dictionary<string, double>(), _whole = new Dictionary<string, double>(), _wholeSlow = new Dictionary<string, double>();
        int _slowCount;

        int Look(int from, List<Image> images, Dictionary<string, (double, long)> sums, ref int summed)
        {
            int to = ProfilerDriver.lastFrameIndex;
            if (to < 0) return from;
            for (int f = Math.Max(from + 1, ProfilerDriver.firstFrameIndex); f <= to; f++)
            {
                float ms;
                using (var raw = ProfilerDriver.GetRawFrameDataView(f, 0)) { if (raw == null || !raw.valid) continue; ms = raw.frameTimeMs; }
                bool fighting = images[images.Count - 1].Phase == RoundPhase.Active || images[images.Count - 1].Phase == RoundPhase.SuddenDeath, hitch = ms > 16f, fight = fighting && f % 7 == 0, slow = fighting && ms > SlowMs + 1.5f;
                if (!hitch && !fight && !slow) continue;
                using var view = ProfilerDriver.GetHierarchyFrameDataView(f, 0, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, HierarchyFrameDataView.columnDontSort, false);
                if (view == null || !view.valid) continue;
                var own = new Dictionary<string, (double ms, long bytes)>();
                var kids = new List<int>(); var entire = new Dictionary<string, double>();
                void Walk(int id, string parent)
                {
                    string name = view.GetItemName(id);
                    if (name.StartsWith("EditorLoop")) return;
                    var mine = new List<int>(); view.GetItemChildren(id, mine);
                    if (fight || slow) { string shortName = name.Substring(name.LastIndexOf(':') + 1).Replace(" [Invoke]", ""); entire.TryGetValue(shortName, out double w); entire[shortName] = w + view.GetItemColumnDataAsFloat(id, HierarchyFrameDataView.columnTotalTime); }
                    double self = view.GetItemColumnDataAsFloat(id, HierarchyFrameDataView.columnSelfTime); long bytes = (long)view.GetItemColumnDataAsFloat(id, HierarchyFrameDataView.columnGcMemory);
                    foreach (int k in mine) bytes -= (long)view.GetItemColumnDataAsFloat(k, HierarchyFrameDataView.columnGcMemory);
                    if (name.StartsWith("Shader.")) { var with = new List<string>(); int shared = view.GetItemMergedSamplesCount(id); for (int n = 0; n < shared; n++) { string about = ""; int parts = view.GetItemMergedSamplesMetadataCount(id, n); for (int q = 0; q < parts; q++) about += view.GetItemMergedSamplesMetadata(id, n, q) + " "; if (about.Length > 1) with.Add(about.Trim()); } if (with.Count > 0) name += " {" + string.Join(" ; ", with) + "}"; }
                    if (name.Contains("PlaymodeTestsController")) name = "TEST";
                    name = name.Replace(" [Invoke]", "");
                    string key = parent + " > " + name;
                    own.TryGetValue(key, out var was); own[key] = (was.ms + self, was.bytes + bytes);
                    foreach (int k in mine) Walk(k, name);
                }
                view.GetItemChildren(view.GetRootItemID(), kids);
                foreach (int k in kids) Walk(k, "");
                ms -= (float)own.Where(o => o.Key.EndsWith("> TEST") || o.Key.StartsWith("TEST >") && !o.Key.EndsWith("ReadbackImage")).Sum(o => o.Value.ms); // what this measure costs is not the game
                hitch = ms > 16f; slow &= ms > SlowMs;
                foreach (var o in entire)
                {
                    if (fight) { _whole.TryGetValue(o.Key, out double w); _whole[o.Key] = w + o.Value; }
                    if (slow) { _wholeSlow.TryGetValue(o.Key, out double w); _wholeSlow[o.Key] = w + o.Value; }
                }
                if (slow) { _slowCount++; foreach (var o in own) { _slow.TryGetValue(o.Key, out double was); _slow[o.Key] = was + o.Value.ms; } }
                if (fight) { summed++; foreach (var o in own) { sums.TryGetValue(o.Key, out var was); sums[o.Key] = (was.Item1 + o.Value.ms, was.Item2 + o.Value.bytes); } }
                if (!hitch) continue;
                var lately = string.Join(" / ", images.Skip(Math.Max(0, images.Count - 3)).Select(i => i.What));
                Say(FormattableString.Invariant($"  TRACE {ms:0.0} ms vers {images[images.Count - 1].At:0.00} s, {images[images.Count - 1].Phase} : {lately}"));
                foreach (var o in own.OrderByDescending(v => v.Value.ms).Take(9)) if (o.Value.ms > 0.4) Say(FormattableString.Invariant($"      {o.Value.ms,7:0.00} ms {o.Value.bytes / 1024,5} Ko  {o.Key}"));
            }
            return to;
        }
#endif
    }
}
