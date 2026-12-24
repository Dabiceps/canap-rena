using System.Collections.Generic;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>What a flying ice leaves on the ground (numbers of SplitSpikeShape). Default = nothing.</summary>
    public struct FrostBandSpec
    {
        public float Seconds, Slow, Width;
        public bool Active => Seconds > 0f && Width > 0f;
    }

    /// <summary>
    /// One piece of a band of frost, a straight strip on the ground from <see cref="From"/> to <see cref="To"/>. A shot leaves several in a row:
    /// same <see cref="ShotId"/>, <see cref="Index"/> 0, 1, 2... The last one grows while the ice flies. Lives in a fixed pool
    /// (GameplayWorld.FrostBands): read <see cref="Active"/>, and <see cref="Id"/> to know that a slot was given to another piece.
    /// </summary>
    public sealed class FrostBand
    {
        public bool Active;
        public int Id, OwnerId, ShotId, Index;
        public AugTag Tags;
        /// <summary>Ends of the strip, on the ground (they follow a slope).</summary>
        public Vector3 From, To;
        /// <summary>Full width in metres.</summary>
        public float Width;
        /// <summary>Share of the walking speed lost on it.</summary>
        public float Slow;
        /// <summary>Seconds since this piece was laid, and how long it lasts.</summary>
        public float Age, Duration;
        /// <summary>Middle of the strip.</summary>
        public Vector3 Position => (From + To) * 0.5f;
        public float Length => PlayerSimulation.Planar(To - From).magnitude;
        /// <summary>Way of the ice when it was laid (planar, unit).</summary>
        public Vector3 Direction;
    }

    /// <summary>Pic fendu: the ground the ice flew over slows the others. No mark, no status: it cannot freeze anyone nor wake a reaction.</summary>
    public sealed partial class GameplayWorld
    {
        const int MaxFrostBands = 256;
        const float FrostPiece = 0.5f; // a longer piece is closed and the next one starts
        const float FrostStep = 0.45f; // a bigger step of the ground cuts the band
        const float FrostTouchHeight = 0.6f;

        FrostBand[] _frost = System.Array.Empty<FrostBand>();
        /// <summary>The fixed pool of frost bands: read the Active ones. Empty until the first is laid.</summary>
        public IReadOnlyList<FrostBand> FrostBands => _frost;

        bool FrostGround(Vector3 p, out float y)
        {
            y = p.y;
            return Terrain != null ? Terrain.TryGetGroundHeight(p.x, p.z, out y) : Ground == null || Ground.HasGround(p);
        }

        void LayFrost(ProjectileState p, Vector3 start)
        {
            Vector3 end = p.Position, way = PlayerSimulation.Planar(end - start);
            if (way.sqrMagnitude < Epsilon * Epsilon) return;
            if (!FrostGround(end, out float y)) { p.FrostLast = null; return; } // the void keeps nothing
            end.y = y;
            way.Normalize();
            var last = p.FrostLast;
            if (last != null && (!last.Active || last.Id != p.FrostLastId || last.OwnerId != p.OwnerId || Mathf.Abs(last.To.y - y) > FrostStep)) last = null;
            if (last != null && last.Length < FrostPiece && Vector3.Dot(last.Direction, way) > 0.99f) { last.To = end; return; }

            var band = FreeFrostBand();
            band.Active = true;
            band.Id = NextObjectId();
            band.OwnerId = p.OwnerId;
            band.ShotId = p.Id;
            band.Index = p.FrostPieces++;
            band.Tags = p.Tags;
            band.From = end;
            if (last != null) band.From = last.To; // no gap between two pieces
            else if (FrostGround(start, out float from) && Mathf.Abs(from - y) <= FrostStep) band.From = new Vector3(start.x, from, start.z);
            band.To = end;
            band.Direction = way;
            band.Width = p.Frost.Width;
            band.Slow = Mathf.Clamp01(p.Frost.Slow);
            band.Age = 0f;
            band.Duration = p.Frost.Seconds;
            p.FrostLast = band;
            p.FrostLastId = band.Id;
        }

        FrostBand FreeFrostBand()
        {
            if (_frost.Length == 0)
            {
                _frost = new FrostBand[MaxFrostBands];
                for (int i = 0; i < _frost.Length; i++) _frost[i] = new FrostBand();
            }
            var oldest = _frost[0];
            for (int i = 0; i < _frost.Length; i++)
            {
                if (!_frost[i].Active) return _frost[i];
                if (_frost[i].Id < oldest.Id) oldest = _frost[i];
            }
            return oldest;
        }

        /// <summary>Ages the bands and sets the slow of each player: the strongest band it touches, never their sum, never its own.</summary>
        void StepFrost(float dt)
        {
            if (_frost.Length == 0) return;
            for (int t = 0; t < _players.Count; t++) _players[t].GroundSlow = 0f;
            for (int i = 0; i < _frost.Length; i++)
            {
                var band = _frost[i];
                if (!band.Active) continue;
                band.Age += dt;
                Vector3 middle = band.Position;
                // Too old, or the ground it lay on is gone (block broken, zone fallen).
                if (band.Age >= band.Duration - Epsilon || !FrostGround(middle, out float y) || Mathf.Abs(y - middle.y) > FrostStep) { band.Active = false; continue; }
                if (!HazardsEnabled) continue;
                Vector3 along = PlayerSimulation.Planar(band.To - band.From);
                float sqr = along.sqrMagnitude;
                for (int t = 0; t < _players.Count; t++)
                {
                    var target = _players[t];
                    if (target.Id == band.OwnerId || target.State != PlayerLifeState.Alive || band.Slow <= target.GroundSlow) continue;
                    Vector3 offset = PlayerSimulation.Planar(target.Position - band.From);
                    float k = sqr > Epsilon * Epsilon ? Mathf.Clamp01(Vector3.Dot(offset, along) / sqr) : 0f;
                    float reach = band.Width * 0.5f + target.Tuning.bodyRadius;
                    if ((offset - along * k).sqrMagnitude > reach * reach) continue;
                    if (Mathf.Abs(target.Position.y - Mathf.Lerp(band.From.y, band.To.y, k)) > FrostTouchHeight) continue;
                    target.GroundSlow = band.Slow;
                }
            }
        }

        void ClearFrost()
        {
            for (int i = 0; i < _frost.Length; i++) _frost[i].Active = false;
            for (int t = 0; t < _players.Count; t++) _players[t].GroundSlow = 0f;
        }
    }
}
