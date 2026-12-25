using HorrorGame.Interaction;
using HorrorGame.UI;
using UnityEngine;

namespace HorrorGame.Story
{
    /// <summary>Dr. Hale is deaf, and answers in writing. The voice on the radio can't hear a pen, so it has nothing to say to any of it.</summary>
    public class HaleTalk : Interactable
    {
        [TextArea(1, 4)] [SerializeField] private string[] pages = new string[0];
        [SerializeField] private AudioSource pen;
        [SerializeField] private AudioClip[] scratches = new AudioClip[0];

        private int next;
        private float until;

        public override bool CanInteract(PlayerInteractor who) => Time.time >= until;

        public override void Interact(PlayerInteractor who)
        {
            if (pages.Length == 0) return;
            string text = pages[Mathf.Min(next, pages.Length - 1)];
            next++;
            float seconds = SubtitleUI.ReadingTime(text) + 1f;
            until = Time.time + seconds;
            if (pen != null && scratches.Length > 0) pen.PlayOneShot(scratches[next % scratches.Length]);
            SubtitleUI.Say("Dr. Hale writes", text, seconds);
        }
    }
}
