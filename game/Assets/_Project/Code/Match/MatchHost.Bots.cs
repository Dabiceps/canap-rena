using System;
using CanapRena.AI;
using CanapRena.Core;
using CanapRena.Gameplay;
using CanapRena.Match.Lobby;
using UnityEngine;

namespace CanapRena.Match
{
    /// <summary>
    /// Bots of MatchSettings.BotCount: they take the lobby slots left free by the humans (4 players at most), with a
    /// BotCommandSource instead of a device. Their draft is automatic (seeded), their vote leans toward the malus cards.
    /// </summary>
    public sealed partial class MatchHost
    {
        /// <summary>Weight of a malus card against 1 for the others in a bot vote (GDD 5).</summary>
        const int BotMalusVoteWeight = 3;

        [Tooltip("Test tool: bots added when MatchSettings.BotCount is 0 (no menu).")]
        [SerializeField, Range(0, 3)] int debugBots = 0;
        [Tooltip("Test tool: random map events even when MatchSettings.EventsEnabled is off.")]
        [SerializeField] bool debugEvents = false;
        [Tooltip("Weapon and spell choices at the start (KIT §2). Off until the choice screens exist; the keys of the debug draft still work.")]
        [SerializeField] bool useKit = false;

        int _botMask; // bit i = players[i] is a bot

        /// <summary>True when players[index] is played by the computer.</summary>
        public bool IsBot(int index) => index >= 0 && (_botMask & (1 << index)) != 0;

        int RequestedBots => Mathf.Clamp(Mathf.Max(MatchSettings.BotCount, debugBots), 0, LobbyRoster.MaxPlayers - 1);

        /// <summary>The bots that fit beside <paramref name="humans"/> players.</summary>
        int BotsFor(int humans) => Mathf.Min(RequestedBots, LobbyRoster.MaxPlayers - humans);

        bool CanStartMatch => _roster.Count >= 1 && _roster.Count + BotsFor(_roster.Count) >= 2;

        // Called before the slots are activated: PlayerAgent.Start then picks the bot source.
        PlayerAgent[] AddBots(PlayerAgent[] humans)
        {
            _botMask = 0;
            int bots = BotsFor(humans.Length);
            if (bots <= 0) return humans;
            var all = new PlayerAgent[humans.Length + bots];
            Array.Copy(humans, all, humans.Length);
            for (int i = humans.Length; i < all.Length; i++)
            {
                var agent = _slots[i];
                var sources = agent.GetComponents<PlayerCommandSource>();
                for (int s = 0; s < sources.Length; s++) DestroyImmediate(sources[s]);
                agent.gameObject.AddComponent<BotCommandSource>().Configure(matchSeed + 104729 * (i + 1));
                _pads[i] = null;
                all[i] = agent;
                _botMask |= 1 << i;
            }
            Debug.Log($"[MatchHost] {bots} bot(s) added to {humans.Length} player(s).", this);
            return all;
        }

        bool IsBotPlayer(int playerId)
        {
            for (int i = 0; i < players.Length; i++)
                if (IsBot(i) && players[i] != null && players[i].Simulation != null && players[i].Simulation.Id == playerId) return true;
            return false;
        }

        void ConfigureArenaEvents(GameplayWorld world)
        {
            if (!MatchSettings.EventsEnabled && !debugEvents) return;
            _round.ConfigureEvents(new ArenaEventDirector(world, matchSeed));
        }

        static int BotVote(ref DraftRandom rng, System.Collections.Generic.IReadOnlyList<VoteCard> cards)
        {
            int total = 0;
            for (int i = 0; i < cards.Count; i++) total += cards[i].IsMalus ? BotMalusVoteWeight : 1;
            int roll = rng.NextInt(total);
            for (int i = 0; i < cards.Count; i++)
            {
                roll -= cards[i].IsMalus ? BotMalusVoteWeight : 1;
                if (roll < 0) return i;
            }
            return 0;
        }
    }
}
