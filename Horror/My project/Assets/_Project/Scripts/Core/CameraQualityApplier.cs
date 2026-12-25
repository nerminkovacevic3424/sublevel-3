using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace HorrorGame.Core
{
    /// <summary>
    /// Applies the graphics preset to one camera: shadows on/off and the anti-aliasing mode.
    /// Put it on every camera that renders the game (player camera, main menu camera).
    /// Only runs when a setting changes.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraQualityApplier : MonoBehaviour
    {
        private UniversalAdditionalCameraData data;

        private void Awake() => data = GetComponent<Camera>().GetUniversalAdditionalCameraData();

        private void OnEnable()
        {
            GameSettings.Changed += Apply;
            Apply();
        }

        private void OnDisable() => GameSettings.Changed -= Apply;

        private void Apply()
        {
            if (data == null) return;
            int q = GameSettings.Quality;
            data.renderShadows = GraphicsQuality.Shadows(q);
            data.antialiasing = GraphicsQuality.AntiAliasing(q);
            data.antialiasingQuality = GraphicsQuality.AntiAliasingQuality(q);
        }
    }
}
