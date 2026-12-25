using System;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace HorrorGame.Core
{
    /// <summary>
    /// Player options, stored in PlayerPrefs (separate from the save file, so a New Game keeps
    /// them). Volume and the graphics options are applied here; sensitivity, field of view and
    /// brightness by a SettingsApplier in the level; shadows and anti-aliasing per camera by a
    /// CameraQualityApplier.
    /// </summary>
    [NoAutoStaticsCleanup] // reset by hand below
    public static class GameSettings
    {
        private const string VolumeKey = "settings.volume";
        private const string SensitivityKey = "settings.sensitivity";
        private const string BrightnessKey = "settings.brightness";
        private const string FovKey = "settings.fov";
        private const string QualityKey = "settings.quality";
        private const string VSyncKey = "settings.vsync";
        private const string ShowFpsKey = "settings.showFps";
        private const string FullscreenKey = "settings.fullscreen";

        public const float MinSensitivity = 0.2f, MaxSensitivity = 3f;
        public const float MinFov = 60f, MaxFov = 100f, DefaultFov = 70f;

        public static float MasterVolume { get; private set; } = 1f;
        /// <summary>Multiplier on the mouse/stick look speed in PlayerSettings.</summary>
        public static float MouseSensitivity { get; private set; } = 1f;
        /// <summary>-1 (darker) .. 1 (brighter); 0 = as designed.</summary>
        public static float Brightness { get; private set; }
        /// <summary>Vertical field of view in degrees when not aiming.</summary>
        public static float FieldOfView { get; private set; } = DefaultFov;
        /// <summary>Graphics preset: 0 Low, 1 Medium, 2 High (see GraphicsQuality).</summary>
        public static int Quality { get; private set; } = GraphicsQuality.High;
        public static bool VSync { get; private set; } = true;
        public static bool ShowFps { get; private set; }
        /// <summary>Only has an effect in a built game.</summary>
        public static bool Fullscreen { get; private set; } = true;

        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Changed = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void LoadOnStartup()
        {
            AudioListener.pause = false; // never start paused (Play mode stopped while paused)
            Load();
        }

        public static void Load()
        {
            MasterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 1f));
            MouseSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(SensitivityKey, 1f), MinSensitivity, MaxSensitivity);
            Brightness = Mathf.Clamp(PlayerPrefs.GetFloat(BrightnessKey, 0f), -1f, 1f);
            FieldOfView = Mathf.Clamp(PlayerPrefs.GetFloat(FovKey, DefaultFov), MinFov, MaxFov);
            Quality = Mathf.Clamp(PlayerPrefs.GetInt(QualityKey, GraphicsQuality.High), GraphicsQuality.Low, GraphicsQuality.High);
            VSync = PlayerPrefs.GetInt(VSyncKey, 1) == 1;
            ShowFps = PlayerPrefs.GetInt(ShowFpsKey, 0) == 1;
            Fullscreen = PlayerPrefs.GetInt(FullscreenKey, 1) == 1;
            AudioListener.volume = MasterVolume;
            ApplyGraphics();
            Changed?.Invoke();
        }

        public static void Save()
        {
            PlayerPrefs.SetFloat(VolumeKey, MasterVolume);
            PlayerPrefs.SetFloat(SensitivityKey, MouseSensitivity);
            PlayerPrefs.SetFloat(BrightnessKey, Brightness);
            PlayerPrefs.SetFloat(FovKey, FieldOfView);
            PlayerPrefs.SetInt(QualityKey, Quality);
            PlayerPrefs.SetInt(VSyncKey, VSync ? 1 : 0);
            PlayerPrefs.SetInt(ShowFpsKey, ShowFps ? 1 : 0);
            PlayerPrefs.SetInt(FullscreenKey, Fullscreen ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static void SetMasterVolume(float value)
        {
            MasterVolume = Mathf.Clamp01(value);
            AudioListener.volume = MasterVolume;
            Changed?.Invoke();
        }

        public static void SetMouseSensitivity(float value)
        {
            MouseSensitivity = Mathf.Clamp(value, MinSensitivity, MaxSensitivity);
            Changed?.Invoke();
        }

        public static void SetBrightness(float value)
        {
            Brightness = Mathf.Clamp(value, -1f, 1f);
            Changed?.Invoke();
        }

        public static void SetFieldOfView(float value)
        {
            FieldOfView = Mathf.Clamp(Mathf.Round(value), MinFov, MaxFov);
            Changed?.Invoke();
        }

        public static void SetQuality(int value)
        {
            value = Mathf.Clamp(value, GraphicsQuality.Low, GraphicsQuality.High);
            if (value == Quality) return; // sliders report every drag step
            Quality = value;
            ApplyGraphics();
            Changed?.Invoke();
        }

        public static void SetVSync(bool on)
        {
            VSync = on;
            ApplyGraphics();
            Changed?.Invoke();
        }

        public static void SetShowFps(bool on)
        {
            ShowFps = on;
            Changed?.Invoke();
        }

        public static void SetFullscreen(bool on)
        {
            Fullscreen = on;
            ApplyGraphics();
            Changed?.Invoke();
        }

        public static void ResetToDefaults()
        {
            MasterVolume = 1f;
            MouseSensitivity = 1f;
            Brightness = 0f;
            FieldOfView = DefaultFov;
            Quality = GraphicsQuality.High;
            VSync = true;
            ShowFps = false;
            Fullscreen = true;
            AudioListener.volume = 1f;
            ApplyGraphics();
            Changed?.Invoke();
        }

        private static void ApplyGraphics() => GraphicsQuality.Apply(Quality, VSync, Fullscreen);
    }
}
