using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Gameplay
{
    public sealed partial class SpellLotTests
    {
        // ---- Miroir ----

        [Test]
        public void Mirror_ReturnsAShotToItsSender()
        {
            var s = new Scene("SPELL_ICE_MIRROR");
            var enemy = s.Dummy(0f, 5f);
            enemy.Kit.SetSpell(0, Spell("SPELL_FIREBALL"));
            s.Press();
            s.Run(0.1f);
            Assert.AreEqual(1, s.World.Mirrors.Count);
            s.Next[1].Spell = true;
            s.Next[1].Aim = new Vector2(0f, -1f);
            s.Run(1.8f);
            Assert.AreEqual(Full, s.Hero.Health, "the plate took it");
            Assert.Greater(s.Blows(enemy), 0f, "and sent it back");
            Assert.Less(s.World.Mirrors.Count == 0 ? 0 : s.World.Mirrors[0].ShotsLeft, 4);
        }

        /// <summary>Client, 2026-12-24: nobody goes through it, not even its caster, not even dashing.</summary>
        [Test]
        public void Mirror_IsAWallForEverybody([Values(false, true)] bool caster, [Values(false, true)] bool dashes, [Values(false, true)] bool ground)
        {
            var s = new Scene("SPELL_ICE_MIRROR");
            var shift = Vector3.zero;
            if (ground) { s.World.Terrain = Floor(); shift = new Vector3(12.5f, 0f, 12.5f); s.Hero.Teleport(shift); }
            var other = s.Dummy(0f, 4f); other.Teleport(shift + new Vector3(0f, 0f, 4f));
            s.Press();
            s.Run(0.1f);
            Assert.AreEqual(1, s.World.Mirrors.Count);
            var walker = caster ? s.Hero : other;
            float plate = s.World.Mirrors[0].Position.z, side = caster ? -1f : 1f, nearest = 99f;
            s.Run(1.6f, t =>
            {
                s.Next[walker.Id].Move = s.Next[walker.Id].Aim = new Vector2(0f, -side);
                s.Next[walker.Id].Dash = dashes && t % 30 == 5;
                nearest = Mathf.Min(nearest, (walker.Position.z - plate) * side);
            });
            Assert.Greater(nearest, walker.Tuning.bodyRadius, "stays on its side");
            Assert.Less((walker.Position.z - plate) * side, 0.9f, "against it");
            Assert.AreEqual(1, s.World.Mirrors.Count, "and it holds");
            Assert.IsFalse(walker.Statuses.HasTag(AugTag.FROST), "no more frost for touching it");
            // around it, there is a way
            s.Run(1.4f, t => s.Next[walker.Id].Move = Mathf.Abs(walker.Position.x - shift.x) < 2.3f && (walker.Position.z - plate) * side > 0f ? new Vector2(1f, 0f) : new Vector2(0f, -side));
            Assert.Less((walker.Position.z - plate) * side, 0f, "one walks around it");
        }

        [Test]
        public void Mirror_StopsAPushedBody_AndTheBlinkOfADash()
        {
            var s = new Scene("SPELL_ICE_MIRROR");
            var other = s.Dummy(0f, 3.2f);
            s.Press();
            s.Run(0.1f);
            other.ReceiveHit(GameplayTestFactory.Hit(0, 1f, 30f, new Vector3(0f, 0f, -1f)));
            s.Run(0.5f);
            Assert.Greater(other.Position.z, 2f + other.Tuning.bodyRadius);
            other.Kit.Place(Card("AUG_DASH_BLINK"), Carrier.Dash);
            other.Teleport(new Vector3(0f, 0f, 3.2f));
            s.Next[1].Move = new Vector2(0f, -1f); s.Next[1].Dash = true;
            s.Run(0.4f);
            Assert.Greater(other.Position.z, 2f);
        }

        [Test]
        public void Mirror_WhoStoodThere_IsPushedOut_NotThrough()
        {
            var s = new Scene("SPELL_ICE_MIRROR");
            var other = s.Dummy(0f, 2.1f);
            s.Press();
            s.Run(0.4f);
            Assert.Greater(other.Position.z, 2f + other.Tuning.bodyRadius);
        }

        [Test]
        public void Mirror_BlowsCrackIt_AndTheFourthBreaksIt()
        {
            var s = new Scene("SPELL_ICE_MIRROR");
            var other = s.Dummy(0f, 3f);
            s.Press();
            s.Run(0.1f);
            int least = 4;
            s.Run(0.45f, t => { s.Next[1].Aim = new Vector2(0f, -1f); s.Next[1].Strike = t == 5; });
            Assert.AreEqual(3, s.World.Mirrors[0].ShotsLeft, "one blow, one crack");
            Assert.AreEqual(Full, s.Hero.Health, "the blow does not go through");
            s.Run(3f, t => { s.Next[1].Aim = new Vector2(0f, -1f); s.Next[1].Strike = t % 10 == 0; if (s.World.Mirrors.Count > 0) least = Mathf.Min(least, s.World.Mirrors[0].ShotsLeft); });
            Assert.LessOrEqual(least, 1);
            Assert.AreEqual(0, s.World.Mirrors.Count, "broken before its time (5 s)");
        }

        /// <summary>The disc is sent back on its way out and on its way home, and its owner gets it again.</summary>
        [Test]
        public void Mirror_SendsTheDiscBack_AndItsOwnerGetsItAgain([Values(false, true)] bool ground)
        {
            WeaponDefinition disc = null;
            foreach (var w in KitCatalog.Weapons()) if (w.kind == WeaponKind.Disc) disc = w;
            var s = new Scene("SPELL_ICE_MIRROR");
            var shift = Vector3.zero;
            if (ground) { s.World.Terrain = Floor(); shift = new Vector3(12.5f, 0f, 9.5f); s.Hero.Teleport(shift); }
            var thrower = s.Dummy(0f, 5f); thrower.Teleport(shift + new Vector3(0f, 0f, 5f));
            thrower.Kit.SetWeapon(disc);
            s.Press();
            s.Run(0.1f);
            float plate = s.World.Mirrors[0].Position.z, nearest = 99f;
            bool met = false;
            s.Run(1.5f, t =>
            {
                s.Next[1].Aim = new Vector2(0f, -1f); s.Next[1].Strike = t == 2;
                var d = s.World.DiscOf(1); if (d != null) nearest = Mathf.Min(nearest, d.Position.z - plate);
                if (s.World.Mirrors.Count > 0 && s.World.Mirrors[0].ShotsLeft < 4) met = true;
            });
            Assert.IsTrue(met, "it met the plate");
            Assert.Greater(nearest, 0f, "and never passed it");
            Assert.AreEqual(Full, s.Hero.Health);
            s.Run(6f);
            Assert.AreEqual(0, s.World.DiscCount(1), "back in the hand");

            // on its way home: the plate comes up between the disc and its owner
            s = new Scene("SPELL_ICE_MIRROR");
            if (ground) { s.World.Terrain = Floor(); s.Hero.Teleport(shift); }
            s.Hero.Kit.SetWeapon(disc);
            s.Next[0].Strike = true; s.Next[0].Aim = new Vector2(0f, 1f);
            s.Run(1.2f);
            Assert.AreEqual(1, s.World.DiscCount(0));
            Assert.Greater(s.World.DiscOf(0).Position.z - shift.z, 3f, "planted far away");
            s.Press();
            s.Run(0.15f);
            plate = s.World.Mirrors[0].Position.z; nearest = 99f; met = false;
            s.Next[0].Strike = true;
            s.Run(1.2f, t =>
            {
                var d = s.World.DiscOf(0); if (d != null) nearest = Mathf.Min(nearest, d.Position.z - plate);
                if (s.World.Mirrors.Count > 0 && s.World.Mirrors[0].ShotsLeft < 4) met = true;
            });
            Assert.IsTrue(met, "called back, it met the plate");
            Assert.Greater(nearest, 0f);
            s.Run(9f);
            Assert.AreEqual(0, s.World.DiscCount(0), "home once the plate is gone");
        }

        // ---- Retour ----

        [Test]
        public void Recall_BringsTheCasterBackThroughPeople_AndOnlyWithinItsTime()
        {
            var s = new Scene("SPELL_RECALL");
            var between = s.Dummy(2f, 0f);
            s.Press();
            s.Run(0.1f);
            s.Hero.Teleport(new Vector3(4f, 0f, 0f));
            s.Run(0.6f);
            s.Press();
            s.Run(0.1f);
            Assert.Less(s.Hero.Position.x, 0.5f, "back on the spark");
            Assert.AreEqual(14f, s.Blows(between), 0.01f);
            Assert.AreEqual(Full, s.Hero.Health);
            Assert.AreEqual(0, s.World.Recalls.Count);

            s = new Scene("SPELL_RECALL");
            s.Press();
            s.Run(4.5f);
            Assert.AreEqual(0, s.World.Recalls.Count, "the spark is gone after 4 s");
        }
    }
}
