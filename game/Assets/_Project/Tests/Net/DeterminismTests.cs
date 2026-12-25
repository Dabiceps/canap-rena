using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using CanapRena.Gameplay;
using CanapRena.Net.Dev;
using CanapRena.Net.Play;
using CanapRena.Net.State;
using NUnit.Framework;

namespace CanapRena.Tests.Net
{
    /// <summary>
    /// The bet of the online play: same recipe, same inputs, same match, to the last bit. If one of these goes red after a change of the
    /// simulation, that change broke the online play: the message names the first field that differs.
    /// NET_TRACE=folder: the fingerprints are written there the first time, and compared by any later process.
    /// </summary>
    public sealed class DeterminismTests
    {
        const int MaxSteps = 45000; // 15 minutes of game
        static readonly string[] Maps = { "RUE", "ILOT", "DRAGON", "BARRAGE", "CARRIERE", "EPAVE", "RUE", "ILOT" };
        static readonly Coverage Seen = new Coverage();

        static MatchRecipe Recipe(int index) => new MatchRecipe { MapId = Maps[index], Seed = 100 + index, Humans = 4, Events = true, TargetScore = 3 };

        // Scripted fights end too soon for it: two matches have theirs early.
        static float SuddenDeath(int index) => index >= 6 ? 3f : 0f;

        [Test]
        public void TheRuntimeCanCopyStates() => Assert.IsNull(StateSupport.Error);

        [Test]
        public void AQueue_TravelsWithItsItems_NotWithItsArray()
        {
            var turned = new Queue<int>(4); // its first item is in the middle of the array, and the array is full
            for (int i = 1; i <= 4; i++) turned.Enqueue(i);
            turned.Dequeue(); turned.Dequeue(); turned.Enqueue(5); turned.Enqueue(6);
            var there = new Queue<int>(16);
            there.Enqueue(99);
            var catalog = new StateCatalog();
            new StateReader(catalog).Read(new StateWriter(catalog).Write(turned), there);
            Assert.AreEqual(new StateHasher(catalog).Compute(turned), new StateHasher(catalog).Compute(there));
            there.Enqueue(7);
            CollectionAssert.AreEqual(new[] { 3, 4, 5, 6, 7 }, there.ToArray());
            new StateReader(catalog).Read(new StateWriter(catalog).Write(there), turned); // grows
            turned.Enqueue(8);
            CollectionAssert.AreEqual(new[] { 3, 4, 5, 6, 7, 8 }, turned.ToArray());
        }

        [Test, Order(1)]
        public void TwoWorlds_SameInputs_SameStateAtEveryStep([Range(0, 7)] int index)
        {
            Seen.World = null;
            var a = new RiggedMatch(Recipe(index), Seen, SuddenDeath(index));
            var b = new RiggedMatch(Recipe(index), null, SuddenDeath(index));
            var players = new ScriptedPlayers(4, 900 + index);
            var inputs = new MatchInput[4];
            var trace = new List<ulong>();
            string constants = a.Match.Catalog.Values();
            while (!a.Match.IsOver && trace.Count < MaxSteps)
            {
                players.Play(a.Match, inputs);
                a.Step(inputs);
                b.Step(inputs);
                ulong left = a.Match.Fingerprint(), right = b.Match.Fingerprint();
                trace.Add(left);
                if (left != right) Assert.Fail($"step {trace.Count}, {a.Match.Round.Phase}, round {a.Match.Round.RoundNumber}:\n" + string.Join("\n", StateDumper.Differences(a.Match.Dump(), b.Match.Dump())));
            }
            Assert.Greater(trace.Count, 1000);
            Assert.AreEqual(constants, a.Match.Catalog.Values(), "a match never writes in the data assets");
            TestContext.WriteLine($"{Maps[index]} : {trace.Count} pas, {a.Match.Round.RoundNumber} rounds, fini {a.Match.IsOver}, empreinte finale {trace[trace.Count - 1]:X16}");
            CompareWithOtherProcess(index, trace);
        }

        static void CompareWithOtherProcess(int index, List<ulong> trace)
        {
            string folder = Environment.GetEnvironmentVariable("NET_TRACE");
            if (string.IsNullOrEmpty(folder)) return;
            Directory.CreateDirectory(folder);
            string file = Path.Combine(folder, "match-" + index + ".txt");
            var lines = trace.Select(h => h.ToString("X16")).ToArray();
            if (!File.Exists(file)) { File.WriteAllLines(file, lines); TestContext.WriteLine("trace written"); return; }
            var other = File.ReadAllLines(file);
            for (int i = 0; i < Math.Min(lines.Length, other.Length); i++) Assert.AreEqual(other[i], lines[i], "step " + (i + 1) + " of the other process");
            Assert.AreEqual(other.Length, lines.Length);
            TestContext.WriteLine("identical to the other process");
        }

        [Test, Order(2)]
        public void TheMatchesAbove_WentThroughEverything()
        {
            if (Seen.Weapons.Count == 0) Assert.Ignore("run with the matches above");
            TestContext.WriteLine("armes : " + string.Join(", ", Seen.Weapons));
            TestContext.WriteLine("sorts : " + string.Join(", ", Seen.Spells));
            TestContext.WriteLine("cartes choisies : " + Seen.Cards.Count);
            TestContext.WriteLine("moments : " + string.Join(", ", Seen.Moments));
            CollectionAssert.IsSubsetOf(KitCatalog.Weapons().Select(w => w.id), Seen.Weapons);
            CollectionAssert.IsSubsetOf(KitCatalog.DraftSpells().Select(s => s.id), Seen.Spells);
            for (int i = 1; i <= 6; i++) CollectionAssert.Contains(Seen.Moments, "Event " + (ArenaEventKind)i);
            foreach (var kind in new[] { RoundEventKind.SuddenDeathStarted, RoundEventKind.RingCollapsed, RoundEventKind.VoteResolved, RoundEventKind.Rerolled, RoundEventKind.DraftCarrierChosen })
                CollectionAssert.Contains(Seen.Moments, "Round " + kind);
        }

        /// <summary>Every few steps, one match is wrongly played 8 steps ahead, then put back: it must end like the one that never went wrong.</summary>
        [Test]
        public void GoingBack_ThenPlayingAgain_ChangesNothing([Range(0, 3)] int index)
        {
            var straight = new RiggedMatch(Recipe(index));
            var shaken = new RiggedMatch(Recipe(index));
            var players = new ScriptedPlayers(4, 900 + index);
            var wrong = new ScriptedPlayers(4, 5);
            var inputs = new MatchInput[4];
            var other = new MatchInput[4];
            var copy = new StateSnapshot(shaken.Match.Catalog);
            int steps = 0;
            for (; !straight.Match.IsOver && steps < MaxSteps; steps++)
            {
                if (steps % 5 == 0)
                {
                    shaken.Match.Save(copy);
                    ulong before = shaken.Match.Fingerprint();
                    for (int k = 0; k < 8; k++) { wrong.Play(shaken.Match, other); shaken.Match.Step(other); }
                    copy.Restore();
                    Assert.AreEqual(before, shaken.Match.Fingerprint(), "put back at step " + steps);
                }
                players.Play(straight.Match, inputs);
                straight.Step(inputs);
                shaken.Step(inputs);
                if (steps % 5 == 4 && straight.Match.Fingerprint() != shaken.Match.Fingerprint())
                    Assert.Fail($"step {steps}:\n" + string.Join("\n", StateDumper.Differences(straight.Match.Dump(), shaken.Match.Dump())));
            }
            TestContext.WriteLine($"{steps} pas, {steps / 5} retours en arrière de 8 pas");
        }

        static readonly (PropertyInfo List, FieldInfo Lineage)[] Families = typeof(GameplayWorld).GetProperties()
            .Where(p => p.PropertyType.IsGenericType && p.PropertyType.GetGenericTypeDefinition() == typeof(IReadOnlyList<>))
            .Select(p => (p, p.PropertyType.GetGenericArguments()[0].GetField("Lineage")))
            .Where(f => f.Item2 != null && f.p.Name != nameof(GameplayWorld.UnhandledSpawns)).ToArray();

        // A child of any spell: a shot, but also a tornado, a wave, a wall, a line, a shadow...
        static bool AChildIsOut(GameplayWorld world)
        {
            foreach (var (list, lineage) in Families)
                foreach (object o in (System.Collections.IEnumerable)list.GetValue(world))
                    if ((ulong)lineage.GetValue(o) != 0UL) return true;
            return false;
        }

        /// <summary>The same with six chained cards on each spell: children, lineages and launch numbers are born again in the same order.</summary>
        [TestCase(21), TestCase(22)]
        public void GoingBack_WithLoadedBuilds_ChangesNothing(int seed)
        {
            var recipe = new MatchRecipe { MapId = "RUE", Seed = seed, Humans = 4, Events = true, TargetScore = 3 };
            MatchSimulation Loaded()
            {
                var m = MatchFactory.Create(recipe, RiggedMatch.Data<PlayerTuning>("PLAYER_TUNING_DEFAULT"), RiggedMatch.Data<RoundTuning>("ROUND_TUNING_DEFAULT"), RiggedMatch.Dt);
                LoadedBuild.Give(m.World, seed, 6, seed - 21); // the two cases see the 21 spells
                return m;
            }
            var straight = Loaded();
            var shaken = Loaded();
            var players = new ScriptedPlayers(4, seed);
            var wrong = new ScriptedPlayers(4, 5);
            var inputs = new MatchInput[4];
            var other = new MatchInput[4];
            var copy = new StateSnapshot(shaken.Catalog);
            int steps = 0, most = 0, children = 0;
            for (; !straight.IsOver && steps < MaxSteps; steps++)
            {
                if (steps % 5 == 0)
                {
                    shaken.Save(copy);
                    for (int k = 0; k < 8; k++) { wrong.Play(shaken, other); shaken.Step(other); }
                    copy.Restore();
                }
                if (steps % 150 == 149) shaken.Read(straight.Write()); // every state of every spell can be sent
                players.Play(straight, inputs);
                straight.Step(inputs);
                shaken.Step(inputs);
                most = Math.Max(most, straight.World.Projectiles.Count);
                if (AChildIsOut(straight.World)) children++;
                if (steps % 5 == 4 && straight.Fingerprint() != shaken.Fingerprint())
                    Assert.Fail($"step {steps}:\n" + string.Join("\n", StateDumper.Differences(straight.Dump(), shaken.Dump())));
            }
            Assert.IsTrue(straight.IsOver);
            Assert.Greater(children, steps / 5, "children were out"); // measured: 1505 steps of 3417, 1644 of 4679
            TestContext.WriteLine($"{steps} pas, {steps / 5} retours, {most} projectiles au plus, enfants présents pendant {children} pas");
        }

        /// <summary>The spare wheel: a match that left the road gets the whole state of another one, and the two then stay together.</summary>
        [Test]
        public void AStateSent_PutsALostMatchBackOnTheRoad([Range(0, 1)] int index)
        {
            var good = new RiggedMatch(Recipe(index));
            var lost = new RiggedMatch(Recipe(index));
            var players = new ScriptedPlayers(4, 900 + index);
            var wrong = new ScriptedPlayers(4, 5);
            var inputs = new MatchInput[4];
            var other = new MatchInput[4];
            int sent = 0, largest = 0, deaf = 0;
            bool heard = false;
            for (int step = 0; !good.Match.IsOver && step < 12000; step++)
            {
                bool astray = step % 400 >= 300;
                players.Play(good.Match, inputs);
                if (astray) wrong.Play(lost.Match, other);
                if (step % 400 == 0) heard = false;
                heard |= astray && Listens(good.Match.Round);
                good.Step(inputs);
                lost.Step(astray ? other : inputs);
                if (step % 400 != 399) continue;
                if (!heard) { deaf++; Assert.AreEqual(good.Match.Fingerprint(), lost.Match.Fingerprint(), "a countdown, or a draft where everybody has chosen, listens to nobody"); continue; }
                Assert.AreNotEqual(good.Match.Fingerprint(), lost.Match.Fingerprint(), "the two matches really differ, step " + step + " " + good.Match.Round.Phase);
                var hero = lost.Match.World.GetPlayer(0);
                var packet = good.Match.Write();
                largest = Math.Max(largest, packet.Length);
                lost.Match.Read(packet);
                sent++;
                Assert.AreSame(hero, lost.Match.World.GetPlayer(0), "the screen keeps its players");
                if (good.Match.Fingerprint() != lost.Match.Fingerprint())
                    Assert.Fail($"step {step}:\n" + string.Join("\n", StateDumper.Differences(good.Match.Dump(), lost.Match.Dump())));
                lost.CatchUp(good);
            }
            Assert.AreEqual(good.Match.Round.RoundNumber, lost.Match.Round.RoundNumber);
            Assert.Greater(sent, 3);
            TestContext.WriteLine($"{sent} états envoyés, {deaf} comptes à rebours, le plus gros {largest / 1024} Ko");
        }

        /// <summary>A press can change the match: not during a countdown, nor in a draft once everybody has chosen.</summary>
        static bool Listens(RoundController round)
        {
            if (round.Phase == RoundPhase.Countdown) return false;
            if (round.Phase != RoundPhase.Draft) return true;
            for (int id = 0; id < 4; id++) { var draft = round.GetDraft(id); if (draft != null && !draft.Finished) return true; }
            return false;
        }

        [TestCase(0), TestCase(6)]
        public void Costs(int cardsPerSpell)
        {
            var rig = new RiggedMatch(Recipe(0));
            if (cardsPerSpell > 0) LoadedBuild.Give(rig.Match.World, 21, cardsPerSpell);
            var players = new ScriptedPlayers(4, 900);
            var inputs = new MatchInput[4];
            var copy = new StateSnapshot(rig.Match.Catalog);
            var copy2 = new StateSnapshot(rig.Match.Catalog);
            var step = new List<double>(); var save = new List<double>(); var restore = new List<double>(); var hash = new List<double>(); var back = new List<double>();
            var watch = new Stopwatch();
            double Time(Action action) { watch.Restart(); action(); return watch.Elapsed.TotalMilliseconds; }
            for (int i = 0; i < 12000 && !rig.Match.IsOver; i++)
            {
                players.Play(rig.Match, inputs);
                if (rig.Match.Round.RoundNumber < 2) { rig.Step(inputs); continue; }
                save.Add(Time(() => rig.Match.Save(copy)));
                hash.Add(Time(() => rig.Match.Fingerprint()));
                if (i % 10 == 0) back.Add(Time(() => { copy.Restore(); for (int k = 0; k < 8; k++) { rig.Match.Step(inputs); rig.Match.Save(copy2); } }));
                if (i % 10 == 0) copy.Restore();
                restore.Add(Time(copy.Restore));
                step.Add(Time(() => rig.Step(inputs)));
            }
            void Say(string what, List<double> v) { v.Sort(); TestContext.WriteLine($"{what} : moyenne {v.Average():0.000} ms, 99 % sous {v[(int)(v.Count * 0.99)]:0.000} ms, pire {v[v.Count - 1]:0.00} ms ({v.Count} mesures)"); }
            TestContext.WriteLine($"état : {copy.ObjectCount} objets, {copy.ByteCount / 1024} Ko");
            Say("un pas", step); Say("copie", save); Say("remise", restore); Say("empreinte", hash); Say("retour de 8 pas avec copies", back);
        }
    }
}
