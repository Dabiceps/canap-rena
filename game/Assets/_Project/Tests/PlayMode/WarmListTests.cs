using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.PlayMode
{
    /// <summary>
    /// The shaders made ready before a match (Resources/WarmList, read by Warmup). To make it again after a new effect or shader: run, in one go,
    /// MatchPerfTests, SpellVfxTests and this class with WARM_SAVE = 1, MATCH_PERF = file and VFX_FILM = folder. Unity writes down every shader it meets; the last test keeps the list.
    /// </summary>
    public class WarmListTests
    {
        const string Path = "Assets/_Project/Resources/WarmList.shadervariants";

        [Test]
        public void List_HoldsTheEffectsOfTheSpells()
        {
#if UNITY_EDITOR
            if (Environment.GetEnvironmentVariable("WARM_SAVE") == "1")
            {
                typeof(UnityEditor.ShaderUtil).GetMethod("SaveCurrentShaderVariantCollection", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { Path });
                UnityEditor.AssetDatabase.ImportAsset(Path);
            }
#endif
            var list = Resources.Load<ShaderVariantCollection>("WarmList");
            Assert.IsNotNull(list);
            Assert.Greater(list.shaderCount, 20); Assert.Greater(list.variantCount, 30);
        }
    }
}
