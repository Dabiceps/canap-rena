using System.Runtime.CompilerServices;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>For each spell, where the marks of its cards hold (MagicView.Cards.cs): its middle, its way, how wide and how high it is. One line of measures per spell, no card named but the echo, which is the spell drawn again.</summary>
    public sealed partial class MagicView
    {
        void DressShot(Track t, ProjectileState p, AugTag family)
        {
            if (p.Carrier == Carrier.Strike) return;
            bool bolt = (family & AugTag.SHOCK) != 0; float k = p.Radius / Bare(p.OwnerId, p.Carrier, p.Radius); bool wide = !bolt && (family & (AugTag.WATER | AugTag.STONE)) != 0 && p.Radius > 0.7f;
            var f = new Form
            {
                T = t, Family = family, P = t.P, D = t.D, X = wide ? Side(t.D) : Vector3.zero, Half = bolt ? 0.28f : Mathf.Max(0.25f, p.Radius), High = bolt ? 0.35f : (family & AugTag.FROST) != 0 ? 0.8f : 1.2f, K = k,
                Bounces = p.BouncesLeft, Sow = p.SowStep > 0f ? p.SowCount + 1 : 0, Small = p.Shard || p.Generation > 0 && k < 0.75f,
            };
            if (bolt && (t.Build.Marks & Echoes) != 0 && t.Age > 0.12f)
            {   // the same way run a second time, thinner, a moment late
                Chain(t.Path, t.Start, t.P, t.D, 0.75f * BoltSize(t), t.Id % 89 * 1.31f + 40f, false); float all = _strokes.Length - 1.3f;
                if (all > 0.3f) _strokes.Lay(t.Path != null ? 0f : Mathf.Max(0f, all - 2f), all, 1f, 0.55f, 0.3f, 0.6f, 0.10f);
            }
            Wear(ref f);
        }

        // ---- Éclair: the lane carries them, from the thread to the last image of the strike ----

        void DressLine(GameplayWorld.PendingLine l)
        {
            var t = Follow(Thing.Line, RuntimeHelpers.GetHashCode(l), l.From + l.Direction * (l.Length * 0.5f), l.Direction, out bool fresh); if (t == null) return;
            if (fresh) { t.Start = l.From; t.Radius = l.HalfWidth; t.Extra = l.Length; ReadCards(t, l.OwnerId, l.Carrier, l.Lineage, l.HalfWidth / Bare(l.OwnerId, l.Carrier, l.HalfWidth), l.Generation > 0); }
            WearLine(t);
        }

        void WearLine(Track t)
        {
            var f = new Form { T = t, Family = AugTag.SHOCK, P = t.P, D = Side(t.D), X = t.D, Half = t.Extra * 0.5f, High = 0.45f, K = t.Build.Base, Still = true, Bounces = -1 };
            if ((t.Build.Marks & Echoes) != 0)
            {
                var off = Side(t.D) * (t.Radius + 0.22f); Chain(null, t.Start + off, t.Start + off + t.D * t.Extra, t.D, 0.6f, t.Id % 97, false);
                _strokes.Lay(0f, _strokes.Length * Mathf.Clamp01(t.Age / 0.22f), 1f, 0.5f, 0.4f, 0.4f);
            }
            Wear(ref f);
        }

        int LineAt(Vector3 from, Vector3 d)
        {
            for (int i = 0; i < MaxTracks; i++) { var t = _tracks[i]; if (t.On && t.Kind == Thing.Line && (t.Start - from).sqrMagnitude < 0.04f && Vector3.Dot(t.D, d) > 0.999f) return t.Id; }
            return -1;
        }

        void KeepLine(int id, float since)
        {
            if (id == -1 || since > 0.42f) return;
            var t = Find(Thing.Line, id); if (t == null || t.Seen) return;
            t.Seen = true; WearLine(t);
        }

        // ---- what stands ----

        void DressMirror(MirrorState m)
        {
            var t = Find(Thing.Mirror, m.Id); if (t == null) return; float k = m.HalfWidth / Bare(m.OwnerId, m.Carrier, m.HalfWidth);
            if (t.Age <= 0f) ReadCards(t, m.OwnerId, m.Carrier, m.Lineage, k, m.Generation > 0);
            var f = new Form { T = t, Family = AugTag.FROST, P = m.Position, D = Planar(m.Normal), X = Side(Planar(m.Normal)), Half = m.HalfWidth, High = 1.45f * Mathf.Clamp(k, 0.55f, 1.25f), K = k, Still = true, Bounces = -1 };
            Wear(ref f);
        }

        void DressWall(WallState w, Track t)
        {
            var side = Side(w.Direction); float k = w.HalfWidth / Bare(w.OwnerId, w.Carrier, w.HalfWidth), up = Mathf.Clamp01(t.Age / 0.18f);
            if ((t.Build.Marks & Echoes) != 0 && !w.Falling)
                for (int n = -1; n <= 1; n++) Block(Up(w.Center - w.Direction * 0.85f, -0.2f) + side * (n * w.HalfWidth * 0.66f), Along(w.Direction) * Quaternion.Euler(6f * n, 4f * n, 0f), new Vector3(w.HalfWidth * 0.60f, 1.05f * Mathf.Clamp01((t.Age - 0.12f) / 0.2f) + 0.01f, 0.42f), t.Id + n + 9, 0.58f, 0f); // its echo, already crumbling
            var f = new Form { T = t, Family = AugTag.STONE, P = w.Center + w.Direction * (w.Falling ? 0.7f : 0f), D = w.Direction, X = side, Half = w.HalfWidth, High = (w.Falling ? 0.55f : 1.12f) * up, K = k, Still = true, Bounces = -1 };
            Wear(ref f);
        }

        void DressRecall(RecallState r, bool fresh)
        {
            var t = Find(Thing.Recall, r.Id); if (t == null) return;
            if (fresh) ReadCards(t, r.OwnerId, r.Carrier, r.Lineage, r.Scale, r.Generation > 0);
            if ((t.Build.Marks & Echoes) != 0 && Mathf.Repeat(t.Age, 0.5f) < 0.3f) { var ghost = r.Spark - Planar(_cam.transform.right) * 0.55f; for (int i = 0; i < 3; i++) Spike(Up(ghost, 0.05f), Quaternion.Euler(0f, 120f * i + 30f, 0f) * Vector3.forward + Vector3.up * 0.6f, 0.30f, 0.10f, 0.45f); }
            var f = new Form { T = t, Family = AugTag.SHOCK, P = r.Spark, D = Planar(_cam.transform.right), Half = 0.30f, High = 0.5f, K = 1f, Still = true, Bounces = -1 };
            Wear(ref f);
        }

        // ---- what a body carries: the block of ice, the jet, the powder ----

        void DressBodies()
        {
            for (int i = 0; i < _world.IceBlocks.Count; i++)
            {
                var b = _world.IceBlocks[i]; var p = _world.GetPlayer(b.OwnerId); if (p == null) continue;
                var t = Follow(Thing.Block, b.Id, p.Position, Planar(_cam.transform.right), out bool fresh); if (t == null) continue;
                if (fresh) ReadCards(t, b.OwnerId, b.Carrier, 0, 1f, false);
                var f = new Form { T = t, Family = AugTag.FROST, P = p.Position, D = t.D, Half = 0.72f, High = 0.7f, K = 1f, Still = true, Bounces = -1 };
                Wear(ref f); Trailing(in f);
            }
            for (int i = 0; i < _world.Jets.Count; i++)
            {
                var j = _world.Jets[i]; var d = Planar(j.Jet); var t = Follow(Thing.Jet, j.Id, j.Position, d, out bool fresh); if (t == null) continue;
                if (fresh) ReadCards(t, j.OwnerId, j.Carrier, 0, 1f, false);
                var f = new Form { T = t, Family = AugTag.FIRE, P = j.Position + d * (j.Length * 0.6f), D = d, Half = 0.42f, High = 1.1f, K = 1f, Bounces = -1 };
                Wear(ref f); Trailing(in f);
            }
            for (int i = 0; i < _world.PowderTrails.Count; i++)
            {
                var w = _world.PowderTrails[i]; var t = Find(Thing.Powder, w.Id); if (t == null || w.Points.Count < 2) continue;
                if (t.Build.Base <= 0f) ReadCards(t, w.OwnerId, w.Carrier, w.Lineage, w.Scale, w.Generation > 0);
                if (t.Build.Marks == 0 || !w.Lit && !w.Laying) continue;
                Vector3 head = w.Points[w.Points.Count - 1], before = w.Points[w.Points.Count - 2];
                if (w.Lit) { bool on = w.BurntFrom > 0.05f; head = AlongPath(w.Points, on ? w.BurntFrom : w.BurntTo); before = AlongPath(w.Points, on ? w.BurntFrom + 0.3f : Mathf.Max(0f, w.BurntTo - 0.3f)); }
                var f = new Form { T = t, Family = AugTag.FIRE, P = head, D = Planar(head - before), Half = w.Lit ? 0.35f : 0.22f, High = 0.5f, K = w.Lit ? 1f : 0.6f, Small = !w.Lit, Bounces = -1 };
                Wear(ref f); Trailing(in f);
            }
        }

        // The echo of what cannot be drawn twice: its matter once more, a step behind, going out.
        void Trailing(in Form f)
        {
            if ((f.T.Build.Marks & Echoes) == 0) return;
            for (int i = 0; i < 5; i++) { float a = i * 1.2566f + f.T.Build.Turn * 0.5f; var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); Bit(in f, Up(f.P - f.D * (1.05f + f.Half), 0.35f + 0.15f * Mathf.Sin(a)) + o * (f.Half * 0.7f), o + Vector3.up * 0.5f, 0.34f * (0.75f + 0.25f * Mathf.Sin(f.T.Age * 9f + i)), f.Seed + i); }
        }
    }
}
