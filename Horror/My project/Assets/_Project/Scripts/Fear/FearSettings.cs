using UnityEngine;

namespace HorrorGame.Fear
{
    /// <summary>
    /// Fear / sanity tuning: how darkness, light and threats change fear, and how strongly
    /// high fear distorts the screen, whispers and sways the aim.
    /// Create via Assets > Create > Horror > Fear Settings.
    /// </summary>
    [CreateAssetMenu(fileName = "FearSettings", menuName = "Horror/Fear Settings")]
    public class FearSettings : ScriptableObject
    {
        [Header("Meter")]
        public float maxFear = 100f;
        [Tooltip("Seconds between light checks (raycasts). Fear itself changes smoothly every frame.")]
        public float sampleInterval = 0.2f;
        [Tooltip("Seconds between rescans for scene lights (picks up lights that were added or destroyed).")]
        public float lightRescanInterval = 3f;

        [Header("Light level (0 = pitch black, 1 = well lit)")]
        [Tooltip("Light energy that counts as fully lit. Roughly: a lamp of intensity 4 at 2-3 m.")]
        public float fullyLitLevel = 0.5f;
        [Tooltip("How much the scene's ambient light counts.")]
        public float ambientWeight = 1f;
        [Tooltip("Light level your own flashlight adds when on. Small on purpose: it helps, but doesn't make you safe.")]
        [Range(0f, 1f)] public float flashlightComfort = 0.12f;
        [Tooltip("At or below this light level fear rises at full speed.")]
        [Range(0f, 1f)] public float darkLevel = 0.2f;
        [Tooltip("At or above this light level fear falls.")]
        [Range(0f, 1f)] public float safeLevel = 0.45f;

        [Header("Rates (fear per second)")]
        public float darknessRise = 3.5f;
        [Tooltip("Fall speed in full light. Scales down towards the safe level.")]
        public float lightFall = 10f;
        [Tooltip("Fall speed in dim light that is neither dark nor safe, if no threat is near.")]
        public float dimFall = 0f;

        [Header("Effects (0-1 fear where each starts)")]
        [Range(0f, 1f)] public float distortionStart = 0.45f;
        [Range(0f, 1f)] public float whispersStart = 0.55f;
        [Range(0f, 1f)] public float swayStart = 0.5f;
        [Range(0f, 1f)] public float whisperMaxVolume = 0.55f;
        [Tooltip("Lens distortion wobble speed at high fear.")]
        public float distortionPulseSpeed = 1.3f;
    }
}
