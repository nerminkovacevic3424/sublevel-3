using HorrorGame.Items;
using UnityEngine;

namespace HorrorGame.Interaction
{
    /// <summary>An item lying in the world (keycard, key...). E puts it in the inventory.</summary>
    public class ItemPickup : Interactable
    {
        [SerializeField] private ItemData item;
        [SerializeField] private AudioClip pickupClip;
        [Range(0f, 1f)] [SerializeField] private float volume = 0.8f;

        private string cachedPrompt;

        public override string GetPrompt(PlayerInteractor who)
        {
            if (cachedPrompt == null) cachedPrompt = item != null ? "Take " + item.displayName : prompt;
            return cachedPrompt;
        }

        public override bool CanInteract(PlayerInteractor who) => item != null && who.Inventory != null;

        public override void Interact(PlayerInteractor who)
        {
            if (!who.Inventory.Add(item)) return;
            if (pickupClip != null) AudioSource.PlayClipAtPoint(pickupClip, transform.position, volume);
            who.ShowMessage("Picked up " + item.displayName);
            gameObject.SetActive(false);
        }
    }
}
