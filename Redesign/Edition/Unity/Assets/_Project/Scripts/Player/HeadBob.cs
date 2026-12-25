using UnityEngine;

namespace HorrorGame.Player
{
    /// <summary>
    /// Procedural head bob on the camera. A gentle figure-eight while walking,
    /// a heavier bob with slight roll while sprinting, and a small one when crouching.
    /// Put this on the Camera, which must be a child of CameraRoot: PlayerLook drives
    /// CameraRoot's rotation and this drives the Camera's local position and roll,
    /// so the two never fight.
    /// </summary>
    public class HeadBob : MonoBehaviour
    {
        [SerializeField] private PlayerSettings settings;
        [SerializeField] private PlayerMotor motor;

        private Vector3 restLocalPosition;
        private Vector3 currentOffset;
        private float currentRoll;
        private float phase; // radians

        private void Awake()
        {
            restLocalPosition = transform.localPosition;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            Vector3 targetOffset = Vector3.zero;
            float targetRoll = 0f;

            if (motor.IsGrounded && motor.IsMoving)
            {
                GetBobParameters(out float frequency, out float amplitude, out float roll);

                // Scale frequency slightly with actual speed so slowing down slows the bob.
                float speedFactor = Mathf.Clamp(motor.HorizontalSpeed / Mathf.Max(settings.walkSpeed, 0.01f), 0.5f, 2.5f);
                if (!motor.IsSprinting) speedFactor = Mathf.Min(speedFactor, 1.2f);

                phase += dt * frequency * Mathf.PI * 2f * Mathf.Sqrt(speedFactor);
                if (phase > Mathf.PI * 4f) phase -= Mathf.PI * 4f;

                // Vertical bob runs at twice the sideways sway: one dip per footstep.
                targetOffset.y = (0.72f * Mathf.Sin(phase * 2f) - 0.16f * Mathf.Sin(phase * 4f)) * amplitude;
                targetOffset.x = Mathf.Cos(phase) * amplitude * settings.bobHorizontalRatio;
                targetOffset.z = -0.28f * amplitude * Mathf.Cos(phase * 2f);
                targetRoll = Mathf.Cos(phase - .32f) * roll * .66f;
            }

            float blend = 1f - Mathf.Exp(-settings.bobSmoothing * dt); // frame-rate independent smoothing
            currentOffset = Vector3.Lerp(currentOffset, targetOffset, blend);
            currentRoll = Mathf.Lerp(currentRoll, targetRoll, blend);

            transform.localPosition = restLocalPosition + currentOffset;
            transform.localRotation = Quaternion.Euler(0f, 0f, currentRoll);
        }

        private void GetBobParameters(out float frequency, out float amplitude, out float roll)
        {
            if (motor.IsCrouching)
            {
                frequency = settings.crouchBobFrequency;
                amplitude = settings.crouchBobAmplitude;
                roll = 0f;
            }
            else if (motor.IsSprinting)
            {
                frequency = settings.sprintBobFrequency;
                amplitude = settings.sprintBobAmplitude;
                roll = settings.sprintBobRoll;
            }
            else
            {
                frequency = settings.walkBobFrequency;
                amplitude = settings.walkBobAmplitude;
                roll = 0f;
            }
        }
    }
}
