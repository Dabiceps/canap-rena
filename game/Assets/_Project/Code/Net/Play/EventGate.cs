using System;
using System.Collections.Generic;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;

namespace CanapRena.Net.Play
{
    /// <summary>
    /// Between a match that sometimes plays a step twice and the screen, which must hear each thing once. Effects pass at once and are not
    /// repeated when the step is played again; what cannot be taken back (a death, a fall, the round, the cards) waits until it is certain.
    /// </summary>
    public sealed class EventGate : IGameplayEventSink, IRoundEventSink, IAugmentationEventSink
    {
        const int Window = 6;     // steps a replayed effect may move and still be the same one
        const int Remember = 40;  // steps
        const int Late = 25;      // an effect older than this is not worth showing

        struct Shown { public int Tick; public long Key; public bool Free; }
        struct Held { public int Tick; public int Order; public Action Tell; }

        readonly Action<GameplayEvent> _gameplay;
        readonly Action<RoundEvent> _round;
        readonly Action<AugmentationAcquiredEvent> _acquired;
        readonly Action<AugmentationTriggeredEvent> _triggered;
        readonly List<Shown> _shown = new List<Shown>();
        readonly List<Held> _held = new List<Held>();
        int _tick = -1, _latest, _order, _confirmed;

        public EventGate(Action<GameplayEvent> gameplay, Action<RoundEvent> round, Action<AugmentationAcquiredEvent> acquired = null, Action<AugmentationTriggeredEvent> triggered = null)
        {
            _gameplay = gameplay; _round = round; _acquired = acquired; _triggered = triggered;
        }

        public void BeginTick(int tick)
        {
            _tick = tick;
            _latest = Math.Max(_latest, tick);
        }

        public void EndTick() => _tick = -1;

        /// <summary>The steps from this one on will be played again.</summary>
        public void GoBack(int tick)
        {
            for (int i = _shown.Count - 1; i >= 0; i--)
            {
                var s = _shown[i];
                if (s.Tick < _latest - Remember) { _shown.RemoveAt(i); continue; }
                if (s.Tick >= tick) { s.Free = true; _shown[i] = s; }
            }
            _held.RemoveAll(h => h.Tick >= tick);
        }

        /// <summary>Every step before this one is certain.</summary>
        public void Confirm(int tick)
        {
            _confirmed = Math.Max(_confirmed, tick);
            int ready = 0;
            while (ready < _held.Count && _held[ready].Tick < tick) ready++; // in the order of the steps
            if (ready == 0) return;
            var tell = _held.GetRange(0, ready);
            _held.RemoveRange(0, ready);
            foreach (var h in tell) h.Tell();
            if (_shown.Count > 256) _shown.RemoveAll(s => s.Tick < _latest - Remember);
        }

        void Hold(Action tell)
        {
            if (_tick < 0) tell(); // outside a step (start of the match)
            else if (_tick >= _confirmed) _held.Add(new Held { Tick = _tick, Order = _order++, Tell = tell });
            // else: a state received put us back before something already told
        }

        bool IsNew(long key)
        {
            if (_tick < 0) return true;
            for (int i = 0; i < _shown.Count; i++)
            {
                var s = _shown[i];
                if (!s.Free || s.Key != key || Math.Abs(s.Tick - _tick) > Window) continue;
                s.Free = false; s.Tick = _tick; _shown[i] = s;
                return false;
            }
            if (_tick < _latest - Late) return false;
            _shown.Add(new Shown { Tick = _tick, Key = key });
            return true;
        }

        static long Key(int family, int kind, int a, int b) => ((long)family << 56) ^ ((long)kind << 40) ^ ((long)(a & 0xFFFF) << 20) ^ (uint)(b & 0xFFFFF);

        public void OnGameplayEvent(in GameplayEvent e)
        {
            var copy = e;
            if (e.Kind == GameplayEventKind.Death || e.Kind == GameplayEventKind.Fall) Hold(() => _gameplay(copy));
            else if (IsNew(Key(1, (int)e.Kind, e.PlayerId, e.OtherId))) _gameplay(copy);
        }

        public void OnRoundEvent(in RoundEvent e) { var copy = e; Hold(() => _round(copy)); }
        public void OnAugmentationAcquired(in AugmentationAcquiredEvent e) { if (_acquired == null) return; var copy = e; Hold(() => _acquired(copy)); }

        public void OnAugmentationTriggered(in AugmentationTriggeredEvent e)
        {
            if (_triggered == null) return;
            var copy = e;
            if (IsNew(Key(2, (int)e.Trigger, e.OwnerId, e.AugmentationId != null ? e.AugmentationId.GetHashCode() : 0))) _triggered(copy);
        }
    }
}
