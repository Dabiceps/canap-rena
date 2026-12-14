using CanapRena.Gameplay;
using CanapRena.Input;
using CanapRena.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Passe5Camera
{
    public class Passe5GroundMoveTests
    {
        static Quaternion Rot(float yaw) => Quaternion.Euler(50f, yaw, 0f);

        [TestCase(45f)] [TestCase(135f)] [TestCase(225f)] [TestCase(315f)]
        public void StickUp_IsScreenUp_AtEveryAngle(float yaw)
        {
            var r = Rot(yaw);
            var up = GroundMove.FromCamera(Vector2.up, r * Vector3.forward, r * Vector3.up);
            var f = r * Vector3.forward; f.y = 0f; f.Normalize();
            Assert.AreEqual(f.x, up.x, 1e-4f);
            Assert.AreEqual(f.z, up.y, 1e-4f);
        }

        [TestCase(45f)] [TestCase(135f)] [TestCase(225f)] [TestCase(315f)]
        public void StickRight_IsScreenRight_AtEveryAngle(float yaw)
        {
            var r = Rot(yaw);
            var m = GroundMove.FromCamera(Vector2.right, r * Vector3.forward, r * Vector3.up);
            var right = r * Vector3.right; right.y = 0f; right.Normalize();
            Assert.AreEqual(right.x, m.x, 1e-4f);
            Assert.AreEqual(right.z, m.y, 1e-4f);
        }

        [TestCase(45f)] [TestCase(135f)] [TestCase(225f)] [TestCase(315f)]
        public void NormKept_AndZeroStaysZero(float yaw)
        {
            var r = Rot(yaw);
            var v = new Vector2(0.6f, -0.3f);
            Assert.AreEqual(v.magnitude, GroundMove.FromCamera(v, r * Vector3.forward, r * Vector3.up).magnitude, 1e-4f);
            Assert.AreEqual(Vector2.zero, GroundMove.FromCamera(Vector2.zero, r * Vector3.forward, r * Vector3.up));
        }

        [Test]
        public void TopDownCamera_FallsBackOnUp()
        {
            var r = Quaternion.Euler(90f, 90f, 0f);
            var m = GroundMove.FromCamera(Vector2.up, r * Vector3.forward, r * Vector3.up);
            Assert.AreEqual(1f, m.magnitude, 1e-4f);
        }
    }

    public class Passe5OrbitMathTests
    {
        static readonly Vector3 Pivot = new Vector3(5f, 0.5f, 5f);

        static Vector3 BasePos()
        {
            var rot = Quaternion.Euler(50f, 45f, 0f);
            return Pivot - rot * Vector3.forward * 24f;
        }

        [Test]
        public void FourTurns_BackToStart()
        {
            var p = BasePos();
            var r = Quaternion.Euler(50f, 45f, 0f);
            Assert.AreEqual(0f, Vector3.Distance(p, CameraOrbitMath.Position(Pivot, p, 360f)), 1e-3f);
            float off = 0f;
            for (int i = 0; i < 4; i++) off += CameraOrbitMath.ShortestStep(90f);
            Assert.AreEqual(0f, Vector3.Distance(p, CameraOrbitMath.Position(Pivot, p, off)), 1e-3f);
            Assert.AreEqual(0f, Quaternion.Angle(r, CameraOrbitMath.Rotation(r, off)), 1e-3f);
        }

        [Test]
        public void DistanceAndPitch_ConstantAtEachStep()
        {
            var p = BasePos();
            var r = Quaternion.Euler(50f, 45f, 0f);
            for (int i = 0; i <= 4; i++)
            {
                float off = 90f * i;
                var pos = CameraOrbitMath.Position(Pivot, p, off);
                var rot = CameraOrbitMath.Rotation(r, off);
                Assert.AreEqual(24f, Vector3.Distance(pos, Pivot), 1e-3f);
                Assert.AreEqual(p.y, pos.y, 1e-3f);
                Assert.AreEqual(50f, rot.eulerAngles.x, 1e-3f);
                Assert.AreEqual(Mathf.Repeat(45f + off, 360f), rot.eulerAngles.y, 1e-2f);
                // still looks at the pivot
                Assert.AreEqual(0f, Vector3.Cross(rot * Vector3.forward, (Pivot - pos).normalized).magnitude, 1e-4f);
            }
        }

        [Test]
        public void Ease_Endpoints_AndMonotone()
        {
            Assert.AreEqual(0f, CameraOrbitMath.Ease(0f), 1e-6f);
            Assert.AreEqual(1f, CameraOrbitMath.Ease(1f), 1e-6f);
            float prev = 0f;
            for (int i = 1; i <= 100; i++)
            {
                float v = CameraOrbitMath.Ease(i / 100f);
                Assert.GreaterOrEqual(v, prev);
                prev = v;
            }
        }

        [Test]
        public void ShortestStep_NeverAFullTurn()
        {
            Assert.AreEqual(90f, CameraOrbitMath.ShortestStep(90f), 1e-4f);
            Assert.AreEqual(-90f, CameraOrbitMath.ShortestStep(270f), 1e-4f);
            Assert.AreEqual(0f, CameraOrbitMath.ShortestStep(360f), 1e-4f);
            Assert.AreEqual(180f, CameraOrbitMath.ShortestStep(180f), 1e-4f);
        }

        [Test]
        public void TargetYaw_FourAnglesOfTheIslet()
        {
            Assert.AreEqual(45f, CameraOrbitMath.TargetYaw(45f, 90f, 0), 1e-4f);
            Assert.AreEqual(135f, CameraOrbitMath.TargetYaw(45f, 90f, 1), 1e-4f);
            Assert.AreEqual(225f, CameraOrbitMath.TargetYaw(45f, 90f, 2), 1e-4f);
            Assert.AreEqual(315f, CameraOrbitMath.TargetYaw(45f, 90f, 3), 1e-4f);
            Assert.AreEqual(45f, CameraOrbitMath.TargetYaw(45f, 90f, 4), 1e-4f);
        }

        [Test]
        public void Pivot_IsRayAtHeight_AndFallsBack()
        {
            var r = Quaternion.Euler(50f, 45f, 0f);
            var pos = Pivot - r * Vector3.forward * 24f;
            Assert.AreEqual(0f, Vector3.Distance(Pivot, CameraOrbitMath.Pivot(pos, r * Vector3.forward, 0.5f, 24f)), 1e-3f);
            Assert.AreEqual(new Vector3(0f, 3f, 5f), CameraOrbitMath.Pivot(new Vector3(0f, 3f, 0f), Vector3.forward, 0.5f, 5f));
        }
    }

    public class Passe5OrbitTests
    {
        GameObject _camGo, _orbitGo;
        Camera _cam;
        CameraOrbit _orbit;
        FeelTuning _tuning;
        Vector3 _startPos;
        Quaternion _startRot;

        [SetUp]
        public void SetUp()
        {
            _camGo = new GameObject("TestCam");
            _cam = _camGo.AddComponent<Camera>();
            var rot = Quaternion.Euler(50f, 45f, 0f);
            _camGo.transform.SetPositionAndRotation(new Vector3(5f, 0.5f, 5f) - rot * Vector3.forward * 24f, rot);
            _startPos = _camGo.transform.position;
            _startRot = _camGo.transform.rotation;
            _tuning = ScriptableObject.CreateInstance<FeelTuning>();
            _orbitGo = new GameObject("TestOrbit");
            _orbit = _orbitGo.AddComponent<CameraOrbit>();
            _orbit.Setup(_cam, _tuning, false);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_camGo);
            Object.DestroyImmediate(_orbitGo);
            Object.DestroyImmediate(_tuning);
        }

        static RoundEvent Ev(RoundEventKind k, int round = 1) => new RoundEvent(k, round);

        float Yaw() => _camGo.transform.eulerAngles.y;

        void StartedRound(int round = 1) => _orbit.OnRoundEvent(Ev(RoundEventKind.RoundStarted, round));

        [Test]
        public void VoteThenDraft_SameInterlude_OneRotation()
        {
            StartedRound();
            _orbit.OnRoundEvent(Ev(RoundEventKind.VoteOpened));
            _orbit.OnRoundEvent(Ev(RoundEventKind.DraftOpened));
            _orbit.Tick(1.5f);
            Assert.AreEqual(135f, Yaw(), 1e-2f);
            Assert.AreEqual(90f, _orbit.TargetOffsetDegrees, 1e-4f);
        }

        [Test]
        public void NoRotationBeforeRoundOne()
        {
            _orbit.OnRoundEvent(Ev(RoundEventKind.DraftOpened));
            _orbit.Tick(2f);
            Assert.IsFalse(_orbit.IsRotating);
            Assert.AreEqual(0f, Vector3.Distance(_startPos, _camGo.transform.position), 1e-4f);
        }

        [Test]
        public void NoRotationAfterMatchWon()
        {
            StartedRound();
            _orbit.OnRoundEvent(Ev(RoundEventKind.MatchWon));
            _orbit.OnRoundEvent(Ev(RoundEventKind.DraftOpened));
            _orbit.Tick(2f);
            Assert.AreEqual(0f, Vector3.Distance(_startPos, _camGo.transform.position), 1e-4f);
        }

        [Test]
        public void RoundStarted_SnapsToTarget_WhenNotFinished()
        {
            StartedRound();
            _orbit.OnRoundEvent(Ev(RoundEventKind.DraftOpened));
            _orbit.Tick(0.3f);
            Assert.IsTrue(_orbit.IsRotating);
            StartedRound(2);
            Assert.IsFalse(_orbit.IsRotating);
            Assert.AreEqual(135f, Yaw(), 1e-2f);
        }

        [Test]
        public void TwoInterludes_TwoRotations()
        {
            StartedRound();
            _orbit.OnRoundEvent(Ev(RoundEventKind.DraftOpened));
            _orbit.Tick(1.1f);
            StartedRound(2);
            _orbit.OnRoundEvent(Ev(RoundEventKind.VoteOpened, 2));
            _orbit.Tick(1.1f);
            Assert.AreEqual(225f, Yaw(), 1e-2f);
        }

        [Test]
        public void Inert_WhenDisabledByTuning_OrByArg()
        {
            _tuning.cameraRotationEnabled = false;
            StartedRound();
            _orbit.OnRoundEvent(Ev(RoundEventKind.DraftOpened));
            _orbit.Tick(2f);
            Assert.AreEqual(0f, Vector3.Distance(_startPos, _camGo.transform.position), 1e-4f);

            _tuning.cameraRotationEnabled = true;
            _orbit.Setup(_cam, _tuning, true);
            StartedRound();
            _orbit.OnRoundEvent(Ev(RoundEventKind.DraftOpened));
            _orbit.Tick(2f);
            Assert.AreEqual(0f, Vector3.Distance(_startPos, _camGo.transform.position), 1e-4f);
        }

        [Test]
        public void AlignedOnTarget_AfterOneSecond_AndNothingMovesAfter()
        {
            StartedRound();
            _orbit.OnRoundEvent(Ev(RoundEventKind.DraftOpened));
            for (int i = 0; i < 60; i++) _orbit.Tick(1f / 60f + 1e-4f);
            Assert.IsFalse(_orbit.IsRotating);
            Assert.AreEqual(135f, Yaw(), 1e-2f);
            Assert.AreEqual(24f, Vector3.Distance(_camGo.transform.position, new Vector3(5f, 0.5f, 5f)), 1e-2f);
            var p = _camGo.transform.position;
            _orbit.Tick(1f);
            Assert.AreEqual(p, _camGo.transform.position);
        }

        [Test]
        public void MidRotation_StaysBetween_AndNeverReverses()
        {
            StartedRound();
            _orbit.OnRoundEvent(Ev(RoundEventKind.DraftOpened));
            float prev = 0f;
            for (int i = 0; i < 20; i++)
            {
                _orbit.Tick(0.05f);
                Assert.GreaterOrEqual(_orbit.OffsetDegrees, prev - 1e-4f);
                Assert.LessOrEqual(_orbit.OffsetDegrees, 90.001f);
                prev = _orbit.OffsetDegrees;
            }
        }

        [Test]
        public void NewMatch_ReturnsToBaseAngle()
        {
            StartedRound();
            _orbit.OnRoundEvent(Ev(RoundEventKind.DraftOpened));
            _orbit.Tick(1.1f);
            _orbit.OnRoundEvent(Ev(RoundEventKind.MatchWon));
            StartedRound(1);
            Assert.AreEqual(0f, Quaternion.Angle(_startRot, _camGo.transform.rotation), 1e-2f);
        }

        [Test]
        public void ShakeOffset_UsesRotatedCameraRight()
        {
            StartedRound();
            _orbit.OnRoundEvent(Ev(RoundEventKind.DraftOpened));
            _orbit.Tick(1.1f);
            var t = _camGo.transform;
            var off = ShakeMath.Offset(t.right, t.up, new Vector2(0.1f, 0f));
            Assert.AreEqual(0f, Vector3.Distance(off, t.right * 0.1f), 1e-6f);
            // the rotated right is not the base right
            Assert.Greater(Vector3.Distance(t.right, _startRot * Vector3.right), 0.5f);
        }
    }
}
