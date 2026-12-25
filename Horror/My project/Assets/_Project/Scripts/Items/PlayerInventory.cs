using System;
using System.Collections.Generic;
using UnityEngine;

namespace HorrorGame.Items
{
    /// <summary>
    /// What the player carries: items (keycards etc.) and collected notes.
    /// Ammo, batteries and medkits keep their own counters from earlier phases.
    /// </summary>
    public class PlayerInventory : MonoBehaviour
    {
        [Tooltip("Items the player starts with (for testing).")]
        [SerializeField] private List<ItemData> startingItems = new List<ItemData>();

        private readonly List<ItemData> items = new List<ItemData>();
        private readonly List<NoteData> notes = new List<NoteData>();

        public IReadOnlyList<ItemData> Items => items;
        public IReadOnlyList<NoteData> Notes => notes;

        public event Action Changed;
        public event Action<ItemData> ItemAdded;
        public event Action<NoteData> NoteAdded;

        private void Awake()
        {
            foreach (ItemData item in startingItems)
                if (item != null && !items.Contains(item)) items.Add(item);
        }

        public bool Has(ItemData item) => item != null && items.Contains(item);

        public bool Add(ItemData item)
        {
            if (item == null || items.Contains(item)) return false;
            items.Add(item);
            ItemAdded?.Invoke(item);
            Changed?.Invoke();
            return true;
        }

        public bool Remove(ItemData item)
        {
            if (!items.Remove(item)) return false;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Replaces everything (loading a save). Raises Changed but not ItemAdded/NoteAdded.</summary>
        public void SetContents(IEnumerable<ItemData> newItems, IEnumerable<NoteData> newNotes)
        {
            items.Clear();
            notes.Clear();
            if (newItems != null)
                foreach (ItemData item in newItems)
                    if (item != null && !items.Contains(item)) items.Add(item);
            if (newNotes != null)
                foreach (NoteData note in newNotes)
                    if (note != null && !notes.Contains(note)) notes.Add(note);
            Changed?.Invoke();
        }

        public bool HasNote(NoteData note) => note != null && notes.Contains(note);

        /// <summary>Returns true the first time a note is collected.</summary>
        public bool AddNote(NoteData note)
        {
            if (note == null || notes.Contains(note)) return false;
            notes.Add(note);
            NoteAdded?.Invoke(note);
            Changed?.Invoke();
            return true;
        }
    }
}
