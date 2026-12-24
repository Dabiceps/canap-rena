using System.Collections.Generic;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>First lot of SORTS_V3, with the real assets. Per spell: what it does, its defence, a repetition card and a touch card.</summary>
    public sealed partial class SpellLotTests
    {
        const float Dt = GameplayTestFactory.Dt;
        const float Full = 1000f;
        static AugmentationRegistry _registry;

        static SpellDefinition Spell(string id)
        {
            foreach (var s in KitCatalog.Spells()) if (s.id == id) return s;
            Assert.Fail("missing spell " + id);
            return null;
        }

        static AugmentationDefinition Card(string id)
        {
            _registry = _registry ?? AugmentationRegistry.Discover();
            Assert.IsTrue(_registry.TryGet(id, out var card), id);
            return card;
        }

        /// <summary>A world with real asset spells: the caster (1000 HP) stands at the origin of an open floor.</summary>
        sealed class Scene
        {
            public readonly RecordingGameplaySink Sink = new RecordingGameplaySink();
            public readonly GameplayWorld World;
            public readonly PlayerSimulation Hero;
            public PlayerCommand[] Next = new PlayerCommand[8];

            public Scene(string spell, params string[] cards)
            {
                World = GameplayTestFactory.World(null, Sink);
                Hero = Dummy(0f, 0f);
                if (spell != null) Hero.Kit.SetSpell(0, Spell(spell));
                foreach (var id in cards) Assert.IsTrue(Hero.Kit.Place(Card(id), Carrier.Spell1), id + " must fit on " + spell);
            }

            public PlayerSimulation Dummy(float x, float z, float health = Full)
            {
                var tuning = GameplayTestFactory.Tuning();
                tuning.maxHealth = health;
                return World.AddPlayer(tuning, new Vector3(x, 0f, z));
            }

            /// <summary>One press of the spell, aimed at (x, z).</summary>
            public void Press(float x = 0f, float z = 1f)
            {
                Next[0].Spell = true;
                Next[0].Aim = new Vector2(x, z).normalized;
            }

            public void Run(float seconds, System.Action<int> each = null)
            {
                int n = Mathf.RoundToInt(seconds / Dt);
                for (int t = 0; t < n; t++)
                {
                    each?.Invoke(t);
                    for (int i = 0; i < World.Players.Count; i++)
                    {
                        if (i == 0 && Next[0].Aim == Vector2.zero) Next[0].Aim = new Vector2(0f, 1f);
                        World.SetCommand(i, Next[i]);
                        Next[i] = default;
                    }
                    World.Step(Dt);
                }
            }

            public int Count(GameplayEventKind kind, int other = -2)
            {
                int n = 0;
                foreach (var e in Sink.Events) if (e.Kind == kind && (other == -2 || e.OtherId == other)) n++;
                return n;
            }

            /// <summary>Damage of the blows received by this player (without burns and other ticks).</summary>
            public float Blows(PlayerSimulation target)
            {
                float sum = 0f;
                foreach (var e in Sink.Events) if (e.Kind == GameplayEventKind.Hit && e.OtherId == target.Id) sum += e.Amount;
                return sum;
            }
        }

        /// <summary>A 25 x 25 floor; the scene moves to its middle.</summary>
        static GridTerrain Floor(System.Func<int, int, TerrainCellKind> kind = null, float blockHeight = 3f)
        {
            const int size = 25;
            var cells = new TerrainCellKind[size * size];
            var heights = new float[size * size];
            for (int z = 0; z < size; z++)
                for (int x = 0; x < size; x++)
                {
                    cells[z * size + x] = kind != null ? kind(x, z) : TerrainCellKind.Floor;
                    if (cells[z * size + x] == TerrainCellKind.Block) heights[z * size + x] = blockHeight;
                }
            return new GridTerrain(size, size, cells, new int[size * size], heights);
        }

        // ---- Pic fendu ----

        [Test]
        public void SplitSpike_BreaksOnTheFirst_ShardsHitWhoStandsBehind()
        {
            var s = new Scene("SPELL_SPLIT_SPIKE");
            var front = s.Dummy(0f, 3f);
            var behind = s.Dummy(0f, 5.5f);
            var diagonal = s.Dummy(0.9f, 5.8f);
            s.Press();
            s.Run(0.8f);
            Assert.AreEqual(10f, s.Blows(front), 0.01f, "the spike, never its own shards");
            Assert.AreEqual(8f, s.Blows(behind), 0.01f, "one shard only");
            Assert.AreEqual(8f, s.Blows(diagonal), 0.01f, "the fan opens at 20 degrees");
            Assert.AreEqual(3f, s.Sink.Events.Find(e => e.Kind == GameplayEventKind.SpellMoment).Amount);
        }

        [Test]
        public void SplitSpike_OnAChilledTarget_FiveShards()
        {
            var s = new Scene("SPELL_SPLIT_SPIKE");
            var front = s.Dummy(0f, 3f);
            s.World.ApplyStatus(new StatusRequest { SourceId = 0, TargetId = front.Id, StatusId = "frost", Tags = AugTag.FROST, Duration = 2f, SlowPerStack = 0.12f, MaxStacks = 3, LockDuration = 0.8f });
            s.Press();
            s.Run(0.5f);
            Assert.AreEqual(5f, s.Sink.Events.Find(e => e.Kind == GameplayEventKind.SpellMoment).Amount);
        }

        [Test]
        public void SplitSpike_Dodged_NothingHappens_AndAParrySendsItBack()
        {
            var s = new Scene("SPELL_SPLIT_SPIKE");
            var aside = s.Dummy(1.2f, 3f);
            s.Press();
            s.Run(0.8f);
            Assert.AreEqual(Full, aside.Health);
            Assert.AreEqual(0, s.Count(GameplayEventKind.SpellMoment), "a miss leaves nothing");

            s = new Scene("SPELL_SPLIT_SPIKE");
            var parrier = s.Dummy(0f, 3f);
            s.Press();
            s.Run(0.8f, t => { if (t == 8) s.Next[1].Parry = true; });
            Assert.AreEqual(Full, parrier.Health);
            Assert.AreEqual(10f, s.Blows(s.Hero), 0.01f);
        }

        [Test]
        public void SplitSpike_WithEcho_BreaksTwice()
        {
            var s = new Scene("SPELL_SPLIT_SPIKE", "AUG_PRISM_ECHO");
            s.Dummy(0f, 3f);
            s.Press();
            s.Run(1.2f);
            Assert.AreEqual(2, s.Count(GameplayEventKind.SpellMoment));
        }

        [Test]
        public void SplitSpike_WithHollowCharge_ExplodesOnTheTouched_OnceNotPerShard()
        {
            var s = new Scene("SPELL_SPLIT_SPIKE", "AUG_PROJ_EXPLODE");
            var front = s.Dummy(0f, 3f);
            s.Dummy(0f, 5.8f);
            s.Press();
            s.Run(0.8f);
            Assert.AreEqual(1, s.Count(GameplayEventKind.Explosion));
            Assert.Greater(s.Blows(front), 10f);
        }

        // ---- Vague ----

        [Test]
        public void Wave_CarriesEveryoneInFront_TwoAndAHalfMetres()
        {
            var s = new Scene("SPELL_WAVE");
            var middle = s.Dummy(0f, 3f);
            var edge = s.Dummy(1.4f, 4f);
            var aside = s.Dummy(2.4f, 3f);
            var tooFar = s.Dummy(0f, 7.5f);
            s.Press();
            s.Run(1.5f);
            Assert.AreEqual(5f, s.Blows(middle), 0.01f);
            Assert.AreEqual(5f, s.Blows(edge), 0.01f);
            Assert.AreEqual(5.7f, middle.Position.z, 0.25f, "2.5 m farther, a little more with the health just lost");
            Assert.AreEqual(Full, aside.Health, "3 m wide, no more");
            Assert.AreEqual(Full, tooFar.Health, "5 m and it is over");
        }

        [Test]
        public void Wave_ABlockShelters_AndADashGoesThrough()
        {
            var s = new Scene("SPELL_WAVE");
            s.World.Terrain = Floor((x, z) => x == 12 && z == 12 ? TerrainCellKind.Block : TerrainCellKind.Floor);
            s.Hero.Teleport(new Vector3(12.5f, 0f, 10f));
            var sheltered = s.Dummy(12.5f, 13.6f);
            var beside = s.Dummy(13.9f, 13.6f);
            s.Press();
            s.Run(1f);
            Assert.AreEqual(Full, sheltered.Health, "behind the block");
            Assert.AreEqual(Full - 5f, beside.Health, 0.01f, "the rest of the wave goes on");

            s = new Scene("SPELL_WAVE");
            var dasher = s.Dummy(0f, 3f);
            s.Press();
            s.Run(1f, t => { if (t == 20) { s.Next[1].Dash = true; s.Next[1].Move = new Vector2(0f, -1f); } });
            Assert.AreEqual(Full, dasher.Health, "crossed while dashing");
        }

        [Test]
        public void Wave_WithEcho_ComesBackOnThePlace_WithGrapple_BringsThemToYou()
        {
            var s = new Scene("SPELL_WAVE", "AUG_PRISM_ECHO");
            var b = s.Dummy(0f, 2f);
            s.Dummy(0f, 4f);
            s.Press();
            s.Run(1.2f);
            Assert.GreaterOrEqual(s.Count(GameplayEventKind.Explosion), 1, "the echo of the contact");

            s = new Scene("SPELL_WAVE", "AUG_GRAPPLE");
            b = s.Dummy(0f, 3f);
            s.Press();
            s.Run(1.2f);
            Assert.Less(b.Position.z, 2.5f, "pulled instead of pushed");
        }

        // ---- Tornade ----

        [Test]
        public void Tornado_DrawsALittle_ThenItsCoreSpitsToTheSide()
        {
            var s = new Scene("SPELL_TORNADO");
            var near = s.Dummy(2.6f, 4f);
            var onTheWay = s.Dummy(0.2f, 6f);
            s.Press();
            s.Run(1f);
            Assert.Less(near.Position.x, 2.5f, "drawn, slowly");
            Assert.Greater(near.Position.x, 0.8f, "never a trap");
            s.Run(2.2f);
            Assert.AreEqual(8f, s.Blows(onTheWay), 0.01f, "once");
            Assert.Greater(Mathf.Abs(onTheWay.Position.x), 1.2f, "spat out to the side");
        }

        [Test]
        public void Tornado_WalkingAwayIsEnough_AndItsCasterIsSafe()
        {
            var s = new Scene("SPELL_TORNADO");
            var walker = s.Dummy(0.3f, 4f);
            s.Press();
            s.Run(3f, t => s.Next[1].Move = new Vector2(1f, 0f));
            Assert.AreEqual(Full, walker.Health);
            Assert.AreEqual(Full, s.Hero.Health);
            Assert.AreEqual(0f, s.Hero.Position.magnitude, 0.01f);
        }

        [Test]
        public void Tornado_BendsAShot()
        {
            var s = new Scene("SPELL_TORNADO");
            var shooter = s.Dummy(-6f, 5f);
            shooter.Kit.SetSpell(0, Spell("SPELL_FIREBALL"));
            var far = s.Dummy(6f, 5f);
            s.Press();
            s.Run(2f, t => { if (t == 100) { s.Next[1].Spell = true; s.Next[1].Aim = new Vector2(1f, 0f); } });
            Assert.AreEqual(Full, far.Health, "the ball was turned away");
        }

        [Test]
        public void Tornado_WithRicochet_ReachesTheNext_WithLifesteal_HealsTheCaster()
        {
            var s = new Scene("SPELL_TORNADO", "AUG_PROJ_BOUNCE", "AUG_DEF_VAMP");
            var taken = s.Dummy(0f, 3f);
            var next = s.Dummy(2.4f, 4.5f);
            s.World.DamageSelf(s.Hero.Id, 100f, AugTag.None);
            s.Press();
            s.Run(1.5f);
            Assert.Greater(s.Blows(taken), 0f);
            Assert.Greater(s.Blows(next), 0f, "the ricochet");
            Assert.Greater(s.Hero.Health, Full - 100f, "healed by the blow");
        }

        /// <summary>Client, 2026-12-24: Ricochet on the Tornado showed nothing. It really bounces, off a wall and off a block, and takes again who it took.</summary>
        [Test]
        public void Tornado_WithRicochet_ComesBackFromAWall_AndAlongAnother([Values(false, true)] bool aslant)
        {
            var middle = new Vector3(12.5f, 0f, 12.5f);
            foreach (bool card in new[] { false, true })
            {
                var s = card ? new Scene("SPELL_TORNADO", "AUG_PROJ_BOUNCE") : new Scene("SPELL_TORNADO");
                s.World.Terrain = Floor((x, z) => z >= 17 ? TerrainCellKind.Block : TerrainCellKind.Floor);
                s.Hero.Teleport(middle);
                var hit = s.Dummy(0f, 0f); hit.Teleport(middle + new Vector3(aslant ? 6f : 0f, 0f, aslant ? 0f : 1.6f));
                s.Press(aslant ? 1f : 0f, 1f);
                float furthest = 0f, back = 99f, drift = 0f; int turns = 0; Vector3 way = Vector3.zero;
                s.Run(5f, t =>
                {
                    if (!aslant && hit.Position.x != middle.x && t % 100 == 99) hit.Teleport(middle + new Vector3(0f, 0f, 1.6f));
                    foreach (var w in s.World.Tornadoes)
                    {
                        if (way != Vector3.zero && Vector3.Angle(way, w.Direction) > 5f) { turns++; back = 99f; }
                        way = w.Direction;
                        furthest = Mathf.Max(furthest, w.Position.z); back = Mathf.Min(back, w.Position.z); drift = Mathf.Max(drift, w.Position.x);
                    }
                });
                Assert.Less(furthest, 17f, "never in the wall");
                Assert.AreEqual(card ? 1 : 0, Mathf.Min(turns, 1), "it turns only with the card");
                if (!card) continue;
                Assert.Less(back, furthest - 3f, "and comes well back");
                Assert.AreEqual(turns, s.Count(GameplayEventKind.SpellMoment) - s.Count(GameplayEventKind.Hit, hit.Id), "each rebound is shown");
                if (aslant) Assert.Greater(drift, middle.x + 4.5f, "along the wall it keeps its way");
                else Assert.GreaterOrEqual(s.Count(GameplayEventKind.Hit, hit.Id), 2, "taken again on the way back");
            }
        }

        // ---- Zigzag ----

        [Test]
        public void Zigzag_TurnsThreeTimesWhereYouAim_AndHitsHarderEachTime()
        {
            var s = new Scene("SPELL_ZIGZAG");
            var straight = s.Dummy(0f, 6f);
            var target = s.Dummy(3f, 5f); // forward, right, forward, right
            s.Press();
            s.Run(1.5f, t =>
            {
                if (t == 22) s.Press(1f, 0f);
                if (t == 40) s.Press(0f, 1f);
                if (t == 73) s.Press(1f, 0f);
                if (t == 85) s.Press(0f, -1f); // a fourth press: nothing left to turn
            });
            Assert.AreEqual(3, s.Count(GameplayEventKind.SpellMoment, -1), "three turns, no more");
            Assert.AreEqual(Full, straight.Health);
            Assert.AreEqual(22f + 4f, s.Blows(target), 0.01f, "10 + 3 x 4, then the arc that comes back (nobody near)");
        }

        [Test]
        public void Zigzag_TheCasterWalksMeanwhile_AndThePressIsNotRefused()
        {
            var s = new Scene("SPELL_ZIGZAG");
            s.Press();
            s.Run(0.8f, t => { s.Next[0].Move = new Vector2(-1f, 0f); if (t == 40) s.Press(1f, 0f); });
            Assert.Less(s.Hero.Position.x, -1f);
            Assert.AreEqual(0, s.Count(GameplayEventKind.PressRefused));
            s.Run(1.2f);
            s.Press();
            s.Run(0.1f);
            Assert.AreEqual(1, s.Count(GameplayEventKind.PressRefused), "once it is gone, the recharge counts again");
        }

        [Test]
        public void Zigzag_ABlockStopsIt_AParryTakesItOver()
        {
            var s = new Scene("SPELL_ZIGZAG");
            s.World.Terrain = Floor((x, z) => z == 12 ? TerrainCellKind.Block : TerrainCellKind.Floor);
            s.Hero.Teleport(new Vector3(12.5f, 0f, 10f));
            var behind = s.Dummy(12.5f, 14f);
            s.Press();
            s.Run(1.6f);
            Assert.AreEqual(Full, behind.Health);

            s = new Scene("SPELL_ZIGZAG");
            var parrier = s.Dummy(0f, 4f);
            s.Press();
            s.Run(1.6f, t => { if (t == 32) s.Next[1].Parry = true; if (t == 50) s.Press(1f, 0f); });
            Assert.AreEqual(Full, parrier.Health);
            Assert.AreEqual(10f, s.Blows(s.Hero), 0.01f, "it comes back, and no longer obeys");
        }

        [Test]
        public void Zigzag_WithMulti_EveryTurnShoots_WithHollowCharge_EveryTurnExplodes()
        {
            var s = new Scene("SPELL_ZIGZAG", "AUG_PROJ_EXPLODE");
            s.Press();
            s.Run(0.6f, t => { if (t == 20) s.Press(1f, 0f); if (t == 40) s.Press(0f, 1f); });
            Assert.AreEqual(2, s.Count(GameplayEventKind.Explosion));

            s = new Scene("SPELL_ZIGZAG", "AUG_PROJ_MULTI");
            s.Press();
            s.Run(0.3f);
            int before = s.World.Projectiles.Count;
            s.Press(1f, 0f);
            s.Run(0.05f);
            Assert.Greater(s.World.Projectiles.Count, before);
        }

        // ---- Muraille ----

        static Scene WallScene(params string[] cards)
        {
            var s = new Scene("SPELL_WALL", cards);
            s.World.Terrain = Floor();
            s.Hero.Teleport(new Vector3(12.5f, 0f, 10.5f));
            return s;
        }

        [Test]
        public void Wall_IsACover_ThenFallsForwardOnTheSecondPress()
        {
            var s = WallScene();
            var front = s.Dummy(12.5f, 14f);
            front.Kit.SetSpell(0, Spell("SPELL_FIREBALL"));
            var side = s.Dummy(15.5f, 13.5f);
            s.Press();
            s.Run(1f, t => { if (t == 20) { s.Next[1].Spell = true; s.Next[1].Aim = new Vector2(0f, -1f); } });
            Assert.AreEqual(Full, s.Hero.Health, "the wall took the ball");
            for (int x = 11; x <= 13; x++) Assert.AreEqual(TemporaryKind.Pillar, s.World.Terrain.TemporaryAt(x, 12), "three cells, two metres ahead");
            s.Press();
            s.Run(0.35f);
            Assert.AreEqual(Full, front.Health, "announced for 0.4 s");
            s.Run(0.2f);
            Assert.AreEqual(18f, s.Blows(front), 0.01f);
            Assert.AreEqual(Full, side.Health);
            Assert.AreEqual(TemporaryKind.None, s.World.Terrain.TemporaryAt(12, 12), "it is no longer standing");
            Assert.AreEqual(0, s.Count(GameplayEventKind.PressRefused));
        }

        [Test]
        public void Wall_LeavingItsFrontIsEnough_AndItGoesAwayAfterFiveSeconds()
        {
            var s = WallScene();
            var front = s.Dummy(12.5f, 14f);
            s.Press();
            s.Run(0.2f);
            s.Press();
            s.Run(0.8f, t => s.Next[1].Move = new Vector2(0f, 1f));
            Assert.AreEqual(Full, front.Health, "walked out during the warning");

            s = WallScene();
            s.Press();
            s.Run(5.2f);
            Assert.AreEqual(0, s.World.Walls.Count);
            Assert.AreEqual(TemporaryKind.None, s.World.Terrain.TemporaryAt(12, 12));
        }

        [Test]
        public void Wall_WithEcho_StrikesThePlaceAgain_WithFrost_ChillsTheTouched()
        {
            var s = WallScene("AUG_PRISM_ECHO", "AUG_ELEM_FROST");
            var front = s.Dummy(12.5f, 14f);
            s.Press();
            s.Run(0.2f);
            s.Press();
            s.Run(0.5f);
            Assert.IsTrue(front.Statuses.HasTag(AugTag.FROST));
            float once = s.Blows(front);
            s.Run(0.5f);
            Assert.Greater(s.Blows(front), once, "the echo");
        }

        // ---- Vis-à-vis ----

        static WeaponDefinition Weapon(string id)
        {
            foreach (var w in KitCatalog.Weapons()) if (w.id == id) return w;
            Assert.Fail("missing weapon " + id);
            return null;
        }

        static Scene ShadowScene(string weapon, params string[] cards)
        {
            var s = new Scene("SPELL_SHADOW_OPPOSITE", cards);
            s.Hero.Kit.SetWeapon(Weapon(weapon));
            return s;
        }

        [Test]
        public void Opposite_MirrorsTheStepsAndHalfTheBlow()
        {
            var s = ShadowScene("WEAPON_LIGHT");
            var between = s.Dummy(0f, 3.6f);
            s.Press();
            s.Run(0.05f);
            var shadow = s.World.Shadows[0];
            Assert.AreEqual(5f, shadow.Position.z, 0.05f);
            Assert.Less(shadow.Facing.z, -0.99f, "it faces you");
            s.Next[0].Strike = true;
            s.Run(0.3f);
            Assert.AreEqual(6f, s.Blows(between), 0.01f, "half of 12, the caster is too far to touch");
            s.Run(0.3f, t => s.Next[0].Move = new Vector2(1f, 0f));
            Assert.AreEqual(s.Hero.Position.x, shadow.Position.x, 0.05f, "you go to the side, it comes to face you");
            float z = shadow.Position.z;
            s.Run(0.3f, t => s.Next[0].Move = new Vector2(0f, 1f));
            Assert.Less(shadow.Position.z, z - 0.5f, "you come closer, so does it");
            s.Run(4f);
            Assert.AreEqual(0, s.World.Shadows.Count, "four seconds");
        }

        [Test]
        public void Opposite_EveryWeaponIsMirrored()
        {
            foreach (var weapon in KitCatalog.Weapons())
            {
                var s = ShadowScene(weapon.id);
                var between = s.Dummy(0f, 4.2f);
                s.Hero.Teleport(new Vector3(0f, 0f, -3f)); // the shot of the caster itself comes from the front and stops on the first body
                var shield = s.Dummy(0f, -1.2f);
                s.Hero.Teleport(new Vector3(0f, 0f, 0f));
                shield.Teleport(new Vector3(0f, 0f, 1.6f));
                s.Press();
                s.Run(0.05f);
                s.Next[0].Strike = true;
                s.Run(0.8f);
                Assert.Greater(s.Count(GameplayEventKind.ShadowStrike), 0, weapon.id);
                Assert.Greater(s.Blows(between), 0f, weapon.id + " of the shadow must touch");
            }
        }

        [Test]
        public void Opposite_BreaksInOneBlow_AndIsStoppedByTheVoid()
        {
            var s = ShadowScene("WEAPON_LIGHT");
            var enemy = s.Dummy(0f, 6.2f);
            s.Press();
            s.Run(0.05f);
            s.Next[1].Strike = true;
            s.Next[1].Aim = new Vector2(0f, -1f);
            s.Run(0.3f);
            Assert.AreEqual(0, s.World.Shadows.Count);
            Assert.AreEqual(1, s.Count(GameplayEventKind.ShadowBroken));

            s = ShadowScene("WEAPON_LIGHT");
            s.World.Terrain = Floor((x, z) => x > 14 ? TerrainCellKind.Void : TerrainCellKind.Floor);
            s.Hero.Teleport(new Vector3(12.5f, 0f, 5f));
            s.Press();
            s.Run(0.05f);
            s.Run(1.2f, t => s.Next[0].Move = new Vector2(s.Hero.Position.x < 14.5f ? 1f : 0f, 0f));
            Assert.Less(s.World.Shadows[0].Position.x, 15f);
        }

        [Test]
        public void Opposite_NeverCopiesAnotherShadow()
        {
            var s = ShadowScene("WEAPON_LIGHT");
            var other = s.Dummy(0f, 5f);
            other.Kit.SetWeapon(Weapon("WEAPON_LIGHT"));
            other.Kit.SetSpell(0, Spell("SPELL_SHADOW_OPPOSITE"));
            s.Press();
            s.Next[1].Spell = true;
            s.Next[1].Aim = new Vector2(1f, 0f);
            s.Run(0.05f);
            Assert.AreEqual(2, s.World.Shadows.Count);
            s.Next[0].Strike = true;
            s.Run(0.3f);
            Assert.AreEqual(1, s.Count(GameplayEventKind.ShadowStrike));
        }

        [Test]
        public void Opposite_WithEcho_RedoesItsBlow_WithSwap_ExchangesWithTheTouched()
        {
            var s = ShadowScene("WEAPON_LIGHT", "AUG_PRISM_ECHO");
            var between = s.Dummy(0f, 3.6f);
            s.Press();
            s.Run(0.05f);
            s.Next[0].Strike = true;
            s.Run(0.2f);
            float once = s.Blows(between);
            s.Run(0.5f);
            Assert.Greater(s.Blows(between), once);

            s = ShadowScene("WEAPON_LIGHT", "AUG_SWAP");
            between = s.Dummy(0f, 3.6f);
            s.Press();
            s.Run(0.05f);
            s.Next[0].Strike = true;
            s.Run(0.3f);
            Assert.Greater(s.Hero.Position.z, 3f, "you take the place of the one your shadow touched");
        }

        [Test]
        public void EverySpellOfTheLot_TakesEverySpellCard()
        {
            Card("AUG_ELEM_FROST");
            foreach (string id in Lot)
                foreach (var card in _registry.All)
                {
                    if (!card.transformation || (card.accepts & CarrierMask.Spell) == 0) continue;
                    if (card.momentRefused) continue; // BUILDS: the ball cards need a shot that flies
                    var s = new Scene(id);
                    Assert.IsTrue(s.Hero.Kit.CanPlace(card, Carrier.Spell1), card.id + " on " + id);
                }
        }

        static readonly string[] Lot = { "SPELL_SPLIT_SPIKE", "SPELL_WAVE", "SPELL_TORNADO", "SPELL_ZIGZAG", "SPELL_WALL", "SPELL_SHADOW_OPPOSITE" };
    }
}
