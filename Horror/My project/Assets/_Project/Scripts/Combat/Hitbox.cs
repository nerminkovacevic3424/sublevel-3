using UnityEngine;

namespace HorrorGame.Combat
{
    /// <summary>
    /// Put on a body part's collider to forward hits to the Health above it, scaled by a
    /// multiplier: head 2.5 = headshots do 2.5x damage. Weapons find this first because it
    /// is on the collider they hit.
    /// </summary>
    public class Hitbox : MonoBehaviour, IDamageable
    {
        [SerializeField] private float damageMultiplier = 1f;

        private Health health;

        public bool IsAlive => health != null && health.IsAlive;
        public bool Bleeds => health == null || health.Bleeds;

        private void Awake()
        {
            health = GetComponentInParent<Health>();
            if (health == null) Debug.LogWarning($"{name}: Hitbox has no Health above it.", this);
        }

        public void TakeDamage(DamageInfo info)
        {
            if (health == null) return;
            info.Amount *= damageMultiplier;
            health.TakeDamage(info);
        }
    }
}
