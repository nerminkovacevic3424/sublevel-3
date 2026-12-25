using HorrorGame.AI;
using UnityEngine;

namespace HorrorGame.Events
{
    /// <summary>
    /// Adaptive music, with real silence in between: the calm drone comes and goes. A "near" layer
    /// creeps in only for a monster that could reach you (in sight, or close behind a wall), and wears
    /// off if nothing happens. On top,
    /// three looping layers (calm drone, tension pulse, chase) crossfade
    /// with the danger around the player. Several times a second it checks nearby enemies:
    /// one chasing or attacking = chase, one investigating or searching = tension, otherwise
    /// calm. A stinger plays when a chase starts after a quiet spell. ForceDanger() keeps a
    /// level up for a while (scripted events such as the finale).
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class MusicDirector : MonoBehaviour
    {
        public enum Danger { Calm = 0, Tension = 1, Chase = 2 }

        [SerializeField] private AudioSource calm;
        [SerializeField] private AudioSource tension;
        [SerializeField] private AudioSource chase;
        [SerializeField] private AudioSource near;
        [SerializeField] private AudioSource stingerSource;
        [SerializeField] private AudioClip[] stingers;
        [SerializeField] private float calmVolume = 0.35f;
        [SerializeField] private float tensionVolume = 0.45f;
        [SerializeField] private float chaseVolume = 0.6f;
        [SerializeField] private float nearVolume = 0.6f;
        [Tooltip("The near layer starts at this distance and is loudest at Near Full Radius.")]
        [SerializeField] private float nearRadius = 12f;
        [SerializeField] private float nearFullRadius = 3f;
        [Tooltip("Volume change per second while crossfading.")]
        [SerializeField] private float fadeSpeed = 0.35f;
        [SerializeField] private float listenRadius = 35f;
        [SerializeField] private float checkInterval = 0.4f;
        [Tooltip("Chase music lingers this long after the last chaser stops.")]
        [SerializeField] private float chaseHold = 4f;
        [SerializeField] private float stingerCooldown = 25f;
        [Tooltip("The calm drone plays this long, then falls silent for a while (random seconds).")]
        [SerializeField] private Vector2 calmPlays = new Vector2(35f, 60f);
        [SerializeField] private Vector2 calmSilent = new Vector2(40f, 80f);
        [Tooltip("Behind a wall a monster only counts within this distance.")]
        [SerializeField] private float nearThroughWalls = 5f;
        [Tooltip("Seconds until the near layer has worn off, if the monster stays calm.")]
        [SerializeField] private float nearWearsOff = 22f;

        private static MusicDirector instance;
        private Transform listener;
        private Danger danger;
        private float nextCheck;
        private float chaseUntil;
        private float forcedUntil;
        private Danger forced;
        private float proximity; // 0 = nothing around, 1 = right behind you
        private float duck = 1f;
        private float lastStinger = float.NegativeInfinity;
        private readonly ClipBag stingerBag = new ClipBag();
        private float calmSwitch, nearTime;
        private bool calmOn = true;

        public Danger Current => danger;
        public float Proximity => proximity;
        public static Danger Level => instance != null ? instance.danger : Danger.Calm;

        /// <summary>A gunshot: the music drops for a moment, so the shot punches through.</summary>
        public static void Duck()
        {
            if (instance != null) instance.duck = 0.35f;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instance = null;

        private void Awake() => instance = this;

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        private void Start()
        {
            foreach (AudioSource s in new[] { calm, tension, chase, near })
            {
                if (s == null) continue;
                s.loop = true;
                s.volume = 0f;
                s.spatialBlend = 0f;
                if (s.clip != null) s.Play();
            }
        }

        /// <summary>Hold the music at least at this level for some seconds.</summary>
        public static void ForceDanger(Danger level, float seconds)
        {
            if (instance == null) return;
            instance.forced = level;
            instance.forcedUntil = Time.time + seconds;
        }

        private void Update()
        {
            if (Time.time >= nextCheck)
            {
                nextCheck = Time.time + checkInterval;
                Evaluate();
            }
            duck = Mathf.MoveTowards(duck, 1f, Time.deltaTime * 0.8f);
            if (Time.time >= calmSwitch)
            {
                if (calmSwitch > 0f) calmOn = !calmOn;
                Vector2 span = calmOn ? calmPlays : calmSilent;
                calmSwitch = Time.time + Random.Range(span.x, span.y);
            }
            nearTime = Mathf.Clamp(nearTime + (proximity > 0.05f && danger == Danger.Calm ? 1f : -2f) * Time.deltaTime, 0f, nearWearsOff);
            float fresh = 1f - 0.85f * Mathf.SmoothStep(0f, 1f, nearTime / nearWearsOff);
            float hush = calmOn ? 1f - 0.65f * proximity : 0f; // the calm drone gives way to it
            Fade(near, danger == Danger.Chase ? 0f : nearVolume * proximity * fresh);
            if (near != null) near.pitch = Mathf.Lerp(0.94f, 1.06f, proximity); // strains upwards as it gets closer
            Fade(calm, danger == Danger.Calm ? calmVolume * hush : danger == Danger.Tension ? calmVolume * 0.5f : 0f);
            Fade(tension, danger == Danger.Tension ? tensionVolume : danger == Danger.Chase ? tensionVolume * 0.4f : 0f);
            Fade(chase, danger == Danger.Chase ? chaseVolume : 0f);
        }

        private void Evaluate()
        {
            if (listener == null)
            {
                var l = FindAnyObjectByType<AudioListener>();
                if (l == null) return;
                listener = l.transform;
            }

            Danger found = Danger.Calm;
            float nearest = float.PositiveInfinity;
            float r2 = listenRadius * listenRadius;
            var all = EnemyRegistry.All;
            for (int i = 0; i < all.Count; i++)
            {
                EnemyBrain e = all[i];
                if (e == null || e.IsDead || e.CurrentState == null) continue;
                float d2 = (e.transform.position - listener.position).sqrMagnitude;
                if (d2 < nearest && d2 < nearRadius * nearRadius && (d2 < nearThroughWalls * nearThroughWalls || !e.CurrentState.IsCalm ||
                    e.Perception == null || e.Perception.HasLineOfSight(listener.position))) nearest = d2;
                if (d2 > r2) continue;
                EnemyState s = e.CurrentState;
                if (s == e.Chase || s == e.Attack) found = Danger.Chase;
                else if (found != Danger.Chase && (s == e.Investigate || s == e.Search || s == e.Stagger)) found = Danger.Tension;
            }
            proximity = Mathf.InverseLerp(nearRadius, nearFullRadius, Mathf.Sqrt(nearest));

            if (found == Danger.Chase) chaseUntil = Time.time + chaseHold;
            else if (Time.time < chaseUntil) found = Danger.Chase;
            if (Time.time < forcedUntil && forced > found) found = forced;

            if (found == Danger.Chase && danger != Danger.Chase && Time.time - lastStinger > stingerCooldown)
            {
                lastStinger = Time.time;
                if (stingerSource != null && stingers != null && stingers.Length > 0)
                    stingerSource.PlayOneShot(stingerBag.Next(stingers), 0.8f);
            }
            danger = found;
        }

        private void Fade(AudioSource s, float target)
        {
            if (s == null) return;
            float voices = UI.SubtitleUI.Hush;
            // Down fast for a gunshot, back up slowly.
            float speed = (duck < 1f || voices < 1f) && s.volume > target * duck * voices ? 6f : fadeSpeed;
            s.volume = Mathf.MoveTowards(s.volume, target * duck * voices, speed * Time.deltaTime);
        }
    }
}
