using HorrorGame.Combat;
using UnityEngine;

namespace HorrorGame.Player
{
    /// <summary>
    /// Hurts the player for hard landings. Damage grows with the square of how far the
    /// landing speed is past the safe limit, reaching a kill at the fatal speed.
    /// </summary>
    public class FallDamage : MonoBehaviour
    {
        [SerializeField] private VitalsSettings settings;
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private Health health;

        private void OnEnable() => motor.Landed += OnLanded;
        private void OnDisable() => motor.Landed -= OnLanded;

        private void OnLanded(float impactSpeed)
        {
            if (impactSpeed <= settings.safeFallSpeed) return;

            float t = Mathf.InverseLerp(settings.safeFallSpeed, settings.fatalFallSpeed, impactSpeed);
            float damage = health.Max * t * t;
            if (damage < 1f) return;

            health.TakeDamage(new DamageInfo(damage, transform.position, Vector3.up, Vector3.down, 0f, null));
        }
    }
}
