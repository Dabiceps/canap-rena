using UnityEngine;

namespace CanapRena.MapArt
{
    /// <summary>
    /// One clip of a weapon (or the parry, the pose of the winner): the ends of its startup and of its blow, its length and when it starts
    /// to hand over to the guard, in seconds of the clip. HeroMotion stretches the three phases on those of the simulation.
    /// </summary>
    sealed class HeroGesture
    {
        public readonly string Name;
        public readonly int State;
        public readonly float Startup, Blow, Length, Hold;

        HeroGesture(string name, float startup, float blow, float length, float hold)
        {
            Name = name; State = Animator.StringToHash(name); Startup = startup; Blow = blow; Length = length; Hold = hold;
        }

        public static readonly HeroGesture
            Swing = new HeroGesture("Frappe", 0.06f, 0.16f, 0.36f, 0.29f),
            Thrust = new HeroGesture("Lance", 0.15f, 0.25f, 0.55f, 0.42f),
            Heavy = new HeroGesture("Lourde", 0.30f, 0.45f, 0.90f, 0.76f),
            /// <summary>The dagger, from one side to the other: the big gesture that opens, then A and B as long as it goes on, engaged to the end; then the way back.</summary>
            Stab = new HeroGesture("Dague-ouvre", 0.05f, 0.1167f, 0.2167f, 0.2167f),
            StabA = new HeroGesture("Dague-a", 0.05f, 0.1167f, 0.2167f, 0.2167f),
            StabB = new HeroGesture("Dague-b", 0.05f, 0.1167f, 0.2167f, 0.2167f),
            StabEndA = new HeroGesture("Dague-fin-a", 0f, 0f, 0.20f, 0.14f),
            StabEndB = new HeroGesture("Dague-fin-b", 0f, 0f, 0.20f, 0.14f),
            Bow = new HeroGesture("Arc", 0.10f, 0.8667f, 1.15f, 1.0f),
            Crossbow = new HeroGesture("Arbalete", 0.0833f, 0.15f, 0.2667f, 0.22f),
            Reload = new HeroGesture("Recharge", 0f, 0f, 1.25f, 1.12f),
            Throw = new HeroGesture("Disque", 0.1167f, 0.1367f, 0.45f, 0.30f),
            Catch = new HeroGesture("Rattrape", 0.15f, 0.15f, 0.40f, 0.26f),
            /// <summary>Startup = the window, Length = the open guard after a parry that caught nothing.</summary>
            Parry = new HeroGesture("Parade", 0.20f, 0.20f, 0.45f, 0.38f),
            /// <summary>The blow was parried: the weapon flies back with the arm, a step to stay up.</summary>
            Parried = new HeroGesture("Paree", 0f, 0f, 0.52f, 0.34f),
            /// <summary>The parry caught a blow: the shock goes into the arms, then they push back.</summary>
            Counter = new HeroGesture("Contre", 0f, 0f, 0.34f, 0.18f),
            /// <summary>Held until the winner moves.</summary>
            Victory = new HeroGesture("Victoire", 0f, 0f, 1.6f, 1.6f);

        /// <summary>The bow: the clip is fully drawn at this time, from the end of the startup (the charge of the simulation drives it).</summary>
        public const float FullDraw = 0.80f;

        /// <summary>The gesture of a weapon model (see WeaponModels).</summary>
        public static HeroGesture Of(string model)
        {
            switch (model)
            {
                case WeaponModels.Spear: return Thrust;
                case WeaponModels.Heavy: return Heavy;
                case WeaponModels.Dagger: return Stab;
                case WeaponModels.Bow: return Bow;
                case WeaponModels.Crossbow: return Crossbow;
                case WeaponModels.Disc: return Throw;
                default: return Swing;
            }
        }
    }

    /// <summary>The guard and the run of a weapon: names of the states made by ProjectSetupHero ("Garde-lance", "Course-lance"...).</summary>
    public static class HeroStance
    {
        public const string Guard = "Garde", Run = "Course";
        public static readonly string[] Models = { WeaponModels.Light, WeaponModels.Heavy, WeaponModels.Dagger, WeaponModels.Spear, WeaponModels.Bow, WeaponModels.Crossbow, WeaponModels.Disc };
        static readonly string[] Files = { "legere", "lourde", "dague", "lance", "arc", "arbalete", "disque" };

        /// <summary>The name of a weapon in the files of the clips.</summary>
        public static string FileOf(string model) => Files[Mathf.Max(0, System.Array.IndexOf(Models, model))];
        public static string GuardOf(string model) => Guard + "-" + FileOf(model);
        public static string RunOf(string model) => Run + "-" + FileOf(model);
        /// <summary>Held with both hands: at rest, running and striking, the left hand stays on it.</summary>
        public static bool BothHands(string model) => model == WeaponModels.Heavy || model == WeaponModels.Spear || model == WeaponModels.Bow || model == WeaponModels.Crossbow;
    }
}
