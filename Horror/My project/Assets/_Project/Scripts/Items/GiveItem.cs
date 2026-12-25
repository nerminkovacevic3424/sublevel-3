using System.Collections;
using HorrorGame.Core;
using UnityEngine;

namespace HorrorGame.Items
{
    /// <summary>Puts something into the player's pocket when told to. A save from before this item existed gets it as well, once it is past that point.</summary>
    public class GiveItem : MonoBehaviour
    {
        [SerializeField] private ItemData item;
        [Tooltip("Whoever has passed this step has the item.")]
        [SerializeField] private ObjectiveData passed;

        private IEnumerator Start()
        {
            yield return null; // the save is back in place by now
            if (GameManager.Instance != null && GameManager.Instance.IsCompleted(passed)) Give();
        }

        public void Give()
        {
            var inventory = FindAnyObjectByType<PlayerInventory>();
            if (inventory != null && !inventory.Has(item)) inventory.Add(item);
        }
    }
}
