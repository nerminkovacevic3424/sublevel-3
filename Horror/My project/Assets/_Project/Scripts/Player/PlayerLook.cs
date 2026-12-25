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

        /// <summary>Slows the look while the view is zoomed in (set by WeaponController; 1 = no zoom).</summary>
        public float ZoomSensitivity { get; set; } = 1f;

        private float pitch;
        private Vector2 recoilTarget;   // x = sideways, y = up (degrees)
        private Vector2 recoilCurrent;
        private float trauma;           // 0-1 camera shake

        private void Start()
        {
            if (lockCursorOnStart) SetCursorLocked(true);
            pitch = NormalizeAngle(pitchTarget.localEulerAngles.x);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            Vector2 delta = input.LookDelta;

            if (delta.sqrMagnitude > 0.000001f)
            {
                // Mouse delta is already per-frame pixels; stick input is a rate and needs deltaTime.
                delta *= input.LookIsGamepad
                    ? settings.gamepadLookSpeed * dt
                    : settings.mouseSensitivity;
                delta *= SensitivityMultiplier * ZoomSensitivity;

                yawTarget.Rotate(0f, delta.x, 0f, Space.Self);

                float ySign = settings.invertY ? 1f : -1f;
                pitch = Mathf.Clamp(pitch + delta.y * ySign, -settings.verticalClamp, settings.verticalClamp);
                if (limited)
                {
                    float turn = Mathf.Clamp(Mathf.DeltaAngle(limitYaw, yawTarget.eulerAngles.y), -limitYawRange, limitYawRange);
                    yawTarget.rotation = Quaternion.Euler(0f, limitYaw + turn, 0f);
                    pitch = Mathf.Clamp(pitch, -limitPitchRange, limitPitchRange);
                }
            }

            // Recoil: snap towards the kick, then drift back to centre.
            recoilTarget = Vector2.Lerp(recoilTarget, Vector2.zero, 1f - Mathf.Exp(-settings.recoilReturnSpeed * dt));
            recoilCurrent = Vector2.Lerp(recoilCurrent, recoilTarget, 1f - Mathf.Exp(-settings.recoilSnappiness * dt));

            // Shake (damage) and sway (fear) are offsets on top of the aim, never written back into pitch/yaw.
            Vector3 shake = Vector3.zero;
            if (trauma > 0f)
            {
                trauma = Mathf.Max(0f, trauma - settings.shakeDecay * dt);
                float amount = trauma * trauma * settings.shakeMaxAngle; // squared: small hits stay subtle
                float t = Time.time * settings.shakeFrequency;
                shake = new Vector3(Noise(t, 0f), Noise(t, 10f), Noise(t, 20f) * 0.5f) * amount;
            }

            Vector2 sway = Vector2.zero;
            if (FearSway > 0.001f)
            {
                float t = Time.time * settings.fearSwayFrequency;
                sway = new Vector2(Noise(t, 40f), Noise(t, 50f)) * (settings.fearSwayAngle * FearSway);
            }

            pitchTarget.localRotation = Quaternion.Euler(
                pitch - recoilCurrent.y + shake.x + sway.y,
                recoilCurrent.x + shake.y + sway.x,
                shake.z);
        }

        /// <summary>Kicks the view up (degrees) and sideways (± degrees). Called by weapons.</summary>
        public void AddRecoil(float up, float side)
        {
            recoilTarget += new Vector2(side, up);
        }

        /// <summary>Adds camera shake (0-1 trauma, capped at 1). Called when the player is hurt.</summary>
        public void AddShake(float amount)
        {
            trauma = Mathf.Clamp01(trauma + amount);
        }

        /// <summary>Keeps at least this much shake going: a moving lift. Call it every frame.</summary>
        public void HoldShake(float amount) => trauma = Mathf.Max(trauma, Mathf.Clamp01(amount));

        /// <summary>0-1: how strongly the aim drifts from fear. Set by FearEffects.</summary>
        public float FearSway { get; set; }

        /// <summary>Points the view (checkpoint restore).</summary>
        public void SetView(float yaw, float pitchAngle)
        {
            yawTarget.rotation = Quaternion.Euler(0f, yaw, 0f);
            pitch = Mathf.Clamp(pitchAngle, -settings.verticalClamp, settings.verticalClamp);
            recoilTarget = recoilCurrent = Vector2.zero;
        }

        public float Pitch => pitch;

        private bool limited;
        private float limitYaw, limitYawRange, limitPitchRange;

        /// <summary>Hiding: the head can only turn this far from a direction.</summary>
        public void SetLimits(float yaw, float yawRange, float pitchRange)
        {
            limited = true;
            limitYaw = yaw;
            limitYawRange = yawRange;
            limitPitchRange = pitchRange;
        }

        public void ClearLimits() => limited = false;

        // Smooth noise in -1..1.
        private static float Noise(float t, float seed) => Mathf.PerlinNoise(t, seed) * 2f - 1f;

        public static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private static float NormalizeAngle(float angle) => angle > 180f ? angle - 360f : angle;
    }
}
