using UnityEngine;

namespace HorrorGame.AI
{
    /// <summary>
    /// An enemy's eyes and ears.
    /// Sight is checked a few times a second (not every frame): distance, vision cone and one
    /// or two Linecasts. Range shrinks when the player is in the dark or crouching and grows
    /// when their flashlight is on. Seeing the player builds Awareness (faster up close);
    /// at 1 the enemy is sure and chases.
    /// Hearing listens to NoiseSystem: a noise is heard if it is within its radius x hearing,
    /// halved through walls. The loudest unheard noise waits for the brain to collect it.
    /// Also tracks whether the player is looking straight at it (the Stalker uses this).
    /// </summary>
    public class EnemyPerception : MonoBehaviour, INoiseListener
    {
        [Tooltip("Where it sees and hears from.")]
        [SerializeField] private Transform eye;
        [Tooltip("What blocks sight and sound. Exclude Player, Enemy and Corpse layers.")]
        [SerializeField] private LayerMask occlusionMask = ~0;
        [Tooltip("Seconds between sight checks.")]
        [SerializeField] private float tickInterval = 0.15f;

        private EnemyData data;
        private float elapsed;

        private bool hasNoise;
        private Vector3 noisePosition;
        private float noiseLoudness;

        /// <summary>0 = unaware, 1 = certain the player is there.</summary>
        public float Awareness { get; private set; }
        public bool CanSeePlayer { get; private set; }
        /// <summary>The player is looking straight at it with nothing in between.</summary>
        public bool IsWatched { get; private set; }
        /// <summary>It watched the player climb into the hiding spot they are in now.</summary>
        public bool SawHiding { get; set; }
        public Vector3 LastSeenPosition { get; private set; }
        public float LastSeenTime { get; private set; } = float.NegativeInfinity;
        public Transform Eye => eye != null ? eye : transform;
        public LayerMask OcclusionMask => occlusionMask;

        private void Awake()
        {
            var brain = GetComponent<EnemyBrain>();
            data = brain != null ? brain.Data : null;
            if (data == null)
            {
                Debug.LogWarning($"{name}: EnemyPerception needs an EnemyBrain with EnemyData.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            NoiseSystem.Register(this);
            elapsed = Random.Range(0f, tickInterval); // spread enemies' checks over different frames
        }

        private void OnDisable()
        {
            NoiseSystem.Unregister(this);
            CanSeePlayer = false;
            IsWatched = false;
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            if (elapsed < tickInterval) return;
            Sense(elapsed);
            elapsed = 0f;
        }

        /// <summary>Makes it fully aware of the player at a position (e.g. when shot).</summary>
        public void Alert(Vector3 playerPosition)
        {
            Awareness = 1f;
            LastSeenPosition = playerPosition;
            LastSeenTime = Time.time;
        }

        /// <summary>Takes the loudest noise heard since the last call, if any.</summary>
        public bool TryConsumeNoise(out Vector3 position, out float loudness)
        {
            position = noisePosition;
            loudness = noiseLoudness;
            if (!hasNoise) return false;
            hasNoise = false;
            noiseLoudness = 0f;
            return true;
        }

        /// <summary>A point inside its body, straight above its feet (the head can poke through a thin door; this can't).</summary>
        public Vector3 BodyPoint =>
            transform.position + Vector3.up * (data != null ? Mathf.Min(data.agentHeight * 0.5f, 1f) : 0.5f);

        /// <summary>True if nothing solid is between its eye and the point.</summary>
        public bool HasLineOfSight(Vector3 point)
        {
            Vector3 body = BodyPoint, from = Eye.position;
            // The eyes sit ahead of the body: if something is between the two they are stuck through a door or wall.
            if (Blocked(body, from)) from = body;
            return !Blocked(from, point);
        }

        /// <summary>True if its arms could reach the point: nothing solid between its body and there.</summary>
        public bool HasClearReach(Vector3 point) => !Blocked(BodyPoint, point) && HasLineOfSight(point);

        private bool Blocked(Vector3 from, Vector3 to) =>
            Physics.Linecast(from, to, occlusionMask, QueryTriggerInteraction.Ignore);

        // ------------------------------------------------------------------ sight

        private void Sense(float deltaTime)
        {
            PlayerTarget target = PlayerTarget.Current;
            if (target == null || !target.IsAlive)
            {
                CanSeePlayer = false;
                IsWatched = false;
                Awareness = Mathf.MoveTowards(Awareness, 0f, data.awarenessDecay * deltaTime);
                return;
            }

            if (target.IsHidden)
            {
                // Out of sight, unless it knows which door is shut.
                CanSeePlayer = SawHiding;
                IsWatched = false;
                if (SawHiding) { Awareness = 1f; LastSeenPosition = target.Position; LastSeenTime = Time.time; }
                else Awareness = Mathf.MoveTowards(Awareness, 0f, data.awarenessDecay * deltaTime);
                return;
            }

            Vector3 eyePosition = Eye.position;
            Vector3 toTarget = target.Center - eyePosition;
            float distance = toTarget.magnitude;
            float range = SightRange(target);

            bool close = distance <= data.proximityRadius;
            bool inCone = distance <= range && Vector3.Angle(Eye.forward, toTarget) <= data.sightAngle * 0.5f;
            bool inBeam = data.noticesFlashlightBeam && target.FlashlightOn && distance <= data.flashlightNoticeRange &&
                          Vector3.Angle(target.EyeForward, eyePosition - target.EyePosition) <= data.flashlightNoticeAngle;
            Vector3 middle = (transform.position + eyePosition) * 0.5f;
            bool lookedAt = distance <= data.watchedRange &&
                            Vector3.Angle(target.EyeForward, middle - target.EyePosition) <= data.watchedAngle;

            bool clear = false;
            if (close || inCone || inBeam || lookedAt)
            {
                // Chest first, then head (so peeking over cover still counts).
                clear = HasLineOfSight(target.Center) || HasLineOfSight(target.EyePosition);
            }

            bool sees = clear && (close || inCone || inBeam);
            CanSeePlayer = sees;
            IsWatched = clear && lookedAt;

            if (sees)
            {
                float closeness = 1f - Mathf.Clamp01(distance / Mathf.Max(range, 0.01f));
                float gain = data.awarenessGain * Mathf.Lerp(0.4f, 2.5f, closeness) * (inBeam ? 2f : 1f);
                Awareness = close ? 1f : Mathf.Min(1f, Awareness + gain * deltaTime);
                LastSeenPosition = target.Position;
                LastSeenTime = Time.time;
            }
            else
            {
                Awareness = Mathf.MoveTowards(Awareness, 0f, data.awarenessDecay * deltaTime);
            }
        }

        private float SightRange(PlayerTarget target)
        {
            float range = data.sightRange * Mathf.Lerp(data.darkSightMultiplier, 1f, target.LightLevel);
            if (target.FlashlightOn) range += data.flashlightSightBonus;
            if (target.IsCrouching) range *= data.crouchSightMultiplier;
            return range;
        }

        // ---------------------------------------------------------------- hearing

        public void OnNoise(in NoiseEvent noise)
        {
            if (!isActiveAndEnabled || data == null) return;
            if (noise.Source != null && noise.Source.transform.IsChildOf(transform)) return; // its own noise

            Vector3 ear = Eye.position;
            float hearing = noise.Radius * data.hearingMultiplier;
            float distance = Vector3.Distance(ear, noise.Position);
            if (distance > hearing) return;

            if (Physics.Linecast(ear, noise.Position + Vector3.up * 0.25f, occlusionMask, QueryTriggerInteraction.Ignore))
            {
                hearing *= data.occludedHearingMultiplier;
                if (distance > hearing) return;
            }

            float loudness = 1f - distance / hearing;
            if (noise.Kind == NoiseKind.Gunshot) loudness = Mathf.Lerp(0.6f, 1f, loudness); // gunshots are always alarming

            Awareness = Mathf.Min(1f, Awareness + loudness * data.noiseAwareness);
            if (hasNoise && loudness < noiseLoudness) return; // keep the loudest one
            hasNoise = true;
            noisePosition = noise.Position;
            noiseLoudness = loudness;
        }

        // ------------------------------------------------------------------ debug

        private void OnDrawGizmosSelected()
        {
            EnemyData d = data;
            if (d == null)
            {
                var brain = GetComponent<EnemyBrain>();
                d = brain != null ? brain.Data : null;
            }
            if (d == null) return;

            Transform e = Eye;
            Gizmos.color = CanSeePlayer ? Color.red : new Color(1f, 0.85f, 0.2f, 0.8f);
            Vector3 left = Quaternion.AngleAxis(-d.sightAngle * 0.5f, Vector3.up) * e.forward;
            Vector3 right = Quaternion.AngleAxis(d.sightAngle * 0.5f, Vector3.up) * e.forward;
            Gizmos.DrawLine(e.position, e.position + left * d.sightRange);
            Gizmos.DrawLine(e.position, e.position + right * d.sightRange);
            Gizmos.DrawLine(e.position, e.position + e.forward * d.sightRange);
            Gizmos.color = new Color(1f, 0.3f, 0.3f, 0.5f);
            Gizmos.DrawWireSphere(transform.position, d.proximityRadius);
            if (Application.isPlaying && LastSeenTime > 0f)
            {
                Gizmos.color = Color.magenta;
                Gizmos.DrawWireSphere(LastSeenPosition, 0.3f);
            }
        }
    }
}
