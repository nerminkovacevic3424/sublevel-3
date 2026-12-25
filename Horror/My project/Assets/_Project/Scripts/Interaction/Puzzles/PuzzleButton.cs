using UnityEngine;

namespace HorrorGame.Interaction
{
    /// <summary>One button, pad or tile of a PuzzlePanel. E presses it.</summary>
    public class PuzzleButton : Interactable
    {
        [SerializeField] private PuzzlePanel panel;
        [SerializeField] private int index;

        public override bool CanInteract(PlayerInteractor who) => panel != null && !panel.IsSolved;

        public override void Interact(PlayerInteractor who) => panel.Press(index, who);
    }
}
