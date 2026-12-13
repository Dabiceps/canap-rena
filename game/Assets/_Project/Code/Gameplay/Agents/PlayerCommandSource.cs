using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>
    /// Provides the PlayerCommand of a PlayerAgent (human input, bot, replay, network).
    /// ReadCommand is called once per fixed step and consumes the button presses.
    /// </summary>
    public abstract class PlayerCommandSource : MonoBehaviour
    {
        public abstract PlayerCommand ReadCommand();
    }
}
