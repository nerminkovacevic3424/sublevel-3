using HorrorGame.Player;
using HorrorGame.Weapons;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HorrorGame.Core
{
    /// <summary>
    /// Applies GameSettings to the level: mouse sensitivity on the player, the field of view
    /// (through the weapon hands, which own the aim zoom) and brightness as post-exposure on a
    /// global Volume (its profile is copied at runtime, the asset never changes).
    /// Only runs when a setting changes.
    /// </summary>
    public class SettingsApplier : MonoBehaviour
    {
        [Tooltip("Global Volume whose profile has a Color Adjustments override.")]
        [SerializeField] private Volume brightnessVolume;
        [Tooltip("Post exposure (EV) at full brightness / darkness.")]
        [SerializeField] private float exposureRange = 1.2f;

        [Tooltip("Post exposure (EV) at the normal brightness setting. This volume overrides the one in the look profile.")]
        [SerializeField] private float baseExposure;

        private PlayerLook look;
        private WeaponController weapons;
        private ColorAdjustments colorAdjustments;

        private void Awake()
        {
            look = FindAnyObjectByType<PlayerLook>();
            weapons = FindAnyObjectByType<WeaponController>();
            if (brightnessVolume != null && brightnessVolume.profile != null)
                brightnessVolume.profile.TryGet(out colorAdjustments); // .profile = runtime copy
        }

        private void OnEnable()
        {
            GameSettings.Changed += Apply;
            Apply();
        }

        // Again after every Awake has run, so the weapon hands can't overwrite the field of view.
        private void Start() => Apply();

        private void OnDisable() => GameSettings.Changed -= Apply;

        private void Apply()
        {
            if (look != null) look.SensitivityMultiplier = GameSettings.MouseSensitivity;
            if (weapons != null) weapons.SetBaseFov(GameSettings.FieldOfView);
            if (colorAdjustments != null) colorAdjustments.postExposure.Override(baseExposure + GameSettings.Brightness * exposureRange);
        }
    }
}
