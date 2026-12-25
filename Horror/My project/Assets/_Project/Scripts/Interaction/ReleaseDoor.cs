using UnityEngine;

namespace HorrorGame.Interaction
{
    /// <summary>Switched on when the bolts of a door have been drawn (also when a save is loaded): the door then only needs its key.</summary>
    public class ReleaseDoor : MonoBehaviour
    {
        [SerializeField] private Door door;

        private void OnEnable() { if (door != null) door.Release(); }
    }
}
