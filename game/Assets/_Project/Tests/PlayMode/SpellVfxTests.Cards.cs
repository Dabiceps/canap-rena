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
    /// VFX_FILM = folder, three images of each; VFX_SPELLS = names, VFX_MIX = cards or mixes ("division+charge", "nu" = none), VFX_MAP = one map.
    /// </summary>
    public partial class SpellVfxTests
    {
        static readonly Dictionary<string, string> SpellIds = new Dictionary<string, string> { { "zigzag", "SPELL_ZIGZAG" }, { "eclair", "SPELL_LIGHTNING" }, { "retour", "SPELL_RECALL" }, { "pic", "SPELL_SPLIT_SPIKE" }, { "miroir", "SPELL_ICE_MIRROR" }, { "glacon", "SPELL_ICE_BLOCK" },
            { "vague", "SPELL_WAVE" }, { "muraille", "SPELL_WALL" }, { "tornade", "SPELL_TORNADO" }, { "visavis", "SPELL_SHADOW_OPPOSITE" }, { "poudre", "SPELL_POWDER_TRAIL" }, { "jet", "SPELL_JET" }, { "boule", "SPELL_FIREBALL" } };

        [UnityTest, Timeout(900000)]
        public IEnumerator Cards_AreSeenOnEverySpell()
        {
            string only = Environment.GetEnvironmentVariable("VFX_SPELLS"), mixes = Environment.GetEnvironmentVariable("VFX_MIX"), map = Environment.GetEnvironmentVariable("VFX_MAP"), film = Environment.GetEnvironmentVariable("VFX_FILM");
            if (string.IsNullOrEmpty(film)) film = null; else Directory.CreateDirectory(film);
            yield return Begin(string.IsNullOrEmpty(map) || map == "RUE" ? null : map);
            CanvasesToCamera(Camera.main); Time.captureFramerate = 60;
            var kit = _world.Players[0].Kit; int made = _magic.Created; var weak = new List<string>();
            foreach (string name in string.IsNullOrEmpty(only) ? SpellIds.Keys.Where(k => k != "boule").ToArray() : only.Split(','))
            {
                kit.SetSpell(0, Spell(SpellIds[name])); float bare = -1f;
                foreach (string mix in (string.IsNullOrEmpty(mixes) ? "nu," + string.Join(",", CardNames.Keys) : mixes).Split(','))
                {
                    var cards = mix == "nu" ? new AugmentationDefinition[0] : mix.Split('+').Select(n => Card(CardNames[n])).ToArray();
                    Vector2[] at = { new Vector2(1.2f, 0f), new Vector2(6.6f, 1.5f), new Vector2(7.6f, -1.6f), new Vector2(-0.8f, 2.2f) };
                    Place(at); Aim(0, _along); yield return Film("", 0.5f); Place(at); Aim(0, _along);
                    foreach (var c in cards) kit.Loadout(Carrier.Spell1).Acquire(c);
                    float sum = 0f; int seen = 0, shot = 0; int[] when = name == "eclair" ? new[] { 9, 17, 24 } : name == "retour" ? new[] { 14, 30, 47 } : name == "poudre" ? new[] { 20, 40, 48 } : name == "muraille" ? new[] { 14, 34, 52 } : name == "visavis" ? new[] { 16, 36, 47 } : name == "jet" ? new[] { 8, 16, 26 } : new[] { 11, 20, 32 };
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
                        if (film != null && when.Contains(i)) File.WriteAllBytes(Path.Combine(film, $"{name}_{mix}-{shot++:000}.jpg"), Picture(1920, 1080).EncodeToJPG(93));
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
            Assert.IsEmpty(weak, string.Join("; ", weak));
            yield return Unload();
        }

        // Between two casts: what lives long (a mirror, a wall, a shadow) goes at once, and the spell is ready again.
        void ClearAll()
        {
            foreach (var p in _world.Projectiles) p.Alive = false;
            foreach (string field in new[] { "_tornadoes", "_walls", "_waves", "_mirrors", "_recalls", "_shadows", "_lines", "_powder" })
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
