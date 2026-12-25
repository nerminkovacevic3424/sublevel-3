using System.Linq;
using HorrorGame.Items;
using UnityEngine;
using UnityEngine.UI;

namespace HorrorGame.Interaction
{
    /// <summary>
    /// Patient charts that belong on the right beds. Pressing a bed hangs the next chart you carry on it, or
    /// takes the last one down. Right only when all of them hang where they should.
    /// </summary>
    public class ChartPanel : PuzzlePanel
    {
        [SerializeField] private ItemData[] charts = new ItemData[0];
        [SerializeField] private string[] names = new string[0];
        [Tooltip("For each bed, the chart that belongs there.")]
        [SerializeField] private int[] answer = new int[0];
        [SerializeField] private Text[] labels = new Text[0];
        [SerializeField] private GameObject[] sheets = new GameObject[0];
        private int[] hung;

        private void Awake() => hung = answer.Select(_ => -1).ToArray();

        protected override void OnPress(int bed, PlayerInteractor who)
        {
            int next = hung[bed];
            do { next++; } while (next < charts.Length && (hung.Contains(next) || !who.Inventory.Has(charts[next])));
            if (next >= charts.Length)
            {
                if (hung[bed] < 0) { Mistake(who, charts.Any(c => who.Inventory.Has(c)) ? "The other charts are already hanging." : "An empty clip. The chart for this bed is missing."); return; }
                next = -1;
            }
            hung[bed] = next;
            PlayPress(next < 0 ? 0.8f : 1f);
            Refresh();
            if (hung.Any(h => h < 0)) return;
            if (!hung.SequenceEqual(answer)) { Mistake(who, "Three charts, three beds. But not these on these."); return; }
            foreach (ItemData c in charts) who.Inventory.Remove(c);
            Solve(who);
        }

        protected override void Refresh()
        {
            for (int i = 0; i < hung.Length; i++)
            {
                int h = IsSolved ? answer[i] : hung[i];
                if (i < labels.Length && labels[i] != null) labels[i].text = h < 0 ? "- no chart -" : names[h];
                if (i < sheets.Length && sheets[i] != null) sheets[i].SetActive(h >= 0);
            }
        }

        protected override string CaptureProgress() => string.Join(",", hung);
        protected override void RestoreProgress(string s)
        {
            string[] parts = s.Split(',');
            if (parts.Length == hung.Length) for (int i = 0; i < hung.Length; i++) int.TryParse(parts[i], out hung[i]);
        }
    }
}
