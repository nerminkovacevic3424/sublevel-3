using UnityEngine;
using UnityEngine.Rendering;

namespace HorrorGame.Environment
{
    /// <summary>
    /// Applies an AtmosphereSettings asset to the scene's lighting and fog. Runs in
    /// the Editor too, so you see the result without pressing Play. Re-applies when
    /// this component is changed; after editing the asset, click the component's
    /// ⋮ menu > "Apply Atmosphere".
    /// </summary>
    [ExecuteAlways]
    public class AtmosphereController : MonoBehaviour
    {
        [SerializeField] private AtmosphereSettings settings;

        private void OnEnable() => Apply();

#if UNITY_EDITOR
        private void OnValidate() => Apply();
#endif

        [ContextMenu("Apply Atmosphere")]
        public void Apply()
        {
            if (settings == null) return;

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = settings.ambientColor;
            RenderSettings.reflectionIntensity = settings.reflectionIntensity;

            RenderSettings.fog = settings.fogEnabled;
            RenderSettings.fogMode = settings.fogMode;
            RenderSettings.fogColor = settings.fogColor;
            RenderSettings.fogDensity = settings.fogDensity;
            RenderSettings.fogStartDistance = settings.linearFogStart;
            RenderSettings.fogEndDistance = settings.linearFogEnd;
        }

        /// <summary>Swap to another area's atmosphere at runtime (used by audio/area zones later).</summary>
        public void SetSettings(AtmosphereSettings newSettings)
        {
            settings = newSettings;
            Apply();
        }
    }
}
