using System;
using System.Collections;
using System.IO;
using System.Linq;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CanapRena.Tests.PlayMode
{
    /// <summary>
    /// A spell that stays takes the element of another one of its caster (MagicView.Take): the look only, there is no rule yet. The caster really casts both spells; this test plays the part of the rule when they meet.
    /// VFX_FILM = folder: images, 30 a second. VFX_COMBOS = names separated by commas ("tornade+feu", "muraille" = plain), all if empty. VFX_EVERY = keep one image out of this many.
    /// </summary>
    public partial class SpellVfxTests
    {
        static readonly string[] Combos = { "tornade+feu", "tornade+glace", "tornade+foudre", "muraille+feu", "muraille+glace", "muraille+foudre", "vague+feu", "vague+glace", "vague+foudre", "caillou+feu", "caillou+glace", "caillou+foudre" };

        bool Standing(string name, out int id, out Vector3 at, out float reach)
        {
            id = -1; at = Vector3.zero; reach = 0f;
            if (name == "tornade" && _world.Tornadoes.Count > 0) { var w = _world.Tornadoes[0]; id = w.Id; at = w.Position; reach = w.CoreRadius; }
            else if (name == "muraille" && _world.Walls.Count > 0) { var w = _world.Walls[0]; id = w.Id; at = w.Center; reach = 0.7f; }
            else if (name == "vague" && _world.Waves.Count > 0) { var w = _world.Waves[0]; id = w.Id; at = w.Position; reach = 0.6f; }
            else if (name == "caillou" && _world.Sliders.Count > 0) { var w = _world.Sliders[0]; id = w.Id; at = w.Position; reach = w.Radius; }
            return id >= 0;
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator Combos_AreSeen_AndGiveEverythingBack()
        {
            string only = Environment.GetEnvironmentVariable("VFX_COMBOS"), film = Environment.GetEnvironmentVariable("VFX_FILM"); int.TryParse(Environment.GetEnvironmentVariable("VFX_EVERY"), out int every); every = Mathf.Max(2, every);
            yield return Begin(null);
            CanvasesToCamera(Camera.main); Time.captureFramerate = 60;
            Assert.IsTrue(_magic.Ready, "every shader is there");
            if (!string.IsNullOrEmpty(film)) Directory.CreateDirectory(film);
            int made = _magic.Created;
            foreach (string scene in string.IsNullOrEmpty(only) ? Combos : only.Split(','))
            {
                var parts = scene.Split('+'); string name = parts[0], with = parts.Length > 1 ? parts[1] : null;
                var element = with == "feu" ? AugTag.FIRE : with == "glace" ? AugTag.FROST : with == "foudre" ? AugTag.SHOCK : AugTag.None;
                var kit = _world.Players[0].Kit;
                kit.SetSpell(0, Spell(name == "tornade" ? "SPELL_TORNADO" : name == "muraille" ? "SPELL_WALL" : name == "vague" ? "SPELL_WAVE" : "SPELL_SLIDER"));
                kit.SetSpell(1, Spell(with == "glace" ? "SPELL_SPLIT_SPIKE" : with == "foudre" ? "SPELL_ZIGZAG" : "SPELL_FIREBALL"));
                var at = name == "tornade" ? new[] { new Vector2(0f, 0f), new Vector2(4.2f, 0.5f), new Vector2(6.8f, 1.9f), new Vector2(7f, -1.8f) } : name == "vague" ? new[] { new Vector2(0f, 0f), new Vector2(5.2f, 0.4f), new Vector2(7f, 2f), new Vector2(7.2f, -1.9f) }
                    : name == "muraille" ? new[] { new Vector2(0f, 0f), new Vector2(3.9f, 0.3f), new Vector2(6.6f, 1.8f), new Vector2(7f, -1.8f) } : new[] { new Vector2(0f, 0f), new Vector2(6.6f, 0.2f), new Vector2(6.9f, 2f), new Vector2(7f, -1.9f) };
                Place(at); for (int i = 0; i < 80; i++) yield return null;
                Place(at); for (int i = 0; i < 6; i++) yield return null;
                Press(0);
                float second = name == "vague" ? 0.12f : name == "caillou" ? 0.75f : 0.6f, length = name == "tornade" ? 3.0f : name == "muraille" ? 3.4f : name == "vague" ? 1.5f : 2.6f;
                int id = -1, most = 0, n = 0; bool thrown = false, taken = false, dropped = false; Vector3 shot = Vector3.zero; bool flying = false;
                for (float t = 0f; t < length; t += 1f / 60f, n++)
                {
                    if (with != null && !thrown && t >= second) { thrown = true; Press(0, 1); }
                    if (name == "muraille" && !dropped && t >= 2.35f) { dropped = true; Press(0); }
                    yield return null; most = Mathf.Max(most, _magic.Drawn);
                    if (Standing(name, out int now, out var place, out float reach) && with != null && !taken)
                    {   // what the rule will do: the first shot of the caster that meets the spell is swallowed, the spell takes its element
                        id = now; var mine = _world.Projectiles.FirstOrDefault(p => p.Alive && p.OwnerId == 0 && p.Generation == 0); bool gone = flying && mine == null; flying = mine != null; if (mine != null) shot = mine.Position;
                        var to = place - shot; to.y = 0f; bool meets = thrown && shot != Vector3.zero && (flying && to.magnitude < reach + 0.25f || gone && to.magnitude < reach + 1.6f);
                        if (!meets && thrown && t > second + (name == "vague" ? 0.12f : 0.7f)) { meets = true; shot = place; Debug.Log($"[Combo] {scene}: the two did not meet by themselves"); }
                        if (meets) { taken = _magic.Take(id, element, shot); if (taken) { if (mine != null) mine.Alive = false; Assert.IsTrue(_magic.HasTaken(id), scene); Assert.IsFalse(_magic.Take(id, element, shot), scene + ": once is enough"); Debug.Log($"[Combo] {scene}: taken at {t:0.00} s"); } }
                    }
                    if (!string.IsNullOrEmpty(film) && n % every == 0) File.WriteAllBytes(Path.Combine(film, $"{scene.Replace('+', '-')}-{n / 2:000}.jpg"), Picture(1920, 1080).EncodeToJPG(95));
                }
                Assert.Greater(most, 2, scene + ": drawn"); if (with != null) Assert.IsTrue(taken, scene + ": taken");
                Debug.Log($"[Combo] {scene}: {most} shapes at most");
                for (int i = 0; i < 700 && (_magic.Drawn > 0 || _magic.Motes > 0); i++) yield return null;
                Assert.AreEqual(0, _magic.Drawn, scene + ": nothing left on screen"); Assert.AreEqual(0, _magic.Moments, scene + ": no moment left");
            }
            Assert.IsFalse(_magic.Take(-5, AugTag.FIRE, Vector3.zero), "an unknown spell takes nothing");
            Assert.AreEqual(made, _magic.Created, "nothing made while playing");
            yield return Unload();
        }
    }
}
