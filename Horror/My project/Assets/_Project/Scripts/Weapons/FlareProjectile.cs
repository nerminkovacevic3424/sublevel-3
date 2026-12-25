using System.Collections.Generic;
using HorrorGame.Combat;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace HorrorGame.Weapons
{
    /// <summary>
    /// A burning signal flare. It flies in an arc, sticks where it lands and lights the area
    /// red for its burn time, slowly dying out. A direct hit on a creature sets it on fire
    /// (BurnEffect). Only a few flares burn at once: firing more puts out the oldest.
    /// </summary>
    [NoAutoStaticsCleanup] // reset on load below
    [RequireComponent(typeof(Rigidbody))]
    public class FlareProjectile : Projectile
    {
        [Header("Burn")]
        [Tooltip("Seconds the flare lights the area after it lands.")]
        [SerializeField] private float burnTime = 25f;
        [SerializeField] private float burnDamagePerSecond = 9f;
        [SerializeField] private float burnDuration = 6f;
        [Tooltip("Most flares burning at once. The oldest goes out first.")]
        [SerializeField] private int maxActive = 3;

        [Header("Light")]
        [SerializeField] private Light flareLight;
        [SerializeField] private float lightIntensity = 7f;
        [SerializeField] private float flickerAmount = 0.35f;
        [SerializeField] private float flickerSpeed = 14f;
        [Tooltip("Burn time fraction at which it starts dimming.")]
        [Range(0f, 1f)] [SerializeField] private float fadeStart = 0.7f;

        [Header("Effects and sound")]
        [SerializeField] private ParticleSystem sparks;
        [SerializeField] private AudioSource burnAudio;
        [SerializeField] private AudioClip impactClip;
        [SerializeField] private float flightLifetime = 6f;

        private static readonly List<FlareProjectile> active = new List<FlareProjectile>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => active.Clear();

        private Rigidbody body;
        private Collider[] colliders;
        private GameObject shooter;
        private float damage, force;
        private bool landed;
        private float age, burnAge;
        private float seed;
        private float baseVolume;
        private Transform anchor;        // the body part or thing it stuck to
        private Vector3 anchorPoint;     // where on it
        private Quaternion anchorTurn;

        /// <summary>What it is stuck to (null while it flies).</summary>
        public Transform StuckTo => anchor;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            colliders = GetComponentsInChildren<Collider>();
            seed = Random.value * 100f;
            if (burnAudio != null) baseVolume = burnAudio.volume;
        }

        private void OnEnable() => active.Add(this);
        private void OnDisable() => active.Remove(this);

        public override void Launch(Vector3 velocity, GameObject shooter, float damage, float force)
        {
            this.shooter = shooter;
            this.damage = damage;
            this.force = force;
            if (shooter != null)
                foreach (Collider own in shooter.GetComponentsInChildren<Collider>())
                    foreach (Collider c in colliders)
                        Physics.IgnoreCollision(c, own);
            body.linearVelocity = velocity;

            // Too many flares: put out the oldest.
            while (active.Count > Mathf.Max(1, maxActive))
                Destroy(active[0].gameObject);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            age += dt;
            if (!landed)
            {
                if (age > flightLifetime) Destroy(gameObject);
                else if (body.linearVelocity.sqrMagnitude > 1f) transform.rotation = Quaternion.LookRotation(body.linearVelocity);
            }
            else
            {
                burnAge += dt;
                if (burnAge >= burnTime)
                {
                    Destroy(gameObject);
                    return;
                }
            }

            // Flicker, then die out over the last part of its burn.
            float life = landed ? burnAge / burnTime : 0f;
            float fade = life < fadeStart ? 1f : 1f - (life - fadeStart) / (1f - fadeStart);
            float flicker = 1f - flickerAmount * Mathf.PerlinNoise(seed, Time.time * flickerSpeed);
            if (flareLight != null) flareLight.intensity = lightIntensity * flicker * fade;
            if (burnAudio != null) burnAudio.volume = baseVolume * fade;
        }

        /// <summary>Follows what it stuck to, after the animation has moved it. Goes out when that is gone.</summary>
        private void LateUpdate()
        {
            if (!landed) return;
            if (anchor == null || !anchor.gameObject.activeInHierarchy) { Destroy(gameObject); return; }
            transform.SetPositionAndRotation(anchor.TransformPoint(anchorPoint), anchor.rotation * anchorTurn);
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (landed) return;
            landed = true;

            ContactPoint contact = collision.GetContact(0);
            Vector3 dir = body.linearVelocity.sqrMagnitude > 0.01f ? body.linearVelocity.normalized : transform.forward;

            // Stick to the very part it hit, not to the creature as a whole: when a creature dies its
            // limbs fall, but its root stays where it stood, and the flare would hang in the air there.
            bool creature = collision.collider.GetComponentInParent<Health>() != null;
            body.interpolation = RigidbodyInterpolation.None; // it would fight the following below
            body.isKinematic = true;
            body.detectCollisions = false;
            transform.position = contact.point + dir * (creature ? 0.03f : -0.04f);
            anchor = collision.collider.transform;
            anchorPoint = anchor.InverseTransformPoint(transform.position);
            anchorTurn = Quaternion.Inverse(anchor.rotation) * transform.rotation;

            if (impactClip != null) AudioSource.PlayClipAtPoint(impactClip, contact.point, 0.8f);

            IDamageable target = collision.collider.GetComponentInParent<IDamageable>();
            if (target != null && target.IsAlive)
            {
                target.TakeDamage(new DamageInfo(damage, contact.point, contact.normal, dir, force, shooter));
                Health health = collision.collider.GetComponentInParent<Health>();
                BurnEffect.Ignite(health, burnDamagePerSecond, burnDuration, shooter);
            }
            if (sparks != null) sparks.Play(true);
        }
    }
}
