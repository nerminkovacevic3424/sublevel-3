using System;
using UnityEngine;
using UnityEngine.AI;

namespace HorrorGame.AI
{
    /// <summary>
    /// Procedural animation for the placeholder bodies (no Animator needed): legs and arms
    /// swing with walking speed, the body bobs and leans into a run, breathes when still, the
    /// head twitches, and there are attack (rear back, then strike) and stagger poses.
    /// Squashes down under low ceilings so the Stalker can squeeze through the vent.
    /// The Mixamo monsters (Phase 9) use EnemyAnimatorBody instead; the brain only calls EnemyBodyBase.
    /// </summary>
    public class EnemyBody : EnemyBodyBase
    {
        [Serializable]
        public class Limb
        {
            [Tooltip("The joint the limb swings from (hip or shoulder).")]
            public Transform pivot;
            [Tooltip("Step timing in cycles (0-1). Legs on opposite sides: 0 and 0.5.")]
            public float phase;
            public float swingScale = 1f;
            [NonSerialized] public Quaternion rest;
        }

        [SerializeField] private Transform visualRoot;
        [SerializeField] private Transform torso;
        [SerializeField] private Transform head;
        [SerializeField] private Limb[] legs = new Limb[0];
        [SerializeField] private Limb[] arms = new Limb[0];

        [Header("Gait")]
        [Tooltip("Metres covered by one full step cycle.")]
        [SerializeField] private float strideLength = 1.4f;
        [SerializeField] private float legSwing = 28f;
        [SerializeField] private float armSwing = 18f;
        [SerializeField] private float bobHeight = 0.05f;
        [Tooltip("Forward lean in degrees per m/s.")]
        [SerializeField] private float leanPerSpeed = 3f;
        [Tooltip("Extra forward lean (degrees) while alert or hunting.")]
        [SerializeField] private float alertLean = 8f;

        [Header("Idle life")]
        [SerializeField] private float breatheRate = 0.3f;
        [SerializeField] private float breatheAngle = 2f;
        [SerializeField] private Vector2 twitchInterval = new Vector2(2f, 6f);
        [SerializeField] private float twitchAngle = 25f;

        [Header("Attack and stagger")]
        [SerializeField] private float attackRearAngle = 15f;
        [SerializeField] private float attackStrikeAngle = 35f;
        [Tooltip("How far the arms raise during the windup (degrees).")]
        [SerializeField] private float attackArmRaise = 110f;
        [SerializeField] private float staggerAngle = 25f;

        [Header("Low ceilings")]
        [SerializeField] private float standingHeight = 2.1f;
        [SerializeField] private LayerMask ceilingMask = 1;
        [Range(0.3f, 1f)] [SerializeField] private float minSquash = 0.5f;

        private const float StrikeTime = 0.35f;

        private NavMeshAgent agent;
        private Vector3 visualRestPosition;
        private Quaternion torsoRest, headRest;
        private float phase;
        private float moveBlend;
        private float alertBlend;
        private bool alert;

        private float attackTimer = -1f, attackWindup;
        private float staggerTimer = -1f, staggerLength;
        private Vector3 staggerLocal;

        private float twitchTimer, twitchHold;
        private Quaternion twitch = Quaternion.identity, twitchTarget = Quaternion.identity;

        private float squash = 1f, squashTarget = 1f, ceilingTimer;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            if (visualRoot != null) visualRestPosition = visualRoot.localPosition;
            if (torso != null) torsoRest = torso.localRotation;
            if (head != null) headRest = head.localRotation;
            foreach (Limb limb in legs) if (limb.pivot != null) limb.rest = limb.pivot.localRotation;
            foreach (Limb limb in arms) if (limb.pivot != null) limb.rest = limb.pivot.localRotation;
            twitchTimer = UnityEngine.Random.Range(twitchInterval.x, twitchInterval.y);
            phase = UnityEngine.Random.value;
        }

        public override void SetAlert(bool on) => alert = on;

        public override void PlayAttack(float windup)
        {
            attackWindup = Mathf.Max(windup, 0.05f);
            attackTimer = 0f;
        }

        public override void PlayStagger(Vector3 hitDirection, float duration)
        {
            staggerLocal = transform.InverseTransformDirection(hitDirection);
            staggerLength = Mathf.Max(duration, 0.1f);
            staggerTimer = 0f;
        }

        /// <summary>A small jolt for hits that don't stagger.</summary>
        public override void Flinch(Vector3 hitDirection)
        {
            if (staggerTimer >= 0f && staggerTimer < staggerLength) return;
            staggerLocal = transform.InverseTransformDirection(hitDirection) * 0.4f;
            staggerLength = 0.2f;
            staggerTimer = 0f;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;

            Vector3 velocity = agent != null && agent.isActiveAndEnabled ? agent.velocity : Vector3.zero;
            velocity.y = 0f;
            float speed = velocity.magnitude;
            phase += speed / Mathf.Max(strideLength, 0.1f) * dt;
            moveBlend = Mathf.MoveTowards(moveBlend, Mathf.Clamp01(speed / 0.8f), dt * 4f);
            alertBlend = Mathf.MoveTowards(alertBlend, alert ? 1f : 0f, dt * 2f);

            // Attack: rear back over the windup, strike, then ease out.
            float rear = 0f, strike = 0f;
            if (attackTimer >= 0f)
            {
                attackTimer += dt;
                if (attackTimer < attackWindup) rear = attackTimer / attackWindup;
                else
                {
                    float u = (attackTimer - attackWindup) / StrikeTime;
                    strike = Mathf.Clamp01(1f - u);
                    if (u >= 1f) attackTimer = -1f;
                }
            }

            // Stagger: snap in, ease out.
            float pitchHit = 0f, rollHit = 0f;
            if (staggerTimer >= 0f)
            {
                staggerTimer += dt;
                float w = staggerTimer < 0.08f ? staggerTimer / 0.08f : 1f - (staggerTimer - 0.08f) / Mathf.Max(staggerLength - 0.08f, 0.01f);
                w = Mathf.Clamp01(w);
                pitchHit = staggerLocal.z * staggerAngle * w;
                rollHit = -staggerLocal.x * staggerAngle * w;
                if (staggerTimer >= staggerLength) staggerTimer = -1f;
            }

            // Legs.
            foreach (Limb limb in legs)
            {
                if (limb.pivot == null) continue;
                float swing = Mathf.Sin((phase + limb.phase) * Mathf.PI * 2f) * legSwing * limb.swingScale * moveBlend;
                limb.pivot.localRotation = limb.rest * Quaternion.Euler(swing, 0f, 0f);
            }

            // Arms: swing while walking, raise forward-up in the windup, slam down on the strike.
            float armAttack = -attackArmRaise * rear - 30f * strike;
            foreach (Limb limb in arms)
            {
                if (limb.pivot == null) continue;
                float swing = Mathf.Sin((phase + limb.phase) * Mathf.PI * 2f) * armSwing * limb.swingScale * moveBlend;
                limb.pivot.localRotation = limb.rest * Quaternion.Euler(swing * (1f - rear) + armAttack, 0f, 0f);
            }

            // Torso: lean into speed and alertness, breathe, attack and stagger.
            if (torso != null)
            {
                float breathe = Mathf.Sin(Time.time * breatheRate * Mathf.PI * 2f) * breatheAngle * (1f - moveBlend * 0.7f);
                float lean = speed * leanPerSpeed + alertBlend * alertLean - attackRearAngle * rear + attackStrikeAngle * strike;
                torso.localRotation = torsoRest * Quaternion.Euler(lean + breathe + pitchHit, 0f, rollHit);
            }

            // Head twitches (more often when alert).
            if (head != null)
            {
                twitchTimer -= dt * (1f + alertBlend);
                if (twitchTimer <= 0f)
                {
                    twitchTimer = UnityEngine.Random.Range(twitchInterval.x, twitchInterval.y);
                    twitchTarget = Quaternion.Euler(UnityEngine.Random.Range(-1f, 1f) * twitchAngle,
                        UnityEngine.Random.Range(-1f, 1f) * twitchAngle, UnityEngine.Random.Range(-1f, 1f) * twitchAngle * 0.6f);
                    twitchHold = UnityEngine.Random.Range(0.1f, 0.35f);
                }
                twitchHold -= dt;
                if (twitchHold <= 0f) twitchTarget = Quaternion.identity;
                twitch = Quaternion.Slerp(twitch, twitchTarget, 1f - Mathf.Exp(-25f * dt));
                head.localRotation = headRest * twitch;
            }

            // Bob and squash under low ceilings.
            UpdateCeiling(dt);
            if (visualRoot != null)
            {
                float bob = Mathf.Abs(Mathf.Sin(phase * Mathf.PI * 2f)) * bobHeight * moveBlend;
                visualRoot.localPosition = visualRestPosition + Vector3.up * bob;
                visualRoot.localScale = new Vector3(1f, squash, 1f);
            }
        }

        private void UpdateCeiling(float dt)
        {
            ceilingTimer -= dt;
            if (ceilingTimer <= 0f)
            {
                ceilingTimer = 0.2f;
                Vector3 origin = transform.position + Vector3.up * 0.2f;
                squashTarget = Physics.Raycast(origin, Vector3.up, out RaycastHit hit, standingHeight, ceilingMask, QueryTriggerInteraction.Ignore)
                    ? Mathf.Clamp((hit.distance + 0.15f) / standingHeight, minSquash, 1f)
                    : 1f;
            }
            squash = Mathf.MoveTowards(squash, squashTarget, dt * 2.5f);
        }
    }
}
