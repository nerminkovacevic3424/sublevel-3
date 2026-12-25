using System;
using HorrorGame.Items;
using HorrorGame.Player;
using HorrorGame.UI;
using UnityEngine;

namespace HorrorGame.Interaction
{
    /// <summary>
    /// Finds what the player is looking at (a thin sphere cast from the camera, about 12 times a
    /// second rather than every frame) and uses it when E is pressed. Walls in the way block it.
    /// Also the hub other interaction scripts talk to: inventory, note reader, on-screen messages.
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] private PlayerInputHandler input;
        [Tooltip("The player camera.")]
        [SerializeField] private Transform view;
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private NoteReaderUI noteReader;
        [SerializeField] private MenuStack menus;

        [SerializeField] private float reach = 2.2f;
        [Tooltip("Thickness of the look ray, so small things are easy to target.")]
        [SerializeField] private float radius = 0.06f;
        [Tooltip("What the look ray hits. Exclude the Player layer.")]
        [SerializeField] private LayerMask mask = ~0;
        [SerializeField] private float checkInterval = 0.08f;

        private float timer;

        public Interactable Focus { get; private set; }
        public PlayerInventory Inventory => inventory;
        public NoteReaderUI NoteReader => noteReader;
        public MenuStack Menus => menus;

        /// <summary>Raised when the looked-at interactable changes (null = nothing).</summary>
        public event Action<Interactable> FocusChanged;
        /// <summary>Short on-screen messages: "It's locked.", "Picked up ...".</summary>
        public event Action<string> MessageShown;

        private void OnEnable()
        {
            if (input != null) input.InteractPressed += OnInteract;
        }

        private void OnDisable()
        {
            if (input != null) input.InteractPressed -= OnInteract;
            SetFocus(null);
        }

        private void Update()
        {
            timer -= Time.unscaledDeltaTime;
            if (timer > 0f) return;
            timer = checkInterval;
            bool blocked = (menus != null && menus.IsOpen) || (input != null && !input.GameplayInputEnabled); // menus, death
            SetFocus(blocked ? null : Probe());
        }

        public void ShowMessage(string text)
        {
            if (!string.IsNullOrEmpty(text)) MessageShown?.Invoke(text);
        }

        private void OnInteract()
        {
            if (menus != null && (menus.IsOpen || Time.unscaledTime - menus.LastClosedTime < 0.2f)) return;
            Interactable target = Probe(); // fresh check, not up to 80 ms old
            if (target == null) return;
            target.Interact(this);
            timer = 0f; // refresh the prompt right away (e.g. "Open" -> "Close")
        }

        /// <summary>While in a hiding spot E always means that spot (null: back to normal).</summary>
        public void Hold(Interactable target) => held = target;

        private Interactable held;

        private Interactable Probe()
        {
            if (held != null) return held;
            if (view == null) return null;
            if (!Physics.SphereCast(view.position, radius, view.forward, out RaycastHit hit, reach, mask, QueryTriggerInteraction.Ignore))
                return null;
            var interactable = hit.collider.GetComponentInParent<Interactable>();
            return interactable != null && interactable.isActiveAndEnabled && interactable.CanInteract(this) ? interactable : null;
        }

        private void SetFocus(Interactable target)
        {
            if (target == Focus) return;
            Focus = target;
            FocusChanged?.Invoke(target);
        }
    }
}
