using HorrorGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace HorrorGame.UI
{
    /// <summary>
    /// Frames per second and frame time, averaged and redrawn twice a second (so the text is
    /// rebuilt rarely). Shown when Settings > Show FPS is on.
    /// </summary>
    public class FpsCounterUI : MonoBehaviour
    {
        [SerializeField] private Text label;
        [SerializeField] private float interval = 0.5f;

        private int frames;
        private float elapsed;

        private void Awake()
        {
            GameSettings.Changed += Refresh;
            Refresh();
        }

        private void OnDestroy() => GameSettings.Changed -= Refresh;

        private void Refresh()
        {
            if (label != null) label.enabled = GameSettings.ShowFps;
            enabled = GameSettings.ShowFps && label != null; // no Update at all while hidden
            frames = 0;
            elapsed = 0f;
        }

        private void Update()
        {
            frames++;
            elapsed += Time.unscaledDeltaTime;
            if (elapsed < interval) return;
            float fps = frames / elapsed;
            label.text = Mathf.RoundToInt(fps) + " FPS   " + (1000f / Mathf.Max(fps, 0.01f)).ToString("0.0") + " ms";
            frames = 0;
            elapsed = 0f;
        }
    }
}
