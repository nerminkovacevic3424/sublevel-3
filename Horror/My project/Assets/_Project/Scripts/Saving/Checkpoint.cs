using UnityEngine;

namespace HorrorGame.Saving
{
    /// <summary>
    /// Walk through this trigger to save a checkpoint. Fires once per scene load.
    /// The player respawns just in front of this object (0.8 m along its blue axis), facing that way.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class Checkpoint : MonoBehaviour
    {
        [Tooltip("Unique name, used by the save system.")]
        [SerializeField] private string checkpointId = "checkpoint";
        [Tooltip("Respawn where the player entered instead of at this object.")]
        [SerializeField] private bool usePlayerPosition = false;

        private bool used;

        private void Reset() => GetComponent<Collider>().isTrigger = true;

        private void OnTriggerEnter(Collider other)
        {
            if (used) return;
            var player = other.GetComponentInParent<PlayerCheckpointState>();
            if (player == null || !player.IsAlive) return;

            used = true;
            // Respawn just past the trigger so reloading doesn't trigger it again straight away.
            Vector3 position = usePlayerPosition ? player.transform.position : transform.position + transform.forward * 0.8f;
            float yaw = usePlayerPosition ? player.transform.eulerAngles.y : transform.eulerAngles.y;
            player.SaveCheckpoint(checkpointId, position, yaw, announce: true);
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.2f, 1f, 0.4f, 0.8f);
            Gizmos.DrawWireCube(transform.position + Vector3.up, new Vector3(0.6f, 2f, 0.6f));
            Gizmos.DrawLine(transform.position + Vector3.up, transform.position + Vector3.up + transform.forward);
        }
    }
}
