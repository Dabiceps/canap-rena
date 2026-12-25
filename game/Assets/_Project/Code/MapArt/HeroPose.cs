using System.Collections.Generic;
using UnityEngine;

namespace CanapRena.MapArt
{
    /// <summary>
    /// The body of a hero after the animator has posed it: turns and leans the hips while the feet stay where the clip put them, adds a
    /// reaction over any movement, and joins two poses without a jump. Works in LateUpdate, allocates nothing. Looks only.
    /// </summary>
    sealed class HeroPose
    {
        readonly Transform _root, _hips, _spine, _chest, _head;
        readonly Transform[] _legs = new Transform[6], _upper = new Transform[HeroClips.Upper.Length], _joined;
        readonly Quaternion[] _shown, _gap;
        readonly Vector3[] _feet = new Vector3[2];
        readonly float[] _reach = new float[2], _carries = new float[2];
        readonly Quaternion[] _feetTurn = new Quaternion[2], _sole = new Quaternion[2];
        readonly Transform[] _toes = new Transform[2];
        readonly Vector3[] _balls = new Vector3[2];
        readonly float[] _yaws = new float[2];
        Vector3 _hipsShown, _hipsGap;
        float _join, _joinTime = -1f;
        float _own; // how much the feet are elsewhere than in the clip
        bool _known, _asked, _moved;
        readonly float _built;
        /// <summary>How much bigger the body is than its model (the Giant: 1.6). The clips, the reach of the legs and the heights are those of the model.</summary>
        float Size => _root.lossyScale.y / _built;

        public Transform Chest => _chest;
        public Transform Hips => _hips;
        public Transform Head => _head;

        HeroPose(Transform root, Dictionary<string, Transform> bones)
        {
            _root = root;
            _built = Mathf.Max(0.01f, root.lossyScale.y);
            _hips = bones["Hips"]; _spine = bones["Spine"]; _chest = bones["Chest"]; _head = bones["Head"];
            string[] legs = { "UpperLeg.L", "LowerLeg.L", "Foot.L", "UpperLeg.R", "LowerLeg.R", "Foot.R" };
            for (int i = 0; i < 6; i++) _legs[i] = bones[legs[i]];
            for (int i = 0; i < _upper.Length; i++) _upper[i] = bones[HeroClips.Upper[i]];
            var joined = new List<Transform> { _hips };
            joined.AddRange(_legs);
            joined.AddRange(_upper);
            joined.Add(bones["Hand.L"]);
            joined.Add(bones["Hand.R"]);
            _joined = joined.ToArray();
            for (int i = 0; i < 2; i++) _reach[i] = (_legs[i * 3 + 1].position - _legs[i * 3].position).magnitude + (_legs[i * 3 + 2].position - _legs[i * 3 + 1].position).magnitude - 0.003f;
            for (int i = 0; i < 2; i++)
            {
                _toes[i] = bones[i == 0 ? "Toes.L" : "Toes.R"];
                _sole[i] = Quaternion.Inverse(_legs[i * 3 + 2].rotation) * root.rotation; // the model stands straight, toes forward
            }
            _shown = new Quaternion[_joined.Length];
            _gap = new Quaternion[_joined.Length];
        }

        /// <summary>Null when the model does not have the bones of the hero.</summary>
        public static HeroPose Of(Transform root)
        {
            var bones = new Dictionary<string, Transform>();
            foreach (var t in root.GetComponentsInChildren<Transform>()) bones[t.name] = t;
            foreach (var n in new[] { "Hips", "UpperLeg.L", "LowerLeg.L", "Foot.L", "UpperLeg.R", "LowerLeg.R", "Foot.R", "Hand.L", "Hand.R", "Toes.L", "Toes.R" }) if (!bones.ContainsKey(n)) return null;
            foreach (var n in HeroClips.Upper) if (!bones.ContainsKey(n)) return null;
            return new HeroPose(root, bones);
        }

        /// <summary>First: remembers where the clip puts the feet.</summary>
        public void Begin()
        {
            _moved = false;
            _own = 0f;
            for (int i = 0; i < 2; i++)
            {
                _feet[i] = _legs[i * 3 + 2].position; _feetTurn[i] = _legs[i * 3 + 2].rotation;
                _balls[i] = _toes[i].position; _yaws[i] = YawOf(_feetTurn[i] * _sole[i] * Vector3.forward); // with the ankle, before the hips turn: else a standing foot is dragged
            }
        }

        static float YawOf(Vector3 v) => Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;

        /// <summary>The way the hips look, in degrees around the vertical.</summary>
        public float HipsYaw => YawOf(Vector3.Cross(_legs[3].position - _legs[0].position, Vector3.up));

        /// <summary>Moves a foot from where it is, in metres for a body of the normal size; off the ground, nothing rests on it.</summary>
        public void ShiftFoot(int i, Vector3 way) { _feet[i] += way * Size; _moved = true; }

        /// <summary>The balls of the feet and their ways in the clip.</summary>
        public void Feet(out Vector3[] balls, out float[] yaws)
        {
            balls = _balls; yaws = _yaws;
        }

        /// <summary>Remembers the feet shown at the end of an image: the animator moves them before the next one is posed.</summary>
        public readonly Vector3[] ShownBalls = new Vector3[2];
        public readonly float[] ShownYaws = new float[2], ShownHeels = new float[2];

        /// <summary>Puts a foot elsewhere than the clip, after <see cref="Feet"/>: its ball there (y = above that of the clip), turned that way, the heel raised. <paramref name="carries"/>: how much the body rests on it.</summary>
        public void PlaceFoot(int i, Vector3 ball, float yaw, float heel, float weight, float carries)
        {
            _carries[i] = carries;
            var to = Quaternion.AngleAxis(Mathf.DeltaAngle(_yaws[i], yaw), Vector3.up);
            var toes = _feetTurn[i] * _sole[i] * Vector3.forward;
            float already = Mathf.Asin(Mathf.Clamp(-toes.y, -1f, 1f)) * Mathf.Rad2Deg;
            to = Quaternion.AngleAxis(Mathf.Max(0f, heel - Mathf.Max(0f, already)), Quaternion.AngleAxis(yaw, Vector3.up) * Vector3.right) * to;
            var at = new Vector3(ball.x, _balls[i].y + ball.y, ball.z) + to * (_feet[i] - _balls[i]);
            // on its way back to the clip, it is lifted over the floor
            at.y += weight * (1f - weight) * 0.3f * Size * Mathf.Clamp01((_feet[i] - at).magnitude / (0.2f * Size)) / Mathf.Max(weight, 0.05f);
            _feet[i] = Vector3.Lerp(_feet[i], at, weight);
            _feetTurn[i] = Quaternion.Slerp(_feetTurn[i], to * _feetTurn[i], weight);
            _own = weight;
            _moved = true;
        }

        /// <summary>Turns the hips around the vertical, under a chest that stays.</summary>
        public void TwistHips(float degrees)
        {
            var chest = _chest.rotation;
            _hips.rotation = Quaternion.AngleAxis(degrees, Vector3.up) * _hips.rotation;
            _spine.rotation = Quaternion.AngleAxis(degrees * -0.5f, Vector3.up) * _spine.rotation;
            _chest.rotation = chest;
            _moved = true;
        }

        /// <summary>
        /// Turns the chest and the head by a world rotation; the hips take a share of it, the back the rest. The share is not the same for the
        /// turn around the vertical (the legs keep their way) and for the tilt (a bend that stays in the back looks upright).
        /// </summary>
        public void TurnTorso(Quaternion turn, float hipsShare, float tiltShare)
        {
            var chest = turn * _chest.rotation;
            var around = new Quaternion(0f, turn.y, 0f, turn.w).normalized;
            var hips = Quaternion.Slerp(Quaternion.identity, turn * Quaternion.Inverse(around), tiltShare) * Quaternion.Slerp(Quaternion.identity, around, hipsShare);
            _hips.rotation = hips * _hips.rotation;
            _spine.rotation = Quaternion.Slerp(Quaternion.identity, turn * Quaternion.Inverse(hips), 0.45f) * _spine.rotation;
            _chest.rotation = chest;
            _moved = true;
        }

        /// <summary>The world rotation that brings the hips of now to the given ones.</summary>
        public Quaternion HipsTo(Quaternion world) => world * Quaternion.Inverse(_hips.rotation);

        /// <summary>In metres for a body of the normal size.</summary>
        public void MoveHips(Vector3 way) => ShiftHips(way * Size);
        /// <summary>In metres of the world.</summary>
        public void ShiftHips(Vector3 world) { _hips.position += world; _moved = true; }

        /// <summary>The body leans, feet planted: a part from the ground, the rest in the back, which curves; the head stays nearer to upright.</summary>
        public void Lean(Quaternion lean)
        {
            var head = _head.rotation;
            Quaternion ground = Quaternion.Slerp(Quaternion.identity, lean, 0.5f), back = Quaternion.Slerp(Quaternion.identity, lean, 0.35f);
            _hips.position = _root.position + ground * (_hips.position - _root.position);
            _hips.rotation = ground * _hips.rotation;
            _spine.rotation = back * _spine.rotation;
            _chest.rotation = back * _chest.rotation;
            _head.rotation = Quaternion.Slerp(head, _head.rotation, 0.4f);
            _moved = true;
        }

        /// <summary>Adds a reaction to the pose. <paramref name="arms"/>: how much of it the arms take (less during a blow).</summary>
        public void Add(HeroClips.Track track, float time, float weight, float arms, Quaternion facing)
        {
            if (track == null || weight <= 0.001f) return;
            var turn = Quaternion.Slerp(Quaternion.identity, facing * (track.Hips(time) * Quaternion.Inverse(track.hips[0])) * Quaternion.Inverse(facing), weight);
            _hips.position += facing * (track.HipsAt(time) - track.hipsAt[0]) * (weight * Size);
            _hips.rotation = turn * _hips.rotation;
            if (track.HasTurns)
                for (int i = 0; i < _upper.Length; i++)
                    _upper[i].localRotation = Quaternion.Slerp(Quaternion.identity, track.Turn(time, i), i < 4 ? weight : weight * arms) * _upper[i].localRotation;
            _moved = true;
        }

        /// <summary>The hips have moved: the legs reach again for the feet of the clip.</summary>
        public void PlantFeet()
        {
            if (!_moved) return;
            float size = Size;
            // the hips went too far for a foot that stands: they come back to it; a foot in the air just follows
            for (int turn = 0; turn < 6; turn++)
                for (int i = 0; i < 2; i++)
                {
                    float stands = Mathf.Lerp(1f - Mathf.SmoothStep(0f, 1f, (_feet[i].y - _root.position.y - 0.16f * size) / (0.12f * size)), _carries[i], _own);
                    var leg = _feet[i] - _legs[i * 3].position;
                    float far = leg.magnitude - _reach[i] * size;
                    if (far > 0f && stands > 0f) _hips.position += leg.normalized * (far * stands);
                }
            for (int i = 0; i < 2; i++)
            {
                // a leg almost straight has no side for its knee: it goes where the foot looks
                var toes = _feetTurn[i] * _sole[i] * Vector3.forward;
                Bend(_legs[i * 3], _legs[i * 3 + 1], _legs[i * 3 + 2], _feet[i], new Vector3(toes.x, 0f, toes.z).normalized * (0.12f * _own));
                _legs[i * 3 + 2].rotation = _feetTurn[i];
            }
        }

        /// <summary>From the next image, the pose starts from the one shown now and joins the new one in this time.</summary>
        public void Join(float seconds)
        {
            if (!_known) return;
            _asked = true;
            _joinTime = seconds;
        }

        /// <summary>
        /// Last: joins the pose shown before, and remembers this one. <paramref name="stride"/>: how much it runs (0-1); the runs of all weapons
        /// have the same feet, so they stay on them while the rest changes.
        /// </summary>
        public void End(float dt, float stride)
        {
            if (_asked)
            {
                _asked = false;
                _join = 0f;
                for (int i = 0; i < _joined.Length; i++) _gap[i] = _shown[i] * Quaternion.Inverse(_joined[i].localRotation);
                _hipsGap = _hipsShown - _hips.localPosition;
            }
            if (_joinTime > 0f)
            {
                _join += dt;
                float left = 1f - Mathf.SmoothStep(0f, 1f, _join / _joinTime);
                if (left <= 0f) _joinTime = -1f;
                else
                {
                    for (int i = 0; i < _joined.Length; i++) _joined[i].localRotation = Quaternion.Slerp(Quaternion.identity, _gap[i], left) * _joined[i].localRotation;
                    _hips.localPosition += _hipsGap * left;
                    if (stride > 0f)
                        for (int i = 0; i < 2; i++)
                        {
                            var foot = _legs[i * 3 + 2];
                            var turn = Quaternion.Slerp(foot.rotation, _feetTurn[i], stride);
                            Bend(_legs[i * 3], _legs[i * 3 + 1], foot, Vector3.Lerp(foot.position, _feet[i], stride));
                            foot.rotation = turn;
                        }
                }
            }
            for (int i = 0; i < _joined.Length; i++) _shown[i] = _joined[i].localRotation;
            _hipsShown = _hips.localPosition;
            for (int i = 0; i < 2; i++)
            {
                var toes = _legs[i * 3 + 2].rotation * _sole[i] * Vector3.forward;
                ShownBalls[i] = _toes[i].position; ShownYaws[i] = YawOf(toes); ShownHeels[i] = Mathf.Max(0f, Mathf.Asin(Mathf.Clamp(-toes.y, -1f, 1f)) * Mathf.Rad2Deg);
            }
            _known = true;
        }

        /// <summary>Brings the end of a limb of two bones to a point; the elbow or the knee stays on the side where the pose has it.</summary>
        public static void Bend(Transform upper, Transform lower, Transform end, Vector3 point, Vector3 toward = default)
        {
            Vector3 a = upper.position, b = lower.position, c = end.position, to = point - a;
            float up = (b - a).magnitude, low = (c - b).magnitude, d = Mathf.Clamp(to.magnitude, Mathf.Abs(up - low) + 0.01f, up + low - 0.002f);
            if (to.sqrMagnitude < 1e-6f) return;
            to.Normalize();
            var side = Vector3.ProjectOnPlane(b - a + toward, to);
            side = side.sqrMagnitude > 1e-6f ? side.normalized : Vector3.ProjectOnPlane(Vector3.down, to).normalized;
            float x = (up * up - low * low + d * d) / (2f * d);
            var middle = a + to * x + side * Mathf.Sqrt(Mathf.Max(0f, up * up - x * x));
            upper.rotation = Quaternion.FromToRotation(b - a, middle - a) * upper.rotation;
            lower.rotation = Quaternion.FromToRotation(end.position - lower.position, a + to * d - lower.position) * lower.rotation;
        }
    }
}
