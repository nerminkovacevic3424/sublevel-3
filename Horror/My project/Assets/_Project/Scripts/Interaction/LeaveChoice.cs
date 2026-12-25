using HorrorGame.Core;
using HorrorGame.Items;
using HorrorGame.Story;
using UnityEngine;

namespace HorrorGame.Interaction
{
    /// <summary>
    /// The ladder out of Tom's room: leave the last override closed. Somebody who answered the voice can't just go home, it
    /// would call the next one: he lies down in bed 17. Somebody who never answered it climbs out alone.
    /// </summary>
    public class LeaveChoice : Interactable
    {
        [Tooltip("He reads the letter first.")]
        [SerializeField] private NoteData letter;
        [SerializeField] private string unread = "Not without reading what he wrote.";
        [SerializeField] private string sure = "If I go now it stays shut, and I leave him here.";
        [SerializeField] private LastOverride plate;
        [SerializeField] private Cutscene answered, neverAnswered;
        [SerializeField] private string answeredName = "The seventeenth bed", neverName = "Never answer it";

        private float asked = float.NegativeInfinity;

        public override string GetPrompt(PlayerInteractor who) => Time.time < asked + 7f ? "Leave it closed. Go." : prompt;
        public override bool CanInteract(PlayerInteractor who) => plate == null || !plate.IsOpen;

        public override void Interact(PlayerInteractor who)
        {
            if (letter != null && !who.Inventory.HasNote(letter)) { who.ShowMessage(unread); return; }
            if (Time.time >= asked + 7f) { asked = Time.time; who.ShowMessage(sure); return; }
            var story = FindAnyObjectByType<StoryDirector>();
            bool never = story != null && story.Replies == 0;
            GameManager.Instance.BeginEnding(null, null, never ? neverAnswered : answered, null, never ? neverName : answeredName);
        }
    }
}
