using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace CanapRena.Tests.PlayMode
{
    /// <summary>The tests of the menus are only worth something if a simulated press always reaches the game (see <see cref="PadTestFixture"/>).</summary>
    public class SimulatedPressTests : PadTestFixture
    {
        [UnityTest, Timeout(120000)]
        public IEnumerator EveryPressReachesTheGame()
        {
            var pad = InputSystem.AddDevice<Gamepad>();
            int lost = 0, presses = 0;
            for (; presses < 3000; presses++) // 100 s of the clock of the tests: with the fixture of the package, 54 and 55 were lost
            {
                Press(pad.buttonSouth);
                yield return null;
                if (!pad.buttonSouth.isPressed) lost++;
                Release(pad.buttonSouth);
                yield return null;
            }
            TestContext.WriteLine($"{presses} appuis, {lost} perdus");
            Assert.AreEqual(0, lost);
        }
    }
}
