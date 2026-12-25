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
        [Tooltip("Very dark, but enough to read room shapes without the flashlight.")]
        public Color ambientColor = new Color(0.07f, 0.075f, 0.085f);
        [Range(0f, 1f)] public float reflectionIntensity = 0.3f;

        [Header("Fog")]
        public bool fogEnabled = true;
        public FogMode fogMode = FogMode.ExponentialSquared;
        [Tooltip("Dark blue-grey that swallows distant corridors.")]
        public Color fogColor = new Color(0.035f, 0.04f, 0.045f);
        [Range(0f, 0.3f)] public float fogDensity = 0.035f;
        [Tooltip("Only used by Linear fog.")]
        public float linearFogStart = 2f;
        public float linearFogEnd = 25f;
    }
}
