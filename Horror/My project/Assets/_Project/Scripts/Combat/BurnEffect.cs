using UnityEngine;

namespace HorrorGame.Combat
{
    /// <summary>
    /// Damage over time (set on fire by a flare). Added at runtime to the Health it burns;
    /// igniting again refreshes the duration and keeps the stronger burn. Removes itself
    /// when it ends or the target dies. Ticks on a timer, not every frame.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class BurnEffect : MonoBehaviour
    {
        private const float TickInterval = 0.5f;

        private Health health;
        private float damagePerSecond;
        private float remaining;
        private float tickTimer;
        private GameObject source;

        /// <summary>Sets the target on fire (adds the component if needed).</summary>
        public static void Ignite(Health target, float damagePerSecond, float duration, GameObject source)
        {
            if (target == null || !target.IsAlive || damagePerSecond <= 0f || duration <= 0f) return;
            BurnEffect burn = target.GetComponent<BurnEffect>();
            if (burn == null) burn = target.gameObject.AddComponent<BurnEffect>();
            burn.damagePerSecond = Mathf.Max(burn.damagePerSecond, damagePerSecond);
            burn.remaining = Mathf.Max(burn.remaining, duration);
            burn.source = source;
        }

        public bool IsBurning => remaining > 0f;

        private void Awake()
        {
            health = GetComponent<Health>();
            tickTimer = TickInterval;
        }

        private void Update()
        {
            if (health == null || !health.IsAlive || remaining <= 0f)
            {
                Destroy(this);
                return;
            }

            float dt = Time.deltaTime;
            remaining -= dt;
            tickTimer -= dt;
            if (tickTimer > 0f) return;
            tickTimer += TickInterval;

            Vector3 centre = transform.position + Vector3.up;
            health.TakeDamage(new DamageInfo(damagePerSecond * TickInterval, centre, Vector3.up, -transform.forward, 0f, source));
        }
    }
}
