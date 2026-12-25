using System;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HorrorGame.Saving
{
    /// <summary>
    /// Holds the last checkpoint in memory and reloads it after death, from the pause menu or
    /// from a save file (Continue). Loading reloads the scene (which resets everything), then
    /// PlayerCheckpointState restores the player and the GameManager restores inventory,
    /// objectives and the world (doors, pickups, enemies) from the full SaveData.
    /// </summary>
    [NoAutoStaticsCleanup] // statics are reset by hand (RuntimeInitializeOnLoadMethod)
    public static class CheckpointManager
    {
        /// <summary>The player part of the most recent checkpoint, or null.</summary>
        public static CheckpointData Last { get; private set; }

        /// <summary>The full snapshot of the most recent checkpoint (Phase 6), or null.</summary>
        public static SaveData LastSave { get; private set; }

        /// <summary>True between a load and the player applying it in the reloaded scene.</summary>
        public static bool RestorePending { get; private set; }

        /// <summary>True between a load and the GameManager restoring the world.</summary>
        public static bool WorldRestorePending { get; private set; }

        /// <summary>A checkpoint is being saved: the GameManager adds the world and writes the file.</summary>
        public static event Action<CheckpointData> Saving;

        /// <summary>A checkpoint was reached (not raised for the automatic one at scene start).</summary>
        public static event Action<CheckpointData> CheckpointReached;

        // Clear static state when entering Play mode, even if domain reload is turned off.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Clear();
            Saving = null;
            CheckpointReached = null;
        }

        /// <summary>Forgets everything in memory (New Game, after the ending).</summary>
        public static void Clear()
        {
            Last = null;
            LastSave = null;
            RestorePending = false;
            WorldRestorePending = false;
        }

        public static void Save(CheckpointData data, bool announce)
        {
            Last = data;
            Saving?.Invoke(data);
            if (announce) CheckpointReached?.Invoke(data);
        }

        /// <summary>Called by the GameManager with the full snapshot it built for the checkpoint.</summary>
        public static void StoreSave(SaveData save)
        {
            LastSave = save;
            if (save != null && save.player != null) Last = save.player;
        }

        /// <summary>Reloads the checkpoint's scene and restores the player and world there.</summary>
        public static void LoadLastCheckpoint()
        {
            Time.timeScale = 1f;
            string scene = Last != null && !string.IsNullOrEmpty(Last.sceneName)
                ? Last.sceneName
                : SceneManager.GetActiveScene().name;
            RestorePending = Last != null;
            WorldRestorePending = LastSave != null;
            if (LastSave != null) HorrorGame.Core.Difficulty.Set(LastSave.difficulty);
            HorrorGame.Core.SceneLoader.Load(scene);
        }

        /// <summary>Continue from a save file.</summary>
        public static void LoadFromSave(SaveData save)
        {
            if (save == null || save.player == null) return;
            Time.timeScale = 1f;
            Last = save.player;
            LastSave = save;
            HorrorGame.Core.Difficulty.Set(save.difficulty);
            RestorePending = true;
            WorldRestorePending = true;
            HorrorGame.Core.SceneLoader.Load(save.player.sceneName);
        }

        /// <summary>Called by the player once it has applied the pending checkpoint.</summary>
        public static CheckpointData ConsumePending()
        {
            if (!RestorePending) return null;
            RestorePending = false;
            return Last;
        }

        /// <summary>Called by the GameManager once it has restored the world.</summary>
        public static SaveData ConsumeWorld()
        {
            if (!WorldRestorePending) return null;
            WorldRestorePending = false;
            return LastSave;
        }
    }
}
