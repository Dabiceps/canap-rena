using CanapRena.Core;
using CanapRena.Gameplay;
using CanapRena.Match.Lobby;

namespace CanapRena.Match
{
    /// <summary>
    /// What a match needs when other computers play it too. The match only knows this class; the online modules extend it and set Current
    /// before loading the scene. Null = the local game, unchanged.
    /// </summary>
    public abstract class MatchDriver
    {
        public static MatchDriver Current;

        public abstract int Seed { get; }
        /// <summary>One slot per human, in the order of the player ids. Players of other computers get a device number under RemoteDevice.</summary>
        public abstract void FillRoster(LobbyRoster roster, string[] labels);
        /// <summary>Devices of the players of other computers: RemoteDevice - slot.</summary>
        public const int RemoteDevice = -10;

        /// <summary>The match is built and started: from now on Step makes it go.</summary>
        public abstract void Begin(MatchHost host, GameplayWorldHost world, RoundController round, RoundTuning tuning, int humans);
        /// <summary>Every fixed step, in place of the world host.</summary>
        public abstract void Step(float seconds);
        /// <summary>The choice of a local player; it counts a little later, at the same step for everybody.</summary>
        public abstract void Choose(int playerId, ChoiceCommand choice);
        /// <summary>True = kept, it comes back through MatchHost.TellRoundEvent when it is certain.</summary>
        public abstract bool Hold(in RoundEvent e);
        public abstract void AskPause(bool on);
        /// <summary>A player pressed on the podium.</summary>
        public abstract void AskReturn();
        /// <summary>The match scene is being closed.</summary>
        public abstract void SceneClosed();

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay() => Current = null;
    }
}
