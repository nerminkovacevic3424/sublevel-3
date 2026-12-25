using HorrorGame.Items;
using UnityEngine;

namespace HorrorGame.Core
{
    /// <summary>
    /// One step of the level's goal ("Find the security keycard"). The GameManager holds them
    /// in order and shows the first one not yet done. Complete one with an ObjectiveCompleter
    /// (from any UnityEvent), an ObjectiveTrigger (walk into a box) or by picking up its item.
    /// Create via Assets > Create > Horror > Objective.
    /// </summary>
    [CreateAssetMenu(fileName = "Objective", menuName = "Horror/Objective")]
    public class ObjectiveData : ScriptableObject
    {
        [TextArea(1, 3)] public string text = "Do something";
        [Tooltip("Optional: completes automatically when this item is picked up.")]
        public ItemData completeOnItem;
        [Tooltip("The last step of a level (its lift). Loading a save made after it also ticks off every earlier step, even ones added to the game since.")]
        public bool closesLevel;
    }
}
