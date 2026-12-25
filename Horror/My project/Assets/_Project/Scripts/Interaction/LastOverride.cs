using HorrorGame.Player;
using HorrorGame.Saving;
using HorrorGame.Story;
using UnityEngine;
using UnityEngine.Events;

namespace HorrorGame.Interaction
{
    /// <summary>
    /// The third override, with Tom's burned hand still on it. To open it the player lifts his hand off the plate and puts
    /// their own there. The game never does it for them: they can also climb back up (see LeaveChoice).
    /// </summary>
    public class LastOverride : Interactable, ISaveable
    {
        [SerializeField] private string liftPrompt = "Lift Tom's hand off the plate";
        [SerializeField] private string openPrompt = "Put your own hand there";
        [Tooltip("Tom as he was found, and with his hand in his lap.")]
        [SerializeField] private GameObject holding, letGo;
        [SerializeField] private AudioSource source;
        [SerializeField] private AudioClip liftClip;
        [Tooltip("Has current again once it is open.")]
        [SerializeField] private GameObject[] on = new GameObject[0], off = new GameObject[0];
        [SerializeField] private Cutscene scene;
        [SerializeField] private UnityEvent onOpened;

        public bool IsLifted { get; private set; }
        public bool IsOpen { get; private set; }

        private void Awake() => Show();

        public override string GetPrompt(PlayerInteractor who) => IsLifted ? openPrompt : liftPrompt;
        public override bool CanInteract(PlayerInteractor who) => !IsOpen;

        public override void Interact(PlayerInteractor who)
        {
            if (IsOpen) return;
            if (!IsLifted)
            {
                IsLifted = true;
                if (source != null && liftClip != null) source.PlayOneShot(liftClip);
                Show();
                return;
            }
            IsOpen = true;
            if (scene != null) scene.Play(Opened, 0f); else Opened();
        }

        private void Opened()
        {
            Show();
            onOpened?.Invoke();
        }

        private void Show()
        {
            foreach (GameObject g in on) if (g != null && IsOpen) g.SetActive(true);
            foreach (GameObject g in off) if (g != null && IsOpen) g.SetActive(false);
            if (holding != null) holding.SetActive(!IsLifted);
            if (letGo != null) letGo.SetActive(IsLifted);
        }

        public string CaptureState() => IsOpen ? "2" : IsLifted ? "1" : "0";
        public void RestoreState(string state) { IsOpen = state == "2"; IsLifted = IsOpen || state == "1"; Show(); }
    }
}
