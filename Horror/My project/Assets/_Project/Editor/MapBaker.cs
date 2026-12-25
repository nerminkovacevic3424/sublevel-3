using System.Collections.Generic;
using System.Linq;
using HorrorGame.Core;
using HorrorGame.Interaction;
using HorrorGame.Map;
using UnityEditor;
using UnityEngine;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// Phase 21: measures the floor plan of every level from the real walls (a slice just under the
    /// ceiling: a doorway's lintel splits rooms there) and finds where each objective is done.
    /// </summary>
    internal static class MapBaker
    {
        internal const string AssetPath = "Assets/_Project/Settings/MapData.asset";
        private const float Cell = 0.1f, SliceHeight = 2.55f;

        private static readonly (string name, float x)[] Levels =
        {
            ("Sublevel 3 - Maintenance", 0f), ("Sublevel 4 - Cold storage", 60f), ("Sublevel 5 - Pump works", 120f), ("Sublevel 6 - The Core", 180f),
        };

        // Added after the forest, because saves know the levels by their number.
        private static readonly (string name, float x, string built)[] Later = { ("The Ward", 240f, "Phase25_Ward"), ("The 1987 drift", 300f, "Phase25_Drift") };

        // A point in each room and what the staff called it.
        private static readonly (float x, float z, string name)[] Names = MapNames.All;

        internal static MapData Bake()
        {
            Physics.SyncTransforms();
            var data = AssetDatabase.LoadAssetAtPath<MapData>(AssetPath);
            if (data == null) { data = ScriptableObject.CreateInstance<MapData>(); AssetDatabase.CreateAsset(data, AssetPath); }
            data.cellSize = Cell;
            data.levels = Levels.Select(l => Level(l.name, l.x)).ToArray();
            if (GameObject.Find(Phase22Forest.RootName) != null) data.levels = data.levels.Append(Forest()).ToArray(); // last: saves count the levels
            foreach ((string name, float x, string built) in Later) if (GameObject.Find(built) != null) data.levels = data.levels.Append(Level(name, x)).ToArray();
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssetIfDirty(data);
            foreach (MapData.Level l in data.levels)
                Debug.Log($"[Map] {l.name}: {l.width}x{l.height}, rooms: " + string.Join("; ", l.rooms.Select((r, i) => $"{i + 1} {r.name} ({r.centre.x:0.0},{r.centre.y:0.0}) {r.area:0} m2")));
            return data;
        }

        private static bool Solid(Collider c) => c.GetComponentInParent<Interactable>() == null && c.GetComponentInParent<Player.PlayerMotor>() == null
                                                 && c.GetComponentInParent<AI.EnemyBrain>() == null && c.attachedRigidbody == null && c.name != "RoofTimber";

        /// <summary>Open ground has no walls: every place belongs to the nearest name, trees and wrecks are "furniture".</summary>
        private static MapData.Level Forest()
        {
            const float west = -38f, south = -8f;
            int w = Mathf.RoundToInt(74f / Cell), h = Mathf.RoundToInt(107f / Cell);
            var level = new MapData.Level
            {
                name = "Harrow forest", width = w, height = h, origin = new Vector2(Phase22Forest.OX + west, south), cells = new byte[w * h],
                rooms = Phase22Forest.Rooms.Select(r => new MapData.Room { name = r.name, area = 100f, centre = new Vector2(Phase22Forest.OX + r.x, r.z) }).ToArray(),
            };
            var hits = new Collider[8];
            var half = new Vector3(Cell * 0.5f, 0.05f, Cell * 0.5f);
            for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                {
                    float x = west + (i + 0.5f) * Cell, z = south + (j + 0.5f) * Cell;
                    bool playable = Phase22Forest.Playable(x, z);
                    int n = playable ? Physics.OverlapBoxNonAlloc(new Vector3(Phase22Forest.OX + x, Phase22Forest.Height(x, z) + 0.8f, z), half, hits, Quaternion.identity, 1, QueryTriggerInteraction.Ignore) : 0;
                    byte c = 0;
                    if (playable)
                    {
                        int best = 0;
                        for (int r = 1; r < level.rooms.Length; r++)
                        {
                            var p = new Vector2(Phase22Forest.OX + x, z);
                            if ((level.rooms[r].centre - p).sqrMagnitude < (level.rooms[best].centre - p).sqrMagnitude) best = r;
                        }
                        c = (byte)(best + 1);
                        for (int k = 0; k < n; k++)
                        {
                            if (!Solid(hits[k])) continue;
                            string what = hits[k].name;
                            c = what == "Fence" || what.StartsWith("Tunnel") || what.StartsWith("Shaft") || what == "Barrier" ? MapData.Wall : (byte)((best + 1) | MapData.Furniture);
                        }
                    }
                    else if (Phase22Forest.Playable(x + 0.3f, z) || Phase22Forest.Playable(x - 0.3f, z) || Phase22Forest.Playable(x, z + 0.3f) || Phase22Forest.Playable(x, z - 0.3f)) c = MapData.Wall;
                    level.cells[j * w + i] = c;
                }
            return level;
        }

        private static MapData.Level Level(string name, float x0)
        {
            const float left = -26f, bottom = -16f;
            int w = Mathf.RoundToInt(52f / Cell), h = Mathf.RoundToInt(66f / Cell);
            var wall = new bool[w * h];
            var opening = new bool[w * h];
            var floor = new bool[w * h];
            var stuff = new bool[w * h];
            var hits = new Collider[16];
            var half = new Vector3(Cell * 0.5f, 0.05f, Cell * 0.5f);

            bool Hit(Vector3 at, bool doors)
            {
                int n = Physics.OverlapBoxNonAlloc(at, half, hits, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++) if (Solid(hits[i]) || (doors && hits[i].GetComponentInParent<HidingSpot>() != null)) return true;
                return false;
            }
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    var at = new Vector3(x0 + left + (x + 0.5f) * Cell, SliceHeight, bottom + (y + 0.5f) * Cell);
                    bool high = Hit(at, false);
                    if (high)
                    {
                        wall[i] = true;
                        opening[i] = !Hit(new Vector3(at.x, 1.2f, at.z), false) && !Hit(new Vector3(at.x, 0.5f, at.z), false);
                        continue;
                    }
                    floor[i] = Physics.Raycast(at, Vector3.down, 7f, ~0, QueryTriggerInteraction.Ignore);
                    if (floor[i]) stuff[i] = Hit(new Vector3(at.x, 0.45f, at.z), true) || Hit(new Vector3(at.x, 0.95f, at.z), true);
                }

            // Rooms: connected floor. Slivers (behind pipes, gaps) are not rooms.
            var room = new int[w * h];
            var rooms = new List<MapData.Room>();
            var stack = new Stack<int>();
            var cells = new List<int>();
            for (int s = 0; s < room.Length; s++)
            {
                if (!floor[s] || room[s] != 0) continue;
                cells.Clear();
                stack.Push(s);
                room[s] = -1;
                while (stack.Count > 0)
                {
                    int c = stack.Pop();
                    cells.Add(c);
                    int cx = c % w, cy = c / w;
                    void Try(int nx, int ny)
                    {
                        if (nx < 0 || ny < 0 || nx >= w || ny >= h) return;
                        int n = ny * w + nx;
                        if (floor[n] && room[n] == 0) { room[n] = -1; stack.Push(n); }
                    }
                    Try(cx - 1, cy); Try(cx + 1, cy); Try(cx, cy - 1); Try(cx, cy + 1);
                }
                float area = cells.Count * Cell * Cell;
                if (area < 3.2f || rooms.Count >= 100) { foreach (int c in cells) room[c] = 0; foreach (int c in cells) floor[c] = false; continue; }
                Vector2 sum = Vector2.zero;
                foreach (int c in cells) sum += new Vector2(c % w, c / w);
                // The label goes on the cell nearest the middle, so it is inside even an L-shaped room.
                Vector2 mid = sum / cells.Count;
                int best = cells.OrderBy(c => (new Vector2(c % w, c / w) - mid).sqrMagnitude).First();
                rooms.Add(new MapData.Room { area = area, name = "", centre = new Vector2(x0 + left + (best % w + 0.5f) * Cell, bottom + (best / w + 0.5f) * Cell) });
                foreach (int c in cells) room[c] = rooms.Count;
            }

            // Only the part of the grid that holds the level.
            int minX = w, minY = h, maxX = 0, maxY = 0;
            for (int i = 0; i < room.Length; i++)
            {
                if (room[i] <= 0) continue;
                minX = Mathf.Min(minX, i % w); maxX = Mathf.Max(maxX, i % w); minY = Mathf.Min(minY, i / w); maxY = Mathf.Max(maxY, i / w);
            }
            minX = Mathf.Max(0, minX - 5); minY = Mathf.Max(0, minY - 5); maxX = Mathf.Min(w - 1, maxX + 5); maxY = Mathf.Min(h - 1, maxY + 5);
            var level = new MapData.Level
            {
                name = name, width = maxX - minX + 1, height = maxY - minY + 1,
                origin = new Vector2(x0 + left + minX * Cell, bottom + minY * Cell), rooms = rooms.ToArray(),
            };
            level.cells = new byte[level.width * level.height];
            for (int y = 0; y < level.height; y++)
                for (int x = 0; x < level.width; x++)
                {
                    int i = (y + minY) * w + x + minX;
                    level.cells[y * level.width + x] = room[i] > 0 ? (byte)(room[i] | (stuff[i] ? MapData.Furniture : 0))
                        : opening[i] ? MapData.Opening : wall[i] ? MapData.Wall : MapData.Empty;
                }
            foreach ((float x, float z, string n) in Names)
            {
                var p = new Vector3(x, 0f, z);
                if (!level.Contains(p, Cell)) continue;
                int cx = (int)((x - level.origin.x) / Cell), cy = (int)((z - level.origin.y) / Cell);
                byte c = level.cells[cy * level.width + cx];
                if (c == 0 || c >= MapData.Opening) { Debug.LogWarning($"[Map] No room at {x},{z} for {n}"); continue; }
                MapData.Room found = level.rooms[(c & 127) - 1];
                if (!string.IsNullOrEmpty(found.name)) Debug.LogError($"[Map] {found.name} and {n} are one room: a wall is missing between them.");
                found.name = n;
            }
            return level;
        }

        // ---------------------------------------------------------------- objectives

        internal static void PlaceTracker(MapData data)
        {
            GameObject old = GameObject.Find("Phase21_Map");
            if (old != null) Object.DestroyImmediate(old);
            var tracker = new GameObject("Phase21_Map").AddComponent<MapTracker>();
            var places = new Dictionary<ObjectiveData, List<Transform>>();
            void Add(ObjectiveData o, Component c)
            {
                if (o == null || c == null || c.transform.position == Vector3.zero) return;
                if (!places.TryGetValue(o, out var list)) places[o] = list = new List<Transform>();
                if (!list.Contains(c.transform)) list.Add(c.transform);
            }
            foreach (var c in Object.FindObjectsByType<ObjectiveCompleter>(FindObjectsInactive.Include)) Add(Objective(c), c);
            foreach (var c in Object.FindObjectsByType<ObjectiveTrigger>(FindObjectsInactive.Include)) Add(Objective(c), c);
            foreach (var c in Object.FindObjectsByType<LiftRide>(FindObjectsInactive.Include)) Add(new SerializedObject(c).FindProperty("completesObjective").objectReferenceValue as ObjectiveData, c);
            foreach (var c in Object.FindObjectsByType<EndingTrigger>(FindObjectsInactive.Include)) Add(new SerializedObject(c).FindProperty("finalObjective").objectReferenceValue as ObjectiveData, c);
            var manager = Object.FindAnyObjectByType<GameManager>(FindObjectsInactive.Include);
            SerializedProperty all = new SerializedObject(manager).FindProperty("objectives");
            var items = Object.FindObjectsByType<ItemPickup>(FindObjectsInactive.Include);
            for (int i = 0; i < all.arraySize; i++)
            {
                var o = (ObjectiveData)all.GetArrayElementAtIndex(i).objectReferenceValue;
                if (o.completeOnItem != null)
                    foreach (ItemPickup p in items)
                        if (new SerializedObject(p).FindProperty("item").objectReferenceValue == o.completeOnItem) Add(o, p);
                if (!places.ContainsKey(o)) Debug.LogWarning("[Map] Nowhere found for objective " + o.name + ": " + o.text);
            }
            var so = new SerializedObject(tracker);
            so.FindProperty("data").objectReferenceValue = data;
            SerializedProperty goals = so.FindProperty("goals");
            goals.arraySize = places.Count;
            int g = 0;
            foreach (var pair in places)
            {
                SerializedProperty e = goals.GetArrayElementAtIndex(g++);
                e.FindPropertyRelative("objective").objectReferenceValue = pair.Key;
                SerializedProperty list = e.FindPropertyRelative("places");
                list.arraySize = pair.Value.Count;
                for (int i = 0; i < pair.Value.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = pair.Value[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log("[Map] Objectives: " + string.Join("; ", places.Select(p => $"{p.Key.name} -> " + string.Join(", ", p.Value.Select(t => $"{t.name} {t.position.x:0},{t.position.z:0}")))));
        }

        private static ObjectiveData Objective(Component c) => new SerializedObject(c).FindProperty("objective")?.objectReferenceValue as ObjectiveData;
    }

    internal static class MapNames
    {
        internal static readonly (float, float, string)[] All =
        {
            (0f, 11.5f, "Main corridor"), (11.9f, 3.9f, "Workshop"), (-15.8f, 6.2f, "Washroom"), (-6.9f, 6.2f, "Crew quarters"), (3.6f, 4f, "Security office"),
            (6.3f, 13f, "Generator room"), (14.6f, 13f, "Locker room"), (-4.7f, 16.5f, "Storeroom"), (0f, 30.5f, "Lift lobby"),
            (60f, -1.2f, "Lobby"), (60.1f, 19.2f, "Main hall"), (72.3f, 10.4f, "Supply cage"), (54.9f, 12f, "Records"), (45.2f, 15f, "Morgue"),
            (66.1f, 23f, "Storage"), (75.2f, 23f, "Loading dock"), (45.2f, 27f, "Autopsy"), (54.5f, 27f, "Cold lab"),
            (120f, 1.8f, "Core lift"), (120.1f, 13.9f, "Pump hall"), (134.7f, 13.5f, "Filter plant"), (107.9f, 13f, "Control room"),
            (105.5f, 22.1f, "Pump gallery"), (134.7f, 24.6f, "Turbine room"), (124.6f, 26f, "Junction"),
            (168.5f, -1.2f, "Specimen lab"), (180.1f, -1.1f, "South wing"), (191.7f, -1.2f, "Med bay"), (180f, 14.6f, "Core chamber"),
            (165f, 13f, "West wing"), (195.1f, 13f, "East wing"), (172.2f, 26.1f, "Observation"), (187.9f, 26.1f, "Server room"), (193.6f, 19.5f, "The last override"),
            (240f, 17f, "Ward corridor"), (235f, 28.5f, "Isolation"), (230f, 28.9f, "Cell two"), (230f, 25.6f, "Open cell"), (229.8f, 32.2f, "Your cell"), (233f, 18.5f, "Patient ward"), (233f, 7.5f, "Laundry"), (223f, 18.5f, "Showers"),
            (247f, 29.5f, "Treatment"), (247f, 19.5f, "Day room"), (247f, 8f, "Doctor's office"), (257f, 24f, "Theatre"), (240f, 39f, "Surgery"), (240f, -5f, "Reception"),
            (300f, 26f, "Landing"), (292f, 13.5f, "Camp passage"), (307f, 17.5f, "Drill passage"), (308f, -6.8f, "Rockfall"), (316.5f, -0.5f, "Station tunnel"), (292f, 13.5f, "Camp passage"), (307f, 17.5f, "Drill passage"), (308f, -6.8f, "Rockfall"), (316.5f, -0.5f, "Station tunnel"), (300f, 13f, "Main drift"), (282f, 14f, "Miners' camp"), (317f, 17f, "Drill chamber"), (300f, -2f, "Fan room"), (315f, -9f, "Old shaft station"), (316.5f, 5f, "Caved-in tunnel"),
        };
    }
}
