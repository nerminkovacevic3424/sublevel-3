using UnityEngine;

namespace HorrorGame.Interaction
{
    /// <summary>One dial of a DialLock. E turns it to the next digit; the knob visibly rotates.</summary>
    public class DialKnob : Interactable
    {
        [SerializeField] private DialLock dialLock;
        [SerializeField] private int index;
        [Tooltip("Rotated a tenth of a turn per click (optional).")]
        [SerializeField] private Transform knob;

        public override bool CanInteract(PlayerInteractor who) => dialLock != null && !dialLock.IsSolved;

        public override void Interact(PlayerInteractor who)
        {
            dialLock.Turn(index, who);
            if (knob != null) knob.localRotation = Quaternion.Euler(0f, 0f, -36f * dialLock.DigitAt(index));
        }
    }
}
