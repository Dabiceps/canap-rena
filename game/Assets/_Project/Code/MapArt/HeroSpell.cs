using System.Collections.Generic;
using UnityEngine;

namespace CanapRena.MapArt
{
    /// <summary>
    /// The gesture of a spell, written as key poses: a wind-up that lives in the first images (the spell is already gone: nothing is delayed), the
    /// blow, what the momentum carries, the way back. A spell that lasts has a pose held as long as it does, one for each press that acts on it,
    /// and an end. HeroMotion adds it over the guard or the run: the free hand goes where the key says, the back, the hips and the feet follow.
    /// </summary>
    sealed class HeroSpell
    {
        /// <summary>How a key is reached: eased both ways, struck (fast then braked), or gathered (slow then fast).</summary>
        public enum Way { Ease, Strike, Gather }

        public struct Pose
        {
            /// <summary>The free hand from its shoulder, in the frame of the player (x = his right, z = where he looks), 1 = the arm straight. The other hand likewise, with the weapon in it.</summary>
            public Vector3 Hand, Other;
            /// <summary>How much each hand belongs to the gesture (0-1).</summary>
            public float Free, Both;
            /// <summary>Where the fingers of the free hand point, zero = along the forearm.</summary>
            public Vector3 Fingers;
            /// <summary>The back, in degrees: forward, to his right, turned to his right (the left shoulder comes forward).</summary>
            public float Bend, Side, Turn;
            /// <summary>The hips and each foot, in metres. A foot above the ground carries nothing.</summary>
            public Vector3 Hips, Left, Right;

            public static Pose Mix(in Pose a, in Pose b, float t)
            {
                Pose p;
                // a hand that comes from (or goes back to) the guard has no place of its own there
                p.Hand = a.Free <= 0.001f ? b.Hand : b.Free <= 0.001f ? a.Hand : Vector3.Slerp(a.Hand, b.Hand, t);
                p.Other = a.Both <= 0.001f ? b.Other : b.Both <= 0.001f ? a.Other : Vector3.Slerp(a.Other, b.Other, t);
                p.Fingers = a.Free <= 0.001f ? b.Fingers : b.Free <= 0.001f ? a.Fingers : Vector3.Lerp(a.Fingers, b.Fingers, t);
                p.Free = Mathf.Lerp(a.Free, b.Free, t); p.Both = Mathf.Lerp(a.Both, b.Both, t);
                p.Bend = Mathf.Lerp(a.Bend, b.Bend, t); p.Side = Mathf.Lerp(a.Side, b.Side, t); p.Turn = Mathf.Lerp(a.Turn, b.Turn, t);
                p.Hips = Vector3.Lerp(a.Hips, b.Hips, t);
                p.Left = Step(a.Left, b.Left, t); p.Right = Step(a.Right, b.Right, t);
                return p;
            }

            /// <summary>A foot that goes elsewhere on the ground is lifted on its way.</summary>
            static Vector3 Step(Vector3 a, Vector3 b, float t)
            {
                var p = Vector3.Lerp(a, b, t);
                float far = new Vector2(b.x - a.x, b.z - a.z).magnitude;
                p.y += Mathf.Sin(Mathf.PI * t) * 0.09f * Mathf.Clamp01(far / 0.25f);
                return p;
            }
        }

        /// <summary>A pose and the time it is reached (s).</summary>
        public sealed class Key
        {
            public readonly float At;
            public readonly Way By;
            public Pose Pose;
            public Key(float at, Way by, float x, float y, float z, float bend = 0f, float turn = 0f, float side = 0f)
            {
                At = at; By = by;
                Pose.Hand = new Vector3(x, y, z); Pose.Free = 1f; Pose.Bend = bend; Pose.Turn = turn; Pose.Side = side;
            }
            /// <summary>The way back to the guard ends here.</summary>
            public Key(float at) { At = at; By = Way.Ease; }

            public Key Hips(float x, float y, float z) { Pose.Hips = new Vector3(x, y, z); return this; }
            public Key Feet(float leftX, float leftZ, float rightX, float rightZ) { Pose.Left = new Vector3(leftX, 0f, leftZ); Pose.Right = new Vector3(rightX, 0f, rightZ); return this; }
            public Key Air(float left, float right) { Pose.Left.y = left; Pose.Right.y = right; return this; }
            public Key Other(float x, float y, float z, float weight = 1f) { Pose.Other = new Vector3(x, y, z); Pose.Both = weight; return this; }
            public Key Fingers(float x, float y, float z) { Pose.Fingers = new Vector3(x, y, z); return this; }
        }

        /// <summary>The body goes this long before the hand (s): the hips and the back pull the arm.</summary>
        const float BodyFirst = 0.022f;

        public readonly string Id;
        public Key[] Cast, Hold, Act, ActLeft, End;
        /// <summary>The legs do not run under it: he flies, slides or is planted.</summary>
        public bool Still;
        /// <summary>The spell comes to its act by itself when its time is over.</summary>
        public bool ActsAlone;
        /// <summary>Held by the button: for this long at most (s). Zero: HeroMotion asks the simulation.</summary>
        public float Held;

        HeroSpell(string id, params Key[] cast) { Id = id; Cast = cast; }

        public static float Length(Key[] keys) => keys[keys.Length - 1].At;

        /// <summary>The pose at this time; a loop goes from its last key back to the first.</summary>
        public static Pose At(Key[] keys, float time, bool loop)
        {
            var hand = One(keys, time, loop); var body = One(keys, time + BodyFirst, loop);
            hand.Bend = body.Bend; hand.Side = body.Side; hand.Turn = body.Turn; hand.Hips = body.Hips;
            return hand;
        }

        static Pose One(Key[] keys, float time, bool loop)
        {
            int last = keys.Length - 1;
            if (last == 0) return keys[0].Pose;
            if (loop) time = Mathf.Repeat(time, keys[last].At);
            else if (time >= keys[last].At) return keys[last].Pose;
            if (time <= keys[0].At) return keys[0].Pose;
            int i = 0;
            while (i < last - 1 && time >= keys[i + 1].At) i++;
            float t = Mathf.Clamp01((time - keys[i].At) / (keys[i + 1].At - keys[i].At)), left = 1f - t;
            t = keys[i + 1].By == Way.Strike ? 1f - left * left * left : keys[i + 1].By == Way.Gather ? t * t : t * t * (3f - 2f * t);
            return Pose.Mix(keys[i].Pose, keys[i + 1].Pose, t);
        }

        // ---- the gestures ----
        const Way E = Way.Ease, S = Way.Strike, G = Way.Gather;
        static Key K(float at, Way by, float x, float y, float z, float bend = 0f, float turn = 0f, float side = 0f) => new Key(at, by, x, y, z, bend, turn, side);
        static Key Back(float at) => new Key(at);

        static readonly Dictionary<string, HeroSpell> All = new Dictionary<string, HeroSpell>();

        /// <summary>The gesture of a spell; an older spell without its own is thrown, or laid on the ground.</summary>
        public static HeroSpell Of(string id, bool onGround) => id != null && All.TryGetValue(id, out var g) ? g : All[onGround ? "SPELL_SPLIT_SPIKE" : "SPELL_FIREBALL"];

        static void Add(HeroSpell g) => All[g.Id] = g;

        static HeroSpell()
        {
            // Boule de feu: thrown from the ear, palm first, the whole shoulder behind it.
            Add(new HeroSpell("SPELL_FIREBALL",
                K(0f, E, -0.45f, 0.15f, -0.45f, -4f, -26f, -6f).Hips(0f, -0.03f, -0.06f),
                K(0.075f, S, 0.05f, 0.06f, 1f, 18f, 30f, 6f).Hips(0f, -0.05f, 0.13f).Feet(0f, 0.14f, 0f, 0f).Fingers(0f, 0.8f, 0.6f),
                K(0.17f, E, 0.12f, 0.02f, 0.98f, 21f, 34f, 7f).Hips(0f, -0.06f, 0.15f).Feet(0f, 0.14f, 0f, 0f).Fingers(0f, 0.5f, 0.9f),
                K(0.27f, E, 0.40f, -0.45f, 0.65f, 16f, 24f, 5f).Hips(0f, -0.05f, 0.09f).Feet(0f, 0.14f, 0f, 0f),
                Back(0.42f)));

            // Trainee de poudre: he sows behind him, low, from side to side; let go, he strikes the match and flings it back along the line.
            Add(new HeroSpell("SPELL_POWDER_TRAIL",
                K(0f, E, 0.35f, -0.35f, 0.55f, 14f, 14f),
                K(0.10f, S, -0.45f, -0.72f, -0.45f, 20f, -26f, -8f).Hips(0f, -0.09f, 0f))
            {
                Hold = new[]
                {
                    K(0f, E, -0.45f, -0.72f, -0.45f, 20f, -26f, -8f).Hips(0f, -0.09f, 0f),
                    K(0.20f, E, -0.80f, -0.45f, -0.35f, 16f, -34f, -11f).Hips(0f, -0.07f, 0f),
                    K(0.42f, E, -0.45f, -0.72f, -0.45f, 20f, -26f, -8f).Hips(0f, -0.09f, 0f),
                },
                End = new[]
                {
                    K(0f, E, 0.45f, 0.05f, 0.50f, 6f, 24f, 4f).Hips(0f, -0.02f, 0.03f),
                    K(0.10f, S, -0.60f, -0.15f, -0.78f, 14f, -46f, -12f).Hips(-0.05f, -0.08f, -0.03f),
                    K(0.22f, E, -0.66f, -0.02f, -0.72f, 10f, -48f, -13f).Hips(-0.05f, -0.07f, -0.03f),
                    Back(0.44f),
                },
            });

            // Reacteur: arms locked on the jet, thrown back by it, the legs hang in front; then he lands on one hand.
            Add(new HeroSpell("SPELL_JET",
                K(0f, E, 0.1f, -0.3f, 0.35f, 24f).Hips(0f, -0.14f, 0f).Other(-0.1f, -0.3f, 0.35f, 0.7f),
                K(0.08f, S, 0.12f, -0.25f, 0.96f, -20f).Hips(0f, 0.10f, -0.05f).Air(0.24f, 0.16f).Other(-0.12f, -0.3f, 0.92f, 0.85f).Fingers(0f, 0.9f, 0.4f))
            {
                Still = true,
                Hold = new[]
                {
                    K(0f, E, 0.12f, -0.25f, 0.96f, -20f, 4f, -4f).Hips(0f, 0.10f, -0.05f).Feet(-0.04f, 0.30f, 0.03f, 0.12f).Air(0.26f, 0.15f).Other(-0.12f, -0.30f, 0.92f, 0.85f).Fingers(0f, 0.9f, 0.4f),
                    K(0.17f, E, 0.16f, -0.20f, 0.95f, -24f, -3f, 4f).Hips(0f, 0.14f, -0.05f).Feet(-0.04f, 0.18f, 0.03f, 0.28f).Air(0.17f, 0.27f).Other(-0.10f, -0.26f, 0.93f, 0.85f).Fingers(0f, 0.9f, 0.4f),
                    K(0.34f, E, 0.12f, -0.25f, 0.96f, -20f, 4f, -4f).Hips(0f, 0.10f, -0.05f).Feet(-0.04f, 0.30f, 0.03f, 0.12f).Air(0.26f, 0.15f).Other(-0.12f, -0.30f, 0.92f, 0.85f).Fingers(0f, 0.9f, 0.4f),
                },
                End = new[]
                {
                    K(0f, E, 0.05f, -0.45f, 0.85f, 6f).Hips(0f, 0f, 0f).Feet(-0.05f, 0.10f, 0.05f, -0.08f).Air(0.10f, 0.05f),
                    K(0.09f, S, -0.18f, -0.90f, 0.38f, 40f, 10f, -6f).Hips(0f, -0.28f, 0.02f).Feet(-0.10f, 0.12f, 0.08f, -0.16f),
                    K(0.20f, E, -0.18f, -0.88f, 0.40f, 42f, 11f, -6f).Hips(0f, -0.29f, 0.03f).Feet(-0.10f, 0.12f, 0.08f, -0.16f),
                    Back(0.48f),
                },
            });

            // Pic fendu: bowled along the ground, the back leg behind, the hand goes on up.
            Add(new HeroSpell("SPELL_SPLIT_SPIKE",
                K(0f, E, -0.35f, -0.65f, -0.60f, 22f, -22f, -8f).Hips(0f, -0.10f, -0.02f),
                K(0.08f, S, 0.05f, -0.78f, 0.62f, 40f, 20f, -6f).Hips(0f, -0.22f, 0.14f).Feet(0f, 0.24f, 0.04f, -0.14f),
                K(0.17f, E, 0.12f, -0.35f, 0.92f, 34f, 28f, -3f).Hips(0f, -0.21f, 0.18f).Feet(0f, 0.24f, 0.04f, -0.14f),
                K(0.27f, E, 0.18f, 0.20f, 0.90f, 22f, 26f).Hips(0f, -0.14f, 0.14f).Feet(0f, 0.24f, 0.04f, -0.14f),
                Back(0.46f)));

            // Miroir: the hand draws the plate up from the ground, then holds it, palm flat, braced behind it.
            Add(new HeroSpell("SPELL_ICE_MIRROR",
                K(0f, E, 0.45f, -0.75f, 0.40f, 24f, 20f, 6f).Hips(0f, -0.12f, 0.04f),
                K(0.10f, S, 0f, 0.42f, 0.86f, -8f, 4f, -4f).Hips(0f, 0.01f, -0.03f).Feet(-0.03f, 0.06f, 0.06f, -0.20f).Fingers(0f, 1f, 0.05f),
                K(0.18f, S, -0.05f, 0.16f, 0.93f, 10f, 10f, -3f).Hips(0f, -0.10f, 0.02f).Feet(-0.03f, 0.06f, 0.06f, -0.20f).Fingers(0f, 1f, 0.05f),
                K(0.32f, E, -0.05f, 0.14f, 0.94f, 12f, 12f, -3f).Hips(0f, -0.11f, 0.03f).Feet(-0.03f, 0.06f, 0.06f, -0.20f).Fingers(0f, 1f, 0.05f),
                Back(0.50f)));

            // Glacon: he closes up, arms crossed, and does not move any more; then he bursts open.
            Add(new HeroSpell("SPELL_ICE_BLOCK",
                K(0f, E, -0.30f, 0.10f, 0.55f, -4f).Other(0.30f, 0.10f, 0.55f, 0.5f),
                K(0.06f, S, 0.62f, -0.12f, 0.36f, 26f).Hips(0f, -0.20f, 0f).Other(-0.55f, -0.25f, 0.40f, 0.9f))
            {
                Still = true,
                Hold = new[] { K(0f, E, 0.62f, -0.12f, 0.36f, 26f).Hips(0f, -0.20f, 0f).Other(-0.55f, -0.25f, 0.40f, 0.9f) },
                End = new[]
                {
                    K(0f, E, 0.50f, -0.10f, 0.45f, 22f).Hips(0f, -0.18f, 0f).Other(-0.45f, -0.2f, 0.45f, 0.9f),
                    K(0.07f, S, -0.90f, 0.38f, -0.18f, -20f).Hips(0f, 0.04f, 0.05f).Feet(-0.14f, 0.02f, 0.14f, -0.04f).Other(0.90f, 0.30f, -0.10f, 1f),
                    K(0.20f, E, -0.94f, 0.26f, -0.12f, -16f).Hips(0f, 0f, 0.04f).Feet(-0.14f, 0.02f, 0.14f, -0.04f).Other(0.92f, 0.18f, -0.05f, 1f),
                    Back(0.46f),
                },
            });

            // Eclair: the hand calls it from the sky while the thread shows (0.25 s), and brings it down on the line when it strikes.
            Add(new HeroSpell("SPELL_LIGHTNING",
                K(0f, E, -0.20f, 0.40f, 0.45f, 0f, -8f),
                K(0.08f, S, -0.08f, 1f, -0.02f, -14f, -18f, 5f).Hips(0f, 0.02f, -0.05f).Fingers(0f, 1f, 0f),
                K(0.215f, E, -0.12f, 0.98f, -0.16f, -18f, -24f, 7f).Hips(0f, 0.02f, -0.08f).Fingers(0f, 1f, -0.2f),
                K(0.28f, S, 0.10f, -0.42f, 0.88f, 34f, 26f, -4f).Hips(0f, -0.17f, 0.15f).Feet(0f, 0.18f, 0f, -0.04f),
                K(0.39f, E, 0.14f, -0.52f, 0.82f, 37f, 28f, -5f).Hips(0f, -0.18f, 0.15f).Feet(0f, 0.18f, 0f, -0.04f),
                Back(0.60f)));

            // Retour: he plants the spark at his feet; pressed again, he comes out of the flash dragged by his own fist.
            Add(new HeroSpell("SPELL_RECALL",
                K(0f, E, -0.15f, 0.55f, 0.55f, -4f, -8f).Hips(0f, 0f, 0f),
                K(0.08f, S, -0.12f, -0.95f, 0.30f, 48f, 12f, -8f).Hips(0f, -0.32f, 0.02f).Feet(-0.04f, 0.10f, 0.05f, -0.16f),
                K(0.19f, E, -0.12f, -0.94f, 0.32f, 49f, 13f, -8f).Hips(0f, -0.33f, 0.02f).Feet(-0.04f, 0.10f, 0.05f, -0.16f),
                Back(0.42f))
            {
                Act = new[]
                {
                    K(0f, E, 0.10f, 0.12f, 1f, 30f, 34f).Hips(0f, -0.20f, 0.18f).Feet(0f, 0.20f, 0f, -0.26f),
                    K(0.10f, S, 0.05f, -0.30f, 0.12f, 4f, -20f, -8f).Hips(0f, -0.26f, -0.12f).Feet(-0.05f, 0.24f, 0.05f, -0.26f),
                    K(0.20f, E, 0f, -0.34f, 0.10f, 8f, -22f, -8f).Hips(0f, -0.25f, -0.10f).Feet(-0.05f, 0.24f, 0.05f, -0.26f),
                    Back(0.42f),
                },
            });

            // Zigzag: he leads the bolt with his hand; each turn is a sharp flick of the arm across, to the new side.
            var leads = new[]
            {
                K(0f, E, 0.02f, -0.22f, 0.93f, 14f, 14f).Hips(0f, -0.06f, 0.03f),
                K(0.11f, E, -0.05f, -0.16f, 0.94f, 12f, 11f).Hips(0f, -0.05f, 0.03f),
                K(0.22f, E, 0.02f, -0.22f, 0.93f, 14f, 14f).Hips(0f, -0.06f, 0.03f),
            };
            Add(new HeroSpell("SPELL_ZIGZAG",
                K(0f, E, 0.55f, -0.70f, 0.10f, 16f, -14f, 5f).Hips(0f, -0.06f, 0f),
                K(0.07f, S, -0.10f, -0.25f, 0.97f, 24f, 22f, -4f).Hips(0f, -0.13f, 0.10f).Feet(0f, 0.12f, 0f, 0f),
                K(0.17f, E, 0f, -0.22f, 0.95f, 18f, 18f).Hips(0f, -0.09f, 0.06f).Feet(0f, 0.12f, 0f, 0f))
            {
                Hold = leads,
                Act = new[]
                {
                    K(0f, E, -0.85f, 0.10f, 0.25f, 4f, -30f, -10f).Hips(-0.06f, -0.03f, 0f),
                    K(0.07f, S, 0.78f, -0.02f, 0.62f, 18f, 44f, 14f).Hips(0.10f, -0.12f, 0.04f).Feet(0f, 0f, 0.10f, 0f),
                    K(0.13f, E, 0.64f, -0.05f, 0.72f, 16f, 38f, 11f).Hips(0.09f, -0.10f, 0.04f).Feet(0f, 0f, 0.10f, 0f),
                    K(0.20f, E, 0.60f, -0.06f, 0.74f, 16f, 37f, 10f).Hips(0.08f, -0.10f, 0.04f).Feet(0f, 0f, 0.10f, 0f),
                    K(0.32f, E, 0.02f, -0.22f, 0.93f, 14f, 14f).Hips(0f, -0.06f, 0.03f),
                },
                ActLeft = new[]
                {
                    K(0f, E, 0.72f, 0.10f, 0.42f, 6f, 36f, 10f).Hips(0.05f, -0.03f, 0f),
                    K(0.07f, S, -0.98f, 0.04f, 0.12f, 14f, -38f, -15f).Hips(-0.10f, -0.12f, 0.03f).Feet(-0.10f, 0f, 0f, 0f),
                    K(0.13f, E, -0.90f, -0.02f, 0.30f, 13f, -32f, -12f).Hips(-0.09f, -0.10f, 0.03f).Feet(-0.10f, 0f, 0f, 0f),
                    K(0.20f, E, -0.88f, -0.03f, 0.33f, 13f, -31f, -11f).Hips(-0.08f, -0.10f, 0.03f).Feet(-0.10f, 0f, 0f, 0f),
                    K(0.32f, E, 0.02f, -0.22f, 0.93f, 14f, 14f).Hips(0f, -0.06f, 0.03f),
                },
                End = new[] { K(0f, E, 0.02f, -0.22f, 0.93f, 14f, 14f).Hips(0f, -0.06f, 0.03f), Back(0.20f) },
            });

            // Vague: a wide sweep of the arm and the whole back, from far behind on one side to the other, as one pushes water.
            Add(new HeroSpell("SPELL_WAVE",
                K(0f, E, -0.80f, -0.40f, -0.45f, 14f, -44f, -14f).Hips(-0.09f, -0.10f, -0.04f),
                K(0.09f, G, -0.45f, -0.28f, 0.82f, 26f, -4f, -4f).Hips(0f, -0.17f, 0.08f).Feet(0f, 0.14f, 0.06f, 0f),
                K(0.19f, S, 0.82f, -0.05f, 0.52f, 22f, 50f, 14f).Hips(0.11f, -0.12f, 0.10f).Feet(0f, 0.14f, 0.06f, 0f),
                K(0.30f, E, 0.86f, 0.05f, 0.42f, 18f, 54f, 15f).Hips(0.12f, -0.10f, 0.09f).Feet(0f, 0.14f, 0.06f, 0f),
                Back(0.54f)));

            // Tornade: he winds it above his head, a full turn with the hips in it, and lets it go ahead.
            Add(new HeroSpell("SPELL_TORNADO",
                K(0f, E, -0.55f, 0.70f, 0.10f, -4f, -20f, -8f).Hips(-0.05f, -0.02f, 0f).Fingers(0f, 1f, 0f),
                K(0.06f, E, 0.02f, 0.78f, 0.50f, 8f, 6f, -2f).Hips(0f, -0.05f, 0.05f).Fingers(0f, 1f, 0f),
                K(0.12f, E, 0.48f, 0.80f, 0.02f, 2f, 28f, 9f).Hips(0.06f, -0.03f, 0f).Fingers(0f, 1f, 0f),
                K(0.18f, E, -0.05f, 0.85f, -0.45f, -12f, -4f, 0f).Hips(0f, 0f, -0.05f).Fingers(0f, 1f, 0f),
                K(0.24f, E, -0.62f, 0.62f, -0.10f, -4f, -30f, -10f).Hips(-0.06f, -0.04f, -0.02f).Fingers(0f, 1f, 0f),
                K(0.32f, S, 0.15f, 0.12f, 0.97f, 20f, 30f, 6f).Hips(0f, -0.11f, 0.13f).Feet(0f, 0.14f, 0f, 0f),
                K(0.42f, E, 0.20f, 0.05f, 0.95f, 21f, 33f, 6f).Hips(0f, -0.11f, 0.13f).Feet(0f, 0.14f, 0f, 0f),
                Back(0.62f)));

            // Muraille: both hands under the stone, the legs lift it; pressed again, both palms push it over and follow it down (0.4 s).
            Add(new HeroSpell("SPELL_WALL",
                K(0f, E, 0.10f, -0.88f, 0.45f, 46f).Hips(0f, -0.32f, 0f).Feet(-0.08f, 0.05f, 0.08f, -0.05f).Other(-0.10f, -0.88f, 0.45f),
                K(0.07f, E, 0.10f, -0.72f, 0.62f, 36f).Hips(0f, -0.28f, 0f).Feet(-0.08f, 0.05f, 0.08f, -0.05f).Other(-0.10f, -0.72f, 0.62f),
                K(0.19f, S, 0.05f, 0.66f, 0.68f, -14f).Hips(0f, 0.03f, -0.02f).Feet(-0.08f, 0.05f, 0.08f, -0.05f).Other(-0.05f, 0.66f, 0.68f).Fingers(0f, 1f, -0.2f),
                K(0.32f, E, 0.05f, 0.74f, 0.58f, -18f).Hips(0f, 0.02f, -0.03f).Feet(-0.08f, 0.05f, 0.08f, -0.05f).Other(-0.05f, 0.74f, 0.58f).Fingers(0f, 1f, -0.2f),
                Back(0.56f))
            {
                Act = new[]
                {
                    K(0f, E, 0.05f, -0.05f, 0.42f, -10f).Hips(0f, -0.08f, -0.10f).Other(-0.05f, -0.05f, 0.42f).Fingers(0f, 1f, 0.2f),
                    K(0.09f, S, 0.10f, 0.12f, 0.98f, 24f).Hips(0f, -0.14f, 0.18f).Feet(0f, 0.28f, 0f, -0.10f).Other(-0.10f, 0.12f, 0.98f).Fingers(0f, 1f, 0.2f),
                    K(0.20f, E, 0.10f, 0.02f, 0.98f, 28f).Hips(0f, -0.16f, 0.20f).Feet(0f, 0.28f, 0f, -0.10f).Other(-0.10f, 0.02f, 0.98f).Fingers(0f, 1f, 0.3f),
                    K(0.40f, G, 0.10f, -0.62f, 0.75f, 44f).Hips(0f, -0.27f, 0.19f).Feet(0f, 0.28f, 0f, -0.10f).Other(-0.10f, -0.62f, 0.75f),
                    K(0.47f, S, 0.10f, -0.50f, 0.80f, 36f).Hips(0f, -0.21f, 0.17f).Feet(0f, 0.28f, 0f, -0.10f).Other(-0.10f, -0.50f, 0.80f),
                    Back(0.70f),
                },
            });

            // Vis-a-vis: a hand flat before the face, then the curtain is drawn aside: the other one is there.
            Add(new HeroSpell("SPELL_SHADOW_OPPOSITE",
                K(0f, E, 0.70f, 0.30f, 0.45f, 8f, 28f, 6f).Hips(0f, -0.04f, 0f).Fingers(0f, 1f, 0f),
                K(0.07f, E, 0.45f, 0.28f, 0.62f, 6f, 22f, 4f).Hips(0f, -0.04f, 0f).Fingers(0f, 1f, 0f),
                K(0.18f, S, -0.90f, 0.32f, 0.22f, -8f, -34f, -10f).Hips(-0.06f, -0.02f, -0.04f).Feet(-0.12f, -0.04f, 0f, 0f).Fingers(-0.3f, 1f, 0f),
                K(0.33f, E, -0.93f, 0.22f, 0.12f, -9f, -37f, -11f).Hips(-0.07f, -0.02f, -0.04f).Feet(-0.12f, -0.04f, 0f, 0f).Fingers(-0.5f, 0.9f, 0f),
                Back(0.54f)));

            // ---- the 8 of the third lot ----

            // Collet: tossed under-hand in a small arc, then the palm presses it into the ground from afar.
            Add(new HeroSpell("SPELL_ICE_SNARE",
                K(0f, E, -0.10f, -0.60f, 0.25f, 14f, -8f).Hips(0f, -0.08f, 0f),
                K(0.08f, S, 0f, 0.50f, 0.82f, -4f, 14f).Hips(0f, 0.01f, 0.03f).Fingers(0f, 0.6f, 0.8f),
                K(0.16f, E, 0.02f, 0.48f, 0.84f, -2f, 16f).Hips(0f, 0.01f, 0.04f).Fingers(0f, 0.2f, 1f),
                K(0.24f, S, 0.04f, -0.45f, 0.84f, 28f, 20f, -3f).Hips(0f, -0.17f, 0.10f).Feet(0f, 0.12f, 0f, 0f).Fingers(0f, 0.5f, 0.9f),
                K(0.34f, E, 0.04f, -0.50f, 0.82f, 30f, 21f, -3f).Hips(0f, -0.18f, 0.10f).Feet(0f, 0.12f, 0f, 0f).Fingers(0f, 0.5f, 0.9f),
                Back(0.52f)));

            // Gros caillou: carried against the belly, back arched under the weight, then dropped in front with both hands.
            Add(new HeroSpell("SPELL_SLIDER",
                K(0f, E, 0.12f, -0.35f, 0.55f, -14f).Hips(0f, -0.14f, -0.06f).Feet(-0.10f, 0f, 0.10f, 0f).Other(-0.12f, -0.35f, 0.55f),
                K(0.07f, E, 0.12f, -0.15f, 0.66f, -18f).Hips(0f, -0.10f, -0.08f).Feet(-0.10f, 0f, 0.10f, 0f).Other(-0.12f, -0.15f, 0.66f),
                K(0.17f, G, 0.12f, -0.78f, 0.60f, 42f).Hips(0f, -0.28f, 0.06f).Feet(-0.10f, 0f, 0.10f, 0f).Other(-0.12f, -0.78f, 0.60f),
                K(0.22f, S, 0.05f, -0.68f, 0.62f, 36f).Hips(0f, -0.24f, 0.05f).Feet(-0.10f, 0f, 0.10f, 0f).Other(-0.05f, -0.68f, 0.62f),
                K(0.32f, E, -0.35f, -0.55f, 0.60f, 28f).Hips(0f, -0.20f, 0.03f).Feet(-0.10f, 0f, 0.10f, 0f).Other(0.35f, -0.55f, 0.60f),
                Back(0.54f)));

            // Saute de vent: a whip cracked over the head: everything in the air goes where the hand ends.
            Add(new HeroSpell("SPELL_WIND_SHIFT",
                K(0f, E, 0.60f, 0.62f, -0.10f, -6f, 30f, 12f).Hips(0.07f, -0.02f, -0.04f),
                K(0.07f, E, -0.25f, 0.88f, -0.35f, -20f, -22f, -6f).Hips(-0.02f, 0.03f, -0.10f).Feet(0f, 0f, 0.04f, -0.10f),
                K(0.14f, S, -0.02f, 0.02f, 1f, 30f, 36f, 4f).Hips(0f, -0.14f, 0.19f).Feet(0f, 0.24f, 0.04f, -0.10f),
                K(0.29f, E, 0.02f, 0.05f, 1f, 27f, 38f, 4f).Hips(0f, -0.13f, 0.19f).Feet(0f, 0.24f, 0.04f, -0.10f),
                Back(0.52f)));

            // Sosie: he takes hold of his own shoulder, peels the shadow off and leaves it behind.
            Add(new HeroSpell("SPELL_SHADOW_DOUBLE",
                K(0f, E, 0.66f, 0.05f, 0.28f, 20f, 26f, 8f).Hips(0f, -0.09f, 0f),
                K(0.08f, E, 0.68f, 0.10f, 0.24f, 24f, 30f, 9f).Hips(0f, -0.11f, 0.02f),
                K(0.19f, S, -0.72f, -0.25f, -0.55f, -4f, -44f, -14f).Hips(0.05f, -0.05f, 0.10f).Feet(0f, 0f, 0.05f, 0.18f),
                K(0.31f, E, -0.70f, -0.42f, -0.52f, 2f, -42f, -12f).Hips(0.05f, -0.06f, 0.10f).Feet(0f, 0f, 0.05f, 0.18f),
                Back(0.54f)));

            // Demenagement: both hands in the ground (the crack, 0.25 s), torn out, carried over the head; pressed again, thrown.
            var carries = K(0f, E, 0.10f, 0.92f, 0.20f, -8f).Hips(0f, -0.07f, 0f).Other(-0.10f, 0.92f, 0.20f).Fingers(0f, 0.6f, -0.6f);
            Add(new HeroSpell("SPELL_MOVE_OUT",
                K(0f, E, 0.06f, -0.90f, 0.42f, 48f).Hips(0f, -0.34f, 0f).Feet(-0.12f, 0.04f, 0.12f, -0.04f).Other(-0.06f, -0.90f, 0.42f),
                K(0.12f, E, 0.06f, -0.92f, 0.36f, 52f, 4f, -4f).Hips(-0.02f, -0.37f, -0.02f).Feet(-0.12f, 0.04f, 0.12f, -0.04f).Other(-0.06f, -0.92f, 0.36f),
                K(0.25f, E, 0.06f, -0.82f, 0.48f, 42f, -4f, 4f).Hips(0.02f, -0.30f, 0f).Feet(-0.12f, 0.04f, 0.12f, -0.04f).Other(-0.06f, -0.82f, 0.48f),
                K(0.40f, S, 0.10f, 0.94f, 0.12f, -16f).Hips(0f, 0.01f, -0.03f).Feet(-0.12f, 0.04f, 0.12f, -0.04f).Other(-0.10f, 0.94f, 0.12f).Fingers(0f, 0.6f, -0.6f),
                K(0.52f, E, 0.10f, 0.92f, 0.20f, -8f).Hips(0f, -0.07f, 0f).Other(-0.10f, 0.92f, 0.20f).Fingers(0f, 0.6f, -0.6f))
            {
                ActsAlone = true,
                Hold = new[]
                {
                    carries,
                    K(0.24f, E, 0.12f, 0.89f, 0.22f, -6f, 0f, 3f).Hips(0.02f, -0.10f, 0f).Other(-0.08f, 0.93f, 0.20f).Fingers(0f, 0.6f, -0.6f),
                    K(0.48f, E, 0.08f, 0.93f, 0.20f, -6f, 0f, -3f).Hips(-0.02f, -0.10f, 0f).Other(-0.12f, 0.89f, 0.22f).Fingers(0f, 0.6f, -0.6f),
                    K(0.72f, E, 0.10f, 0.92f, 0.20f, -8f).Hips(0f, -0.07f, 0f).Other(-0.10f, 0.92f, 0.20f).Fingers(0f, 0.6f, -0.6f),
                },
                Act = new[]
                {
                    K(0f, E, 0.08f, 0.88f, -0.25f, -22f).Hips(0f, -0.04f, -0.10f).Other(-0.08f, 0.88f, -0.25f),
                    K(0.10f, S, 0.10f, 0.15f, 0.97f, 34f).Hips(0f, -0.14f, 0.20f).Feet(0f, 0.26f, 0f, -0.10f).Other(-0.10f, 0.15f, 0.97f),
                    K(0.24f, E, 0.12f, -0.35f, 0.88f, 42f).Hips(0f, -0.19f, 0.21f).Feet(0f, 0.26f, 0f, -0.10f).Other(-0.12f, -0.35f, 0.88f),
                    Back(0.52f),
                },
            });

            // Glisse: side on, low on his legs, arms out to keep his balance; he stops with his weight back and what he carried goes on.
            Add(new HeroSpell("SPELL_SURF",
                K(0f, E, -0.30f, -0.30f, 0.50f, 20f, 10f).Hips(0f, -0.12f, 0f),
                K(0.09f, S, -0.35f, 0.15f, 0.88f, 14f, 38f, -6f).Hips(0f, -0.26f, 0f).Feet(0.04f, 0.26f, -0.04f, -0.26f).Other(0.55f, 0.20f, -0.75f, 0.9f))
            {
                Still = true, Held = 1f,
                Hold = new[]
                {
                    K(0f, E, -0.35f, 0.15f, 0.88f, 14f, 38f, -6f).Hips(0f, -0.26f, 0f).Feet(0.04f, 0.26f, -0.04f, -0.26f).Other(0.55f, 0.20f, -0.75f, 0.9f),
                    K(0.22f, E, -0.45f, 0.32f, 0.78f, 18f, 42f, 6f).Hips(0.02f, -0.30f, 0.03f).Feet(0.04f, 0.26f, -0.04f, -0.26f).Other(0.60f, 0.02f, -0.72f, 0.9f),
                    K(0.44f, E, -0.35f, 0.15f, 0.88f, 14f, 38f, -6f).Hips(0f, -0.26f, 0f).Feet(0.04f, 0.26f, -0.04f, -0.26f).Other(0.55f, 0.20f, -0.75f, 0.9f),
                },
                End = new[]
                {
                    K(0f, E, -0.30f, 0.05f, 0.70f, 4f, 30f).Hips(0f, -0.26f, -0.06f).Feet(0.02f, 0.28f, 0f, -0.20f),
                    K(0.08f, S, 0.10f, 0.06f, 0.98f, -14f, 14f).Hips(0f, -0.24f, -0.16f).Feet(0.02f, 0.28f, 0f, -0.20f).Fingers(0f, 1f, 0.2f),
                    K(0.20f, E, 0.10f, 0.06f, 0.98f, -10f, 14f).Hips(0f, -0.20f, -0.12f).Feet(0.02f, 0.28f, 0f, -0.20f).Fingers(0f, 1f, 0.2f),
                    Back(0.44f),
                },
            });

            // Retardataire: he looks over his shoulder and calls the late one: the arm behind, then the whole back pulls it along.
            Add(new HeroSpell("SPELL_SHADOW_LATE",
                K(0f, E, -0.55f, 0.20f, -0.40f, 4f, -34f, -8f).Hips(0f, -0.03f, 0f),
                K(0.09f, S, -0.50f, 0.32f, -0.80f, 0f, -54f, -12f).Hips(-0.03f, -0.05f, -0.06f),
                K(0.18f, E, -0.52f, 0.36f, -0.76f, 0f, -55f, -12f).Hips(-0.03f, -0.05f, -0.07f),
                K(0.29f, S, 0.35f, -0.20f, 0.55f, 26f, 26f, 6f).Hips(0f, -0.13f, 0.14f).Feet(0f, 0.20f, 0f, 0f),
                K(0.39f, E, 0.38f, -0.28f, 0.48f, 24f, 28f, 6f).Hips(0f, -0.12f, 0.14f).Feet(0f, 0.20f, 0f, 0f),
                Back(0.58f)));

            // Roulis: planted wide, both hands on the edge of the arena, he leans on it with all his weight.
            Add(new HeroSpell("SPELL_ROLL",
                K(0f, E, -0.45f, 0.35f, 0.60f, -10f).Hips(0f, -0.04f, -0.05f).Feet(-0.18f, 0.02f, 0.18f, -0.02f).Other(0.45f, 0.35f, 0.60f),
                K(0.38f, G, -0.42f, -0.55f, 0.66f, 34f, 0f, -4f).Hips(0f, -0.24f, 0.10f).Feet(-0.18f, 0.02f, 0.18f, -0.02f).Other(0.42f, -0.55f, 0.66f).Fingers(0f, 0.5f, 0.8f))
            {
                Still = true, Held = 2.9f,
                Hold = new[]
                {
                    K(0f, E, -0.42f, -0.55f, 0.66f, 34f, 0f, -4f).Hips(0f, -0.24f, 0.10f).Feet(-0.18f, 0.02f, 0.18f, -0.02f).Other(0.42f, -0.55f, 0.66f).Fingers(0f, 0.5f, 0.8f),
                    K(0.30f, E, -0.42f, -0.62f, 0.60f, 38f, 0f, 4f).Hips(0f, -0.28f, 0.11f).Feet(-0.18f, 0.02f, 0.18f, -0.02f).Other(0.42f, -0.62f, 0.60f).Fingers(0f, 0.5f, 0.8f),
                    K(0.60f, E, -0.42f, -0.55f, 0.66f, 34f, 0f, -4f).Hips(0f, -0.24f, 0.10f).Feet(-0.18f, 0.02f, 0.18f, -0.02f).Other(0.42f, -0.55f, 0.66f).Fingers(0f, 0.5f, 0.8f),
                },
                End = new[]
                {
                    K(0f, E, -0.45f, -0.40f, 0.70f, 24f).Hips(0f, -0.18f, 0.06f).Feet(-0.18f, 0.02f, 0.18f, -0.02f).Other(0.45f, -0.40f, 0.70f),
                    K(0.10f, S, -0.60f, 0.30f, 0.50f, -12f).Hips(0f, -0.02f, -0.06f).Feet(-0.18f, 0.02f, 0.18f, -0.02f).Other(0.60f, 0.30f, 0.50f),
                    Back(0.36f),
                },
            });
        }
    }
}
