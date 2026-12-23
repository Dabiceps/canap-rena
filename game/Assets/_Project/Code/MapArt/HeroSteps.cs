using UnityEngine;

namespace CanapRena.MapArt
{
    /// <summary>
    /// The feet of a hero that moves slowly, sideways, backward, or turns on the spot: a foot that stands does not move, and steps when the body
    /// has gone too far from it. The rest of the body plays its clip whole (guard or blow), so the legs always belong to it. When the clip
    /// itself moves a foot (the lunge of a blow), the step is taken with it. Looks only, allocates nothing.
    /// </summary>
    sealed class HeroSteps
    {
        struct Foot { public Vector3 Ball, From; public float Yaw, FromYaw, Air, Time, Far; public bool Up; }

        /// <summary>What a standing foot covers under the body (m), how far it may be from the pose standing (m), and turned from it (degrees).</summary>
        const float Stride = 0.68f, Loose = 0.10f, Settled = 0.035f, Turned = 32f;

        readonly Foot[] _feet = new Foot[2];
        readonly Vector3[] _local = new Vector3[2], _slow = new Vector3[2], _want = new Vector3[2];
        readonly float[] _score = new float[2], _clipSpeed = new float[2];
        float _still;
        bool _known;

        /// <summary>Both feet stand where the pose wants them: the clip can have them back without a slide.</summary>
        public bool AtRest { get; private set; }
        /// <summary>The foot that carries the body, or that landed last.</summary>
        public bool LeftCarries => !_feet[0].Up && (_feet[1].Up || _landed == 0);
        int _landed;
        /// <summary>A foot has just landed.</summary>
        public bool Landed { get; private set; }
        /// <summary>0 = both feet stand, 1 = the top of a step.</summary>
        public float Lift => Mathf.Max(_feet[0].Up ? Mathf.Sin(Mathf.PI * _feet[0].Air) : 0f, _feet[1].Up ? Mathf.Sin(Mathf.PI * _feet[1].Air) : 0f);

        /// <summary>Starts from the feet shown now.</summary>
        public void Start(int i, Vector3 ball, float yaw, float floor, Vector3 velocity, Vector3 centre)
        {
            bool up = ball.y - floor > 0.07f;
            // two feet in the air (the run flies): the one in front lands first
            float air = velocity.sqrMagnitude < 0.1f ? 0.5f : Vector3.Dot(ball - centre, velocity) > 0f ? 0.6f : 0.1f;
            _feet[i] = new Foot { Ball = ball, From = ball, Yaw = yaw, FromYaw = yaw, Up = up, Air = up ? air : 1f, Time = 0.17f, Far = 0.3f };
            if (!up) _landed = i;
            _known = false;
            _still = 0f;
            AtRest = false;
        }

        /// <summary>
        /// One image. <paramref name="balls"/> and <paramref name="yaws"/>: the ball of each foot and its way in the pose of the clip.
        /// <paramref name="calm"/> (0-1): blows that repeat, the feet do not follow the clip any more.
        /// </summary>
        public void Step(float dt, Vector3 velocity, Quaternion facing, Vector3 centre, Vector3[] balls, float[] yaws, float calm)
        {
            Landed = false;
            if (dt <= 0f) return;
            velocity.y = 0f;
            float speed = velocity.magnitude, stands = Mathf.Clamp(Stride / Mathf.Max(speed, 0.1f), 0.1f, 0.3f), swing = Mathf.Lerp(0.17f, 0.23f, (speed - 2f) / 4f);
            var lead = velocity * (stands * 0.5f);
            _still = speed < 0.2f && calm < 0.1f ? _still + dt : 0f;
            // the faster it goes, the closer the feet are to the body: what remains is the stride
            float narrow = Mathf.Lerp(1f, 0.5f, speed / 4f), loose = _still > 0.12f ? Settled : Loose + 0.25f * calm;
            var back = Quaternion.Inverse(facing);
            for (int i = 0; i < 2; i++)
            {
                var local = back * (balls[i] - centre);
                local.y = 0f;
                if (!_known) { _local[i] = _slow[i] = local; }
                _clipSpeed[i] = (local - _local[i]).magnitude / dt;
                _local[i] = local;
                _slow[i] = Vector3.Lerp(calm > 0f ? _slow[i] : local, local, 1f - Mathf.Exp(-dt / 0.35f));
                _want[i] = centre + facing * (Vector3.Lerp(local, _slow[i], calm) * narrow);
            }
            _known = true;
            float limit = Mathf.Max(loose, speed * stands);
            AtRest = speed < 0.2f;
            for (int i = 0; i < 2; i++)
            {
                var d = _feet[i].Ball - _want[i];
                d.y = 0f;
                float turned = Mathf.Abs(Mathf.DeltaAngle(yaws[i], _feet[i].Yaw)), far = (d - lead).magnitude;
                if (_feet[i].Up || far > Settled || turned > 6f) AtRest = false;
                _score[i] = _feet[i].Up ? 0f : Mathf.Max(far / limit, turned / (_still > 0.12f ? 6f : Turned));
                if (!_feet[i].Up && calm < 0.5f && _clipSpeed[i] > 1.2f && far > 0.05f) _score[i] = Mathf.Max(_score[i], 1.5f); // the lunge of the blow
                if (far > 1f) { _feet[i].Ball = _want[i]; _feet[i].Yaw = yaws[i]; _feet[i].Up = false; _score[i] = 0f; } // carried away
            }
            int next = _score[0] >= _score[1] ? 0 : 1, other = 1 - next;
            // fast, both feet leave the ground for an instant
            float overlap = Mathf.Max(0f, swing - stands) * 0.5f;
            if (_score[next] >= 1f && (!_feet[other].Up || _feet[other].Air >= 1f - overlap / swing || _score[next] > 1.9f))
            {
                var f = _feet[next];
                f.Up = true; f.Air = 0f; f.From = f.Ball; f.FromYaw = f.Yaw; f.Time = swing;
                f.Far = (_want[next] + lead + velocity * swing - f.Ball).magnitude;
                _feet[next] = f;
            }
            for (int i = 0; i < 2; i++)
            {
                if (!_feet[i].Up) continue;
                var f = _feet[i];
                f.Air = Mathf.Min(1f, f.Air + dt / f.Time);
                float way = Mathf.SmoothStep(0f, 1f, f.Air);
                f.Ball = Vector3.Lerp(f.From, _want[i] + lead + velocity * (f.Time * (1f - f.Air)), way);
                f.Yaw = Mathf.LerpAngle(f.FromYaw, yaws[i], way);
                if (f.Air >= 1f) { f.Up = false; _landed = i; Landed = true; }
                _feet[i] = f;
            }
        }

        /// <summary>Where to show a foot: the place of its ball on the floor (y = above the floor), its way, and how much its heel is up (degrees).</summary>
        public void Get(int i, Vector3 hips, Vector3 velocity, out Vector3 ball, out float yaw, out float heel)
        {
            var f = _feet[i];
            float speed = velocity.magnitude;
            ball = f.Ball; yaw = f.Yaw;
            var toes = Quaternion.AngleAxis(yaw, Vector3.up) * Vector3.forward;
            float behind = Vector3.Dot(hips - ball, toes);
            heel = Mathf.Clamp((behind - 0.15f) * 110f, 0f, 45f);
            ball.y = 0f;
            if (!f.Up) return;
            float arc = Mathf.Sin(Mathf.PI * f.Air);
            ball.y = arc * (0.05f + 0.02f * speed) * Mathf.Clamp01(0.3f + f.Far / 0.3f);
            heel = Mathf.Max(heel * (1f - f.Air), arc * 28f * Mathf.Clamp01(Vector3.Dot(velocity, toes) / 2f));
        }
    }
}
