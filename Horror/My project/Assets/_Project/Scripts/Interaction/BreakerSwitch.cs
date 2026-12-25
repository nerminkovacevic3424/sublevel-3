namespace HorrorGame.Interaction
{
    /// <summary>One breaker of a BreakerPanel. E flips it (and its neighbours).</summary>
    public class BreakerSwitch : Interactable
    {
        [UnityEngine.SerializeField] private BreakerPanel panel;
        [UnityEngine.SerializeField] private int index;

        private string cachedPrompt;

        public override string GetPrompt(PlayerInteractor who) => cachedPrompt ??= "Flip breaker " + (index + 1);

        public override bool CanInteract(PlayerInteractor who) => panel != null && !panel.IsSolved;

        public override void Interact(PlayerInteractor who) => panel.Flip(index, who);
    }
}
