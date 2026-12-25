using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HorrorGame.Core
{
    /// <summary>
    /// The three graphics presets. Global parts (render scale, shadow distance, v-sync, window
    /// mode) are set here; per-camera parts (shadows on/off, anti-aliasing) by CameraQualityApplier.
    /// In the editor the render pipeline asset is put back when Play mode stops, so testing
    /// a preset never changes the project.
    /// </summary>
    [NoAutoStaticsCleanup] // reset by hand below
    public static class GraphicsQuality
    {
        public const int Low = 0, Medium = 1, High = 2;
        public static readonly string[] Names = { "Low", "Medium", "High" };

        /// <summary>Always full resolution: a smaller picture stretched to the screen looks blurry.</summary>
        private const float RenderScale = 1f;
        private static readonly float[] ShadowDistance = { 0f, 18f, 30f };

        private static UniversalRenderPipelineAsset urp;
        private static bool captured;
        private static float originalScale, originalShadowDistance;
        private static int originalVSync;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            urp = null;
            captured = false;
            Application.quitting -= Restore; // domain reload is off: never subscribe twice
            Application.quitting += Restore;
        }

        public static bool Shadows(int quality) => quality > Low;

        /// <summary>SMAA on every preset (finer steps on the higher ones). The faster FXAA smears textures.</summary>
        public static AntialiasingMode AntiAliasing(int quality) => AntialiasingMode.SubpixelMorphologicalAntiAliasing;

        public static AntialiasingQuality AntiAliasingQuality(int quality) =>
            quality <= Low ? AntialiasingQuality.Low : quality == Medium ? AntialiasingQuality.Medium : AntialiasingQuality.High;

        public static void Apply(int quality, bool vSync, bool fullscreen)
        {
            quality = Mathf.Clamp(quality, Low, High);
            urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (!captured)
            {
                captured = true;
                originalVSync = QualitySettings.vSyncCount;
                if (urp != null)
                {
                    originalScale = urp.renderScale;
                    originalShadowDistance = urp.shadowDistance;
                }
            }

            if (urp != null)
            {
                urp.renderScale = RenderScale;
                urp.shadowDistance = Mathf.Max(ShadowDistance[quality], 0.1f);
            }

            QualitySettings.vSyncCount = vSync ? 1 : 0;
            Application.targetFrameRate = -1; // v-sync off = uncapped

            if (!Application.isEditor)
                Screen.fullScreenMode = fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
        }

        /// <summary>Editor only matters: puts the shared assets back as they were.</summary>
        private static void Restore()
        {
            if (!captured) return;
            captured = false;
            QualitySettings.vSyncCount = originalVSync;
            if (urp == null) return;
            urp.renderScale = originalScale;
            urp.shadowDistance = originalShadowDistance;
        }
    }
}
