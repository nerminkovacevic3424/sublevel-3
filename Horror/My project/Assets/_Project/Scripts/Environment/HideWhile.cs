using UnityEngine;

namespace HorrorGame.Environment
{
    /// <summary>Takes other things out of the picture for as long as it is switched on, and then puts them back.</summary>
    [ExecuteAlways]
    public class HideWhile : MonoBehaviour
    {
        [SerializeField] private GameObject[] things = new GameObject[0];
        private bool[] were;

        private void OnEnable()
        {
            were = new bool[things.Length];
            for (int i = 0; i < things.Length; i++)
                if (things[i] != null && things[i].activeSelf) { were[i] = true; things[i].SetActive(false); }
        }

        private void OnDisable()
        {
            if (were == null) return;
            for (int i = 0; i < things.Length && i < were.Length; i++) if (were[i] && things[i] != null) things[i].SetActive(true);
            were = null;
        }
    }
}
