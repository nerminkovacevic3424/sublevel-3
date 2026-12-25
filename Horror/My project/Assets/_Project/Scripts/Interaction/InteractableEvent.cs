using HorrorGame.Saving;
using UnityEngine;
using UnityEngine.Events;

namespace HorrorGame.Interaction
{
    /// <summary>
    /// A general-purpose "press E to do something": wire any actions in the Inspector
    /// (turn on a light, start a ScareEvent, play a sound...). Optionally works only once.
    /// </summary>
    public class InteractableEvent : Interactable, ISaveable
    {
        [SerializeField] private bool onlyOnce;
        [SerializeField] private string message;
        [SerializeField] private AudioClip clip;
        [Range(0f, 1f)] [SerializeField] private float volume = 0.8f;
        [Tooltip("Dead until PowerOn() is called (e.g. by a generator puzzle).")]
        [SerializeField] private bool needsPower;
        [SerializeField] private string noPowerMessage = "No power.";
        [SerializeField] private AudioClip noPowerClip;
        [SerializeField] private UnityEvent onInteract;

        private bool used;

        public override bool CanInteract(PlayerInteractor who) => !(onlyOnce && used);

        public override void Interact(PlayerInteractor who)
        {
            if (onlyOnce && used) return;
            if (needsPower)
            {
                if (noPowerClip != null) AudioSource.PlayClipAtPoint(noPowerClip, transform.position, volume);
                who.ShowMessage(noPowerMessage);
                return;
            }
            used = true;
            if (clip != null) AudioSource.PlayClipAtPoint(clip, transform.position, volume);
            who.ShowMessage(message);
            onInteract?.Invoke();
        }

        public void PowerOn() => needsPower = false;

        // --- Save system: "used" survives (its effects save themselves, e.g. the door it unlocked).
        public string CaptureState() => (used ? "1" : "0") + (needsPower ? "" : "P");
        public void RestoreState(string state) 
        {
            if (string.IsNullOrEmpty(state)) return;
            used = state[0] == '1';
            if (used || state.Length > 1) needsPower = false;
        }
    }
}
