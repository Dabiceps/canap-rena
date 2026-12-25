using UnityEngine.InputSystem;

namespace CanapRena.Tests.PlayMode
{
    /// <summary>
    /// InputTestFixture whose simulated presses all reach the game. The package (1.19.0) throws away every press dated between the end of the edit
    /// mode and the start of the play mode, in real seconds since Unity started; but the clock of its fixture starts at 0 and moves by 1/60 s per
    /// image, so it walks through that window in the middle of a test: about 55 presses lost in a row, never at the same place. Here the clock
    /// starts after the window. Only simulated presses were lost: real ones carry the real time.
    /// </summary>
    public abstract class PadTestFixture : InputTestFixture
    {
        public override void Setup()
        {
            base.Setup();
#if UNITY_EDITOR
            currentTime = UnityEditor.EditorApplication.timeSinceStartup + 3600.0;
#endif
        }
    }
}
