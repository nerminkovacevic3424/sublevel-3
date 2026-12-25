using HorrorGame.Player;
using UnityEngine;

namespace HorrorGame.Core
{
    /// <summary>Completes an objective when the player walks into this trigger ("Reach the generator room").</summary>
    [RequireComponent(typeof(Collider))]
    public class ObjectiveTrigger : MonoBehaviour
    {
        [SerializeField] private ObjectiveData objective;
        [Tooltip("Only count it while this is the current objective.")]
        [SerializeField] private bool onlyWhenCurrent = true;

        private void Reset() => GetComponent<Collider>().isTrigger = true;

        private void OnTriggerEnter(Collider other)
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || other.GetComponentInParent<PlayerMotor>() == null) return;
            if (onlyWhenCurrent && gm.CurrentObjective != objective) return;
            gm.CompleteObjective(objective);
        }
    }
}
