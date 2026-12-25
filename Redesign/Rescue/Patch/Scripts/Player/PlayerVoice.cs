using System;
using HorrorGame.Combat;
using HorrorGame.Events;
using HorrorGame.UI;
using UnityEngine;
using Random = UnityEngine.Random;

namespace HorrorGame.Player
{
    /// <summary>
    /// Dan out loud: gasps when hit, panics when something comes for him, breathes again when it is over.
    /// Spoken lines never repeat until all of their kind were heard, and never talk over the story.
    /// </summary>
    public class PlayerVoice : MonoBehaviour
    {
        [Serializable]
        public class Lines
        {
            public string[] texts = new string[0];
            public AudioClip[] clips = new AudioClip[0];
            [Tooltip("At least this many seconds between two of these.")]
            public float cooldown = 25f;
            [NonSerialized] public float next;
            [NonSerialized] public int last = -1;
        }

        [SerializeField] private AudioSource source;
        [SerializeField] private Health health;
        [Tooltip("Without words.")]
        [SerializeField] private AudioClip[] gasps;
        [SerializeField] private AudioClip[] panting;
        [SerializeField] private Lines chased, badlyHurt, relieved;
        [Range(0f, 1f)] [SerializeField] private float badlyHurtBelow = 0.35f;

        private MusicDirector.Danger danger;
        private float nextGasp, chaseSeconds, nextPant;
        private int lastGasp = -1;

        /// <summary>How many lines were spoken (for the automatic test).</summary>
        public int Spoken { get; private set; }

        private void OnEnable() { if (health != null) health.Damaged += OnDamaged; }
        private void OnDisable() { if (health != null) health.Damaged -= OnDamaged; }

        private void OnDamaged(DamageInfo info)
        {
            if (health.IsAlive && health.Normalized < badlyHurtBelow && Say(badlyHurt)) return;
            if (Time.time < nextGasp || gasps.Length == 0) return;
            nextGasp = Time.time + 0.9f;
            lastGasp = (lastGasp + Random.Range(1, Mathf.Max(2, gasps.Length))) % gasps.Length;
            source.PlayOneShot(gasps[lastGasp], 0.9f);
        }

        private void Update()
        {
            MusicDirector.Danger now = MusicDirector.Level;
            if (now == MusicDirector.Danger.Chase)
            {
                if (danger != now) { Say(chased); nextPant = Time.time + 6f; }
                chaseSeconds += Time.deltaTime;
                if (Time.time > nextPant && panting.Length > 0 && !SubtitleUI.IsBusy)
                {
                    AudioClip clip = panting[Random.Range(0, panting.Length)];
                    source.PlayOneShot(clip, 0.45f);
                    nextPant = Time.time + clip.length + Random.Range(2f, 5f);
                }
            }
            else if (now == MusicDirector.Danger.Calm)
            {
                if (chaseSeconds > 5f && health.IsAlive) Say(relieved);
                chaseSeconds = 0f;
            }
            danger = now;
        }

        private bool Say(Lines lines)
        {
            if (lines.texts.Length == 0 || Time.time < lines.next || SubtitleUI.IsBusy) return false;
            lines.next = Time.time + lines.cooldown;
            lines.last = (lines.last + 1) % lines.texts.Length;
            AudioClip clip = lines.last < lines.clips.Length ? lines.clips[lines.last] : null;
            SubtitleUI.Say("Vega", lines.texts[lines.last], clip != null ? clip.length + 0.2f : 0f, clip);
            Spoken++;
            return true;
        }
    }
}
