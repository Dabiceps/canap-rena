using System.Collections;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using CanapRena.Input;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace CanapRena.Tests.PlayMode
{
    /// <summary>Zigzag with a simulated pad through the real input source: where a turn goes, and what happens to a press that comes early.</summary>
    public class ZigzagPadTests : InputTestFixture
    {
        Gamepad _pad;
        GameObject _go;
        PlayerInputSource _source;
        GameplayWorld _world;
        PlayerSimulation _hero;

        void Begin()
        {
            _pad = InputSystem.AddDevice<Gamepad>();
            _go = new GameObject("PlayerInput", typeof(PlayerInputSource));
            _source = _go.GetComponent<PlayerInputSource>();
            _source.BindDevice(_pad.deviceId);
        }

        void NewWorld()
        {
            _world = new GameplayWorld(null, null, null, ResolutionOrder.CreateFallback());
            _hero = _world.AddPlayer(ScriptableObject.CreateInstance<PlayerTuning>(), Vector3.zero);
            foreach (var s in KitCatalog.Spells()) if (s.id == "SPELL_ZIGZAG") _hero.Kit.SetSpell(0, s);
            Assert.IsNotNull(_hero.Kit.Spell(0));
        }

        // One frame of the game, one step of the simulation.
        IEnumerator Step(int n = 1)
        {
            for (int i = 0; i < n; i++)
            {
                yield return null;
                _world.SetCommand(0, _source.ReadCommand());
                _world.Step(0.02f);
            }
        }

        IEnumerator Cast()
        {
            NewWorld();
            Set(_pad.leftStick, Vector2.zero);
            Set(_pad.rightStick, new Vector2(0f, 1f));
            yield return Step(2);
            Press(_pad.leftShoulder);
            yield return Step();
            Release(_pad.leftShoulder);
            Assert.AreEqual(1, _world.Projectiles.Count);
        }

        static Vector3 Way(Vector2 v) => new Vector3(v.x, 0f, v.y).normalized;

        [UnityTest, Timeout(60000)]
        public IEnumerator ATurn_TakesTheAimStickOfThePress_ElseTheMoveStick()
        {
            Begin();
            for (int i = 0; i < 16; i++)
            {
                float a = i * 22.5f * Mathf.Deg2Rad;
                var to = new Vector2(Mathf.Sin(a), Mathf.Cos(a));
                foreach (bool aims in new[] { true, false })
                {
                    yield return Cast();
                    yield return Step(4);
                    // stick and button on the same frame
                    Set(_pad.leftStick, aims ? -to : to);
                    Set(_pad.rightStick, aims ? to : Vector2.zero);
                    Press(_pad.leftShoulder);
                    yield return Step();
                    Release(_pad.leftShoulder);
                    var bolt = _world.Projectiles[0];
                    Assert.AreEqual(2, bolt.TurnsLeft);
                    Assert.Less(Vector3.Angle(Way(to), bolt.Direction), 1f, (aims ? "aim " : "move ") + i * 22.5f);
                }
            }
            Object.Destroy(_go);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator AnEarlyOrVeryShortPress_IsNotLost()
        {
            Begin();
            // from the step that follows the cast, pressed and released inside one update
            yield return Cast();
            yield return null; // the button is up again
            Set(_pad.rightStick, new Vector2(1f, 0f));
            Set(_pad.leftShoulder, 1f, queueEventOnly: true);
            Set(_pad.leftShoulder, 0f, queueEventOnly: true);
            yield return Step(2);
            Assert.AreEqual(2, _world.Projectiles[0].TurnsLeft, "a short press turns, once");
            Assert.Less(Vector3.Angle(Vector3.right, _world.Projectiles[0].Direction), 1f);

            // several frames between two steps of the simulation: the press waits
            Press(_pad.leftShoulder);
            yield return null;
            Release(_pad.leftShoulder);
            yield return null;
            yield return null;
            yield return Step();
            Assert.AreEqual(1, _world.Projectiles[0].TurnsLeft);

            // the button first, the stick two steps later: the turn is taken at the press, toward where the player walks
            yield return Cast();
            Set(_pad.leftStick, new Vector2(-1f, 0f));
            Set(_pad.rightStick, Vector2.zero);
            yield return Step(2);
            Press(_pad.leftShoulder);
            yield return Step(2);
            Set(_pad.rightStick, new Vector2(1f, 0f));
            yield return Step(2);
            Assert.Less(Vector3.Angle(Vector3.left, _world.Projectiles[0].Direction), 1f, "a late stick changes nothing");
            Object.Destroy(_go);
        }
    }
}
