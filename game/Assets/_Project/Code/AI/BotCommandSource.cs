using CanapRena.Gameplay;
using UnityEngine;

namespace CanapRena.AI
{
    /// <summary>Plugs a BotBrain into a PlayerAgent, exactly where the gamepad source of a human goes.</summary>
    public sealed class BotCommandSource : PlayerCommandSource
    {
        PlayerAgent _agent;
        BotBrain _brain;

        public void Configure(int seed)
        {
            _agent = GetComponent<PlayerAgent>();
            _brain = new BotBrain(seed);
        }

        public override PlayerCommand ReadCommand()
        {
            var host = GameplayWorldHost.Instance;
            if (_brain == null || _agent == null || host == null || host.World == null) return default;
            return _brain.Think(host.World, host.Round, _agent.Simulation, Time.fixedDeltaTime);
        }
    }
}
