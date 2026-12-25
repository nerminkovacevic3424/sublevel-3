using HorrorGame.AI;
using HorrorGame.Saving;
using UnityEngine;
using UnityEngine.Events;

namespace HorrorGame.Interaction
{
    /// <summary>
    /// Base for wall-panel puzzles worked with buttons (PuzzleButton calls Press). Handles what
    /// they all share: needing another panel solved first, sounds, the noise of a mistake
    /// (enemies hear it), opening a door and firing On Solved, and saving.
    /// </summary>
    public abstract class PuzzlePanel : MonoBehaviour, ISaveable
    {
        [Header("Needs first (optional)")]
        [SerializeField] private PuzzlePanel requires;
        [SerializeField] private string requiresMessage = "It's dead. Something else has to run first.";

        [Header("When solved")]
        [SerializeField] private Door door;
        [SerializeField] private string solvedMessage = "Done.";
        [SerializeField] private UnityEvent onSolved;
        [Tooltip("Shows the panel's state (optional).")]
        [SerializeField] private Renderer statusLight;
        [SerializeField] private Material unsolvedMaterial;
        [SerializeField] private Material solvedMaterial;

        [Header("Sound")]
        [SerializeField] protected AudioSource audioSource;
        [SerializeField] private AudioClip pressClip;
        [Tooltip("Optional: one of these instead, never the same twice in a row.")]
        [SerializeField] private AudioClip[] pressClips = new AudioClip[0];
        private int lastPress;
        [SerializeField] private AudioClip wrongClip;
        [SerializeField] private AudioClip solvedClip;
        [Tooltip("How far enemies hear a mistake (m).")]
        [SerializeField] private float mistakeNoise = 11f;

        public bool IsSolved { get; private set; }
        public bool IsAvailable => requires == null || requires.IsSolved;

        /// <summary>A button was pressed on an unsolved, available panel.</summary>
        protected abstract void OnPress(int index, PlayerInteractor who);
        /// <summary>Update lamps and pieces to match the state.</summary>
        protected abstract void Refresh();
        /// <summary>Progress to save besides "solved".</summary>
        protected virtual string CaptureProgress() => "";
        protected virtual void RestoreProgress(string progress) { }

        protected virtual void Start() => RefreshAll();

        /// <summary>Called by a PuzzleButton.</summary>
        public void Press(int index, PlayerInteractor who)
        {
            if (IsSolved) return;
            if (!IsAvailable)
            {
                Play(wrongClip, 1f);
                if (who != null) who.ShowMessage(requiresMessage);
                return;
            }
            OnPress(index, who);
        }

        protected void PlayPress(float pitch = 1f)
        {
            if (pressClips.Length > 1) lastPress = (lastPress + Random.Range(1, pressClips.Length)) % pressClips.Length;
            Play(pressClips.Length > 0 ? pressClips[lastPress] : pressClip, pitch);
        }

        /// <summary>A mistake: a harsh buzz that carries down the halls.</summary>
        protected void Mistake(PlayerInteractor who, string message)
        {
            Play(wrongClip, 0.8f);
            NoiseSystem.Emit(transform.position, mistakeNoise, NoiseKind.Object, gameObject);
            if (who != null) who.ShowMessage(message);
        }

        public void Solve(PlayerInteractor who)
        {
            if (IsSolved) return;
            IsSolved = true;
            Play(solvedClip, 1f);
            if (who != null) who.ShowMessage(solvedMessage);
            RefreshAll();
            if (door != null)
            {
                door.Unlock();
                door.SetOpen(true, who != null ? who.transform.position : transform.position);
            }
            onSolved?.Invoke();
        }

        private void RefreshAll()
        {
            if (statusLight != null)
            {
                Material m = IsSolved ? solvedMaterial : unsolvedMaterial;
                if (m != null) statusLight.sharedMaterial = m;
            }
            Refresh();
        }

        private void Play(AudioClip clip, float pitch)
        {
            if (audioSource == null || clip == null) return;
            audioSource.pitch = pitch;
            audioSource.PlayOneShot(clip);
        }

        // --- Save: "S" or "-", then the panel's own progress.
        public string CaptureState() => (IsSolved ? "S" : "-") + CaptureProgress();

        public void RestoreState(string state)
        {
            if (string.IsNullOrEmpty(state)) return;
            IsSolved = state[0] == 'S';
            RestoreProgress(state.Substring(1));
            RefreshAll();
        }
    }
}
