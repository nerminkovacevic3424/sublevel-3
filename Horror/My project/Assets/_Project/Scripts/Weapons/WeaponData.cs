using UnityEngine;

namespace HorrorGame.Weapons
{
    public enum WeaponKind
    {
        Hitscan,
        Melee,
        /// <summary>Fires a physical projectile (flare gun).</summary>
        Projectile
    }

    /// <summary>
    /// All stats for one weapon. Create via Assets > Create > Horror > Weapon Data.
    /// The same asset drives every gun, the flare gun and the melee weapons with different values.
    /// </summary>
    [CreateAssetMenu(fileName = "WeaponData", menuName = "Horror/Weapon Data")]
    public class WeaponData : ScriptableObject
    {
        [Header("Identity")]
        public string displayName = "Pistol";
        public WeaponKind kind = WeaponKind.Hitscan;

        [Header("Damage")]
        [Tooltip("Damage per bullet / pellet / swing.")]
        public float damage = 25f;
        [Tooltip("Max hit distance (m). For melee: reach.")]
        public float range = 40f;
        [Tooltip("Damage multiplier over distance (x = 0..1 of range).")]
        public AnimationCurve damageFalloff = AnimationCurve.Linear(0f, 1f, 1f, 0.6f);
        [Tooltip("Push applied to physics objects and ragdolls.")]
        public float impactForce = 4f;

        [Header("Firing")]
        [Tooltip("Shots (or swings) per second.")]
        public float fireRate = 3f;
        [Tooltip("Hold the trigger to keep firing.")]
        public bool automatic = false;
        public int pelletsPerShot = 1;
        [Tooltip("Extra targets a bullet passes through (revolver). Each loses Penetration Damage Loss of its damage.")]
        public int penetration = 0;
        [Range(0f, 1f)] public float penetrationDamageLoss = 0.35f;

        [Header("Spread (degrees)")]
        public float hipSpread = 1.2f;
        public float aimSpread = 0.3f;
        [Tooltip("Spread multiplier while moving.")]
        public float moveSpreadMultiplier = 1.8f;

        [Header("Ammo")]
        public AmmoType ammoType = AmmoType.Pistol;
        public int magazineSize = 8;
        [Tooltip("Rounds loaded when the game starts.")]
        public int startLoaded = 8;
        [Tooltip("Magazine reload: total time. One-at-a-time reload: time per round.")]
        public float reloadTime = 1.6f;
        [Tooltip("Shotgun style: load one round at a time; firing interrupts it.")]
        public bool reloadOneAtATime = false;
        [Tooltip("Delay before the first round goes in (one-at-a-time reload only).")]
        public float reloadStartDelay = 0.3f;

        [Header("Projectile")]
        [Tooltip("Spawned at the muzzle for Projectile weapons. Needs a FlareProjectile (or other Projectile) on it.")]
        public Projectile projectilePrefab;
        public float projectileSpeed = 28f;

        [Header("Melee")]
        [Tooltip("Radius of the sphere cast for melee hits.")]
        public float meleeRadius = 0.35f;
        [Tooltip("Wind-up before the hit lands (s).")]
        public float meleeHitDelay = 0.15f;

        [Header("Recoil")]
        [Tooltip("Camera kick up (degrees).")]
        public float recoilUp = 2f;
        [Tooltip("Random sideways camera kick (± degrees).")]
        public float recoilSide = 0.6f;
        [Tooltip("Weapon model kick back (m).")]
        public float viewKickBack = 0.05f;
        [Tooltip("Weapon model kick up (degrees).")]
        public float viewKickRotation = 8f;

        [Header("Handling")]
        [Tooltip("Time after switching before it can fire (s).")]
        public float equipTime = 0.35f;
        [Tooltip("Camera field of view while aiming.")]
        public float aimFov = 55f;

        [Header("Muzzle flash (lights the room briefly)")]
        public Color flashColor = new Color(1f, 0.75f, 0.45f);
        public float flashIntensity = 10f;
        public float flashRange = 10f;
        public float flashDuration = 0.05f;

        [Header("Noise (heard by enemies in Phase 4)")]
        public float noiseRadius = 25f;

        [Header("Audio")]
        [Tooltip("Gunshot, or swing whoosh for melee. One is picked at random.")]
        public AudioClip[] fireClips;
        public AudioClip dryFireClip;
        public AudioClip reloadStartClip;
        [Tooltip("Each round inserted (one-at-a-time reload), or the new magazine going in.")]
        public AudioClip reloadInsertClip;
        [Tooltip("Magazine reload: when the insert and end sounds play, as a part of the reload time.")]
        [Range(0f, 1f)] public float reloadInsertAt = 0.66f;
        [Range(0f, 1f)] public float reloadEndAt = 0.84f;
        public AudioClip reloadEndClip;
        public AudioClip equipClip;
        public AudioClip meleeHitFleshClip;
        public AudioClip meleeHitWorldClip;
        [Tooltip("Hits on particular surfaces. Anything not listed uses the clip above.")]
        public MeleeSurfaceSound[] meleeSurfaceClips;
        [Range(0f, 1f)] public float volume = 0.9f;

        /// <summary>What hitting this surface sounds like with a melee weapon.</summary>
        public AudioClip MeleeClip(Surfaces.SurfaceType surface)
        {
            if (meleeSurfaceClips != null)
                foreach (MeleeSurfaceSound s in meleeSurfaceClips)
                    if (s.surface == surface && s.clip != null) return s.clip;
            return meleeHitWorldClip;
        }

        [System.Serializable]
        public struct MeleeSurfaceSound
        {
            public Surfaces.SurfaceType surface;
            public AudioClip clip;
        }

        public float TimeBetweenShots => fireRate > 0f ? 1f / fireRate : 0.5f;
        public bool UsesAmmo => kind != WeaponKind.Melee && ammoType != AmmoType.None;
    }
}
