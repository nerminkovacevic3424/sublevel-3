using HorrorGame.Player;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HorrorGame.Fear
{
    /// <summary>
    /// Turns fear into feelings: a post-processing volume (lens distortion, chromatic
    /// aberration, dark vignette) fades in, the distortion slowly breathes, whispers rise,
    /// and the aim starts to drift. Each effect starts at its own fear level (FearSettings).
    /// </summary>
    public class FearEffects : MonoBehaviour
    {
        [SerializeField] private FearSettings settings;
        [SerializeField] private PlayerFear fear;
        [SerializeField] private PlayerLook look;
        [Tooltip("Global volume with the fear overrides. Its weight is driven by fear.")]
        [SerializeField] private Volume fearVolume;
        [Tooltip("Looping whispers (2D). Volume follows fear.")]
        [SerializeField] private AudioSource whisperSource;

        private LensDistortion lens;
        private float baseLensIntensity;
        private float whisperVolume;

        private void Awake()
        {
            if (fearVolume != null)
            {
                // .profile makes a runtime copy, so the asset on disk is never changed.
                VolumeProfile profile = fearVolume.profile;
                if (profile.TryGet(out lens)) baseLensIntensity = lens.intensity.value;
                fearVolume.weight = 0f;
            }

            if (whisperSource != null)
            {
                whisperSource.loop = true;
                whisperSource.volume = 0f;
                whisperSource.playOnAwake = false;
            }
        }

        private void Update()
        {
            float f = fear.Normalized;
            float dt = Time.deltaTime;

            // Screen distortion
            float distortion = Mathf.InverseLerp(settings.distortionStart, 1f, f);
            if (fearVolume != null && !Mathf.Approximately(fearVolume.weight, distortion))
                fearVolume.weight = distortion;
            if (lens != null && distortion > 0f)
                lens.intensity.value = baseLensIntensity * (0.7f + 0.3f * Mathf.Sin(Time.time * settings.distortionPulseSpeed));

            // Whispers
            if (whisperSource != null && whisperSource.clip != null)
            {
                float target = Mathf.InverseLerp(settings.whispersStart, 1f, f) * settings.whisperMaxVolume;
                whisperVolume = Mathf.MoveTowards(whisperVolume, target, dt * 0.4f);
                whisperSource.volume = whisperVolume;

                if (whisperVolume > 0.001f)
                {
                    if (!whisperSource.isPlaying) whisperSource.Play();
                    whisperSource.pitch = 0.92f + 0.12f * Mathf.PerlinNoise(Time.time * 0.15f, 3f);
                }
                else if (whisperSource.isPlaying)
                {
                    whisperSource.Pause();
                }
            }

            // Aim sway
            if (look != null) look.FearSway = Mathf.InverseLerp(settings.swayStart, 1f, f);
        }
    }
}
