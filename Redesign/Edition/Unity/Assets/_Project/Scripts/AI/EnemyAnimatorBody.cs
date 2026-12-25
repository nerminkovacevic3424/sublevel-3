using UnityEngine;
using UnityEngine.AI;

namespace HorrorGame.AI
{
    /// <summary>
    /// Drives a rigged (Mixamo) monster's Animator from the AI:
    /// - Base layer: "Locomotion0.." (blend trees on Speed: idle / walk / run), "Crawl" (same,
    ///   crawling - used under low ceilings), "Hit0.." and full-body "Attack0..".
    ///   Steps are played at the speed the monster really moves ("Pace"), so its feet grip the floor.
    ///   Each monster picks one way of moving and changes it now and then; no two keep in step.
    /// - "Upper" layer (spine, arms, head only): "Attack" and "Scream", so it can claw or
    ///   shriek while its legs keep running. The layer fades in only while one is playing.
    /// Attacks are time-stretched so the blow lands exactly when the AI deals damage.
    /// On death the brain disables this, which stops the Animator and lets the ragdoll fall.
    /// </summary>
    public class EnemyAnimatorBody : EnemyBodyBase
    {
        private static readonly int SpeedParam = Animator.StringToHash("Speed");
        private static readonly int PaceParam = Animator.StringToHash("Pace");
        private static readonly int AttackSpeedParam = Animator.StringToHash("AttackSpeed");
        private static readonly int HitSpeedParam = Animator.StringToHash("HitSpeed");
        private static readonly int CrawlState = Animator.StringToHash("Crawl");

        [SerializeField] private Animator animator;

        [Header("Ways of moving")]
        [Tooltip("Per Locomotion state: how fast its walk (x) and its run (y) clip really travel, in m/s.")]
        [SerializeField] private Vector2[] gaits = { new Vector2(1f, 3f) };
        [SerializeField] private Vector2 crawlGait = new Vector2(0.5f, 2f);
        [Tooltip("Random seconds before it changes to another one.")]
        [SerializeField] private Vector2 gaitChange = new Vector2(7f, 18f);
        [Tooltip("Below this speed (m/s) it stands still.")]
        [SerializeField] private float standingSpeed = 0.12f;

        [Header("Clips (timing is read from them)")]
        [SerializeField] private AnimationClip[] attackClips = new AnimationClip[0];
        [Tooltip("Where in each attack clip the blow lands (0-1).")]
        [SerializeField] private float[] attackHits = new float[0];
        [Tooltip("Attack with the upper body only, so it can strike on the move.")]
        [SerializeField] private bool attackUpperBody = true;
        [Tooltip("Fastest the attack clip may play; shorter wind-ups skip the start of the clip instead.")]
        [SerializeField] private float maxAttackSpeed = 1.6f;
        [SerializeField] private AnimationClip[] hitClips = new AnimationClip[0];
        [SerializeField] private AnimationClip[] screamClips = new AnimationClip[0];

        [Header("Low ceilings")]
        [Tooltip("Drop to a crawl where the ceiling is lower than it is tall (needs a Crawl state).")]
        [SerializeField] private bool crawlUnderLowCeilings;
        [SerializeField] private float standingHeight = 2f;
        [SerializeField] private LayerMask ceilingMask = 1;

        [Header("Keeping a crawl on the floor")]
        [Tooltip("This monster only ever crawls.")]
        [SerializeField] private bool alwaysCrawls;
        [Tooltip("Height of the lowest joint above the floor while crawling (metres).")]
        [SerializeField] private float crawlClearance = 0.05f;
        [Tooltip("How quickly the body follows the floor.")]
        [SerializeField] private float groundFollow = 30f;

        [Header("Screams")]
        [Tooltip("Chance of a scream when it first notices something.")]
        [Range(0f, 1f)] [SerializeField] private float screamChance = 0.75f;
        [SerializeField] private float screamCooldown = 12f;

        [Header("Blending")]
        [SerializeField] private float crossFade = 0.18f;
        [SerializeField] private float upperFadeSpeed = 7f;

        private NavMeshAgent agent;
        private int upperLayer = -1;
        private float upperWeightTarget, upperTimer;
        private float baseTimer; // > 0 while a full-body one-shot (hit, attack) plays
        private bool crawling, lowCeiling, alert;
        private float ceilingTimer, nextScream, gaitTimer;
        private int gait, lastAttack = -1, lastHit = -1, lastScream = -1;
        private int[] locomotionStates, attackStates, hitStates, screamStates;

        /// <summary>The clip speed it is playing at, against the speed it moves at (used by the tests).</summary>
        public float StepSpeed { get; private set; }
        /// <summary>The model's middle, which has to stay over the agent.</summary>
        public Transform Hips { get; private set; }
        public int GaitIndex => gait;
        /// <summary>A shuffler shuffles: it never hurries its walk by more than this.</summary>
        public override float CalmSpeed => gaits[gait].x * WalkStretch;
        private const float WalkStretch = 1.7f, RunStretch = 0.6f;

        // The joints that can touch the floor while crawling.
        private static readonly HumanBodyBones[] ContactBones =
        {
            HumanBodyBones.LeftHand, HumanBodyBones.RightHand, HumanBodyBones.LeftLowerArm, HumanBodyBones.RightLowerArm,
            HumanBodyBones.LeftMiddleDistal, HumanBodyBones.RightMiddleDistal, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot,
            HumanBodyBones.LeftToes, HumanBodyBones.RightToes, HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg,
            HumanBodyBones.Hips, HumanBodyBones.Chest, HumanBodyBones.Head
        };
        private readonly System.Collections.Generic.List<Transform> contacts = new System.Collections.Generic.List<Transform>();
        private float groundOffset, standUpTimer;

        private void Awake()
        {
            agent = GetComponentInParent<NavMeshAgent>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (animator == null) return;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            upperLayer = animator.GetLayerIndex("Upper");
            locomotionStates = States("Locomotion", gaits.Length);
            attackStates = States("Attack", attackClips.Length);
            hitStates = States("Hit", hitClips.Length);
            screamStates = States("Scream", screamClips.Length);
            gait = Random.Range(0, gaits.Length);
            gaitTimer = Random.Range(gaitChange.x, gaitChange.y);
            if (animator.isHuman) Hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            if ((!alwaysCrawls && !crawlUnderLowCeilings) || !animator.isHuman) return;
            foreach (HumanBodyBones bone in ContactBones)
            {
                Transform joint = animator.GetBoneTransform(bone);
                if (joint != null) contacts.Add(joint);
            }
        }

        private static int[] States(string name, int count)
        {
            var ids = new int[count];
            for (int i = 0; i < count; i++) ids[i] = Animator.StringToHash(name + i);
            return ids;
        }

        /// <summary>Any of them but the last one.</summary>
        private static int Pick(int count, ref int last)
        {
            int i = Random.Range(0, count);
            if (i == last && count > 1) i = (i + Random.Range(1, count)) % count;
            return last = i;
        }

        /// <summary>
        /// The crawl clip rises and sinks by most of a metre over its cycle. Move the model so that
        /// its lowest joint stays on the floor. Runs after the Animator has posed the bones.
        /// </summary>
        private Transform skull, thorax;
        private float attention;
        private void LateUpdate()
        {
            // Humanoid pose is evaluated anew by Mecanim before this additive layer.
            if (animator != null && animator.isActiveAndEnabled && animator.isHuman &&
                animator.cullingMode == AnimatorCullingMode.AlwaysAnimate && Time.deltaTime > 0)
            {
                if (!skull) skull = animator.GetBoneTransform(HumanBodyBones.Head);
                if (!thorax) thorax = animator.GetBoneTransform(HumanBodyBones.Chest);
                float t = Time.time + GetEntityId().GetHashCode()%79;
                float breath = Mathf.Sin(t*3.5f) + .33f*Mathf.Sin(t*7f);
                float snap = (float)System.Math.Tanh(4f*Mathf.Sin(t*1.33f + Mathf.Cos(.8f*t)));
                attention = Mathf.MoveTowards(attention,alert ? 1f:0f,Time.deltaTime*4);
                float strength = (baseTimer>0 || upperTimer>0) ? .18f:1f;
                if (skull) skull.localRotation *= Quaternion.Euler(
                    new Vector3(4f*breath - 7f*attention, snap*(13f-10f*attention), snap*8f+3f*Mathf.Cos(t*2))*strength);
                if (thorax && !crawling && !alwaysCrawls) thorax.localRotation *= Quaternion.Euler(
                    new Vector3(2f*breath+5f*attention,3f*Mathf.Sin(t*2.2f),-snap*3f)*strength);
            }
            if (contacts.Count == 0 || (!alwaysCrawls && !crawling && groundOffset == 0f && standUpTimer <= 0f)) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Transform model = animator.transform;
            float target = 0f;
            // Standing up still shows some of the crawl until the blend is over.
            standUpTimer = crawling ? crossFade + 0.1f : standUpTimer - dt;
            if (alwaysCrawls || standUpTimer > 0f)
            {
                float lowest = float.MaxValue;
                for (int i = 0; i < contacts.Count; i++) lowest = Mathf.Min(lowest, contacts[i].position.y);
                float floor = agent != null ? agent.transform.position.y : transform.position.y;
                target = Mathf.Clamp(crawlClearance - (lowest - groundOffset - floor), -1f, 1f);
            }
            // Rising out of the floor is urgent, settling down onto it is not.
            float rate = target > groundOffset ? groundFollow * 2.5f : groundFollow;
            // The clip jumps where it loops: cancel that in the same frame. Everything else is eased.
            bool jumped = Mathf.Abs(target - groundOffset) > 0.12f;
            groundOffset = jumped ? target : Mathf.Lerp(groundOffset, target, 1f - Mathf.Exp(-rate * dt));
            if (Mathf.Abs(groundOffset) < 0.001f && target == 0f) groundOffset = 0f;
            Vector3 p = model.localPosition;
            p.y = groundOffset;
            model.localPosition = p;
        }

        private void OnEnable()
        {
            if (animator == null) return;
            animator.enabled = true;
            if (locomotionStates != null && animator.isActiveAndEnabled) animator.Play(locomotionStates[gait], 0, Random.value);
        }

        // Disabled on death: freeze the Animator so the ragdoll owns the bones.
        private void OnDisable()
        {
            if (animator != null) animator.enabled = false;
        }

        private void Update()
        {
            if (animator == null) return;
            float dt = Time.deltaTime;

            Vector3 v = agent != null && agent.isActiveAndEnabled ? agent.velocity : Vector3.zero;
            v.y = 0f;
            Move(v.magnitude, dt);

            if (crawlUnderLowCeilings) CheckCeiling(dt);

            if (baseTimer > 0f)
            {
                baseTimer -= dt;
                if (baseTimer <= 0f) ReturnToLocomotion();
            }
            else if (lowCeiling != crawling)
            {
                crawling = lowCeiling;
                ReturnToLocomotion();
            }

            if (upperLayer >= 0)
            {
                if (upperTimer > 0f)
                {
                    upperTimer -= dt;
                    if (upperTimer <= 0f) upperWeightTarget = 0f;
                }
                float w = Mathf.MoveTowards(animator.GetLayerWeight(upperLayer), upperWeightTarget, upperFadeSpeed * dt);
                animator.SetLayerWeight(upperLayer, w);
            }
        }

        /// <summary>
        /// Chooses the clip by speed, then plays it exactly as fast as the floor passes: the walk up to a
        /// brisk walk, the run from a jog on, and a mix only in between.
        /// </summary>
        private void Move(float speed, float dt)
        {
            Vector2 natural = crawling ? crawlGait : gaits[gait];
            float clip = 0f, pace = 1f;
            if (speed > standingSpeed)
            {
                clip = speed <= natural.x * WalkStretch * 1.05f ? natural.x : speed >= natural.y * RunStretch ? natural.y : speed;
                pace = Mathf.Clamp(speed / clip, 0.35f, 2.2f);
            }
            StepSpeed = clip * pace;
            animator.SetFloat(SpeedParam, clip, 0.1f, dt);
            animator.SetFloat(PaceParam, pace, 0.08f, dt);

            gaitTimer -= dt;
            if (gaitTimer > 0f || baseTimer > 0f || crawling || gaits.Length < 2) return;
            gaitTimer = Random.Range(gaitChange.x, gaitChange.y);
            gait = (gait + Random.Range(1, gaits.Length)) % gaits.Length;
            animator.CrossFadeInFixedTime(locomotionStates[gait], 0.45f, 0);
        }

        public override void SetAlert(bool on)
        {
            if (animator != null && on && !alert && screamClips.Length > 0 && upperLayer >= 0 && !crawling &&
                Time.time >= nextScream && Random.value < screamChance)
            {
                nextScream = Time.time + screamCooldown;
                int i = Pick(screamClips.Length, ref lastScream);
                animator.CrossFadeInFixedTime(screamStates[i], 0.12f, upperLayer, 0f);
                upperWeightTarget = 1f;
                upperTimer = screamClips[i].length * 0.9f;
            }
            alert = on;
        }

        public override void PlayAttack(float windup)
        {
            if (animator == null || attackClips.Length == 0) return;
            int pick = Pick(attackClips.Length, ref lastAttack);
            AnimationClip attackClip = attackClips[pick];
            int attackState = attackStates[pick];
            // Line the clip's strike frame up with the AI's damage moment: speed it up a little
            // at most (fast-forwarded Mixamo clips look spasmodic), and for very short wind-ups
            // skip the start of the clip instead.
            float hitTime = attackClip.length * attackHits[pick];
            windup = Mathf.Max(windup, 0.05f);
            float speed = Mathf.Clamp(hitTime / windup, 0.6f, maxAttackSpeed);
            float offset = Mathf.Clamp(hitTime - windup * speed, 0f, hitTime * 0.8f); // clip seconds to skip
            animator.SetFloat(AttackSpeedParam, speed);
            float duration = (attackClip.length - offset) / speed;

            if (attackUpperBody && upperLayer >= 0 && !crawling)
            {
                animator.CrossFadeInFixedTime(attackState, 0.06f, upperLayer, offset);
                upperWeightTarget = 1f;
                upperTimer = duration * 0.92f;
            }
            else
            {
                animator.CrossFadeInFixedTime(attackState, 0.06f, 0, offset);
                baseTimer = duration * 0.92f;
            }
        }

        public override void PlayStagger(Vector3 hitDirection, float duration)
        {
            if (animator == null || hitClips.Length == 0 || crawling) return;
            upperWeightTarget = 0f; // a hard hit interrupts claws and screams
            upperTimer = 0f;
            animator.SetFloat(HitSpeedParam, 1.25f);
            animator.CrossFadeInFixedTime(hitStates[Pick(hitClips.Length, ref lastHit)], 0.06f, 0, 0f);
            baseTimer = Mathf.Max(duration, 0.25f);
        }

        public override void Flinch(Vector3 hitDirection)
        {
            if (animator == null || hitClips.Length == 0 || crawling || baseTimer > 0f) return;
            animator.SetFloat(HitSpeedParam, 1.9f);
            animator.CrossFadeInFixedTime(hitStates[Pick(hitClips.Length, ref lastHit)], 0.05f, 0, 0f);
            baseTimer = 0.22f; // just the jolt, then back to moving
        }

        private void ReturnToLocomotion()
        {
            baseTimer = 0f;
            animator.CrossFadeInFixedTime(crawling ? CrawlState : locomotionStates[gait], crossFade, 0);
        }

        private void CheckCeiling(float dt)
        {
            ceilingTimer -= dt;
            if (ceilingTimer > 0f) return;
            ceilingTimer = 0.2f;
            Vector3 origin = transform.position + Vector3.up * 0.2f;
            lowCeiling = Physics.Raycast(origin, Vector3.up, standingHeight - 0.2f, ceilingMask, QueryTriggerInteraction.Ignore);
        }
    }
}
