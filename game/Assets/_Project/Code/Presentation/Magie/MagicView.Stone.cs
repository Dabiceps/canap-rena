using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using CanapRena.Level;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>Stone: the street rears up. Slabs torn out of the paving of the map, uneven, with the raw earth on their sides, heavy, with dust and rubble. No light at all.</summary>
    public sealed partial class MagicView
    {
        const float BlockHeight = 1.0f;
        ArenaBlock[] _blocks;
        Renderer[] _blockSkins;

        // The pooled cube of the terrain gives its place to our stone. Hidden from the start: it would show for one image before we know of it.
        void FindBlocks()
        {
            var all = Object.FindObjectsByType<ArenaBlock>(FindObjectsInactive.Include, FindObjectsSortMode.None); int n = 0;
            foreach (var b in all) if (b.Temporary && b.Kind == CellKind.Cover) n++;
            _blocks = new ArenaBlock[n]; _blockSkins = new Renderer[n]; n = 0;
            foreach (var b in all) if (b.Temporary && b.Kind == CellKind.Cover) { _blocks[n] = b; _blockSkins[n++] = b.GetComponent<Renderer>(); }
        }

        void Block(Vector3 foot, Quaternion turn, Vector3 size, int seed, float dissolve = 0f, float raw = 0f)
            => _pool.Draw(Look.StoneA + Mathf.Abs(seed) % 3, foot, turn, size, 0, new Vector4(seed % 23, 1f, dissolve, raw));

        void DrawWalls()
        {
            if (_blocks == null || _blocks.Length > 0 && _blocks[0] == null) FindBlocks();
            var walls = _world.Walls;
            for (int i = 0; i < walls.Count; i++)
            {
                var w = walls[i];
                var t = Follow(Thing.Wall, w.Id, w.Center, w.Direction, out bool fresh);
                if (t == null) continue;
                t.Owner = w.OwnerId; t.Radius = w.HalfWidth;
                if (fresh) ReadCards(t, w.OwnerId, w.Carrier, w.Lineage, w.HalfWidth / Bare(w.OwnerId, w.Carrier, w.HalfWidth), w.Scale < 0.7f);
                DressWall(w, t);
                if (fresh) for (int n = -1; n <= 1; n++) { var at = Up(w.Center + Side(w.Direction) * (n * w.HalfWidth * 0.67f), 0.15f); { if (n == 0) Kick(Vector3.zero, 0.4f); } Crack(Up(at, -0.15f), 1.05f, 1.7f); Roll(Up(at, -0.15f), 0.45f, 6, 3f, 0.75f, Billow(), 0.6f); Rubble(false, at, Vector3.zero, 5, 3.8f, 0.17f, w.Center.y); Grit(at, Vector3.up * 1.5f, 5, 2.6f, w.Center.y); }
                if (t.Of == Stuff.Volt && !w.Falling) WallThread(new WallLine { At = w.Center, Side = Side(w.Direction), Half = w.HalfWidth, Seed = t.Id }, Taken(t, w.Center));
                if (w.Falling) DrawFall(w, t);
                else
                {   // the ground it would cover if dropped, just darker
                    _pool.Draw(Look.Shade, Up(w.Center + w.Direction * (w.Reach * 0.5f), Floor), Along(w.Direction), new Vector3(w.HalfWidth * 2f, 1f, w.Reach), 0, new Vector4(0.62f, 0.58f, 0.64f, 0.55f * Smooth(0.1f, 0.3f, t.Age)), new Vector4(1f, 1f, t.Id % 13, 0.35f));
                    if (w.Remaining < 0.8f && _motes.Rand() < _dt * 24f) Grit(Up(w.Center + Side(w.Direction) * _motes.Rand(-1.3f, 1.3f), 0.8f), Vector3.zero, 1, 1f, w.Center.y);
                }
            }
            for (int i = 0; i < _blocks.Length; i++) if (_blocks[i] != null && _blocks[i].gameObject.activeSelf) StandingBlock(_blocks[i], _blockSkins[i]); else if (_blockSkins[i] != null) _blockSkins[i].forceRenderingOff = true;
        }

        void StandingBlock(ArenaBlock b, Renderer skin)
        {
            var at = new Vector3(b.X + 0.5f, 0f, b.Z + 0.5f); Track mine = null; bool used = false;
            for (int s = 0; s < _world.TemporarySlotCount && mine == null; s++)
            {
                if (!_world.TryGetPillar(s, out int cx, out int cz, out int owner) || cx != b.X || cz != b.Z) continue;
                used = true;
                foreach (var t in _tracks) if (t.On && t.Seen && t.Kind == Thing.Wall && !t.Falling && t.Owner == owner && Planar2(t.P - at).sqrMagnitude < (t.Radius + 0.8f) * (t.Radius + 0.8f)) mine = t;
            }
            skin.forceRenderingOff = mine != null || !used;
            if (mine == null) return;
            float up = 1f - Mathf.Pow(1f - Mathf.Clamp01(mine.Age / 0.18f), 3f); int seed = b.X * 7 + b.Z * 13;
            var foot = b.transform.position - Vector3.up * 0.5f; foot.y -= (1f - up) * 1.1f;
            float much = Taken(mine, at), split = mine.Of == Stuff.Volt ? Back(much) * Mathf.Min(1f, much * 4f) : 0f; Made(mine.Of, much);
            // A torn base that fills the cell, and two slabs reared up on it, never level with one another: the outline is broken, it cannot be taken for the floor
            Block(foot, Quaternion.Euler(0f, 90f * (seed % 4), 0f), new Vector3(0.99f, 0.50f * BlockHeight, 0.99f), seed, 0f, 1f);
            var wall = Along(mine.D); float rock = Mathf.Max(0f, mine.Age - 0.14f); rock = 5f * Mathf.Exp(-rock * 9f) * Mathf.Sin(rock * 34f); // it stops dead and shivers
            int m = mine.Build.Marks; float u0 = Vector3.Dot(at - mine.P, Side(mine.D)) / Mathf.Max(0.5f, mine.Radius), pull = 0.5f + 0.5f * Mathf.Sin(mine.Age * 9f);
            for (int n = 0; n < 2; n++)
            {   // the cards change how the slabs stand; the torn base always fills the cell: what stops a body does not move
                float u = Mathf.Clamp(u0 + (n - 0.5f) * 0.47f / Mathf.Max(0.5f, mine.Radius), -1f, 1f), far = Mathf.Abs(u), yaw = 0f, fan = 0f, pitch = 0f, ahead = 0f, tall = 1f, wide = 1f;
                if ((m & Splits) != 0) { fan += u * (22f + 5f * pull); wide *= 0.74f; tall *= 1.12f; } // already coming apart, like a hand
                if ((m & Hollow) != 0) { fan -= u * (20f + 7f * pull); pitch += 4f * Mathf.Sin(mine.Age * 38f) * pull; } // sucked toward its middle, trembling
                if ((m & Returns) != 0) { yaw += u * 34f; ahead -= 0.34f * u * u; }
                if ((m & Seeks) != 0) { yaw += u * 24f; ahead += 0.22f - 0.40f * far; tall *= 1.18f - 0.30f * far; }
                if ((m & Rolls) != 0) pitch += 15f; // about to go
                if ((m & Fuse) != 0) { fan -= u * 12f; tall *= 1.40f - 0.62f * far; }
                float a = Chance(seed + n * 3.7f), c = Chance(seed * 1.3f + n * 5.1f);
                float lift = split * (0.20f + 0.16f * c + 0.035f * Mathf.Sin(_time * 5f + seed + n * 2f)); // held up over its base
                Block(foot + wall * new Vector3((n - 0.5f) * (0.47f + 0.12f * split), 0.22f + lift, (c - 0.5f) * 0.16f + ahead), wall * Quaternion.Euler((a - 0.5f) * (20f + 14f * split) + rock + pitch, (c - 0.5f) * 14f + yaw, (n == 0 ? 1f : -1f) * (2f + 5f * c) - fan), new Vector3(0.50f * wide, BlockHeight * (0.74f + 0.40f * a) * tall, 0.58f), seed + 5 + n * 7, 0f, 1f);
            }
            Plain(); if (much > 0f) DressCell(mine, foot, seed, much);
        }

        // It tilts over its foot: two courses of three slabs, exactly as wide and as long as what it hits.
        void DrawFall(WallState w, Track t)
        {
            if (!t.Falling) { t.Falling = true; t.Extra = 0f; Puffs(Up(w.Center, 0.1f), w.Direction * 0.8f, 7, 0.7f, 1.5f); }
            t.Extra += _dt;
            float k = Mathf.Clamp01(1f - (w.FallLeft - _ahead) / Mathf.Max(0.01f, w.FallSeconds)), angle = k * k * 88f, tall = Mathf.Lerp(1.05f, w.Reach, Smooth(0f, 0.4f, k)); var side = Side(w.Direction); var look = Along(w.Direction);
            var zone = Up(w.Center + w.Direction * (w.Reach * 0.5f), Floor); var size = new Vector3(w.HalfWidth * 2f, 1f, w.Reach);
            _pool.Draw(Look.Shade, zone, look, size, 0, new Vector4(0.50f, 0.45f, 0.52f, 0.8f), new Vector4(1f, 1f, t.Id % 13, 0.10f));
            _pool.Draw(Look.Shade, zone, look, size, 0, new Vector4(0.38f, 0.33f, 0.42f, 0.85f), new Vector4(1f, k, t.Id % 13, 0.25f));
            for (int i = 0; i < 26; i++)
            {   // small stones jumping on the edge of the zone: how far it lands
                float odd = Mathf.Repeat(i * 0.618f, 1f), big = Mathf.Repeat(i * 0.755f + 0.2f, 1f); // uneven, like real rubble: never a dashed line
                float u = (i + 0.1f + 0.8f * odd) / 26f * (w.HalfWidth * 2f + w.Reach * 2f), x = u < w.Reach ? -w.HalfWidth : u < w.Reach + w.HalfWidth * 2f ? u - w.Reach - w.HalfWidth : w.HalfWidth, z = u < w.Reach ? u : u < w.Reach + w.HalfWidth * 2f ? w.Reach : w.HalfWidth * 2f + w.Reach * 2f - u;
                float hop = Mathf.Abs(Mathf.Sin(_time * 21f + i * 2.1f)) * 0.10f * (0.4f + k);
                _motes.Put(Mote.Grit, Up(w.Center + side * (x + 0.10f * (big - 0.5f)) + w.Direction * (z + 0.10f * (odd - 0.5f)), 0.07f + hop), _cam.transform.right, 0.09f + 0.17f * big * big, 1f, Dust(0.8f + 0.35f * odd, 1.1f), i * 0.37f % 1f);
            }
            var tilt = look * Quaternion.Euler(angle, 0f, 0f); var up = tilt * Vector3.up;
            Made(t.Of, Taken(t, w.Center));
            for (int n = -1; n <= 1; n++)
                for (int c = 0; c < 2; c++)
                {
                    float h = tall * 0.5f; var foot = Up(w.Center, 0.02f) + side * (n * w.HalfWidth * 0.667f) + up * (h * c);
                    Block(foot, tilt, new Vector3(w.HalfWidth * 0.655f, h * 1.02f, Mathf.Lerp(0.75f, 0.34f, Smooth(0f, 0.6f, k))), t.Id + n * 5 + c * 3 + 20, 0f, 1f);
                }
            Plain(); if (t.Of != Stuff.None) DressFall(t, w.Center, up, side, w.HalfWidth, tall);
        }

        void WallGone(Track t)
        {
            if (t.Falling) return; // it has landed: the event draws it
            if (t.Of != Stuff.None) WallBreaks(t.Of, t.P, t.D, Side(t.D), t.Radius);
            for (int n = -1; n <= 1; n++) { var at = Up(t.P + Side(t.D) * (n * t.Radius * 0.67f), 0.4f); Roll(Up(at, -0.3f), 0.35f, 5, 2.4f, 0.80f, Billow(), 0.65f); Rubble(false, at, Vector3.zero, 6, 2.6f, 0.22f, t.P.y); Grit(at, Vector3.zero, 5, 2.2f, t.P.y); }
        }

        void WallLands(in GameplayEvent e, Vector3 d)
        {
            ref var f = ref Add(Fx.WallLand, e.Position, d, 1.2f, Mathf.Max(0.5f, e.Amount)); f.Subject = e.SubjectId;
            var side = Side(d); var own = Find(Thing.Wall, e.SubjectId); if (own != null && own.Of != Stuff.None) { f.Data = new Vector4((float)own.Of, 0f); WallBreaks(own.Of, e.Position, d, side, Mathf.Max(0.5f, e.Amount)); }
            for (int n = -1; n <= 1; n++) Crack(e.Position + side * (n * e.Amount * 0.62f), 1.7f - 0.25f * Mathf.Abs(n), 2.3f);
            for (int n = 0; n < 2; n++) Crack(e.Position + d * (1.5f + 0.9f * n) + side * ((n * 2 - 1) * 0.3f), 1.15f - 0.25f * n, 2.0f); // the street goes on breaking ahead of it
            Blow(Up(e.Position + d * 1.1f, 0.2f), d * 7f, 9, 1.0f, Billow(0.85f), 0.7f); Rubble(false, Up(e.Position + d * 1.0f, 0.1f), d * 1.3f, 8, 5.6f, 0.17f, e.Position.y);
            Rubble(false, Up(e.Position + d * 0.7f, 0.1f), d * 0.5f, 9, 5f, 0.24f, e.Position.y);
            for (int n = -1; n <= 1; n += 2) Rubble(false, Up(e.Position + side * (n * e.Amount * 0.9f), 0.1f), side * (n * 0.6f), 5, 4.2f, 0.21f, e.Position.y);
            Kick(d, 1f);
            Streaks(Up(e.Position, 0.15f), d * 0.5f, 12, 2.2f, 0.16f, Dust(0.95f, 1.7f), 0.12f);
            for (int i = 0; i < 22; i++)
            {   // the dust is pushed out all around the slab
                float a = i * 0.2856f; var o = side * Mathf.Cos(a) + d * Mathf.Sin(a);
                _motes.Emit(Mote.Billow, Up(e.Position + side * (Mathf.Cos(a) * e.Amount) + d * Mathf.Sin(a), 0.14f), o * _motes.Rand(3.6f, 6.4f) + Vector3.up * _motes.Rand(0.3f, 0.9f), _motes.Rand(0.75f, 1.3f), _motes.Rand(0.6f, 0.95f), Billow(), 0f, 0f, 4f, -1000f, 1.8f);
            }
            Grit(Up(e.Position, 0.25f), d * 0.6f, 24, 4.2f, e.Position.y);
        }

        void PlayWallLand(ref Effect e)
        {
            float k = e.T / e.Life, half = e.Size, reach = 2f, sunk = Smooth(0.05f, 0.20f, e.T), gone = Smooth(0.45f, 0.95f, k); var side = Side(e.D); var look = Along(e.D);
            var mid = Up(e.P, Floor); var foot = e.P - e.D * (reach * 0.5f); float bounce = 0.06f * Mathf.Exp(-e.T * 14f) * Mathf.Abs(Mathf.Sin(e.T * 40f));
            _pool.Draw(Look.Shade, mid, look, new Vector3(half * 2f + 1.2f, 1f, reach + 1.2f), 0, new Vector4(0.30f, 0.26f, 0.33f, 0.9f * (1f - Smooth(0.7f, 1f, k))), new Vector4(2f, 0.5f + 0.7f * (1f - Mathf.Exp(-e.T / 0.05f)), e.Seed % 41, 0.3f));
            if (gone >= 1f) return;
            var tilt = look * Quaternion.Euler(88f, 0f, 0f); Made((Stuff)(int)e.Data.x, 1f);
            for (int n = -1; n <= 1; n++)
                for (int c = 0; c < 2; c++) // it drives itself into the street, flush with it: the ring of whoever is there shows again at once
                    Block(Up(foot + side * (n * half * 0.69f) + e.D * (c * 1.04f), Mathf.Lerp(0.20f + bounce, -0.155f, sunk)), tilt * Quaternion.Euler(0f, 0f, (n * 3 + c * 5 - 2) * 0.9f), new Vector3(half * 0.62f, 0.97f, 0.34f), e.Subject + n * 5 + c * 3 + 20, gone, 1f);
            Plain();
        }

        void DrawRock(Track t)
        {
            float r = Mathf.Max(0.22f, t.Radius);
            if (r > 0.7f)
            {   // a copy as wide as the wall: a row of blocks along its true width
                var side = Side(t.D); int n = Mathf.CeilToInt(r * 2f / 0.5f);
                for (int i = 0; i < n; i++) { float x = Mathf.Lerp(-r, r, (i + 0.5f) / n), s = 0.40f + 0.12f * Mathf.Sin(i * 2.3f + t.Id); Block(Up(t.P, 0f) + side * x, Along(t.D) * Quaternion.Euler(0f, 22f * Mathf.Sin(i * 1.7f), 0f), Vector3.one * s, t.Id + i); }
                _pool.Draw(Look.Shade, Up(t.P, Floor), Along(t.D), new Vector3(r * 2.2f, 1f, 1f), 0, new Vector4(0.45f, 0.42f, 0.5f, 0.6f), new Vector4(0f, 0f, 0f, 0.6f));
                return;
            }
            var o = Up(t.P, ShotHeight - r);
            Block(o, Along(t.D) * Quaternion.Euler(0f, 25f, 0f), Vector3.one * (r * 1.9f), t.Id);
            _pool.Draw(Look.Shade, Up(t.P, Floor), Quaternion.identity, Flat(r * 3f), 0, new Vector4(0.45f, 0.42f, 0.5f, 0.7f), new Vector4(0f, 0f, 0f, 0.8f));
            if (_motes.Rand() < _dt * 30f) Puffs(Up(t.P, 0.7f), -t.D, 1, 0.4f, 0.2f);
        }
    }
}
