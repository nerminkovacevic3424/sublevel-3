using UnityEngine;
namespace HorrorGame.Interaction
{
    public sealed class HardwareLifetime : MonoBehaviour
    {
        public Mesh owned;
        void OnDestroy() { if (owned) Destroy(owned); }
    }
}
