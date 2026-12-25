using System;
using UnityEngine;

namespace HorrorGame.Weapons
{
    /// <summary>Where a hand goes (a wrist pose, usually a child of the part it holds) and how its fingers lie there.</summary>
    [Serializable]
    public class HandPose
    {
        public Transform target;
        [Tooltip("Local rotation of every finger bone, in the order of the hand's finger list.")]
        public Quaternion[] fingers;

        public bool IsSet => target != null;
    }

    /// <summary>
    /// The player's own arms in first person. Each hand is given a wrist pose; the elbow and shoulder
    /// follow by two-bone IK, so the arms stay attached to the body while the gun kicks, tilts or reloads.
    /// Runs after the weapon and the sway have moved everything.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public class ViewArms : MonoBehaviour
    {
        [Serializable]
        public class Arm
        {
            public Transform upper, lower, wrist;
            public Transform[] fingers;
            [Tooltip("Shoulder position relative to the camera.")]
            public Vector3 shoulder;
            [Tooltip("The direction the elbow points.")]
            public Vector3 elbowHint = Vector3.down;
            [HideInInspector] public Quaternion upperBind = Quaternion.identity, lowerBind = Quaternion.identity;
            [HideInInspector] public float upperLength, lowerLength;
        }

        [SerializeField] private Arm left;
        [SerializeField] private Arm right;

        public Arm Left => left;
        public Arm Right => right;

        /// <summary>Wrist poses for this frame, set by WeaponRig before LateUpdate reaches us.</summary>
        public Vector3 LeftPosition { get; set; }
        public Quaternion LeftRotation { get; set; } = Quaternion.identity;
        public Vector3 RightPosition { get; set; }
        public Quaternion RightRotation { get; set; } = Quaternion.identity;

        [Tooltip("Aiming: how far the shoulders move outwards, up and forward, so the sleeves stay out of the view.")]
        [SerializeField] private Vector3 aimShoulders = new Vector3(0.1f, -0.2f, 0.06f);

        /// <summary>0 = at the hip, 1 = sights up. Set by the weapon.</summary>
        public float AimBlend { get; set; }

        // The shoulders belong to the body, not to the gun: they hang from the camera.
        private Transform body;

        private void Awake()
        {
            var controller = GetComponentInParent<WeaponController>(true);
            if (controller != null) body = controller.transform.parent;
        }

        private void LateUpdate() => Solve();

        /// <summary>Poses both arms. Also called by the editor tools to preview a pose.</summary>
        public void Solve()
        {
            SolveArm(left, LeftPosition, LeftRotation);
            SolveArm(right, RightPosition, RightRotation);
        }

        /// <summary>Blends the fingers of a hand between two poses.</summary>
        public static void ApplyFingers(Arm arm, Quaternion[] from, Quaternion[] to, float t)
        {
            if (from == null || from.Length != arm.fingers.Length) return;
            bool blend = t > 0f && to != null && to.Length == from.Length;
            for (int i = 0; i < arm.fingers.Length; i++)
                arm.fingers[i].localRotation = blend ? Quaternion.Slerp(from[i], to[i], t) : from[i];
        }

        private void SolveArm(Arm arm, Vector3 wrist, Quaternion wristRotation)
        {
            if (arm.upper == null) return;
            Transform space = body != null ? body : transform.parent;
            Vector3 aim = aimShoulders * AimBlend;
            if (arm == left) aim.x = -aim.x;
            Vector3 shoulder = space.TransformPoint(arm.shoulder + aim);
            float reach = (arm.upperLength + arm.lowerLength) * 0.995f;

            // Out of reach: the shoulder leans after the hand (it is out of sight), the hand never lets go.
            Vector3 toWrist = wrist - shoulder;
            float distance = toWrist.magnitude;
            if (distance > reach)
            {
                shoulder += toWrist * (1f - reach / distance);
            }
            Vector3 hint = space.TransformDirection(arm.elbowHint);
            Vector3 elbow = Player.LimbIk.Joint(shoulder, wrist, arm.upperLength, arm.lowerLength, hint, out Vector3 bend);

            arm.upper.SetPositionAndRotation(shoulder, Quaternion.LookRotation(elbow - shoulder, bend) * arm.upperBind);
            // The forearm turns halfway with the hand, as real ones do, so the sleeve does not pinch at the wrist.
            Quaternion straight = Quaternion.LookRotation(wrist - elbow, bend) * arm.lowerBind;
            Quaternion withHand = Quaternion.LookRotation(wrist - elbow, wristRotation * Vector3.up);
            arm.lower.SetPositionAndRotation(elbow, Quaternion.Slerp(straight, withHand, 0.5f));
            arm.wrist.SetPositionAndRotation(wrist, wristRotation);
        }
    }
}
