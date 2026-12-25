using System;
using System.Collections;
using HorrorGame.Core;
using HorrorGame.Items;
using HorrorGame.Player;
using HorrorGame.Saving;
using UnityEngine;
using UnityEngine.Events;

namespace HorrorGame.Story
{
    /// <summary>A short scene in the middle of the game, shown once: on walking into its box, after a page has been read, or when told to.</summary>
    public class Cutscene : MonoBehaviour, ISaveable
    {
        [SerializeField] private IntroSequence screen;
        [SerializeField] private IntroSequence.Shot[] shots = new IntroSequence.Shot[0];
        [Tooltip("Optional: plays once this page has been read and put away.")]
        [SerializeField] private NoteData afterNote;
        [Tooltip("Optional: walking in only counts after this step.")]
        [SerializeField] private ObjectiveData needs;
        [SerializeField] private bool stayDark;
        [Tooltip("In the dark, before the player sees again.")]
        [SerializeField] private UnityEvent onFinished;

        private PlayerInventory inventory;

        public bool Played { get; private set; }
        public bool IsPlaying { get; private set; }
        public int ShotCount => shots.Length;

        private void Start()
        {
            inventory = afterNote != null ? FindAnyObjectByType<PlayerInventory>() : null;
            if (inventory != null) inventory.NoteAdded += OnNote;
        }

        private void OnDestroy() { if (inventory != null) inventory.NoteAdded -= OnNote; }

        private void OnNote(NoteData note) { if (note == afterNote && !Played) StartCoroutine(AfterReading()); }

        private IEnumerator AfterReading()
        {
            var input = inventory.GetComponentInChildren<PlayerInputHandler>();
            yield return new WaitForSeconds(0.2f); // the page opens, and stops the game's clock
            while (!input.GameplayInputEnabled || UI.SubtitleUI.IsBusy) yield return null;
            yield return new WaitForSeconds(0.5f);
            Play(null, 0f);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (Played || other.GetComponentInParent<PlayerMotor>() == null) return;
            if (needs != null && (GameManager.Instance == null || !GameManager.Instance.IsCompleted(needs))) return;
            Play(null, 0f);
        }

        /// <summary>For a scene that may be seen again (the automatic test).</summary>
        public void Forget() => Played = false;

        /// <summary>For an event without arguments.</summary>
        public void PlayNow() => Play(null, 0f);

        public void Play(Action then, float delay)
        {
            if (Played) { then?.Invoke(); return; }
            Played = true;
            StartCoroutine(Run(then, delay));
        }

        private IEnumerator Run(Action then, float delay)
        {
            IsPlaying = true;
            if (delay > 0f) yield return new WaitForSeconds(delay);
            yield return screen.PlayScene(shots, () => onFinished?.Invoke(), stayDark);
            IsPlaying = false;
            then?.Invoke();
        }

        public string CaptureState() => Played ? "1" : "0";
        public void RestoreState(string state) => Played = state == "1";
    }
}
