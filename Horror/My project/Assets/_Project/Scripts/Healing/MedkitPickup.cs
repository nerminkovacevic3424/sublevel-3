using UnityEngine;

namespace HorrorGame.Healing
{
    /// <summary>
    /// A medkit lying in the world. Walk into it to pick it up; if you already carry the
    /// maximum it stays where it is. Needs a trigger collider.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class MedkitPickup : MonoBehaviour
    {
        [SerializeField] private int amount = 1;
        [SerializeField] private AudioClip pickupClip;
        [Range(0f, 1f)] [SerializeField] private float volume = 0.8f;

        private void Reset() => GetComponent<Collider>().isTrigger = true;

        private void OnTriggerStay(Collider other)
        {
            var medkits = other.GetComponentInParent<PlayerMedkits>();
            if (medkits == null || !HorrorGame.Items.PickupReach.Clear(transform.position, other)) return;

            int taken = medkits.Add(amount);
            if (taken <= 0) return;

            amount -= taken;
            if (pickupClip != null) AudioSource.PlayClipAtPoint(pickupClip, transform.position, volume);
            if (amount <= 0) gameObject.SetActive(false); // not destroyed: the save system remembers it was taken
        }
    }
}
