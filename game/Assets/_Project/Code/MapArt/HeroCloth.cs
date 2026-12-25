using System.Collections.Generic;
using UnityEngine;

namespace CanapRena.MapArt
{
    /// <summary>
    /// Moves the skirt (bones "Pan0_1".."Pan7_2", eight columns around the hips, open on the left thigh) and the two ends of the
    /// sash ("Bout0_1".."Bout1_3"). Small chains hung on the hips: gravity, a pull back to the modelled shape, the legs push the
    /// cloth away. Looks only. Added before the first frame of the animator: it reads the bind pose.
    /// </summary>
    [DefaultExecutionOrder(100)] // after HeroMotion, which turns the body in LateUpdate
    public sealed class HeroCloth : MonoBehaviour
    {
        const int Columns = 8;
        const float Step = 1f / 90f, Gravity = 9.81f, Damping = 4.5f, Follow = 0.86f, Teleport = 1.2f, MaxSpeed = 8f, MaxFold = 75f * Mathf.Deg2Rad, ThighRadius = 0.125f, CalfRadius = 0.09f;

        sealed class Chain
        {
            public Transform[] Bones;
            public Vector3[] RestPoint, RestDirection, Target, Point, Before; // points: the head of each bone, then the tip; Target: the rest points in the world, this frame
            public Quaternion[] RestRotation;
            public float[] Length, Stiffness, Free; // Free: how far a point was going before the contacts, this step
            public bool Strip; // an end of the sash: it hangs in the opening of the skirt, so it only moves away from the body, hardly sideways
            public Vector3 Outward, Side; // in the space of the hips
            public Vector3 OutwardNow, SideNow; // in the world, this frame
            public float[,] Keep; // distance kept from each leg capsule, never more than in the bind pose
        }

        readonly List<Chain> _chains = new List<Chain>();
        readonly Transform[] _legs = new Transform[6];
        readonly Vector3[] _from = new Vector3[4], _to = new Vector3[4];
        readonly float[,] _gap = new float[Columns - 1, 3];
        Animator _animator;
        Transform _hips;
        Vector3 _hipsBefore;
        Quaternion _turn = Quaternion.identity; // of the hips, this frame
        bool _ready;
        float _built = 1f, _size = 1f; // the lengths are those of the model: the Giant wears a bigger skirt
        float _step = Step; // length of the last step: a point keeps its speed, not its distance per step, when the frames change length

        void Awake()
        {
            _animator = GetComponent<Animator>();
            var all = new Dictionary<string, Transform>();
            foreach (var t in GetComponentsInChildren<Transform>(true)) all[t.name] = t;
            if (!all.TryGetValue("Hips", out _hips)) { enabled = false; return; }
            string[] names = { "UpperLeg.L", "LowerLeg.L", "Foot.L", "UpperLeg.R", "LowerLeg.R", "Foot.R" };
            for (int i = 0; i < 6; i++) if (!all.TryGetValue(names[i], out _legs[i])) { enabled = false; return; }
            _built = Mathf.Max(0.01f, transform.lossyScale.y);
            ReadLegs();
            for (int i = 0; i < Columns; i++) Add(all, "Pan" + i, 2, 10f, 6f);
            for (int i = 0; i < 2; i++) Add(all, "Bout" + i, 3, 5f, 3f, true);
            if (_chains.Count != Columns + 2) { enabled = false; return; } // another model: nothing to move
            for (int i = 0; i < Columns - 1; i++)
                for (int k = 0; k < 3; k++) _gap[i, k] = Vector3.Distance(_chains[i].RestPoint[k], _chains[i + 1].RestPoint[k]);
        }

        void Add(Dictionary<string, Transform> all, string name, int count, float firstStiffness, float lastStiffness, bool strip = false)
        {
            var c = new Chain
            {
                Bones = new Transform[count], RestPoint = new Vector3[count + 1], RestDirection = new Vector3[count], Target = new Vector3[count + 1], Point = new Vector3[count + 1],
                Before = new Vector3[count + 1], RestRotation = new Quaternion[count], Length = new float[count], Stiffness = new float[count + 1], Free = new float[count + 1], Keep = new float[count + 1, 4],
            };
            for (int i = 0; i < count; i++)
            {
                if (!all.TryGetValue(name + "_" + (i + 1), out c.Bones[i])) return;
                c.RestPoint[i] = _hips.InverseTransformPoint(c.Bones[i].position);
                c.RestRotation[i] = Quaternion.Inverse(_hips.rotation) * c.Bones[i].rotation;
            }
            // the bones of a chain have the same length: the tip continues the last one along its Y axis
            float last = Vector3.Distance(c.RestPoint[count - 1], c.RestPoint[count - 2]);
            c.RestPoint[count] = c.RestPoint[count - 1] + c.RestRotation[count - 1] * Vector3.up * last;
            for (int i = 0; i < count; i++)
            {
                var d = c.RestPoint[i + 1] - c.RestPoint[i];
                c.Length[i] = d.magnitude;
                c.RestDirection[i] = d.normalized;
            }
            c.Strip = strip;
            var up = Quaternion.Inverse(_hips.rotation) * Vector3.up;
            c.Outward = Vector3.ProjectOnPlane(c.RestPoint[0], up).normalized;
            c.Side = Vector3.Cross(up, c.Outward);
            for (int i = 0; i <= count; i++)
            {
                c.Stiffness[i] = Mathf.Lerp(firstStiffness, lastStiffness, (i - 1f) / Mathf.Max(count - 1f, 1f));
                var p = _hips.TransformPoint(c.RestPoint[i]);
                for (int l = 0; l < 4; l++) c.Keep[i, l] = Mathf.Min(l % 2 == 0 ? ThighRadius : CalfRadius, 0.98f * Vector3.Distance(p, Closest(p, _from[l], _to[l])));
            }
            _chains.Add(c);
        }

        void ReadLegs()
        {
            for (int s = 0; s < 2; s++)
            {
                _from[s * 2] = _legs[s * 3].position;
                _to[s * 2] = _from[s * 2 + 1] = _legs[s * 3 + 1].position;
                _to[s * 2 + 1] = _legs[s * 3 + 2].position;
            }
        }

        void LateUpdate()
        {
            _size = transform.lossyScale.y / _built;
            ReadLegs();
            var hips = _hips.position;
            _turn = _hips.rotation; // the body does not move any more in this frame: read once
            var place = _hips.localToWorldMatrix;
            var moved = hips - _hipsBefore;
            _hipsBefore = hips;
            foreach (var c in _chains)
            {
                for (int i = 0; i < c.Target.Length; i++) c.Target[i] = place.MultiplyPoint3x4(c.RestPoint[i]);
                c.OutwardNow = _turn * c.Outward; c.SideNow = _turn * c.Side;
            }
            if (!_ready || moved.sqrMagnitude > Teleport * Teleport)
            {
                _ready = true;
                foreach (var c in _chains)
                    for (int i = 0; i < c.Point.Length; i++) c.Point[i] = c.Before[i] = c.Target[i];
            }
            else if (_animator.speed > 0f && Time.deltaTime > 0f) // hit-stop: the cloth is frozen with the body
            {
                // the cloth goes with the body, but a part of the movement stays behind: it floats on the run and trails in the dash
                foreach (var c in _chains)
                    for (int i = 1; i < c.Point.Length; i++) { c.Point[i] += moved * Follow; c.Before[i] += moved * Follow; }
                float dt = Mathf.Min(Time.deltaTime, 0.05f);
                int steps = Mathf.Max(1, Mathf.CeilToInt(dt / Step - 0.01f));
                for (int s = 0; s < steps; s++) Simulate(dt / steps);
            }
            foreach (var c in _chains)
                for (int i = 0; i < c.Bones.Length; i++)
                {
                    var from = _turn * c.RestDirection[i];
                    var to = c.Point[i + 1] - c.Point[i];
                    c.Bones[i].rotation = Quaternion.FromToRotation(from, to) * (_turn * c.RestRotation[i]);
                }
        }

        void Simulate(float h)
        {
            float keep = Mathf.Exp(-Damping * h) * h / _step, fastest = MaxSpeed * h, floor = transform.position.y + 0.02f;
            _step = h;
            foreach (var c in _chains)
            {
                c.Point[0] = c.Target[0];
                for (int i = 1; i < c.Point.Length; i++)
                {
                    var p = c.Point[i];
                    var next = p + Vector3.ClampMagnitude((p - c.Before[i]) * keep, fastest) + Vector3.down * (Gravity * h * h);
                    c.Before[i] = p;
                    c.Point[i] = Vector3.Lerp(next, c.Target[i], 1f - Mathf.Exp(-c.Stiffness[i] * h));
                    c.Free[i] = Vector3.Distance(c.Point[i], p);
                }
            }
            for (int pass = 0; pass < 3; pass++)
            {
                // neighbours of the skirt stay together; the two sides of the opening (first and last column) are free
                for (int i = 0; i < Columns - 1; i++)
                    for (int k = 1; k < 3; k++)
                    {
                        var d = _chains[i + 1].Point[k] - _chains[i].Point[k];
                        float now = d.magnitude, wanted = Mathf.Clamp(now, _gap[i, k] * 0.6f * _size, _gap[i, k] * 1.25f * _size);
                        if (now < 1e-4f || Mathf.Approximately(now, wanted)) continue;
                        d *= 0.5f * (now - wanted) / now;
                        _chains[i].Point[k] += d;
                        _chains[i + 1].Point[k] -= d;
                    }
                foreach (var c in _chains)
                {
                    Vector3 outward = c.OutwardNow, side = c.SideNow;
                    for (int i = 1; i < c.Point.Length; i++)
                    {
                        var p = c.Point[i];
                        if (c.Strip) p -= side * (0.7f * Vector3.Dot(p - c.Target[i], side));
                        for (int l = 0; l < 4; l++)
                        {
                            var away = p - Closest(p, _from[l], _to[l]);
                            float d = away.magnitude;
                            float kept = c.Keep[i, l] * _size;
                            if (d >= kept || d < 1e-4f) continue;
                            if (!c.Strip) { p += away * (kept / d - 1f); continue; }
                            p += outward * (kept - d);
                        }
                        if (p.y < floor) p.y = floor;
                        var bone = p - c.Point[i - 1];
                        if (c.Strip) // folded back on itself it would stay caught above the thigh
                            bone = Vector3.RotateTowards(i == 1 ? _turn * c.RestDirection[0] : c.Point[i - 1] - c.Point[i - 2], bone, MaxFold, bone.magnitude);
                        c.Point[i] = c.Point[i - 1] + bone * (c.Length[i - 1] * _size / Mathf.Max(bone.magnitude, 1e-4f));
                    }
                }
            }
            // a contact turns the movement of the sash, it never adds to it: laid on the thigh, not thrown by it, and it always falls back
            foreach (var c in _chains)
                if (c.Strip)
                    for (int i = 1; i < c.Point.Length; i++) c.Before[i] = c.Point[i] - Vector3.ClampMagnitude(c.Point[i] - c.Before[i], c.Free[i]);
        }

        static Vector3 Closest(Vector3 p, Vector3 a, Vector3 b)
        {
            var ab = b - a;
            return a + ab * Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
        }
    }
}
