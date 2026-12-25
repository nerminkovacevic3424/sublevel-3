using System;
using UnityEngine;
using UnityEngine.Events;

namespace HorrorGame.Combat
{
    /// <summary>
    /// Hit points for anything that can be hurt: the player and (Phase 4) enemies.
    /// Health never regenerates by itself; only Heal() restores it (medkits).
    /// Other scripts react through the C# events; UI can hook the UnityEvent in the Inspector.
    /// </summary>
    public class Health : MonoBehaviour, IDamageable
    {
        [SerializeField] private float maxHealth = 100f;
        [Tooltip("Health at start. 0 or less = full.")]
        [SerializeField] private float startHealth = 0f;
        [Tooltip("Shots spray blood (player and creatures) instead of surface effects.")]
        [SerializeField] private bool bleeds = true;
        [Tooltip("Ignores all damage (testing).")]
        [SerializeField] private bool invulnerable = false;

        [Tooltip("Called with health as 0-1 whenever it changes. Hook a MeterBarUI.SetValue here.")]
        [SerializeField] private UnityEvent<float> onHealthChanged;

        /// <summary>Damage was applied (after the amount was clamped to remaining health).</summary>
        public event Action<DamageInfo> Damaged;
        /// <summary>Health was restored by this amount.</summary>
        public event Action<float> Healed;
        /// <summary>Health reached zero. Raised once.</summary>
        public event Action Died;
        /// <summary>Health changed: current, max.</summary>
        public event Action<float, float> Changed;

        /// <summary>Asked before the last blow lands: true = it is not the end after all (whoever answers has to say why).</summary>
        public Func<DamageInfo, bool> Spare;

        public float Current { get; private set; }
        public float Max => maxHealth;
        public float Normalized => maxHealth > 0f ? Current / maxHealth : 0f;
        public bool IsAlive => Current > 0f;
        public bool IsFull => Current >= maxHealth - 0.01f;
        public bool Bleeds => bleeds;
        public bool Invulnerable { get => invulnerable; set => invulnerable = value; }

        private void Awake()
        {
            Current = startHealth > 0f ? Mathf.Min(startHealth, maxHealth) : maxHealth;
        }

        private void Start() => Notify();

        public void TakeDamage(DamageInfo info)
        {
            if (!IsAlive || invulnerable || info.Amount <= 0f) return;

            info.Amount = Mathf.Min(info.Amount, Current);
            if (info.Amount >= Current && Spare != null && Spare(info)) return;
            Current -= info.Amount;
            Damaged?.Invoke(info);
            Notify();

            if (Current <= 0f)
            {
                Current = 0f;
                Died?.Invoke();
            }
        }

        /// <summary>Restores health. Returns how much was actually restored (0 if dead or full).</summary>
        public float Heal(float amount)
        {
            if (!IsAlive || amount <= 0f) return 0f;
            float applied = Mathf.Min(amount, maxHealth - Current);
            if (applied <= 0f) return 0f;

            Current += applied;
            Healed?.Invoke(applied);
            Notify();
            return applied;
        }

        /// <summary>Sets health directly, e.g. when loading a checkpoint. Values above 0 bring it back to life.</summary>
        public void SetHealth(float value)
        {
            Current = Mathf.Clamp(value, 0f, maxHealth);
            Notify();
        }

        /// <summary>Sets max health and fills up (enemies take their max from EnemyData).</summary>
        public void SetMax(float max)
        {
            maxHealth = Mathf.Max(1f, max);
            Current = maxHealth;
            Notify();
        }

        public void Kill(GameObject source = null)
        {
            if (!IsAlive) return;
            bool wasInvulnerable = invulnerable;
            invulnerable = false;
            TakeDamage(new DamageInfo(Current, transform.position, Vector3.up, Vector3.down, 0f, source));
            invulnerable = wasInvulnerable;
        }

        private void Notify()
        {
            Changed?.Invoke(Current, maxHealth);
            onHealthChanged?.Invoke(Normalized);
        }
    }
}
