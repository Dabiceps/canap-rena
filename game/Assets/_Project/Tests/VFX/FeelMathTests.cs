using CanapRena.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.VFX
{
    public class FeelMathTests
    {
        FeelTuning _t;

        [SetUp] public void SetUp() => _t = ScriptableObject.CreateInstance<FeelTuning>();
        [TearDown] public void TearDown() => Object.DestroyImmediate(_t);

        [Test] public void HitStop_ZeroDamage_IsZero() => Assert.AreEqual(0f, HitStopMath.Duration(0f, _t));

        [Test]
        public void HitStop_AtCapDamage_IsMax() => Assert.AreEqual(_t.hitStopMax, HitStopMath.Duration(_t.hitStopCapDamage, _t), 1e-5f);

        [Test]
        public void HitStop_BeyondCap_NeverAboveMax() => Assert.AreEqual(_t.hitStopMax, HitStopMath.Duration(10000f, _t), 1e-5f);

        [Test]
        public void HitStop_GrowsWithDamage()
            => Assert.Less(HitStopMath.Duration(5f, _t), HitStopMath.Duration(20f, _t));

        [Test]
        public void HitStop_Extend_NeverAboveMax()
        {
            float r = 0f;
            for (int i = 0; i < 10; i++) r = HitStopMath.Extend(r, _t.hitStopMax, _t);
            Assert.AreEqual(_t.hitStopMax, r, 1e-5f);
        }

        [Test]
        public void Shake_CumulatedHits_NeverAboveMax()
        {
            float a = ShakeMath.Amplitude(_t.shakeCapDamage, _t);
            float sum = 0f;
            for (int i = 0; i < 20; i++) sum = ShakeMath.Accumulate(sum, a, _t);
            Assert.AreEqual(_t.shakeMax, sum, 1e-5f);
        }

        [Test]
        public void Shake_Disabled_IsZero()
        {
            _t.shakeEnabled = false;
            Assert.AreEqual(0f, ShakeMath.Amplitude(1000f, _t));
            Assert.AreEqual(0f, ShakeMath.Accumulate(0.05f, 0.1f, _t));
        }

        [Test]
        public void Shake_WeakHit_IsZero() => Assert.AreEqual(0f, ShakeMath.Amplitude(_t.shakeMinDamage - 1f, _t));

        [Test]
        public void Shake_BeyondCap_IsMax() => Assert.AreEqual(_t.shakeMax, ShakeMath.Amplitude(10000f, _t), 1e-5f);

        [Test]
        public void Shake_Damp_Decreases() => Assert.Less(ShakeMath.Damp(0.1f, 0.1f, _t), 0.1f);

        [Test]
        public void FreezeMath_Extend_AddsAndCaps()
        {
            Assert.AreEqual(0.08f, CanapRena.Core.FreezeMath.Extend(0.05f, 0.03f, 0.2f), 1e-6f);
            Assert.AreEqual(0.2f, CanapRena.Core.FreezeMath.Extend(0.19f, 0.5f, 0.2f), 1e-6f, "never above the cap");
            Assert.AreEqual(0.03f, CanapRena.Core.FreezeMath.Extend(-1f, 0.03f, 0.2f), 1e-6f, "negative remaining counts as 0");
        }

        [Test]
        public void HitStop_Extend_UsesTheSharedFunction()
            => Assert.AreEqual(CanapRena.Core.FreezeMath.Extend(0.05f, 0.04f, _t.hitStopMax), HitStopMath.Extend(0.05f, 0.04f, _t), 1e-6f);

        [Test]
        public void GhostBlockMaterial_IsARealAsset_WithTheTransparentKeyword()
        {
            // Guarantees the URP transparent variant ships in builds (a keyword set only at runtime can be stripped).
            var m = Resources.Load<Material>(OcclusionFader.GhostTemplate);
            Assert.IsNotNull(m, "Assets/_Project/Resources/GhostBlock.mat missing: run the CanapRena menu 'Create ghost block material'");
            Assert.IsTrue(m.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT"));
            Assert.AreEqual((int)UnityEngine.Rendering.RenderQueue.Transparent, m.renderQueue);
        }
    }
}
