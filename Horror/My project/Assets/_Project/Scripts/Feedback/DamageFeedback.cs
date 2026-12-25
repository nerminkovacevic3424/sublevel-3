using HorrorGame.Combat;
using HorrorGame.Fear;
using HorrorGame.Player;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace HorrorGame.Feedback
{
    /// <summary>
    /// Makes getting hurt felt: a red flash around the screen edges scaled by the damage,
    /// camera shake, a fear spike and a hurt sound. At low health the edges pulse with
    /// the heartbeat and a desaturating volume fades in.
    /// </summary>
    public class DamageFeedback : MonoBehaviour
    {
        [SerializeField] private VitalsSettings settings;
        [SerializeField] private Health health;
        [SerializeField] private PlayerLook look;
        [SerializeField] private PlayerFear fear;
        [SerializeField] private HeartbeatAudio heartbeat;
        [Tooltip("Full-screen image with a red, transparent-centre texture.")]
        [SerializeField] private Image edgeImage;
        [Tooltip("Global volume that desaturates the screen. Weight follows low health.")]
        [SerializeField] private Volume lowHealthVolume;
        [SerializeField] private AudioSource audioSource;

        private float flash;   // 0-1 from recent hits
        private float pulse;   // 0-1, kicked by each heartbeat
        private float lastAlpha = -1f;

        private void Awake()
        {
            SetEdgeAlpha(0f);
            if (lowHealthVolume != null) lowHealthVolume.weight = 0f;
        }

        private void OnEnable()
        {
            health.Damaged += OnDamaged;
            if (heartbeat != null) heartbeat.Beat += OnBeat;
        }

        private void OnDisable()
        {
            health.Damaged -= OnDamaged;
            if (heartbeat != null) heartbeat.Beat -= OnBeat;
        }

        private void OnDamaged(DamageInfo info)
        {
            flash = Mathf.Min(settings.hitFlashMax, flash + info.Amount * settings.hitFlashPerDamage + 0.15f);
            if (look != null) look.AddShake(info.Amount * settings.shakePerDamage + 0.1f);
            if (fear != null) fear.AddFear(info.Amount * settings.fearPerDamage);

            if (audioSource != null && settings.hurtClips != null && settings.hurtClips.Length > 0 && health.IsAlive)
            {
                audioSource.pitch = Random.Range(0.92f, 1.08f);
                audioSource.PlayOneShot(settings.hurtClips[Random.Range(0, settings.hurtClips.Length)], settings.hurtVolume);
            }
        }

        private void OnBeat(float intensity) => pulse = 1f;

        private void Update()
        {
            float dt = Time.deltaTime;
            flash = Mathf.MoveTowards(flash, 0f, settings.hitFlashFade * dt);
            pulse = Mathf.MoveTowards(pulse, 0f, 3f * dt);

            float low = health.IsAlive
                ? Mathf.InverseLerp(settings.lowHealthThreshold, 0f, health.Normalized)
                : 1f;

            float pulseAlpha = settings.lowHealthEdgeAlpha * low * (0.55f + 0.45f * pulse);
            SetEdgeAlpha(Mathf.Max(flash, pulseAlpha));

            if (lowHealthVolume != null && !Mathf.Approximately(lowHealthVolume.weight, low))
                lowHealthVolume.weight = Mathf.MoveTowards(lowHealthVolume.weight, low, dt * 2f);
        }

        private void SetEdgeAlpha(float alpha)
        {
            if (edgeImage == null || Mathf.Abs(alpha - lastAlpha) < 0.002f) return;
            lastAlpha = alpha;
            Color c = edgeImage.color;
            c.a = alpha;
            edgeImage.color = c;
        }
    }
}
