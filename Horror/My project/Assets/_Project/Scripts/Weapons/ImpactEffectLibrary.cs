using System;
using HorrorGame.Combat;
using HorrorGame.Pooling;
using HorrorGame.Surfaces;
using UnityEngine;

namespace HorrorGame.Weapons
{
    /// <summary>
    /// Which particles and decals to spawn when something is hit, per surface
    /// (concrete dust, metal sparks, water splash) plus blood for flesh.
    /// Surfaces are detected with the same rules as footsteps (FootstepLibrary).
    /// All effects come from the EffectPool, so nothing is instantiated mid-fight.
    /// Create via Assets > Create > Horror > Impact Effect Library.
    /// </summary>
    [CreateAssetMenu(fileName = "ImpactEffectLibrary", menuName = "Horror/Impact Effect Library")]
    public class ImpactEffectLibrary : ScriptableObject
    {
        [Serializable]
        public class SurfaceImpact
        {
            public SurfaceType surface;
            public PooledEffect effect;
            [Tooltip("Bullet hole. Leave empty for surfaces that shouldn't keep marks (water).")]
            public PooledEffect decal;
        }

        [Tooltip("Reuses the footstep surface rules (SurfaceIdentifier, physics material, tag).")]
        [SerializeField] private FootstepLibrary surfaceRules;
        [SerializeField] private SurfaceImpact[] surfaces;
        [SerializeField] private PooledEffect defaultEffect;
        [SerializeField] private PooledEffect defaultDecal;

        [Header("Flesh")]
        [SerializeField] private PooledEffect fleshEffect;
        [SerializeField] private PooledEffect bloodDecal;
        [Tooltip("How far behind a hit target blood can splatter onto walls.")]
        [SerializeField] private float bloodSplatterDistance = 2.5f;
        [Tooltip("Chance per hit to also drip blood on the floor below.")]
        [SerializeField, Range(0f, 1f)] private float floorBloodChance = 0.6f;
        [SerializeField] private Vector2 bloodScale = new Vector2(0.35f, 0.9f);
        [SerializeField] private Vector2 bulletHoleScale = new Vector2(0.06f, 0.09f);

        // Reused for every splatter raycast: no allocations during combat.
        private readonly RaycastHit[] hitBuffer = new RaycastHit[8];

        public SurfaceType SurfaceOf(Collider hit) => surfaceRules != null ? surfaceRules.Resolve(hit) : SurfaceType.Concrete;

        /// <summary>Dust/sparks/splash and (optionally) a bullet hole at a world hit.</summary>
        public void SpawnSurfaceImpact(RaycastHit hit, bool leaveDecal)
        {
            SurfaceType surface = SurfaceOf(hit.collider);
            SurfaceImpact entry = Find(surface);

            PooledEffect effect = entry != null && entry.effect != null ? entry.effect : defaultEffect;
            EffectPool.Instance.Spawn(effect, hit.point + hit.normal * 0.02f, Quaternion.LookRotation(hit.normal));

            if (!leaveDecal) return;
            PooledEffect decal = entry != null ? entry.decal : defaultDecal;
            // Don't leave holes on moving physics objects (they'd float in the air).
            if (decal != null && hit.rigidbody == null)
                PlaceDecal(decal, hit.point, hit.normal, hit.collider.transform, bulletHoleScale);
        }

        /// <summary>Blood spray at the hit, splatter on the wall behind, and sometimes drips on the floor.</summary>
        public void SpawnFleshImpact(RaycastHit hit, Vector3 shotDirection, LayerMask worldMask)
        {
            EffectPool.Instance.Spawn(fleshEffect, hit.point, Quaternion.LookRotation(-shotDirection));
            if (bloodDecal == null) return;

            if (TryFindWorldSurface(hit.point, shotDirection, bloodSplatterDistance, worldMask, out RaycastHit wall))
                PlaceDecal(bloodDecal, wall.point, wall.normal, wall.collider.transform, bloodScale);

            if (UnityEngine.Random.value < floorBloodChance &&
                TryFindWorldSurface(hit.point, Vector3.down, 3f, worldMask, out RaycastHit floor))
                PlaceDecal(bloodDecal, floor.point, floor.normal, floor.collider.transform, bloodScale * 0.7f);
        }

        private SurfaceImpact Find(SurfaceType surface)
        {
            if (surfaces == null) return null;
            foreach (SurfaceImpact s in surfaces)
                if (s.surface == surface) return s;
            return null;
        }

        /// <summary>Nearest static, non-damageable surface along a ray (skips the body that was hit).</summary>
        private bool TryFindWorldSurface(Vector3 origin, Vector3 direction, float distance, LayerMask mask, out RaycastHit result)
        {
            result = default;
            int count = Physics.RaycastNonAlloc(origin, direction, hitBuffer, distance, mask, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            bool found = false;

            for (int i = 0; i < count; i++)
            {
                RaycastHit h = hitBuffer[i];
                if (h.distance >= best || h.rigidbody != null) continue;
                if (h.collider.GetComponentInParent<IDamageable>() != null) continue;
                best = h.distance;
                result = h;
                found = true;
            }
            return found;
        }

        private static void PlaceDecal(PooledEffect prefab, Vector3 point, Vector3 normal, Transform surface, Vector2 scaleRange)
        {
            // Small random offset stops overlapping decals from flickering (z-fighting).
            Vector3 position = point + normal * UnityEngine.Random.Range(0.004f, 0.012f);
            Quaternion rotation = Quaternion.LookRotation(-normal) * Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(0f, 360f));
            PooledEffect decal = EffectPool.Instance.Spawn(prefab, position, rotation);
            if (decal == null) return;

            float size = UnityEngine.Random.Range(scaleRange.x, scaleRange.y);
            decal.transform.localScale = new Vector3(size, size, 1f);
        }
    }
}
