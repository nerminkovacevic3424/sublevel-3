using HorrorGame.Items;
using UnityEngine;

namespace HorrorGame.Interaction
{
    /// <summary>
    /// A document in the world. E opens it in the note reader and adds it to the inventory
    /// (Tab) to re-read later. It stays in the world.
    /// </summary>
    public class NotePickup : Interactable
    {
        [SerializeField] private NoteData note;
        [SerializeField] private AudioClip pickupClip;
        [Range(0f, 1f)] [SerializeField] private float volume = 0.7f;

        public NoteData Note => note;

        private string cachedPrompt;

        public override string GetPrompt(PlayerInteractor who)
        {
            if (cachedPrompt == null) cachedPrompt = note != null ? "Read: " + note.title : prompt;
            return cachedPrompt;
        }

        public override bool CanInteract(PlayerInteractor who) => note != null && who.NoteReader != null;

        public override void Interact(PlayerInteractor who)
        {
            if (pickupClip != null) AudioSource.PlayClipAtPoint(pickupClip, transform.position, volume);
            bool isNew = who.Inventory != null && who.Inventory.AddNote(note);
            who.NoteReader.Open(note);
            if (isNew) who.ShowMessage("Note added to inventory [Tab]");
        }
    }
}
