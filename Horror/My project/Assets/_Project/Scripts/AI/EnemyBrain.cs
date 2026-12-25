using System;
using System.Collections.Generic;
using HorrorGame.Combat;
using HorrorGame.Fear;
using HorrorGame.Interaction;
using UnityEngine;
using UnityEngine.AI;

namespace HorrorGame.AI
{
    /// <summary>
    /// The enemy's state machine: Idle → Wander → Investigate → Chase → Attack → Search,
    /// plus Stagger when hit hard. Each state is its own class (AI/States); this component
    /// owns them, ticks the current one and offers movement helpers. Getting shot alerts it
    /// at once; death hands the body to the ragdoll.
    /// Needs a NavMesh at runtime: the Phase 4 builder adds a RuntimeNavMesh to the scene.
    /// In the Scene view (Play mode) each enemy shows its state and awareness above its head.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent), typeof(Health), typeof(EnemyPerception))]
    public class EnemyBrain : MonoBehaviour
    {
        [SerializeField] private EnemyData data;
        [Tooltip("Off: it stays where it is (asleep, lurking) until it sees or hears something.")]
        [SerializeField] private bool wanders = true;
        [Tooltip("Optional: walks between these in order instead of wandering randomly.")]
        [SerializeField] private Transform[] patrolPoints;

        [Header("Parts (optional)")]
        [SerializeField] private EnemyAudio enemyAudio;
        [SerializeField] private EnemyBodyBase body;
        [SerializeField] private EnemyRagdoll ragdoll;
        [SerializeField] private FearSource fearSource;

        private NavMeshAgent agent;
        private Health health;
        private EnemyPerception perception;
        private bool running;
        private float nextStaggerTime;
        private float baseFear;
        private Vector3 lastPosition;

        public EnemyData Data => data;
        public NavMeshAgent Agent => agent;
        public EnemyPerception Perception => perception;
        public EnemyAudio Audio => enemyAudio;
        public EnemyBodyBase Body => body;
        public bool Wanders => wanders;
        public IReadOnlyList<Transform> PatrolPoints => patrolPoints ?? Array.Empty<Transform>();
        public int NextPatrolIndex { get; set; }
        /// <summary>Where it started; it wanders around here.</summary>
        public Vector3 Home { get; private set; }
        public bool IsDead { get; private set; }
        public EnemyState CurrentState { get; private set; }
        public Vector3 LastKnownPlayerPosition { get; set; }
        public float NextAttackTime { get; set; }
        public DamageInfo LastDamage { get; private set; }

        public IdleState Idle { get; private set; }
        public WanderState Wander { get; private set; }
        public InvestigateState Investigate { get; private set; }
        public ChaseState Chase { get; private set; }
        public AttackState Attack { get; private set; }
        public SearchState Search { get; private set; }
        public StaggerState Stagger { get; private set; }
        public CalmedState Calmed { get; private set; }
        private float calmableFrom;

        /// <summary>Raised on every state change (null when it dies).</summary>
        public event Action<EnemyState> StateChanged;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            health = GetComponent<Health>();
            perception = GetComponent<EnemyPerception>();

            Idle = new IdleState(this);
            Wander = new WanderState(this);
            Investigate = new InvestigateState(this);
            Chase = new ChaseState(this);
            Attack = new AttackState(this);
            Search = new SearchState(this);
            Stagger = new StaggerState(this);
            Calmed = new CalmedState(this);

            Home = transform.position;
            if (data == null)
            {
                Debug.LogWarning($"{name}: EnemyBrain has no EnemyData.", this);
                enabled = false;
                return;
            }

            health.SetMax(data.maxHealth);
            agent.enabled = false; // turned on in Start, once the runtime NavMesh exists
            agent.speed = data.walkSpeed;
            agent.acceleration = data.acceleration;
            agent.angularSpeed = data.angularSpeed;
            agent.radius = data.agentRadius;
            agent.height = data.agentHeight;
            agent.stoppingDistance = data.attackRange * 0.6f;
            agent.autoBraking = true;

            if (fearSource != null) baseFear = fearSource.FearPerSecond;
        }

        private void OnEnable()
        {
            EnemyRegistry.Add(this);
            health.Damaged += OnDamaged;
            health.Died += OnDied;
        }

        private void OnDisable()
        {
            EnemyRegistry.Remove(this);
            health.Damaged -= OnDamaged;
            health.Died -= OnDied;
        }

        private void Start()
        {
            if (!PlaceOnNavMesh()) return;
            ChangeState(Idle);
        }

        private void Update()
        {
            if (IsDead || CurrentState == null) return;
            UpdateSpeed();
            CurrentState.Tick(Time.deltaTime);
            GuardDoor();
            KeepApart();

            if (fearSource != null)
            {
                bool hunting = CurrentState == Chase || CurrentState == Attack;
                fearSource.FearPerSecond = baseFear * (hunting ? data.chaseFearMultiplier : 1f);
            }
        }

        public void ChangeState(EnemyState next)
        {
            if (IsDead) return;
            CurrentState?.Exit();
            CurrentState = next;
            StateChanged?.Invoke(next);
            next?.Enter();
        }

        /// <summary>Somebody hums to it. Those who listened stop and listen again, for a while; not twice in a row.</summary>
        public bool Calm(float seconds, float rest)
        {
            if (!data.listens || IsDead || CurrentState == null || CurrentState == Attack || CurrentState == Stagger) return false;
            if (CurrentState != Calmed && Time.time < calmableFrom) return false;
            if (CurrentState != Calmed) calmableFrom = Time.time + rest;
            Calmed.Seconds = seconds;
            if (CurrentState != Calmed) ChangeState(Calmed);
            return true;
        }

        // ------------------------------------------------------------- movement

        public void MoveTo(Vector3 destination, bool run)
        {
            if (!agent.isActiveAndEnabled || !agent.isOnNavMesh) return;
            running = run;
            agent.isStopped = false;
            agent.SetDestination(destination);
            UpdateSpeed();
        }

        public void Stop()
        {
            running = false;
            if (!agent.isActiveAndEnabled || !agent.isOnNavMesh) return;
            agent.isStopped = true;
            agent.ResetPath();
        }

        public bool HasArrived =>
            agent.isActiveAndEnabled && agent.isOnNavMesh && !agent.pathPending &&
            (!agent.hasPath || agent.remainingDistance <= agent.stoppingDistance + 0.15f);

        public bool PathFailed =>
            agent.isActiveAndEnabled && agent.isOnNavMesh && !agent.pathPending &&
            agent.pathStatus == NavMeshPathStatus.PathInvalid;

        /// <summary>Turns (on the spot) towards a point at the enemy's turn speed.</summary>
        public void FaceTowards(Vector3 point, float deltaTime, float speedScale = 1f)
        {
            Vector3 direction = point - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction),
                data.angularSpeed * speedScale * deltaTime);
        }

        /// <summary>Moves directly (no pathfinding), staying on the NavMesh. For lunges and knockback.</summary>
        public void Nudge(Vector3 offset)
        {
            if (!agent.isActiveAndEnabled || !agent.isOnNavMesh) return;
            float distance = offset.magnitude;
            if (distance < 0.0001f) return;
            // The NavMesh runs under closed doors, so check for solid things too.
            if (Physics.SphereCast(perception.BodyPoint, 0.12f, offset / distance, out RaycastHit hit,
                    distance + data.agentRadius, perception.OcclusionMask, QueryTriggerInteraction.Ignore))
            {
                float room = hit.distance - data.agentRadius;
                if (room <= 0f) return;
                offset *= Mathf.Min(1f, room / distance);
            }
            agent.Move(offset);
        }

        /// <summary>
        /// The NavMesh continues under closed doors (so paths can go through them), but the body
        /// must not: it stops in front of the door and beats on it until it bursts open
        /// (or, if it can't open doors, stays outside).
        /// </summary>
        private void GuardDoor()
        {
            if (!agent.isActiveAndEnabled || !agent.isOnNavMesh) return;
            Vector3 heading = agent.desiredVelocity;
            heading.y = 0f;
            if (heading.sqrMagnitude > 0.01f &&
                Physics.SphereCast(perception.BodyPoint, 0.12f, heading.normalized, out RaycastHit hit,
                    data.agentRadius + 0.3f, perception.OcclusionMask, QueryTriggerInteraction.Ignore))
            {
                Door door = hit.collider.GetComponentInParent<Door>();
                if (door != null && !door.IsOpen)
                {
                    agent.velocity = Vector3.zero;
                    agent.nextPosition = lastPosition;
                    FaceTowards(hit.point, Time.deltaTime);
                    if (data.canOpenDoors) door.EnemyPush(transform.position, data.doorBreakTime);
                    else
                    {
                        // Can't work a door: scratch at it while it hunts, otherwise give up and go elsewhere.
                        if (CurrentState == Chase || CurrentState == Search) door.EnemyScratch();
                        if (CurrentState != Chase && CurrentState != Attack) Stop();
                    }
                }
            }
            lastPosition = agent.nextPosition;
        }

        /// <summary>Doesn't stand inside the player.</summary>
        /// <summary>Puts it somewhere else at once (out of sight, between two events).</summary>
        public void Warp(Vector3 to, float yaw)
        {
            if (!NavMesh.SamplePosition(to, out NavMeshHit hit, 2f, NavMesh.AllAreas)) { Debug.LogWarning($"{name}: no floor at {to}."); return; }
            if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh) agent.Warp(hit.position); else transform.position = hit.position;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            Home = hit.position;
            lastPosition = hit.position;
        }

        private void KeepApart()
        {
            PlayerTarget target = PlayerTarget.Current;
            if (target == null || !target.IsAlive) return;
            Vector3 away = transform.position - target.Position;
            if (Mathf.Abs(away.y) > 1.5f) return;
            away.y = 0f;
            float distance = away.magnitude, wanted = data.agentRadius + 0.4f;
            if (distance >= wanted || distance < 0.001f) return;
            Nudge(away / distance * Mathf.Min(wanted - distance, 3f * Time.deltaTime));
        }

        /// <summary>A random reachable point on the NavMesh within a radius.</summary>
        public bool TryRandomPoint(Vector3 centre, float radius, out Vector3 point)
        {
            for (int i = 0; i < 8; i++)
            {
                Vector2 offset = UnityEngine.Random.insideUnitCircle * radius;
                Vector3 candidate = centre + new Vector3(offset.x, 0f, offset.y);
                if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 1.5f, NavMesh.AllAreas) &&
                    Mathf.Abs(hit.position.y - centre.y) < 1.2f) // stay on the same floor
                {
                    point = hit.position;
                    return true;
                }
            }
            point = centre;
            return false;
        }

        private void UpdateSpeed()
        {
            float speed = running ? data.runSpeed : body != null ? Mathf.Min(data.walkSpeed, body.CalmSpeed) : data.walkSpeed;
            if (running && perception.IsWatched) speed *= data.watchedSpeedMultiplier;
            agent.speed = speed;
        }

        private bool PlaceOnNavMesh()
        {
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 3f, NavMesh.AllAreas))
            {
                transform.position = hit.position;
                Home = hit.position;
                agent.enabled = true;
                lastPosition = hit.position;
                return true;
            }
            Debug.LogWarning($"{name}: no NavMesh nearby, so it can't move. Run the Phase 4 builder " +
                             "(it adds a RuntimeNavMesh) or make sure the level is inside the RuntimeNavMesh box.", this);
            enabled = false;
            return false;
        }

        // ------------------------------------------------------- damage & death

        private void OnDamaged(DamageInfo info)
        {
            LastDamage = info;
            if (IsDead || !health.IsAlive) return; // the killing blow is handled in OnDied

            enemyAudio?.PlayHurt();
            body?.Flinch(info.Direction);

            // Getting hurt gives the player away.
            PlayerTarget target = PlayerTarget.Current;
            Vector3 from = target != null ? target.Position : info.Point - info.Direction * 5f;
            perception.Alert(from);
            LastKnownPlayerPosition = from;

            if (info.Amount >= data.staggerDamage && Time.time >= nextStaggerTime)
            {
                nextStaggerTime = Time.time + data.staggerCooldown;
                Stagger.SetHit(info.Direction);
                ChangeState(Stagger);
            }
            else if (CurrentState != Chase && CurrentState != Attack && CurrentState != Stagger)
            {
                ChangeState(Chase);
            }
        }

        private void OnDied()
        {
            CurrentState?.Exit();
            CurrentState = null;
            IsDead = true;
            StateChanged?.Invoke(null);

            Vector3 velocity = agent.isActiveAndEnabled ? agent.velocity : Vector3.zero;
            agent.enabled = false;
            perception.enabled = false;
            if (fearSource != null) fearSource.enabled = false;
            if (body != null) body.enabled = false;
            enemyAudio?.PlayDeath();
            if (ragdoll != null) ragdoll.Activate(LastDamage, data.deathForceMultiplier, velocity);
            if (data.corpseLifetime > 0f) Destroy(gameObject, data.corpseLifetime);
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            if (!Application.isPlaying || data == null) return;
            string label = IsDead ? "Dead" : CurrentState != null ? CurrentState.Name : "-";
            if (!IsDead && perception != null) label += $"  {perception.Awareness:0.00}";
            UnityEditor.Handles.Label(transform.position + Vector3.up * (data.agentHeight + 0.4f), label);

            if (CurrentState == Chase || CurrentState == Search)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawLine(transform.position + Vector3.up * 0.2f, LastKnownPlayerPosition + Vector3.up * 0.2f);
            }
        }
#endif
    }
}
