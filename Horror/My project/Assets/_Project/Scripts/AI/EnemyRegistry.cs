using System.Collections.Generic;
using UnityEngine;

namespace HorrorGame.AI
{
    /// <summary>
    /// Every enabled enemy, so systems such as the music director can ask "is anything hunting
    /// me?" without searching the scene. EnemyBrain adds and removes itself.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class EnemyRegistry
    {
        private static readonly List<EnemyBrain> enemies = new List<EnemyBrain>();

        public static IReadOnlyList<EnemyBrain> All => enemies;

        public static void Add(EnemyBrain brain)
        {
            if (brain != null && !enemies.Contains(brain)) enemies.Add(brain);
        }

        public static void Remove(EnemyBrain brain) => enemies.Remove(brain);

        // Domain reload is off: start every play session with an empty list.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => enemies.Clear();
    }
}
