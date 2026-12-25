using UnityEngine;

namespace HorrorGame.Interaction
{
    /// <summary>
    /// Press the buttons in the right order (written down somewhere in the level). A row of
    /// lamps counts the correct presses; one mistake starts it over, loudly.
    /// </summary>
    public class SequencePanel : PuzzlePanel
    {
        [Tooltip("Button indices in the order they must be pressed.")]
        [SerializeField] private int[] order = { 0, 1, 2 };
        [SerializeField] private Renderer[] lamps;
        [SerializeField] private Material lampOn;
        [SerializeField] private Material lampOff;
        [SerializeField] private string mistakeMessage = "Wrong order. It resets.";

        private int step;

        protected override void OnPress(int index, PlayerInteractor who)
        {
            if (order[step] != index)
            {
                step = 0;
                Refresh();
                Mistake(who, mistakeMessage);
                return;
            }
            step++;
            PlayPress(0.9f + 0.08f * step);
            Refresh();
            if (step >= order.Length) Solve(who);
        }

        protected override void Refresh()
        {
            for (int i = 0; i < lamps.Length; i++)
                if (lamps[i] != null) lamps[i].sharedMaterial = IsSolved || i < step ? lampOn : lampOff;
        }
    }
}
