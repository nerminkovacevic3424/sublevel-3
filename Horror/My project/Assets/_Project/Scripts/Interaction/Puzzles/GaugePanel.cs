using System.Linq;
using UnityEngine;

namespace HorrorGame.Interaction
{
    /// <summary>
    /// Levers that each move several needles at once: bring every needle into its green band. The last
    /// button lets the pressure out and starts again. An overshoot (past the end of the scale) also does.
    /// </summary>
    public class GaugePanel : PuzzlePanel
    {
        [SerializeField] private int gauges = 3;
        [SerializeField] private int scale = 10;
        [Tooltip("What each lever adds to each gauge: lever 1's values, then lever 2's...")]
        [SerializeField] private int[] effects = new int[9];
        [SerializeField] private int[] starts = new int[3];
        [SerializeField] private int[] low = new int[3];
        [SerializeField] private int[] high = new int[3];
        [SerializeField] private Transform[] needles;
        [SerializeField] private Renderer[] lamps;
        [SerializeField] private Material lampOn, lampOff;
        private int[] now;

        private void Awake() => now = (int[])starts.Clone();

        protected override void OnPress(int index, PlayerInteractor who)
        {
            if (index >= effects.Length / gauges) { now = (int[])starts.Clone(); PlayPress(0.7f); Refresh(); return; }
            for (int g = 0; g < gauges; g++) now[g] = now[g] + effects[index * gauges + g];
            if (now.Any(v => v < 0 || v > scale))
            {
                now = (int[])starts.Clone();
                Refresh();
                Mistake(who, "Off the scale. The safety valve lets everything out.");
                return;
            }
            PlayPress(1f);
            Refresh();
            if (Enumerable.Range(0, gauges).All(InBand)) Solve(who);
        }

        private bool InBand(int g) => now[g] >= low[g] && now[g] <= high[g];

        protected override void Refresh()
        {
            for (int g = 0; g < gauges; g++)
            {
                if (g < needles.Length && needles[g] != null) needles[g].localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(120f, -120f, now[g] / (float)scale));
                if (g < lamps.Length && lamps[g] != null) lamps[g].sharedMaterial = InBand(g) ? lampOn : lampOff;
            }
        }

        protected override string CaptureProgress() => string.Join(",", now);
        protected override void RestoreProgress(string s)
        {
            string[] parts = s.Split(',');
            if (parts.Length == gauges) for (int g = 0; g < gauges; g++) int.TryParse(parts[g], out now[g]);
        }
    }
}
