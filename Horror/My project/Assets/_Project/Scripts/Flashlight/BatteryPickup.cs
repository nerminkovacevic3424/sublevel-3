using UnityEngine;

namespace HorrorGame.Lighting
{
    /// <summary>
    /// Walk-over battery pickup. Recharges the player's flashlight and destroys itself.
    /// If the battery is already full it stays where it is, so it isn't wasted.
    /// (Phase 5 moves pickups to the E-key interaction system and inventory.)
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class BatteryPickup : MonoBehaviour
    {
        [SerializeField] private float chargeAmount = 35f;
        [SerializeField] private AudioClip pickupClip;
        [SerializeField, Range(0f, 1f)] private float pickupVolume = 0.7f;

        private void Reset()
        {
            // Make sure the collider is a trigger when the component is first added.
            GetComponent<Collider>().isTrigger = true;
        }

        private void OnTriggerStay(Collider other)
        {
            if (!other.CompareTag("Player") || !HorrorGame.Items.PickupReach.Clear(transform.position, other)) return;

            Flashlight flashlight = other.GetComponentInChildren<Flashlight>();
            if (flashlight == null || !flashlight.AddCharge(chargeAmount)) return;

            if (pickupClip != null)
                AudioSource.PlayClipAtPoint(pickupClip, transform.position, pickupVolume);

            gameObject.SetActive(false); // not destroyed: the save system remembers it was taken
        }
    }
}
