using System;
using HorrorGame.Player;
using HorrorGame.Surfaces;
using HorrorGame.Weapons;
using UnityEngine;

namespace HorrorGame.AI
{
    /// <summary>
    /// Turns the player's sounds into noise events enemies can hear.
    /// Footsteps: radius = stepRadius x step loudness (crouch quiet, sprint and landings loud)
    /// x surface (metal grates and water are louder). Weapons: each WeaponData's noiseRadius.
    /// </summary>
    public class PlayerNoiseEmitter : MonoBehaviour
    {
        [Serializable]
        public class SurfaceNoise
        {
            public SurfaceType surface;
            [Tooltip("Multiplies the footstep radius on this surface.")]
            public float multiplier = 1f;
        }

        [SerializeField] private PlayerFootsteps footsteps;
        [SerializeField] private WeaponController weapons;

        [Header("Footsteps")]
        [Tooltip("Hearing radius (m) of a normal walking step on concrete. Crouching uses ~35% of this, sprinting ~130%.")]
        [SerializeField] private float stepRadius = 6f;
        [SerializeField] private SurfaceNoise[] surfaces =
        {
            new SurfaceNoise { surface = SurfaceType.Concrete, multiplier = 1f },
            new SurfaceNoise { surface = SurfaceType.Metal, multiplier = 1.6f },
            new SurfaceNoise { surface = SurfaceType.Water, multiplier = 1.35f },
        };

        [Header("Weapons")]
        [Tooltip("Scales every weapon's noiseRadius.")]
        [SerializeField] private float weaponNoiseMultiplier = 1f;

        private void OnEnable()
        {
            if (footsteps != null) footsteps.Footstep += OnFootstep;
            if (weapons != null) weapons.NoiseEmitted += OnWeaponNoise;
        }

        private void OnDisable()
        {
            if (footsteps != null) footsteps.Footstep -= OnFootstep;
            if (weapons != null) weapons.NoiseEmitted -= OnWeaponNoise;
        }

        private void OnFootstep(SurfaceType surface, float loudness)
        {
            NoiseSystem.Emit(transform.position, stepRadius * loudness * SurfaceMultiplier(surface), NoiseKind.Footstep, gameObject);
        }

        private void OnWeaponNoise(Vector3 position, float radius)
        {
            bool melee = weapons.Current != null && weapons.Current.Data.kind == WeaponKind.Melee;
            NoiseSystem.Emit(position, radius * weaponNoiseMultiplier, melee ? NoiseKind.Melee : NoiseKind.Gunshot, gameObject);
        }

        private float SurfaceMultiplier(SurfaceType surface)
        {
            if (surfaces != null)
                foreach (SurfaceNoise s in surfaces)
                    if (s.surface == surface) return s.multiplier;
            return 1f;
        }
    }
}
