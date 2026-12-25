using UnityEngine;

namespace HorrorGame.Player
{
    /// <summary>
    /// First-person mouse/stick look. Yaw turns the player body; pitch tilts the
    /// camera root and is clamped (±85° by default). Sensitivity comes from
    /// PlayerSettings and can be scaled at runtime by the settings menu.
    /// </summary>
    public class PlayerLook : MonoBehaviour
    {
        [SerializeField] private PlayerSettings settings;
        [SerializeField] private PlayerInputHandler input;

        [Tooltip("Rotated left/right. Usually the Player root.")]
        [SerializeField] private Transform yawTarget;

        [Tooltip("Rotated up/down. Usually CameraRoot.")]
        [SerializeField] private Transform pitchTarget;

        [SerializeField] private bool lockCursorOnStart = true;

        /// <summary>Multiplier applied on top of the asset sensitivity (set by the options menu in Phase 6).</summary>
        public float SensitivityMultiplier { get; set; } = 1f;

        private float pitch;

        private void Start()
        {
            if (lockCursorOnStart) SetCursorLocked(true);
            pitch = NormalizeAngle(pitchTarget.localEulerAngles.x);
        }

        private void Update()
        {
            Vector2 delta = input.LookDelta;
            if (delta.sqrMagnitude < 0.000001f) return;

            // Mouse delta is already per-frame pixels; stick input is a rate and needs deltaTime.
            delta *= input.LookIsGamepad
                ? settings.gamepadLookSpeed * Time.deltaTime
                : settings.mouseSensitivity;
            delta *= SensitivityMultiplier;

            yawTarget.Rotate(0f, delta.x, 0f, Space.Self);

            float ySign = settings.invertY ? 1f : -1f;
            pitch = Mathf.Clamp(pitch + delta.y * ySign, -settings.verticalClamp, settings.verticalClamp);
            pitchTarget.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        public static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private static float NormalizeAngle(float angle) => angle > 180f ? angle - 360f : angle;
    }
}
