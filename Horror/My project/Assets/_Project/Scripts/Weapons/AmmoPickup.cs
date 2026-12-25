using UnityEngine;

namespace HorrorGame.Weapons
{
    /// <summary>
    /// Small walk-over ammo pickup. If the player can't carry it all, the rest stays
    /// in the box. (Phase 5 moves pickups to the E-key interaction system.)
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class AmmoPickup : MonoBehaviour
    {
        [SerializeField] private AmmoType ammoType = AmmoType.Pistol;
        [SerializeField] private int amount = 6;
        [SerializeField] private AudioClip pickupClip;
        [SerializeField, Range(0f, 1f)] private float pickupVolume = 0.7f;

        private void Reset()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void Start() => amount = HorrorGame.Core.Difficulty.Ammo(amount);

        private void OnTriggerStay(Collider other)
        {
            if (!other.CompareTag("Player")) return;

            AmmoInventory inventory = other.GetComponentInParent<AmmoInventory>();
            if (inventory == null || !HorrorGame.Items.PickupReach.Clear(transform.position, other)) return;

            int added = inventory.Add(ammoType, amount);
            if (added <= 0) return; // carrying the max: leave it here

            if (pickupClip != null)
                AudioSource.PlayClipAtPoint(pickupClip, transform.position, pickupVolume);

            amount -= added;
            if (amount <= 0) gameObject.SetActive(false); // not destroyed: the save system remembers it was taken
        }
    }
}
