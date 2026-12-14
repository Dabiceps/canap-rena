namespace CanapRena.Match.Lobby
{
    /// <summary>
    /// Pure lobby logic (no UnityEngine): who joined with which device, slot 0..3. One device = one slot, joining twice is
    /// ignored, 4 players max, ready to start from 2. Leaving compacts the slots (the slot is the player's index in the match:
    /// colour, spawn and player id all follow it), so slots are always 0..Count-1.
    /// Devices are plain ints: KeyboardDevice (keyboard + mouse) or a gamepad's InputDevice.deviceId (>= 0).
    /// </summary>
    public sealed class LobbyRoster
    {
        public const int MaxPlayers = 4;
        public const int MinToStart = 2;
        public const int KeyboardDevice = -1;
        public const int NoDevice = -2;

        readonly int[] _devices = { NoDevice, NoDevice, NoDevice, NoDevice };

        public int Count { get; private set; }
        public bool CanStart => Count >= MinToStart;
        public bool IsFull => Count >= MaxPlayers;

        /// <summary>Slot of a joined device, -1 if not joined.</summary>
        public int SlotOf(int deviceId)
        {
            for (int i = 0; i < Count; i++)
                if (_devices[i] == deviceId) return i;
            return -1;
        }

        public bool IsJoined(int deviceId) => SlotOf(deviceId) >= 0;

        public bool IsSlotJoined(int slot) => slot >= 0 && slot < Count;

        /// <summary>Device of a slot, NoDevice if the slot is empty.</summary>
        public int DeviceAt(int slot) => IsSlotJoined(slot) ? _devices[slot] : NoDevice;

        /// <summary>
        /// Joins a device on the first free slot. False (and nothing changes) if the device already joined (slot = its slot)
        /// or the lobby is full (slot = -1).
        /// </summary>
        public bool TryJoin(int deviceId, out int slot)
        {
            slot = SlotOf(deviceId);
            if (slot >= 0) return false;
            if (Count >= MaxPlayers || deviceId == NoDevice) return false;
            slot = Count;
            _devices[Count++] = deviceId;
            return true;
        }

        /// <summary>Removes a device; the players after it move up one slot. False if it had not joined.</summary>
        public bool Leave(int deviceId)
        {
            int slot = SlotOf(deviceId);
            if (slot < 0) return false;
            for (int i = slot; i < Count - 1; i++) _devices[i] = _devices[i + 1];
            _devices[--Count] = NoDevice;
            return true;
        }

        public void Clear()
        {
            for (int i = 0; i < _devices.Length; i++) _devices[i] = NoDevice;
            Count = 0;
        }
    }
}
