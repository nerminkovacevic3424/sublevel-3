using System.Collections.Generic;
using System.Linq;
using HorrorGame.AI;
using HorrorGame.Core;
using HorrorGame.Environment;
using HorrorGame.Events;
using HorrorGame.Interaction;
using HorrorGame.Items;
using HorrorGame.Lighting;
using HorrorGame.Saving;
using HorrorGame.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// One-click setup for Phase 11 (puzzles + level 2): menu Horror > Build Phase 11 Level 2.
    /// Runs Phases 6-10 first, then:
    /// - The level 1 service lift no longer ends the game: it rides down (fade, rumble) to
    ///   Sublevel 4, built in the same scene 60 m east of level 1 (so saves just work).
    /// - Sublevel 4: a hub corridor, the Cold Lab (specimen tanks), Storage (a Stalker on
    ///   patrol), the Records office (4-dial combination lock), a fuse box that needs three
    ///   fuses, a breaker interlock (lights-out puzzle) that raises the security shutter,
    ///   and the lower lift behind it - the new ending.
    /// - Three new objectives, three fuse items, two notes, a black screen fader on the HUD.
    /// Safe to run again: Phase11_Content is rebuilt from scratch.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Phase11LevelBuilder
    {
        private const string Root = "Assets/_Project";
        private const string ItemsDir = Root + "/Settings/Items";
        private const string NotesDir = Root + "/Settings/Notes";
        private const string ObjectivesDir = Root + "/Settings/Objectives";
        private const string MaterialsDir = Root + "/Materials";
        private const string MonstersDir = Root + "/Prefabs/Enemies/Monsters";
        private const string PickupsDir = Root + "/Prefabs/Pickups";
        private const string Title = "Phase 11 builder";

        /// <summary>Level 2 sits this far east of level 1 (x), at the same height.</summary>
        internal static float OX = 60f;
        private const float WallH = 3f;

        /// <summary>The records lock combination = the tank numbers, left to right.</summary>
        private static readonly int[] TankDigits = { 7, 3, 9, 1 };

        internal static Material floorMat, wallMat, tileMat, ceilingMat, plateMat, rustMat, paintMat, woodMat, liftMat, doorMat, pipeMat;
        internal static Material darkMat, paperMat, fuseMat, glassMat, fleshMat, redGlow, greenGlow, amberGlow, deadLamp;
        internal static Material bulbMat;

        [MenuItem("Horror/Build Phase 11 Level 2", priority = 10)]
        [MenuItem("Tools/Horror/Build Phase 11 Level 2", priority = 10)]
        [MenuItem("Assets/Horror/Build Phase 11 Level 2", priority = 10)]
        public static void Build()
        {
            if (!Run()) return;
            EditorUtility.DisplayDialog(Title,
                "Done! The MainMenu scene is open - press Play.\n\n" +
                "The service lift at the end of level 1 now rides DOWN to Sublevel 4:\n" +
                "  - find three fuses (Cold Lab, Storage, Records) for the fuse box in the hub\n" +
                "  - the Records door has a 4-dial lock; the code is hidden in the Cold Lab\n" +
                "  - with power on, set every breaker of the shutter interlock to green\n" +
                "  - get through the shutter to the lower lift (the new ending)\n\n" +
                "To test level 2 quickly: open Scenes/Phase1_Test, select Phase11_Content/TestSpawn in the " +
                "Hierarchy and move the Player there (or just play through level 1).\n\n" +
                "If you re-run an earlier phase builder, run this one again afterwards.",
                "OK");
        }

        /// <summary>Phases 6-11 without dialogs. False if it stopped.</summary>
        internal static bool Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(Title, "Stop Play mode first, then run the builder again.", "OK");
                return false;
            }
            if (!Phase10WeaponBuilder.Run()) return false;
            OX = 60f;
            try
            {
                EditorUtility.DisplayProgressBar(Title, "Items, notes and objectives...", 0.2f);
                SoundBuilder.EnsureGenerated();
                Phase6GameLoopBuilder.InitUi();
                LoadMaterials();

                ItemData fuseA = Item("Fuse_A", "Fuse (Morgue)", "A heavy ceramic fuse. One of three for the Sublevel 4 fuse box.");
                ItemData fuseB = Item("Fuse_B", "Fuse (Supply cage)", "A heavy ceramic fuse. One of three for the Sublevel 4 fuse box.");
                ItemData fuseC = Item("Fuse_C", "Fuse (Records)", "A heavy ceramic fuse. One of three for the Sublevel 4 fuse box.");
                NoteData hint = Note("Note_L2_Combination", "Sticky note - Cold Lab",
                    "Records is dial-locked AGAIN.\n\nFor the last time: the combination is the four specimen tank numbers " +
                    "in this lab, read left to right as you stand facing them.\n\nAnd stop tapping on the glass. They notice.\n\n- M.");
                Note("Note_L2_Records", "Incident report 4-117",
                    "Containment breach, Sublevel 4. Specimen 9 left its tank at 03:12. The glass was not broken from the outside.\n\n" +
                    "Main power was cut to stop the spread. All three breaker fuses have been pulled and taken to separate " +
                    "rooms so nobody can restore it without authorisation.\n\nThe lower lift stays sealed behind the security " +
                    "shutter. The interlock will not release until every breaker reads green.\n\nIf you are reading this, " +
                    "do not go into the storage bay without a light.");

                ObjectiveData objPower = AssetDatabase.LoadAssetAtPath<ObjectiveData>(ObjectivesDir + "/Obj_3_Power.asset");
                ObjectiveData objEscape = AssetDatabase.LoadAssetAtPath<ObjectiveData>(ObjectivesDir + "/Obj_4_Escape.asset");
                if (objPower == null || objEscape == null)
                {
                    EditorUtility.DisplayDialog(Title, "The Phase 6 objectives are missing. Run the Phase 6 builder first.", "OK");
                    return false;
                }
                objEscape.text = "Take the service lift down";
                EditorUtility.SetDirty(objEscape);
                ObjectiveData objFuses = Objective("Obj_5_Fuses", "Find three fuses (morgue, supply cage, records) and power the fuse box");
                ObjectiveData objBreakers = Objective("Obj_6_Breakers", "Set every breaker of the shutter interlock to green");
                ObjectiveData objExit = Objective("Obj_7_LowerLift", "Get through the shutter and take the lower lift");
                RefreshDatabase();

                EditorUtility.DisplayProgressBar(Title, "Player: screen fader...", 0.3f);
                if (!AddScreenFade()) return false;

                EditorUtility.DisplayProgressBar(Title, "Building Sublevel 4...", 0.5f);
                var scene = EditorSceneManager.OpenScene(Phase6GameLoopBuilder.GameScenePath, OpenSceneMode.Single);
                GameObject old = GameObject.Find("Phase11_Content");
                if (old != null) Object.DestroyImmediate(old);
                Transform root = new GameObject("Phase11_Content").transform;

                Transform phase6 = GameObject.Find("Phase6_Content")?.transform;
                Door upperLift = phase6 != null ? phase6.Find("Door_Lift")?.GetComponent<Door>() : null;
                Transform oldEnding = phase6 != null ? phase6.Find("EndingTrigger") : null;
                if (oldEnding != null) Object.DestroyImmediate(oldEnding.gameObject); // the lift rides down now

                var level = new GameObject("Level2_Geometry").transform;
                level.SetParent(root, false);
                BuildShell(level);
                Door arriveDoor = BuildArrivalLift(level, root);
                BuildLiftRide(root, upperLift, arriveDoor, objPower, objEscape);
                BuildSigns(root);

                EditorUtility.DisplayProgressBar(Title, "Rooms and puzzles...", 0.65f);
                Light[] labLights = BuildColdLab(root, fuseA, hint);
                BuildStorage(root, fuseB);
                Door recordsDoor = BuildRecords(root, fuseC);
                BuildDialLock(root, recordsDoor);
                Light[] powerLights = BuildHubLights(root, out GameObject[] emergency);
                FuseBox fuseBox = BuildFuseBox(root, new[] { fuseA, fuseB, fuseC }, powerLights, emergency, objFuses);
                Door shutter = BuildShutterAndLobby(root, objBreakers, objExit, out GameObject brute);
                BuildBreakers(root, fuseBox, shutter, objBreakers, brute);
                BuildScares(root, labLights);
                BuildPickups(root);
                BuildCheckpoints(root);
                BuildAmbience(root);
                BuildNavMesh(root);
                Node("TestSpawn", root, V(0.8f, 0f, 33.3f)).rotation = Quaternion.Euler(0f, 180f, 0f);

                SetObjectives(new[] { objFuses, objBreakers, objExit });
                var hd = new HashSet<Material> { floorMat, wallMat, tileMat, ceilingMat, plateMat, rustMat, paintMat, woodMat, liftMat, doorMat, pipeMat };
                int textured = BoxUvMesher.Apply("Phase1_Test_Level2",
                    root.GetComponentsInChildren<MeshRenderer>(true).Where(r => hd.Contains(r.sharedMaterial)));
                int ids = Phase6GameLoopBuilder.AssignSaveIds();

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                EditorSceneManager.OpenScene(Phase6GameLoopBuilder.MenuScenePath, OpenSceneMode.Single);
                AssetDatabase.SaveAssets();
                Debug.Log($"[Phase 11] Sublevel 4 built: lift ride, fuse box, dial lock, breaker interlock, lower lift ending " +
                          $"({textured} textured blocks, {ids} saveable objects).");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
            return true;
        }

        // ============================================================================
        // Data
        // ============================================================================

        internal static ItemData Item(string file, string displayName, string description)
        {
            var item = LoadOrCreate<ItemData>(ItemsDir + "/" + file + ".asset");
            item.displayName = displayName;
            item.description = description;
            item.color = new Color(1f, 0.75f, 0.35f);
            EditorUtility.SetDirty(item);
            return item;
        }

        internal static NoteData Note(string file, string title, string body)
        {
            var note = LoadOrCreate<NoteData>(NotesDir + "/" + file + ".asset");
            note.title = title;
            note.body = body;
            EditorUtility.SetDirty(note);
            return note;
        }

        internal static ObjectiveData Objective(string file, string text)
        {
            var o = LoadOrCreate<ObjectiveData>(ObjectivesDir + "/" + file + ".asset");
            o.text = text;
            o.completeOnItem = null;
            EditorUtility.SetDirty(o);
            return o;
        }

        internal static void RefreshDatabase()
        {
            var db = AssetDatabase.LoadAssetAtPath<ItemDatabase>(Root + "/Settings/ItemDatabase.asset");
            if (db == null) return;
            db.items = FindAll<ItemData>();
            db.notes = FindAll<NoteData>();
            EditorUtility.SetDirty(db);
        }

        internal static T[] FindAll<T>() where T : Object =>
            AssetDatabase.FindAssets("t:" + typeof(T).Name)
                .Select(g => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(a => a != null).OrderBy(a => a.name).ToArray();

        internal static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        /// <summary>Adds the level 2 objectives after the level 1 ones in the GameManager.</summary>
        internal static void SetObjectives(ObjectiveData[] extra)
        {
            var gm = Object.FindAnyObjectByType<GameManager>();
            if (gm == null) { Debug.LogWarning("[Phase 11] No GameManager in the scene."); return; }
            var so = new SerializedObject(gm);
            SerializedProperty arr = so.FindProperty("objectives");
            var list = new List<Object>();
            for (int i = 0; i < arr.arraySize; i++) list.Add(arr.GetArrayElementAtIndex(i).objectReferenceValue);
            foreach (ObjectiveData o in extra) if (!list.Contains(o)) list.Add(o);
            Phase6GameLoopBuilder.SetArray(gm, "objectives", list.ToArray());
        }

        // ============================================================================
        // Player: black fader on top of the HUD
        // ============================================================================

        internal static bool AddScreenFade()
        {
            GameObject player = PrefabUtility.LoadPrefabContents(Phase6GameLoopBuilder.PlayerPrefabPath);
            try
            {
                Transform hud = player.transform.Find("HUD");
                if (hud == null) { Debug.LogError("[Phase 11] No HUD under the Player prefab."); return false; }
                Transform old = hud.Find("ScreenFade");
                if (old != null) Object.DestroyImmediate(old.gameObject);
                Image image = Phase6GameLoopBuilder.UiImage("ScreenFade", hud, Color.black, false);
                Phase6GameLoopBuilder.Stretch(image.rectTransform);
                image.transform.SetAsLastSibling();
                var group = image.gameObject.AddComponent<CanvasGroup>();
                group.alpha = 0f;
                group.blocksRaycasts = false;
                group.interactable = false;
                image.gameObject.AddComponent<ScreenFade>();
                PrefabUtility.SaveAsPrefabAsset(player, Phase6GameLoopBuilder.PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(player);
            }
            return true;
        }

        // ============================================================================
        // Geometry
        // ============================================================================
        //  Level 2, seen from above (x right, z up), all at x + 60:
        //
        //            [lift cab]                       z 34-36
        //   +--------+ hub +--------------+
        //   |COLD LAB|     |   STORAGE    |           lab z 22-32, storage z 16-30
        //   +--------+     |              |
        //   |RECORDS |     +--------------+           records z 7-17, fuse box at z 11
        //   +--------+     |  breakers z 6.5
        //         [==shutter==]                       z 4
        //         |   lobby   |                       z -6..4 (Brute)
        //            [lower lift]                     z -6..-8 (ending)

        internal static Vector3 V(float x, float y, float z) => new Vector3(OX + x, y, z);

        internal static void BuildShell(Transform p)
        {
            // --- Hub corridor x -1.6..1.6, z 3.9..34
            Block("Floor_Hub", p, V(0f, -0.05f, 19f), new Vector3(3.2f, 0.1f, 30.2f), floorMat);
            Block("Ceiling_Hub", p, V(0f, WallH + 0.05f, 19f), new Vector3(3.2f, 0.1f, 30.2f), ceilingMat);
            WallZ("Wall_HubW", p, -1.55f, 3.9f, 34.05f, wallMat, new Vector3(12f, 1.1f, 2.2f), new Vector3(27f, 1.1f, 2.2f));
            WallZ("Wall_HubE", p, 1.55f, 3.9f, 34.05f, wallMat, new Vector3(20f, 1.1f, 2.2f));
            WallX("Wall_HubN", p, 34.05f, -1.6f, 1.6f, wallMat, new Vector3(0.8f, 1.1f, 2.2f));
            for (float z = 6f; z < 34f; z += 4f) // ribs and a pipe run along the ceiling
                Block("Rib_" + z, p, V(0f, WallH - 0.08f, z), new Vector3(3.1f, 0.16f, 0.2f), paintMat);
            foreach (float x in new[] { -1.2f, -0.95f })
                Visual(PrimitiveType.Cylinder, p, V(x, 2.7f, 19f), new Vector3(90f, 0f, 0f), new Vector3(0.12f, 15f, 0.12f), pipeMat);

            // --- Cold lab x -9.6..-1.6, z 22..32
            Block("Floor_Lab", p, V(-5.6f, -0.05f, 27f), new Vector3(8f, 0.1f, 10.1f), tileMat);
            Block("Ceiling_Lab", p, V(-5.6f, WallH + 0.05f, 27f), new Vector3(8f, 0.1f, 10.1f), ceilingMat);
            WallX("Wall_LabN", p, 32.05f, -9.7f, -1.6f, tileMat);
            WallX("Wall_LabS", p, 21.95f, -9.7f, -1.6f, tileMat);
            WallZ("Wall_LabW", p, -9.65f, 22f, 32f, tileMat, new Vector3(31.2f, 1.1f, 2.2f)); // to the autopsy room (Phase 17)

            // --- Storage x 1.6..10.6, z 16..30
            Block("Floor_Storage", p, V(6.1f, -0.05f, 23f), new Vector3(9f, 0.1f, 14.1f), plateMat, "Metal");
            Block("Ceiling_Storage", p, V(6.1f, WallH + 0.05f, 23f), new Vector3(9f, 0.1f, 14.1f), ceilingMat);
            WallX("Wall_StorageN", p, 30.05f, 1.6f, 10.7f, wallMat);
            WallX("Wall_StorageS", p, 15.95f, 1.6f, 10.7f, wallMat);
            WallZ("Wall_StorageE", p, 10.65f, 16f, 30f, wallMat, new Vector3(24f, 1.1f, 2.2f)); // to the loading dock (Phase 17)

            // --- Records x -8.6..-1.6, z 7..17
            Block("Floor_Records", p, V(-5.1f, -0.05f, 12f), new Vector3(7f, 0.1f, 10.1f), woodMat);
            Block("Ceiling_Records", p, V(-5.1f, WallH + 0.05f, 12f), new Vector3(7f, 0.1f, 10.1f), ceilingMat);
            WallX("Wall_RecordsN", p, 17.05f, -8.7f, -1.6f, wallMat);
            WallX("Wall_RecordsS", p, 6.95f, -8.7f, -1.6f, wallMat);
            WallZ("Wall_RecordsW", p, -8.65f, 7f, 17f, wallMat);

            // --- Lobby x -3..3, z -6..3.9 (behind the shutter)
            Block("Floor_Lobby", p, V(0f, -0.05f, -1.05f), new Vector3(6.2f, 0.1f, 10f), floorMat);
            Block("Ceiling_Lobby", p, V(0f, WallH + 0.05f, -1.05f), new Vector3(6.2f, 0.1f, 10f), ceilingMat);
            WallX("Wall_Shutter", p, 3.9f, -3.1f, 3.1f, wallMat, new Vector3(0f, 3.0f, 2.6f));
            WallZ("Wall_LobbyW", p, -3.05f, -6f, 3.9f, wallMat);
            WallZ("Wall_LobbyE", p, 3.05f, -6f, 3.9f, wallMat);
            WallX("Wall_LobbyS", p, -6.05f, -3.1f, 3.1f, wallMat, new Vector3(0f, 1.1f, 2.2f));

            // --- Lower lift cab x -0.8..0.8, z -6.1..-7.8
            Block("Floor_LowerLift", p, V(0f, -0.05f, -6.95f), new Vector3(1.8f, 0.1f, 1.7f), plateMat, "Metal");
            Block("Ceiling_LowerLift", p, V(0f, 2.45f, -6.95f), new Vector3(1.8f, 0.1f, 1.7f), liftMat);
            Block("Wall_LowerLiftBack", p, V(0f, 1.2f, -7.85f), new Vector3(1.8f, 2.5f, 0.1f), liftMat);
            Block("Wall_LowerLiftL", p, V(-0.85f, 1.2f, -6.95f), new Vector3(0.1f, 2.5f, 1.7f), liftMat);
            Block("Wall_LowerLiftR", p, V(0.85f, 1.2f, -6.95f), new Vector3(0.1f, 2.5f, 1.7f), liftMat);
            Block("Handrail_LowerLift", p, V(0f, 0.95f, -7.75f), new Vector3(1.4f, 0.05f, 0.06f), rustMat, "Metal");
        }

        /// <summary>A wall along z at x, with (center z, width, height) doorways cut into it.</summary>
        internal static void WallZ(string name, Transform p, float x, float z0, float z1, Material m, params Vector3[] holes)
        {
            float cur = z0;
            int i = 0;
            foreach (Vector3 h in holes.OrderBy(h => h.x))
            {
                float a = h.x - h.y * 0.5f, b = h.x + h.y * 0.5f;
                if (a - cur > 0.01f) Block($"{name}_{i++}", p, V(x, WallH * 0.5f, (cur + a) * 0.5f), new Vector3(0.1f, WallH, a - cur), m);
                if (WallH - h.z > 0.01f)
                    Block($"{name}_Top{i++}", p, V(x, (WallH + h.z) * 0.5f, h.x), new Vector3(0.1f, WallH - h.z, h.y), m);
                cur = b;
            }
            if (z1 - cur > 0.01f) Block($"{name}_{i}", p, V(x, WallH * 0.5f, (cur + z1) * 0.5f), new Vector3(0.1f, WallH, z1 - cur), m);
        }

        /// <summary>A wall along x at z, with (center x, width, height) doorways cut into it.</summary>
        internal static void WallX(string name, Transform p, float z, float x0, float x1, Material m, params Vector3[] holes)
        {
            float cur = x0;
            int i = 0;
            foreach (Vector3 h in holes.OrderBy(h => h.x))
            {
                float a = h.x - h.y * 0.5f, b = h.x + h.y * 0.5f;
                if (a - cur > 0.01f) Block($"{name}_{i++}", p, V((cur + a) * 0.5f, WallH * 0.5f, z), new Vector3(a - cur, WallH, 0.1f), m);
                if (WallH - h.z > 0.01f)
                    Block($"{name}_Top{i++}", p, V(h.x, (WallH + h.z) * 0.5f, z), new Vector3(h.y, WallH - h.z, 0.1f), m);
                cur = b;
            }
            if (x1 - cur > 0.01f) Block($"{name}_{i}", p, V((cur + x1) * 0.5f, WallH * 0.5f, z), new Vector3(x1 - cur, WallH, 0.1f), m);
        }

        // ============================================================================
        // Lifts
        // ============================================================================

        internal static Door BuildArrivalLift(Transform level, Transform root)
        {
            // A copy of the level 1 cab, so the ride looks seamless.
            Transform lift = new GameObject("ArrivalLift").transform;
            lift.SetParent(level, false);
            Block("Floor", lift, V(0.8f, -0.05f, 34.9f), new Vector3(1.8f, 0.1f, 1.7f), plateMat, "Metal");
            Block("Ceiling", lift, V(0.8f, 2.45f, 34.9f), new Vector3(1.8f, 0.1f, 1.7f), liftMat);
            Block("Wall_Back", lift, V(0.8f, 1.2f, 35.8f), new Vector3(1.8f, 2.5f, 0.1f), liftMat);
            Block("Wall_L", lift, V(-0.05f, 1.2f, 34.9f), new Vector3(0.1f, 2.5f, 1.7f), liftMat);
            Block("Wall_R", lift, V(1.65f, 1.2f, 34.9f), new Vector3(0.1f, 2.5f, 1.7f), liftMat);
            Block("Handrail", lift, V(0.8f, 0.95f, 35.7f), new Vector3(1.4f, 0.05f, 0.06f), rustMat, "Metal");
            Lamp("Lift_Lamp", lift, V(0.8f, 2.25f, 34.9f), new Color(1f, 0.85f, 0.6f), 1.4f, 3.5f, false, true, false);

            return SlidingDoor("Door_ArrivalLift", root, V(0.8f, 0f, 34.05f), 0f, 1.1f, 2.2f, new Vector3(-1.2f, 0f, 0f),
                DoorLock.Jammed, "The lift won't move.", "Open lift", "Doors/Slide", 1.5f);
        }

        internal static void BuildLiftRide(Transform root, Door upperLift, Door arriveDoor, ObjectiveData objPower, ObjectiveData objEscape)
        {
            // Where the old ending trigger stood, deep in the level 1 cab.
            var go = new GameObject("LiftRide");
            go.layer = 2;
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(0.8f, 1.1f, 35.25f);
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(1.2f, 2f, 0.8f);
            var audio = go.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 0f;

            Transform departAnchor = Node("DepartAnchor", root, new Vector3(0.8f, 0f, 34.05f));
            Transform arriveAnchor = Node("ArriveAnchor", root, V(0.8f, 0f, 34.05f));
            Phase6GameLoopBuilder.Set(go.AddComponent<LiftRide>(), ("requiredObjective", objPower), ("completesObjective", objEscape),
                ("departDoor", upperLift), ("departAnchor", departAnchor), ("arriveDoor", arriveDoor), ("arriveAnchor", arriveAnchor),
                ("checkpointId", "sublevel4_arrival"), ("audioSource", audio),
                ("departClip", SoundBuilder.Load("Events/LiftDepart")), ("travelClip", SoundBuilder.Load("Events/LiftTravel")),
                ("arriveClip", SoundBuilder.Load("Events/LiftArrive")));
            if (upperLift == null) Debug.LogWarning("[Phase 11] Phase6_Content/Door_Lift not found: the lift ride won't close it.");
        }

        internal static Door SlidingDoor(string name, Transform parent, Vector3 position, float yaw, float width, float height,
            Vector3 slideOffset, DoorLock lockMode, string jammedMessage, string prompt, string clip, float openTime)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            AudioSource audio = Audio3D(go, 20f);

            Transform slider = Node("Slider", go.transform, Vector3.zero);
            slider.localPosition = new Vector3(0f, 0f, 0.09f);
            GameObject panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            panel.name = "Panel";
            panel.tag = "Metal";
            panel.transform.SetParent(slider, false);
            panel.transform.localPosition = new Vector3(0f, height * 0.5f, 0f);
            panel.transform.localScale = new Vector3(width + 0.04f, height - 0.02f, 0.06f);
            panel.GetComponent<MeshRenderer>().sharedMaterial = doorMat;

            var obstacle = slider.gameObject.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.center = new Vector3(0f, height * 0.5f, 0f);
            obstacle.size = new Vector3(width, height, 0.3f);
            obstacle.carving = true;
            obstacle.enabled = false;

            var door = go.AddComponent<Door>();
            Phase6GameLoopBuilder.Set(door, ("prompt", prompt), ("panel", slider), ("audioSource", audio), ("blocker", obstacle),
                ("motion", DoorMotion.Sliding), ("slideOffset", slideOffset), ("openTime", openTime), ("lockMode", lockMode),
                ("jammedMessage", jammedMessage), ("enemiesCanOpen", false),
                ("openClip", SoundBuilder.Load(clip)), ("closeClip", SoundBuilder.Load(clip)),
                ("lockedClip", SoundBuilder.Load("Doors/Locked")), ("unlockClip", SoundBuilder.Load("Doors/Unlock")));
            return door;
        }

        internal static Door HingedDoor(string name, Transform parent, Vector3 position, float yaw, DoorLock lockMode,
            string jammedMessage, bool enemiesCanOpen)
        {
            const float width = 1.1f, height = 2.2f;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            AudioSource audio = Audio3D(go, 16f);

            Transform hinge = Node("Hinge", go.transform, Vector3.zero);
            hinge.localPosition = new Vector3(-width * 0.5f, 0f, 0f);
            GameObject panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            panel.name = "Panel";
            panel.tag = "Metal";
            panel.transform.SetParent(hinge, false);
            panel.transform.localPosition = new Vector3(width * 0.5f, height * 0.5f, 0f);
            panel.transform.localScale = new Vector3(width - 0.03f, height - 0.02f, 0.06f);
            panel.GetComponent<MeshRenderer>().sharedMaterial = doorMat;
            foreach (float side in new[] { -1f, 1f })
                Visual(PrimitiveType.Cube, hinge, Vector3.zero, Vector3.zero, new Vector3(0.14f, 0.03f, 0.035f), darkMat)
                    .transform.localPosition = new Vector3(width - 0.12f, 1.02f, 0.05f * side);

            var obstacle = hinge.gameObject.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.center = new Vector3(width * 0.5f, height * 0.5f, 0f);
            obstacle.size = new Vector3(width, height, 0.3f);
            obstacle.carving = true;
            obstacle.enabled = false;

            var door = go.AddComponent<Door>();
            Phase6GameLoopBuilder.Set(door, ("prompt", "Open"), ("panel", hinge), ("audioSource", audio), ("blocker", obstacle),
                ("lockMode", lockMode), ("jammedMessage", jammedMessage), ("enemiesCanOpen", enemiesCanOpen),
                ("openClip", SoundBuilder.Load("Doors/Hinge_Open")), ("closeClip", SoundBuilder.Load("Doors/Hinge_Close")),
                ("lockedClip", SoundBuilder.Load("Doors/Locked")), ("unlockClip", SoundBuilder.Load("Doors/Unlock")),
                ("bashClip", SoundBuilder.Load("Doors/Bash")));
            return door;
        }

        // ============================================================================
        // Rooms
        // ============================================================================

        internal static void BuildSigns(Transform root)
        {
            Transform signs = new GameObject("Signs").transform;
            signs.SetParent(root, false);
            // Hub-facing signs above the doorways (west wall faces +x, east wall faces -x).
            Sign(signs, "SUBLEVEL 4  -  BIOLOGICAL CONTAINMENT", V(0f, 2.62f, 33.98f), 0f, 26, new Color(0.85f, 0.8f, 0.6f));
            Sign(signs, "COLD LAB A", V(-1.48f, 2.45f, 27f), -90f, 30, new Color(0.6f, 0.85f, 1f));
            Sign(signs, "RECORDS", V(-1.48f, 2.45f, 12f), -90f, 30, new Color(0.85f, 0.8f, 0.6f));
            Sign(signs, "STORAGE BAY", V(1.48f, 2.45f, 20f), 90f, 30, new Color(0.85f, 0.8f, 0.6f));
            Sign(signs, "LOWER LIFT  -  SECURITY SHUTTER", V(0f, 2.8f, 4.29f), 180f, 24, new Color(1f, 0.4f, 0.3f));
        }

        /// <summary>A painted wall sign. yaw = the direction the reader looks at it (into the wall).</summary>
        internal static void Sign(Transform parent, string text, Vector3 position, float yaw, int size, Color color)
        {
            // A canvas reads correctly when you look along its +z.
            Text t = WorldText("Sign_" + text.Split(' ')[0], parent, position, Quaternion.Euler(0f, yaw, 0f), 0.004f, size, color);
            t.text = text;
            t.fontStyle = FontStyle.Bold;
        }

        internal static Text WorldText(string name, Transform parent, Vector3 position, Quaternion rotation, float scale, int size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, rotation);
            go.transform.localScale = Vector3.one * scale;
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            ((RectTransform)go.transform).sizeDelta = new Vector2(200f, 100f);
            Text t = Phase6GameLoopBuilder.Label("Text", go.transform, size, TextAnchor.MiddleCenter, color);
            ((RectTransform)t.transform).sizeDelta = new Vector2(200f, 100f);
            return t;
        }

        internal static Light[] BuildColdLab(Transform root, ItemData fuse, NoteData hint)
        {
            Transform lab = new GameObject("ColdLab").transform;
            lab.SetParent(root, false);
            HingedDoor("Door_ColdLab", lab, V(-1.55f, 0f, 27f), -90f, DoorLock.Unlocked, null, true);

            // Four specimen tanks along the west wall. Facing them (looking west), left-to-right is +z.
            float[] zs = { 23.5f, 25.5f, 27.5f, 29.5f };
            for (int i = 0; i < zs.Length; i++)
            {
                bool broken = TankDigits[i] == 9; // Specimen 9 got out
                Transform tank = new GameObject("Tank_" + (i + 1)).transform;
                tank.SetParent(lab, false);
                tank.position = V(-8.6f, 0f, zs[i]);
                Prim(PrimitiveType.Cylinder, tank, new Vector3(0f, 0.15f, 0f), Vector3.zero, new Vector3(1.1f, 0.15f, 1.1f), rustMat, true);
                Prim(PrimitiveType.Cylinder, tank, new Vector3(0f, 2.2f, 0f), Vector3.zero, new Vector3(1.1f, 0.1f, 1.1f), rustMat, false);
                Prim(PrimitiveType.Cylinder, tank, new Vector3(0f, 2.6f, 0f), Vector3.zero, new Vector3(0.12f, 0.3f, 0.12f), pipeMat, false);
                if (!broken)
                {
                    Prim(PrimitiveType.Cylinder, tank, new Vector3(0f, 1.2f, 0f), Vector3.zero, new Vector3(1f, 0.9f, 1f), glassMat, true);
                    // A curled shape floating in the fluid.
                    Prim(PrimitiveType.Capsule, tank, new Vector3(0.05f, 1.15f, 0f), new Vector3(12f, 20f * i, 28f), new Vector3(0.38f, 0.5f, 0.32f), fleshMat, false);
                    Prim(PrimitiveType.Sphere, tank, new Vector3(-0.08f, 1.62f, 0.05f), Vector3.zero, Vector3.one * 0.26f, fleshMat, false);
                }
                else
                {
                    // Shattered: jagged glass stumps, fluid all over the floor.
                    for (int s = 0; s < 7; s++)
                    {
                        float ang = s * Mathf.PI * 2f / 7f;
                        float h = 0.15f + 0.35f * Mathf.Abs(Mathf.Sin(s * 2.3f));
                        Prim(PrimitiveType.Cube, tank, new Vector3(Mathf.Cos(ang) * 0.46f, 0.3f + h * 0.5f, Mathf.Sin(ang) * 0.46f),
                            new Vector3(0f, -ang * Mathf.Rad2Deg, 8f * Mathf.Sin(s)), new Vector3(0.02f, h, 0.36f), glassMat, false);
                    }
                    Prim(PrimitiveType.Cylinder, lab, V(-7.4f, 0.005f, zs[i]), Vector3.zero, new Vector3(2.4f, 0.004f, 1.8f), glassMat, false).name = "Spill";
                }
                Light glow = Lamp("TankLight", tank, tank.position + new Vector3(0f, 1.3f, 0f), new Color(0.35f, 1f, 0.85f),
                    broken ? 0.35f : 0.9f, 2.6f, false, broken, false);
                glow.name = "TankLight";

                // Number plate on the floor-standing frame in front of the tank, readable from the room.
                Transform plate = new GameObject("Plate").transform;
                plate.SetParent(tank, false);
                plate.position = V(-7.95f, 2.35f, zs[i]);
                plate.rotation = Quaternion.Euler(0f, -90f, 0f);
                Visual(PrimitiveType.Cube, plate, Vector3.zero, Vector3.zero, new Vector3(0.46f, 0.42f, 0.02f), paintMat).transform.localPosition = new Vector3(0f, 0f, 0.02f);
                Text digit = WorldText("Digit", plate, plate.position, Quaternion.Euler(0f, -90f, 0f), 0.0035f, 100, new Color(0.95f, 0.92f, 0.8f));
                digit.text = TankDigits[i].ToString();
                digit.fontStyle = FontStyle.Bold;
                Text label = WorldText("Label", plate, plate.position + Vector3.down * 0.27f, Quaternion.Euler(0f, -90f, 0f), 0.0025f, 22, new Color(0.6f, 0.85f, 1f));
                label.text = broken ? "SPECIMEN  -  BREACH" : "SPECIMEN";
                Block("PlatePost", tank, V(-7.95f, 1.07f, zs[i]), new Vector3(0.05f, 2.15f, 0.05f), rustMat, "Metal");
            }

            // Workbench by the north wall: fuse A, the combination hint.
            Block("Workbench", lab, V(-4.5f, 0.45f, 31.3f), new Vector3(2.2f, 0.9f, 0.8f), rustMat, "Metal");
            Block("Cabinet_Lab", lab, V(-2.4f, 1f, 31.5f), new Vector3(0.9f, 2f, 0.6f), paintMat, "Metal");
            Block("Gurney", lab, V(-4.2f, 0.7f, 24.2f), new Vector3(0.8f, 0.08f, 2f), rustMat, "Metal");
            Visual(PrimitiveType.Cube, lab, V(-4.2f, 0.78f, 24.4f), new Vector3(0f, 4f, 0f), new Vector3(0.7f, 0.08f, 1.5f), paperMat);
            FusePickup("Fuse_A", lab, V(-4.95f, 0.9f, 31.2f), fuse);
            NoteFlat("Note_Combination", lab, V(-3.95f, 0.905f, 31.15f), 12f, hint);

            Light a = Lamp("Light_LabA", lab, V(-4f, 2.75f, 24.5f), new Color(0.6f, 0.8f, 1f), 1.5f, 7f, true, false, true);
            Light b = Lamp("Light_LabB", lab, V(-4f, 2.75f, 29.5f), new Color(0.6f, 0.8f, 1f), 1.3f, 7f, false, true, true);

            var crawler = Monster("Crawler", lab, V(-5.5f, 0f, 26.2f), 120f, true);
            crawler.name = "Crawler_ColdLab";
            return new[] { a, b };
        }

        internal static void BuildStorage(Transform root, ItemData fuse)
        {
            Transform storage = new GameObject("Storage").transform;
            storage.SetParent(root, false);
            HingedDoor("Door_Storage", storage, V(1.55f, 0f, 20f), 90f, DoorLock.Unlocked, null, true);

            // Three rows of shelving with aisles between, and a loop around the ends for patrols.
            foreach (float z in new[] { 18f, 22f, 26f })
            {
                Transform shelf = new GameObject("Shelf_" + z).transform;
                shelf.SetParent(storage, false);
                foreach (float x in new[] { 3.25f, 6.3f, 9.35f })
                    foreach (float dz in new[] { -0.27f, 0.27f })
                        Block("Upright", shelf, V(x, 1.2f, z + dz), new Vector3(0.05f, 2.4f, 0.05f), rustMat, "Metal");
                foreach (float y in new[] { 0.4f, 1.2f, 2.0f })
                    Block("Board_" + y, shelf, V(6.3f, y, z), new Vector3(6.2f, 0.05f, 0.6f), rustMat, "Metal");
                // Boxes on the shelves (some gaps to see through).
                for (int i = 0; i < 9; i++)
                {
                    float x = 3.6f + i * 0.68f;
                    float y = i % 3 == 0 ? 0.425f : i % 3 == 1 ? 1.225f : 2.025f;
                    if ((i + (int)z) % 4 == 0) continue;
                    float s = 0.3f + 0.12f * Mathf.Abs(Mathf.Sin(i * 1.7f + z));
                    Block("Box", shelf, V(x, y + s * 0.5f, z + 0.05f * Mathf.Sin(i)), new Vector3(s * 1.2f, s, s), woodMat);
                }
            }
            Block("Crate_Big", storage, V(9.8f, 0.5f, 29.2f), new Vector3(1f, 1f, 1f), woodMat);
            Block("Crate_Small", storage, V(9.9f, 1.25f, 29.3f), new Vector3(0.5f, 0.5f, 0.5f), woodMat);
            Block("Pallet", storage, V(2.4f, 0.07f, 28.8f), new Vector3(1.2f, 0.14f, 1f), woodMat);

            // Fuse B: far end of the back shelf, the darkest corner.
            FusePickup("Fuse_B", storage, V(9.05f, 1.225f, 26.0f), fuse);

            Lamp("Light_Storage", storage, V(6f, 2.7f, 20f), new Color(1f, 0.82f, 0.55f), 0.8f, 6f, false, true, true);

            // A Stalker walks the loop.
            Transform patrol = new GameObject("StalkerPatrol").transform;
            patrol.SetParent(storage, false);
            var points = new List<Object>();
            Vector3[] spots = { V(2.4f, 0f, 28.5f), V(10f, 0f, 28.5f), V(10f, 0f, 17f), V(2.4f, 0f, 17f) };
            for (int i = 0; i < spots.Length; i++) points.Add(Node("P" + i, patrol, spots[i]));
            GameObject stalker = Monster("Stalker", storage, V(6f, 0f, 24f), 90f, false);
            stalker.name = "Stalker_Storage";
            Phase6GameLoopBuilder.SetArray(stalker.GetComponent<EnemyBrain>(), "patrolPoints", points.ToArray());
        }

        internal static Door BuildRecords(Transform root, ItemData fuse)
        {
            Transform records = new GameObject("Records").transform;
            records.SetParent(root, false);
            Door door = HingedDoor("Door_Records", records, V(-1.55f, 0f, 12f), -90f, DoorLock.Jammed,
                "Locked. The dial lock beside the door has four digits.", false);

            Block("Desk", records, V(-5f, 0.4f, 15.9f), new Vector3(2f, 0.8f, 0.8f), woodMat);
            for (int i = 0; i < 6; i++)
                Block("Filing_" + i, records, V(-8.2f, 0.75f, 8.4f + i * 1.15f), new Vector3(0.6f, 1.5f, 0.9f), paintMat, "Metal");
            Block("Shelf_Records", records, V(-3f, 1f, 7.35f), new Vector3(2.2f, 2f, 0.5f), woodMat);
            // Paper everywhere.
            for (int i = 0; i < 9; i++)
                Visual(PrimitiveType.Cube, records, V(-6.5f + (i * 1.37f) % 4.5f, 0.003f, 8.5f + (i * 2.3f) % 7f),
                    new Vector3(0f, i * 47f, 0f), new Vector3(0.21f, 0.004f, 0.297f), paperMat);

            FusePickup("Fuse_C", records, V(-5.4f, 0.8f, 15.85f), fuse);
            var report = AssetDatabase.LoadAssetAtPath<NoteData>(NotesDir + "/Note_L2_Records.asset");
            NoteFlat("Note_Report", records, V(-4.55f, 0.805f, 15.8f), -8f, report);
            Lamp("Light_Records", records, V(-5f, 2.7f, 12f), new Color(1f, 0.78f, 0.5f), 1.1f, 6.5f, true, false, true);

            // Something has been waiting in here, in the dark between the cabinets.
            GameObject stalker = Monster("Stalker", records, V(-7.2f, 0f, 10.2f), 60f, false);
            stalker.name = "Stalker_Records";
            Phase6GameLoopBuilder.Set(stalker.GetComponent<EnemyBrain>(), ("wanders", false));
            return door;
        }

        internal static void BuildDialLock(Transform root, Door door)
        {
            // On the hub side of the records wall, right of the door. Facing it (looking west), +z is right.
            var go = new GameObject("DialLock_Records");
            go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(V(-1.5f, 0f, 13.25f), Quaternion.Euler(0f, -90f, 0f));
            Visual(PrimitiveType.Cube, go.transform, Vector3.zero, Vector3.zero, new Vector3(0.8f, 0.5f, 0.03f), paintMat)
                .transform.localPosition = new Vector3(0f, 1.38f, -0.01f);
            AudioSource audio = Audio3D(go, 10f);

            var labels = new List<Object>();
            var dialLock = go.AddComponent<DialLock>();
            for (int i = 0; i < TankDigits.Length; i++)
            {
                float x = -0.27f + i * 0.18f;
                var knobGo = new GameObject("Dial_" + (i + 1));
                knobGo.transform.SetParent(go.transform, false);
                knobGo.transform.localPosition = new Vector3(x, 1.3f, -0.05f);
                var col = knobGo.AddComponent<BoxCollider>();
                col.size = new Vector3(0.14f, 0.14f, 0.08f);
                Transform knob = Node("Knob", knobGo.transform, Vector3.zero);
                knob.localPosition = Vector3.zero;
                Visual(PrimitiveType.Cylinder, knob, Vector3.zero, new Vector3(90f, 0f, 0f), new Vector3(0.1f, 0.025f, 0.1f), darkMat);
                Visual(PrimitiveType.Cube, knob, Vector3.zero, Vector3.zero, new Vector3(0.012f, 0.035f, 0.01f), amberGlow)
                    .transform.localPosition = new Vector3(0f, 0.032f, -0.03f);
                Phase6GameLoopBuilder.Set(knobGo.AddComponent<DialKnob>(), ("dialLock", dialLock), ("index", i), ("knob", knob),
                    ("prompt", "Turn dial " + (i + 1)));

                Text digit = WorldText("Digit_" + (i + 1), go.transform, Vector3.zero, Quaternion.identity, 0.0022f, 60, new Color(0.85f, 0.85f, 0.75f));
                digit.transform.parent.localPosition = new Vector3(x, 1.48f, -0.03f);
                digit.transform.parent.localRotation = Quaternion.identity;
                digit.text = "0";
                labels.Add(digit);
            }
            Text header = WorldText("Header", go.transform, Vector3.zero, Quaternion.identity, 0.0018f, 26, new Color(1f, 0.75f, 0.4f));
            header.transform.parent.localPosition = new Vector3(0f, 1.59f, -0.03f);
            header.transform.parent.localRotation = Quaternion.identity;
            header.text = "RECORDS ACCESS";

            Phase6GameLoopBuilder.Set(dialLock, ("code", string.Concat(TankDigits)), ("door", door), ("audioSource", audio),
                ("clickClip", SoundBuilder.Load("Puzzle/DialClick")), ("solvedClip", SoundBuilder.Load("Puzzle/DialOpen")));
            Phase6GameLoopBuilder.SetArray(dialLock, "digitLabels", labels.ToArray());
        }

        internal static Light[] BuildHubLights(Transform root, out GameObject[] emergency)
        {
            Transform hub = new GameObject("HubLights").transform;
            hub.SetParent(root, false);
            var power = new List<Light>();
            foreach (float z in new[] { 30f, 23f, 16f, 8.5f })
            {
                Light l = Lamp("Light_Hub_" + z, hub, V(0f, 2.75f, z), new Color(1f, 0.88f, 0.7f), 1.5f, 7.5f, z == 16f, z == 23f, true);
                l.gameObject.SetActive(false); // the fuse box switches them on
                power.Add(l);
            }
            var red = new List<GameObject>();
            foreach (float z in new[] { 31.5f, 19.5f, 7f })
            {
                Light l = Lamp("Light_Emergency_" + z, hub, V(1.4f, 2.6f, z), new Color(1f, 0.08f, 0.04f), 0.9f, 6f, false, true, false);
                Visual(PrimitiveType.Cube, l.transform, Vector3.zero, Vector3.zero, new Vector3(0.12f, 0.08f, 0.2f), redGlow);
                red.Add(l.gameObject);
            }
            emergency = red.ToArray();
            return power.ToArray();
        }

        internal static FuseBox BuildFuseBox(Transform root, ItemData[] fuses, Light[] powerLights, GameObject[] emergency, ObjectiveData objective)
        {
            // East hub wall, facing west into the corridor (local +x = the player's right).
            var go = new GameObject("FuseBox");
            go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(V(1.5f, 0f, 11f), Quaternion.Euler(0f, 90f, 0f));
            Visual(PrimitiveType.Cube, go.transform, Vector3.zero, Vector3.zero, new Vector3(0.62f, 0.82f, 0.12f), paintMat)
                .transform.localPosition = new Vector3(0f, 1.35f, -0.06f);
            Visual(PrimitiveType.Cube, go.transform, Vector3.zero, Vector3.zero, new Vector3(0.5f, 0.3f, 0.02f), darkMat)
                .transform.localPosition = new Vector3(0f, 1.33f, -0.125f);
            Visual(PrimitiveType.Cylinder, go.transform, Vector3.zero, Vector3.zero, new Vector3(0.06f, 0.9f, 0.06f), pipeMat)
                .transform.localPosition = new Vector3(0.2f, 2.2f, -0.05f);
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.35f, -0.08f);
            col.size = new Vector3(0.62f, 0.82f, 0.16f);
            AudioSource audio = Audio3D(go, 25f);

            var slots = new List<Object>();
            for (int i = 0; i < fuses.Length; i++)
            {
                Transform slot = Node("Slot_" + (i + 1), go.transform, Vector3.zero);
                slot.localPosition = new Vector3(-0.15f + i * 0.15f, 1.33f, -0.15f);
                FuseModel(slot);
                slots.Add(slot.gameObject);
            }
            Text label = WorldText("Label", go.transform, Vector3.zero, Quaternion.identity, 0.002f, 26, new Color(1f, 0.75f, 0.4f));
            label.transform.parent.localPosition = new Vector3(0f, 1.66f, -0.125f);
            label.transform.parent.localRotation = Quaternion.identity;
            label.text = "MAIN FUSES  A - B - C";

            GameObject offLamp = Visual(PrimitiveType.Cube, go.transform, Vector3.zero, Vector3.zero, new Vector3(0.05f, 0.05f, 0.02f), redGlow);
            offLamp.transform.localPosition = new Vector3(0.22f, 1.12f, -0.125f);
            GameObject onLamp = Visual(PrimitiveType.Cube, go.transform, Vector3.zero, Vector3.zero, new Vector3(0.05f, 0.05f, 0.02f), greenGlow);
            onLamp.transform.localPosition = new Vector3(0.22f, 1.12f, -0.125f);

            var hum = new GameObject("PowerHum");
            hum.transform.SetParent(go.transform, false);
            hum.transform.localPosition = new Vector3(0f, 1.4f, 0f);
            AudioSource humSource = Audio3D(hum, 9f);
            humSource.clip = SoundBuilder.Load("Ambience/GeneratorHum");
            humSource.loop = true;
            humSource.playOnAwake = true;
            humSource.volume = 0.35f;

            var enable = new List<Object> { onLamp, hum };
            enable.AddRange(powerLights.Select(l => (Object)l.gameObject));
            var disable = new List<Object> { offLamp };
            disable.AddRange(emergency);

            var box = go.AddComponent<FuseBox>();
            Phase6GameLoopBuilder.Set(box, ("audioSource", audio), ("insertClip", SoundBuilder.Load("Puzzle/FuseInsert")),
                ("poweredClip", SoundBuilder.Load("Puzzle/PowerUp")), ("missingClip", SoundBuilder.Load("Puzzle/Missing")));
            Phase6GameLoopBuilder.SetArray(box, "fuses", fuses);
            Phase6GameLoopBuilder.SetArray(box, "slotModels", slots.ToArray());
            Phase6GameLoopBuilder.SetArray(box, "enableWhenPowered", enable.ToArray());
            Phase6GameLoopBuilder.SetArray(box, "disableWhenPowered", disable.ToArray());
            onLamp.SetActive(false);
            hum.SetActive(false);

            // Powering up: objective done, a scare, and two Crawlers come out of hiding.
            UnityEvent ev = Phase6GameLoopBuilder.GetEvent(box, "onPowered");
            var completer = new GameObject("Completer").AddComponent<ObjectiveCompleter>();
            completer.transform.SetParent(go.transform, false);
            Phase6GameLoopBuilder.Set(completer, ("objective", objective));
            UnityEventTools.AddPersistentListener(ev, completer.Complete);

            ScareEvent scare = PowerScare(root, powerLights);
            UnityEventTools.AddPersistentListener(ev, scare.Play);
            Transform ambush = new GameObject("PowerAmbush").transform;
            ambush.SetParent(root, false);
            foreach (Vector3 p in new[] { V(0.4f, 0f, 28.5f), V(-0.4f, 0f, 17.5f) })
            {
                GameObject c = Monster("Crawler", ambush, p, 180f, true);
                c.SetActive(false);
                UnityEventTools.AddBoolPersistentListener(ev, c.SetActive, true);
            }
            return box;
        }

        internal static ScareEvent PowerScare(Transform root, Light[] lights)
        {
            var go = new GameObject("Scare_PowerOn");
            go.layer = 2;
            go.transform.SetParent(root, false);
            go.transform.position = V(0f, -10f, 0f); // trigger unused (Manual)
            go.AddComponent<BoxCollider>().isTrigger = true;
            var sting = go.AddComponent<AudioSource>();
            sting.playOnAwake = false;
            sting.spatialBlend = 0f;
            Transform point = Node("NoisePoint", go.transform, Vector3.zero);
            point.position = V(0f, 1f, 22f);
            var scare = go.AddComponent<ScareEvent>();
            Phase6GameLoopBuilder.Set(scare, ("trigger", ScareTrigger.Manual), ("delay", 1.6f), ("sting", SoundBuilder.Load("Scares/Sting_2")),
                ("stingSource", sting), ("worldClip", SoundBuilder.Load("Scares/Bang")), ("worldClipPoint", point),
                ("flickerTime", 2f), ("showTime", 0f), ("fear", 22f), ("cameraShake", 0.3f), ("noiseRadius", 35f));
            Phase6GameLoopBuilder.SetArray(scare, "flickerLights", lights);
            return scare;
        }

        internal static Door BuildShutterAndLobby(Transform root, ObjectiveData objBreakers, ObjectiveData objExit, out GameObject brute)
        {
            Transform lobby = new GameObject("Lobby").transform;
            lobby.SetParent(root, false);

            // The security shutter: 3 m wide, rises into a housing.
            Door shutter = SlidingDoor("Door_Shutter", lobby, V(0f, 0f, 3.93f), 0f, 3f, 2.6f, new Vector3(0f, 2.45f, 0f),
                DoorLock.Jammed, "A security shutter. The interlock beside it controls it.", "Raise shutter", "Doors/Shutter", 2.8f);
            Transform panel = shutter.transform.Find("Slider/Panel");
            if (panel != null)
            {
                panel.GetComponent<MeshRenderer>().sharedMaterial = liftMat;
                panel.localScale = new Vector3(3.02f, 2.58f, 0.08f);
            }
            Block("Shutter_Housing", lobby, V(0f, 2.8f, 4.12f), new Vector3(3.2f, 0.4f, 0.3f), paintMat, "Metal");
            foreach (float x in new[] { -1.45f, 1.45f }) // warning lamps at both ends of the housing
                Visual(PrimitiveType.Cube, lobby, V(x, 2.8f, 4.28f), Vector3.zero, new Vector3(0.12f, 0.12f, 0.02f), amberGlow);

            // Lobby props and the lower lift.
            Block("Crate_Lobby_1", lobby, V(-2.4f, 0.4f, -4.9f), new Vector3(0.8f, 0.8f, 0.8f), woodMat);
            Block("Crate_Lobby_2", lobby, V(2.3f, 0.35f, 1.8f), new Vector3(0.7f, 0.7f, 0.9f), woodMat);
            Block("Barrier", lobby, V(-1.8f, 0.5f, 0.5f), new Vector3(1.4f, 1f, 0.1f), paintMat, "Metal");
            Lamp("Light_Lobby", lobby, V(0f, 2.7f, -1f), new Color(0.75f, 1f, 0.6f), 1.2f, 7f, true, true, true);
            Lamp("Light_LowerLift", lobby, V(0f, 2.25f, -6.95f), new Color(1f, 0.85f, 0.6f), 1.2f, 3.5f, false, false, false);

            Door lower = SlidingDoor("Door_LowerLift", lobby, V(0f, 0f, -6.05f), 180f, 1.1f, 2.2f, new Vector3(-1.2f, 0f, 0f),
                DoorLock.Unlocked, null, "Open lift", "Doors/Slide", 1.5f);

            var endGo = new GameObject("EndingTrigger_LowerLift");
            endGo.layer = 2;
            endGo.transform.SetParent(lobby, false);
            endGo.transform.position = V(0f, 1.1f, -7.2f);
            var endBox = endGo.AddComponent<BoxCollider>();
            endBox.isTrigger = true;
            endBox.size = new Vector3(1.2f, 2f, 0.8f);
            var endAudio = endGo.AddComponent<AudioSource>();
            endAudio.playOnAwake = false;
            endAudio.spatialBlend = 0f;
            Phase6GameLoopBuilder.Set(endGo.AddComponent<EndingTrigger>(), ("requiredObjective", objBreakers), ("finalObjective", objExit),
                ("liftDoor", lower), ("audioSource", endAudio), ("departClip", SoundBuilder.Load("Events/LiftDepart")));

            // Waiting on the other side of the shutter: woken by the interlock.
            brute = Monster("Brute", lobby, V(0f, 0f, -3.6f), 0f, false);
            brute.name = "Brute_Lobby";
            brute.SetActive(false);
            return shutter;
        }

        internal static void BuildBreakers(Transform root, FuseBox power, Door shutter, ObjectiveData objective, GameObject brute)
        {
            // West hub wall just before the shutter, facing east (local +x = +z = the player's right).
            var go = new GameObject("BreakerPanel");
            go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(V(-1.5f, 0f, 6.6f), Quaternion.Euler(0f, -90f, 0f));
            Visual(PrimitiveType.Cube, go.transform, Vector3.zero, Vector3.zero, new Vector3(1.15f, 0.75f, 0.06f), paintMat)
                .transform.localPosition = new Vector3(0f, 1.38f, -0.02f);
            AudioSource audio = Audio3D(go, 14f);
            var panel = go.AddComponent<BreakerPanel>();

            var lamps = new List<Object>();
            var levers = new List<Object>();
            for (int i = 0; i < 5; i++)
            {
                float x = -0.4f + i * 0.2f;
                var sw = new GameObject("Breaker_" + (i + 1));
                sw.transform.SetParent(go.transform, false);
                sw.transform.localPosition = new Vector3(x, 1.3f, -0.08f);
                var col = sw.AddComponent<BoxCollider>();
                col.size = new Vector3(0.16f, 0.32f, 0.1f);
                Visual(PrimitiveType.Cube, sw.transform, Vector3.zero, Vector3.zero, new Vector3(0.11f, 0.16f, 0.04f), darkMat)
                    .transform.localPosition = new Vector3(0f, 0f, 0.03f);
                Transform lever = Node("Lever", sw.transform, Vector3.zero);
                lever.localPosition = new Vector3(0f, 0f, 0f);
                Visual(PrimitiveType.Cube, lever, Vector3.zero, Vector3.zero, new Vector3(0.035f, 0.035f, 0.12f), rustMat)
                    .transform.localPosition = new Vector3(0f, 0f, -0.05f);
                Phase6GameLoopBuilder.Set(sw.AddComponent<BreakerSwitch>(), ("panel", panel), ("index", i));
                levers.Add(lever);

                GameObject lamp = Visual(PrimitiveType.Cube, go.transform, Vector3.zero, Vector3.zero, new Vector3(0.07f, 0.07f, 0.02f), deadLamp);
                lamp.name = "Lamp_" + (i + 1);
                lamp.transform.localPosition = new Vector3(x, 1.58f, -0.06f);
                lamps.Add(lamp.GetComponent<Renderer>());

                Text n = WorldText("Num_" + (i + 1), go.transform, Vector3.zero, Quaternion.identity, 0.0018f, 30, new Color(0.85f, 0.85f, 0.75f));
                n.transform.parent.localPosition = new Vector3(x, 1.08f, -0.06f);
                n.transform.parent.localRotation = Quaternion.identity;
                n.text = (i + 1).ToString();
            }
            Text header = WorldText("Header", go.transform, Vector3.zero, Quaternion.identity, 0.002f, 24, new Color(1f, 0.75f, 0.4f));
            header.transform.parent.localPosition = new Vector3(0f, 1.69f, -0.06f);
            header.transform.parent.localRotation = Quaternion.identity;
            header.text = "SHUTTER INTERLOCK - ALL GREEN TO RELEASE";

            Phase6GameLoopBuilder.Set(panel, ("lampOn", greenGlow), ("lampOff", redGlow), ("lampDark", deadLamp), ("power", power),
                ("shutter", shutter), ("audioSource", audio), ("flipClip", SoundBuilder.Load("Puzzle/BreakerFlip")),
                ("solvedClip", SoundBuilder.Load("Puzzle/Solved")), ("deadClip", SoundBuilder.Load("Puzzle/Missing")));
            Phase6GameLoopBuilder.SetArray(panel, "lamps", lamps.ToArray());
            Phase6GameLoopBuilder.SetArray(panel, "levers", levers.ToArray());
            var so = new SerializedObject(panel);
            SerializedProperty scramble = so.FindProperty("scramble");
            int[] start = { 0, 2, 4 }; // starts as red-green-red-green-red; three flips solve it
            scramble.arraySize = start.Length;
            for (int i = 0; i < start.Length; i++) scramble.GetArrayElementAtIndex(i).intValue = start[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            UnityEvent ev = Phase6GameLoopBuilder.GetEvent(panel, "onSolved");
            var completer = new GameObject("Completer").AddComponent<ObjectiveCompleter>();
            completer.transform.SetParent(go.transform, false);
            Phase6GameLoopBuilder.Set(completer, ("objective", objective));
            UnityEventTools.AddPersistentListener(ev, completer.Complete);
            if (brute != null) UnityEventTools.AddBoolPersistentListener(ev, brute.SetActive, true);
        }

        internal static void BuildScares(Transform root, Light[] labLights)
        {
            // Stepping into the cold lab: a bang from the broken tank, the lights stutter, the Crawler hears you.
            var go = new GameObject("Scare_ColdLab");
            go.layer = 2;
            go.transform.SetParent(root, false);
            go.transform.position = V(-2.7f, 1.2f, 27f);
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(1.4f, 2.4f, 2.4f);
            var sting = go.AddComponent<AudioSource>();
            sting.playOnAwake = false;
            sting.spatialBlend = 0f;
            Transform point = Node("NoisePoint", go.transform, Vector3.zero);
            point.position = V(-8.4f, 1f, 27.5f);
            var scare = go.AddComponent<ScareEvent>();
            Phase6GameLoopBuilder.Set(scare, ("trigger", ScareTrigger.OnEnter), ("delay", 0.4f), ("sting", SoundBuilder.Load("Scares/Sting_1")),
                ("stingSource", sting), ("worldClip", SoundBuilder.Load("Scares/Bang")), ("worldClipPoint", point),
                ("flickerTime", 1.4f), ("showTime", 0f), ("fear", 18f), ("cameraShake", 0.25f), ("noiseRadius", 12f));
            Phase6GameLoopBuilder.SetArray(scare, "flickerLights", labLights);
        }

        internal static void BuildPickups(Transform root)
        {
            Transform items = new GameObject("Pickups").transform;
            items.SetParent(root, false);
            Place("Ammo_Pistol", items, V(-1.1f, 0.02f, 32.6f), 20f);
            Place("Ammo_Shells", items, V(-3.4f, 0.9f, 31.4f), -15f);
            Place("Medkit", items, V(-2.4f, 0.02f, 30.8f), 0f);
            Place("Ammo_Smg", items, V(4.1f, 0.02f, 21.3f), 30f);
            Place("Ammo_Magnum", items, V(5.1f, 0.425f, 18.0f), -40f);
            Place("BatteryPickup", items, V(8.2f, 0.02f, 29.4f), 10f);
            Place("Ammo_Flares", items, V(2.2f, 0.16f, 28.8f), 0f);
            Place("Ammo_Magnum", items, V(-7.4f, 0.02f, 12.4f), 15f);
            Place("Medkit", items, V(-2.3f, 0.02f, 8.2f), 0f);
            Place("Ammo_Shells", items, V(1.1f, 0.02f, 9.5f), 60f);
            Place("Ammo_Shells", items, V(2.5f, 0.72f, 1.8f), 10f);
            Place("Ammo_Magnum", items, V(-2.5f, 0.02f, 2.6f), 0f);
            Place("Ammo_Flares", items, V(-2.4f, 0.82f, -4.9f), 30f);
            Place("Medkit", items, V(2.5f, 0.02f, -5.4f), 0f);
        }

        internal static void BuildCheckpoints(Transform root)
        {
            Transform cps = new GameObject("Checkpoints").transform;
            cps.SetParent(root, false);
            AddCheckpoint(cps, "sublevel4_records", V(-2.3f, 0f, 12f), -90f, new Vector3(1f, 2.4f, 1.1f));
            AddCheckpoint(cps, "sublevel4_interlock", V(0f, 0f, 9.4f), 180f, new Vector3(3f, 2.4f, 0.6f));
        }

        internal static void AddCheckpoint(Transform parent, string id, Vector3 position, float yaw, Vector3 size)
        {
            var go = new GameObject("Checkpoint_" + id);
            go.layer = 2;
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0f, size.y * 0.5f, 0f);
            box.size = size;
            Phase6GameLoopBuilder.Set(go.AddComponent<Checkpoint>(), ("checkpointId", id));
        }

        internal static void BuildAmbience(Transform root)
        {
            Transform zones = new GameObject("Ambience").transform;
            zones.SetParent(root, false);
            var mixer = Object.FindAnyObjectByType<AmbienceMixer>();
            AudioClip[] creaks = Enumerable.Range(1, 4).Select(i => SoundBuilder.Load("Ambience/Creak_" + i)).Where(c => c != null).ToArray();
            Zone("Zone_Hub", zones, V(0f, 1.5f, 19f), new Vector3(3.1f, 3f, 30f), "Ambience/LowDrone", 0.35f, mixer, 0.6f, creaks);
            Zone("Zone_ColdLab", zones, V(-5.6f, 1.5f, 27f), new Vector3(7.9f, 3f, 9.9f), "Ambience/Drips", 0.5f, mixer, 0.5f, null);
            Zone("Zone_Storage", zones, V(6.1f, 1.5f, 23f), new Vector3(8.9f, 3f, 13.9f), "Ambience/VentWind", 0.45f, mixer, 0.4f, creaks);
            Zone("Zone_Records", zones, V(-5.1f, 1.5f, 12f), new Vector3(6.9f, 3f, 9.9f), "Ambience/LampBuzz", 0.3f, mixer, 0.6f, null);
            Zone("Zone_Lobby", zones, V(0f, 1.5f, -1.5f), new Vector3(6f, 3f, 11f), "Ambience/LowDrone", 0.5f, mixer, 0.4f, creaks);
        }

        internal static void Zone(string name, Transform parent, Vector3 center, Vector3 size, string loop, float volume,
            AmbienceMixer mixer, float duck, AudioClip[] oneShots)
        {
            var go = new GameObject(name);
            go.layer = 2;
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = size;
            var source = go.AddComponent<AudioSource>();
            source.clip = SoundBuilder.Load(loop);
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.volume = 0f;
            var zone = go.AddComponent<AmbientAudioZone>();
            Phase6GameLoopBuilder.Set(zone, ("loopSource", source), ("loopVolume", volume), ("baseAmbience", mixer), ("baseDuck", duck));
            if (oneShots != null && oneShots.Length > 0) Phase6GameLoopBuilder.SetArray(zone, "oneShots", oneShots);
        }

        internal static void BuildNavMesh(Transform root)
        {
            var go = new GameObject("NavMesh_Sublevel4");
            go.transform.SetParent(root, false);
            go.transform.position = V(0.5f, 1.4f, 13.5f);
            Phase6GameLoopBuilder.Set(go.AddComponent<RuntimeNavMesh>(), ("size", new Vector3(22f, 3.6f, 46f)));
        }

        // ============================================================================
        // Pieces
        // ============================================================================

        internal static GameObject Monster(string type, Transform parent, Vector3 position, float yaw, bool wanders)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MonstersDir + "/" + type + ".prefab");
            if (prefab == null) { Debug.LogWarning($"[Phase 11] {type} prefab missing; run Phase 9."); return new GameObject(type + "_Missing"); }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            var brain = go.GetComponent<EnemyBrain>();
            if (brain != null) Phase6GameLoopBuilder.Set(brain, ("wanders", wanders));
            return go;
        }

        internal static void Place(string prefabName, Transform parent, Vector3 position, float yaw)
        {
            string path = prefabName == "BatteryPickup" ? Root + "/Prefabs/BatteryPickup.prefab" : PickupsDir + "/" + prefabName + ".prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) { Debug.LogWarning("[Phase 11] Missing prefab " + path); return; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        }

        internal static void FusePickup(string name, Transform parent, Vector3 position, ItemData item)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, 90f)); // lying on its side
            Transform model = Node("Model", go.transform, Vector3.zero);
            model.localPosition = new Vector3(0.035f, 0f, 0f);
            FuseModel(model);
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0.035f, 0f, 0f);
            col.size = new Vector3(0.12f, 0.2f, 0.12f);
            var glow = new GameObject("Glow").AddComponent<Light>();
            glow.transform.SetParent(go.transform, false);
            glow.transform.position = position + Vector3.up * 0.15f;
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.65f, 0.25f);
            glow.intensity = 0.4f;
            glow.range = 1f;
            glow.shadows = LightShadows.None;
            Phase6GameLoopBuilder.Set(go.AddComponent<ItemPickup>(), ("item", item), ("pickupClip", SoundBuilder.Load("Items/Keycard")));
        }

        /// <summary>A ceramic cartridge fuse with brass end caps, standing upright on its parent.</summary>
        internal static void FuseModel(Transform parent)
        {
            Visual(PrimitiveType.Cylinder, parent, Vector3.zero, Vector3.zero, new Vector3(0.045f, 0.06f, 0.045f), fuseMat);
            foreach (float y in new[] { -0.065f, 0.065f })
                Visual(PrimitiveType.Cylinder, parent, new Vector3(0f, y, 0f), Vector3.zero, new Vector3(0.05f, 0.012f, 0.05f), amberGlow);
        }

        internal static void NoteFlat(string name, Transform parent, Vector3 position, float yaw, NoteData note)
        {
            if (note == null) return;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            Visual(PrimitiveType.Cube, go.transform, Vector3.zero, Vector3.zero, new Vector3(0.21f, 0.004f, 0.297f), paperMat);
            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(0.25f, 0.05f, 0.33f);
            Phase6GameLoopBuilder.Set(go.AddComponent<NotePickup>(), ("note", note), ("pickupClip", SoundBuilder.Load("Items/Paper")));
        }

        internal static Light Lamp(string name, Transform parent, Vector3 position, Color color, float intensity, float range,
            bool shadows, bool flicker, bool fixture)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(parent, false);
            light.transform.position = position;
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            if (flicker) light.gameObject.AddComponent<LightFlicker>();
            if (fixture)
            {
                Transform f = Node("Fixture", light.transform, Vector3.zero);
                f.localPosition = Vector3.zero;
                NoShadow(Visual(PrimitiveType.Cylinder, f, new Vector3(0f, 0.07f, 0f), Vector3.zero, new Vector3(0.3f, 0.025f, 0.3f), paintMat));
                GameObject bulb = NoShadow(Visual(PrimitiveType.Sphere, f, Vector3.zero, Vector3.zero, Vector3.one * 0.085f, bulbMat));
                bulb.name = "Bulb";
                bulb.AddComponent<EmissiveSync>().SetSource(light);
                float drop = WallH - position.y - 0.09f;
                if (drop > 0.05f)
                    NoShadow(Visual(PrimitiveType.Cylinder, f, new Vector3(0f, 0.09f + drop * 0.5f, 0f), Vector3.zero,
                        new Vector3(0.012f, drop * 0.5f, 0.012f), paintMat));
            }
            return light;
        }

        internal static GameObject NoShadow(GameObject go)
        {
            var r = go.GetComponent<MeshRenderer>();
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

        internal static AudioSource Audio3D(GameObject go, float maxDistance)
        {
            var audio = go.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 1f;
            audio.rolloffMode = AudioRolloffMode.Linear;
            audio.minDistance = 1f;
            audio.maxDistance = maxDistance;
            return audio;
        }

        internal static Transform Node(string name, Transform parent, Vector3 worldPosition)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.position = worldPosition;
            return t;
        }

        /// <summary>A static level block (with collider) at a world position.</summary>
        internal static GameObject Block(string name, Transform parent, Vector3 position, Vector3 size, Material material, string tag = null)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            if (tag != null) go.tag = tag;
            go.isStatic = true;
            return go;
        }

        /// <summary>A collider-less primitive for looks, at a local position.</summary>
        internal static GameObject Visual(PrimitiveType type, Transform parent, Vector3 localPosition, Vector3 euler, Vector3 scale, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = type.ToString();
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition; // room containers sit at the origin, so V() works here too
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        /// <summary>A primitive at a local position under parent; keeps its collider if asked.</summary>
        internal static GameObject Prim(PrimitiveType type, Transform parent, Vector3 localPosition, Vector3 euler, Vector3 scale,
            Material material, bool collider)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = type.ToString();
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        // ============================================================================
        // Materials
        // ============================================================================

        internal static void LoadMaterials()
        {
            floorMat = HD("M_ConcreteFloor");
            wallMat = HD("M_ConcreteWall");
            tileMat = HD("M_Tiles");
            ceilingMat = HD("M_Ceiling");
            plateMat = HD("M_DiamondPlate");
            rustMat = HD("M_RustMetal");
            paintMat = HD("M_PaintedMetal");
            woodMat = HD("M_Wood");
            liftMat = HD("M_Corrugated");
            doorMat = HD("M_DoorPlates");
            pipeMat = HD("M_RustPipe");
            bulbMat = MaterialLibrary.Bulb();
            darkMat = Lit("L2_Dark", new Color(0.05f, 0.05f, 0.05f), 0.3f, 0.5f);
            paperMat = Lit("Paper", new Color(0.82f, 0.79f, 0.68f), 0f, 0.1f);
            fuseMat = Lit("L2_Ceramic", new Color(0.85f, 0.83f, 0.78f), 0f, 0.6f);
            fleshMat = Lit("L2_Specimen", new Color(0.32f, 0.24f, 0.22f), 0f, 0.75f);
            redGlow = Glow("StatusLocked", new Color(3f, 0.12f, 0.05f));
            greenGlow = Glow("StatusUnlocked", new Color(0.1f, 2.6f, 0.45f));
            amberGlow = Glow("L2_Amber", new Color(1.6f, 0.9f, 0.3f));
            deadLamp = Lit("L2_DeadLamp", new Color(0.12f, 0.11f, 0.1f), 0f, 0.6f);
            glassMat = Glass();
        }

        internal static Material HD(string name)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/HD/" + name + ".mat");
            return m != null ? m : Lit("L2_Fallback_" + name, new Color(0.4f, 0.4f, 0.38f), 0f, 0.3f);
        }

        internal static Material Lit(string name, Color color, float metallic, float smoothness)
        {
            string path = MaterialsDir + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        internal static Material Glow(string name, Color hdr)
        {
            string path = MaterialsDir + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", hdr); // always apply, so colour changes in the builders take effect
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Murky green-blue tank fluid: transparent, glossy, faintly glowing.</summary>
        internal static Material Glass()
        {
            string path = MaterialsDir + "/L2_TankFluid.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.SetColor("_BaseColor", new Color(0.25f, 0.7f, 0.62f, 0.38f));
            m.SetFloat("_Smoothness", 0.95f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", new Color(0.02f, 0.14f, 0.12f));
            AssetDatabase.CreateAsset(m, path);
            return m;
        }
    }
}
