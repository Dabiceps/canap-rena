using System;
using System.Collections.Generic;
using CanapRena.Core;
using CanapRena.UI;
using UnityEngine;

namespace CanapRena.Match.Lobby
{
    /// <summary>
    /// Match settings screen model: map (Resources/Maps, plus random; may be empty), bots (4 players in all), events,
    /// target score. Writes <see cref="MatchSettings"/>; testable without a scene.
    /// </summary>
    public sealed class MatchSetup
    {
        public const int MaxScore = 10;
        public const string MapFolder = "Maps";

        public readonly struct Map
        {
            public readonly string Id, Name;
            public Map(string id, string name) { Id = id; Name = name; }
        }

        [Serializable] sealed class MapHeader { public string name = ""; public bool test; }

        readonly List<Map> _maps;
        readonly int _humans;
        int _map = -1; // -1 = random

        public int Bots { get; private set; }
        public bool Events { get; private set; }
        /// <summary>0 = the value of RoundTuning.</summary>
        public int Score { get; private set; }

        public MatchSetup(int humans, List<Map> maps)
        {
            _humans = Mathf.Clamp(humans, 1, LobbyRoster.MaxPlayers);
            _maps = maps ?? new List<Map>();
            // start from the previous choices (replay, change map)
            for (int i = 0; i < _maps.Count; i++)
                if (_maps[i].Id == MatchSettings.MapId) _map = i;
            Bots = Mathf.Clamp(Mathf.Max(MatchSettings.BotCount, _humans < LobbyRoster.MinToStart ? 1 : 0), 0, MaxBots);
            Events = MatchSettings.EventsEnabled;
            Score = Mathf.Clamp(MatchSettings.TargetScore, 0, MaxScore);
        }

        public static List<Map> LoadMaps()
        {
            var list = new List<Map>();
            var assets = Resources.LoadAll<TextAsset>(MapFolder);
            Array.Sort(assets, (a, b) => string.CompareOrdinal(a.name, b.name));
            foreach (var asset in assets)
            {
                var header = new MapHeader();
                try { JsonUtility.FromJsonOverwrite(asset.text, header); }
                catch (ArgumentException e) { Debug.LogWarning($"[MatchSetup] map {asset.name}: {e.Message}"); continue; }
                if (header.test) continue; // a test ground: no look of its own, never offered nor drawn
                list.Add(new Map(asset.name, string.IsNullOrEmpty(header.name) ? asset.name : header.name));
            }
            return list;
        }

        public int MaxBots => LobbyRoster.MaxPlayers - _humans;
        public bool CanStart => _humans + Bots >= LobbyRoster.MinToStart;
        /// <summary>Text of the map row.</summary>
        /// <summary>Id of the selected map, empty for random.</summary>
        public string MapId => _map < 0 || _map >= _maps.Count ? "" : _maps[_map].Id;

        public string MapLabel => _maps.Count == 0 ? UiStrings.MapDefault : _map < 0 ? UiStrings.MapRandom : _maps[_map].Name;

        public void StepMap(int step)
        {
            if (_maps.Count > 0) _map = Wrap(_map + 1 + step, _maps.Count + 1) - 1; // + random
        }

        public void StepBots(int step) => Bots = Wrap(Bots + step, MaxBots + 1);
        public void ToggleEvents() => Events = !Events;
        public void StepScore(int step) => Score = Wrap(Score + step, MaxScore + 1);

        static int Wrap(int value, int count) => (value % count + count) % count;

        /// <summary>Writes MatchSettings; a random map is drawn now.</summary>
        public void Apply()
        {
            MatchSettings.MapId = _maps.Count == 0 ? "" : _maps[_map >= 0 ? _map : UnityEngine.Random.Range(0, _maps.Count)].Id;
            MatchSettings.BotCount = Bots;
            MatchSettings.EventsEnabled = Events;
            MatchSettings.TargetScore = Score;
        }
    }
}
