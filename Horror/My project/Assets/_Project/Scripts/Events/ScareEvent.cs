using System.Collections;
using HorrorGame.AI;
using HorrorGame.Fear;
using HorrorGame.Player;
using HorrorGame.Saving;
using UnityEngine;
using UnityEngine.Events;

namespace HorrorGame.Events
{
    /// <summary>
    /// A scripted scare. When it fires it can, in order: wait a delay, play a sting (2D) and/or a
    /// sound at a spot in the world, flicker lights (then leave them on or off), show and hide
    /// objects (a figure that appears for a moment), spike the player's fear, shake the camera,
    /// make a noise enemies hear, and call any UnityEvent.
    /// Put it on an object with a trigger collider. Fires once unless "repeatable".
    /// </summary>
    [RequireComponent(typeof(Collider))]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class ScareEvent : MonoBehaviour, ISaveable
    {
        [Header("When")]
        [SerializeField] private ScareTrigger trigger = ScareTrigger.OnEnter;
        [Tooltip("OnLookAt: the point the player must look at.")]
        [SerializeField] private Transform lookTarget;
        [Tooltip("OnLookAt: how close to the centre of the view it must be (degrees).")]
        [SerializeField] private float lookAngle = 18f;
        [SerializeField] private bool lookNeedsLineOfSight = true;
        [SerializeField] private LayerMask sightMask = 1; // Default layer
        [SerializeField] private float delay;
        [SerializeField] private bool repeatable;
        [Tooltip("Repeatable scares wait this long before they can fire again.")]
        [SerializeField] private float cooldown = 20f;

        [Header("Sound")]
        [Tooltip("2D sting played straight into the player's ears.")]
        [SerializeField] private AudioClip sting;
        [Range(0f, 1f)] [SerializeField] private float stingVolume = 0.9f;
        [Tooltip("3D sound played at a spot in the level (a bang, a scream behind a wall).")]
        [SerializeField] private AudioClip worldClip;
        [SerializeField] private Transform worldClipPoint;
        [Range(0f, 1f)] [SerializeField] private float worldClipVolume = 1f;
        [SerializeField] private AudioSource stingSource;

        [Header("Lights")]
        [SerializeField] private Light[] flickerLights;
        [SerializeField] private float flickerTime = 1.2f;
        [Tooltip("Leave the lights off once the flicker ends (blackout).")]
        [SerializeField] private bool lightsOffAfter;

        [Header("Objects")]
        [SerializeField] private GameObject[] showObjects;
        [Tooltip("Hide the shown objects again after this long (0 = keep them).")]
        [SerializeField] private float showTime = 0.6f;
        [SerializeField] private GameObject[] hideObjects;

        [Header("Player")]
        [SerializeField] private float fear = 35f;
        [SerializeField] private float cameraShake = 0.6f;

        [Header("Enemies")]
        [Tooltip("Make a noise at the world clip point (0 = silent to enemies).")]
        [SerializeField] private float noiseRadius;

        [Header("Also")]
        [Tooltip("Moving parts: a figure that comes closer, a body that falls, a locker that rattles (IScarePart).")]
        [SerializeField] private MonoBehaviour[] parts;
        [SerializeField] private UnityEvent onScare;

        private bool fired;
        private float readyTime;
        private bool playerInside;
        private PlayerFear playerFear;
        private PlayerLook playerLook;
        private float lookTimer;
        private float[] baseIntensities;

        public bool HasFired => fired;
        public ScareTrigger Trigger => trigger;

        /// <summary>When any scare last fired.</summary>
        public static float LastTime { get; private set; } = float.NegativeInfinity;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => LastTime = float.NegativeInfinity;

        private void Reset() => GetComponent<Collider>().isTrigger = true;

        private void Awake()
        {
            foreach (GameObject go in showObjects)
                if (go != null) go.SetActive(false);
            if (flickerLights != null)
            {
                baseIntensities = new float[flickerLights.Length];
                for (int i = 0; i < flickerLights.Length; i++)
                    baseIntensities[i] = flickerLights[i] != null ? flickerLights[i].intensity : 0f;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            var fearComp = other.GetComponentInParent<PlayerFear>();
            if (fearComp == null) return;
            playerFear = fearComp;
            playerLook = fearComp.GetComponent<PlayerLook>();
            playerInside = true;
            if (trigger == ScareTrigger.OnEnter) Play();
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.GetComponentInParent<PlayerFear>() != null) playerInside = false;
        }

        private void Update()
        {
            if (trigger != ScareTrigger.OnLookAt || !playerInside || lookTarget == null) return;
            lookTimer -= Time.deltaTime;
            if (lookTimer > 0f) return;
            lookTimer = 0.1f; // a dot product ten times a second is plenty

            PlayerTarget player = PlayerTarget.Current;
            if (player == null) return;
            Vector3 eye = player.EyePosition;
            Vector3 toTarget = lookTarget.position - eye;
            if (Vector3.Angle(player.EyeForward, toTarget) > lookAngle) return;
            if (lookNeedsLineOfSight &&
                Physics.Linecast(eye, lookTarget.position, out RaycastHit hit, sightMask, QueryTriggerInteraction.Ignore) &&
                !hit.transform.IsChildOf(lookTarget))
                return;
            Play();
        }

        /// <summary>Fires the scare (also callable from other scripts and UnityEvents).</summary>
        public void Play()
        {
            if (!isActiveAndEnabled) return;
            if (fired && (!repeatable || Time.time < readyTime)) return;
            fired = true;
            readyTime = Time.time + cooldown;
            StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);

            if (sting != null)
            {
                if (stingSource != null) stingSource.PlayOneShot(sting, stingVolume);
                else if (Camera.main != null) AudioSource.PlayClipAtPoint(sting, Camera.main.transform.position, stingVolume);
            }

            Vector3 point = worldClipPoint != null ? worldClipPoint.position : transform.position;
            if (worldClip != null) AudioSource.PlayClipAtPoint(worldClip, point, worldClipVolume);
            if (noiseRadius > 0f) NoiseSystem.Emit(point, noiseRadius, NoiseKind.Object, gameObject);

            if (playerFear == null && PlayerTarget.Current != null)
            {
                playerFear = PlayerTarget.Current.GetComponent<PlayerFear>();
                playerLook = PlayerTarget.Current.GetComponent<PlayerLook>();
            }
            if (playerFear != null && fear > 0f) playerFear.AddFear(fear);
            if (playerLook != null && cameraShake > 0f) playerLook.AddShake(cameraShake);

            foreach (GameObject go in hideObjects)
                if (go != null) go.SetActive(false);
            foreach (GameObject go in showObjects)
                if (go != null) go.SetActive(true);

            if (parts != null)
                foreach (MonoBehaviour part in parts)
                    if (part is IScarePart p) p.PlayScare();
            SoundGate.Hush(25f); // and then nothing, for a while
            LastTime = Time.time;
            onScare?.Invoke();

            if (flickerLights != null && flickerLights.Length > 0) StartCoroutine(Flicker());

            if (showTime > 0f && showObjects.Length > 0)
            {
                yield return new WaitForSeconds(showTime);
                foreach (GameObject go in showObjects)
                    if (go != null) go.SetActive(false);
            }
        }

        private IEnumerator Flicker()
        {
            float end = Time.time + flickerTime;
            while (Time.time < end)
            {
                bool on = Random.value > 0.5f;
                for (int i = 0; i < flickerLights.Length; i++)
                {
                    Light l = flickerLights[i];
                    if (l == null) continue;
                    l.enabled = on;
                    l.intensity = baseIntensities[i] * Random.Range(0.3f, 1.1f);
                }
                yield return new WaitForSeconds(Random.Range(0.03f, 0.12f));
            }
            for (int i = 0; i < flickerLights.Length; i++)
            {
                Light l = flickerLights[i];
                if (l == null) continue;
                l.intensity = baseIntensities[i];
                l.enabled = !lightsOffAfter;
                // Lamps from Phase 1 hum through a "Buzz" child: silence it with the light.
                Transform buzz = l.transform.Find("Buzz");
                if (buzz != null) buzz.gameObject.SetActive(!lightsOffAfter);
            }
        }

        // --- Save system: a played scare stays played (and a blackout stays dark).
        public string CaptureState() => fired ? "1" : "0";

        public void RestoreState(string state)
        {
            fired = state == "1";
            if (fired)
            {
                foreach (GameObject go in hideObjects) if (go != null) go.SetActive(false);
                if (parts != null) foreach (MonoBehaviour part in parts) if (part is IScarePart p) p.SkipScare();
            }
            if (fired && showTime <= 0f)
                foreach (GameObject go in showObjects) if (go != null) go.SetActive(true);
            if (!fired || !lightsOffAfter || flickerLights == null) return;
            foreach (Light l in flickerLights)
            {
                if (l == null) continue;
                l.enabled = false;
                Transform buzz = l.transform.Find("Buzz");
                if (buzz != null) buzz.gameObject.SetActive(false);
            }
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.2f, 0.6f, 0.8f);
            if (lookTarget != null && trigger == ScareTrigger.OnLookAt)
                Gizmos.DrawLine(transform.position, lookTarget.position);
            if (worldClipPoint != null) Gizmos.DrawWireSphere(worldClipPoint.position, 0.25f);
        }
    }
}
