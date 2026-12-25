using System.Linq;
using UnityEngine;

namespace HorrorGame.Interaction
{
    /// <summary>The operating lamp: nine bulbs, each switch turns itself and its neighbours over. All of them must burn.</summary>
    public class LampsPanel : PuzzlePanel
    {
        [SerializeField] private int width = 3;
        [SerializeField] private string start = "010111010";
        [SerializeField] private Renderer[] bulbs;
        [SerializeField] private Material on, off;
        [Tooltip("The real lamp over the table grows brighter with every bulb.")]
        [SerializeField] private Light lamp;
        [SerializeField] private float fullBrightness = 6f;
        private bool[] lit;

        private void Awake() => lit = start.Select(c => c == '1').ToArray();

        protected override void OnPress(int index, PlayerInteractor who)
        {
            Turn(lit, width, index);
            PlayPress(lit[index] ? 1.1f : 0.85f);
            Refresh();
            if (lit.All(l => l)) Solve(who);
        }

        /// <summary>Also used by the builder to check that the start can be solved.</summary>
        public static void Turn(bool[] cells, int width, int index)
        {
            int x = index % width, y = index / width, h = cells.Length / width;
            cells[index] = !cells[index];
            if (x > 0) cells[index - 1] = !cells[index - 1];
            if (x < width - 1) cells[index + 1] = !cells[index + 1];
            if (y > 0) cells[index - width] = !cells[index - width];
            if (y < h - 1) cells[index + width] = !cells[index + width];
        }

        protected override void Refresh()
        {
            for (int i = 0; i < bulbs.Length; i++) if (bulbs[i] != null) bulbs[i].sharedMaterial = IsSolved || lit[i] ? on : off;
            if (lamp != null) lamp.intensity = fullBrightness * (IsSolved ? 1f : lit.Count(l => l) / (float)lit.Length * 0.7f);
        }

        protected override string CaptureProgress() => string.Concat(lit.Select(l => l ? '1' : '0'));
        protected override void RestoreProgress(string s) { if (s.Length == lit.Length) lit = s.Select(c => c == '1').ToArray(); }
    }
}
