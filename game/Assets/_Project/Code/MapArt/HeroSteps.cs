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
        struct Foot { public Vector3 Ball, From; public float Yaw, FromYaw, Air, Time, Far, High, Heel, Since; public bool Up, Flew; }

        /// <summary>What a standing foot covers under the body (m), how far it may be from the pose standing (m), and turned from it (degrees).</summary>
        const float Stride = 0.68f, Loose = 0.10f, Settled = 0.035f, Turned = 22f, Pivot = 320f;

        readonly Foot[] _feet = new Foot[2];
        readonly Vector3[] _local = new Vector3[2], _want = new Vector3[2];
        readonly float[] _score = new float[2], _clipSpeed = new float[2];
        float _still;
        bool _known, _lunged;
        Vector3 _centre;
        /// <summary>A foot left behind by a lunge follows when the body is this far (m).</summary>
        const float Trail = 0.62f;

        /// <summary>Both feet stand where the pose wants them: the clip can have them back without a slide.</summary>
        public bool AtRest { get; private set; }
        /// <summary>The foot that carries the body, or that landed last.</summary>
        public bool LeftCarries => !_feet[0].Up && (_feet[1].Up || _landed == 0);
        int _landed;
        /// <summary>A foot has just landed.</summary>
        public bool Landed { get; private set; }
        /// <summary>0 = both feet stand, 1 = the top of a step.</summary>
        public float Lift => Mathf.Max(_feet[0].Up ? Mathf.Sin(Mathf.PI * _feet[0].Air) : 0f, _feet[1].Up ? Mathf.Sin(Mathf.PI * _feet[1].Air) : 0f);

        /// <summary>How much the body rests on this foot (0-1): all of it while it stands, none in the middle of a step.</summary>
        public float Carries(int i) => !_feet[i].Up ? 1f : Mathf.Max(_feet[i].Flew ? 0f : 1f - Mathf.SmoothStep(0f, 1f, _feet[i].Air / 0.2f), Mathf.SmoothStep(0f, 1f, (_feet[i].Air - 0.75f) / 0.25f));

        /// <summary>Starts from the feet shown now.</summary>
        public void Start(int i, Vector3 ball, float yaw, float heel, float floor, Vector3 velocity, Vector3 centre)
        {
            bool up = ball.y - floor > 0.07f;
            // two feet in the air (the run flies): the one in front lands first
            float time = velocity.sqrMagnitude < 0.1f ? 0.12f : Vector3.Dot(ball - centre, velocity) > 0f ? 0.1f : 0.2f;
            _feet[i] = new Foot { Ball = ball, From = ball, Yaw = yaw, FromYaw = yaw, Up = up, Flew = up, Air = up ? 0f : 1f, Time = time, Far = 0.3f, High = Mathf.Max(0f, ball.y - floor), Heel = heel };
            if (!up) _landed = i;
            _known = false;
            _still = 0f;
            AtRest = false;
        }

        /// <summary>
        /// One image. <paramref name="balls"/> and <paramref name="yaws"/>: the ball of each foot and its way in the pose of the clip.
        /// <paramref name="lunge"/>: what the lunge of the blow still covers (zero = none): the foot in front goes at once to where the clip will want
        /// it when the body has stopped, and lands in <paramref name="land"/> seconds; the other pushes, then follows. <paramref name="slide"/>: the feet that stand go with the body.
        /// </summary>
        public void Step(float dt, Vector3 velocity, Quaternion facing, Vector3 centre, Vector3[] balls, float[] yaws, Vector3 lunge = default, float land = 0.12f, bool slide = false)
        {
            Landed = false;
            if (dt <= 0f) return;
            if (Follows) // a foot in the air goes on from where it is
                for (int i = 0; i < 2; i++)
                    if (_feet[i].Up) { var f = _feet[i]; f.From = f.Ball; f.FromYaw = f.Yaw; f.Air = 0f; f.Time = 0.12f; f.High = 0.04f; f.Heel = 0f; f.Flew = true; _feet[i] = f; }
            Follows = false;
            bool lunging = lunge.sqrMagnitude > 1e-4f;
            var carried = _known && slide ? centre - _centre : Vector3.zero;
            carried.y = 0f;
            _centre = centre;
            if (!lunging) _lunged = false;
            velocity.y = 0f;
            float speed = velocity.magnitude, stands = Mathf.Clamp(Stride / Mathf.Max(speed, 0.1f), 0.1f, 0.3f), swing = Mathf.Lerp(0.17f, 0.23f, (speed - 2f) / 4f);
            var lead = velocity * (stands * 0.5f);
            _still = speed < 0.2f ? _still + dt : 0f;
            // the faster it goes, the closer the feet are to the body: what remains is the stride
            float narrow = Mathf.Lerp(1f, 0.5f, speed / 4f), loose = _still > 0.12f ? Settled : Loose;
            var back = Quaternion.Inverse(facing);
            for (int i = 0; i < 2; i++)
            {
                var local = back * (balls[i] - centre);
                local.y = 0f;
                if (!_known) _local[i] = local;
                _clipSpeed[i] = (local - _local[i]).magnitude / dt;
                _local[i] = local;
                _want[i] = centre + lunge + facing * (local * (lunging ? 1f : narrow));
                if (!_feet[i].Up) _feet[i].Ball += carried;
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
                if (!_feet[i].Up && _clipSpeed[i] > 1.2f && far > 0.05f) _score[i] = Mathf.Max(_score[i], 1.5f); // the lunge of the blow
                if (d.magnitude > (_feet[i].Up ? 3f : 1.6f)) { _feet[i].Ball = _want[i]; _feet[i].Yaw = yaws[i]; _feet[i].Up = false; _score[i] = 0f; } // carried away
            }
            int next = _score[0] >= _score[1] ? 0 : 1, other = 1 - next;
            if (lunging)
            {
                int front = Vector3.Dot(_want[0] - _want[1], lunge) > 0f ? 0 : 1, rear = 1 - front;
                if (!_lunged)
                {
                    _lunged = true;
                    var d = _want[front] - _feet[front].Ball; d.y = 0f;
                    if (d.magnitude > 0.08f) Raise(front, land, d.magnitude);
                }
                var behind = _want[rear] - lunge - _feet[rear].Ball; behind.y = 0f;
                if (!_feet[rear].Up && !_feet[front].Up && behind.magnitude > Trail) Raise(rear, 0.14f, behind.magnitude);
                next = rear; other = front;
                _score[0] = _score[1] = 0f;
            }
            // fast, both feet leave the ground for an instant
            float overlap = Mathf.Max(0f, swing - stands) * 0.5f;
            if (_score[next] >= 1f && (!_feet[other].Up || _feet[other].Air >= 1f - overlap / swing || _score[next] > 1.9f))
            {
                var f = _feet[next];
                f.Up = true; f.Flew = false; f.Air = 0f; f.From = f.Ball; f.FromYaw = f.Yaw; f.Time = swing; f.High = f.Heel = 0f;
                f.Far = (_want[next] + lead + velocity * swing - f.Ball).magnitude;
                _feet[next] = f;
            }
            for (int i = 0; i < 2; i++)
            {
                var f = _feet[i];
                f.Since += dt;
                if (!f.Up)
                {
                    // it stands on its ball: the heel follows a body that turns too far
                    float off = Mathf.DeltaAngle(f.Yaw, yaws[i]);
                    if (Mathf.Abs(off) > 18f) f.Yaw += Mathf.Sign(off) * Mathf.Min(Pivot * dt, Mathf.Abs(off) - 18f);
                    _feet[i] = f;
                    continue;
                }
                float air = f.Air + dt / f.Time;
                f.Air = Mathf.Min(1f, air);
                float way = Mathf.SmoothStep(0f, 1f, (f.Air - 0.12f) / 0.88f); // up first, then forward: the toes do not drag
                f.Ball = Vector3.Lerp(f.From, _want[i] + lead + velocity * (f.Time * (1f - air)), way);
                f.Yaw = Mathf.LerpAngle(f.FromYaw, yaws[i], way);
                if (f.Air >= 1f) { f.Up = false; _landed = i; Landed = true; }
                _feet[i] = f;
            }
        }

        /// <summary>The feet are those of a clip that steps by itself.</summary>
        public bool Follows { get; private set; }

        /// <summary>
        /// One image of a clip that steps by itself: its feet leave the ground and land when it says, and one that stands does not move, whatever
        /// the body really does. <paramref name="shift"/>: what the lunge of the game will cover more than that of the clip; <paramref name="velocity"/>: what the stick adds.
        /// </summary>
        public void Follow(float dt, Vector3 velocity, Vector3 centre, float floor, Vector3[] balls, float[] yaws, Vector3 shift, bool slide)
        {
            Landed = AtRest = _lunged = false;
            if (dt <= 0f) return;
            bool enters = !Follows;
            Follows = true;
            _known = false; // Step starts afresh after it
            _centre = centre;
            _still = 0f;
            for (int i = 0; i < 2; i++)
            {
                var f = _feet[i];
                var want = balls[i] + shift + velocity * (slide ? 0f : FollowLead);
                var gap = f.Ball - want; gap.y = 0f;
                bool up = balls[i].y - floor > ClipUp;
                f.Since += dt;
                if (slide && !f.Up) { f.Ball = want + gap * Mathf.Exp(-dt / 0.05f); f.Yaw = yaws[i]; _feet[i] = f; continue; }
                if (!f.Up && (up || gap.magnitude > Short && !_feet[1 - i].Up))
                {
                    f.Up = true; f.Air = 0f; f.From = gap; f.FromYaw = f.Yaw; f.Time = up ? 0.07f : 0.13f; f.High = f.Heel = 0f; f.Flew = up; f.Far = gap.magnitude;
                }
                else if (f.Up && enters) { f.From = gap; f.FromYaw = f.Yaw; f.Air = 0f; f.Time = 0.08f; f.Flew = true; f.Far = gap.magnitude; } // it was in the air already
                if (f.Up)
                {
                    f.Air = Mathf.Min(1f, f.Air + dt / f.Time);
                    float way = Mathf.SmoothStep(0f, 1f, f.Air);
                    f.Ball = want + f.From * (1f - way);
                    f.Yaw = Mathf.LerpAngle(f.FromYaw, yaws[i], way);
                    if (f.Air >= 1f && !up) { f.Up = false; _landed = i; Landed = true; }
                }
                _feet[i] = f;
            }
        }

        /// <summary>The clip has the foot off the ground above this height of its ball (m); a foot that stands farther than this from its place steps to it.</summary>
        const float ClipUp = 0.035f, Short = 0.34f, FollowLead = 0.1f; // s: half the time it stands

        /// <summary>The foot leaves the ground, or changes its way when it is already in the air.</summary>
        void Raise(int i, float time, float far)
        {
            var f = _feet[i];
            if (f.Up) { f.High = Mathf.Max(f.High * (1f - Mathf.SmoothStep(0f, 1f, f.Air)), 0.05f); f.Flew = true; }
            else { f.High = f.Heel = 0f; f.Flew = false; }
            f.Up = true; f.Air = 0f; f.From = f.Ball; f.FromYaw = f.Yaw; f.Time = time; f.Far = far;
            _feet[i] = f;
        }

        /// <summary>Where to show a foot: the place of its ball on the floor (y = above the floor), its way, and how much its heel is up (degrees).</summary>
        public void Get(int i, Vector3 hips, Vector3 velocity, out Vector3 ball, out float yaw, out float heel)
        {
            var f = _feet[i];
            float speed = velocity.magnitude;
            ball = f.Ball; yaw = f.Yaw;
            if (Follows)
            {
                ball.y = f.Up && f.Air < 1f ? Mathf.Sin(Mathf.PI * f.Air) * 0.08f * Mathf.Clamp01(f.Far / 0.3f) : 0f; // the rest of the height is that of the clip
                heel = 0f;
                return;
            }
            var toes = Quaternion.AngleAxis(yaw, Vector3.up) * Vector3.forward;
            float behind = Vector3.Dot(hips - ball, toes);
            heel = Mathf.Clamp((behind - 0.15f) * 110f, 0f, 45f);
            float first = 1f - Mathf.SmoothStep(0f, 1f, f.Since / 0.12f); // what is left of the pose it started from
            ball.y = 0f;
            if (!f.Up) { heel = Mathf.Lerp(heel, f.Heel, first); return; }
            float arc = Mathf.Sin(Mathf.PI * Mathf.Pow(f.Air, 0.7f));
            ball.y = arc * (0.05f + 0.02f * speed) * Mathf.Clamp01(0.3f + f.Far / 0.3f);
            ball.y = Mathf.Max(ball.y, f.High * (1f - Mathf.SmoothStep(0f, 1f, f.Air)));
            heel = Mathf.Max(heel * (1f - f.Air), arc * 28f * Mathf.Clamp01(Vector3.Dot(velocity, toes) / 2f));
            heel = Mathf.Lerp(heel, f.Heel, first * Mathf.Sign(f.Heel));
        }
    }
}
