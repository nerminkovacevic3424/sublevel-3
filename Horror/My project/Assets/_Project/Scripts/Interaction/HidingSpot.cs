using System.Collections;
using UnityEngine;

namespace HorrorGame.Interaction
{
    /// <summary>
    /// A locker or a bed the player can hide in with E, and leave with E. The doors swing open and
    /// shut around them. What monsters make of it is decided in PlayerHiding and EnemyPerception.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class HidingSpot : Interactable
    {
        [Tooltip("Where the hidden player is: feet on the floor, facing the way they look out.")]
        [SerializeField] private Transform inside;
        [Tooltip("Where they step out to (also where a monster stands to listen).")]
        [SerializeField] private Transform exit;
        [Tooltip("Eye height while hidden.")]
        [SerializeField] private float eyeHeight = 1.5f;
        [Tooltip("How far the player can turn their head either way (degrees).")]
        [SerializeField] private float lookRange = 32f;
        [Tooltip("The view is through a locker's slats rather than from under something.")]
        [SerializeField] private bool slats = true;
        [SerializeField] private string leavePrompt = "Get out";

        [Header("Doors (optional)")]
        [SerializeField] private Transform leftDoor;
        [SerializeField] private Transform rightDoor;
        [SerializeField] private float openAngle = 95f;
        [SerializeField] private AudioSource source;
        [SerializeField] private AudioClip[] openClips;
        [SerializeField] private AudioClip[] closeClips;

        private float open;
        private Coroutine swing;

        public Transform Inside => inside;
        public Transform Exit => exit;
        public float EyeHeight => eyeHeight;
        public float LookRange => lookRange;
        public bool Slats => slats;
        public bool Occupied { get; set; }

        private static readonly System.Collections.Generic.List<HidingSpot> all = new System.Collections.Generic.List<HidingSpot>();
        /// <summary>Every place to hide that is switched on (for the one who checks them).</summary>
        public static System.Collections.Generic.IReadOnlyList<HidingSpot> All => all;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => all.Clear();

        private void OnEnable() => all.Add(this);
        private void OnDisable() => all.Remove(this);

        /// <summary>A fist on the door, and a hand trying the handle. Also with somebody inside.</summary>
        public void Knock(AudioClip clip)
        {
            if (source != null && clip != null) source.PlayOneShot(clip);
            else if (clip != null) AudioSource.PlayClipAtPoint(clip, transform.position + Vector3.up);
        }

        public override string GetPrompt(PlayerInteractor who) => Occupied ? leavePrompt : prompt;

        public override void Interact(PlayerInteractor who)
        {
            var hiding = who.GetComponentInParent<Player.PlayerHiding>();
            if (hiding == null) return;
            if (Occupied) hiding.Leave(); else hiding.Enter(this);
        }

        /// <summary>Swings the doors. Opening is loud enough to be heard close by.</summary>
        public void Swing(bool opening, float seconds)
        {
            AudioClip[] clips = opening ? openClips : closeClips;
            if (source != null && clips != null && clips.Length > 0) source.PlayOneShot(clips[Random.Range(0, clips.Length)]);
            if (leftDoor == null && rightDoor == null) return;
            if (swing != null) StopCoroutine(swing);
            swing = StartCoroutine(SwingTo(opening ? 1f : 0f, seconds));
        }

        /// <summary>Something shakes the doors from the inside.</summary>
        public void Rattle(AudioClip clip, float seconds = 1.5f)
        {
            if (Occupied || swing != null || open > 0f) return;
            if (source != null && clip != null) source.PlayOneShot(clip);
            swing = StartCoroutine(RattleDoors(seconds));
        }

        private IEnumerator RattleDoors(float seconds)
        {
            for (float end = Time.time + seconds; Time.time < end;)
            {
                float angle = Random.Range(0f, 7f);
                if (leftDoor != null) leftDoor.localRotation = Quaternion.Euler(0f, LeftSign(leftDoor) * angle, 0f);
                if (rightDoor != null) rightDoor.localRotation = Quaternion.Euler(0f, LeftSign(rightDoor) * Random.Range(0f, 7f), 0f);
                yield return new WaitForSeconds(Random.Range(0.03f, 0.08f));
            }
            swing = null;
            swing = StartCoroutine(SwingTo(0f, 0.1f));
            if (leftDoor != null) leftDoor.localRotation = Quaternion.identity;
            if (rightDoor != null) rightDoor.localRotation = Quaternion.identity;
        }

        /// <summary>Seen from the inside the doors are drawn by the screen overlay, so the real ones step aside.</summary>
        public void ShowDoors(bool visible)
        {
            foreach (Transform door in new[] { leftDoor, rightDoor })
                if (door != null) foreach (Renderer r in door.GetComponentsInChildren<Renderer>()) r.enabled = visible;
        }

        private IEnumerator SwingTo(float target, float seconds)
        {
            while (!Mathf.Approximately(open, target))
            {
                open = Mathf.MoveTowards(open, target, Time.deltaTime / Mathf.Max(seconds, 0.01f));
                float angle = Mathf.SmoothStep(0f, openAngle, open);
                if (leftDoor != null) leftDoor.localRotation = Quaternion.Euler(0f, LeftSign(leftDoor) * angle, 0f);
                if (rightDoor != null) rightDoor.localRotation = Quaternion.Euler(0f, LeftSign(rightDoor) * angle, 0f);
                yield return null;
            }
            swing = null;
        }

        // Hinged on its outer edge: the door on the -x side opens by turning one way, the other the opposite.
        private static float LeftSign(Transform door) => door.localPosition.x < 0f ? 1f : -1f;
    }
}
