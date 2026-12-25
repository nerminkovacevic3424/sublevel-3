using HorrorGame.Interaction;
using HorrorGame.Player;
using UnityEngine;

namespace HorrorGame.Core
{
    /// <summary>
    /// Inside the escape lift: when the player steps in (and the required objective is done)
    /// the lift door shuts, the lift groans into motion and the ending starts.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class EndingTrigger : MonoBehaviour
    {
        [Tooltip("Must be completed first (e.g. 'Restore power'), otherwise nothing happens.")]
        [SerializeField] private ObjectiveData requiredObjective;
        [Tooltip("Completed when the ending starts.")]
        [SerializeField] private ObjectiveData finalObjective;
        [SerializeField] private Door liftDoor;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip departClip;
        [Range(0f, 1f)] [SerializeField] private float volume = 1f;
        [SerializeField] private float cameraShake = 0.35f;

        private void Reset() => GetComponent<Collider>().isTrigger = true;

        private void OnTriggerEnter(Collider other)
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.IsEnding) return;
            var motor = other.GetComponentInParent<PlayerMotor>();
            if (motor == null) return;
            if (requiredObjective != null && !gm.IsCompleted(requiredObjective)) return;

            if (audioSource != null && departClip != null) audioSource.PlayOneShot(departClip, volume);
            var look = motor.GetComponent<PlayerLook>();
            if (look != null) look.AddShake(cameraShake);
            gm.BeginEnding(liftDoor, finalObjective);
        }
    }
}
