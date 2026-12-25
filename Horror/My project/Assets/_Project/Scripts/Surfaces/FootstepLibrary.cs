using System;
using System.Collections.Generic;
using UnityEngine;

namespace HorrorGame.Surfaces
{
    /// <summary>
    /// Footstep and landing clips per surface, plus the rules for working out which
    /// surface a collider is. Detection order:
    /// 1. A SurfaceIdentifier on the collider or a parent.
    /// 2. The collider's Physics Material, via the mapping list.
    /// 3. The collider's tag, if it matches a SurfaceType name ("Concrete", "Metal", "Water", "Wood").
    /// 4. The default surface.
    /// Create via Assets > Create > Horror > Footstep Library.
    /// </summary>
    [CreateAssetMenu(fileName = "FootstepLibrary", menuName = "Horror/Footstep Library")]
    public class FootstepLibrary : ScriptableObject
    {
        [Serializable]
        public class SurfaceSounds
        {
            public SurfaceType surface;
            public AudioClip[] footsteps;
            [Tooltip("Optional. Falls back to a footstep clip if empty.")]
            public AudioClip[] landings;
            [Range(0f, 1f)] public float volume = 0.7f;
        }

        [Serializable]
        public class MaterialMapping
        {
            public PhysicsMaterial material;
            public SurfaceType surface;
        }

        [SerializeField] private SurfaceType defaultSurface = SurfaceType.Concrete;
        [SerializeField] private SurfaceSounds[] surfaces;
        [SerializeField] private MaterialMapping[] materialMappings;

        public SurfaceType DefaultSurface => defaultSurface;

        private Dictionary<SurfaceType, SurfaceSounds> soundLookup;
        private Dictionary<string, SurfaceType> tagLookup;

        /// <summary>Works out what a collider is made of. Called once per footstep, not per frame.</summary>
        public SurfaceType Resolve(Collider collider)
        {
            if (collider == null) return defaultSurface;

            SurfaceIdentifier identifier = collider.GetComponentInParent<SurfaceIdentifier>();
            if (identifier != null) return identifier.Surface;

            PhysicsMaterial material = collider.sharedMaterial;
            if (material != null && materialMappings != null)
            {
                foreach (MaterialMapping mapping in materialMappings)
                    if (mapping.material == material) return mapping.surface;
            }

            BuildLookups();
            if (tagLookup.TryGetValue(collider.tag, out SurfaceType fromTag)) return fromTag;

            return defaultSurface;
        }

        /// <summary>Returns the sound set for a surface, or the default surface's set, or null.</summary>
        public SurfaceSounds GetSounds(SurfaceType surface)
        {
            BuildLookups();
            if (soundLookup.TryGetValue(surface, out SurfaceSounds sounds)) return sounds;
            soundLookup.TryGetValue(defaultSurface, out sounds);
            return sounds;
        }

        private void BuildLookups()
        {
            if (soundLookup != null) return;

            soundLookup = new Dictionary<SurfaceType, SurfaceSounds>();
            if (surfaces != null)
                foreach (SurfaceSounds s in surfaces)
                    soundLookup[s.surface] = s;

            tagLookup = new Dictionary<string, SurfaceType>();
            foreach (SurfaceType type in Enum.GetValues(typeof(SurfaceType)))
                tagLookup[type.ToString()] = type;
        }

        // Rebuild after edits in the Inspector.
        private void OnValidate() => soundLookup = null;
        private void OnEnable() => soundLookup = null;
    }
}
