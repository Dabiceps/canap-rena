using System.Collections;
using CanapRena.Gameplay;
using CanapRena.Input;
using CanapRena.Match.Lobby;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace CanapRena.Tests.PlayMode
{
    /// <summary>
    /// A press that is released inside the same Input System update (a very short tap during a long frame) must still be read once
    /// by the menus and by the player's commands. Press and release are queued together, then processed by one update.
    /// </summary>
    public class BriefPressTests : InputTestFixture
    {
        // queue press + release before the next update: both are applied by the same update
        void QuickTap(Gamepad pad, UnityEngine.InputSystem.Controls.ButtonControl button)
        {
            Set(button, 1f, queueEventOnly: true);
            Set(button, 0f, queueEventOnly: true);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator MenuInput_ReadsAPressReleasedInTheSameUpdate_Once()
        {
            var pad = InputSystem.AddDevice<Gamepad>();
            var input = new MenuInput();
            for (int i = 0; i < 5; i++) { input.Read(); yield return null; } // the button has been asked every frame for a while, like the menu does
            QuickTap(pad, pad.buttonSouth);
            int frames = 0, seen = 0;
            for (int i = 0; i < 4; i++)
            {
                yield return null;
                input.Read();
                if (input.Confirm) { seen++; if (frames == 0) frames = i + 1; }
            }
            Assert.AreEqual(1, seen, "Confirm must be true during exactly one frame");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator PlayerInput_ReadsABriefStrikeAndDash_Once()
        {
            var pad = InputSystem.AddDevice<Gamepad>();
            var go = new GameObject("PlayerInput", typeof(PlayerInputSource));
            var source = go.GetComponent<PlayerInputSource>();
            source.BindDevice(pad.deviceId);
            for (int i = 0; i < 5; i++) yield return null;
            source.ReadCommand();
            QuickTap(pad, pad.buttonWest);
            QuickTap(pad, pad.buttonSouth);
            int strikes = 0, dashes = 0;
            for (int i = 0; i < 4; i++)
            {
                yield return null;
                var c = source.ReadCommand();
                if (c.Strike) strikes++;
                if (c.Dash) dashes++;
            }
            Object.Destroy(go);
            Assert.AreEqual(1, strikes, "a brief strike press is kept until it is read, once");
            Assert.AreEqual(1, dashes, "a brief dash press is kept until it is read, once");
        }
    }
}
