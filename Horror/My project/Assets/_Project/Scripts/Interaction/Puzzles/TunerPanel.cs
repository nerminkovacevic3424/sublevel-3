using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace HorrorGame.Interaction
{
    /// <summary>A radio: buttons 0-3 move the needle (-1, -0.1, +0.1, +1), 4 listens. The hiss thins out near the right station.</summary>
    public class TunerPanel : PuzzlePanel
    {
        [SerializeField] private int target = 966; // tenths of a megahertz
        [SerializeField] private int minimum = 880, maximum = 1079;
        [SerializeField] private int start = 904;
        [SerializeField] private Text display;
        [SerializeField] private Transform needle;
        [SerializeField] private float needleTravel = 0.4f;
        [SerializeField] private AudioSource hiss, voice;
        [SerializeField] private float hearFrom = 5f;
        private static readonly int[] Steps = { -10, -1, 1, 10 };
        private int now;
        private float until;

        private void Awake() => now = start;

        protected override void OnPress(int index, PlayerInteractor who)
        {
            until = Time.time + 12f;
            if (index < 4)
            {
                now = Mathf.Clamp(now + Steps[index], minimum, maximum);
                PlayPress(1f + index * 0.05f);
                Refresh();
                return;
            }
            if (now == target) Solve(who);
            else Mistake(who, Mathf.Abs(now - target) <= 10 ? "There is a voice in it. Close." : "Nothing but static.");
        }

        private void Update()
        {
            bool on = !IsSolved && Time.time < until;
            float near = Mathf.Clamp01(1f - Mathf.Abs(now - target) / (hearFrom * 10f));
            if (hiss != null) { Run(hiss, on); hiss.volume = Mathf.Lerp(0.5f, 0.12f, near * near); }
            if (voice != null) { Run(voice, on && near > 0f); voice.volume = near * near * 0.6f; }
        }

        private static void Run(AudioSource s, bool on)
        {
            if (on && !s.isPlaying) s.Play(); else if (!on && s.isPlaying) s.Stop();
        }

        protected override void Refresh()
        {
            if (display != null) display.text = (now / 10f).ToString("0.0", CultureInfo.InvariantCulture);
            if (needle != null) needle.localPosition = new Vector3(Mathf.Lerp(-needleTravel, needleTravel, Mathf.InverseLerp(minimum, maximum, now)), needle.localPosition.y, needle.localPosition.z);
        }

        protected override string CaptureProgress() => now.ToString(CultureInfo.InvariantCulture);
        protected override void RestoreProgress(string s) { if (int.TryParse(s, out int n)) now = n; }
    }
}
