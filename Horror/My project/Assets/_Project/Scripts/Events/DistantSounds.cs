using UnityEngine;

namespace HorrorGame.Events
{
    /// <summary>
    /// The facility is never quite silent: every so often a far-off sound (metal groaning,
    /// a scream, knocking in the pipes, footsteps overhead) plays from a random direction
    /// some distance from the player, muffled as if through walls. Purely atmospheric:
    /// enemies don't hear it.
    /// </summary>
    public class DistantSounds : MonoBehaviour
    {
        [SerializeField] private AudioClip[] clips;
        [SerializeField] private Vector2 interval = new Vector2(45f, 110f);
        [SerializeField] private Vector2 distance = new Vector2(10f, 22f);
        [SerializeField] private Vector2 volume = new Vector2(0.35f, 0.7f);
        [SerializeField] private float muffleCutoff = 1400f;

        private AudioSource source;
        private AudioLowPassFilter lowPass;
        private Transform listener;
        private float nextTime;
        private readonly ClipBag bag = new ClipBag();

        private void Awake()
        {
            var go = new GameObject("DistantSoundEmitter");
            go.transform.SetParent(transform, false);
            source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 4f;
            source.maxDistance = 60f;
            source.dopplerLevel = 0f;
            lowPass = go.AddComponent<AudioLowPassFilter>();
            lowPass.cutoffFrequency = muffleCutoff;
            nextTime = Time.time + Random.Range(interval.x, interval.y) * 0.5f;
        }

        private void Update()
        {
            if (Time.time < nextTime || clips == null || clips.Length == 0) return;
            // Never on top of a monster, another noise or a chase.
            if (MusicDirector.Level != MusicDirector.Danger.Calm || !SoundGate.TryTake(SoundGate.Kind.Ambient, 12f)) { nextTime = Time.time + 6f; return; }
            nextTime = Time.time + Random.Range(interval.x, interval.y);
            if (listener == null)
            {
                var l = FindAnyObjectByType<AudioListener>();
                if (l == null) return;
                listener = l.transform;
            }

            Vector2 dir = Random.insideUnitCircle.normalized;
            Vector3 offset = new Vector3(dir.x, Random.Range(-0.5f, 1.5f), dir.y) * Random.Range(distance.x, distance.y);
            source.transform.position = listener.position + offset;
            source.pitch = Random.Range(0.85f, 1.1f);
            lowPass.cutoffFrequency = muffleCutoff * Random.Range(0.7f, 1.4f);
            source.PlayOneShot(bag.Next(clips), Random.Range(volume.x, volume.y));
        }
    }
}
