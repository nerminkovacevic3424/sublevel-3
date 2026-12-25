using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace HorrorGame.Fear
{
    /// <summary>
    /// Raises the player's fear while they are near it: enemies (Phase 4), corpses, the
    /// unexplained. Strength falls off linearly to zero at the radius. Every active source
    /// registers itself in a static list, so the player never has to search the scene.
    /// </summary>
    [NoAutoStaticsCleanup] // statics are reset by hand (RuntimeInitializeOnLoadMethod)
    public class FearSource : MonoBehaviour
    {
        private static readonly List<FearSource> active = new List<FearSource>();
        public static IReadOnlyList<FearSource> Active => active;

        [SerializeField] private float radius = 8f;
        [Tooltip("Fear per second when standing right next to it.")]
        [SerializeField] private float fearPerSecond = 12f;
        [Tooltip("Only counts if nothing solid is between it and the player.")]
        [SerializeField] private bool requireLineOfSight = false;

        public float Radius => radius;
        public float FearPerSecond { get => fearPerSecond; set => fearPerSecond = value; }
        public bool RequireLineOfSight => requireLineOfSight;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => active.Clear();

        private void OnEnable() => active.Add(this);
        private void OnDisable() => active.Remove(this);

        /// <summary>Fear per second this source applies at a position (ignoring line of sight).</summary>
        public float FearAt(Vector3 position)
        {
            float distance = Vector3.Distance(transform.position, position);
            if (distance >= radius) return 0f;
            return fearPerSecond * (1f - distance / radius);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.6f, 0.1f, 0.8f, 0.6f);
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}
