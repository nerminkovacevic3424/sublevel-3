using UnityEngine;

namespace HorrorGame.Items
{
    /// <summary>
    /// Lists every ItemData and NoteData so save files can store them by name and find them
    /// again. The Phase 6 builder fills it with all items and notes in the project; re-run it
    /// (or add them by hand) after creating new ones.
    /// </summary>
    [CreateAssetMenu(fileName = "ItemDatabase", menuName = "Horror/Item Database")]
    public class ItemDatabase : ScriptableObject
    {
        public ItemData[] items = new ItemData[0];
        public NoteData[] notes = new NoteData[0];

        public ItemData FindItem(string assetName)
        {
            foreach (ItemData item in items)
                if (item != null && item.name == assetName) return item;
            return null;
        }

        public NoteData FindNote(string assetName)
        {
            foreach (NoteData note in notes)
                if (note != null && note.name == assetName) return note;
            return null;
        }
    }
}
