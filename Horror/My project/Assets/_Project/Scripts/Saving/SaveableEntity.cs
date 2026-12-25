using System.Collections.Generic;
using UnityEngine;

namespace HorrorGame.Saving
{
    /// <summary>
    /// Gives a GameObject a unique, stable id for the save system and saves:
    /// - whether it is active (picked-up items and killed enemies stay gone), and
    /// - the state of every ISaveable component on it (doors, scares, switches).
    /// Ids are filled in automatically; after duplicating objects run
    /// Horror > Fix Save IDs (or the Phase 6 builder) so copies don't share one.
    /// </summary>
    [DisallowMultipleComponent]
    public class SaveableEntity : MonoBehaviour
    {
        [SerializeField] private string id;
        [Tooltip("Save whether this object is active.")]
        [SerializeField] private bool saveActiveState = true;

        private static readonly List<ISaveable> buffer = new List<ISaveable>();

        public string Id => id;

        public EntityRecord Capture(bool forceInactive)
        {
            GetComponents(buffer);
            var record = new EntityRecord
            {
                id = id,
                active = !forceInactive && gameObject.activeSelf,
                keys = new string[buffer.Count],
                values = new string[buffer.Count],
            };
            for (int i = 0; i < buffer.Count; i++)
            {
                record.keys[i] = buffer[i].GetType().Name;
                record.values[i] = buffer[i].CaptureState();
            }
            return record;
        }

        /// <summary>Only the saved active state (used again after every puzzle has restored itself).</summary>
        public void RestoreActive(EntityRecord record)
        {
            if (saveActiveState && gameObject.activeSelf != record.active) gameObject.SetActive(record.active);
        }

        public void Restore(EntityRecord record)
        {
            if (record == null) return;
            RestoreActive(record);
            if (record.keys == null || record.values == null) return;

            GetComponents(buffer);
            foreach (ISaveable saveable in buffer)
            {
                string key = saveable.GetType().Name;
                for (int i = 0; i < record.keys.Length && i < record.values.Length; i++)
                {
                    if (record.keys[i] != key) continue;
                    saveable.RestoreState(record.values[i]);
                    break;
                }
            }
        }

#if UNITY_EDITOR
        private void Reset() => id = System.Guid.NewGuid().ToString("N");

        private void OnValidate()
        {
            if (string.IsNullOrEmpty(id) && !UnityEditor.PrefabUtility.IsPartOfPrefabAsset(this))
                id = System.Guid.NewGuid().ToString("N");
        }
#endif
    }
}
