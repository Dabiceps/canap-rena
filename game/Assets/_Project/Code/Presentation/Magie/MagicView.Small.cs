using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>The small copies that no body carries: a block of ice that slides alone, a jet that flies alone, and the balls of Satellites and Fusion that hold a small copy of their spell.</summary>
    public sealed partial class MagicView
    {
        void DrawSmall()
        {
            var blocks = _world.SmallIceBlocks;
            for (int i = 0; i < blocks.Count; i++) DrawSmallBlock(blocks[i]);
            var jets = _world.SmallJets;
            for (int i = 0; i < jets.Count; i++) DrawSmallJet(jets[i]);
            var orbs = _world.CardOrbs;
            for (int i = 0; i < orbs.Count; i++) DrawCardOrb(orbs[i]);
        }

        // The same clear block as the one around the caster, knee-high, leaning on its way, with rime behind it.
        void DrawSmallBlock(IceBlockState b)
        {
            var t = Follow(Thing.Block, b.Id, b.Position, b.Direction, out bool fresh); if (t == null) return;
            float k = Mathf.Clamp(b.Scale * b.BurstScale, 0.35f, 0.9f), left = b.Duration - b.Elapsed, crack = 1f - Smooth(0.02f, 0.25f, left), rise = Smooth(-0.03f, 0.08f, t.Age);
            if (fresh) { t.Copy = true; ReadCards(t, b.OwnerId, b.Carrier, b.Lineage, b.Scale, true); Chips(Up(b.Position, 0.3f), b.Direction * 2f, 5, 0.11f); }
            var at = b.Position; var turn = BlockTurn(b.Id, Planar(_cam.transform.forward));
            _pool.Draw(Look.Shade, Up(at, Floor), turn, Flat(1.75f * k), 0, new Vector4(0.50f, 0.68f, 0.82f, 0.75f * rise), new Vector4(0f, 0f, 0f, 0.45f));
            _pool.Draw(Look.Block, Up(at, 0.02f), Quaternion.AngleAxis(-9f * Mathf.Clamp01(left * 3f), Side(b.Direction)) * turn, new Vector3(k, k * rise, k), 5, new Vector4(1f, crack, 0f, 0f));
            if (_motes.Rand() < _dt * 26f) _motes.Emit(Mote.IceChip, Up(at, 0.08f) - b.Direction * (0.3f * k), -b.Direction * _motes.Rand(0.5f, 1.6f) + Vector3.up * _motes.Rand(0.5f, 1.4f) + _motes.Around(0.4f), 0.09f, 0.35f, ChipColor, 0f, 5f, 0f, at.y);
            var f = new Form { T = t, Family = AugTag.FROST, P = at, D = b.Direction, Half = 0.72f * k, High = 0.7f * k, K = k, Small = true, Bounces = -1 };
            Wear(ref f);
        }

        // Nobody on it: a head of fire that flies low, and its flame behind, as long as what it burns.
        void DrawSmallJet(JetState j)
        {
            var at = j.Position + j.Direction * (j.Speed * _ahead); var back = Planar(j.Jet);
            var t = Follow(Thing.Jet, j.Id, at, back, out bool fresh); if (t == null) return;
            if (fresh) { t.Copy = true; ReadCards(t, j.OwnerId, j.Carrier, j.Lineage, j.Scale, true); }
            float on = Mathf.Clamp01(t.Age / 0.05f), L = Mathf.Max(0.2f, j.Length * on), w = Mathf.Clamp(j.HalfWidth, 0.22f, 0.5f); var mouth = Up(at, 0.45f); var mid = mouth + back * (L * 0.5f);
            FireGlow(at + back * (L * 0.4f), 1.0f, 0.7f);
            _pool.Draw(Look.Fire, mid, FacingFrom(mid, back), new Vector3(L + 0.1f, 2f * w + 0.5f, 1f), 4, new Vector4(7f, _time + j.Id * 0.37f, t.Age + 0.02f, 1f), new Vector4(1f, L, w), Vector4.zero, new Vector4(back.x, 0f, back.z, 0f));
            _motes.Put(Mote.FireDrop, mouth, j.Direction, 0.30f, 2.1f, Ember, j.Id * 0.1f, 0.12f);
            if (_motes.Rand() < _dt * 26f) _motes.Emit(Mote.FireDrop, mouth + back * (L * _motes.Rand(0.3f, 0.9f)), back * _motes.Rand(1.5f, 3.5f) + _motes.Around(1f) * 0.5f, 0.10f, _motes.Rand(0.12f, 0.24f), Ember, 2.0f, 0f, 2f);
            if (_motes.Rand() < _dt * 12f) _motes.Emit(Mote.Billow, Up(at, 0.1f), back * 1.6f + Vector3.up * 0.3f, _motes.Rand(0.22f, 0.36f), 0.40f, Billow(0.5f), 0f, 0f, 3f, -1000f, 1.8f);
            var f = new Form { T = t, Family = AugTag.FIRE, P = at + back * (L * 0.6f), D = back, Half = w, High = 0.7f, K = j.Scale, Small = true, Bounces = -1 };
            Wear(ref f);
        }

        void SmallJetLands(Vector3 feet)
        {
            Roll(feet, 0.2f, 5, 2.4f, 0.45f, Billow(), 0.45f); Rubble(false, Up(feet, 0.05f), Vector3.zero, 4, 2.6f, 0.10f, feet.y);
            for (int i = 0; i < 6; i++) _motes.Emit(Mote.FireDrop, Up(feet, 0.15f), _motes.Around(1f) * _motes.Rand(1f, 2.6f), 0.11f, _motes.Rand(0.2f, 0.4f), Ember, 2.1f, 7f, 1.5f, feet.y);
            Sweep(feet, Vector3.zero, FireLight * 0.5f, 1.3f, 0.18f);
        }

        // Pieces of the matter of the spell, turning on themselves: small, held together, read as a thing that waits.
        void DrawCardOrb(CardOrbState o)
        {
            var t = Follow(Thing.Orb, o.Id, o.Position, o.Direction, out bool fresh); if (t == null) return;
            var family = o.Tags & GameplayWorld.Families;
            if (fresh) { t.Copy = true; t.Tags = family; t.Owner = o.OwnerId; }
            float rise = Smooth(0f, 0.15f, t.Age), blink = o.Twin || o.Remaining > 1f || Mathf.Repeat(o.Remaining * 6f, 1f) > 0.35f ? 1f : 0.55f, r = o.Radius * rise * blink * (o.Twin ? 1.25f : 1f);
            var heart = Up(o.Position, ShotHeight); var f = new Form { T = t, Family = family, P = o.Position, D = o.Direction, Half = r, High = ShotHeight, K = 0.6f, Small = true, Bounces = -1 };
            _pool.Draw(Look.Shade, Up(o.Position, Floor), Quaternion.identity, Flat(0.75f), 0, new Vector4(0.40f, 0.38f, 0.48f, 0.5f * rise), new Vector4(3f, 1f, o.Id * 7f, 0.5f));
            if ((family & AugTag.FIRE) != 0) FireGlow(o.Position, 0.7f, 0.4f * rise);
            var way = Side(Planar(o.Direction)); float turn = _time * 6f + o.Id;
            if ((family & AugTag.SHOCK) != 0)
            {   // the heart of the spark left on the ground: splinters that jump, never a figure
                float beat = Beat(14f) + o.Id * 3f;
                _pool.Draw(Look.Light, Up(o.Position, Floor), Quaternion.identity, Flat(1.0f), 0, LineLight * (0.45f * rise), new Vector4(0.5f, 0f));
                for (int i = 0; i < 5; i++) { float a = i * 1.2566f + 1.2f * Chance(beat + i); Spike(heart, new Vector3(Mathf.Cos(a), 0.9f * (Chance(beat + i * 5f) - 0.4f), Mathf.Sin(a)).normalized, r * (0.9f + 0.9f * Chance(beat + i * 3f)), 0.12f, 1f); }
            }
            else if ((family & AugTag.WATER) != 0)
            {   // one round drop that stretches as it goes, two small ones after it
                _motes.Put(Mote.WaterDrop, heart, way, r * 1.55f, 1.25f + 0.15f * Mathf.Sin(turn * 2f), DropColor, o.Id * 0.13f);
                _motes.Put(Mote.WaterDrop, heart + Vector3.up * (r * 0.25f), way, r * 0.75f, 1.2f, WaterPale, o.Id * 0.17f);
                for (int i = 1; i < 3; i++) _motes.Put(Mote.WaterDrop, heart - way * (r * (0.9f + 0.7f * i)) + Vector3.up * (0.06f * Mathf.Sin(turn * 1.7f + i)), way, r * (0.62f - 0.16f * i), 1.5f, WaterPale, i * 0.3f);
            }
            else if ((family & AugTag.FIRE) != 0)
            {
                _motes.Put(Mote.FireDrop, heart, way, r * 1.9f, 1.5f, Ember, o.Id * 0.1f, 0.12f);
                for (int i = 1; i < 3; i++) _motes.Put(Mote.FireDrop, heart - way * (r * 1.1f * i) + Vector3.up * (0.05f * Mathf.Sin(turn * 2f + i)), way, r * (1.3f - 0.4f * i), 2f, Ember, i * 0.2f, 0.12f);
            }
            else if ((family & AugTag.FROST) != 0)
                for (int i = 0; i < 5; i++) { float a = turn * 0.3f + i * 1.2566f; var d = new Vector3(Mathf.Cos(a), 0.7f * Mathf.Sin(i * 2.4f), Mathf.Sin(a)).normalized; Tusk(heart - d * (r * 0.15f), heart + d * (r * (1.15f + 0.3f * Mathf.Sin(i * 1.9f))), r * 0.75f, o.Id + i); }
            else if ((family & AugTag.STONE) != 0)
            {
                Bit(in f, heart, new Vector3(Mathf.Cos(turn * 0.3f), 0.2f, Mathf.Sin(turn * 0.3f)), r * 2.2f, o.Id);
                for (int i = 0; i < 2; i++) { float a = turn * 0.6f + i * 3.14f; Bit(in f, heart + new Vector3(Mathf.Cos(a), -0.3f, Mathf.Sin(a)) * (r * 1.3f), way, r * 0.8f, o.Id + i + 1); }
            }
            else
                for (int i = 0; i < 4; i++)
                {
                    float a = turn + i * 1.5708f; var d = new Vector3(Mathf.Cos(a), 0.35f * Mathf.Sin(a * 1.3f + i), Mathf.Sin(a));
                    Bit(in f, heart + d * (r * 0.55f), new Vector3(-d.z, 0.2f, d.x), r * 1.5f, o.Id + i);
                }
        }
    }
}
