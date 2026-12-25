using UnityEngine;

namespace HorrorGame.Items
{
    /// <summary>
    /// A readable document. Picked-up notes stay in the inventory to re-read.
    /// Create via Assets > Create > Horror > Note.
    /// </summary>
    [CreateAssetMenu(fileName = "Note", menuName = "Horror/Note")]
    public class NoteData : ScriptableObject
    {
        public string title = "Note";
        [TextArea(8, 30)] public string body;

        [Header("Handwriting")]
        [Tooltip("Empty: the reader's own font.")]
        public Font hand;
        public int handSize = 26;
        public Color ink = new Color(0.1f, 0.1f, 0.14f);
    }
}
