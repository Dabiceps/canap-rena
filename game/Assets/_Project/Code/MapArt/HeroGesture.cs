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
        /// <summary>The clip steps by itself: how far it expects the body to go during the blow (m, the same curve as the lunge of the game). Below zero: it does not, HeroSteps does.</summary>
        public readonly float Lunge, LungeFrom;
        /// <summary>The way back to the guard when no other blow follows.</summary>
        public readonly HeroGesture End;
        public bool OwnFeet => Lunge >= 0f;

        HeroGesture(string name, float startup, float blow, float length, float hold, float lunge = -1f, HeroGesture end = null, float lungeFrom = 0f)
        {
            Lunge = lunge; LungeFrom = lungeFrom; End = end;
            Name = name; State = Animator.StringToHash(name); Startup = startup; Blow = blow; Length = length; Hold = hold;
        }

        public static readonly HeroGesture
            Thrust = new HeroGesture("Lance", 0.1333f, 0.2167f, 0.5167f, 0.40f, 1f, null, 0.0667f),
            Heavy = new HeroGesture("Lourde", 0.30f, 0.45f, 0.90f, 0.76f),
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

        /// <summary>The chains, made by blender/v7 (melee-temps-v7.md): each blow ends where the next begins, and has its own way back.</summary>
        static readonly HeroGesture[]
            Cuts = { Cut("Frappe", "Frappe-fin", 0.4f), Cut("Frappe-b", "Frappe-b-fin", 0.4f), Cut("Frappe-c", "Frappe-c-fin", 0.9f) },
            Stabs = { Stab("Dague-ouvre", "Dague-ouvre-fin", 0.3f), Stab("Dague-a", "Dague-fin-a", 0.3f), Stab("Dague-b", "Dague-fin-b", 0.3f), Stab("Dague-c", "Dague-c-fin", 0.3f), Stab("Dague-d", "Dague-d-fin", 0.8f) };

        static HeroGesture Cut(string name, string end, float lunge) => new HeroGesture(name, 0.05f, 0.15f, 0.3667f, 0.3667f, lunge, new HeroGesture(end, 0f, 0f, 0.20f, 0.14f, 0f));
        static HeroGesture Stab(string name, string end, float lunge) => new HeroGesture(name, 0.05f, 0.1167f, 0.2167f, 0.2167f, lunge, new HeroGesture(end, 0f, 0f, 0.20f, 0.14f, 0f));

        /// <summary>What is left of the lunge the clip expects, at this time of it (m).</summary>
        public float LungeLeft(float time)
        {
            if (Lunge <= 0f) return 0f;
            float left = 1f - Mathf.Clamp01((time - LungeFrom) / (Blow - LungeFrom));
            return Lunge * left * left;
        }

        /// <summary>The bow: the clip is fully drawn at this time, from the end of the startup (the charge of the simulation drives it).</summary>
        public const float FullDraw = 0.80f;

        /// <summary>The gesture of a weapon model (see WeaponModels).</summary>
        public static HeroGesture Of(string model, int rank = 0)
        {
            switch (model)
            {
                case WeaponModels.Spear: return Thrust;
                case WeaponModels.Heavy: return Heavy;
                case WeaponModels.Dagger: return Stabs[rank % Stabs.Length];
                case WeaponModels.Bow: return Bow;
                case WeaponModels.Crossbow: return Crossbow;
                case WeaponModels.Disc: return Throw;
                default: return Cuts[rank % Cuts.Length];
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
