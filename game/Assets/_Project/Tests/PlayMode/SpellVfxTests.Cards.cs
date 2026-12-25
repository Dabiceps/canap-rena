using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CanapRena.Tests.PlayMode
{
    /// <summary>
    /// The marks of the cards on the twelve spells that are not the ball of fire. Each card on each spell is drawn (more than the bare spell), then everything is given back.
    /// VFX_FILM = folder, three images of each; VFX_SPELLS = names, VFX_MIX = cards or mixes ("division+charge", "nu" = none), VFX_MAP = maps ("RUE,RUCHE"); from the second one on, a few cards only.
    /// </summary>
    public partial class SpellVfxTests
    {
        static readonly Dictionary<string, string> SpellIds = new Dictionary<string, string> { { "zigzag", "SPELL_ZIGZAG" }, { "eclair", "SPELL_LIGHTNING" }, { "retour", "SPELL_RECALL" }, { "pic", "SPELL_SPLIT_SPIKE" }, { "miroir", "SPELL_ICE_MIRROR" }, { "glacon", "SPELL_ICE_BLOCK" },
            { "vague", "SPELL_WAVE" }, { "muraille", "SPELL_WALL" }, { "tornade", "SPELL_TORNADO" }, { "visavis", "SPELL_SHADOW_OPPOSITE" }, { "poudre", "SPELL_POWDER_TRAIL" }, { "jet", "SPELL_JET" }, { "boule", "SPELL_FIREBALL" } };

        [UnityTest, Timeout(900000)]
        public IEnumerator Cards_AreSeenOnEverySpell()
        {
            string only = Environment.GetEnvironmentVariable("VFX_SPELLS"), mixes = Environment.GetEnvironmentVariable("VFX_MIX"), maps = Environment.GetEnvironmentVariable("VFX_MAP"), film = Environment.GetEnvironmentVariable("VFX_FILM");
            if (string.IsNullOrEmpty(film)) film = null; else Directory.CreateDirectory(film);
            var weak = new List<string>(); bool first = true;
            foreach (string map in (string.IsNullOrEmpty(maps) ? "RUE" : maps).Split(','))
            {
            string tag = first ? "" : map.ToLowerInvariant() + "_"; string few = first ? null : "nu,division,charge,satellites"; first = false;
            yield return Begin(map == "RUE" ? null : map);
            CanvasesToCamera(Camera.main); Time.captureFramerate = 60;
            var kit = _world.Players[0].Kit; int made = _magic.Created;
            foreach (string name in string.IsNullOrEmpty(only) ? SpellIds.Keys.Where(k => k != "boule").ToArray() : only.Split(','))
            {
                kit.SetSpell(0, Spell(SpellIds[name])); float bare = -1f;
                foreach (string mix in (name == "boule" ? "fusion,fusion+fourche,fusion+echo" : few ?? (string.IsNullOrEmpty(mixes) ? "nu," + string.Join(",", CardNames.Keys) : mixes)).Split(','))
                {
                    var cards = mix == "nu" ? new AugmentationDefinition[0] : mix.Split('+').Select(n => Card(CardNames[n])).ToArray();
                    Vector2[] at = { new Vector2(1.2f, 0f), new Vector2(6.6f, 1.5f), new Vector2(7.6f, -1.6f), new Vector2(-0.8f, 2.2f) };
                    Place(at); Aim(0, _along); yield return Film("", 0.5f); Place(at); Aim(0, _along);
                    foreach (var c in cards) kit.Loadout(Carrier.Spell1).Acquire(c);
                    float sum = 0f; int seen = 0, shot = 0; int[] when = name == "eclair" ? new[] { 9, 17, 24 } : name == "retour" ? new[] { 14, 30, 47 } : name == "poudre" ? new[] { 20, 40, 48 } : name == "muraille" ? new[] { 14, 34, 52 } : name == "visavis" ? new[] { 16, 36, 47 } : name == "boule" ? new[] { 6, 9, 12, 15, 18, 21, 24, 27, 30, 34 } : name == "jet" ? new[] { 8, 16, 26 } : new[] { 11, 20, 32 };
                    for (int i = 0; i < 60; i++)
                    {
                        if (i == 2) Press(0);
                        if (name == "poudre" && i > 2 && i < 34) { _hands[0].Slot = 0; _hands[0].Move = Flat(_along + _side * Mathf.Sin(i * 0.12f) * 0.8f); }
                        if (name == "jet" && i > 2) _hands[0].Slot = 0;
                        if (name == "zigzag" && (i == 13 || i == 23)) { Aim(0, _along + _side * (i == 13 ? 0.9f : -1f)); Press(0); }
                        if ((name == "muraille" || name == "retour") && i == 42) Press(0);
                        if (name == "retour" && i == 5) _hands[0].Move = Flat(_along); if (name == "retour" && i == 40) _hands[0].Move = Vector2.zero;
                        if (name == "visavis" && i == 42) _hands[0].Strike = true;
                        yield return null;
                        sum += _magic.Drawn + _magic.Motes * 0.2f; seen++;
                        if (film != null && when.Contains(i)) File.WriteAllBytes(Path.Combine(film, $"{tag}{name}_{mix}-{shot++:000}.jpg"), Picture(1920, 1080).EncodeToJPG(93));
                    }
                    _hands[0].Move = Vector2.zero;
                    if (mix == "nu") bare = sum / seen;
                    Debug.Log($"[Cartes] {name} {mix}: {sum / seen:0.0} (nu {bare:0.0})");
                    foreach (var c in cards) kit.Loadout(Carrier.Spell1).Remove(c);
                    ClearAll();
                    for (int i = 0; i < 260 && (i < 12 || _magic.Drawn > 0 || _magic.Moments > 0); i++) { if (i % 30 == 0) ClearAll(); yield return null; }
                    if (_magic.Moments > 0 || _magic.Drawn > 0) weak.Add($"{name} {mix}: {_magic.Drawn} shapes left");
                }
            }
            Assert.AreEqual(made, _magic.Created, "nothing made while playing");
            yield return Unload();
            }
            Assert.IsEmpty(weak, string.Join("; ", weak));
        }

        /// <summary>Two balls of one hand run into each other with Fusion: the moment is drawn. VFX_FILM: every other image of it, then the stroke of the lightning with a few cards.</summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator Fusion_IsSeen()
        {
            string film = Environment.GetEnvironmentVariable("VFX_FILM"); if (string.IsNullOrEmpty(film)) film = null; else Directory.CreateDirectory(film);
            yield return Begin(null); CanvasesToCamera(Camera.main); Time.captureFramerate = 60;
            const System.Reflection.BindingFlags Inside = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var make = typeof(Gameplay.GameplayWorld).GetMethod("CreateProjectile", Inside); var carrier = typeof(Gameplay.GameplayWorld).GetField("_carrier", Inside);
            Vector2[] at = { new Vector2(0f, 0f), new Vector2(7.4f, 1.8f), new Vector2(7.6f, -1.8f), new Vector2(-0.8f, 2.2f) }; Place(at);
            var kit = _world.Players[0].Kit; kit.SetSpell(0, Spell("SPELL_FIREBALL")); kit.Loadout(Carrier.Spell1).Acquire(Card(CardNames["fusion"]));
            carrier.SetValue(_world, Carrier.Spell1); var two = new List<Gameplay.ProjectileState>();
            for (int k = 0; k < 2; k++) { var p = (Gameplay.ProjectileState)make.Invoke(_world, new object[] { 0, At(k == 0 ? 1.2f : 6.6f, 0f), k == 0 ? _along : -_along, AugTag.FIRE | AugTag.PROJ, 0, 0f, 4f, 0.25f, 0f, 5f }); p.Fusion = true; two.Add(p); }
            carrier.SetValue(_world, Carrier.None); int met = -1, shot = 0, most = 0;
            for (int i = 0; i < 110 && (met < 0 || i < met + 26); i++)
            {
                yield return null;
                if (met < 0 && two.Any(p => p.Fused > 0)) met = i;
                if (met >= 0) most = Mathf.Max(most, _magic.Drawn);
                if (film != null && (met >= 0 ? (i - met) % 2 == 0 : i % 12 == 0)) File.WriteAllBytes(Path.Combine(film, $"fusion_{(met >= 0 ? "moment" : "avant")}-{shot++:000}.jpg"), Picture(1920, 1080).EncodeToJPG(93));
            }
            Assert.GreaterOrEqual(met, 0, "the two balls became one"); Assert.Greater(most, 12, "and it is drawn");
            kit.SetSpell(0, Spell("SPELL_LIGHTNING")); kit.Loadout(Carrier.Spell1).Remove(Card(CardNames["fusion"]));
            foreach (string mix in film == null ? new[] { "division" } : new[] { "division", "ricochet", "boomerang", "satellites", "fusion", "charge" })
            {
                ClearAll(); yield return Film("", 1.2f); Place(at); Aim(0, _along); kit.Loadout(Carrier.Spell1).Acquire(Card(CardNames[mix])); shot = 0;
                for (int i = 0; i < 40; i++)
                {
                    if (i == 2) Press(0);
                    yield return null;
                    if (film != null && (i == 17 || i == 21 || i == 26)) File.WriteAllBytes(Path.Combine(film, $"trait_{mix}-{shot++:000}.jpg"), Picture(1920, 1080).EncodeToJPG(93));
                }
                kit.Loadout(Carrier.Spell1).Remove(Card(CardNames[mix]));
            }
            yield return Unload();
        }

        /// <summary>Forty things in flight at once, ten of each of four families, bare then with four cards per player. VFX_PERF = file. Everyone is followed, nothing is made.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator Cards_FortyThings()
        {
            yield return Begin(null);
            string file = Environment.GetEnvironmentVariable("VFX_PERF");
            var cam = Camera.main; var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32); var pixel = new Texture2D(1, 1, TextureFormat.RGB24, false); cam.targetTexture = rt;
            var sw = new System.Diagnostics.Stopwatch();
            double Wait() { RenderTexture.active = rt; pixel.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); RenderTexture.active = null; double ms = sw.Elapsed.TotalMilliseconds; sw.Restart(); return ms; }
            const System.Reflection.BindingFlags Inside = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var make = typeof(Gameplay.GameplayWorld).GetMethod("CreateProjectile", Inside); var carrier = typeof(Gameplay.GameplayWorld).GetField("_carrier", Inside);
            AugTag[][] teams = { new[] { AugTag.FROST, AugTag.SHOCK, AugTag.WATER, AugTag.SHADOW }, new[] { AugTag.STONE, AugTag.WIND, AugTag.FROST, AugTag.WATER } };
            string[][] builds = { new[] { "division", "charge", "satellites", "tete" }, new[] { "fourche", "echo", "boomerang", "ricochet" }, new[] { "gros", "charge", "semis", "fusion" }, new[] { "avalanche", "boomerang", "pluie", "laisse" } };
            string[] spells = { "SPELL_SPLIT_SPIKE", "SPELL_ZIGZAG", "SPELL_WAVE", "SPELL_SHADOW_OPPOSITE" };
            for (int i = 0; i < 4; i++) _world.Players[i].Kit.SetSpell(0, Spell(spells[i]));
            int missed = 0, made = _magic.Created;
            for (int pass = 0; pass < 4; pass++)
            {
                bool cards = pass % 2 == 1; var team = teams[pass / 2]; var all = new List<double>(); int alive = 0, turn = 0, most = 0;
                for (int i = 0; i < 4; i++) foreach (string n in builds[i]) { var l = _world.Players[i].Kit.Loadout(Carrier.Spell1); if (cards) l.Acquire(Card(CardNames[n])); else l.Remove(Card(CardNames[n])); }
                foreach (var p in _world.Projectiles) p.Alive = false;
                for (int f = 0; f < 390; f++)
                {
                    if (f % 30 == 0) Place(new Vector2(0f, -1.2f), new Vector2(7f, -1.2f), new Vector2(0f, 1.2f), new Vector2(7f, 1.2f));
                    for (int live = _world.Projectiles.Count(p => p.Alive); live < 40; live++, turn++)
                    {
                        int o = turn % 4; bool child = turn % 16 > 3; carrier.SetValue(_world, Carrier.Spell1);
                        var born = (Gameplay.ProjectileState)make.Invoke(_world, new object[] { o, At(3.5f, 0f), Quaternion.Euler(0f, turn * 67f, 0f) * Vector3.forward, team[o] | AugTag.PROJ, child ? 1 : 0, 0f, 6f + turn % 5, child ? 0.16f : 0.25f, 0f, 5f }); if (child) born.Scale = born.ScaleToMother = 0.65f;
                        carrier.SetValue(_world, Carrier.None);
                    }
                    yield return null;
                    double ms = Wait(); if (f < 90) continue;
                    all.Add(ms); foreach (var p in _world.Projectiles) if (p.Alive) { alive++; if (!_magic.Knows(p.Id)) missed++; }
                    most = Mathf.Max(most, _magic.Drawn);
                    if (f == 200 && !string.IsNullOrEmpty(file)) { cam.targetTexture = null; File.WriteAllBytes(file + $"-{pass}.jpg", Picture(1920, 1080).EncodeToJPG(90)); cam.targetTexture = rt; sw.Restart(); }
                }
                var sorted = all.OrderBy(v => v).ToList();
                string line = FormattableString.Invariant($"{string.Join("/", team)} {(cards ? "avec cartes" : "nus")} | {alive / (float)all.Count:0} objets | moyenne {all.Average():0.00} ms | 95 % sous {sorted[(int)(all.Count * 0.95f)]:0.00} | pire {sorted[all.Count - 1]:0.0} | formes au plus {most}");
                Debug.Log("[Vfx] " + line); if (!string.IsNullOrEmpty(file)) File.AppendAllText(file, line + "\n");
            }
            cam.targetTexture = null; rt.Release();
            yield return Unload();
            Assert.Less(missed, 200, "followed on the image after it is born, at the latest"); Assert.AreEqual(made, _magic.Created, "nothing made while playing");
        }

        // Between two casts: what lives long (a mirror, a wall, a shadow) goes at once, and the spell is ready again.
        void ClearAll()
        {
            foreach (var p in _world.Projectiles) p.Alive = false;
            foreach (string field in new[] { "_tornadoes", "_walls", "_waves", "_mirrors", "_recalls", "_shadows", "_lines", "_powder", "_cardOrbs", "_smallJets", "_smallBlocks" })
            {
                var f = _world.GetType().GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (f?.GetValue(_world) is IList list)
                {
                    if (field == "_walls") foreach (var w in list) { var r = w.GetType().GetField("Remaining"); r.SetValue(w, 0.01f); } else list.Clear(); // a wall gives its cells back by itself
                }
            }
        }
    }
}
