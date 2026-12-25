using UnityEngine;

namespace HorrorGame.Interaction
{
    /// <summary>One valve of a ValvePuzzle. E gives it a quarter turn.</summary>
    public class ValveWheel : Interactable
    {
        [SerializeField] private ValvePuzzle puzzle;
        [SerializeField] private int index;

        public override bool CanInteract(PlayerInteractor who) => puzzle != null && !puzzle.IsSolved;

        public override void Interact(PlayerInteractor who) => puzzle.Turn(index, who);
    }
}
