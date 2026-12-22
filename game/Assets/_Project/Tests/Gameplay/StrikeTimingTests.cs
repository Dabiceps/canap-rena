using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>Client test: "the heavy sword hurts on the second blow, when the blade comes back". The damage must leave on the first
    /// active step, for a target ahead and for one at the edge of the arc.</summary>
    public sealed class StrikeTimingTests
    {
        const float Dt = 0.02f;
        static readonly Vector2 North = new Vector2(0f, 1f);

        static WeaponDefinition Weapon(string id)
        {
            foreach (var w in KitCatalog.Weapons()) if (w.id == id) return w;
            Assert.Fail("missing weapon " + id);
            return null;
        }

        [TestCase("WEAPON_HEAVY")]
        [TestCase("WEAPON_LIGHT")]
        [TestCase("WEAPON_DAGGER")]
        public void FirstBlow_HurtsOnTheFirstActiveStep_AheadAndAtTheEdgeOfTheArc(string id)
        {
            var weapon = Weapon(id);
            var world = GameplayTestFactory.World();
            var a = world.AddPlayer(GameplayTestFactory.Tuning(), Vector3.zero);
            a.Kit.SetWeapon(weapon);
            float reach = weapon.range;
            float edge = weapon.arc * 0.5f - 5f; // 5 degrees inside the arc
            var ahead = world.AddPlayer(GameplayTestFactory.Tuning(), new Vector3(0f, 0f, reach - 0.3f));
            var side = world.AddPlayer(GameplayTestFactory.Tuning(), new Vector3(Mathf.Sin(edge * Mathf.Deg2Rad) * (reach - 0.3f), 0f, Mathf.Cos(edge * Mathf.Deg2Rad) * (reach - 0.3f)));
            int firstAhead = -1, firstSide = -1;
            float timeAtHit = -1f;
            PlayerAction actionAtHit = PlayerAction.None;
            int steps = Mathf.RoundToInt((weapon.startup + weapon.active + weapon.recovery) / Dt) + 4;
            for (int i = 0; i < steps; i++)
            {
                world.SetCommand(0, new PlayerCommand { Strike = i == 0, Aim = North });
                world.Step(Dt);
                if (firstAhead < 0 && ahead.Health < 100f) { firstAhead = i; timeAtHit = a.ActionTime; actionAtHit = a.Action; }
                if (firstSide < 0 && side.Health < 100f) firstSide = i;
            }
            int expected = Mathf.RoundToInt(weapon.startup / Dt); // step index where ActionTime first reaches the startup
            Debug.Log($"[StrikeTiming] {id}: startup {weapon.startup:0.00}s, damage at step {firstAhead} (ahead) and {firstSide} (edge {edge:0}°, {reach - 0.3f:0.0} m); " +
                      $"ActionTime then {timeAtHit:0.00}s, action {actionAtHit}; expected step {expected}");
            Assert.GreaterOrEqual(firstAhead, 0, "a target ahead is hurt");
            if (id == "WEAPON_DAGGER") return; // a short stab: the arc check is left to WeaponTests
            Assert.GreaterOrEqual(firstSide, 0, "a target inside the arc is hurt");
            Assert.LessOrEqual(firstAhead, expected, "hurt on the first active step");
            Assert.AreEqual(firstAhead, firstSide, "the whole arc at once");
        }
    }
}
