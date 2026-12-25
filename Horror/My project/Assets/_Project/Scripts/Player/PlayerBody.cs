using System;
using HorrorGame.Weapons;
using UnityEngine;

namespace HorrorGame.Player
{
    /// <summary>
    /// The player's own body: seen when looking down, and it casts a full shadow. It has no animation
    /// clips; the legs are worked out from how the player moves. While a foot is on the ground it stays
    /// there, then swings to the next step, so the feet match any speed and direction, slopes and crates.
    /// The head and arms are left out of the visible mesh (the arms are the first-person ones).
    /// </summary>
    [DefaultExecutionOrder(150)]
    public class PlayerBody : MonoBehaviour
    {
        [Serializable]
        private class Limb
        {
            public Transform upper, lower, end;
            [NonSerialized] public float upperLength, lowerLength;
            [NonSerialized] public Quaternion endBind;
        }

        [Header("References")]
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private PlayerDeath death;
        [SerializeField] private Transform cameraRoot;
        [SerializeField] private WeaponController weapons;
        [SerializeField] private GameObject viewMesh;
        [SerializeField] private Transform hips;
        [SerializeField] private Transform spine;
        [SerializeField] private Transform head;
        [SerializeField] private Limb leftLeg;
        [SerializeField] private Limb rightLeg;
        [SerializeField] private Limb leftArm;
        [SerializeField] private Limb rightArm;

        [Header("Pose")]
        [Tooltip("How far the body stands behind the eyes, so the chest never fills the view.")]
        [SerializeField] private float behindEyes = 0.34f;
        [SerializeField] private float crouchBehind = 0.42f;
        [SerializeField] private float footSpread = 0.12f;
        [SerializeField] private float ankleHeight = 0.11f;
        [SerializeField] private LayerMask groundMask = ~0;

        [Header("Steps")]
        [Tooltip("Length of one full stride (both feet) at walking speed and at a sprint.")]
        [SerializeField] private float walkStride = 1.5f;
        [SerializeField] private float sprintStride = 2.5f;
        [SerializeField] private float stepLift = 0.13f;

        private float hipsHeight, spineLean, phase, moveWeight, standing = 1f, airborne;
        private float leftGround, rightGround;
        private Vector3 localVelocity;
        private PlayerHiding hiding;
        private Quaternion hipsBind, spineBind, headBind;

        private void Awake()
        {
            hiding = GetComponentInParent<PlayerHiding>();
            hipsHeight = hips.position.y - transform.position.y;
            hipsBind = Quaternion.Inverse(transform.rotation) * hips.rotation;
            spineBind = spine.localRotation;
            headBind = head.localRotation;
            foreach (Limb l in new[] { leftLeg, rightLeg, leftArm, rightArm })
            {
                l.upperLength = Vector3.Distance(l.upper.position, l.lower.position);
                l.lowerLength = Vector3.Distance(l.lower.position, l.end.position);
                l.endBind = Quaternion.Inverse(transform.rotation) * l.end.rotation;
            }
        }

        private void LateUpdate()
        {
            bool shown = !death.IsDead && (hiding == null || hiding.Spot == null); // no room to see yourself in a locker
            if (viewMesh != null && viewMesh.activeSelf != shown) viewMesh.SetActive(shown);
            if (!shown) return;

            float dt = Time.deltaTime;
            Transform root = transform.parent;
            Vector3 v = root.InverseTransformDirection(motor.HorizontalVelocity);
            v.y = 0f;
            // The real speed: walking against a wall does not move the feet.
            v = Vector3.ClampMagnitude(v, motor.HorizontalSpeed);
            localVelocity = Vector3.Lerp(localVelocity, v, 1f - Mathf.Exp(-12f * dt));
            float speed = localVelocity.magnitude;

            standing = Mathf.MoveTowards(standing, motor.IsCrouching ? 0f : 1f, dt * 4f);
            airborne = Mathf.MoveTowards(airborne, motor.IsGrounded ? 0f : 1f, dt * 6f);
            moveWeight = Mathf.MoveTowards(moveWeight, speed > 0.15f ? 1f : 0f, dt * 5f);
            float stand = Mathf.SmoothStep(0f, 1f, standing);
            float stride = Mathf.Lerp(walkStride, sprintStride, Mathf.InverseLerp(3f, 6f, speed)) * Mathf.Lerp(0.6f, 1f, stand);
            phase = Mathf.Repeat(phase + dt * speed / stride, 1f);

            // Hips: lower when crouching, a small dip on every step, and the body leans into a sprint.
            float dip = Mathf.Cos(phase * Mathf.PI * 4f) * 0.018f * moveWeight;
            float height = Mathf.Lerp(hipsHeight * 0.42f, hipsHeight * 0.965f, stand) + dip;
            float back = Mathf.Lerp(crouchBehind, behindEyes, stand);
            transform.localPosition = new Vector3(0f, 0f, -back);
            transform.localRotation = Quaternion.identity;
            hips.SetPositionAndRotation(transform.TransformPoint(0f, height, 0f), transform.rotation * hipsBind);

            // The spine's bones point up with "up" facing forward, so leaning is a turn around x.
            spineLean = Mathf.Lerp(spineLean, Mathf.Lerp(4f, motor.IsSprinting ? 8f : 0f, stand), 1f - Mathf.Exp(-8f * dt));
            spine.localRotation = spineBind * Quaternion.Euler(spineLean, 0f, 0f);
            float pitch = Mathf.DeltaAngle(0f, cameraRoot.localEulerAngles.x);
            head.localRotation = headBind * Quaternion.Euler(Mathf.Clamp(pitch, -40f, 50f), 0f, 0f);

            Leg(leftLeg, phase, -1f, stride, ref leftGround, dt);
            Leg(rightLeg, Mathf.Repeat(phase + 0.5f, 1f), 1f, stride, ref rightGround, dt);
            Arms();
        }

        private void Leg(Limb leg, float p, float side, float stride, ref float ground, float dt)
        {
            // First 58% of a step the foot stands (sliding back at walking speed), then it swings forward.
            const float stance = 0.58f;
            float reach = stride * stance * 0.5f;
            float along, lift, roll;
            if (p < stance)
            {
                float t = p / stance;
                along = Mathf.Lerp(reach, -reach, t);
                lift = 0f;
                roll = Mathf.Lerp(-14f, 0f, t * 5f) + Mathf.Lerp(0f, 28f, (t - 0.7f) / 0.3f); // heel first, off the toes
            }
            else
            {
                float t = (p - stance) / (1f - stance);
                along = Mathf.Lerp(-reach, reach, Mathf.SmoothStep(0f, 1f, t));
                lift = Mathf.Sin(t * Mathf.PI) * stepLift;
                roll = Mathf.Lerp(28f, -14f, t);
            }
            Vector3 direction = localVelocity.sqrMagnitude > 0.01f ? localVelocity.normalized : Vector3.forward;
            // Feet rest slightly apart, one a little ahead.
            Vector3 local = new Vector3(side * footSpread, 0f, side * 0.05f * (1f - moveWeight) + Mathf.Lerp(0.12f, 0f, standing));
            local += direction * (along * moveWeight);
            float up = ankleHeight + lift * moveWeight + airborne * 0.14f;

            // Stairs and slopes: find the floor under the foot.
            Vector3 world = transform.TransformPoint(local);
            float wanted = 0f;
            if (Physics.Raycast(world + Vector3.up * 0.55f, Vector3.down, out RaycastHit hit, 0.95f, groundMask, QueryTriggerInteraction.Ignore))
                wanted = Mathf.Clamp(hit.point.y - transform.position.y, -0.35f, 0.45f);
            ground = Mathf.Lerp(ground, wanted, 1f - Mathf.Exp(-18f * dt));
            world.y = transform.position.y + ground + up + Mathf.Max(0f, roll) * 0.0022f * moveWeight;

            Vector3 hip = leg.upper.position;
            world = LimbIk.Reach(hip, world, leg.upperLength + leg.lowerLength);
            Vector3 knee = LimbIk.Joint(hip, world, leg.upperLength, leg.lowerLength, transform.forward + transform.right * (side * 0.12f), out _);
            leg.upper.rotation = Quaternion.LookRotation(knee - hip, transform.forward);
            leg.lower.SetPositionAndRotation(knee, Quaternion.LookRotation(world - knee, transform.forward));
            leg.end.SetPositionAndRotation(world, transform.rotation * Quaternion.Euler(roll * moveWeight + airborne * 25f, side * 8f, 0f) * leg.endBind);
        }

        /// <summary>Only the shadow has arms: they hold whatever the first-person hands hold.</summary>
        private void Arms()
        {
            Weapon current = weapons != null ? weapons.Current : null;
            ViewArms view = current != null ? current.Arms : null;
            Vector3 left = view != null ? view.LeftPosition : transform.TransformPoint(-0.25f, 0.95f, 0.1f);
            Vector3 right = view != null ? view.RightPosition : transform.TransformPoint(0.25f, 0.95f, 0.1f);
            Arm(leftArm, left, -1f);
            Arm(rightArm, right, 1f);
        }

        private void Arm(Limb arm, Vector3 hand, float side)
        {
            Vector3 shoulder = arm.upper.position;
            hand = LimbIk.Reach(shoulder, hand, arm.upperLength + arm.lowerLength);
            Vector3 elbow = LimbIk.Joint(shoulder, hand, arm.upperLength, arm.lowerLength, -transform.up + transform.right * (side * 0.5f), out _);
            arm.upper.rotation = Quaternion.LookRotation(elbow - shoulder, transform.up);
            arm.lower.SetPositionAndRotation(elbow, Quaternion.LookRotation(hand - elbow, transform.up));
            arm.end.position = hand;
        }
    }
}
