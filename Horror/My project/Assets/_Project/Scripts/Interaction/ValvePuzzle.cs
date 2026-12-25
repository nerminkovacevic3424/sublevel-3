using HorrorGame.Saving;
using UnityEngine;
using UnityEngine.Events;

namespace HorrorGame.Interaction
{
    /// <summary>
    /// The pressure puzzle: N valves in a ring, each with Steps positions (a quarter turn each).
    /// Gauge i reads (valve i + valve i-1) mod Steps, so every valve moves two needles.
    /// Get every needle onto Target (the green band) to solve it. Saved: valve positions.
    /// </summary>
    public class ValvePuzzle : MonoBehaviour, ISaveable
    {
        [SerializeField] private int steps = 4;
        [SerializeField] private int target = 2;
        [SerializeField] private int[] startPositions = { 0, 2, 3 };
        [Tooltip("One per valve: the wheel model, spun a quarter turn per step.")]
        [SerializeField] private Transform[] wheels;
        [Tooltip("One per gauge: the needle, rotated around its local z.")]
        [SerializeField] private Transform[] needles;
        [SerializeField] private float needleMinAngle = 70f;
        [SerializeField] private float needleMaxAngle = -70f;
        [SerializeField] private UnityEvent onSolved;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip turnClip;
        [SerializeField] private AudioClip solvedClip;

        private int[] positions;

        public bool IsSolved { get; private set; }
        public int ValveCount => startPositions.Length;

        private int[] Positions => positions ??= (int[])startPositions.Clone();

        private void Start() => Refresh();

        /// <summary>Called by a ValveWheel.</summary>
        public void Turn(int index, PlayerInteractor who)
        {
            if (IsSolved || index < 0 || index >= Positions.Length) return;
            Positions[index] = (Positions[index] + 1) % steps;
            if (audioSource != null && turnClip != null) audioSource.PlayOneShot(turnClip);
            Refresh();

            for (int g = 0; g < Positions.Length; g++)
                if (Reading(g) != target) return;
            IsSolved = true;
            if (audioSource != null && solvedClip != null) audioSource.PlayOneShot(solvedClip);
            if (who != null) who.ShowMessage("All three needles in the green. The pumps roar to life.");
            onSolved?.Invoke();
        }

        public int Reading(int gauge)
        {
            int n = Positions.Length;
            return (Positions[gauge] + Positions[(gauge + n - 1) % n]) % steps;
        }

        private void Refresh()
        {
            for (int i = 0; i < Positions.Length; i++)
            {
                if (wheels != null && i < wheels.Length && wheels[i] != null)
                    wheels[i].localRotation = Quaternion.Euler(0f, 0f, -90f * Positions[i]);
                if (needles != null && i < needles.Length && needles[i] != null)
                    needles[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(needleMinAngle, needleMaxAngle, Reading(i) / (float)(steps - 1)));
            }
        }

        public string CaptureState()
        {
            var chars = new char[Positions.Length + 1];
            for (int i = 0; i < Positions.Length; i++) chars[i] = (char)('0' + Positions[i]);
            chars[Positions.Length] = IsSolved ? 'S' : '-';
            return new string(chars);
        }

        public void RestoreState(string state)
        {
            if (string.IsNullOrEmpty(state)) return;
            for (int i = 0; i < Positions.Length && i < state.Length; i++)
                if (char.IsDigit(state[i])) Positions[i] = (state[i] - '0') % steps;
            IsSolved = state.Length > Positions.Length && state[Positions.Length] == 'S';
            Refresh();
        }
    }
}
