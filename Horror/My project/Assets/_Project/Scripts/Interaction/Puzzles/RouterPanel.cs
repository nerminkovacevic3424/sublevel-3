using System.Text;
using UnityEngine;

namespace HorrorGame.Interaction
{
    /// <summary>
    /// Turn the pipe tiles until the flow runs from the inlet (left edge) to the outlet (right
    /// edge). Tiles carrying the flow light up. Tile types in the layout, top row first, rows
    /// separated by "/": I = straight, L = corner, . = blocked.
    /// </summary>
    public class RouterPanel : PuzzlePanel
    {
        [SerializeField] private string layout = "ILIL/LLLI/LILI";
        [SerializeField] private int inletRow;
        [SerializeField] private int outletRow = 2;
        [Tooltip("One per tile, row by row (blocked tiles too). Rotated about their local z.")]
        [SerializeField] private Transform[] tiles;
        [SerializeField] private Material flowMaterial;
        [SerializeField] private Material dryMaterial;

        // Openings as bits, clockwise: up 1, right 2, down 4, left 8.
        private const int Up = 1, Right = 2, Down = 4, Left = 8;

        private int[] shapes;
        private int[] turns;
        private bool[] wet;
        private int width, height;
        private Renderer[][] tileRenderers;

        private void EnsureParsed()
        {
            if (shapes != null) return;
            string[] rows = layout.Split('/');
            height = rows.Length;
            width = rows[0].Length;
            shapes = new int[width * height];
            turns = new int[shapes.Length];
            wet = new bool[shapes.Length];
            tileRenderers = new Renderer[shapes.Length][];
            for (int i = 0; i < shapes.Length; i++)
            {
                shapes[i] = Shape(rows[i / width][i % width]);
                turns[i] = (i * 7 + i / width + 1) % 4; // scrambled, the same way every time
                tileRenderers[i] = tiles[i].GetComponentsInChildren<Renderer>(true);
            }
        }

        public static int Shape(char c) => c == 'I' ? Left | Right : c == 'L' ? Up | Right : 0;

        protected override void Start()
        {
            EnsureParsed();
            Trace();
            base.Start();
        }

        protected override void OnPress(int index, PlayerInteractor who)
        {
            EnsureParsed();
            if (shapes[index] == 0) return;
            turns[index] = (turns[index] + 1) % 4;
            PlayPress(0.9f + 0.05f * (index % 5));
            bool through = Trace();
            Refresh();
            if (through) Solve(who);
        }

        private static int Turned(int shape, int turns) => ((shape << turns) | (shape >> (4 - turns))) & 15;

        /// <summary>Follows the flow from the inlet; true if it reaches the outlet.</summary>
        private bool Trace()
        {
            System.Array.Clear(wet, 0, wet.Length);
            int x = 0, y = inletRow, from = Left;
            for (int guard = 0; guard <= shapes.Length; guard++)
            {
                int i = y * width + x;
                int open = Turned(shapes[i], turns[i]);
                if ((open & from) == 0 || wet[i]) return false; // the next pipe doesn't connect
                wet[i] = true;
                int exit = open & ~from;
                if (x == width - 1 && y == outletRow && exit == Right) return true;
                if (exit == Up) { y--; from = Down; }
                else if (exit == Right) { x++; from = Left; }
                else if (exit == Down) { y++; from = Up; }
                else { x--; from = Right; }
                if (x < 0 || y < 0 || x >= width || y >= height) return false;
            }
            return false;
        }

        protected override void Refresh()
        {
            EnsureParsed();
            for (int i = 0; i < shapes.Length; i++)
            {
                tiles[i].localRotation = Quaternion.Euler(0f, 0f, -90f * turns[i]);
                foreach (Renderer r in tileRenderers[i]) r.sharedMaterial = wet[i] ? flowMaterial : dryMaterial;
            }
        }

        protected override string CaptureProgress()
        {
            EnsureParsed();
            var sb = new StringBuilder(turns.Length);
            foreach (int t in turns) sb.Append((char)('0' + t));
            return sb.ToString();
        }

        protected override void RestoreProgress(string progress)
        {
            EnsureParsed();
            for (int i = 0; i < turns.Length && i < progress.Length; i++) turns[i] = (progress[i] - '0') & 3;
            Trace();
        }
    }
}
