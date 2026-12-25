using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>Shadow: soft violet ink. The shadow of the caster peels off the ground and stands up, still tied to their feet; the light goes out around it. A flat hooded figure with no legs, no ring and no face, its caster's sign glowing on the chest: never taken for a player.</summary>
    public sealed partial class MagicView
    {
        static readonly Color InkColor = new Color(0.050f, 0.028f, 0.115f, 0.95f);
        const float InkSize = 2.1f, InkFade = 0.30f;

        void DrawShadows()
        {
            var list = _world.Shadows;
            for (int i = 0; i < list.Count; i++)
            {
                var s = list[i];
                var t = Follow(Thing.Shadow, s.Id, s.Position, s.Facing, out bool fresh);
                if (t == null) continue;
                if (fresh)
                {
                    t.Radius = s.Radius; t.Drawn = s.Position; ReadCards(t, s.OwnerId, s.Carrier, s.Lineage, s.Radius / 0.4f, s.Generation > 0);
                    var caster = _world.GetPlayer(s.OwnerId);
                    if (caster != null) { ref var r = ref Add(Fx.InkRun, caster.Position, s.Position - caster.Position, 0.45f); r.Subject = s.Id; }
                    float w = s.Radius / 0.4f; Splashes(s.Position, 0.62f * w, 1.25f * w, 0.62f, true); InkBurst(Up(s.Position, 0.3f), Vector3.up * 0.8f, 16, s.Position.y); Blot(s.Position, 0.95f * w, 1.9f); Kick(Vector3.zero, 0.25f); // it comes up out of the ground
                }
                var before = t.Drawn; t.Drawn = Vector3.Lerp(t.Drawn, s.Position, 1f - Mathf.Exp(-_dt * 30f));
                float sideways = _dt > 0f ? Vector3.Dot(t.Drawn - before, _cam.transform.right) / _dt : 0f;
                t.Lean = Mathf.Lerp(t.Lean, Mathf.Clamp(-sideways * 0.16f, -0.6f, 0.6f), 1f - Mathf.Exp(-_dt * 9f));
                t.Arm = Mathf.MoveTowards(t.Arm, 0f, _dt * 4.5f);
                float born = Smooth(0f, 0.24f, t.Age), going = s.Remaining < 0.6f ? 0.5f + 0.5f * Mathf.Cos(_time * 18f) : 1f, k = t.Radius / 0.4f; // about to go: it thins out
                _pool.Draw(Look.Ground, Up(t.Drawn, Floor), Quaternion.Euler(0f, t.Id * 40f, 0f), Flat(1.7f * k), 1, new Vector4(4f, _time, 0.5f + 0.5f * born, 0.95f), new Vector4(0.60f * k, 0f, t.Id % 29));
                Gloom(t, k, born);
                if ((t.Build.Marks & Echoes) != 0) { t.Start = Vector3.Lerp(t.Start, t.Drawn - Planar(_cam.transform.right) * 0.62f, 1f - Mathf.Exp(-_dt * 5f)); Figure(t.Start, k * 0.94f, t.Owner, t.Lean, born, 0.12f, 0.42f, t.Id + 3, Mathf.Max(0f, t.Arm - 0.35f), t.Side); } // its echo, a step late
                var lunge = t.Lag * (0.55f * Mathf.Sin(Mathf.Clamp01(t.Arm) * Mathf.PI)); // it throws itself into its blow
                Figure(t.Drawn + lunge, k * (1f + 0.10f * t.Arm), t.Owner, t.Lean, born, 0f, Mathf.Lerp(0.6f, 1f, going), t.Id, t.Arm, t.Side);
                var f = new Form { T = t, Family = AugTag.SHADOW, P = t.Drawn, D = Planar(s.Facing), Half = 0.38f * k, High = 1.3f * k, K = k, Still = true, Bounces = -1 }; Wear(ref f);
                if (_motes.Rand() < _dt * 9f) _motes.Emit(Mote.Dust, Up(t.Drawn, 0.3f) + _motes.Around(0.6f) * 0.3f, Vector3.up * 0.7f, 0.45f, 0.7f, new Color(0.07f, 0.04f, 0.15f, 0.6f), 0f, 0f, 0.6f, -1000f, 0.5f);
            }
        }

        static readonly Vector4 InkLight = new Vector4(0.50f, 0.22f, 1.10f, 0f);

        // The dark it stands in, a violet light at the edge of that dark, and the shadow that still ties it to its caster.
        void Gloom(Track t, float k, float born)
        {
            float pulse = 0.88f + 0.12f * Mathf.Sin(_time * 3.1f + t.Id), blow = 1f + 0.9f * t.Arm; var foot = Up(t.Drawn, Floor);
            _pool.Draw(Look.Shade, foot, Quaternion.identity, Flat(3.0f * k), 0, new Vector4(0.24f, 0.17f, 0.42f, 0.80f * born), new Vector4(0f, 0f, 0f, 0.95f));
            _pool.Draw(Look.Light, foot, Quaternion.identity, Flat(4.6f * k), 0, InkLight * (0.72f * born * pulse * blow), new Vector4(2.3f * k, 1.05f * k, 0.85f * k));
            _pool.Lamp(Up(t.Drawn, 1.0f), new Color(0.55f, 0.32f, 1f), 3.2f * born * pulse * blow, 3.4f * k);
            var caster = _world.GetPlayer(t.Owner);
            if (caster != null && caster.State == PlayerLifeState.Alive)
            {
                var way = Planar2(t.Drawn - caster.Position); float far = way.magnitude;
                if (far > 0.6f && Mathf.Abs(t.Drawn.y - caster.Position.y) < 0.4f) _pool.Draw(Look.Shade, Up(caster.Position + way * 0.5f, Floor), Along(way / far), new Vector3(0.46f, 1f, far), 0, new Vector4(0.30f, 0.21f, 0.48f, 0.70f * born), new Vector4(4f, 0f, t.Id % 13));
            }
            if (_motes.Rand() < _dt * 16f) { var o = _motes.Around(0f); _motes.Emit(Mote.InkDrop, Up(t.Drawn, _motes.Rand(0.5f, 1.5f) * k) + o * (0.30f * k), Vector3.up * _motes.Rand(0.9f, 1.9f) + o * 0.3f, _motes.Rand(0.07f, 0.13f), _motes.Rand(0.35f, 0.65f), _motes.Rand() < 0.35f ? InkFlash : InkColor, 2.2f, -1.5f, 0.5f); } // it burns off upward
        }

        // Leaning back toward the eye, else the high camera flattens it.
        void Figure(Vector3 feet, float k, int owner, float lean, float born, float torn, float strength, int seed, float arm, float side)
        {
            var turn = Along(Planar(_cam.transform.forward)) * Quaternion.Euler(24f, 0f, 0f); k *= 1.30f; float size = InkSize * k;
            var at = Up(feet, 0.03f) + turn * Vector3.up * (size * 0.5f - 0.12f);
            _pool.Draw(Look.Ink, at, turn, new Vector3(size, size, 1f), 5, new Vector4(_time, born, torn, strength), new Vector4(((owner % 4) + 4) % 4, lean, k, seed % 17), new Vector4(arm, side));
        }

        void ShadowGone(Track t)
        {
            if (t.Touched) return; // torn by a blow
            Blot(t.Drawn, 0.75f * t.Radius / 0.4f, 1.5f); ref var e = ref Add(Fx.InkSink, t.Drawn, t.D, 0.35f, t.Radius / 0.4f); e.Subject = t.Owner;
        }

        void ShadowEvent(in GameplayEvent e)
        {
            var d = Planar(e.Direction);
            if (e.Kind == GameplayEventKind.ShadowBroken)
            {
                var t = Find(Thing.Shadow, e.SubjectId);
                if (t != null) t.Touched = true;
                ref var f = ref Add(Fx.InkTear, e.Position, d, 0.42f, t != null ? t.Radius / 0.4f : 1f); f.Subject = e.PlayerId;
                InkBurst(Up(e.Position, 0.7f), d * 0.6f, 30, e.Position.y); Splashes(e.Position, 0.60f, 1.10f, 0.55f, true); Blot(e.Position + d * 0.3f, 1.15f, 2.2f); Streaks(Up(e.Position, 0.8f), d * 0.5f, 10, 1.3f, 0.15f, InkFlash, 0.5f); Kick(d, 0.5f);
                return;
            }
            if (e.Kind == GameplayEventKind.ShadowCopy) { Add(Fx.InkMark, e.Position, Vector3.zero, Mathf.Max(0.1f, e.Amount), 0.5f); return; }
            var who = Find(Thing.Shadow, e.SubjectId);
            if (who != null) { who.Arm = 1f; who.Lag = d; who.Side = Vector3.Dot(d, _cam.transform.right) >= 0f ? 1f : -1f; }
            float reach = Mathf.Max(0.5f, e.Amount); Add(Fx.Stroke, e.Position, d, 0.24f, reach);
            Sweep(e.Position, d, InkLight * 2.4f, reach + 0.9f, 0.26f); Streaks(Up(e.Position + d * (reach * 0.4f), 0.75f), d * 1.6f, 12, 1.6f, 0.17f, InkFlash, 0.35f); var far = e.Position + d * (reach * 0.75f); InkBurst(Up(far, 0.6f), d * 1.4f, 14, e.Position.y); Blot(far, 0.60f, 1.4f); Rubble(false, Up(far, 0.05f), d * 0.7f, 4, 2.6f, 0.11f, e.Position.y); Kick(d, 0.45f);
        }

        void PlayStroke(ref Effect e)
        {
            float k = e.T / e.Life;
            _pool.Draw(Look.Ground, Up(e.P, 0.55f), Along(e.D), Flat(e.Size * 2.05f), 10, new Vector4(6f, _time, Smooth(-0.15f, 0.65f, k), 1f - Smooth(0.7f, 1f, k)), new Vector4(e.Size, 0f, e.Seed % 19));
        }

        void PlayInkEnd(ref Effect e)
        {
            float k = e.T / e.Life; bool torn = e.Kind == Fx.InkTear;
            Figure(e.P, e.Size, e.Subject, 0f, torn ? 1f : 1f - k, torn ? k : 0f, 1f, e.Seed, 0f, 1f);
            _pool.Draw(Look.Ground, Up(e.P, Floor), Quaternion.identity, Flat(1.7f * e.Size), 1, new Vector4(4f, _time, 1f, 0.95f * (1f - k)), new Vector4(0.60f * e.Size, 0f, e.Seed % 29));
        }

        // Ink running on the ground from the caster to where the shadow stands up.
        void PlayInkRun(ref Effect e)
        {
            float length = Planar2(e.D).magnitude, head = Mathf.Clamp01(e.T / 0.14f), fade = 1f - Smooth(0.18f, 0.45f, e.T); var d = Planar(e.D); int n = Mathf.Min(9, 2 + (int)(length / 0.55f));
            for (int i = 0; i < n; i++)
            {
                float k = (i + 0.5f) / n;
                if (k > head) break;
                var p = e.P + e.D * k + Side(d) * (0.14f * Mathf.Sin(k * 9f + e.Seed)); float r = 0.30f + 0.10f * Mathf.Sin(i * 2.7f);
                _pool.Draw(Look.Ground, Up(p, Floor), Along(d), new Vector3(r * 1.5f, 1f, length / n * 1.9f + 0.2f), 1, new Vector4(4f, _time, 1f, fade), new Vector4(r * 0.72f, 0f, i * 3f));
            }
        }

        // Where the blow comes again: the ring closes on the middle when it falls. True size.
        void PlayInkMark(ref Effect e)
        {
            float k = e.T / e.Life; bool area = e.Extra > 0f;
            _pool.Draw(Look.Ground, Up(e.P, Floor + 0.004f), Quaternion.identity, Flat(e.Size * 2.4f), 1, new Vector4(4f, _time, area ? 1f : 0.65f + 0.45f * k, area ? 1f - k : 0.6f + 0.4f * k), new Vector4(e.Size, 0f, e.Seed % 29));
            if (area) return;
            for (int i = 0; i < 6; i++) { float a = i * 1.047f + e.T * 3f; var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); _motes.Put(Mote.InkDrop, Up(e.P + o * (e.Size * Mathf.Lerp(1.9f, 0.5f, k * k)), 0.12f), -o, 0.15f, 2f, new Color(0.20f, 0.12f, 0.42f, 0.95f), i * 0.1f); }
            if (e.T + _dt >= e.Life) { InkBurst(Up(e.P, 0.3f), Vector3.zero, 14, e.P.y); Splashes(e.P, e.Size, 0.85f, 0.5f, true); Blot(e.P, e.Size, 1.4f); }
        }

        static readonly Color InkFlash = new Color(0.52f, 0.34f, 0.95f, 0.95f);

        // The figure touches someone.
        void InkHits(Vector3 feet, Vector3 d)
        {
            InkBurst(Up(feet, ShotHeight), d * 1.3f, 16, feet.y); Streaks(Up(feet, ShotHeight), d * 0.8f, 9, 1.2f, 0.15f, InkFlash, 0.5f); Blot(feet + d * 0.35f, 0.85f, 1.8f); Kick(d, 0.5f);
        }

        void InkBurst(Vector3 p, Vector3 d, int n, float floor)
        {
            for (int i = 0; i < n; i++) _motes.Emit(Mote.InkDrop, p + _motes.Around(0.5f) * 0.2f, d * _motes.Rand(0.5f, 2.6f) + _motes.Around(1.3f) * 2.8f, _motes.Rand(0.11f, 0.22f), _motes.Rand(0.3f, 0.6f), InkColor, 1.9f, 10f, 0f, floor);
            for (int i = 0; i < n / 5; i++) _motes.Emit(Mote.Dust, p, _motes.Around(0.6f) + d, 0.7f, 0.45f, new Color(0.08f, 0.045f, 0.17f, 0.75f), 0f, 0f, 3f, -1000f, 1.5f);
        }

        void DrawInkShot(Track t)
        {
            var o = Up(t.P, ShotHeight); float r = Mathf.Clamp(t.Radius, 0.18f, 0.6f);
            for (int i = 0; i < 6; i++) _motes.Put(Mote.InkDrop, o - t.D * (r * 0.7f * i) + Vector3.up * (0.05f * Mathf.Sin(_time * 16f + i * 1.9f)), t.D, r * (2.2f - 0.28f * i), 1.7f, i == 0 ? new Color(0.13f, 0.075f, 0.29f, 0.95f) : InkColor, i * 0.13f);
            _pool.Draw(Look.Shade, Up(t.P, Floor), Along(t.D), new Vector3(r * 2f, 1f, r * 5f), 0, new Vector4(0.4f, 0.34f, 0.52f, 0.7f), new Vector4(0f, 0f, 0f, 0.8f));
        }
    }
}
