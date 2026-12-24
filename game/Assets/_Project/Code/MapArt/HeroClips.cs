using System;
using UnityEngine;

namespace CanapRena.MapArt
{
    /// <summary>
    /// What the clips of the hero say about the parts that several clips share at run time, read once by ProjectSetupHero and saved in
    /// Resources/HerosHommeClips: the hips (a strike on the run turns the hips of the run), the left hand on a weapon held with both
    /// hands, and the reactions, which are added to whatever the hero is doing.
    /// </summary>
    public sealed class HeroClips : ScriptableObject
    {
        public const string ResourceName = "HerosHommeClips";

        /// <summary>The bones a reaction turns, from the hips up. The hips have their own track.</summary>
        public static readonly string[] Upper = { "Spine", "Chest", "Neck", "Head", "Shoulder.L", "Shoulder.R", "UpperArm.L", "UpperArm.R", "LowerArm.L", "LowerArm.R" };

        [Serializable]
        public sealed class Track
        {
            public string name;
            public float length;
            /// <summary>Hips in the frame of the hero (feet at the origin, looking along +Z), one entry per image.</summary>
            public Quaternion[] hips;
            public Vector3[] hipsAt;
            /// <summary>Weapons held with both hands: the bone of the left hand in the frame of the weapon, and how much it belongs there (0-1).</summary>
            public Vector3[] handAt;
            public Quaternion[] handTurn;
            public float[] grip;
            /// <summary>Reactions only: the turn of each bone of <see cref="Upper"/> since the first image, in the frame of its parent (images x bones).</summary>
            public Quaternion[] turns;

            public bool HasHand => grip != null && grip.Length > 0;
            public bool HasTurns => turns != null && turns.Length > 0;

            int At(float time, int count, out float between)
            {
                float x = length > 0f ? Mathf.Clamp01(time / length) * (count - 1) : 0f;
                int i = Mathf.Min((int)x, Mathf.Max(0, count - 2));
                between = x - i;
                return i;
            }

            public Quaternion Hips(float time)
            {
                int i = At(time, hips.Length, out float t);
                return Quaternion.Slerp(hips[i], hips[Mathf.Min(i + 1, hips.Length - 1)], t);
            }

            public Vector3 HipsAt(float time)
            {
                int i = At(time, hipsAt.Length, out float t);
                return Vector3.Lerp(hipsAt[i], hipsAt[Mathf.Min(i + 1, hipsAt.Length - 1)], t);
            }

            public float Hand(float time, out Vector3 at, out Quaternion turn)
            {
                int i = At(time, grip.Length, out float t), j = Mathf.Min(i + 1, grip.Length - 1);
                at = Vector3.Lerp(handAt[i], handAt[j], t);
                turn = Quaternion.Slerp(handTurn[i], handTurn[j], t);
                return Mathf.Lerp(grip[i], grip[j], t);
            }

            public Quaternion Turn(float time, int bone)
            {
                int i = At(time, turns.Length / Upper.Length, out float t), n = Upper.Length;
                return Quaternion.Slerp(turns[i * n + bone], turns[Mathf.Min(i + 1, turns.Length / n - 1) * n + bone], t);
            }
        }

        public Track[] tracks = new Track[0];

        /// <summary>The track of a clip, or null when the clip was not made.</summary>
        public Track Find(string clip)
        {
            foreach (var t in tracks) if (t.name == clip) return t;
            return null;
        }
    }
}
