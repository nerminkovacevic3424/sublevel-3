using HorrorGame.Player;
using UnityEngine;

namespace HorrorGame.Weapons
{
    /// <summary>
    /// Makes the weapons feel held, not glued to the screen. Sits on the WeaponHolder and moves it:
    /// - look sway: the gun lags behind fast mouse/stick turns and swings back,
    /// - walk bob: a figure-eight in step with your speed (bigger when sprinting, smaller when crouched),
    /// - sprint pose: lowered and canted while running,
    /// - landing dip after a jump or fall,
    /// - breathing: a slow drift while standing still,
    /// - aim: brings the current weapon's sights to the centre of the screen.
    /// </summary>
    public class WeaponSway : MonoBehaviour
    {
        [SerializeField] private WeaponController controller;
        [SerializeField] private PlayerInputHandler input;
        [SerializeField] private PlayerMotor motor;

        [Header("Look sway")]
        [SerializeField] private float lookSwayAmount = 0.0016f;
        [SerializeField] private float lookSwayRotation = 0.06f;
        [SerializeField] private float lookSwayMax = 0.035f;
        [SerializeField] private float swaySmooth = 9f;

        [Header("Walk bob")]
        [SerializeField] private float bobFrequency = 1.9f;
        [SerializeField] private Vector2 bobAmount = new Vector2(0.012f, 0.009f);
        [SerializeField] private float sprintBobMultiplier = 1.8f;

        [Header("Poses")]
        [SerializeField] private Vector3 sprintPosition = new Vector3(0.02f, -0.05f, -0.03f);
        [SerializeField] private Vector3 sprintEuler = new Vector3(12f, -22f, 8f);
        [SerializeField] private float landDip = 0.035f;
        [SerializeField] private float breathAmount = 0.0035f;
        [SerializeField] private float aimSpeed = 12f;
        [Tooltip("Aiming scales the sway and bob down to this much.")]
        [SerializeField, Range(0f, 1f)] private float aimSteadiness = 0.2f;

        private Vector3 restPosition;
        private Quaternion restRotation;
        private Vector3 swayPos, swayEuler;
        private float bobPhase, bobWeight, sprintBlend, aimBlend, landOffset, landVelocity;

        private void Awake()
        {
            restPosition = transform.localPosition;
            restRotation = transform.localRotation;
            if (controller == null) controller = GetComponent<WeaponController>();
            if (input == null) input = GetComponentInParent<PlayerInputHandler>();
            if (motor == null) motor = GetComponentInParent<PlayerMotor>();
        }

        private void OnEnable()
        {
            if (motor != null) motor.Landed += OnLanded;
        }

        private void OnDisable()
        {
            if (motor != null) motor.Landed -= OnLanded;
        }

        private void OnLanded(float impactSpeed) => landVelocity -= Mathf.Clamp(impactSpeed, 2f, 12f) * landDip * 6f;

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            bool aiming = controller != null && controller.IsAiming;
            aimBlend = Mathf.MoveTowards(aimBlend, aiming ? 1f : 0f, dt * aimSpeed * 0.5f);
            float aimEase = Mathf.SmoothStep(0f, 1f, aimBlend);
            float steady = Mathf.Lerp(1f, aimSteadiness, aimEase);

            // Look sway: lag opposite to the turn.
            Vector2 look = input != null && input.GameplayInputEnabled ? input.LookDelta : Vector2.zero;
            if (input != null && input.LookIsGamepad) look *= 12f * dt * 60f * 0.05f;
            Vector3 targetPos = new Vector3(-look.x, -look.y, 0f) * lookSwayAmount;
            targetPos = Vector3.ClampMagnitude(targetPos, lookSwayMax) * steady;
            Vector3 targetEuler = new Vector3(look.y, -look.x, -look.x * 0.5f) * lookSwayRotation * steady;
            targetEuler = Vector3.ClampMagnitude(targetEuler, 6f);
            float k = 1f - Mathf.Exp(-swaySmooth * dt);
            swayPos = Vector3.Lerp(swayPos, targetPos, k);
            swayEuler = Vector3.Lerp(swayEuler, targetEuler, k);

            // Walk bob.
            float speed = motor != null ? motor.HorizontalSpeed : 0f;
            bool grounded = motor == null || motor.IsGrounded;
            bool sprinting = motor != null && motor.IsSprinting && speed > 0.5f;
            float wantBob = grounded ? Mathf.Clamp01(speed / 4f) : 0f;
            bobWeight = Mathf.MoveTowards(bobWeight, wantBob, dt * 4f);
            bobPhase += dt * bobFrequency * Mathf.Lerp(0.8f, 1.35f, Mathf.Clamp01(speed / 6f)) * Mathf.PI * 2f;
            float mult = (sprinting ? sprintBobMultiplier : 1f) * (motor != null && motor.IsCrouching ? 0.6f : 1f) * steady;
            Vector3 bob = new Vector3(Mathf.Sin(bobPhase * 0.5f) * bobAmount.x, -Mathf.Abs(Mathf.Sin(bobPhase * 0.5f)) * bobAmount.y * 2f + bobAmount.y, 0f)
                          * bobWeight * mult;
            float stride = bobPhase * .5f;
            bob.z = -.014f * Mathf.Sin(bobPhase - .4f) * bobWeight * mult;
            bob.x += .005f * Mathf.Sin(stride * 3f) * bobWeight * mult;
            Vector3 bobEuler = new Vector3(Mathf.Abs(Mathf.Sin(bobPhase * 0.5f)) * 1.2f, Mathf.Sin(stride-.4f)*1.3f, Mathf.Sin(stride+.36f)*2.2f) * bobWeight * mult;

            // Breathing while still.
            float t = Time.time;
            Vector3 breath = new Vector3(Mathf.Sin(t * 0.9f) * 0.6f, Mathf.Sin(t * 1.4f) - .26f*Mathf.Cos(t*2.8f), .52f*Mathf.Cos(t*1.4f)) * breathAmount * (1f - bobWeight) * steady;

            // Sprint pose and landing spring.
            sprintBlend = Mathf.MoveTowards(sprintBlend, sprinting && !aiming ? 1f : 0f, dt * 5f);
            float sprintEase = Mathf.SmoothStep(0f, 1f, sprintBlend);
            // In small steps: one long frame would make the spring swing wider and wider until the weapon is gone.
            for (float left = Mathf.Min(dt, 0.25f); left > 0f; left -= 0.02f)
            {
                float step = Mathf.Min(left, 0.02f);
                landVelocity += (-landOffset * 120f - landVelocity * 14f) * step;
                landOffset += landVelocity * step;
            }

            if (controller != null && controller.Current != null) controller.Current.AimBlend = aimEase;
            Vector3 lowered = controller != null ? controller.LowerOffset : Vector3.zero;
            Vector3 aimOffset = controller != null && controller.Current != null ? controller.Current.AimPoseOffset * aimEase : Vector3.zero;

            transform.localPosition = restPosition + swayPos + bob + breath + sprintPosition * sprintEase
                                      + new Vector3(0f, landOffset, 0f) + aimOffset + lowered;
            transform.localRotation = restRotation * Quaternion.Euler(swayEuler + bobEuler + (sprintEuler + new Vector3(3f, -7f, 9f)) * sprintEase
                                      + new Vector3(-landOffset * 120f, 0f, 0f));
        }
    }
}
