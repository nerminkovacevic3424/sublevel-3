using System;
using System.Collections.Generic;
using HorrorGame.AI;
using HorrorGame.Combat;
using HorrorGame.Interaction;
using HorrorGame.Items;
using HorrorGame.Player;
using HorrorGame.Saving;
using HorrorGame.UI;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HorrorGame.Core
{
    /// <summary>
    /// Runs one level: the objective list, play time, saving and loading, and the ending.
    /// - Objectives: an ordered list; the first not-yet-completed one is "current".
    /// - Saving: whenever a checkpoint is saved it adds inventory, objectives, play time and
    ///   every SaveableEntity in the scene, keeps that in memory (for death reloads) and writes
    ///   it to disk (for Continue).
    /// - Loading: after a reload it puts all of that back (the player restores itself first).
    /// - Ending: BeginEnding() freezes the threat, closes the lift and hands over to EndingUI.
    /// One per game scene. Runs after the player scripts (execution order 1001).
    /// </summary>
    [DefaultExecutionOrder(1001)]
    [NoAutoStaticsCleanup] // Instance is reset by hand
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        [Header("Level")]
        [SerializeField] private ObjectiveData[] objectives = new ObjectiveData[0];
        [SerializeField] private ItemDatabase database;
        [SerializeField] private string mainMenuScene = "MainMenu";

        [Header("Saving")]
        [Tooltip("Write checkpoints to the save file (off = memory only, handy while testing).")]
        [SerializeField] private bool saveToDisk = true;
        [Tooltip("The forest lies west of this line, the mine east of it.")]
        [SerializeField] private float outsideX = -100f;

        /// <summary>A part of the map the player can only be in after a step: for saves made before that step existed.</summary>
        [Serializable]
        public struct Region { public float minX, maxX; public ObjectiveData passed; }
        [SerializeField] private Region[] regions = new Region[0];
        [Tooltip("Optional: played before the credits.")]
        [SerializeField] private HorrorGame.Story.Cutscene endingScene;
        [Tooltip("Optional: played after the credits.")]
        [SerializeField] private HorrorGame.Story.Cutscene afterCreditsScene;
        [SerializeField] private string endingName = "His brother's voice";

        // Found at runtime, so rebuilding the Player prefab never breaks the links.
        private PlayerInventory inventory;
        private PlayerInputHandler input;
        private Health playerHealth;
        private EndingUI endingUI;

        private readonly HashSet<ObjectiveData> completed = new HashSet<ObjectiveData>();
        private readonly HashSet<string> removedIds = new HashSet<string>();
        private int current;

        public ObjectiveData CurrentObjective => current < objectives.Length ? objectives[current] : null;
        public float PlayTime { get; private set; }
        public bool IsEnding { get; private set; }
        public ItemDatabase Database => database;
        public string MainMenuScene => mainMenuScene;
        public int NotesFound => inventory != null ? inventory.Notes.Count : 0;
        public int NotesTotal => database != null ? database.notes.Length : 0;

        /// <summary>The current objective changed. bool = announce it (false at level start / load).</summary>
        public event Action<ObjectiveData, bool> ObjectiveChanged;
        public event Action<ObjectiveData> ObjectiveCompleted;

        private void Awake()
        {
            Instance = this;
            inventory = FindAnyObjectByType<PlayerInventory>();
            input = FindAnyObjectByType<PlayerInputHandler>();
            playerHealth = inventory != null ? inventory.GetComponent<Health>() : null;
            endingUI = FindAnyObjectByType<EndingUI>();
            Advance();
        }

        private void OnEnable()
        {
            CheckpointManager.Saving += OnSaving;
            if (inventory != null) inventory.ItemAdded += OnItemAdded;
        }

        private void OnDisable()
        {
            CheckpointManager.Saving -= OnSaving;
            if (inventory != null) inventory.ItemAdded -= OnItemAdded;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            SaveData pending = CheckpointManager.ConsumeWorld();
            if (pending != null && pending.player != null && pending.player.sceneName == SceneManager.GetActiveScene().name)
                Apply(pending);
            ObjectiveChanged?.Invoke(CurrentObjective, false);
        }

        private void Update()
        {
            if (!IsEnding) PlayTime += Time.deltaTime; // scaled: pauses don't count
        }

        // ============================================================================
        // Objectives
        // ============================================================================

        /// <summary>Is there an objective with this asset name?</summary>
        public bool HasObjective(string asset) => Array.Exists(objectives, o => o != null && o.name == asset);

        public bool IsCompleted(ObjectiveData objective) => objective != null && completed.Contains(objective);

        public void CompleteObjective(ObjectiveData objective)
        {
            if (objective == null || !completed.Add(objective)) return;
            ObjectiveCompleted?.Invoke(objective);
            ObjectiveData before = CurrentObjective;
            if (objective.closesLevel) CompleteUpTo(System.Array.IndexOf(objectives, objective)); // no way back to what was skipped
            Advance();
            if (CurrentObjective != before) ObjectiveChanged?.Invoke(CurrentObjective, true);
        }

        private void CompleteUpTo(int index)
        {
            for (int i = 0; i <= index; i++) if (objectives[i] != null) completed.Add(objectives[i]);
        }

        /// <summary>The last objective that closes a level before this place in the list, or -1.</summary>
        private int LevelClosedBefore(int index)
        {
            for (int i = index - 1; i >= 0; i--) if (objectives[i] != null && objectives[i].closesLevel) return i;
            return -1;
        }

        private void Advance()
        {
            current = 0;
            while (current < objectives.Length && (objectives[current] == null || completed.Contains(objectives[current])))
                current++;
        }

        private void OnItemAdded(ItemData item)
        {
            foreach (ObjectiveData o in objectives)
                if (o != null && o.completeOnItem == item) CompleteObjective(o);
        }

        // ============================================================================
        // Saving and loading
        // ============================================================================

        /// <summary>An entity that is gone for good (a killed enemy whose corpse may be cleaned up).</summary>
        public void MarkRemoved(string id)
        {
            if (!string.IsNullOrEmpty(id)) removedIds.Add(id);
        }

        private void OnSaving(CheckpointData player)
        {
            if (IsEnding) return;
            SaveData save = Capture(player);
            CheckpointManager.StoreSave(save);
            if (saveToDisk) SaveSystem.Write(save);
        }

        private SaveData Capture(CheckpointData player)
        {
            var save = new SaveData { player = player, playTime = PlayTime, difficulty = (int)Difficulty.Level };

            if (inventory != null)
            {
                save.items = new string[inventory.Items.Count];
                for (int i = 0; i < inventory.Items.Count; i++) save.items[i] = inventory.Items[i].name;
                save.notes = new string[inventory.Notes.Count];
                for (int i = 0; i < inventory.Notes.Count; i++) save.notes[i] = inventory.Notes[i].name;
            }

            var done = new List<string>();
            foreach (ObjectiveData o in completed) done.Add(o.name);
            save.completedObjectives = done.ToArray();

            // Checkpoints are rare, so a scene-wide search here is fine (never do this per frame).
            SaveableEntity[] entities = FindObjectsByType<SaveableEntity>(FindObjectsInactive.Include);
            var records = new List<EntityRecord>(entities.Length + removedIds.Count);
            var seen = new HashSet<string>();
            foreach (SaveableEntity e in entities)
            {
                if (string.IsNullOrEmpty(e.Id) || !seen.Add(e.Id)) continue;
                records.Add(e.Capture(removedIds.Contains(e.Id)));
            }
            foreach (string id in removedIds)
                if (seen.Add(id)) records.Add(new EntityRecord { id = id, active = false });
            save.world = records.ToArray();
            return save;
        }

        private void Apply(SaveData save)
        {
            PlayTime = save.playTime;

            if (inventory != null && database != null)
            {
                var items = new List<ItemData>();
                if (save.items != null) foreach (string n in save.items) items.Add(database.FindItem(n));
                var notes = new List<NoteData>();
                if (save.notes != null) foreach (string n in save.notes) notes.Add(database.FindNote(n));
                inventory.SetContents(items, notes);
            }

            completed.Clear();
            if (save.completedObjectives != null)
                foreach (string n in save.completedObjectives)
                    foreach (ObjectiveData o in objectives)
                        if (o != null && o.name == n) completed.Add(o);
            // Older saves don't know objectives that were added since: whoever got further has passed them.
            int last = System.Array.FindLastIndex(objectives, o => o != null && completed.Contains(o));
            if (last >= 0) CompleteUpTo(objectives[last].closesLevel ? last : LevelClosedBefore(last));
            else if (save.player != null && save.player.position.x > outsideX)
                CompleteUpTo(System.Array.FindIndex(objectives, o => o != null && o.closesLevel)); // already underground
            if (save.player != null)
                foreach (Region r in regions)
                    if (save.player.position.x > r.minX && save.player.position.x < r.maxX) CompleteUpTo(Array.IndexOf(objectives, r.passed));
            Advance();

            if (save.world == null) return;
            var byId = new Dictionary<string, EntityRecord>(save.world.Length);
            foreach (EntityRecord r in save.world)
                if (r != null && !string.IsNullOrEmpty(r.id)) byId[SaveKey(r.id)] = r;
            SaveableEntity[] entities = FindObjectsByType<SaveableEntity>(FindObjectsInactive.Include);
            foreach (SaveableEntity e in entities)
            {
                if (string.IsNullOrEmpty(e.Id) || !byId.TryGetValue(SaveKey(e.Id), out EntityRecord r)) continue;
                e.Restore(r);
                // The dead stay dead in the next save too. Everything else may be switched on later (a button that gets power).
                if (!r.active && e.TryGetComponent(out EnemySaveState _)) removedIds.Add(e.Id);
            }
            // Puzzles switch other objects on and off as they restore: the saved state has the last word.
            foreach (SaveableEntity e in entities)
                if (!string.IsNullOrEmpty(e.Id) && byId.TryGetValue(SaveKey(e.Id), out EntityRecord r)) e.RestoreActive(r);
        }

        /// <summary>
        /// An id without the number of its top-level object ("Phase11_Content#18/LiftRide#2" becomes
        /// "Phase11_Content/LiftRide#2"): that number changes when another group is added to the scene
        /// or removed from it, and older saves have to keep working. Top-level objects keep theirs.
        /// </summary>
        private static string SaveKey(string id)
        {
            int slash = id.IndexOf('/'), hash = id.IndexOf('#');
            return hash >= 0 && slash > hash ? id.Remove(hash, slash - hash) : id;
        }

        // ============================================================================
        // Ending
        // ============================================================================

        /// <summary>The player made it out: stop the threat, close the lift, roll the ending.</summary>
        public void BeginEnding(Door liftDoor, ObjectiveData finalObjective) => BeginEnding(liftDoor, finalObjective, endingScene, afterCreditsScene, endingName);

        /// <summary>Another way for the story to end: its own scene, its own name in the credits.</summary>
        public void BeginEnding(Door liftDoor, ObjectiveData finalObjective, HorrorGame.Story.Cutscene scene, HorrorGame.Story.Cutscene after, string called)
        {
            if (IsEnding) return;
            CompleteObjective(finalObjective);
            IsEnding = true;

            if (playerHealth != null) playerHealth.Invulnerable = true;
            foreach (EnemyBrain enemy in FindObjectsByType<EnemyBrain>())
            {
                if (enemy.IsDead) continue;
                enemy.Stop();
                enemy.enabled = false;
            }
            if (input != null) input.SetInputEnabled(false);
            if (liftDoor != null) liftDoor.Lock();

            // The run is over: Continue would only drop you back in front of the lift.
            SaveSystem.Delete();
            CheckpointManager.Clear();

            if (endingUI != null)
            {
                System.Action credits = () => endingUI.Play(PlayTime, NotesFound, NotesTotal, called, after, mainMenuScene);
                if (scene != null) scene.Play(credits, 1.8f); else credits();
            }
            else HorrorGame.Core.SceneLoader.Load(mainMenuScene);
        }
    }
}
