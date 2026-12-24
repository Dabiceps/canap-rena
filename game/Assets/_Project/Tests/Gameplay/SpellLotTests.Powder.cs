using CanapRena.Core;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>Traînée de poudre.</summary>
    public sealed partial class SpellLotTests
    {
        static void Walk(Scene s, bool hold, float x, float z)
        {
            if (hold) s.Next[0].SpellsHeld = 1;
            s.Next[0].Move = new Vector2(x, z);
            s.Next[0].Aim = new Vector2(0f, 1f);
        }

        [Test]
        public void Powder_BurnsBackAlongTheLine_WhenLetGo_AndCanBeCutOrLitEarly()
        {
            var s = new Scene("SPELL_POWDER_TRAIL");
            var near = s.Dummy(0.6f, 1.5f);
            var aside = s.Dummy(2.5f, 1.5f);
            s.Press();
            s.Run(1f, t => Walk(s, true, 0f, 1f));
            Assert.AreEqual(Full, near.Health, "nothing burns while it runs");
            Assert.IsTrue(s.World.PowderTrails[0].Laying);
            Assert.Greater(s.World.PowderTrails[0].Length, 4f);
            s.Run(0.5f);
            Assert.AreEqual(14f, s.Blows(near), 0.01f);
            Assert.AreEqual(Full, aside.Health);
            Assert.AreEqual(Full, s.Hero.Health);
            Assert.AreEqual(1, s.Count(GameplayEventKind.SpellMoment));
            Assert.AreEqual(0, s.Count(GameplayEventKind.Explosion), "no loop");
            s.Run(1f);
            Assert.AreEqual(0, s.World.PowderTrails.Count);

            s = new Scene("SPELL_POWDER_TRAIL"); // the longest line
            s.Press();
            s.Run(2.6f, t => Walk(s, true, 0f, 1f));
            Assert.IsFalse(s.World.PowderTrails[0].Laying);
            Assert.AreEqual(14f, s.World.PowderTrails[0].Length, 0.4f);

            s = new Scene("SPELL_POWDER_TRAIL"); // struck too early: it burns there, and nothing more is laid
            var striker = s.Dummy(1.2f, 1.5f);
            striker.Kit.SetWeapon(Weapon("WEAPON_LIGHT"));
            s.Press();
            s.Run(1.2f, t => { Walk(s, true, 0f, 1f); if (t == 70) { s.Next[1].Strike = true; s.Next[1].Aim = new Vector2(-1f, 0f); } });
            Assert.IsFalse(s.World.PowderTrails.Count > 0 && s.World.PowderTrails[0].Laying);
            Assert.AreEqual(1, s.Count(GameplayEventKind.SpellMoment));

            s = new Scene("SPELL_POWDER_TRAIL"); // struck ahead of the fire: it stops there
            var cutter = s.Dummy(1.3f, 5f);
            cutter.Kit.SetWeapon(Weapon("WEAPON_LIGHT"));
            var saved = s.Dummy(0.6f, 0.5f);
            s.Press();
            float startup = cutter.Kit.Weapon.startup;
            int blow = 200 - Mathf.RoundToInt(startup / Dt) + 6;
            s.Run(3f, t => { Walk(s, t < 200, 0f, t < 200 ? 1f : 0f); if (t == blow) { s.Next[1].Strike = true; s.Next[1].Aim = new Vector2(-1f, 0f); } });
            Assert.AreEqual(Full, saved.Health, "the line was cut");
        }

        [Test]
        public void Powder_AClosedLoop_BlowsUpInside()
        {
            foreach (var card in new[] { null, Salve, Fourche })
            {
                var s = card == null ? new Scene("SPELL_POWDER_TRAIL") : new Scene("SPELL_POWDER_TRAIL", card);
                var inside = s.Dummy(1.5f, 1.3f);
                var outside = s.Dummy(-3f, 1.5f);
                s.Press(-1f, 0f);
                s.Run(2.2f, t =>
                {
                    var p = s.Hero.Position; // a square of about 3 m
                    float x = t < 50 ? 0f : t < 100 ? 1f : t < 150 ? 0f : -1f, z = t < 50 ? 1f : t < 100 ? 0f : t < 150 ? -1f : 0f;
                    Walk(s, true, x, z);
                });
                var trail = s.World.PowderTrails[0];
                Assert.IsNotNull(trail.Loop, "closed");
                if (card == null) Assert.AreEqual(Full, inside.Health, "it waits for the fire"); // Fourche's copies fly at 30 degrees and may cross the loop
                s.Run(1.2f);
                if (card == null)
                {
                    Assert.AreEqual(24f, s.Blows(inside), 0.01f, "once");
                    Assert.Greater((inside.Position - new Vector3(1.5f, 0f, 1.3f)).magnitude, 1f, "pushed");
                    Assert.AreEqual(0f, s.Blows(outside), 0.01f);
                    Assert.AreEqual(1, s.Count(GameplayEventKind.Explosion));
                }
                else Assert.Greater(s.Blows(inside), 0f);
                s.Run(2f);
                NothingAtTheFeet(s);
                Assert.AreEqual(0, s.World.PowderTrails.Count);
            }
        }
    }
}
