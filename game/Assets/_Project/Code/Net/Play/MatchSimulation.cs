using CanapRena.AI;
using CanapRena.Gameplay;
using CanapRena.Net.State;

namespace CanapRena.Net.Play
{
    /// <summary>
    /// A match as the network sees it: one step at a time from the inputs of the humans, a fingerprint, a copy that can be put back.
    /// The bots are part of it (they think from the state), so nobody sends anything for them. It knows no spell, card or rule.
    /// </summary>
    public sealed class MatchSimulation
    {
        readonly BotBrain[] _bots;   // by player id, null = human
        readonly object[] _roots;
        readonly StateHasher _hasher;
        readonly int _seed;

        public GameplayWorld World { get; }
        public RoundController Round { get; }
        public StateCatalog Catalog { get; }
        public float StepSeconds { get; }
        public int PlayerCount => World.Players.Count;
        public bool IsOver => Round.Phase == RoundPhase.MatchEnd;

        public MatchSimulation(GameplayWorld world, RoundController round, BotBrain[] bots, int seed, float stepSeconds, StateCatalog catalog)
        {
            World = world;
            Round = round;
            StepSeconds = stepSeconds;
            Catalog = catalog;
            _bots = bots;
            _seed = seed;
            _hasher = new StateHasher(catalog);
            _roots = new object[] { world, round, bots };
        }

        public bool IsBot(int playerId) => playerId < _bots.Length && _bots[playerId] != null;

        /// <summary>One fixed step, in the order of GameplayWorldHost: choices, commands, world, round.</summary>
        public void Step(MatchInput[] inputs)
        {
            for (int i = 0; i < PlayerCount; i++)
            {
                if (!IsBot(i) && inputs[i].Left) World.RemovePlayer(i); // does nothing the second time
                if (IsBot(i)) VoteOf(i);
                else if (inputs[i].Choice.Kind != ChoiceKind.None) Round.Apply(i, inputs[i].Choice);
            }
            bool accepts = Round.AcceptsInput;
            for (int i = 0; i < PlayerCount; i++)
            {
                var command = IsBot(i) ? _bots[i].Think(World, Round, World.GetPlayer(i), StepSeconds) : inputs[i].Command;
                World.SetCommand(i, accepts ? command : default);
            }
            World.Step(StepSeconds);
            Round.Step(StepSeconds);
        }

        // A bot votes as soon as the vote is open, once, from the seed.
        void VoteOf(int id)
        {
            if (Round.Phase != RoundPhase.Vote || id == Round.CrownHolder || Round.GetVoteOf(id) >= 0 || Round.VoteCards.Count == 0) return;
            var rng = new DraftRandom(DraftRandom.Derive(_seed ^ 0x51ED270B, Round.RoundNumber, id));
            Round.CastVote(id, BotVote.Pick(ref rng, Round.VoteCards));
        }

        public ulong Fingerprint() => _hasher.Compute(_roots);
        public void Save(StateSnapshot into) => into.Save(_roots);

        /// <summary>The whole state, to send to a computer that no longer agrees; <see cref="Read"/> puts it in the match in place.</summary>
        public byte[] Write() => new StateWriter(Catalog).Write(_roots);
        public void Read(byte[] packet) => new StateReader(Catalog).Read(packet, _roots);

        public System.Collections.Generic.List<string> Dump() => new StateDumper(Catalog).Dump(_roots);
    }
}
