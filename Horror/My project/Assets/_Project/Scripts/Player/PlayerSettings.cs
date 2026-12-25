using UnityEngine;

namespace HorrorGame.Player
{
    /// <summary>
    /// All tunable player stats in one asset. Create via
    /// Assets > Create > Horror > Player Settings. Scripts read from this asset
    /// and never write to it at runtime, so values reset cleanly between play sessions.
    /// </summary>
    [CreateAssetMenu(fileName = "PlayerSettings", menuName = "Horror/Player Settings")]
    public class PlayerSettings : ScriptableObject
    {
        [Header("Movement speeds (m/s)")]
        [Tooltip("Default pace. Slow on purpose: the player creeps, not jogs.")]
        public float walkSpeed = 2.2f;
        public float sprintSpeed = 4.6f;
        public float crouchSpeed = 1.2f;
        [Tooltip("How fast speed changes on the ground (m/s²). Lower feels heavier.")]
        public float acceleration = 12f;
        [Tooltip("Fraction of acceleration available in the air.")]
        [Range(0f, 1f)] public float airControl = 0.3f;

        [Header("Jump and gravity")]
        public float jumpHeight = 0.9f;
        [Tooltip("Negative value. Stronger than real gravity so jumps feel weighty.")]
        public float gravity = -20f;
        [Tooltip("Small downward push while grounded, so the controller hugs slopes and stairs.")]
        public float groundedStickVelocity = -2f;
        [Tooltip("Radius of the sphere used for the ground check at the feet.")]
        public float groundCheckRadius = 0.3f;
        [Tooltip("How far below the feet the ground-check sphere reaches.")]
        public float groundCheckDistance = 0.1f;

        [Header("Crouch")]
        public float standingHeight = 1.8f;
        public float crouchHeight = 1.0f;
        public float standingEyeHeight = 1.62f;
        public float crouchEyeHeight = 0.85f;
        [Tooltip("How fast the capsule changes height (m/s).")]
        public float crouchTransitionSpeed = 4f;

        [Header("Stamina")]
        public float maxStamina = 100f;
        public float sprintDrainPerSecond = 20f;
        public float regenPerSecond = 12f;
        [Tooltip("Seconds after sprinting or jumping before stamina starts refilling.")]
        public float regenDelay = 1.2f;
        [Tooltip("Once empty, stamina must refill to this amount before sprinting is allowed again.")]
        public float exhaustionRecoveryThreshold = 35f;
        public float jumpStaminaCost = 12f;

        [Header("Look")]
        [Tooltip("Degrees of rotation per pixel of mouse movement.")]
        public float mouseSensitivity = 0.1f;
        [Tooltip("Degrees per second at full gamepad stick deflection.")]
        public float gamepadLookSpeed = 160f;
        [Range(0f, 89f)] public float verticalClamp = 85f;
        public bool invertY = false;

        [Header("Recoil (camera)")]
        [Tooltip("How fast the camera snaps to a recoil kick.")]
        public float recoilSnappiness = 18f;
        [Tooltip("How fast the camera drifts back after recoil.")]
        public float recoilReturnSpeed = 5f;

        [Header("Camera shake and fear sway")]
        [Tooltip("Largest shake angle (degrees) at full trauma.")]
        public float shakeMaxAngle = 3f;
        [Tooltip("How fast the shake jitters.")]
        public float shakeFrequency = 22f;
        [Tooltip("Trauma lost per second (1 = full shake fades in 1 s).")]
        public float shakeDecay = 1.6f;
        [Tooltip("Largest slow aim drift (degrees) at maximum fear.")]
        public float fearSwayAngle = 1.2f;
        [Tooltip("How fast the fear drift wanders.")]
        public float fearSwayFrequency = 0.35f;

        [Header("Head bob")]
        [Tooltip("Bob cycles per second while walking.")]
        public float walkBobFrequency = 1.6f;
        public float walkBobAmplitude = 0.025f;
        public float sprintBobFrequency = 2.4f;
        public float sprintBobAmplitude = 0.065f;
        public float crouchBobFrequency = 1.1f;
        public float crouchBobAmplitude = 0.015f;
        [Tooltip("Side-to-side sway as a fraction of the vertical bob.")]
        [Range(0f, 1f)] public float bobHorizontalRatio = 0.5f;
        [Tooltip("Camera roll in degrees while sprinting (sells the heavy run).")]
        public float sprintBobRoll = 1.2f;
        [Tooltip("How quickly the camera eases into or out of the bob.")]
        public float bobSmoothing = 8f;

        [Header("Breathing audio")]
        [Tooltip("Breathing fades in when stamina (0-1) drops below this.")]
        [Range(0f, 1f)] public float breathingStaminaThreshold = 0.35f;
        [Range(0f, 1f)] public float breathingMaxVolume = 0.8f;
        [Tooltip("Volume change per second when fading breathing in or out.")]
        public float breathingFadeSpeed = 0.6f;

        [Header("Footsteps")]
        [Tooltip("Metres travelled between footsteps.")]
        public float walkStride = 1.1f;
        public float sprintStride = 1.7f;
        public float crouchStride = 0.9f;
        [Range(0f, 1f)] public float crouchStepVolume = 0.35f;
        [Range(0f, 2f)] public float sprintStepVolume = 1.3f;
        [Tooltip("Minimum fall speed (m/s) that plays a landing sound.")]
        public float minLandingSpeed = 3f;
        public Vector2 stepPitchRange = new Vector2(0.92f, 1.08f);
        public Vector2 stepVolumeJitter = new Vector2(0.85f, 1f);
    }
}
