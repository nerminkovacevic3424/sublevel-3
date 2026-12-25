using UnityEngine;

namespace HorrorGame.Environment
{
    /// <summary>
    /// Scene-wide ambient light and fog for an area of the facility.
    /// Create via Assets > Create > Horror > Atmosphere Settings. You can make one
    /// per area (e.g. "Labs", "Flooded Tunnels") and swap them later.
    /// </summary>
    [CreateAssetMenu(fileName = "AtmosphereSettings", menuName = "Horror/Atmosphere Settings")]
    public class AtmosphereSettings : ScriptableObject
    {
        [Header("Ambient light")]
        [Tooltip("Near-black so unlit areas are genuinely dark.")]
        public Color ambientColor = new Color(0.018f, 0.02f, 0.024f);
        [Range(0f, 1f)] public float reflectionIntensity = 0.15f;

        [Header("Fog")]
        public bool fogEnabled = true;
        public FogMode fogMode = FogMode.ExponentialSquared;
        [Tooltip("Dark blue-grey that swallows distant corridors.")]
        public Color fogColor = new Color(0.02f, 0.025f, 0.03f);
        [Range(0f, 0.3f)] public float fogDensity = 0.07f;
        [Tooltip("Only used by Linear fog.")]
        public float linearFogStart = 2f;
        public float linearFogEnd = 25f;
    }
}
