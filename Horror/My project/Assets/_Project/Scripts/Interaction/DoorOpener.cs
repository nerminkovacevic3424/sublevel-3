using UnityEngine;

namespace HorrorGame.Interaction
{
    /// <summary>Lets an event raise a shutter: unlocks a door and opens it.</summary>
    public class DoorOpener : MonoBehaviour
    {
        [SerializeField] private Door door;

        public void Open()
        {
            door.Unlock();
            door.SetOpen(true, transform.position);
        }
    }
}
