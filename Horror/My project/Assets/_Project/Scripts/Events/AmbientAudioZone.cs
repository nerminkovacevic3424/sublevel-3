using HorrorGame.Player;
using UnityEngine;

namespace HorrorGame.Events
{
    /// <summary>
    /// A trigger volume with its own ambience loop (dripping water, wind in a vent, a machine
    /// room). The loop fades in while the player is inside and out when they leave, and the base
    /// facility hum can be ducked meanwhile. Optionally plays random one-shots around the player
    /// (distant bangs, creaks) every so often.
    /// The loop is 2D by default; set Spatial Blend on the source for a positioned one.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class AmbientAudioZone : MonoBehaviour
    {
        [Header("Loop")]
        [SerializeField] private AudioSource loopSource;
        [Range(0f, 1f)] [SerializeField] private float loopVolume = 0.5f;
        [SerializeField] private float fadeInTime = 1.5f;
        [SerializeField] private float fadeOutTime = 2.5f;

        [Header("Base ambience")]
        [SerializeField] private AmbienceMixer baseAmbience;
        [Tooltip("Base hum volume multiplier while inside (1 = unchanged).")]
        [Range(0f, 1f)] [SerializeField] private float baseDuck = 0.5f;

        [Header("Random one-shots")]
        [SerializeField] private AudioClip[] oneShots;
        [SerializeField] private Vector2 oneShotInterval = new Vector2(25f, 60f);
        [Range(0f, 1f)] [SerializeField] private float oneShotVolume = 0.6f;
        [Tooltip("One-shots play this far from the player, in a random direction.")]
        [SerializeField] private Vector2 oneShotDistance = new Vector2(4f, 9f);

        private Transform player;
        private bool inside;
        private float level;
        private float nextOneShot;
        private readonly ClipBag bag = new ClipBag();

        private void Reset() => GetComponent<Collider>().isTrigger = true;

        private void Awake()
        {
            if (loopSource != null)
            {
                loopSource.loop = true;
                loopSource.playOnAwake = false;
                loopSource.volume = 0f;
            }
            enabled = false; // nothing to do until the player arrives
        }

        private void OnTriggerEnter(Collider other)
        {
            var motor = other.GetComponentInParent<PlayerMotor>();
            if (motor == null) return;
            player = motor.transform;
            inside = true;
            enabled = true;
            if (loopSource != null && !loopSource.isPlaying) loopSource.Play();
            if (baseAmbience != null) baseAmbience.Duck(this, baseDuck);
            nextOneShot = Time.time + Random.Range(oneShotInterval.x, oneShotInterval.y) * 0.5f;
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.GetComponentInParent<PlayerMotor>() == null) return;
            inside = false;
            if (baseAmbience != null) baseAmbience.Release(this);
        }

        private void OnDisable()
        {
            if (!inside && baseAmbience != null) baseAmbience.Release(this);
        }

        private void Update()
        {
            float target = inside ? 1f : 0f;
            float time = inside ? fadeInTime : fadeOutTime;
            level = Mathf.MoveTowards(level, target, Time.deltaTime / Mathf.Max(time, 0.01f));
            if (loopSource != null) loopSource.volume = loopVolume * level * UI.SubtitleUI.Hush;

            if (inside && oneShots != null && oneShots.Length > 0 && Time.time >= nextOneShot && player != null)
            {
                if (!SoundGate.TryTake(SoundGate.Kind.Ambient, 10f)) { nextOneShot = Time.time + 5f; return; }
                nextOneShot = Time.time + Random.Range(oneShotInterval.x, oneShotInterval.y);
                AudioClip clip = bag.Next(oneShots);
                Vector2 dir = Random.insideUnitCircle.normalized * Random.Range(oneShotDistance.x, oneShotDistance.y);
                Vector3 pos = player.position + new Vector3(dir.x, Random.Range(0.5f, 2.5f), dir.y);
                if (clip != null) AudioSource.PlayClipAtPoint(clip, pos, oneShotVolume);
            }

            if (!inside && level <= 0f)
            {
                if (loopSource != null) loopSource.Stop();
                enabled = false; // asleep again
            }
        }
    }
}
