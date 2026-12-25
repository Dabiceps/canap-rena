using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace CanapRena.UI
{
    /// <summary>
    /// Every picture the interface draws by code, made once and kept. Drawing one takes a few milliseconds: <see cref="Prepare"/> has it done ahead on the
    /// other cores, <see cref="Advance"/> then turns one into a sprite per image. A picture asked for too early is simply drawn at once, as before.
    /// </summary>
    public static class SpriteStore
    {
        sealed class Coming
        {
            public Func<SpriteCanvas> Draw;
            public string Name;
            public SpriteCanvas Done;
            public Exception Failed;
            int _taken;
            public readonly ManualResetEventSlim Ready = new ManualResetEventSlim(false);

            /// <summary>Draws it, unless somebody already does.</summary>
            public bool Work()
            {
                if (Interlocked.Exchange(ref _taken, 1) != 0) return false;
                try { var c = Draw(); c.Bake(); Done = c; }
                catch (Exception e) { Failed = e; }
                Ready.Set();
                return true;
            }
        }

        const int Workers = 3;
        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        static readonly Dictionary<string, Coming> Ahead = new Dictionary<string, Coming>();
        static readonly List<string> Order = new List<string>();
        static List<Coming> _asked; // not null while Prepare runs: what is asked for is noted, not drawn

        /// <summary>Pictures prepared and not yet turned into sprites (tests).</summary>
        public static int Waiting => Ahead.Count;

        /// <summary>The picture of this key. <paramref name="draw"/> may run on another thread: it reads no Unity object. Null only inside <see cref="Prepare"/>.</summary>
        public static Sprite Get(string key, Func<SpriteCanvas> draw, string name = null)
        {
            if (Cache.TryGetValue(key, out var s) && s != null) return s;
            if (_asked != null)
            {
                if (Ahead.ContainsKey(key)) return null;
                var c = new Coming { Draw = draw, Name = name };
                Ahead[key] = c; Order.Add(key); _asked.Add(c);
                return null;
            }
            SpriteCanvas canvas = null;
            if (Ahead.TryGetValue(key, out var coming))
            {
                Ahead.Remove(key);
                if (!coming.Work()) coming.Ready.Wait();
                if (coming.Failed == null) canvas = coming.Done;
            }
            return Keep(key, canvas ?? draw(), name);
        }

        static Sprite Keep(string key, SpriteCanvas canvas, string name)
        {
            var s = canvas.ToSprite();
            if (name != null) s.name = name;
            return Cache[key] = s;
        }

        /// <summary>Everything <paramref name="ask"/> asks for is drawn ahead, on the other cores, in that order.</summary>
        public static void Prepare(Action ask)
        {
            if (_asked != null) { ask(); return; }
            var list = _asked = new List<Coming>();
            try { ask(); }
            finally { _asked = null; }
            if (list.Count == 0) return;
            int next = -1;
            for (int w = 0; w < Workers; w++)
                Task.Run(() => { for (int i; (i = Interlocked.Increment(ref next)) < list.Count;) list[i].Work(); });
        }

        /// <summary>Once per image: the next prepared picture becomes a sprite.</summary>
        public static void Advance()
        {
            while (Order.Count > 0)
            {
                string key = Order[0];
                if (!Ahead.TryGetValue(key, out var c)) { Order.RemoveAt(0); continue; } // already used
                if (!c.Ready.IsSet) return;
                Order.RemoveAt(0); Ahead.Remove(key);
                if (c.Failed != null) continue; // drawn when it is needed, where the error is seen
                Keep(key, c.Done, c.Name);
                return;
            }
        }
    }
}
