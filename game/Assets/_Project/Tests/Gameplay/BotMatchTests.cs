using System.Collections.Generic;
using System.IO;
using System.Text;
using CanapRena.AI;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using CanapRena.Level;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>Four bots play whole matches on the real street map, with the real simulation, round loop, draft and vote.</summary>
    public sealed class BotMatchTests
    {
        const float Dt = 0.02f;
        const int MaxSteps = 60 * 60 * 50; // one hour of game

        sealed class Match : IGameplayEventSink, IRoundEventSink
        {
            public GameplayWorld World;
            public RoundController Round;
            public readonly StringBuilder Log = new StringBuilder();
            public readonly List<float> Durations = new List<float>();
            public readonly int[] Wins = new int[4];
            public int Casts, Steps, Hits, Falls, HealthDeaths, FallsAlone, Draws, Cards, Votes, Dashes;
            readonly bool[] _hurt = new bool[4];
            readonly System.Random _votes = new System.Random(7);

            public void OnGameplayEvent(in GameplayEvent e)
            {
                if (e.Kind == GameplayEventKind.Hit) { Hits++; if (e.PlayerId != e.OtherId) _hurt[e.OtherId] = true; }
                if (e.Kind == GameplayEventKind.Dash) Dashes++;
                if (e.Kind == GameplayEventKind.Cast) Casts++;
                if (e.Kind != GameplayEventKind.Death) return;
                if (e.Cause == DeathCause.Fall)
                {
                    Falls++;
                    if (e.OtherId < 0) FallsAlone++;
                }
                else HealthDeaths++;
            }

            public void OnRoundEvent(in RoundEvent e)
            {
                if (e.Kind == RoundEventKind.RoundWon || e.Kind == RoundEventKind.RoundDrawn)
                {
                    Durations.Add(Round.RoundTime);
                    if (e.Kind == RoundEventKind.RoundWon) Wins[e.PlayerId]++; else Draws++;
                    Log.AppendLine($"round {e.Round}: {(e.Kind == RoundEventKind.RoundWon ? "winner " + e.PlayerId : "drawn")} after {Round.RoundTime:0.0} s");
                }
                if (e.Kind == RoundEventKind.DraftCardChosen) Cards++;
                if (e.Kind == RoundEventKind.VoteOpened)
                {
                    for (int i = 0; i < 4; i++)
                        if (i != Round.CrownHolder && Round.VoteCards.Count > 0) { Round.CastVote(i, _votes.Next(Round.VoteCards.Count)); Votes++; }
                }
            }
        }

        static Match Play(int seed, string mapId = "RUE", bool kit = false)
        {
            var map = ArenaMap.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Resources/Maps/" + mapId + ".json")));
            var roundTuning = Object.Instantiate(AssetDatabase.LoadAssetAtPath<RoundTuning>("Assets/_Project/Data/Gameplay/ROUND_TUNING_DEFAULT.asset"));
            var tuning = AssetDatabase.LoadAssetAtPath<PlayerTuning>("Assets/_Project/Data/Gameplay/PLAYER_TUNING_DEFAULT.asset");
            if (!float.IsNaN(map.CollapseInterval)) roundTuning.ringInterval = map.CollapseInterval;
            if (!float.IsNaN(map.CollapseAnnounce)) roundTuning.ringAnnounceLead = map.CollapseAnnounce;

            var match = new Match();
            var world = match.World = GameplayTestFactory.World(sink: match);
            world.Reactions = Resources.Load<ReactionTable>("ReactionTable");
            world.Terrain = ArenaTerrain.Build(map);
            match.Round = new RoundController(world, roundTuning, match);
            var rules = AssetDiscovery.FindAll<SynergyRule>();
            match.Round.ConfigureDraft(AugmentationRegistry.Discover().All, seed, new SeededRandomDraftChooser(seed), rules);

            if (kit) match.Round.ConfigureKit(KitCatalog.Weapons(), KitCatalog.DraftSpells());
            var spawns = new List<Vector3>();
            var yaws = new List<float>();
            var ids = new List<int>();
            var bots = new BotBrain[4];
            for (int i = 0; i < 4; i++)
            {
                var spawn = map.Spawns[i % map.Spawns.Count];
                spawns.Add(map.SpawnPosition(spawn));
                yaws.Add(spawn.YawDegrees);
                ids.Add(world.AddPlayer(tuning, map.SpawnPosition(spawn)).Id);
                bots[i] = new BotBrain(seed + 104729 * (i + 1));
            }
            var rings = map.CollapseRings != null && map.CollapseRings.Count > 0 ? map.CollapseRings : null;
            match.Round.StartMatch(spawns, ids, rings, yaws);

            for (; match.Steps < MaxSteps && match.Round.Phase != RoundPhase.MatchEnd; match.Steps++)
            {
                for (int i = 0; i < 4; i++)
                {
                    var command = bots[i].Think(world, match.Round, world.GetPlayer(i), Dt);
                    world.SetCommand(i, match.Round.AcceptsInput ? command : default);
                }
                world.Step(Dt);
                match.Round.Step(Dt);
            }
            return match;
        }

        [Test]
        public void FourBots_PlayFullMatches_WithoutBlocking()
        {
            var report = new StringBuilder();
            foreach (int seed in new[] { 1, 2, 3, 4, 5 })
            {
                var match = Play(seed);
                float total = 0f;
                foreach (var d in match.Durations) total += d;
                report.AppendLine($"== seed {seed}: winner {match.Round.MatchWinnerId}, {match.Durations.Count} rounds, mean {total / Mathf.Max(1, match.Durations.Count):0.0} s, "
                    + $"wins {string.Join("/", match.Wins)}, draws {match.Draws}, deaths by health {match.HealthDeaths}, by fall {match.Falls} "
                    + $"(nobody credited {match.FallsAlone}), hits {match.Hits}, dashes {match.Dashes}, cards {match.Cards}, votes {match.Votes}");
                report.Append(match.Log);
                Directory.CreateDirectory("Logs");
                File.WriteAllText("Logs/bot-matches.txt", report.ToString());

                Assert.AreEqual(RoundPhase.MatchEnd, match.Round.Phase, "the match ends, seed " + seed);
                Assert.GreaterOrEqual(match.Round.MatchWinnerId, 0);
                Assert.Greater(match.Hits, 20, "bots fight");
            }
        }

        [Test]
        public void FourBots_WithTheKit_PlayWholeMatches_OnThreeMaps([Values("RUE", "ILOT", "DRAGON")] string mapId)
        {
            var report = new StringBuilder();
            foreach (int seed in new[] { 21, 22 })
            {
                var match = Play(seed, mapId, kit: true);
                report.AppendLine($"== {mapId} seed {seed}: winner {match.Round.MatchWinnerId}, {match.Durations.Count} rounds, hits {match.Hits}, casts {match.Casts}, cards {match.Cards}");
                var weapons = new List<string>();
                for (int i = 0; i < 4; i++) weapons.Add(match.World.GetPlayer(i).Kit.Weapon != null ? match.World.GetPlayer(i).Kit.Weapon.id : "none");
                report.AppendLine("weapons: " + string.Join(", ", weapons));
                Directory.CreateDirectory("Logs");
                File.WriteAllText("Logs/bot-matches-kit-" + mapId + ".txt", report.ToString());
                Assert.AreEqual(RoundPhase.MatchEnd, match.Round.Phase, "the match ends, " + mapId + " seed " + seed);
                Assert.GreaterOrEqual(match.Round.MatchWinnerId, 0);
                Assert.Greater(match.Hits, 20, "bots fight");
                Assert.Greater(match.Casts, 10, "bots cast and shoot");
                for (int i = 0; i < 4; i++) Assert.IsNotNull(match.World.GetPlayer(i).Kit.Weapon, "every bot picked a weapon");
            }
        }

        [Test]
        public void SameSeed_SameMatch()
        {
            var a = Play(11);
            var b = Play(11);
            Assert.AreEqual(a.Steps, b.Steps);
            Assert.AreEqual(a.Log.ToString(), b.Log.ToString());
        }
    }
}
