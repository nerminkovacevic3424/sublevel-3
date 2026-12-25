using System;

namespace HorrorGame.Saving
{
    /// <summary>
    /// Everything in a save file: the player snapshot from Phase 3 plus inventory, objectives,
    /// play time and the state of every SaveableEntity in the level. Written with JsonUtility.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        public int version;
        public string savedAt;
        public float playTime;

        /// <summary>DifficultyLevel. Saves from before phase 25 have 0: Normal.</summary>
        public int difficulty;

        public CheckpointData player;

        /// <summary>ItemData and NoteData asset names (resolved through the ItemDatabase).</summary>
        public string[] items;
        public string[] notes;
        /// <summary>ObjectiveData asset names.</summary>
        public string[] completedObjectives;

        public EntityRecord[] world;
    }
}
