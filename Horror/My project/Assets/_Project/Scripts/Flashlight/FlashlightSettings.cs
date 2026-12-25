using UnityEngine;

namespace HorrorGame.Lighting
{
    /// <summary>
    /// Flashlight beam, battery and flicker stats.
    /// Create via Assets > Create > Horror > Flashlight Settings.
    /// </summary>
    [CreateAssetMenu(fileName = "FlashlightSettings", menuName = "Horror/Flashlight Settings")]
    public class FlashlightSettings : ScriptableObject
    {
        [Header("Beam")]
        [Tooltip("Light falls off with distance squared, so this needs to be high to reach the floor ahead.")]
        public float intensity = 40f;
        public float range = 25f;
        [Range(1f, 179f)] public float outerSpotAngle = 55f;
        [Range(0f, 179f)] public float innerSpotAngle = 22f;
        public Color color = new Color(1f, 0.93f, 0.8f);

        [Header("Battery")]
        public float maxCharge = 100f;
        [Tooltip("Charge at the start of the game.")]
        public float startCharge = 60f;
        [Tooltip("Charge used per second while on. 100 / 0.55 ≈ 3 minutes of light.")]
        public float drainPerSecond = 0.55f;
        [Tooltip("Below this fraction the beam also dims (0-1).")]
        [Range(0f, 1f)] public float dimBelow = 0.35f;
        [Tooltip("Brightness multiplier when the battery is almost empty.")]
        [Range(0f, 1f)] public float minBrightness = 0.45f;

        [Header("Flicker (below threshold)")]
        [Tooltip("Flicker starts below this battery fraction (0.2 = 20%).")]
        [Range(0f, 1f)] public float flickerThreshold = 0.2f;
        [Tooltip("Seconds between flicker changes (random in this range).")]
        public Vector2 flickerInterval = new Vector2(0.03f, 0.25f);
        [Tooltip("How much intensity wobbles at the worst point (0-1).")]
        [Range(0f, 1f)] public float flickerStrength = 0.6f;
        [Tooltip("Chance per flicker change of a near-blackout at an empty battery.")]
        [Range(0f, 1f)] public float blackoutChance = 0.25f;

        [Header("Audio")]
        public AudioClip toggleOnClip;
        public AudioClip toggleOffClip;
        [Tooltip("Played when trying to turn on with a dead battery.")]
        public AudioClip emptyClickClip;
        [Tooltip("Played when the battery dies while the light is on.")]
        public AudioClip batteryDeadClip;
        [Range(0f, 1f)] public float clickVolume = 0.6f;
    }
}
