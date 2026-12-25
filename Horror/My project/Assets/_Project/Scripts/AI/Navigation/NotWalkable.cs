using UnityEngine;

namespace HorrorGame.AI
{
    /// <summary>
    /// Monsters go around everything below this object instead of climbing onto it, however low it is
    /// (read by RuntimeNavMesh when it builds).
    /// </summary>
    [DisallowMultipleComponent]
    public class NotWalkable : MonoBehaviour { }
}
