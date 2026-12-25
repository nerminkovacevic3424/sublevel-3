using HorrorGame.Combat;
using UnityEngine;

namespace HorrorGame.AI
{
    /// <summary>
    /// The body parts are kinematic rigidbodies joined with CharacterJoints. While alive they
    /// follow the animation and act as hitboxes. On death they go limp, keep the enemy's
    /// momentum and get thrown by the killing hit. Dead parts move to the Corpse layer, which
    /// doesn't collide with the player (no tripping over bodies) but still takes bullets.
    /// </summary>
    public class EnemyRagdoll : MonoBehaviour
    {
        [Tooltip("Parent of all body parts.")]
        [SerializeField] private Transform bodyRoot;
        [SerializeField] private string corpseLayer = "Corpse";

        private Rigidbody[] bodies = new Rigidbody[0];
        private Collider[] colliders = new Collider[0];

        public bool IsActive { get; private set; }

        private void Awake()
        {
            if (bodyRoot == null) bodyRoot = transform;
            bodies = bodyRoot.GetComponentsInChildren<Rigidbody>();
            colliders = bodyRoot.GetComponentsInChildren<Collider>();

            foreach (Rigidbody body in bodies)
            {
                body.isKinematic = true;
                body.interpolation = RigidbodyInterpolation.None;
            }

            // Overlapping parts of the same body must not push each other apart once limp.
            for (int i = 0; i < colliders.Length; i++)
                for (int j = i + 1; j < colliders.Length; j++)
                    Physics.IgnoreCollision(colliders[i], colliders[j], true);

            int corpse = LayerMask.NameToLayer(corpseLayer);
            int player = LayerMask.NameToLayer("Player");
            if (corpse >= 0 && player >= 0) Physics.IgnoreLayerCollision(corpse, player, true);
        }

        public void Activate(DamageInfo killingHit, float forceMultiplier, Vector3 inheritedVelocity)
        {
            if (IsActive) return;
            IsActive = true;

            int corpse = LayerMask.NameToLayer(corpseLayer);
            if (corpse >= 0)
                foreach (Collider c in colliders) c.gameObject.layer = corpse;

            foreach (Rigidbody body in bodies)
            {
                body.isKinematic = false;
                body.interpolation = RigidbodyInterpolation.Interpolate;
                body.linearVelocity = inheritedVelocity;
            }

            if (killingHit.Force <= 0f || bodies.Length == 0) return;

            // Push the part nearest the hit.
            Rigidbody nearest = bodies[0];
            float best = float.MaxValue;
            foreach (Rigidbody body in bodies)
            {
                float d = (body.worldCenterOfMass - killingHit.Point).sqrMagnitude;
                if (d < best) { best = d; nearest = body; }
            }
            Vector3 push = killingHit.Direction.normalized * killingHit.Force * forceMultiplier + Vector3.up * killingHit.Force * 0.5f;
            nearest.AddForceAtPosition(push, killingHit.Point, ForceMode.Impulse);
        }
    }
}
