using UnityEngine;

namespace HorrorGame.Player
{
    /// <summary>
    /// Fades a looping heavy-breathing clip in as stamina runs low, at full volume
    /// while exhausted, and back out as the player recovers.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class PlayerBreathing : MonoBehaviour
    {
        [SerializeField] private PlayerSettings settings;
        [SerializeField] private PlayerStamina stamina;
        [SerializeField] private AudioClip breathingLoop;

        [Tooltip("Pitch while exhausted, for a more ragged sound.")]
        [SerializeField, Range(0.8f, 1.3f)] private float exhaustedPitch = 1.08f;

        private AudioSource source;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            source.clip = breathingLoop;
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 0f; // the player's own breath is "in the head"
            source.volume = 0f;
        }

        private void Update()
        {
            float target = 0f;
            if (stamina.IsExhausted)
            {
                target = settings.breathingMaxVolume;
            }
            else if (stamina.Normalized < settings.breathingStaminaThreshold)
            {
                float t = 1f - stamina.Normalized / Mathf.Max(settings.breathingStaminaThreshold, 0.001f);
                target = settings.breathingMaxVolume * t;
            }

            source.volume = Mathf.MoveTowards(source.volume, target, settings.breathingFadeSpeed * Time.deltaTime);
            source.pitch = Mathf.MoveTowards(source.pitch, stamina.IsExhausted ? exhaustedPitch : 1f, Time.deltaTime * 0.2f);

            if (source.volume > 0.001f)
            {
                if (!source.isPlaying && breathingLoop != null) source.Play();
            }
            else if (source.isPlaying)
            {
                source.Stop();
            }
        }
    }
}
