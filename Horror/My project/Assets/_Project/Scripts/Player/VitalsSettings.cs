using UnityEngine;

namespace HorrorGame.Player
{
    /// <summary>
    /// Player health, medkits, fall damage, damage feedback and death tuning.
    /// Create via Assets > Create > Horror > Vitals Settings.
    /// </summary>
    [CreateAssetMenu(fileName = "VitalsSettings", menuName = "Horror/Vitals Settings")]
    public class VitalsSettings : ScriptableObject
    {
        [Header("Medkits")]
        public float medkitHealAmount = 40f;
        [Tooltip("Seconds from pressing H until the health is restored (weapon lowered meanwhile).")]
        public float medkitUseTime = 2f;
        public int startMedkits = 1;
        public int maxMedkits = 3;
        [Tooltip("Sprinting or pressing fire cancels the medkit (it isn't used up).")]
        public bool cancelOnSprintOrFire = true;

        [Header("Fall damage (landing speed in m/s)")]
        [Tooltip("Landing slower than this does no damage (a 1.5 m drop lands at ~7.7 m/s).")]
        public float safeFallSpeed = 10f;
        [Tooltip("Landing at this speed or faster kills.")]
        public float fatalFallSpeed = 22f;

        [Header("Damage feedback")]
        [Tooltip("Red edge opacity added per point of damage.")]
        public float hitFlashPerDamage = 0.035f;
        [Range(0f, 1f)] public float hitFlashMax = 0.85f;
        [Tooltip("How fast the red flash fades (opacity per second).")]
        public float hitFlashFade = 1.4f;
        [Tooltip("Camera shake added per point of damage (0-1 trauma).")]
        public float shakePerDamage = 0.025f;
        [Tooltip("Fear added per point of damage.")]
        public float fearPerDamage = 0.5f;

        [Header("Low health")]
        [Tooltip("Below this fraction of health the screen desaturates and the edges pulse red.")]
        [Range(0f, 1f)] public float lowHealthThreshold = 0.35f;
        [Range(0f, 1f)] public float lowHealthEdgeAlpha = 0.35f;

        [Header("Heartbeat")]
        [Tooltip("The heartbeat becomes audible below this fraction of health.")]
        [Range(0f, 1f)] public float heartbeatBelowHealth = 0.6f;
        [Tooltip("Beats per minute when the heartbeat starts, and near death.")]
        public Vector2 heartbeatBpm = new Vector2(70f, 150f);
        [Range(0f, 1f)] public float heartbeatMaxVolume = 0.9f;
        [Tooltip("Fear above this (0-1) also makes the heart pound.")]
        [Range(0f, 1f)] public float heartbeatAboveFear = 0.7f;

        [Header("Death")]
        [Tooltip("Seconds after dying before the screen fades to black.")]
        public float deathFadeDelay = 1.2f;
        public float deathFadeDuration = 1.5f;

        [Header("Audio")]
        public AudioClip[] hurtClips;
        public AudioClip deathClip;
        public AudioClip medkitUseClip;
        public AudioClip heartbeatClip;
        [Range(0f, 1f)] public float hurtVolume = 0.8f;
    }
}
