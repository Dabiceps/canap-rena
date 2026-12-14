namespace CanapRena.Gameplay
{
    /// <summary>
    /// A PlayerCommandSource that can be bound to one input device at run time (lobby): the match host binds each joined
    /// player to its keyboard or its gamepad without knowing the Input assembly.
    /// </summary>
    public interface IDeviceBoundSource
    {
        /// <summary>deviceId &lt; 0 = keyboard + mouse only; else the UnityEngine.InputSystem device id of a gamepad (that gamepad only).</summary>
        void BindDevice(int deviceId);
    }
}
