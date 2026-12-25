using System;
using System.Collections.Generic;
using System.Linq;
using HorrorGame.AI;
using HorrorGame.Core;
using HorrorGame.Saving;
using UnityEngine;

namespace HorrorGame.Map
{
    /// <summary>
    /// Remembers which rooms the player has been in (saved with the game) and knows where the
    /// current objective is. The map screen and the compass read it.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class MapTracker : MonoBehaviour, ISaveable
    {
        [Serializable]
        public struct Goal
        {
            public ObjectiveData objective;
            public Transform[] places;
        }

        [SerializeField] private MapData data;
        [SerializeField] private Goal[] goals;
        [SerializeField] private float checkInterval = 0.25f;

        private readonly HashSet<int> visited = new HashSet<int>(); // level * 1000 + room
        private float nextCheck;

        public static MapTracker Instance { get; private set; }
        public MapData Data => data;
        public int Level { get; private set; } = -1;
        public int Room { get; private set; }
        /// <summary>The player walked into another named room.</summary>
        public event Action<string> RoomEntered;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        private void Awake() => Instance = this;
        private void OnDestroy() { if (Instance == this) Instance = null; }

        public bool Visited(int level, int room) => visited.Contains(level * 1000 + room);
        public bool AnyVisited(int level) => visited.Any(v => v / 1000 == level);

        private void Update()
        {
            if (Time.time < nextCheck) return;
            nextCheck = Time.time + checkInterval;
            PlayerTarget player = PlayerTarget.Current;
            if (player == null || data == null) return;
            int level = data.LevelAt(player.Position);
            if (level < 0) return;
            bool sameLevel = level == Level;
            Level = level;
            int room = data.RoomAt(level, player.Position);
            if (room == 0 || (room == Room && sameLevel)) return; // a doorway or a wall: still in the last room
            Room = room;
            visited.Add(level * 1000 + room);
            string name = data.levels[level].rooms[room - 1].name;
            if (!string.IsNullOrEmpty(name)) RoomEntered?.Invoke(name);
        }

        /// <summary>The nearest place that matters for the current objective, on the player's level.</summary>
        public bool TryGetGoal(Vector3 from, out Vector3 place)
        {
            place = default;
            GameManager game = GameManager.Instance;
            if (game == null || game.CurrentObjective == null) return false;
            float best = float.PositiveInfinity;
            foreach (Goal goal in goals)
            {
                if (goal.objective != game.CurrentObjective) continue;
                foreach (Transform t in goal.places)
                {
                    if (t == null || !t.gameObject.activeInHierarchy || data.LevelAt(t.position) != Level) continue;
                    float d = (t.position - from).sqrMagnitude;
                    if (d < best) { best = d; place = t.position; }
                }
            }
            return best < float.PositiveInfinity;
        }

        public string CaptureState() => string.Join(",", visited);

        public void RestoreState(string state)
        {
            visited.Clear();
            foreach (string part in (state ?? "").Split(',')) if (int.TryParse(part, out int v)) visited.Add(v);
        }
    }
}
