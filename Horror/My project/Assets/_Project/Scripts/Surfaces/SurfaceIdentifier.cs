using UnityEngine;

namespace HorrorGame.Surfaces
{
    /// <summary>
    /// Explicitly marks a collider (or a whole parent object, e.g. a room's floor group)
    /// as a surface type. Takes priority over physics-material and tag detection.
    /// </summary>
    public class SurfaceIdentifier : MonoBehaviour
    {
        [SerializeField] private SurfaceType surface = SurfaceType.Concrete;
        public SurfaceType Surface => surface;
    }
}
