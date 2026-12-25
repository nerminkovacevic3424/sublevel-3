using UnityEngine;

namespace HorrorGame.Core
{
    /// <summary>
    /// Completes an objective when Complete() is called: hook it to any UnityEvent in the
    /// Inspector (a door's On Unlocked, a switch's On Interact, a scare's On Scare).
    /// </summary>
    public class ObjectiveCompleter : MonoBehaviour
    {
        [SerializeField] private ObjectiveData objective;

        public void Complete()
        {
            if (GameManager.Instance != null) GameManager.Instance.CompleteObjective(objective);
        }
    }
}
