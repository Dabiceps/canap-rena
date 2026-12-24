using System.Collections;
using CanapRena.Core;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CanapRena.Tests.PlayMode
{
    // Third lot, with a real pad in the real street: every button does its thing (tap, tap again, hold), and the torn ground is seen.
    public partial class SpellLotCaptureTests
    {
        string MatchState()
        {
            var b = new System.Text.StringBuilder();
            foreach (var p in _world.Players) b.Append(p.Id).Append(p.State).Append(p.Position).Append(p.Action).Append(' ');
            return b.Append("hazards ").Append(_world.HazardsEnabled).ToString();
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator EachSpellOfLot3_WithThePad()
        {
            yield return Open();

            yield return Stage("SPELL_ICE_SNARE", new Vector2(6f, 1f), new Vector2(6.4f, -1f), new Vector2(7f, 1.4f));
            yield return Tap(_pad.leftShoulder);
            yield return Until(() => _world.Snares.Count > 0, 10f);
            Assert.AreEqual(1, _world.Snares.Count, $"{_hero.State} {_hero.Position} cooldown {_hero.SpellCooldown(0)} casts {_hero.SpellsCast} round {MatchState()}");

            yield return Stage("SPELL_SLIDER", new Vector2(6f, 0f), new Vector2(6.4f, -1.3f), new Vector2(7f, 1.4f));
            yield return Tap(_pad.leftShoulder);
            yield return Until(() => _world.Sliders.Count > 0, 10f);
            yield return Pause(0.3f);
            yield return Tap(_pad.buttonWest);
            yield return Until(() => _world.Sliders.Count > 0 && _world.Sliders[0].Moving, 10f);
            Assert.IsTrue(_world.Sliders.Count > 0 && _world.Sliders[0].Moving, "struck");

            yield return Stage("SPELL_WIND_SHIFT", new Vector2(3f, 1f), new Vector2(6.4f, -1f), new Vector2(7f, 1.4f));
            yield return Tap(_pad.leftShoulder);
            yield return Until(() => _world.WindShifts.Count > 0, 10f);
            Assert.AreEqual(1, _world.WindShifts.Count);

            yield return Stage("SPELL_SHADOW_DOUBLE", new Vector2(3f, 1f), new Vector2(6.4f, -1f), new Vector2(7f, 1.4f));
            yield return Tap(_pad.leftShoulder);
            yield return Until(() => _world.Sosies.Count > 0, 10f);
            Assert.AreEqual(1, _world.Sosies.Count);

            yield return Stage("SPELL_SHADOW_LATE", new Vector2(3f, 1f), new Vector2(6.4f, -1f), new Vector2(7f, 1.4f));
            yield return Pause(0.5f);
            yield return Tap(_pad.leftShoulder);
            yield return Until(() => _world.LateShadows.Count > 0, 10f);
            Assert.AreEqual(1, _world.LateShadows.Count);

            yield return Stage("SPELL_SURF", new Vector2(2f, 0f), new Vector2(6.4f, -1f), new Vector2(7f, 1.4f));
            Press(_pad.leftShoulder);
            yield return Until(() => _world.SurfOf(_hero.Id) != null && _world.SurfOf(_hero.Id).Age > 0.4f, 10f);
            Assert.IsNotNull(_world.SurfOf(_hero.Id), "held");
            Release(_pad.leftShoulder);
            yield return Until(() => _world.SurfOf(_hero.Id) == null, 10f);
            Assert.IsNull(_world.SurfOf(_hero.Id), "let go");

            yield return Stage("SPELL_ROLL", new Vector2(3f, 0f), new Vector2(5f, -1f), new Vector2(6f, 1.2f));
            yield return Shot("roulis-0");
            Press(_pad.leftShoulder);
            yield return Until(() => _world.Tilt.magnitude > 0.99f, 10f);
            Assert.Greater(_world.Tilt.magnitude, 0.99f);
            yield return Shot("roulis-1");
            Release(_pad.leftShoulder);
            yield return Until(() => _world.Rolls.Count == 0, 10f);

            yield return Stage("SPELL_MOVE_OUT", new Vector2(1.8f, 0f), new Vector2(6.4f, -1f), new Vector2(7f, 1.4f));
            yield return Shot("trou-0-avant");
            yield return Tap(_pad.leftShoulder);
            yield return Until(() => _world.Chunks.Count > 0 && _world.Chunks[0].Phase == ChunkPhase.Carried && _world.Chunks[0].Height > 1f, 10f);
            Assert.AreEqual(ChunkPhase.Carried, _world.Chunks[0].Phase);
            yield return Shot("trou-1-porte");
            yield return Tap(_pad.leftShoulder);
            yield return Until(() => _world.Chunks.Count == 0, 10f);
            int holes = 0;
            for (int z = 0; z < _world.Terrain.Depth; z++) for (int x = 0; x < _world.Terrain.Width; x++) if (_world.Terrain.TemporaryAt(x, z) == TemporaryKind.Hole) holes++;
            Assert.GreaterOrEqual(holes, 2);
            yield return Shot("trou-2-lance");
            yield return Unload(); // its pads go away with the test: no scene may still read them
        }
    }
}
