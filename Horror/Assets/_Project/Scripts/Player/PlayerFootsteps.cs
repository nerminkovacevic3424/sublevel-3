using System;
using HorrorGame.Surfaces;
using UnityEngine;

namespace HorrorGame.Player
{
    /// <summary>
    /// Plays footsteps by distance travelled, so step rate naturally follows speed.
    /// Each step raycasts down once to find the surface (concrete, metal, water).
    /// Also plays a landing sound after falls. The Footstep event is the hook the
    /// enemy hearing system will listen to in Phase 4.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class PlayerFootsteps : MonoBehaviour
    {
        [SerializeField] private PlayerSettings settings;
        [SerializeField] private FootstepLibrary library;
        [SerializeField] private PlayerMotor motor;

        [Tooltip("Layers that count as floor. Exclude the Player layer.")]
        [SerializeField] private LayerMask groundMask = ~0;

        /// <summary>Raised on every step or landing: surface and relative loudness (crouch is quiet, sprint is loud).</summary>
        public event Action<SurfaceType, float> Footstep;

        private AudioSource source;
        private float distanceSinceStep;
        private int lastClipIndex = -1;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
        }

        private void OnEnable() => motor.Landed += OnLanded;
        private void OnDisable() => motor.Landed -= OnLanded;

        private void Update()
        {
            if (!motor.IsGrounded) return;

            if (!motor.IsMoving)
            {
                // Standing still: the first step after moving again comes quickly.
                distanceSinceStep = CurrentStride() * 0.6f;
                return;
            }

            distanceSinceStep += motor.HorizontalSpeed * Time.deltaTime;
            if (distanceSinceStep >= CurrentStride())
            {
                distanceSinceStep = 0f;
                PlayStep(isLanding: false);
            }
        }

        private void OnLanded(float impactSpeed)
        {
            if (impactSpeed >= settings.minLandingSpeed)
                PlayStep(isLanding: true);
        }

        private float CurrentStride()
        {
            if (motor.IsCrouching) return settings.crouchStride;
            if (motor.IsSprinting) return settings.sprintStride;
            return settings.walkStride;
        }

        private float CurrentLoudness(bool isLanding)
        {
            if (isLanding) return settings.sprintStepVolume;
            if (motor.IsCrouching) return settings.crouchStepVolume;
            if (motor.IsSprinting) return settings.sprintStepVolume;
            return 1f;
        }

        private void PlayStep(bool isLanding)
        {
            SurfaceType surface = ProbeSurface();
            float loudness = CurrentLoudness(isLanding);
            Footstep?.Invoke(surface, loudness);

            FootstepLibrary.SurfaceSounds sounds = library != null ? library.GetSounds(surface) : null;
            if (sounds == null) return;

            AudioClip[] pool = isLanding && sounds.landings != null && sounds.landings.Length > 0
                ? sounds.landings
                : sounds.footsteps;
            if (pool == null || pool.Length == 0) return;

            AudioClip clip = pool[PickIndex(pool.Length)];
            if (clip == null) return;

            source.pitch = UnityEngine.Random.Range(settings.stepPitchRange.x, settings.stepPitchRange.y);
            float jitter = UnityEngine.Random.Range(settings.stepVolumeJitter.x, settings.stepVolumeJitter.y);
            source.PlayOneShot(clip, sounds.volume * loudness * jitter);
        }

        /// <summary>Random index that avoids repeating the last clip, so steps don't sound robotic.</summary>
        private int PickIndex(int count)
        {
            if (count <= 1) return 0;
            int index;
            if (lastClipIndex < 0 || lastClipIndex >= count)
            {
                index = UnityEngine.Random.Range(0, count);
            }
            else
            {
                index = UnityEngine.Random.Range(0, count - 1);
                if (index >= lastClipIndex) index++;
            }
            lastClipIndex = index;
            return index;
        }

        private SurfaceType ProbeSurface()
        {
            if (library == null) return SurfaceType.Concrete;

            Vector3 origin = motor.transform.position + Vector3.up * 0.2f;
            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 0.6f, groundMask, QueryTriggerInteraction.Ignore))
                return library.Resolve(hit.collider);
            return library.DefaultSurface;
        }
    }
}
