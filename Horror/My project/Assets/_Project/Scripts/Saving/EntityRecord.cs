using System;

namespace HorrorGame.Saving
{
    /// <summary>The saved state of one SaveableEntity (JsonUtility-friendly: no dictionaries).</summary>
    [Serializable]
    public class EntityRecord
    {
        public string id;
        public bool active = true;
        /// <summary>Component type names, matched with values by index.</summary>
        public string[] keys;
        public string[] values;
    }
}
