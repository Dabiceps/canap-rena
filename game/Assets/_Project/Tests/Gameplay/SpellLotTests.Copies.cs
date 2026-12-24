using System.Collections.Generic;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>Salve and Fourche on the spells that do not fly: every copy is the spell again, never a shot left at the feet of the caster.</summary>
    public sealed partial class SpellLotTests
    {
        const string Salve = "AUG_PROJ_MULTI", Fourche = "AUG_PROJ_SPLIT";

        static Vector3 Turned(float degrees, float distance) => Quaternion.AngleAxis(degrees, Vector3.up) * Vector3.forward * distance;

        static void NothingAtTheFeet(Scene s)
        {
            foreach (var p in s.World.Projectiles) Assert.IsFalse(p.Alive && p.Speed <= 0f, "a copy without speed");
        }

        // Without the arcs of the family passive, much thinner.
        static int SpellLines(Scene s) => s.Sink.Events.FindAll(e => e.Kind == GameplayEventKind.LineStrike && e.SubjectId > 15).Count;

        [Test]
        public void Lightning_CopiesStrikeTheirOwnLine()
        {
            var s = new Scene("SPELL_LIGHTNING", Salve);
            Vector3 r = Turned(15f, 8f), l = Turned(-15f, 8f);
            var right = s.Dummy(r.x, r.z);
            var left = s.Dummy(l.x, l.z);
            s.Press();
            s.Run(0.1f);
            Assert.AreEqual(3, s.World.Lines.Count, "a thread for each");
            NothingAtTheFeet(s);
            Assert.AreEqual(Full, right.Health, "announced first");
            s.Run(0.3f);
            Assert.AreEqual(16f * 0.7f, s.Blows(right), 0.01f);
            Assert.AreEqual(16f * 0.7f, s.Blows(left), 0.01f);
            s.Run(1f);
            Assert.AreEqual(3, SpellLines(s), "copied once, and a copy is not copied");

            s = new Scene("SPELL_LIGHTNING", Salve); // apart: the arc of the family passive jumps from the body the spell touched to its neighbour
            var middle = s.Dummy(0f, 8f);
            s.Press();
            s.Run(0.4f);
            Assert.AreEqual(16f, s.Blows(middle), 0.01f, "the copies pass beside");
            Assert.AreEqual(0, s.World.Lines.Count, "copied once: the touch makes no more");

            s = new Scene("SPELL_LIGHTNING", Fourche);
            var touched = s.Dummy(0f, 4f);
            var side = s.Dummy(Turned(30f, 5f).x, 4f + Turned(30f, 5f).z);
            s.Press();
            s.Run(0.3f);
            Assert.AreEqual(3, s.World.Lines.Count, "three lines from the body touched, with their thread");
            NothingAtTheFeet(s);
            s.Run(1f);
            Assert.AreEqual(16f + 4f, s.Blows(touched), 0.01f, "the line, then the arc of the passive that comes back; the copies spare the one they start from");
            Assert.AreEqual(16f * 0.4f, s.Blows(side), 0.01f);
            Assert.AreEqual(4, SpellLines(s), "a copy is not copied");
        }

        // Every standing wall in front of the caster, no cell in two walls, and a way out.
        static void AnOpenArc(Scene s, int walls)
        {
            Assert.AreEqual(walls, s.World.Walls.Count);
            var cells = new HashSet<Vector2Int>();
            foreach (var w in s.World.Walls)
            {
                Assert.GreaterOrEqual(w.StandingOn.Count, 2, "a wall, not a stump");
                Assert.Greater(w.Direction.z, 0.5f, "it falls forward");
                foreach (var c in w.StandingOn)
                {
                    Assert.IsTrue(cells.Add(c), "two walls on the cell " + c);
                    Assert.Greater(c.y + 0.5f, s.Hero.Position.z, "never beside nor behind the caster");
                    Assert.AreEqual(TemporaryKind.Pillar, s.World.Terrain.TemporaryAt(c.x, c.y));
                }
            }
        }

        [Test]
        public void Wall_CopiesStandInAnArc_AndFallTogether()
        {
            var s = WallScene(Salve);
            var middle = s.Dummy(12.5f, 14f);
            var right = s.Dummy(15.8f, 13.5f);
            var left = s.Dummy(9.2f, 13.5f);
            s.Press();
            s.Run(0.2f);
            AnOpenArc(s, 3);
            NothingAtTheFeet(s);
            s.Press();
            s.Run(0.35f);
            Assert.AreEqual(Full, right.Health, "announced");
            s.Run(0.3f);
            Assert.AreEqual(18f, s.Blows(middle), 0.01f);
            Assert.AreEqual(18f * 0.7f, s.Blows(right), 0.01f);
            Assert.AreEqual(18f * 0.7f, s.Blows(left), 0.01f);
            Assert.AreEqual(0, s.World.Walls.Count, "copied once: nothing rises again at the fall");

            s = WallScene(Fourche);
            right = s.Dummy(15.8f, 13.5f);
            s.Press();
            s.Run(0.2f);
            Assert.AreEqual(1, s.World.Walls.Count);
            s.Press();
            s.Run(0.5f);
            AnOpenArc(s, 3);
            NothingAtTheFeet(s);
            Assert.AreEqual(Full, right.Health);
            s.Press();
            s.Run(0.6f);
            Assert.AreEqual(18f * 0.4f, s.Blows(right), 0.01f, "the next press drops them");
            Assert.AreEqual(0, s.World.Walls.Count, "a copy is not copied");
            Assert.AreEqual(0, s.Count(GameplayEventKind.PressRefused));

            foreach (float angle in new[] { 0f, 20f, 45f, 90f, 200f }) // level 3: five walls, wherever the caster looks
            {
                s = WallScene(Salve);
                s.Hero.Teleport(new Vector3(12.5f, 0f, 12.5f));
                for (int i = 0; i < 2; i++) s.Hero.Kit.Place(Card(Salve), Carrier.Spell1);
                Vector3 aim = Turned(angle, 1f);
                s.Press(aim.x, aim.z);
                s.Run(0.1f);
                int cells = 0;
                foreach (var w in s.World.Walls)
                {
                    cells += w.StandingOn.Count;
                    foreach (var c in w.StandingOn) Assert.AreEqual(TemporaryKind.Pillar, s.World.Terrain.TemporaryAt(c.x, c.y), "none lost to the quota");
                }
                Assert.AreEqual(5, s.World.Walls.Count, "at " + angle);
                Assert.GreaterOrEqual(cells, 10, "at " + angle);
                s.Run(1f, t => s.Next[0].Move = new Vector2(-aim.x, -aim.z));
                Assert.Greater((s.Hero.Position - new Vector3(12.5f, 0f, 12.5f)).magnitude, 3f, "the back is open at " + angle);
            }
        }

        [Test]
        public void Opposite_CopiesAreMoreShadows_ThatReplayTheBlow()
        {
            var s = ShadowScene("WEAPON_LIGHT", Salve);
            s.Press();
            s.Run(0.05f);
            Assert.AreEqual(3, s.World.Shadows.Count);
            NothingAtTheFeet(s);
            Vector3 place = Turned(15f, 5f);
            Assert.AreEqual(0f, (s.World.Shadows[1].Position - place).magnitude, 0.05f, "at another angle");
            Vector3 before = s.World.Shadows[1].Position;
            s.Run(0.2f, t => s.Next[0].Move = new Vector2(0f, 1f));
            Assert.Greater((s.World.Shadows[1].Position - before).magnitude, 0.3f, "it follows the steps");
            s.Run(0.3f);
            s.Next[0].Strike = true;
            s.Run(0.3f);
            Assert.AreEqual(3, s.Count(GameplayEventKind.ShadowStrike));
            s.Run(4f);
            Assert.AreEqual(0, s.World.Shadows.Count);

            s = ShadowScene("WEAPON_LIGHT", Salve);
            var between3 = s.Dummy(0f, 3.6f);
            s.Press();
            s.Run(0.05f);
            Assert.AreEqual(0.5f * 0.7f, s.World.Shadows[1].Share, 0.001f);
            s.Next[0].Strike = true;
            s.Run(0.3f);
            Assert.AreEqual(3, s.World.Shadows.Count, "copied once: nothing more at the touch");
            Assert.Greater(s.Blows(between3), 6f, "the shadow, and a copy at least");

            s = ShadowScene("WEAPON_LIGHT", Fourche);
            var between = s.Dummy(0f, 3.6f);
            s.Press();
            s.Run(0.05f);
            Assert.AreEqual(1, s.World.Shadows.Count);
            for (int blow = 0; blow < 3; blow++)
            {
                s.Next[0].Strike = true;
                s.Run(0.6f);
                Assert.AreEqual(4, s.World.Shadows.Count, "three more at the first touch, never more after");
            }
            NothingAtTheFeet(s);
            for (int i = 0; i < 4; i++)
                for (int j = 0; j < i; j++)
                    Assert.Greater((s.World.Shadows[i].Position - s.World.Shadows[j].Position).magnitude, 0.9f, "each one at its own angle");
            Assert.AreEqual(1 + 4 + 4, s.Count(GameplayEventKind.ShadowStrike), "they replay the next blows");
            Assert.AreEqual(0.5f * 0.4f, s.World.Shadows[1].Share, 0.001f);
            Assert.Greater(s.Blows(between), 0f);
        }
    }
}
