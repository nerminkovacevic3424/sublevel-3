using UnityEngine;

namespace HorrorGame.Core
{
    /// <summary>The numbers are saved: never renumber. 0 is what a save from before phase 25 says.</summary>
    public enum DifficultyLevel { Normal = 0, Easy = 1, Nightmare = 2 }

    /// <summary>How hard this run is: chosen at New Game, kept in the save.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Difficulty
    {
        public static DifficultyLevel Level { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Level = DifficultyLevel.Normal;

        public static void Set(DifficultyLevel level) => Level = level;
        public static void Set(int saved) => Level = saved >= 0 && saved <= 2 ? (DifficultyLevel)saved : DifficultyLevel.Normal;

        private static float Pick(float easy, float normal, float nightmare) =>
            Level == DifficultyLevel.Easy ? easy : Level == DifficultyLevel.Nightmare ? nightmare : normal;

        /// <summary>Multiplies what monsters do to the player.</summary>
        public static float Damage => Pick(0.7f, 1f, 1.45f);
        /// <summary>Chance that the hunter looks inside the locker you are in, when he checks it.</summary>
        public static float FindChance => Pick(0.15f, 0.3f, 0.5f);

        /// <summary>Rounds left in a box that was packed with this many. Never none.</summary>
        public static int Ammo(int packed) => packed <= 0 ? 0 : Mathf.Max(1, Mathf.RoundToInt(packed * Pick(0.85f, 0.5f, 0.34f)));
    }
}
