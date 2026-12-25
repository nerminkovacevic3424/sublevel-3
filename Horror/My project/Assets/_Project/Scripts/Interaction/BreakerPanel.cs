using HorrorGame.Saving;
using UnityEngine;
using UnityEngine.Events;

namespace HorrorGame.Interaction
{
    /// <summary>
    /// The breaker puzzle: a row of breakers, each with a lamp. Flipping one also flips its
    /// neighbours. Light every lamp green to solve it (fires On Solved, e.g. open a shutter).
    /// The starting pattern comes from pressing the Scramble breakers on a solved panel, so
    /// it can always be solved. Needs power first (a FuseBox), otherwise the lamps stay dark.
    /// Saved: lamp pattern and solved state.
    /// </summary>
    public class BreakerPanel : MonoBehaviour, ISaveable
    {
        [SerializeField] private Renderer[] lamps;
        [Tooltip("The lever of each breaker, tilted up (on) or down (off). Optional.")]
        [SerializeField] private Transform[] levers;
        [SerializeField] private Material lampOn;
        [SerializeField] private Material lampOff;
        [SerializeField] private Material lampDark;
        [Tooltip("Breakers pressed on a solved panel to make the starting pattern.")]
        [SerializeField] private int[] scramble = { 1, 3 };
        [SerializeField] private FuseBox power;
        [Tooltip("Unlocked and opened when solved (optional).")]
        [SerializeField] private Door shutter;
        [SerializeField] private UnityEvent onSolved;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip flipClip;
        [SerializeField] private AudioClip solvedClip;
        [SerializeField] private AudioClip deadClip;

        private bool[] on;
        private bool wasPowered;

        public bool IsSolved { get; private set; }
        public bool IsPowered => power == null || power.IsPowered;
        public int Count => lamps != null ? lamps.Length : 0;

        private bool[] On
        {
            get
            {
                if (on != null) return on;
                on = new bool[Count];
                for (int i = 0; i < on.Length; i++) on[i] = true;
                foreach (int s in scramble) Toggle(s);
                return on;
            }
        }

        private void Start() => Refresh();

        // Lamps light up the moment the power comes on; checked a few times a second, not every frame.
        private void OnEnable() => InvokeRepeating(nameof(CheckPower), 0.5f, 0.5f);
        private void OnDisable() => CancelInvoke(nameof(CheckPower));

        private void CheckPower()
        {
            if (IsPowered == wasPowered) return;
            Refresh();
        }

        /// <summary>Called by a BreakerSwitch.</summary>
        public void Flip(int index, PlayerInteractor who)
        {
            if (IsSolved || index < 0 || index >= Count) return;
            if (!IsPowered)
            {
                if (audioSource != null && deadClip != null) audioSource.PlayOneShot(deadClip);
                if (who != null) who.ShowMessage("The breakers are dead. No power.");
                return;
            }

            Toggle(index);
            if (audioSource != null && flipClip != null) audioSource.PlayOneShot(flipClip);

            bool all = true;
            foreach (bool b in On) all &= b;
            if (all)
            {
                IsSolved = true;
                if (audioSource != null && solvedClip != null) audioSource.PlayOneShot(solvedClip);
                if (who != null) who.ShowMessage("All breakers green. Somewhere, heavy machinery starts to move.");
                if (shutter != null)
                {
                    shutter.Unlock();
                    shutter.SetOpen(true, shutter.transform.position - shutter.transform.forward);
                }
                onSolved?.Invoke();
            }
            Refresh();
        }

        public bool IsOn(int index) => index >= 0 && index < Count && On[index];

        private void Toggle(int index)
        {
            bool[] state = On; // creates the starting pattern on first use
            for (int i = index - 1; i <= index + 1; i++)
                if (i >= 0 && i < state.Length) state[i] = !state[i];
        }

        private void Refresh()
        {
            wasPowered = IsPowered;
            for (int i = 0; i < Count; i++)
            {
                if (lamps[i] != null)
                    lamps[i].sharedMaterial = !wasPowered ? lampDark : On[i] ? lampOn : lampOff;
                if (levers != null && i < levers.Length && levers[i] != null)
                    levers[i].localRotation = Quaternion.Euler(On[i] ? -35f : 35f, 0f, 0f);
            }
        }

        // --- Save: one character per breaker ("10110"), then "S" if solved.
        public string CaptureState()
        {
            var chars = new char[Count + 1];
            for (int i = 0; i < Count; i++) chars[i] = On[i] ? '1' : '0';
            chars[Count] = IsSolved ? 'S' : '-';
            return new string(chars);
        }

        public void RestoreState(string state)
        {
            if (string.IsNullOrEmpty(state)) return;
            for (int i = 0; i < Count && i < state.Length; i++) On[i] = state[i] == '1';
            IsSolved = state.Length > Count && state[Count] == 'S';
            Refresh();
        }
    }
}
