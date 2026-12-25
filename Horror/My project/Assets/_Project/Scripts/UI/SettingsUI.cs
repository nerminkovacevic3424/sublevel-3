using System;
using HorrorGame.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HorrorGame.UI
{
    /// <summary>
    /// Options screen: volume, look sensitivity, field of view, brightness, graphics quality,
    /// v-sync, FPS counter and fullscreen. Changes apply live and are written to PlayerPrefs on
    /// close. Works on a MenuStack (in game, from the pause menu) or on its own (main menu).
    /// Every control is optional, so the screen can show any subset.
    /// </summary>
    public class SettingsUI : MonoBehaviour, IMenuScreen
    {
        [Tooltip("Optional: in game this pushes onto the menu stack.")]
        [SerializeField] private MenuStack menus;
        [SerializeField] private CanvasGroup group;

        [Header("Sliders and their value labels")]
        [SerializeField] private Slider volumeSlider;
        [SerializeField] private Text volumeValue;
        [SerializeField] private Slider sensitivitySlider;
        [SerializeField] private Text sensitivityValue;
        [SerializeField] private Slider fovSlider;
        [SerializeField] private Text fovValue;
        [SerializeField] private Slider brightnessSlider;
        [SerializeField] private Text brightnessValue;
        [SerializeField] private Slider qualitySlider;
        [SerializeField] private Text qualityValue;

        [Header("Toggles")]
        [SerializeField] private Toggle vSyncToggle;
        [SerializeField] private Toggle fpsToggle;
        [SerializeField] private Toggle fullscreenToggle;

        [Header("Buttons")]
        [SerializeField] private Button resetButton;
        [SerializeField] private Button backButton;

        private Action onClosed;

        public bool IsOpen { get; private set; }
        public bool PausesGame => true;
        public bool UsesCursor => true;

        private void Awake()
        {
            SetupSlider(volumeSlider, 0f, 1f, false, GameSettings.SetMasterVolume);
            SetupSlider(sensitivitySlider, GameSettings.MinSensitivity, GameSettings.MaxSensitivity, false, GameSettings.SetMouseSensitivity);
            SetupSlider(fovSlider, GameSettings.MinFov, GameSettings.MaxFov, true, GameSettings.SetFieldOfView);
            SetupSlider(brightnessSlider, -1f, 1f, false, GameSettings.SetBrightness);
            SetupSlider(qualitySlider, GraphicsQuality.Low, GraphicsQuality.High, true, v => GameSettings.SetQuality(Mathf.RoundToInt(v)));
            if (vSyncToggle != null) vSyncToggle.onValueChanged.AddListener(GameSettings.SetVSync);
            if (fpsToggle != null) fpsToggle.onValueChanged.AddListener(GameSettings.SetShowFps);
            if (fullscreenToggle != null) fullscreenToggle.onValueChanged.AddListener(GameSettings.SetFullscreen);
            if (resetButton != null) resetButton.onClick.AddListener(ResetDefaults);
            if (backButton != null) backButton.onClick.AddListener(Close);
            GameSettings.Changed += RefreshLabels;
            SetVisible(false);
        }

        private void OnDestroy()
        {
            GameSettings.Changed -= RefreshLabels;
        }

        public void Open(Action closed)
        {
            if (IsOpen) return;
            if (menus != null && !menus.Push(this)) return;
            IsOpen = true;
            onClosed = closed;
            ShowCurrentValues();
            SetVisible(true);
            Selectable first = volumeSlider != null ? volumeSlider : backButton;
            if (EventSystem.current != null && first != null) EventSystem.current.SetSelectedGameObject(first.gameObject);
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            GameSettings.Save();
            SetVisible(false);
            if (menus != null) menus.Pop(this);
            Action closed = onClosed;
            onClosed = null;
            closed?.Invoke();
        }

        public void OnNavigate(int direction) { } // the EventSystem moves between controls
        public void OnSubmit() { }
        public void OnBack() => Close();

        private static void SetupSlider(Slider slider, float min, float max, bool whole, UnityEngine.Events.UnityAction<float> onChanged)
        {
            if (slider == null) return;
            slider.wholeNumbers = whole;
            slider.minValue = min;
            slider.maxValue = max;
            slider.onValueChanged.AddListener(onChanged);
        }

        private void ResetDefaults()
        {
            GameSettings.ResetToDefaults();
            ShowCurrentValues();
        }

        /// <summary>Moves every control to the stored value without re-triggering it.</summary>
        private void ShowCurrentValues()
        {
            if (volumeSlider != null) volumeSlider.SetValueWithoutNotify(GameSettings.MasterVolume);
            if (sensitivitySlider != null) sensitivitySlider.SetValueWithoutNotify(GameSettings.MouseSensitivity);
            if (fovSlider != null) fovSlider.SetValueWithoutNotify(GameSettings.FieldOfView);
            if (brightnessSlider != null) brightnessSlider.SetValueWithoutNotify(GameSettings.Brightness);
            if (qualitySlider != null) qualitySlider.SetValueWithoutNotify(GameSettings.Quality);
            if (vSyncToggle != null) vSyncToggle.SetIsOnWithoutNotify(GameSettings.VSync);
            if (fpsToggle != null) fpsToggle.SetIsOnWithoutNotify(GameSettings.ShowFps);
            if (fullscreenToggle != null) fullscreenToggle.SetIsOnWithoutNotify(GameSettings.Fullscreen);
            RefreshLabels();
        }

        private void RefreshLabels()
        {
            if (volumeValue != null) volumeValue.text = Mathf.RoundToInt(GameSettings.MasterVolume * 100f) + "%";
            if (sensitivityValue != null) sensitivityValue.text = GameSettings.MouseSensitivity.ToString("0.00") + "x";
            if (fovValue != null) fovValue.text = Mathf.RoundToInt(GameSettings.FieldOfView) + "°";
            if (brightnessValue != null)
            {
                int b = Mathf.RoundToInt(GameSettings.Brightness * 100f);
                brightnessValue.text = (b > 0 ? "+" : "") + b;
            }
            if (qualityValue != null) qualityValue.text = GraphicsQuality.Names[GameSettings.Quality];
        }

        private void SetVisible(bool visible)
        {
            if (group == null) return;
            group.alpha = visible ? 1f : 0f;
            group.interactable = visible;
            group.blocksRaycasts = visible;
            if (group.gameObject != gameObject) group.gameObject.SetActive(visible);
        }
    }
}
