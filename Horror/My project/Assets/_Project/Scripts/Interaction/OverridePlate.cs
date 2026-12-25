using HorrorGame.Core;
using HorrorGame.Items;
using HorrorGame.Saving;
using HorrorGame.Story;
using UnityEngine;
using UnityEngine.Events;

namespace HorrorGame.Interaction
{
    /// <summary>An override: a steel plate with the mark of a hand. It rejects changed flesh, and everybody down here has changed, except Dan.</summary>
    public class OverridePlate : Interactable, ISaveable
    {
        [Tooltip("Optional: opens the cover over the plate.")]
        [SerializeField] private ItemData key;
        [SerializeField] private string locked = "A locked brass cover. There must be a key.";
        [Tooltip("Optional: dead before this step.")]
        [SerializeField] private ObjectiveData needs;
        [SerializeField] private string notYet = "The plate is cold. There's no current.";
        [Tooltip("What happens when he touches it.")]
        [SerializeField] private Cutscene scene;
        [SerializeField] private Renderer mark;
        [SerializeField] private Material markOpen;
        [SerializeField] private GameObject cover;
        [Tooltip("After the scene, while it is still dark.")]
        [SerializeField] private UnityEvent onOpened;

        public bool IsOpen { get; private set; }

        public override bool CanInteract(PlayerInteractor who) => !IsOpen;

        public override void Interact(PlayerInteractor who)
        {
            if (IsOpen) return;
            if (needs != null && GameManager.Instance != null && !GameManager.Instance.IsCompleted(needs)) { who.ShowMessage(notYet); return; }
            if (key != null && !who.Inventory.Has(key)) { who.ShowMessage(locked); return; }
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
            if (cover != null) cover.SetActive(!IsOpen);
            if (IsOpen && mark != null && markOpen != null) mark.sharedMaterial = markOpen;
        }

        public string CaptureState() => IsOpen ? "1" : "0";
        public void RestoreState(string state) { IsOpen = state == "1"; Show(); }
    }
}
