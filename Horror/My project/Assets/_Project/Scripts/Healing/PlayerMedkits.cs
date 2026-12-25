using System;
using HorrorGame.Combat;
using HorrorGame.Player;
using HorrorGame.Weapons;
using UnityEngine;

namespace HorrorGame.Healing
{
    /// <summary>
    /// Carries medkits and uses one with H. Using takes a moment: the weapon lowers, a medkit
    /// rises into view, and only when the timer completes is the kit spent and health restored.
    /// Sprinting or firing cancels without using the kit. Can't be used at full health.
    /// </summary>
    public class PlayerMedkits : MonoBehaviour
    {
        [SerializeField] private VitalsSettings settings;
        [SerializeField] private PlayerInputHandler input;
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private Health health;
        [SerializeField] private WeaponController weapons;
        [SerializeField] private AudioSource audioSource;
        [Tooltip("Optional medkit view model, shown while healing.")]
        [SerializeField] private Transform medkitModel;

        /// <summary>Medkit count changed.</summary>
        public event Action<int> CountChanged;
        /// <summary>Use started (true) or ended / cancelled (false).</summary>
        public event Action<bool> UsingChanged;

        public int Count { get; private set; }
        public int Max => settings.maxMedkits;
        public bool IsUsing { get; private set; }
        /// <summary>0-1 progress of the current use.</summary>
        public float UseProgress { get; private set; }

        private Vector3 modelRestPosition;

        private void Awake()
        {
            Count = Mathf.Clamp(settings.startMedkits, 0, settings.maxMedkits);
            if (medkitModel != null)
            {
                modelRestPosition = medkitModel.localPosition;
                medkitModel.gameObject.SetActive(false);
            }
        }

        private void Start() => CountChanged?.Invoke(Count);

        private void OnEnable() => input.HealPressed += TryUse;
        private void OnDisable()
        {
            input.HealPressed -= TryUse;
            if (IsUsing) Cancel();
        }

        /// <summary>Adds medkits up to the carry limit. Returns how many were taken.</summary>
        public int Add(int amount)
        {
            int added = Mathf.Clamp(amount, 0, settings.maxMedkits - Count);
            if (added <= 0) return 0;
            Count += added;
            CountChanged?.Invoke(Count);
            return added;
        }

        /// <summary>Sets the count directly (checkpoint restore).</summary>
        public void SetCount(int count)
        {
            Count = Mathf.Clamp(count, 0, settings.maxMedkits);
            CountChanged?.Invoke(Count);
        }

        public void TryUse()
        {
            if (IsUsing || Count <= 0 || !health.IsAlive || health.IsFull || motor.IsSprinting) return;

            IsUsing = true;
            UseProgress = 0f;
            weapons.SetBlocked(true);
            if (medkitModel != null) medkitModel.gameObject.SetActive(true);
            if (settings.medkitUseClip != null && audioSource != null) audioSource.PlayOneShot(settings.medkitUseClip);
            UsingChanged?.Invoke(true);
        }

        /// <summary>Stops healing without spending the kit.</summary>
        public void Cancel()
        {
            if (!IsUsing) return;
            if (audioSource != null) audioSource.Stop();
            End();
        }

        private void Update()
        {
            if (!IsUsing) return;

            if (!health.IsAlive ||
                (settings.cancelOnSprintOrFire && (motor.IsSprinting || input.FirePressedThisFrame)))
            {
                Cancel();
                return;
            }

            UseProgress += Time.deltaTime / Mathf.Max(settings.medkitUseTime, 0.05f);
            AnimateModel(UseProgress);

            if (UseProgress >= 1f)
            {
                Count--;
                health.Heal(settings.medkitHealAmount);
                CountChanged?.Invoke(Count);
                End();
            }
        }

        private void End()
        {
            IsUsing = false;
            UseProgress = 0f;
            if (medkitModel != null) medkitModel.gameObject.SetActive(false);
            if (health.IsAlive) weapons.SetBlocked(false);
            UsingChanged?.Invoke(false);
        }

        /// <summary>Raise into view, small shake while applying, lower at the end.</summary>
        private void AnimateModel(float t)
        {
            if (medkitModel == null) return;
            float raise = Mathf.Clamp01(Mathf.Min(t / 0.2f, (1f - t) / 0.15f));
            float jiggle = Mathf.Sin(t * 40f) * 0.004f * raise;
            medkitModel.localPosition = modelRestPosition + new Vector3(jiggle, -0.3f * (1f - raise * raise), 0f);
        }
    }
}
