using HorrorGame.Items;
using HorrorGame.Saving;
using UnityEngine;
using UnityEngine.Events;

namespace HorrorGame.Interaction
{
    /// <summary>
    /// A fuse box with one slot per fuse item. E inserts every fuse the player carries (they
    /// leave the inventory). With all slots filled it powers up: objects in Enable When Powered
    /// switch on (lamps, status lights), Disable When Powered switch off, and On Powered fires
    /// once (sounds, scares, objectives). Saved: loading restores the slots and power silently.
    /// </summary>
    public class FuseBox : Interactable, ISaveable
    {
        [Tooltip("One fuse item per slot.")]
        [SerializeField] private ItemData[] fuses;
        [Tooltip("The fuse model in each slot, hidden until inserted (same order as Fuses).")]
        [SerializeField] private GameObject[] slotModels;
        [SerializeField] private GameObject[] enableWhenPowered;
        [SerializeField] private GameObject[] disableWhenPowered;
        [SerializeField] private UnityEvent onPowered;

        [Header("Sound")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip insertClip;
        [SerializeField] private AudioClip poweredClip;
        [SerializeField] private AudioClip missingClip;

        private bool[] inserted;
        private string cachedPrompt;
        private int cachedCount = -1;

        public bool IsPowered { get; private set; }
        public int InsertedCount
        {
            get
            {
                int n = 0;
                foreach (bool b in Slots) if (b) n++;
                return n;
            }
        }

        private bool[] Slots => inserted ??= new bool[fuses != null ? fuses.Length : 0];

        private void Awake() => ApplyVisuals();

        public override string GetPrompt(PlayerInteractor who)
        {
            int count = InsertedCount;
            if (cachedPrompt == null || count != cachedCount)
            {
                cachedCount = count;
                cachedPrompt = "Fuse box (" + count + "/" + Slots.Length + ")";
            }
            return cachedPrompt;
        }

        public override bool CanInteract(PlayerInteractor who) => !IsPowered;

        public override void Interact(PlayerInteractor who)
        {
            if (IsPowered) return;
            int added = 0;
            for (int i = 0; i < Slots.Length; i++)
            {
                if (Slots[i] || fuses[i] == null || who.Inventory == null || !who.Inventory.Has(fuses[i])) continue;
                who.Inventory.Remove(fuses[i]);
                Slots[i] = true;
                added++;
            }

            int count = InsertedCount;
            if (added == 0)
            {
                Play(missingClip);
                who.ShowMessage("Empty fuse slots: " + (Slots.Length - count) + ". Find the missing fuses.");
                return;
            }

            Play(insertClip);
            ApplyVisuals();
            if (count < Slots.Length)
            {
                who.ShowMessage("Fuse inserted (" + count + "/" + Slots.Length + ").");
                return;
            }

            IsPowered = true;
            ApplyVisuals();
            Play(poweredClip);
            who.ShowMessage("The fuse box hums. Power is back on this level.");
            onPowered?.Invoke();
        }

        private void ApplyVisuals()
        {
            if (slotModels != null)
                for (int i = 0; i < slotModels.Length && i < Slots.Length; i++)
                    if (slotModels[i] != null) slotModels[i].SetActive(Slots[i]);
            if (enableWhenPowered != null)
                foreach (GameObject go in enableWhenPowered) if (go != null) go.SetActive(IsPowered);
            if (disableWhenPowered != null)
                foreach (GameObject go in disableWhenPowered) if (go != null) go.SetActive(!IsPowered);
        }

        private void Play(AudioClip clip)
        {
            if (clip != null && audioSource != null) audioSource.PlayOneShot(clip);
        }

        // --- Save: one character per slot ("101"), then "P" if powered.
        public string CaptureState()
        {
            var chars = new char[Slots.Length + 1];
            for (int i = 0; i < Slots.Length; i++) chars[i] = Slots[i] ? '1' : '0';
            chars[Slots.Length] = IsPowered ? 'P' : '-';
            return new string(chars);
        }

        public void RestoreState(string state)
        {
            if (string.IsNullOrEmpty(state)) return;
            for (int i = 0; i < Slots.Length && i < state.Length; i++) Slots[i] = state[i] == '1';
            IsPowered = state.Length > Slots.Length && state[Slots.Length] == 'P';
            ApplyVisuals();
        }
    }
}
