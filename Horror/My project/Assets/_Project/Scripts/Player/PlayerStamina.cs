using UnityEngine;
using UnityEngine.Events;

namespace HorrorGame.Player
{
    /// <summary>
    /// Tracks stamina for sprinting and jumping. When it hits zero the player is
    /// "exhausted" and cannot sprint until stamina refills past a threshold, which
    /// stops the player from stutter-sprinting on an empty bar.
    /// </summary>
    public class PlayerStamina : MonoBehaviour
    {
        [SerializeField] private PlayerSettings settings;

        [Tooltip("Called with stamina as 0-1 whenever it changes. Hook a MeterBarUI.SetValue here.")]
        [SerializeField] private UnityEvent<float> onStaminaChanged;

        public float Current { get; private set; }
        public float Normalized => settings.maxStamina > 0f ? Current / settings.maxStamina : 0f;
        public bool IsExhausted { get; private set; }
        public bool CanSprint => !IsExhausted && Current > 0f;

        private bool isDraining;
        private float regenCooldown;

        private void Awake()
        {
            Current = settings.maxStamina;
        }

        private void Start()
        {
            onStaminaChanged?.Invoke(Normalized); // initialise any UI
        }

        /// <summary>Called by PlayerMotor every frame with whether the player is sprinting.</summary>
        public void SetSprinting(bool sprinting) => isDraining = sprinting;

        /// <summary>Spends a lump of stamina (e.g. a jump). Returns false if there is not enough.</summary>
        public bool TryConsume(float amount)
        {
            if (amount <= 0f) return true;
            if (IsExhausted || Current < amount) return false;

            ChangeStamina(-amount);
            regenCooldown = settings.regenDelay;
            return true;
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            if (isDraining)
            {
                ChangeStamina(-settings.sprintDrainPerSecond * dt);
                regenCooldown = settings.regenDelay;
            }
            else if (regenCooldown > 0f)
            {
                regenCooldown -= dt;
            }
            else if (Current < settings.maxStamina)
            {
                ChangeStamina(settings.regenPerSecond * dt);
            }

            if (Current <= 0f) IsExhausted = true;
            else if (IsExhausted && Current >= settings.exhaustionRecoveryThreshold) IsExhausted = false;
        }

        private void ChangeStamina(float delta)
        {
            float previous = Current;
            Current = Mathf.Clamp(Current + delta, 0f, settings.maxStamina);
            if (!Mathf.Approximately(previous, Current))
                onStaminaChanged?.Invoke(Normalized);
        }
    }
}
