using HorrorGame.Pooling;
using UnityEngine;

namespace HorrorGame.Weapons
{
    /// <summary>
    /// An empty shell thrown out of a gun: flies, bounces, clinks and comes to rest on its side.
    /// Moves itself with short raycasts instead of a Rigidbody, so shells never push anything,
    /// never trip the player and cost nothing once they lie still. Pooled (see PooledEffect).
    /// The long side of the shell is this object's z axis.
    /// </summary>
    [RequireComponent(typeof(PooledEffect), typeof(AudioSource))]
    public class Casing : MonoBehaviour
    {
        [SerializeField] private float radius = 0.005f;
        [SerializeField] private AudioClip bounceClip;
        [SerializeField, Range(0f, 1f)] private float bounciness = 0.38f;
        [SerializeField] private LayerMask world = 1;

        private const int LoudBounces = 3;

        private AudioSource source;
        private Vector3 velocity, spin;
        private int bounces;
        private bool resting = true;

        /// <summary>True once it lies still.</summary>
        public bool Resting => resting;

        private void Awake() => source = GetComponent<AudioSource>();

        public void Launch(Vector3 startVelocity, Vector3 degreesPerSecond)
        {
            velocity = startVelocity;
            spin = degreesPerSecond;
            bounces = 0;
            resting = false;
        }

        private void Update()
        {
            if (resting) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;

            velocity += Physics.gravity * dt;
            transform.Rotate(spin * dt, Space.World);
            Vector3 step = velocity * dt;
            float length = step.magnitude;
            if (length < 0.0001f || !Physics.Raycast(transform.position, step / length, out RaycastHit hit, length + radius, world, QueryTriggerInteraction.Ignore))
            {
                transform.position += step;
                return;
            }

            transform.position = hit.point + hit.normal * radius;
            float speed = Mathf.Abs(Vector3.Dot(velocity, hit.normal));
            velocity = Vector3.Reflect(velocity, hit.normal) * bounciness;
            spin = Random.insideUnitSphere * Mathf.Min(speed * 400f, 1100f);
            if (bounceClip != null && bounces++ < LoudBounces)
            {
                source.pitch = Random.Range(0.9f, 1.15f);
                source.PlayOneShot(bounceClip, Mathf.Clamp01(speed / 4f));
            }
            if (hit.normal.y > 0.7f && velocity.magnitude < 0.45f) LieDown(hit.normal);
        }

        private void LieDown(Vector3 up)
        {
            resting = true;
            Vector3 along = Vector3.ProjectOnPlane(transform.forward, up);
            if (along.sqrMagnitude < 0.001f) along = Vector3.ProjectOnPlane(Vector3.forward + Vector3.right * 0.3f, up);
            transform.rotation = Quaternion.LookRotation(along, up);
        }
    }
}
