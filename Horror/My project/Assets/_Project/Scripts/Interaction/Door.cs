using HorrorGame.AI;
using HorrorGame.Items;
using HorrorGame.Saving;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

namespace HorrorGame.Interaction
{
    /// <summary>
    /// A door you open and close with E. Hinged doors swing away from you; sliding doors move
    /// by an offset (sideways or up like a shutter). Locks: none, keycard (uses an ItemData from
    /// the inventory) or jammed (opened only by script via Unlock()).
    /// Opening and closing makes noise enemies can hear. Enemies barge through unlocked doors
    /// after beating on them for a moment (EnemyBrain calls EnemyPush); locked doors block their pathfinding with a carving NavMeshObstacle.
    /// A status light shows red while locked and green once unlocked.
    /// </summary>
    [SelectionBase]
    public class Door : Interactable, ISaveable
    {
        [Header("Parts")]
        [Tooltip("The moving part. For hinged doors its origin must be on the hinge.")]
        [SerializeField] private Transform panel;
        [SerializeField] private AudioSource audioSource;
        [Tooltip("Optional: blocks enemy paths while the door is locked (on the panel).")]
        [SerializeField] private NavMeshObstacle blocker;
        [SerializeField] private Renderer statusLight;
        [SerializeField] private Material lockedLight;
        [SerializeField] private Material unlockedLight;

        [Header("Motion")]
        [SerializeField] private DoorMotion motion = DoorMotion.Hinged;
        [SerializeField] private float openAngle = 100f;
        [Tooltip("Sliding doors: local offset of the open position.")]
        [SerializeField] private Vector3 slideOffset = new Vector3(0f, 2.2f, 0f);
        [SerializeField] private float openTime = 0.9f;
        [SerializeField] private bool startOpen;

        [Header("Lock")]
        [SerializeField] private DoorLock lockMode = DoorLock.Unlocked;
        [SerializeField] private ItemData requiredItem;
        [Tooltip("Remove the item from the inventory when it's used.")]
        [SerializeField] private bool consumeItem;
        [SerializeField] private string lockedMessage = "It's locked.";
        [SerializeField] private string jammedMessage = "It won't budge.";

        [Header("Enemies")]
        [SerializeField] private bool enemiesCanOpen = true;
        [Tooltip("Enemies throw it open this many times faster.")]
        [SerializeField] private float bashSpeed = 3f;
        [Tooltip("Seconds an enemy beats on the closed door before it bursts open (your warning).")]
        [SerializeField] private float bashTime = 1.1f;

        [Header("Events")]
        [SerializeField] private UnityEvent onUnlocked;
        [SerializeField] private UnityEvent onOpened;

        [Header("Audio")]
        [SerializeField] private AudioClip openClip;
        [SerializeField] private AudioClip closeClip;
        [SerializeField] private AudioClip lockedClip;
        [SerializeField] private AudioClip unlockClip;
        [SerializeField] private AudioClip bashClip;
        [Range(0f, 1f)] [SerializeField] private float volume = 0.9f;
        [Tooltip("How far enemies hear it open or close (m).")]
        [SerializeField] private float noiseRadius = 7f;

        private Quaternion closedRotation;
        private Vector3 closedPosition;
        private float progress;
        private float target;
        private float speedMultiplier = 1f;
        private float swingSign = 1f;
        private float pushStart, lastPush = float.NegativeInfinity, nextBang;
        private string openPrompt, closePrompt, unlockPrompt;

        public bool IsOpen { get; private set; }
        public bool IsLocked => lockMode != DoorLock.Unlocked;

        private void Awake()
        {
            if (panel == null) panel = transform;
            closedRotation = panel.localRotation;
            closedPosition = panel.localPosition;
            openPrompt = string.IsNullOrEmpty(prompt) ? "Open" : prompt;
            closePrompt = "Close";
            unlockPrompt = requiredItem != null ? "Use " + requiredItem.displayName : openPrompt;

            if (startOpen && !IsLocked)
            {
                IsOpen = true;
                progress = target = 1f;
            }
            ApplyPose();
            UpdateLockState();
        }

        public override string GetPrompt(PlayerInteractor who)
        {
            if (IsOpen) return closePrompt;
            if (lockMode == DoorLock.Keycard && who.Inventory != null && who.Inventory.Has(requiredItem)) return unlockPrompt;
            return openPrompt;
        }

        public override void Interact(PlayerInteractor who)
        {
            if (IsOpen)
            {
                SetOpen(false, who.transform.position);
                return;
            }

            switch (lockMode)
            {
                case DoorLock.Jammed:
                    Play(lockedClip);
                    who.ShowMessage(jammedMessage);
                    return;

                case DoorLock.Keycard:
                    if (requiredItem != null && who.Inventory != null && who.Inventory.Has(requiredItem))
                    {
                        if (consumeItem) who.Inventory.Remove(requiredItem);
                        Unlock();
                        who.ShowMessage("Used " + requiredItem.displayName);
                        break;
                    }
                    Play(lockedClip);
                    who.ShowMessage(requiredItem != null ? lockedMessage + " Needs: " + requiredItem.displayName : lockedMessage);
                    return;
            }

            SetOpen(true, who.transform.position);
        }

        /// <summary>Unlocks without opening (keycards, or call it from an event for jammed doors).</summary>
        public void Unlock()
        {
            if (!IsLocked) return;
            lockMode = DoorLock.Unlocked;
            Play(unlockClip);
            UpdateLockState();
            onUnlocked?.Invoke();
        }

        /// <summary>Whatever held it is gone: from now on it is an ordinary door with a key.</summary>
        public void Release()
        {
            if (lockMode != DoorLock.Jammed) return;
            if (requiredItem == null) { Unlock(); return; }
            lockMode = DoorLock.Keycard;
            UpdateLockState();
        }

        public void Lock()
        {
            if (IsLocked) return;
            lockMode = DoorLock.Jammed;
            SetOpen(false, transform.position);
            UpdateLockState();
        }

        /// <summary>Opens or closes. "from" is who is doing it (hinged doors swing away from them).</summary>
        public void SetOpen(bool open, Vector3 from)
        {
            if (open == IsOpen || (open && IsLocked)) return;
            IsOpen = open;
            if (open && motion == DoorMotion.Hinged)
                swingSign = transform.InverseTransformPoint(from).z >= 0f ? 1f : -1f;
            if (!open) speedMultiplier = 1f;
            target = open ? 1f : 0f;
            if (!open && audioSource != null) audioSource.Stop(); // still creaking open
            Play(open ? openClip : closeClip);
            NoiseSystem.Emit(transform.position, noiseRadius, NoiseKind.Object, gameObject);
            UpdateLockState();
            if (open) onOpened?.Invoke();
        }

        // --- Save system: "<unlocked>,<open>" e.g. "1,0". Restores instantly and silently.
        public string CaptureState() => (IsLocked ? "0" : "1") + "," + (IsOpen ? "1" : "0");

        public void RestoreState(string state)
        {
            if (string.IsNullOrEmpty(state) || state.Length < 3) return;
            if (state[0] == '1') lockMode = DoorLock.Unlocked;
            else if (lockMode == DoorLock.Unlocked) lockMode = DoorLock.Jammed; // locked again (e.g. by the ending)
            IsOpen = state[2] == '1' && !IsLocked;
            progress = target = IsOpen ? 1f : 0f;
            speedMultiplier = 1f;
            ApplyPose();
            UpdateLockState();
        }

        /// <summary>
        /// Call every frame while an enemy presses against the closed door: it bangs on it, and
        /// after bashTime the door bursts open.
        /// </summary>
        public void EnemyPush(Vector3 from, float breakTime = 0f)
        {
            if (IsOpen || IsLocked || !enemiesCanOpen) return;
            float now = Time.time;
            if (now - lastPush > 0.6f) { pushStart = now; nextBang = now; }
            lastPush = now;
            if (now - pushStart < (breakTime > 0f ? breakTime : bashTime))
            {
                if (now >= nextBang)
                {
                    nextBang = now + 0.5f;
                    if (audioSource != null && bashClip != null) audioSource.PlayOneShot(bashClip, volume * 0.6f);
                }
                return;
            }
            speedMultiplier = bashSpeed;
            Play(bashClip);
            SetOpen(true, from);
        }

        /// <summary>Call while an enemy that can't open doors claws at the closed one: only a sound.</summary>
        public void EnemyScratch()
        {
            if (IsOpen || Time.time < nextBang) return;
            nextBang = Time.time + UnityEngine.Random.Range(1.3f, 2.4f);
            if (audioSource != null && bashClip != null) audioSource.PlayOneShot(bashClip, volume * 0.3f);
        }

        private void Update()
        {
            if (Mathf.Approximately(progress, target)) return;
            progress = Mathf.MoveTowards(progress, target, Time.deltaTime * speedMultiplier / Mathf.Max(openTime, 0.01f));
            ApplyPose();
        }

        private void ApplyPose()
        {
            float eased = Mathf.SmoothStep(0f, 1f, progress);
            if (motion == DoorMotion.Hinged)
                panel.localRotation = closedRotation * Quaternion.Euler(0f, openAngle * swingSign * eased, 0f);
            else
                panel.localPosition = closedPosition + slideOffset * eased;
        }

        private void UpdateLockState()
        {
            if (statusLight != null)
            {
                Material m = IsLocked ? lockedLight : unlockedLight;
                if (m != null) statusLight.sharedMaterial = m;
            }
            // Enemies can't get through locked doors, or closed ones they aren't allowed to open.
            if (blocker != null) blocker.enabled = IsLocked || (!enemiesCanOpen && !IsOpen);
        }

        private void Play(AudioClip clip)
        {
            if (audioSource == null || clip == null) return;
            audioSource.pitch = UnityEngine.Random.Range(0.96f, 1.04f); // never exactly the same twice
            audioSource.PlayOneShot(clip, volume);
        }
    }
}
