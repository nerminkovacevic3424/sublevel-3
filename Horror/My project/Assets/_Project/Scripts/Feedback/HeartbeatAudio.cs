using System;
using HorrorGame.Combat;
using HorrorGame.Fear;
using HorrorGame.Player;
using UnityEngine;

namespace HorrorGame.Feedback
{
    /// <summary>
    /// A heartbeat that becomes audible as health drops (or fear peaks) and speeds up
    /// towards the configured maximum BPM. Each beat raises Beat, which the damage
    /// feedback uses to pulse the red screen edges in time.
    /// </summary>
    public class HeartbeatAudio : MonoBehaviour
    {
        [SerializeField] private VitalsSettings settings;
        [SerializeField] private Health health;
        [Tooltip("Optional: high fear also makes the heart pound.")]
        [SerializeField] private PlayerFear fear;
        [SerializeField] private AudioSource audioSource;

        /// <summary>A beat played, with its 0-1 intensity.</summary>
        public event Action<float> Beat;

        /// <summary>0 = calm (silent), 1 = near death.</summary>
        public float Intensity { get; private set; }

        private float timer;

        private void Update()
        {
            Intensity = ComputeIntensity();
            if (Intensity <= 0f)
            {
                timer = 0f; // the first beat plays as soon as it is needed
                return;
            }

            timer -= Time.deltaTime;
            if (timer > 0f) return;

            float bpm = Mathf.Lerp(settings.heartbeatBpm.x, settings.heartbeatBpm.y, Intensity);
            timer = 60f / Mathf.Max(bpm, 1f);

            if (audioSource != null && settings.heartbeatClip != null)
                audioSource.PlayOneShot(settings.heartbeatClip, settings.heartbeatMaxVolume * Mathf.Lerp(0.35f, 1f, Intensity));
            Beat?.Invoke(Intensity);
        }

        private float ComputeIntensity()
        {
            if (!health.IsAlive) return 0f;
            float fromHealth = Mathf.InverseLerp(settings.heartbeatBelowHealth, 0f, health.Normalized);
            float fromFear = fear != null ? Mathf.InverseLerp(settings.heartbeatAboveFear, 1f, fear.Normalized) * 0.7f : 0f;
            return Mathf.Max(fromHealth, fromFear);
        }
    }
}
