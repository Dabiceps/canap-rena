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

        /// <summary>Colours to choose from (PlayerPalette.Count).</summary>
        public const int ColorCount = 8;

        // colour index (0..7) of each joined slot; it follows the player when the slots below shift up
        readonly int[] _colors = { 0, 1, 2, 3 };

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
            _colors[slot] = FirstFree(slot, slot);
            return true;
        }

        /// <summary>Removes a device; the players after it move up one slot. False if it had not joined.</summary>
        public bool Leave(int deviceId)
        {
            int slot = SlotOf(deviceId);
            if (slot < 0) return false;
            for (int i = slot; i < Count - 1; i++) { _devices[i] = _devices[i + 1]; _colors[i] = _colors[i + 1]; }
            _devices[--Count] = NoDevice; // its colour is free again: nobody holds it any more
            return true;
        }

        /// <summary>Colour index of a slot: the chosen one for a joined slot, the next colour nobody holds for a free slot (a bot gets that one).</summary>
        public int ColorOf(int slot)
        {
            if (slot < 0) return 0;
            if (slot < Count) return _colors[slot];
            int k = slot - Count, seen = 0;
            for (int c = 0; c < ColorCount; c++)
                if (!HeldBy(c, -1)) { if (seen++ == k) return c; }
            return slot % ColorCount;
        }

        /// <summary>The 4 colour indices of the 4 slots, to publish with PlayerPalette.Apply.</summary>
        public int[] ColorsOfSlots() => new[] { ColorOf(0), ColorOf(1), ColorOf(2), ColorOf(3) };

        /// <summary>Takes a colour for a joined slot. False if another joined slot holds it (or the slot has not joined).</summary>
        public bool SetColor(int slot, int color)
        {
            if (!IsSlotJoined(slot) || color < 0 || color >= ColorCount || HeldBy(color, slot)) return false;
            _colors[slot] = color;
            return true;
        }

        /// <summary>Steps to the next colour (dir +1) or the previous (dir -1) that no other player holds. False if there is none.</summary>
        public bool CycleColor(int slot, int dir)
        {
            if (!IsSlotJoined(slot) || dir == 0) return false;
            int step = dir > 0 ? 1 : -1;
            for (int n = 1; n < ColorCount; n++)
            {
                int c = ((_colors[slot] + step * n) % ColorCount + ColorCount) % ColorCount;
                if (!HeldBy(c, slot)) { _colors[slot] = c; return true; }
            }
            return false;
        }

        bool HeldBy(int color, int exceptSlot)
        {
            for (int i = 0; i < Count; i++)
                if (i != exceptSlot && _colors[i] == color) return true;
            return false;
        }

        // the default colour of the slot when nobody holds it, else the first free one
        int FirstFree(int slot, int preferred)
        {
            if (!HeldBy(preferred % ColorCount, slot)) return preferred % ColorCount;
            for (int c = 0; c < ColorCount; c++) if (!HeldBy(c, slot)) return c;
            return preferred % ColorCount;
        }

        public void Clear()
        {
            for (int i = 0; i < _colors.Length; i++) _colors[i] = i;
            for (int i = 0; i < _devices.Length; i++) _devices[i] = NoDevice;
            Count = 0;
        }
    }
}
