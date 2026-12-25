using UnityEngine;

namespace HorrorGame.Items
{
    /// <summary>
    /// An item the player can carry: keycards, keys, fuses... Doors and other locks ask for
    /// a specific ItemData asset. Create via Assets > Create > Horror > Item.
    /// </summary>
    [CreateAssetMenu(fileName = "Item", menuName = "Horror/Item")]
    public class ItemData : ScriptableObject
    {
        public string displayName = "Item";
        [TextArea(2, 5)] public string description;
        [Tooltip("Colour swatch in the inventory (and keycard stripe).")]
        public Color color = Color.white;
    }
}
