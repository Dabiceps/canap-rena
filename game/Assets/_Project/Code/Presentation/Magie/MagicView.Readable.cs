using CanapRena.Gameplay;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>
    /// What keeps the street readable when a cast fills it with fire. The light of many fires on the same stones is shared between them instead of piling up,
    /// and what a ball with cards would draw over a character is thinned: the more of them on one body, the thinner each.
    /// </summary>
    public sealed partial class MagicView
    {
        /// <summary>Light several fires may put together on the same stone. One alone may be stronger: it is never touched.</summary>
        const float MostGlow = 1.3f;
        /// <summary>Part of a body that fire may hide, however many balls pass over it.</summary>
        const float MostHidden = 0.45f;
        const int MaxGlows = 72, MaxPeople = 4;

        struct Glow { public Vector3 At; public float Reach, Force; }
        readonly Glow[] _glows = new Glow[MaxGlows];
        int _glowCount;

        static readonly int BodiesId = Shader.PropertyToID("_MagicBodies");
        readonly Vector4[] _people = new Vector4[MaxPeople]; // feet, and how much one layer of fire shows over it
        readonly float[] _layers = new float[MaxPeople], _covered = new float[MaxPeople];

        // Light only adds: on a lilac street fire would light it pink. Less blue under it first, then the light. Drawn at the end of the image, when all of them are known.
        void FireGlow(Vector3 feet, float reach, float force)
        {
            if (_glowCount < MaxGlows && reach > 0.01f && force > 0.004f) _glows[_glowCount++] = new Glow { At = Up(feet, Floor), Reach = reach, Force = force };
        }

        void DrawGlows()
        {
            for (int i = 0; i < _glowCount; i++)
            {
                ref var g = ref _glows[i]; float all = 0f;
                for (int j = 0; j < _glowCount; j++)
                {   // measured half way between the two, where they add up
                    ref var o = ref _glows[j]; float far = (g.At - o.At).sqrMagnitude * 0.25f / (o.Reach * o.Reach);
                    if (far < 1f) all += Mathf.Log(1f + o.Force) * (1f - far) * (1f - far);
                }
                // each light multiplies what is under it: they are shared by their logarithm
                float part = Mathf.Min(1f, Mathf.Log(1f + Mathf.Max(MostGlow, g.Force)) / Mathf.Max(all, 1e-4f)), force = Mathf.Pow(1f + g.Force, part) - 1f;
                _pool.Draw(Look.Shade, g.At, Quaternion.identity, Flat(g.Reach * 1.7f), 0, new Vector4(1f, 0.84f, 0.50f, Mathf.Clamp01(g.Force * 0.7f) * part), new Vector4(0f, 0f, 0f, 1f));
                _pool.Draw(Look.Light, g.At, Quaternion.identity, Flat(g.Reach * 2f), 1, FireLight * force, new Vector4(g.Reach, 0f));
            }
            _glowCount = 0;
        }

        // Before anything is drawn: where the characters are, and how thin fire must be over each.
        void ReadBodies()
        {
            var players = _world.Players;
            for (int i = 0; i < MaxPeople; i++)
            {
                _covered[i] = _layers[i] > _covered[i] ? _layers[i] : Mathf.Lerp(_layers[i], _covered[i], Mathf.Exp(-_dt * 9f)); _layers[i] = 0f;
                bool there = i < players.Count && players[i].State == PlayerLifeState.Alive;
                _people[i] = there ? (Vector4)players[i].Position : default;
                _people[i].w = there ? 1f - Mathf.Pow(1f - MostHidden, 1f / Mathf.Max(1f, _covered[i])) : 1f; // 1 = nothing to spare here
            }
            Shader.SetGlobalVectorArray(BodiesId, _people);
        }

        /// <summary>On the screen, how far this point is from the character, in metres.</summary>
        float FromBody(int i, Vector3 p)
        {
            var a = (Vector3)_people[i] + Vector3.up * 0.2f; var view = (a - _eye).normalized;
            Vector3 up = Vector3.up * 1.3f, to = p - a; up -= view * Vector3.Dot(up, view); to -= view * Vector3.Dot(to, view);
            return (to - up * Mathf.Clamp01(Vector3.Dot(to, up) / Mathf.Max(up.sqrMagnitude, 1e-4f))).magnitude;
        }

        /// <summary>No character there on the screen: smoke may hang.</summary>
        bool Clear(Vector3 p)
        {
            for (int i = 0; i < MaxPeople; i++) if (_people[i].w < 1f && FromBody(i, p) < 0.75f) return false;
            return true;
        }

        /// <summary>Counts what a ball puts over the characters. 0-1: how much of its tail lies on one of them.</summary>
        float OverBodies(Vector3 heart, Vector3 d, float size)
        {
            float on = 0f;
            for (int i = 0; i < MaxPeople; i++)
            {
                if (_people[i].w >= 1f) continue;
                float head = FromBody(i, heart), tail = Mathf.Min(FromBody(i, heart - d * (0.7f * size)), FromBody(i, heart - d * (1.4f * size)));
                if (Mathf.Min(head, tail) < 0.45f * size + 0.35f) _layers[i]++;
                on = Mathf.Max(on, 1f - Smooth(0.35f, 0.35f + 0.6f * size, tail));
            }
            return on;
        }

        // Several fires bursting on the same spot: thinned like the balls. One alone keeps its drawing.
        bool Piled(ref Effect e)
        {
            int near = 0;
            for (int i = 0; i < MaxFx; i++)
                if (_fx[i].On && (_fx[i].Kind == Fx.FireHit || _fx[i].Kind == Fx.FireBlast) && _fx[i].T < 0.4f && Planar2(_fx[i].P - e.P).sqrMagnitude < 2.6f) near++;
            if (near < 2 || _sinceBuilt > 0.6f) return false;
            for (int i = 0; i < MaxPeople; i++) if (_people[i].w < 1f && Planar2((Vector3)_people[i] - e.P).sqrMagnitude < 2.6f) _layers[i]++;
            return true;
        }
    }
}
