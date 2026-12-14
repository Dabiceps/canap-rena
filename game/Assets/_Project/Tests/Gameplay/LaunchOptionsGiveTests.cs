using CanapRena.Match.Demo;
using NUnit.Framework;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>The -give test tool: parsing of the id list (the MatchHost side needs a scene).</summary>
    public class LaunchOptionsGiveTests
    {
        [TearDown]
        public void Reset() => LaunchOptions.Parse(null);

        [Test]
        public void Give_ParsesACommaSeparatedList_TrimmedAndWithoutEmptyEntries()
        {
            LaunchOptions.Parse(new[] { "-demo", "-give", "AUG_PRISM_NOVA, FUS_PINBALL,,AUG_PROJ_PIERCE", "-mute" });
            CollectionAssert.AreEqual(new[] { "AUG_PRISM_NOVA", "FUS_PINBALL", "AUG_PROJ_PIERCE" }, LaunchOptions.Give);
            Assert.IsTrue(LaunchOptions.Demo);
            Assert.IsTrue(LaunchOptions.Mute);
        }

        [Test]
        public void Give_IsEmptyWhenAbsentOrWithoutValue()
        {
            LaunchOptions.Parse(new[] { "-demo" });
            Assert.AreEqual(0, LaunchOptions.Give.Length);
            LaunchOptions.Parse(new[] { "-give" });
            Assert.AreEqual(0, LaunchOptions.Give.Length);
            Assert.AreEqual(0, LaunchOptions.ParseIdList(" , ").Length);
            Assert.AreEqual(0, LaunchOptions.ParseIdList(null).Length);
        }
    }
}
