using System;
using System.IO;
using UnityEngine;

namespace HorrorGame.Saving
{
    /// <summary>
    /// Reads and writes the single save slot as JSON in Application.persistentDataPath
    /// (on Windows: %USERPROFILE%/AppData/LocalLow/&lt;company&gt;/&lt;product&gt;/save.json).
    /// Writes go to a temp file first and then replace the old one, so a crash mid-write
    /// never leaves a broken save.
    /// </summary>
    public static class SaveSystem
    {
        /// <summary>Bump when SaveData changes in a way old files can't be loaded.</summary>
        public const int Version = 1;
        private const string FileName = "save.json";

        /// <summary>Set by the automated test so it never touches the player's own save.</summary>
        internal static string TestFileName;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => TestFileName = null;

        public static string FilePath => Path.Combine(Application.persistentDataPath, TestFileName ?? FileName);

        public static bool HasSave => File.Exists(FilePath);

        public static bool Write(SaveData data)
        {
            if (data == null) return false;
            data.version = Version;
            data.savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            string path = FilePath;
            string temp = path + ".tmp";
            try
            {
                File.WriteAllText(temp, JsonUtility.ToJson(data, true));
                if (File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Save] Could not write {path}: {e.Message}");
                return false;
            }
        }

        public static bool TryRead(out SaveData data)
        {
            data = null;
            if (!HasSave) return false;
            try
            {
                data = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Save] Could not read {FilePath}: {e.Message}");
                return false;
            }
            if (data == null || data.player == null || data.version != Version)
            {
                Debug.LogWarning("[Save] The save file is from another version or damaged; ignoring it.");
                data = null;
                return false;
            }
            return true;
        }

        public static void Delete()
        {
            try
            {
                if (File.Exists(FilePath)) File.Delete(FilePath);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Save] Could not delete {FilePath}: {e.Message}");
            }
        }
    }
}
