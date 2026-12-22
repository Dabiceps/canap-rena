using CanapRena.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.VFX
{
    public sealed class ShakeOptionsTests
    {
        FeelTuning _t;

        [SetUp] public void SetUp() => _t = ScriptableObject.CreateInstance<FeelTuning>();
        [TearDown] public void TearDown() => Object.DestroyImmediate(_t);

        [Test]
        public void TenBlowsInTwoTenths_NeverMoveTheCameraMoreThan12cm()
        {
            float amplitude = 0f;
            for (int i = 0; i < 10; i++)
            {
                amplitude = ShakeMath.Accumulate(amplitude, ShakeMath.Amplitude(26f, _t, 1f), _t);
                amplitude = ShakeMath.Damp(amplitude, 0.02f, _t);
                Assert.LessOrEqual(amplitude, 0.12f + 1e-5f);
            }
        }

        [Test]
        public void OptionZero_NothingMoves_Half_IsHalf()
        {
            Assert.AreEqual(0f, ShakeMath.Amplitude(1000f, _t, 0f));
            Assert.AreEqual(ShakeMath.Amplitude(26f, _t, 1f) * 0.5f, ShakeMath.Amplitude(26f, _t, 0.5f), 1e-6f);
        }
    }
}
