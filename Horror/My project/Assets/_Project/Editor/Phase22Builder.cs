using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using HorrorGame.AI;
using HorrorGame.Combat;
using HorrorGame.Core;
using HorrorGame.Interaction;
using HorrorGame.Items;
using HorrorGame.Map;
using HorrorGame.Player;
using HorrorGame.Surfaces;
using HorrorGame.Weapons;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;
using K = HorrorGame.EditorTools.Phase11LevelBuilder;
using P6 = HorrorGame.EditorTools.Phase6GameLoopBuilder;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// Phase 22: the forest above the mine, starting without a weapon, weapons found on the dead, new
    /// monsters that get tougher with every level, and voices. "Everything" rebuilds all earlier phases
    /// first; "Only" redoes this phase on the game as it is.
    /// </summary>
    public static class Phase22Builder
    {
        private const string Title = "Phase 22 - Forest, weapons, monsters and voices";
        private const string RootName = "Phase22_Finds";
        private static Transform root;

        [MenuItem("Horror/Build Phase 22 (Everything)", priority = 0)]
        public static void Build()
        {
            if (Run()) EditorUtility.DisplayDialog(Title, "Done. Open the MainMenu scene and press Play.", "OK");
        }

        [MenuItem("Horror/Build Phase 22 Only", priority = 1)]
        public static void BuildOnly() => Only();

        public static bool Run() => Phase21Builder.Run() && Only();

        public static bool Only()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[Phase 22] Stop Play mode first.");
                return false;
            }
            var clock = Stopwatch.StartNew();
            HorrorSounds.Render();
            DeadWorker.Make();
            P6.InitUi();
            PatchPlayer();
            Footsteps();
            CrawlersKeepOut();
            Scene scene = EditorSceneManager.OpenScene(P6.GameScenePath, OpenSceneMode.Single);
            ObjectiveData[] outside = Phase22Forest.Build();
            ObjectivesFirst(outside);
            int finds = Finds();
            int swapped = Monsters();
            HorrorSounds.Apply();
            int beats = Phase21Story.Place();
            Phase22Lobby.Build();
            int lifts = Phase22Lifts.Build();
            MapBaker.PlaceTracker(MapBaker.Bake());
            Phase21Hud.Scene();
            int ids = P6.AssignSaveIds();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            EditorSceneManager.OpenScene(P6.MenuScenePath, OpenSceneMode.Single);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Phase 22] Done: {finds} finds, {swapped} monsters changed, {lifts} lift rides, {beats} story beats, {VoiceLines.Missing} lines without a voice, {ids} saved objects, {clock.Elapsed.TotalSeconds:0} s.");
            return true;
        }

        // ============================================================================ the player

        private static readonly string[] Chased = { "Oh God. Oh God, it's seen me!", "No, no, no! Stay away from me!", "It's coming. It's coming!", "Leave me alone! Please!", "Run. Run, run, run!", "What are you? What are you?!" };
        private static readonly string[] BadlyHurt = { "I'm bleeding. Oh God, there's so much blood.", "I don't want to die down here. Please.", "It hurts. It hurts!", "I can't. I can't take any more." };
        private static readonly string[] Relieved = { "Is it gone? Please be gone.", "Breathe. Just breathe, Dan.", "Okay. Okay. I'm still here.", "Don't come back. Please don't come back.", "My hands won't stop shaking." };
        private static readonly string[] Gasps = { "Ah!", "Aagh!", "Ngh! Ah!", "Oh! Ow!", "Aah, God!" };

        private static AudioClip[] Voices(string[] lines, float mood) => lines.Select(l => VoiceLines.Clip("dan", l, mood)).ToArray();

        /// <summary>Names every line Dan can shout, for the list of recordings.</summary>
        internal static void Barks() { Voices(Chased, 1.2f); Voices(BadlyHurt, 1.1f); Voices(Relieved, 0.9f); Voices(Gasps, 1.4f); }

        private static void PatchPlayer()
        {
            GameObject player = PrefabUtility.LoadPrefabContents(P6.PlayerPrefabPath);
            try
            {
                // Nothing in the pockets but a lamp.
                foreach (Weapon w in player.GetComponentsInChildren<Weapon>(true)) P6.Set(w, ("startUnlocked", false));
                var so = new SerializedObject(player.GetComponentInChildren<AmmoInventory>(true));
                SerializedProperty slots = so.FindProperty("slots");
                for (int i = 0; i < slots.arraySize; i++) slots.GetArrayElementAtIndex(i).FindPropertyRelative("startAmount").intValue = 0;
                so.ApplyModifiedPropertiesWithoutUndo();

                Transform old = player.transform.Find("Voice");
                if (old != null) Object.DestroyImmediate(old.gameObject);
                var go = new GameObject("Voice");
                go.transform.SetParent(player.transform, false);
                var source = go.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
                source.priority = 20;
                var voice = go.AddComponent<PlayerVoice>();
                P6.Set(voice, ("source", source), ("health", player.GetComponent<Health>()));
                P6.SetArray(voice, "gasps", Voices(Gasps, 1.4f).Where(c => c != null).Cast<Object>().ToArray());
                P6.SetArray(voice, "panting", HorrorSounds.Clips("Dan_Pant").Cast<Object>().ToArray());
                var v = new SerializedObject(voice);
                void Fill(string field, string[] texts, float mood, float cooldown)
                {
                    AudioClip[] clips = Voices(texts, mood);
                    SerializedProperty p = v.FindProperty(field), t = p.FindPropertyRelative("texts"), c = p.FindPropertyRelative("clips");
                    t.arraySize = c.arraySize = texts.Length;
                    for (int i = 0; i < texts.Length; i++)
                    {
                        t.GetArrayElementAtIndex(i).stringValue = texts[i];
                        c.GetArrayElementAtIndex(i).objectReferenceValue = clips[i];
                    }
                    p.FindPropertyRelative("cooldown").floatValue = cooldown;
                }
                Fill("chased", Chased, 1.2f, 22f);
                Fill("badlyHurt", BadlyHurt, 1.1f, 30f);
                Fill("relieved", Relieved, 0.9f, 45f);
                v.ApplyModifiedPropertiesWithoutUndo();
                Phase21Story.Ending(player.transform.Find("HUD"));
                Phase21Hud.SquareBars(player.transform.Find("HUD"));
                PrefabUtility.SaveAsPrefabAsset(player, P6.PlayerPrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(player); }
        }

        /// <summary>Crawlers have no hands for a door: they only come through one that is already open.</summary>
        private static void CrawlersKeepOut()
        {
            var crawler = AssetDatabase.LoadAssetAtPath<EnemyData>("Assets/_Project/Settings/Enemies/Crawler.asset");
            if (!crawler.canOpenDoors) return;
            crawler.canOpenDoors = false;
            EditorUtility.SetDirty(crawler);
        }

        /// <summary>Leaves and earth under the boots.</summary>
        private static void Footsteps()
        {
            var library = AssetDatabase.LoadAssetAtPath<FootstepLibrary>("Assets/_Project/Settings/FootstepLibrary.asset");
            var so = new SerializedObject(library);
            SerializedProperty all = so.FindProperty("surfaces");
            SerializedProperty entry = null;
            for (int i = 0; i < all.arraySize; i++)
                if (all.GetArrayElementAtIndex(i).FindPropertyRelative("surface").intValue == (int)SurfaceType.Dirt) entry = all.GetArrayElementAtIndex(i);
            if (entry == null) { all.arraySize++; entry = all.GetArrayElementAtIndex(all.arraySize - 1); }
            entry.FindPropertyRelative("surface").intValue = (int)SurfaceType.Dirt;
            entry.FindPropertyRelative("volume").floatValue = 0.75f;
            foreach (string field in new[] { "footsteps", "landings" })
            {
                AudioClip[] clips = HorrorSounds.Clips("Dirt");
                SerializedProperty list = entry.FindPropertyRelative(field);
                list.arraySize = clips.Length;
                for (int i = 0; i < clips.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = clips[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(library);
        }

        private static void ObjectivesFirst(ObjectiveData[] first)
        {
            var gm = Object.FindAnyObjectByType<GameManager>();
            SerializedProperty list = new SerializedObject(gm).FindProperty("objectives");
            var all = new List<Object>(first);
            for (int i = 0; i < list.arraySize; i++)
            {
                Object o = list.GetArrayElementAtIndex(i).objectReferenceValue;
                if (o != null && !all.Contains(o)) all.Add(o);
            }
            P6.SetArray(gm, "objectives", all.ToArray());
        }

        // ============================================================================ weapons on the dead

        private static WeaponData Data(string weapon) => AssetDatabase.LoadAssetAtPath<WeaponData>($"Assets/_Project/Settings/Weapons/{weapon}.asset");

        /// <summary>
        /// Free floor against a wall, as near as possible to a point: room for somebody to sit there.
        /// Returns the place and the direction away from the wall.
        /// </summary>
        internal static bool ByTheWall(Vector3 near, float radius, out Vector3 at, out float yaw)
        {
            float best = float.PositiveInfinity;
            at = near; yaw = 0f;
            for (float x = -radius; x <= radius; x += 0.2f)
                for (float z = -radius; z <= radius; z += 0.2f)
                {
                    Vector3 p = near + new Vector3(x, 0f, z);
                    float d = x * x + z * z;
                    if (d > radius * radius || d >= best) continue;
                    for (int i = 0; i < 4; i++)
                    {
                        Quaternion turn = Quaternion.Euler(0f, i * 90f, 0f);
                        Vector3 back = turn * Vector3.back;
                        if (!Physics.Raycast(p + Vector3.up * 1.2f, back, out RaycastHit wall, 0.45f, 1, QueryTriggerInteraction.Ignore) || wall.distance < 0.3f || wall.collider.bounds.size.y < 2f || wall.collider.GetComponentInParent<Door>() != null) continue;
                        // Sound zones and checkpoints are invisible boxes everywhere: only real things and pickups are in the way.
                        if (Physics.OverlapBox(p + Vector3.up * 0.7f - back * 0.55f, new Vector3(0.75f, 0.55f, 0.8f), turn, ~0, QueryTriggerInteraction.Collide)
                            .Any(c => !c.isTrigger || c.GetComponentInParent<Interactable>() != null || c.name.Contains("Pickup"))) continue;
                        if (!Physics.Raycast(p + Vector3.up, Vector3.down, out RaycastHit floor, 1.2f, 1, QueryTriggerInteraction.Ignore) || Mathf.Abs(floor.point.y - near.y) > 0.1f) continue;
                        best = d; at = floor.point; yaw = i * 90f;
                        break;
                    }
                }
            return best < float.PositiveInfinity;
        }

        /// <summary>Somebody who died holding a gun.</summary>
        private static bool Holder(string name, string body, Vector3 near, float radius, GameObject gun)
        {
            if (!ByTheWall(near, radius, out Vector3 at, out float yaw)) { Debug.LogError($"[Phase 22] No room for {name} near {near}"); return false; }
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
            var dead = (GameObject)PrefabUtility.InstantiatePrefab(ArtImporter.Prefab(body), root);
            dead.name = name;
            dead.transform.SetPositionAndRotation(at + turn * Vector3.forward * 0.02f, turn);
            gun.transform.SetPositionAndRotation(at + turn * new Vector3(0.62f, 0.04f, 0.55f), Quaternion.Euler(0f, yaw + 25f, 0f));
            Debug.Log($"[Phase 22] {name} with {gun.name} at {at}");
            return true;
        }

        private static GameObject Gun(string name, string weapon, int bonus, string hint, Vector3 box) => Phase10WeaponBuilder.LyingGun(name, root, weapon, Data(weapon), bonus, hint, Vector3.zero, 0f, box);

        private static int Finds()
        {
            GameObject old = GameObject.Find(RootName);
            if (old != null) Object.DestroyImmediate(old);
            root = new GameObject(RootName).transform;
            Physics.SyncTransforms();
            int n = 0;
            void Count(bool ok) { if (ok) n++; }
            // Level 1: the shotgun, in the locked office. Level 2: revolver and SMG. Level 3: the assault rifle.
            GameObject Moved(string name) { GameObject g = GameObject.Find("Phase10_Content/" + name); if (g == null) Debug.LogError("[Phase 22] Not found: " + name); return g; }
            Count(Holder("Body_L1_Police", "F_OfficerSitting", new Vector3(3.6f, 0f, 3.5f), 3f, Gun("Pickup_Shotgun", "Shotgun", 6, "2 to equip; get close", new Vector3(0.4f, 0.16f, 1f))));
            Count(Holder("Body_L2_Guard", "F_OfficerSitting", new Vector3(54.5f, 0f, 12f), 5f, Moved("Pickup_Revolver")));
            Count(Holder("Body_L2_Police", "F_OfficerSitting", new Vector3(66f, 0f, 23f), 7f, Moved("Pickup_SMG")));
            Count(Holder("Body_L3_Soldier", "F_SoldierSitting", new Vector3(134.5f, 0f, 13.5f), 6f, Gun("Pickup_Rifle", "Rifle", 60, "8 to equip; it goes through armour", new Vector3(0.4f, 0.16f, 1f))));
            foreach (Vector3 p in new[] { new Vector3(134.7f, 0f, 24.6f), new Vector3(124.6f, 0f, 26f), new Vector3(105.5f, 0f, 22f), new Vector3(168.5f, 0f, -1f), new Vector3(192f, 0f, -1f), new Vector3(165f, 0f, 13f), new Vector3(195f, 0f, 13f), new Vector3(172f, 0f, 26f), new Vector3(188f, 0f, 26f) })
            {
                if (!ByTheWall(p, 7f, out Vector3 at, out float yaw)) { Debug.LogWarning("[Phase 22] No room for ammunition near " + p); continue; }
                K.Place("Ammo_Rifle", root, at + Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * 0.25f + Vector3.up * 0.02f, yaw + 20f);
                Physics.SyncTransforms();
                n++;
            }
            return n;
        }

        // ============================================================================ who lives where

        /// <summary>(name, where, what it becomes). Names stay: saves know the monsters by them.</summary>
        private static readonly (string name, float x, float z, string type)[] Swaps =
        {
            // Level 1: weak ones, one Stalker. Level 2: the first Howler. Level 3: soldiers. Level 4: soldiers, and the Overseer.
            ("Crawler", -5.8f, 19.2f, "Infected"), ("Stalker_Lockers", 16.6f, 16.4f, "Infected"), ("Brute", 0.4f, 30.2f, "Stalker"),
            ("Stalker_Storage", 66f, 24f, "Howler"),
            ("Stalker_Turbine", 138.6f, 21.4f, "Soldier"), ("Stalker_Hall", 114f, 6f, "Soldier"), ("Crawler_Filter", 137.6f, 16f, "Howler"),
            ("Stalker", 162.5f, 15.5f, "Soldier"), ("Stalker", 174f, 9f, "Soldier"), ("Stalker_Observation", 169f, 28.6f, "Howler"),
            ("Stalker", 163f, 13f, "Soldier"), ("Stalker", 196f, 13f, "Soldier"), ("Crawler", 180f, 27f, "Howler"), ("Brute", 180f, 20f, "Overseer"),
        };

        private static int Monsters()
        {
            int n = 0;
            EnemyBrain[] all = Object.FindObjectsByType<EnemyBrain>(FindObjectsInactive.Include).Where(b => b.transform.root.name != Phase22Forest.RootName).ToArray();
            var taken = new HashSet<EnemyBrain>();
            foreach ((string name, float x, float z, string type) in Swaps)
            {
                EnemyBrain old = all.Where(b => !taken.Contains(b) && b.name == name).OrderBy(b => (b.transform.position - new Vector3(x, b.transform.position.y, z)).sqrMagnitude).FirstOrDefault();
                if (old == null || (old.transform.position - new Vector3(x, old.transform.position.y, z)).magnitude > 1f) { Debug.LogError($"[Phase 22] No {name} at {x}, {z}"); continue; }
                taken.Add(old);
                if (old.Data != null && old.Data.name == type) continue;
                Phase9MonsterBuilder.Swap(old, type);
                n++;
            }
            return n;
        }

        /// <summary>For the bridge: every monster in the scene.</summary>
        public static void ListMonsters()
        {
            EditorSceneManager.OpenScene(P6.GameScenePath, OpenSceneMode.Single);
            Debug.Log("[Monsters]\n" + string.Join("\n", Object.FindObjectsByType<EnemyBrain>(FindObjectsInactive.Include).OrderBy(b => b.transform.position.x)
                .Select(b => $"{b.name} ({b.Data.name}) {b.transform.position.x:0.0}, {b.transform.position.z:0.0} on={b.gameObject.activeSelf} in {b.transform.parent?.name}")));
            EditorSceneManager.OpenScene(P6.MenuScenePath, OpenSceneMode.Single);
        }
    }
}
