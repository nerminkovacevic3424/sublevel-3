using HorrorGame.Player;
using UnityEngine;

namespace HorrorGame.Events
{
    /// <summary>Where a chase begins, or the place that has to be reached to end it.</summary>
    [RequireComponent(typeof(Collider))]
    public class ChaseTrigger : MonoBehaviour
    {
        [SerializeField] private ChaseRun chase;
        [SerializeField] private bool ends = true;

        private void Reset() => GetComponent<Collider>().isTrigger = true;

        private void OnTriggerStay(Collider other)
        {
            if ((ends ? !chase.IsRunning : chase.IsRunning || chase.IsDone) || other.GetComponentInParent<PlayerMotor>() == null) return;
            if (ends) chase.End(); else chase.Begin();
        }
    }
}
