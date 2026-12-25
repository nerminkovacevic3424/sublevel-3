using HorrorGame.Events;
using UnityEngine;
using UnityEngine.AI;

namespace HorrorGame.AI
{
    /// <summary>
    /// 3D sounds for an enemy, all from its EnemyData. A calm one is silent most of the time: now and
    /// then a breath, only when you are close, and never two monsters at once (SoundGate). Hunting ones
    /// growl more often. Plus an alert scream when a chase starts, attack, hurt and death sounds, and
    /// footsteps by distance travelled. Every monster has a slightly different voice, and no clip
    /// comes back before the others of its kind have been heard.
    /// Walls and closed doors muffle it (a low-pass filter that opens when the way is clear).
    /// The voice source should sit on the head so it follows the ragdoll.
    /// </summary>
    public class EnemyAudio : MonoBehaviour
    {
        [SerializeField] private AudioSource voice;
        [SerializeField] private AudioSource feet;

        private EnemyBrain brain;
        private EnemyData data;
        private NavMeshAgent agent;
        private AudioLowPassFilter voiceFilter, feetFilter;
        private Transform listener;
        private float occlusionTimer, muffle;
        private float idleTimer;
        private float distanceSinceStep;
        private float lastAlertTime = float.NegativeInfinity, nextHurt;
        private float ownPitch = 1f;
        private readonly ClipBag idle = new ClipBag(), hunt = new ClipBag(), alert = new ClipBag(), attack = new ClipBag(), hurt = new ClipBag(), steps = new ClipBag();

        private void Awake()
        {
            brain = GetComponent<EnemyBrain>();
            agent = GetComponent<NavMeshAgent>();
            data = brain != null ? brain.Data : null;
            if (data == null) { enabled = false; return; }

            Configure(voice);
            Configure(feet);
            voiceFilter = AddFilter(voice);
            feetFilter = AddFilter(feet);
            idleTimer = Random.Range(0.3f, 1f) * data.idleSoundInterval.y;
            ownPitch = Random.Range(0.93f, 1.07f);
        }

        private void Configure(AudioSource source)
        {
            if (source == null) return;
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 1f;
            source.dopplerLevel = 0f;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            source.minDistance = data.audioMinDistance;
            source.maxDistance = data.audioMaxDistance;
        }

        private static AudioLowPassFilter AddFilter(AudioSource source)
        {
            if (source == null) return null;
            var filter = source.GetComponent<AudioLowPassFilter>();
            if (filter == null) filter = source.gameObject.AddComponent<AudioLowPassFilter>();
            filter.cutoffFrequency = OpenCutoff;
            return filter;
        }

        private const float OpenCutoff = 22000f, MuffledCutoff = 1100f;

        /// <summary>A few times a second: is something solid between it and the player's ears?</summary>
        private void UpdateMuffle()
        {
            occlusionTimer -= Time.deltaTime;
            if (occlusionTimer <= 0f)
            {
                occlusionTimer = 0.2f;
                if (listener == null)
                {
                    var l = FindAnyObjectByType<AudioListener>();
                    if (l == null) return;
                    listener = l.transform;
                }
                EnemyPerception senses = brain.Perception;
                bool far = (listener.position - transform.position).sqrMagnitude > data.audioMaxDistance * data.audioMaxDistance;
                if (!far && senses != null) muffle = senses.HasLineOfSight(listener.position) ? 0f : 1f;
            }
            if (voiceFilter == null) return;
            float cutoff = Mathf.Lerp(OpenCutoff, MuffledCutoff, muffle);
            voiceFilter.cutoffFrequency = Mathf.Lerp(voiceFilter.cutoffFrequency, cutoff, 1f - Mathf.Exp(-8f * Time.deltaTime));
            if (feetFilter != null) feetFilter.cutoffFrequency = voiceFilter.cutoffFrequency;
        }

        private void Update()
        {
            UpdateMuffle();
            if (brain.IsDead || brain.CurrentState == null) return;

            idleTimer -= Time.deltaTime;
            if (idleTimer <= 0f)
            {
                bool calm = brain.CurrentState.IsCalm;
                Vector2 gap = calm ? data.idleSoundInterval : data.huntSoundInterval;
                idleTimer = Random.Range(gap.x, gap.y);
                if (!calm)
                {
                    // In a pack only one growls at a time.
                    if (SoundGate.TryTake(SoundGate.Kind.Hunt, 1.6f))
                        Play(voice, data.huntClips != null && data.huntClips.Length > 0 ? hunt.Next(data.huntClips) : idle.Next(data.idleClips), 0.9f, 1f);
                }
                else if (listener != null && (listener.position - transform.position).sqrMagnitude < data.idleHearDistance * data.idleHearDistance)
                {
                    if (SoundGate.TryTake(SoundGate.Kind.Ambient, Random.Range(9f, 16f))) Play(voice, idle.Next(data.idleClips), Random.Range(0.45f, 0.75f), 1f);
                    else idleTimer *= 0.5f;
                }
            }

            float speed = agent.isActiveAndEnabled ? agent.velocity.magnitude : 0f;
            distanceSinceStep += speed * Time.deltaTime;
            if (distanceSinceStep >= data.stepLength)
            {
                distanceSinceStep = 0f;
                float loudness = Mathf.Lerp(0.5f, 1f, speed / Mathf.Max(data.runSpeed, 0.1f));
                Play(feet, steps.Next(data.footstepClips), data.footstepVolume / Mathf.Max(data.voiceVolume, 0.01f) * loudness, 1f);
            }
        }

        public void PlayAlert()
        {
            if (Time.time - lastAlertTime < data.alertCooldown) return;
            lastAlertTime = Time.time;
            Play(voice, alert.Next(data.alertClips), 1f, 1f);
            idleTimer = Mathf.Max(idleTimer, 2.5f);
        }

        public void PlayAttack() => Play(voice, attack.Next(data.attackClips), 1f, 1f);

        /// <summary>Not on every bullet of a burst.</summary>
        public void PlayHurt()
        {
            if (Time.time < nextHurt) return;
            nextHurt = Time.time + Random.Range(0.35f, 0.8f);
            Play(voice, hurt.Next(data.hurtClips), 1f, 1f);
        }

        public void PlayDeath()
        {
            if (voice != null) voice.Stop();
            Play(voice, alert.Next(data.deathClips), 1f, 1f);
        }

        private void Play(AudioSource source, AudioClip clip, float volume, float pitch)
        {
            if (source == null || clip == null) return;
            source.pitch = pitch * ownPitch * Random.Range(0.96f, 1.04f);
            source.PlayOneShot(clip, data.voiceVolume * volume);
        }
    }
}
