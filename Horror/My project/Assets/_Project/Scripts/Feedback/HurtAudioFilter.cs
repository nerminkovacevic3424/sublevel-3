using HorrorGame.Combat;
using UnityEngine;

namespace HorrorGame.Feedback
{
    /// <summary>
    /// Sits on the camera next to the AudioListener. When the player is badly hurt the whole
    /// mix gets muffled (low-pass), and every hit briefly dulls it more, like a ringing in the
    /// ears. Glides back when healed.
    /// </summary>
    [RequireComponent(typeof(AudioLowPassFilter))]
    public class HurtAudioFilter : MonoBehaviour
    {
        [SerializeField] private Health health;
        [Tooltip("Below this health fraction the muffling starts.")]
        [SerializeField] private float threshold = 0.35f;
        [SerializeField] private float clearCutoff = 22000f;
        [SerializeField] private float hurtCutoff = 1600f;
        [SerializeField] private float hitCutoff = 900f;
        [SerializeField] private float hitRecovery = 0.6f;
        [SerializeField] private float glideSpeed = 3f;

        private AudioLowPassFilter filter;
        private float hitAmount;
        private float baseTarget;

        private void Awake()
        {
            filter = GetComponent<AudioLowPassFilter>();
            filter.cutoffFrequency = clearCutoff;
            if (health == null) health = GetComponentInParent<Health>();
        }

        private void OnEnable()
        {
            if (health == null) return;
            health.Changed += OnChanged;
            health.Damaged += OnDamaged;
            OnChanged(health.Current, health.Max);
        }

        private void OnDisable()
        {
            if (health == null) return;
            health.Changed -= OnChanged;
            health.Damaged -= OnDamaged;
        }

        private void OnChanged(float current, float max)
        {
            float n = max > 0f ? current / max : 1f;
            float k = n >= threshold ? 0f : 1f - n / threshold;
            baseTarget = k;
        }

        private void OnDamaged(DamageInfo info) => hitAmount = 1f;

        private void Update()
        {
            hitAmount = Mathf.MoveTowards(hitAmount, 0f, Time.deltaTime / Mathf.Max(hitRecovery, 0.01f));
            // Work in log space so the glide sounds even.
            float targetLog = Mathf.Lerp(Mathf.Log(clearCutoff), Mathf.Log(hurtCutoff), baseTarget);
            targetLog = Mathf.Lerp(targetLog, Mathf.Log(hitCutoff), hitAmount * 0.7f);
            float currentLog = Mathf.Log(Mathf.Max(filter.cutoffFrequency, 10f));
            if (Mathf.Abs(currentLog - targetLog) < 0.001f) return;
            filter.cutoffFrequency = Mathf.Exp(Mathf.MoveTowards(currentLog, targetLog, glideSpeed * Time.deltaTime * 4f));
        }
    }
}
