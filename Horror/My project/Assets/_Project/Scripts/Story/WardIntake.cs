using HorrorGame.Core;
using HorrorGame.Interaction;
using HorrorGame.Player;
using HorrorGame.Saving;
using HorrorGame.Weapons;
using UnityEngine;

namespace HorrorGame.Story
{
    /// <summary>What the Warden does with somebody he finds in a wrecked lift: takes the guns, and locks them up.</summary>
    public class WardIntake : MonoBehaviour
    {
        [SerializeField] private WeaponLocker locker;
        [Tooltip("On the floor of the cell.")]
        [SerializeField] private Transform cell;
        [SerializeField] private string checkpointId = "ward_cell";

        public void LockUp()
        {
            var motor = FindAnyObjectByType<PlayerMotor>();
            var body = motor.GetComponent<CharacterController>();
            locker.Confiscate(motor.GetComponentInChildren<WeaponController>(true));
            body.enabled = false;
            motor.transform.position = cell.position;
            body.enabled = true;
            motor.Halt();
            motor.GetComponent<PlayerLook>().SetView(cell.eulerAngles.y, 0f);
            Physics.SyncTransforms();
            var state = motor.GetComponentInChildren<PlayerCheckpointState>();
            state.SaveCheckpoint(checkpointId, cell.position, cell.eulerAngles.y, announce: true);
        }
    }
}
