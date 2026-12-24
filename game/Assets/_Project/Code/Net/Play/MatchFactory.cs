using System.Collections.Generic;
using CanapRena.AI;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using CanapRena.Level;
using CanapRena.Net.State;
using UnityEngine;

namespace CanapRena.Net.Play
{
    /// <summary>Builds a match without any scene: what the network tests play, with the real map, data and rules.</summary>
    public static class MatchFactory
    {
        public static MatchSimulation Create(MatchRecipe recipe, PlayerTuning playerTuning, RoundTuning roundTuning, float stepSeconds,
            IGameplayEventSink events = null, IRoundEventSink roundEvents = null)
        {
            var map = ArenaMap.Parse(Resources.Load<TextAsset>("Maps/" + recipe.MapId).text);
            var tuning = Object.Instantiate(roundTuning);
            tuning.name = roundTuning.name;
            if (!float.IsNaN(map.CollapseInterval)) tuning.ringInterval = map.CollapseInterval;
            if (!float.IsNaN(map.CollapseAnnounce)) tuning.ringAnnounceLead = map.CollapseAnnounce;

            var world = new GameplayWorld(null, events) { Terrain = ArenaTerrain.Build(map), Reactions = Resources.Load<ReactionTable>("ReactionTable") };
            var round = new RoundController(world, tuning, roundEvents);
            if (recipe.Events) round.ConfigureEvents(new ArenaEventDirector(world, recipe.Seed));
            var cards = AugmentationRegistry.Discover().All;
            var rules = AssetDiscovery.FindAll<SynergyRule>();
            rules.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            round.ConfigureDraft(cards, recipe.Seed, new SeededRandomDraftChooser(recipe.Seed), rules);
            round.ConfigureKit(KitCatalog.Weapons(), KitCatalog.DraftSpells());
            if (!MatchRules.RogueliteLayer) round.ConfigurePicks(2); // as MatchHost.ConfigureDraft
            else
            {
                round.ConfigureMorphs(MorphCatalog.Coded());
                round.ConfigureRules(MatchRules.Draw(recipe.Seed, LawCatalog.Coded()));
            }

            var ids = new List<int>();
            var spawns = new List<Vector3>();
            var yaws = new List<float>();
            var bots = new BotBrain[recipe.Players];
            for (int i = 0; i < recipe.Players; i++)
            {
                var spawn = map.Spawns[i % map.Spawns.Count];
                spawns.Add(map.SpawnPosition(spawn));
                yaws.Add(spawn.YawDegrees);
                ids.Add(world.AddPlayer(playerTuning, map.SpawnPosition(spawn)).Id);
                if (i >= recipe.Humans) bots[i] = new BotBrain(recipe.Seed + 104729 * (i + 1));
                else round.SetDraftManual(i, true);
            }
            int target = MatchSettings.TargetScore;
            MatchSettings.TargetScore = recipe.TargetScore; // read by StartMatch
            round.StartMatch(spawns, ids, map.CollapseRings != null && map.CollapseRings.Count > 0 ? map.CollapseRings : null, yaws);
            MatchSettings.TargetScore = target;
            return new MatchSimulation(world, round, bots, recipe.Seed, stepSeconds, Catalog(tuning, playerTuning, events, roundEvents));
        }

        /// <summary>The constants a match points at, by name: every data asset, whatever its type.</summary>
        public static StateCatalog Catalog(RoundTuning roundTuning, PlayerTuning playerTuning, params object[] local)
        {
            var catalog = new StateCatalog();
            foreach (var asset in AssetDiscovery.FindAll<AugmentationDefinition>()) catalog.AddAsset(asset);
            foreach (var asset in AssetDiscovery.FindAll<SynergyRule>()) catalog.AddAsset(asset);
            foreach (var asset in AssetDiscovery.FindAll<ResolutionPhase>()) catalog.AddAsset(asset);
            foreach (var asset in KitCatalog.Weapons()) catalog.AddAsset(asset);
            foreach (var asset in KitCatalog.Spells()) catalog.AddAsset(asset);
            catalog.AddAsset(Resources.Load<ReactionTable>("ReactionTable"));
            foreach (var morph in MorphCatalog.All) catalog.AddShared(morph, morph.Id);
            catalog.AddShared(MatchRules.Open, "open"); // compared by reference
            catalog.AddAsset(roundTuning);
            catalog.AddAsset(playerTuning);
            foreach (var o in local) catalog.AddLocal(o);
            return catalog;
        }
    }
}
