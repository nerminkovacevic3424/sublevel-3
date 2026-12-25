using UnityEngine;

namespace HorrorGame.Core
{
    /// <summary>
    /// Takes some of the medkits away on harder runs. Runs after GameManager has restored a save,
    /// so a kit that was taken away stays away.
    /// </summary>
    [DefaultExecutionOrder(1002)]
    public class SupplyRules : MonoBehaviour
    {
        [Tooltip("Gone on Normal and Nightmare (about a third of them all).")]
        [SerializeField] private GameObject[] goneOnNormal = new GameObject[0];
        [Tooltip("Gone on Nightmare as well.")]
        [SerializeField] private GameObject[] goneOnNightmare = new GameObject[0];

        private void Start()
        {
            if (Difficulty.Level == DifficultyLevel.Easy) return;
            Remove(goneOnNormal);
            if (Difficulty.Level == DifficultyLevel.Nightmare) Remove(goneOnNightmare);
        }

        private static void Remove(GameObject[] kits)
        {
            foreach (GameObject kit in kits) if (kit != null) kit.SetActive(false);
        }
    }
}
