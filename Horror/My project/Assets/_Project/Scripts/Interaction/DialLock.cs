using HorrorGame.Saving;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace HorrorGame.Interaction
{
    /// <summary>
    /// A combination lock with a row of dials (DialKnob turns one). When the digits match the
    /// code it releases: the door unlocks and swings open, and On Solved fires. Each dial's
    /// digit shows on a Text label. Saved: digits and whether it's open.
    /// </summary>
    public class DialLock : MonoBehaviour, ISaveable
    {
        [Tooltip("The combination, one digit per dial, e.g. 4916.")]
        [SerializeField] private string code = "0000";
        [SerializeField] private Text[] digitLabels;
        [SerializeField] private Door door;
        [SerializeField] private UnityEvent onSolved;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip clickClip;
        [SerializeField] private AudioClip solvedClip;
        [SerializeField] private Color normalColor = new Color(0.85f, 0.85f, 0.75f);
        [SerializeField] private Color solvedColor = new Color(0.4f, 1f, 0.5f);

        private int[] digits;

        public bool IsSolved { get; private set; }
        public int DialCount => code.Length;

        private int[] Digits => digits ??= new int[code.Length];

        private void Awake() => Refresh();

        /// <summary>Turns one dial to its next digit. Returns a message for the player when it opens.</summary>
        public void Turn(int index, PlayerInteractor who)
        {
            if (IsSolved || index < 0 || index >= Digits.Length) return;
            Digits[index] = (Digits[index] + 1) % 10;
            if (audioSource != null && clickClip != null)
            {
                audioSource.pitch = 0.9f + 0.05f * Digits[index] / 2f;
                audioSource.PlayOneShot(clickClip);
            }
            Refresh();
            if (!Matches()) return;

            IsSolved = true;
            Refresh();
            if (audioSource != null && solvedClip != null)
            {
                audioSource.pitch = 1f;
                audioSource.PlayOneShot(solvedClip);
            }
            if (door != null)
            {
                door.Unlock();
                door.SetOpen(true, who != null ? who.transform.position : transform.position);
            }
            if (who != null) who.ShowMessage("The lock clicks open.");
            onSolved?.Invoke();
        }

        /// <summary>Somebody has locked the door again and spun the dials. The code is still the same.</summary>
        public void Relock()
        {
            IsSolved = false;
            for (int i = 0; i < Digits.Length; i++) Digits[i] = 0;
            Refresh();
            if (door != null) door.Lock();
        }

        public int DigitAt(int index) => index >= 0 && index < Digits.Length ? Digits[index] : 0;

        private bool Matches()
        {
            for (int i = 0; i < Digits.Length; i++)
                if (code[i] - '0' != Digits[i]) return false;
            return true;
        }

        private void Refresh()
        {
            if (digitLabels == null) return;
            for (int i = 0; i < digitLabels.Length && i < Digits.Length; i++)
            {
                if (digitLabels[i] == null) continue;
                digitLabels[i].text = Digits[i].ToString();
                digitLabels[i].color = IsSolved ? solvedColor : normalColor;
            }
        }

        // --- Save: the digits, then "S" if solved.
        public string CaptureState()
        {
            var chars = new char[Digits.Length + 1];
            for (int i = 0; i < Digits.Length; i++) chars[i] = (char)('0' + Digits[i]);
            chars[Digits.Length] = IsSolved ? 'S' : '-';
            return new string(chars);
        }

        public void RestoreState(string state)
        {
            if (string.IsNullOrEmpty(state)) return;
            for (int i = 0; i < Digits.Length && i < state.Length; i++)
                if (char.IsDigit(state[i])) Digits[i] = state[i] - '0';
            IsSolved = state.Length > Digits.Length && state[Digits.Length] == 'S';
            Refresh();
        }
    }
}
