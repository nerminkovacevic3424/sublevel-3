using HorrorGame.Items;
using HorrorGame.Story;
using HorrorGame.UI;
using UnityEngine;

namespace HorrorGame.Interaction
{
    /// <summary>A tape recorder. Plays its lines as often as you like; the transcript goes into the files the first time.</summary>
    public class Tape : Interactable
    {
        [SerializeField] private NoteData transcript;
        [SerializeField] private StoryLine[] lines = new StoryLine[0];
        [SerializeField] private AudioSource source;
        [SerializeField] private AudioClip click;

        public StoryLine[] Lines => lines;

        public override bool CanInteract(PlayerInteractor who) => !SubtitleUI.IsBusy;

        public override void Interact(PlayerInteractor who)
        {
            if (source != null && click != null) source.PlayOneShot(click);
            foreach (StoryLine l in lines) SubtitleUI.Say(l.speaker, l.text, l.seconds, l.clip);
            if (transcript != null && who.Inventory != null) who.Inventory.AddNote(transcript);
        }
    }
}
