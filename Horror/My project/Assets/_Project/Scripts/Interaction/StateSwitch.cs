using HorrorGame.Saving;
using UnityEngine;
using UnityEngine.Events;

namespace HorrorGame.Interaction
{
    /// <summary>
    /// A one-way lever or switch. E throws it: the lever rotates, objects in Enable When On
    /// switch on, Disable When On switch off, and On Switched fires once. Saved: loading
    /// restores the lever and the object states silently (without firing the event again).
    /// </summary>
    public class StateSwitch : Interactable, ISaveable
    {
        [SerializeField] private string message;
        [Tooltip("Locked out until Release() is called (e.g. by a puzzle).")]
        [SerializeField] private bool lockedOut;
        [SerializeField] private string lockedMessage = "It's locked out.";
        [SerializeField] private AudioClip lockedClip;
        [SerializeField] private Transform lever;
        [SerializeField] private Vector3 leverOffEuler = new Vector3(-40f, 0f, 0f);
        [SerializeField] private Vector3 leverOnEuler = new Vector3(40f, 0f, 0f);
        [SerializeField] private GameObject[] enableWhenOn;
        [SerializeField] private GameObject[] disableWhenOn;
        [SerializeField] private Renderer statusLight;
        [SerializeField] private Material offMaterial;
        [SerializeField] private Material onMaterial;
        [SerializeField] private UnityEvent onSwitched;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip clip;

        public bool IsOn { get; private set; }

        private void Awake() => Apply();

        public override bool CanInteract(PlayerInteractor who) => !IsOn;

        public override void Interact(PlayerInteractor who)
        {
            if (IsOn) return;
            if (lockedOut)
            {
                if (audioSource != null && lockedClip != null) audioSource.PlayOneShot(lockedClip);
                if (who != null) who.ShowMessage(lockedMessage);
                return;
            }
            IsOn = true;
            Apply();
            if (audioSource != null && clip != null) audioSource.PlayOneShot(clip);
            if (!string.IsNullOrEmpty(message) && who != null) who.ShowMessage(message);
            onSwitched?.Invoke();
        }

        /// <summary>Ends the lock-out.</summary>
        public void Release() => lockedOut = false;

        private void Apply()
        {
            if (lever != null) lever.localRotation = Quaternion.Euler(IsOn ? leverOnEuler : leverOffEuler);
            if (enableWhenOn != null) foreach (GameObject go in enableWhenOn) if (go != null) go.SetActive(IsOn);
            if (disableWhenOn != null) foreach (GameObject go in disableWhenOn) if (go != null) go.SetActive(!IsOn);
            if (statusLight != null && onMaterial != null && offMaterial != null)
                statusLight.sharedMaterial = IsOn ? onMaterial : offMaterial;
        }

        public string CaptureState() => (IsOn ? "1" : "0") + (lockedOut ? "L" : "");

        public void RestoreState(string state)
        {
            if (string.IsNullOrEmpty(state)) return;
            IsOn = state[0] == '1';
            lockedOut = state.Length > 1 && state[1] == 'L';
            Apply();
        }
    }
}
