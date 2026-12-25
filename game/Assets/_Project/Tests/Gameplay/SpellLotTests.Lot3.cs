using System.Text;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>Third lot (coordination/sessions/sorts-lot3.md): cast, strong moment, a way out, a smaller copy of itself, the same result twice.</summary>
    public sealed partial class SpellLotTests
    {
        static readonly string[] Lot3 = { "SPELL_ICE_SNARE", "SPELL_SLIDER", "SPELL_WIND_SHIFT", "SPELL_SHADOW_DOUBLE", "SPELL_MOVE_OUT", "SPELL_SURF", "SPELL_SHADOW_LATE", "SPELL_ROLL" };

        static Scene Middle(string spell, params string[] cards)
        {
            var s = new Scene(spell, cards);
            s.World.Terrain = Floor();
            s.Hero.Teleport(new Vector3(12.5f, 0f, 8f));
            return s;
        }

        static void HoldKey(Scene s, float x, float z) { s.Next[0].SpellsHeld = 1; s.Next[0].Aim = new Vector2(x, z).normalized; }

        // ---- Collet ----

        [Test]
        public void Snare_FreezesWhoWalksOnIt_NotWhoDashesOver()
        {
            var s = Middle("SPELL_ICE_SNARE");
            var walker = s.Dummy(12.5f, 17f);
            s.Press();
            s.Run(0.1f);
            Assert.AreEqual(1, s.World.Snares.Count);
            Assert.AreEqual(12f, s.World.Snares[0].Position.z, 0.05f, "4 m ahead");
            Assert.AreEqual(s.World.Snares[0].Id, s.World.Snares[0].Launch);
            Assert.IsFalse(s.World.Snares[0].Armed);
            bool frozen = false;
            s.Run(2f, _ => { s.Next[1].Move = new Vector2(0f, -1f); frozen |= walker.Statuses.IsLocked; });
            Assert.AreEqual(6f, s.Blows(walker), 0.01f);
            Assert.IsTrue(frozen);
            Assert.AreEqual(1, s.Count(GameplayEventKind.SpellMoment, walker.Id));
            Assert.AreEqual(0, s.World.Snares.Count);

            s = Middle("SPELL_ICE_SNARE");
            var dasher = s.Dummy(12.5f, 13.2f);
            s.Press();
            s.Run(0.8f);
            s.Next[1].Move = new Vector2(0f, -1f); s.Next[1].Dash = true;
            s.Run(0.15f, _ => s.Next[1].Move = new Vector2(0f, -1f));
            Assert.Less(dasher.Position.z, 12.1f);
            Assert.AreEqual(0f, s.Blows(dasher), "over it");
        }

        // ---- Gros caillou ----

        [Test]
        public void Slider_WaitsForABlow_ThenSlidesAndHits_AndAnotherSendsItBack()
        {
            var s = Middle("SPELL_SLIDER");
            var far = s.Dummy(12.5f, 14f);
            s.Press();
            s.Run(0.5f);
            Assert.AreEqual(1, s.World.Sliders.Count);
            Assert.IsFalse(s.World.Sliders[0].Moving, "it does nothing alone");
            s.Next[0].Strike = true;
            s.Run(1.2f);
            Assert.AreEqual(16f, s.Blows(far), 0.01f);
            Assert.AreEqual(1, s.Count(GameplayEventKind.SpellMoment, far.Id));
            Assert.AreEqual(s.Hero.Id, s.World.Sliders[0].LastStrikerId);

            s = Middle("SPELL_SLIDER"); // struck by the other one: it is his
            var thief = s.Dummy(12.5f, 10.7f);
            s.Press();
            s.Run(0.3f);
            s.Next[1].Strike = true; s.Next[1].Aim = new Vector2(0f, -1f);
            s.Run(1f, _ => s.Next[1].Aim = new Vector2(0f, -1f));
            Assert.Greater(s.Blows(s.Hero), 15.9f);
            Assert.AreEqual(0f, s.Blows(thief));
        }

        [Test]
        public void Slider_DashedOver_AndLostInTheVoid()
        {
            var s = Middle("SPELL_SLIDER");
            s.World.Terrain = Floor((x, z) => z >= 13 ? TerrainCellKind.Void : TerrainCellKind.Floor);
            s.Press();
            s.Run(0.3f);
            s.Next[0].Strike = true;
            s.Run(1.2f);
            Assert.AreEqual(0, s.World.Sliders.Count);
        }

        // ---- Saute de vent ----

        [Test]
        public void WindShift_SendsBackAShot_AndTurnsADash()
        {
            var s = Middle("SPELL_WIND_SHIFT");
            var shooter = s.Dummy(12.5f, 14f);
            shooter.Kit.SetSpell(0, Spell("SPELL_FIREBALL"));
            s.Next[1].Spell = true; s.Next[1].Aim = new Vector2(0f, -1f);
            s.Run(0.12f, _ => { if (s.Next[1].Aim == Vector2.zero) s.Next[1].Aim = new Vector2(0f, -1f); });
            Assert.AreEqual(1, s.World.Projectiles.Count);
            s.Press();
            s.Run(0.05f);
            Assert.AreEqual(s.Hero.Id, s.World.Projectiles[0].OwnerId, "now the caster's");
            Assert.Greater(s.World.Projectiles[0].Direction.z, 0.9f);
            Assert.GreaterOrEqual(s.Count(GameplayEventKind.SpellMoment), 1);
            s.Run(1f);
            Assert.Greater(s.Blows(shooter), 0f);
            Assert.AreEqual(0f, s.Blows(s.Hero));

            s = Middle("SPELL_WIND_SHIFT");
            var dasher = s.Dummy(12.5f, 12f);
            s.Next[1].Move = new Vector2(0f, -1f); s.Next[1].Dash = true;
            s.Run(0.04f, _ => s.Next[1].Move = new Vector2(0f, -1f));
            s.Press(1f, 0f);
            s.Run(0.3f);
            Assert.Greater(dasher.Position.x, 13.2f, "the dash goes on where the caster aims");

            s = Middle("SPELL_WIND_SHIFT");
            var outside = s.Dummy(12.5f, 15.5f);
            s.Press();
            s.Run(0.5f);
            Assert.AreEqual(15.5f, outside.Position.z, 0.02f, "out of reach");
            Assert.AreEqual(1, s.Count(GameplayEventKind.SpellMoment), "it always has one");
        }

        // ---- Sosie ----

        [Test]
        public void Sosie_DoesTheNextSpellAgain_FromItsPlace_AndABlowBreaksIt()
        {
            var s = Middle("SPELL_SHADOW_DOUBLE");
            s.Hero.Kit.SetSpell(1, Spell("SPELL_FIREBALL"));
            s.Press();
            s.Run(0.5f, _ => s.Next[0].Move = new Vector2(1f, 0f));
            Assert.AreEqual(1, s.World.Sosies.Count);
            float home = s.World.Sosies[0].Position.x, gap = s.Hero.Position.x - home;
            Assert.Greater(gap, 1f);
            s.Next[0].Spell2 = true;
            s.Run(0.01f);
            Assert.AreEqual(2, s.World.Projectiles.Count);
            Assert.AreEqual(0, s.World.Sosies.Count);
            var mine = s.World.Projectiles[0]; var copy = s.World.Projectiles[1];
            Assert.AreEqual(gap, Mathf.Abs(mine.Position.x - copy.Position.x), 0.3f);
            Assert.AreEqual(0.6f, Mathf.Min(mine.Damage, copy.Damage) / Mathf.Max(mine.Damage, copy.Damage), 0.01f);
            Assert.AreEqual(1, s.Count(GameplayEventKind.SpellMoment));

            s = Middle("SPELL_SHADOW_DOUBLE");
            s.Dummy(12.5f, 9.2f);
            s.Press();
            s.Run(0.4f, _ => s.Next[0].Move = new Vector2(1f, 0f));
            s.Next[1].Strike = true; s.Next[1].Aim = new Vector2(0f, -1f);
            s.Run(0.5f, _ => { s.Next[1].Aim = new Vector2(0f, -1f); s.Next[0].Move = new Vector2(1f, 0f); });
            Assert.AreEqual(0, s.World.Sosies.Count);
            Assert.AreEqual(1, s.Count(GameplayEventKind.ShadowBroken));
        }

        // ---- Déménagement ----

        [Test]
        public void MoveOut_TearsTheGround_ThrowsIt_ADashGetsOff()
        {
            foreach (bool dodge in new[] { false, true })
            {
                var s = Middle("SPELL_MOVE_OUT");
                var rider = s.Dummy(12.5f, 9.8f);
                var under = s.Dummy(12.5f, 15.6f);
                s.Press();
                s.Run(0.2f);
                Assert.AreEqual(ChunkPhase.Crack, s.World.Chunks[0].Phase);
                Assert.IsTrue(s.World.Terrain.TryGetGroundHeight(12.5f, 9.8f, out _), "a warning first");
                if (dodge) { s.Next[1].Dash = true; s.Next[1].Move = new Vector2(1f, 0f); }
                s.Run(0.3f, _ => { if (dodge) s.Next[1].Move = new Vector2(1f, 0f); });
                Assert.AreEqual(ChunkPhase.Carried, s.World.Chunks[0].Phase);
                Assert.IsFalse(s.World.Terrain.TryGetGroundHeight(12.5f, 9.8f, out _), "a hole");
                Assert.AreEqual(dodge ? 0 : 1, s.World.Chunks[0].Passengers.Count);
                s.Press();
                s.Run(0.8f);
                Assert.AreEqual(PlayerLifeState.Alive, rider.State);
                Assert.AreEqual(dodge ? 0f : 10f, s.Blows(rider), 0.01f);
                if (!dodge) Assert.Greater(rider.Position.z, 14f, "carried away");
                Assert.AreEqual(20f, s.Blows(under), 0.01f);
                Assert.AreEqual(1, s.Count(GameplayEventKind.SpellMoment));
                Assert.AreEqual(0, s.World.Chunks.Count);
                s.Run(5f);
                Assert.IsTrue(s.World.Terrain.TryGetGroundHeight(12.5f, 9.8f, out _), "the ground comes back");
            }
        }

        [Test]
        public void MoveOut_OverTheVoid_FloatsAWhile()
        {
            var s = Middle("SPELL_MOVE_OUT");
            s.World.Terrain = Floor((x, z) => z >= 12 ? TerrainCellKind.Void : TerrainCellKind.Floor);
            var rider = s.Dummy(12.5f, 9.8f);
            s.Press();
            s.Run(0.4f);
            s.Press();
            s.Run(1.5f);
            Assert.AreEqual(PlayerLifeState.Alive, rider.State, "on its raft " + rider.Position.ToString("F2"));
            Assert.Greater(rider.Position.z, 13f);
            s.Run(4f);
            Assert.AreNotEqual(PlayerLifeState.Alive, rider.State);
        }

        [Test]
        public void MoveOut_AgainstAWall_SetsItsPassengerDownInFrontOfIt()
        {
            foreach (int wall in new[] { 14, 11 })
            {
                var s = Middle("SPELL_MOVE_OUT");
                s.World.Terrain = Floor((x, z) => z == wall ? TerrainCellKind.Block : TerrainCellKind.Floor);
                var rider = s.Dummy(12.5f, 9.8f);
                s.Press();
                s.Run(0.5f);
                s.Press();
                s.Run(1f);
                Assert.AreEqual(PlayerLifeState.Alive, rider.State, "wall at " + wall);
                Assert.Less(rider.Position.z, wall);
                Assert.AreEqual(0f, rider.Position.y, 0.05f);
            }
        }

        [Test]
        public void MoveOut_NoFloorAhead_GivesTheButtonBack()
        {
            var s = Middle("SPELL_MOVE_OUT");
            s.World.Terrain = Floor((x, z) => z >= 9 ? TerrainCellKind.Void : TerrainCellKind.Floor);
            s.Press();
            s.Run(0.1f);
            Assert.AreEqual(0, s.World.Chunks.Count);
            Assert.LessOrEqual(s.Hero.SpellCooldown(0), 0.5f);
        }

        // ---- Glisse ----

        [Test]
        public void Surf_CarriesWhoItMeets_ThenLetsGo_ADashGetsOff()
        {
            foreach (bool dodge in new[] { false, true })
            {
                var s = Middle("SPELL_SURF");
                var met = s.Dummy(12.5f, 10.5f);
                s.Press();
                s.Run(0.5f, t =>
                {
                    HoldKey(s, 0f, 1f);
                    if (dodge && t >= 30) { s.Next[1].Move = new Vector2(1f, 0f); s.Next[1].Dash = t == 30; }
                });
                Assert.IsNotNull(s.World.SurfOf(s.Hero.Id));
                Assert.Greater(s.Hero.Position.z, 12f);
                Assert.AreEqual(dodge ? 0 : 1, s.World.SurfOf(s.Hero.Id).Riders.Count);
                s.Run(0.5f); // released
                Assert.IsNull(s.World.SurfOf(s.Hero.Id));
                Assert.AreEqual(dodge ? 0f : 8f, s.Blows(met), 0.01f);
                Assert.AreEqual(1, s.Count(GameplayEventKind.SpellMoment));
                if (!dodge) Assert.Greater(met.Position.z, s.Hero.Position.z + 1.2f);
            }
        }

        // ---- Retardataire ----

        [Test]
        public void LateShadow_DoesThePastAgain()
        {
            var s = Middle("SPELL_SHADOW_LATE");
            var past = s.Dummy(12.5f, 9.2f);
            s.Run(0.2f);
            s.Next[0].Strike = true;
            s.Run(0.8f);
            float blow = s.Blows(past);
            Assert.Greater(blow, 0f);
            past.Teleport(new Vector3(12.5f, 0f, 9.2f));
            s.Run(1f, _ => s.Next[0].Move = new Vector2(1f, 0f));
            s.Press();
            s.Run(0.02f);
            var shadow = s.World.LateShadows[0];
            Assert.AreEqual(12.5f, shadow.Position.x, 0.1f, "where he was");
            Assert.Greater(shadow.Path.Count, 100);
            s.Run(1.1f);
            Assert.AreEqual(blow * 1.5f, s.Blows(past), 0.05f);
            Assert.AreEqual(1, s.Count(GameplayEventKind.ShadowStrike));
            Assert.AreEqual(1, s.Count(GameplayEventKind.SpellMoment, past.Id));
            s.Run(2f);
            Assert.AreEqual(0, s.World.LateShadows.Count);
        }

        // ---- Roulis ----

        [Test]
        public void Roll_EverybodySlidesButTheCaster_AndABlowStopsIt()
        {
            var s = Middle("SPELL_ROLL");
            var other = s.Dummy(8.5f, 12f);
            s.Press(1f, 0f);
            s.Run(1.4f, _ => { HoldKey(s, 1f, 0f); s.Next[0].Move = new Vector2(0f, 1f); });
            Assert.AreEqual(8f, s.Hero.Position.z, 0.15f, "planted");
            Assert.Greater(other.Position.x, 11f);
            Assert.AreEqual(1f, s.World.Tilt.magnitude, 0.01f);
            Assert.AreEqual(1, s.Count(GameplayEventKind.SpellMoment));
            s.World.ApplyHit(null, s.Hero, new HitInfo { AttackerId = -1, Damage = 1f, Direction = Vector3.right });
            s.Run(0.5f, _ => HoldKey(s, 1f, 0f));
            Assert.AreEqual(0, s.World.Rolls.Count);
            Assert.AreEqual(0f, s.World.Tilt.magnitude);
        }

        [Test]
        public void Roll_AgainstAWall_OneSmallBlow_ADashIsFree()
        {
            var s = Middle("SPELL_ROLL");
            s.World.Terrain = Floor((x, z) => x == 14 ? TerrainCellKind.Block : TerrainCellKind.Floor);
            var other = s.Dummy(13f, 12f);
            s.Press(1f, 0f);
            s.Run(2.5f, _ => HoldKey(s, 1f, 0f));
            Assert.AreEqual(6f, s.Blows(other), 0.01f, "once");
        }

        // ---- All of them ----

        /// <summary>A short scene where every spell of the lot has its strong moment.</summary>
        static Scene Play(string spell, params string[] cards)
        {
            var s = Middle(spell, cards);
            s.Hero.Kit.SetSpell(1, Spell("SPELL_FIREBALL"));
            var a = s.Dummy(12.5f, spell == "SPELL_ICE_SNARE" ? 12f : spell == "SPELL_SHADOW_LATE" ? 9.2f : 11.5f);
            s.Dummy(14f, 13f);
            if (spell == "SPELL_SHADOW_LATE") { s.Next[0].Strike = true; s.Run(0.8f); a.Teleport(new Vector3(12.5f, 0f, 9.2f)); }
            s.Press();
            s.Run(2.5f, t =>
            {
                if (spell == "SPELL_SURF" || spell == "SPELL_ROLL") HoldKey(s, 0f, 1f);
                if (spell == "SPELL_SLIDER" && t == 30) s.Next[0].Strike = true;
                if (spell == "SPELL_SHADOW_DOUBLE" && t == 30) s.Next[0].Spell2 = true;
                if (spell == "SPELL_MOVE_OUT" && t == 60) s.Press();
                for (int c = 0; c < cards.Length; c++) Seen(s, spell);
            });
            return s;
        }

        /// <summary>What the scene looks like, for the comparison with the bare spell.</summary>
        static string Trace(Scene s, StringBuilder during)
        {
            var b = new StringBuilder(during?.ToString());
            Things(s, b);
            foreach (var e in s.Sink.Events) b.Append(e.Kind).Append(e.PlayerId).Append(e.OtherId).Append(e.Position.ToString("F2")).Append(e.Amount.ToString("F2")).Append('\n');
            foreach (var p in s.World.Players) b.Append(p.Position.ToString("F2")).Append(p.Health.ToString("F1")).Append(p.SpellCooldown(0).ToString("F2"));
            return b.ToString();
        }

        static void Things(Scene s, StringBuilder b)
        {
            void One(LotObject o, float size) => b.Append(o.GetType().Name[0]).Append(o.Generation).Append(o.Position.ToString("F2")).Append(o.Direction.ToString("F2")).Append(size.ToString("F2"));
            foreach (var o in s.World.Snares) One(o, o.Radius);
            foreach (var o in s.World.Sliders) One(o, o.Radius);
            foreach (var o in s.World.WindShifts) One(o, o.Radius);
            foreach (var o in s.World.Sosies) One(o, o.Radius);
            foreach (var o in s.World.Chunks) One(o, o.Half);
            foreach (var o in s.World.Surfs) One(o, o.HalfWidth);
            foreach (var o in s.World.LateShadows) One(o, o.Radius);
            foreach (var o in s.World.Rolls) One(o, o.Strength);
            foreach (var o in s.World.CardOrbs) One(o, o.Radius);
            foreach (var p in s.World.Projectiles) b.Append(p.Position.ToString("F2")).Append(p.Radius.ToString("F2"));
        }

        // Cards that need something else than one cast: another card with an explosion, other shots of the caster, a wait of 4 s, a wound to heal, a kill.
        static readonly string[] NeedMore = { "AUG_PRISM_CHAIN", "AUG_SPELL_MAGNET", "AUG_PRISM_NOVA" };
        // In this scene the snare kills nobody, and whom the stone touches dies: nobody left to pull.
        static readonly string[] NotInThisScene = { "SPELL_ICE_SNARE+AUG_KILL_FIREWORK", "SPELL_SLIDER+AUG_GRAPPLE" };

        /// <summary>People off the axis and near each other, one of them weak, the hero wounded, a wall at the end.</summary>
        static string CardScene(string spell, params string[] cards) => CardScene(spell, false, cards);

        /// <param name="turning">The caster turns his aim after the cast: the only thing Laisse answers to.</param>
        static string CardScene(string spell, bool turning, params string[] cards)
        {
            var s = new Scene(spell, cards);
            s.World.Terrain = Floor((x, z) => z == 19 ? TerrainCellKind.Block : TerrainCellKind.Floor);
            s.Hero.Teleport(new Vector3(12.5f, 0f, 8f));
            s.Hero.Kit.SetSpell(1, Spell("SPELL_FIREBALL"));
            s.World.ApplyHit(null, s.Hero, new HitInfo { AttackerId = -1, Damage = 60f, Direction = Vector3.right });
            var a = s.Dummy(12.7f, spell == "SPELL_ICE_SNARE" ? 12.9f : 9.4f);
            var b = s.Dummy(14.2f, spell == "SPELL_ICE_SNARE" ? 14f : 11f);
            var weak = s.Dummy(13.1f, spell == "SPELL_SLIDER" ? 13f : 15.6f, 5f);
            if (spell == "SPELL_SHADOW_LATE") { s.Next[0].Strike = true; s.Run(0.8f, _ => { if (turning) s.Next[0].Move = new Vector2(0.5f, -0.5f); }); a.Teleport(new Vector3(12.9f, 0f, 9.3f)); weak.Teleport(new Vector3(12.1f, 0f, 9.3f)); }
            if (spell == "SPELL_SLIDER") a.Teleport(new Vector3(11f, 0f, 12f));
            if (spell == "SPELL_SHADOW_DOUBLE") { a.Teleport(new Vector3(13.4f, 0f, 7.6f)); }
            if (spell == "SPELL_WIND_SHIFT") { s.Next[0].Spell2 = true; s.Next[2].Dash = true; s.Next[2].Move = new Vector2(-1f, 0f); s.Run(0.04f); }
            var seen = new StringBuilder();
            s.Press();
            s.Run(2.8f, t =>
            {
                if (spell == "SPELL_SURF" || spell == "SPELL_ROLL") HoldKey(s, 0f, 1f);
                if (turning && spell == "SPELL_ROLL") s.Next[0].Move = new Vector2(0.6f, 0f); // on the leash he walks while he tips the ground
                if (turning && t > 0) { float yaw = Mathf.Min(1.2f, t * 0.02f); s.Next[0].Aim = new Vector2(Mathf.Sin(yaw), Mathf.Cos(yaw)); }
                if (spell == "SPELL_ICE_SNARE" && t < 100) s.Next[1].Move = new Vector2(0f, -0.4f);
                if (spell == "SPELL_SLIDER" && t == 30) s.Next[0].Strike = true;
                if (spell == "SPELL_SHADOW_DOUBLE" && t == 30) s.Next[0].Spell2 = true;
                if (spell == "SPELL_MOVE_OUT" && t == 60) s.Press();
                if (t % 5 == 0) Things(s, seen);
            });
            return Trace(s, seen);
        }

        [Test]
        public void Lot3_EveryCardTakenChangesSomething([ValueSource(nameof(Lot3))] string spell)
        {
            _registry = _registry ?? AugmentationRegistry.Discover();
            string bare = CardScene(spell), turned = CardScene(spell, true);
            var idle = new System.Collections.Generic.List<string>();
            int taken = 0;
            foreach (var card in _registry.All)
            {
                if (card.id.StartsWith("AUG_TEST") || !new Scene(spell).Hero.Kit.CanPlace(card, Carrier.Spell1)) continue;
                taken++;
                if ((card.id == "AUG_PROJ_LEASH" ? CardScene(spell, true, card.id) == turned : CardScene(spell, card.id) == bare) && System.Array.IndexOf(NeedMore, card.id) < 0 && System.Array.IndexOf(NotInThisScene, spell + "+" + card.id) < 0) idle.Add(card.id);
            }
            Assert.Greater(taken, 10);
            Assert.IsEmpty(idle, spell + ", " + taken + " cards: " + string.Join(", ", idle));
        }

        static int _most, _smaller, _strays;

        static void Seen(Scene s, string spell)
        {
            int n = 0;
            void One(LotObject o) { n++; if (o.Scale < 0.99f && o.Generation > 0 && o.Launch > 0 && o.Lineage != 0UL) _smaller++; }
            foreach (var o in s.World.Snares) One(o);
            foreach (var o in s.World.Sliders) One(o);
            foreach (var o in s.World.WindShifts) One(o);
            foreach (var o in s.World.Sosies) One(o);
            foreach (var o in s.World.Chunks) One(o);
            foreach (var o in s.World.Surfs) One(o);
            foreach (var o in s.World.LateShadows) One(o);
            foreach (var o in s.World.Rolls) One(o);
            _most = Mathf.Max(_most, n);
            if (spell != "SPELL_SHADOW_DOUBLE") foreach (var p in s.World.Projectiles) if (p.Carrier == Carrier.Spell1) _strays++;
        }

        [Test]
        public void Lot3_CopiesAreTheSpellItself_Smaller([ValueSource(nameof(Lot3))] string spell, [Values(Salve, Fourche, "AUG_PRISM_ECHO")] string card)
        {
            _most = _smaller = _strays = 0;
            var s = Play(spell, card);
            Assert.GreaterOrEqual(s.Count(GameplayEventKind.SpellMoment), 1);
            Assert.GreaterOrEqual(_most, card == "AUG_PRISM_ECHO" ? 1 : 2, "copies of the same kind");
            if (card != "AUG_PRISM_ECHO") Assert.Greater(_smaller, 0, "with their place in the cast");
            Assert.AreEqual(0, _strays, "never a plain shot");
            Assert.LessOrEqual(_most, 40);
        }

        /// <summary>Everybody presses everything for a while: no error, nobody inside a wall, the lists end empty.</summary>
        [Test]
        public void Lot3_Brawl_EndsClean([Values(1, 2, 3)] int seed)
        {
            var s = Middle(null);
            s.World.Terrain = Floor((x, z) => x < 2 || z < 2 || x > 22 || z > 22 || (x * 7 + z * 13) % 23 == 0 && z != 8 && z != 12 ? TerrainCellKind.Block : TerrainCellKind.Floor);
            for (int i = 0; i < 3; i++) s.Dummy(9f + i * 3f, 12f, 10000f);
            var random = new System.Random(seed);
            for (int i = 0; i < 4; i++)
                for (int k = 0; k < 3; k++)
                {
                    s.World.Players[i].Kit.SetSpell(k, Spell(Lot3[(i * 3 + k + seed) % 8]));
                    foreach (var card in new[] { Salve, Fourche, "AUG_PRISM_ECHO", "AUG_PROJ_BOUNCE" }) s.World.Players[i].Kit.Place(Card(card), Carriers.Spell(k));
                }
            int casts = 0;
            var held = new int[4];
            s.Run(25f, t =>
            {
                for (int i = 0; i < 4; i++)
                {
                    if (t % 40 == i * 7) held[i] = random.Next(8);
                    float turn = (float)(random.NextDouble() * 0.4 + t * 0.02 + i);
                    var c = new PlayerCommand { Move = new Vector2(Mathf.Sin(turn), Mathf.Cos(turn)), Aim = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)), SpellsHeld = held[i] };
                    c.Spell = random.Next(40) == 0; c.Spell2 = random.Next(40) == 0; c.Spell3 = random.Next(40) == 0; c.Strike = random.Next(30) == 0; c.Dash = random.Next(120) == 0;
                    s.Next[i] = c;
                }
            });
            foreach (var e in s.Sink.Events) if (e.Kind == GameplayEventKind.Cast) casts++;
            Assert.Greater(casts, 20);
            foreach (var p in s.World.Players)
            {
                Assert.IsFalse(float.IsNaN(p.Position.x));
                if (p.State == PlayerLifeState.Alive) Assert.IsFalse(s.World.Terrain.IsBlocked(Mathf.FloorToInt(p.Position.x), Mathf.FloorToInt(p.Position.z), p.Position.y + 0.1f, p.Position.y + 0.9f, out _), "inside a wall " + p.Position);
            }
            s.Run(16f);
            Assert.AreEqual(0, s.World.Snares.Count + s.World.Sliders.Count + s.World.WindShifts.Count + s.World.Sosies.Count + s.World.Chunks.Count + s.World.Surfs.Count + s.World.LateShadows.Count + s.World.Rolls.Count);
        }

        [Test]
        public void Lot3_TheSameTwice([ValueSource(nameof(Lot3))] string spell)
        {
            string Trace()
            {
                var s = Play(spell, Salve, Fourche, "AUG_PROJ_BOUNCE", "AUG_PROJ_SEEK");
                var b = new StringBuilder();
                foreach (var e in s.Sink.Events) b.Append(e.Kind).Append(e.PlayerId).Append(e.OtherId).Append(e.Position.ToString("F4")).Append(e.Amount.ToString("F3")).Append('\n');
                foreach (var p in s.World.Players) b.Append(p.Position.ToString("F4")).Append(p.Health);
                return b.ToString();
            }
            Assert.AreEqual(Trace(), Trace());
        }
    }
}
