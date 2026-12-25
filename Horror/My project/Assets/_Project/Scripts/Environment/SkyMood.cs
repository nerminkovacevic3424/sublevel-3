using UnityEngine;

namespace HorrorGame.Environment
{
    /// <summary>Another hour of the day for as long as it is switched on (the scenes at dawn). Puts everything back afterwards.</summary>
    [ExecuteAlways]
    public class SkyMood : MonoBehaviour
    {
        [SerializeField] private Color sky = new Color(0.62f, 0.5f, 0.45f), ambient = new Color(0.3f, 0.28f, 0.3f);
        [SerializeField] private float fogDensity = 0.022f;

        private Color fogBefore, ambientBefore;
        private float densityBefore;
        private Camera[] cameras;
        private Color[] backgrounds;

        private void OnEnable()
        {
            (fogBefore, ambientBefore, densityBefore) = (RenderSettings.fogColor, RenderSettings.ambientLight, RenderSettings.fogDensity);
            cameras = Camera.allCameras;
            backgrounds = new Color[cameras.Length];
            for (int i = 0; i < cameras.Length; i++) { backgrounds[i] = cameras[i].backgroundColor; cameras[i].backgroundColor = sky; }
            (RenderSettings.fogColor, RenderSettings.ambientLight, RenderSettings.fogDensity) = (sky, ambient, fogDensity);
        }

        private void OnDisable()
        {
            if (cameras == null) return;
            for (int i = 0; i < cameras.Length; i++) if (cameras[i] != null) cameras[i].backgroundColor = backgrounds[i];
            (RenderSettings.fogColor, RenderSettings.ambientLight, RenderSettings.fogDensity) = (fogBefore, ambientBefore, densityBefore);
            cameras = null;
        }
    }
}
