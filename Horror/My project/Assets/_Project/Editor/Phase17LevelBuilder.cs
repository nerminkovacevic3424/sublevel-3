using System.Collections.Generic;
using System.Linq;
using HorrorGame.AI;
using HorrorGame.Core;
using HorrorGame.Environment;
using HorrorGame.Events;
using HorrorGame.Interaction;
using HorrorGame.Items;
using HorrorGame.UI;
using HorrorGame.Weapons;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using K = HorrorGame.EditorTools.Phase11LevelBuilder;
using Object = UnityEngine.Object;
using P = HorrorGame.EditorTools.Phase12StoryBuilder;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// One-click setup for Phase 17 (bigger levels): menu Horror > Build Phase 17 (Everything).
    /// The menu runs the whole chain, ending with Phase 16. Inside the chain this class's Run()
    /// comes right after Phase 12, so sound zones, labels, probes and decals also dress the new rooms.
    /// It adds wings to all four levels and at least three puzzles in each:
    /// - Sublevel 3: crew quarters, washroom, generator room, locker room, workshop.
    ///   Dial lock (bunk numbers) -> fuel line router -> generator start-up order -> office console.
    /// - Sublevel 4: autopsy, morgue (memory lock), loading dock (hydraulic router), supply cage;
    ///   on top of the fuse box, records dial lock and breaker interlock.
    /// - Sublevel 5: filter plant (coolant router), turbine room (floodgate order), pump gallery;
    ///   on top of the pressure valves.
    /// - Sublevel 6: observation, server room, specimen lab, med bay: one puzzle releases each override.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Phase17LevelBuilder
    {
        private const string Title = "Phase 17 builder";
        private const string RootName = "Phase17_Content";
        private const float DoorW = 1.1f, DoorH = 2.2f;

        private static readonly Color Warm = new Color(1f, 0.82f, 0.6f), Cold = new Color(0.65f, 0.85f, 1f),
            Sick = new Color(0.7f, 1f, 0.7f), Red = new Color(1f, 0.25f, 0.18f), SignPale = new Color(0.85f, 0.8f, 0.6f);

        [MenuItem("Horror/Build Phase 17 (Everything)", priority = 16)]
        [MenuItem("Tools/Horror/Build Phase 17 (Everything)", priority = 16)]
        [MenuItem("Assets/Horror/Build Phase 17 (Everything)", priority = 16)]
        public static void Build()
        {
            if (!Phase19PolishBuilder.Run()) return; // the newest phase includes this one
            EditorUtility.DisplayDialog(Title,
                "Done! The MainMenu scene is open - press Play.\n\n" +
                "All four levels have new wings and at least three puzzles each.", "OK");
        }

        /// <summary>Phases 6-12, then the new wings.</summary>
        internal static bool Run()
        {
            if (!Phase12StoryBuilder.Run()) return false;
            try
            {
                EditorUtility.DisplayProgressBar(Title, "Building the new wings...", 0.5f);
                SoundBuilder.EnsureGenerated();
                SoundBuilder.FillEnemySounds();
                Phase6GameLoopBuilder.InitUi();
                K.LoadMaterials();
                PatchWeapons();
                PatchPlayer();

                ObjectiveData generator = K.Objective("Obj_2b_Generator", "Start the generator in the maintenance wing");
                ObjectiveData floodgate = K.Objective("Obj_10b_Floodgate", "Release the floodgate from the turbine room");
                foreach (string last in new[] { "Obj_4_Escape", "Obj_7_LowerLift", "Obj_11_Lift3" })
                {
                    var o = AssetDatabase.LoadAssetAtPath<ObjectiveData>($"Assets/_Project/Settings/Objectives/{last}.asset");
                    if (o == null) continue;
                    o.closesLevel = true;
                    EditorUtility.SetDirty(o);
                }
                Notes();
                K.RefreshDatabase();

                var scene = EditorSceneManager.OpenScene(Phase6GameLoopBuilder.GameScenePath, OpenSceneMode.Single);
                GameObject old = GameObject.Find(RootName);
                if (old != null) Object.DestroyImmediate(old);
                Transform root = new GameObject(RootName).transform;

                K.OX = 0f;
                Level1(P.Group("Sublevel3", root), generator);
                K.OX = 60f;
                Level2(P.Group("Sublevel4", root));
                K.OX = 120f;
                Level3(P.Group("Sublevel5", root), floodgate);
                K.OX = 180f;
                Level4(P.Group("Sublevel6", root));
                K.OX = 60f;

                // These rooms are two to three times the size of the old ones; the lamps have to carry further.
                foreach (Light lamp in root.GetComponentsInChildren<Light>(true).Where(x => x.name.StartsWith("Light_")))
                {
                    lamp.intensity *= 2.6f;
                    lamp.range *= 1.45f;
                }

                InsertObjective(generator, "Obj_3_Power");
                InsertObjective(floodgate, "Obj_11_Lift3");

                var hd = new HashSet<Material> { K.floorMat, K.wallMat, K.tileMat, K.ceilingMat, K.plateMat, K.rustMat, K.paintMat, K.woodMat, K.liftMat, K.doorMat, K.pipeMat };
                int textured = BoxUvMesher.Apply("Phase1_Test_Wings",
                    root.GetComponentsInChildren<MeshRenderer>(true).Where(r => hd.Contains(r.sharedMaterial)));
                int ids = Phase6GameLoopBuilder.AssignSaveIds();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                EditorSceneManager.OpenScene(Phase6GameLoopBuilder.MenuScenePath, OpenSceneMode.Single);
                AssetDatabase.SaveAssets();
                Debug.Log($"[Phase 17] New wings built ({textured} textured blocks, {ids} saveable objects).");
            }
            finally
            {
                K.OX = 60f;
                EditorUtility.ClearProgressBar();
            }
            return true;
        }

        // ============================================================================ story

        private static void Notes()
        {
            K.Note("Note_L1_Workshop", "Taped to the mirror",
                "New rule since the thefts: the workshop has a dial lock.\n\nThe code is our bunk numbers, in the order we clock on:\n" +
                "VERA first, then ILYA, then TOM, then RUTH.\n\nIf you can't remember your own bunk, go and look at it. Your name is on the wall.\n\n" +
                "- Ruth\n\nP.S. Whoever keeps standing in the last cubicle with the light off: it isn't funny.");
            K.Note("Note_L1_ColdStart", "Generator - cold start",
                "1. FUEL LINE FIRST. Turn the pipe sections on the wall until it runs from IN to OUT. Without fuel the panel is dead.\n\n" +
                "2. Then, in this order and no other:\n   PRIME the pump.\n   VENT the cylinders.\n   IGNITE.\n   Close the CLUTCH.\n   Only then take the LOAD.\n\n" +
                "Get it wrong and the horn goes off. You do not want the horn to go off down here.");
            K.Note("Note_L2_Morgue", "Post-mortem, subject 9",
                "Time of death: 02:40.\nTime it sat up: 02:52.\n\nThe morgue lock now tests your reflexes: watch the pads, repeat the pattern, three rounds. " +
                "They can't do it. We checked. They only watch the lights.\n\nOne of the fuses is in the drawer room. I locked it in there with them.");
            K.Note("Note_L3_Floodgate", "Floodgate release - do not lose",
                "Panel is in the turbine room, north wall.\n\nLATCH off.\nBLEED the line.\nCLUTCH in.\nBLEED it again, or it jams.\nHOIST.\n\n" +
                "Five steps. BLEED comes twice. Marek forgot the second one and it took the hoist cable and most of Marek.");
            K.Note("Note_L4_Order", "Dissection notes, last page",
                "It wakes up in pieces, always in the same order.\n\nThe EYES first. They find you before anything else moves.\nThen the LUNGS.\n" +
                "Then the TONGUE, trying out words it heard from us.\nThen the SPINE straightens.\n\nThe HEART starts last. By then you should be gone.\n\n" +
                "I set the lock-out of the south bolt to the same order. Nobody will forget it.");
        }

        // ============================================================================ player and weapons

        private static void PatchWeapons()
        {
            // Sights up means accurate; louder at the source.
            var aim = new Dictionary<string, float> { { "Pistol", 0.08f }, { "Revolver", 0.04f }, { "Smg", 0.55f }, { "Shotgun", 3f }, { "FlareGun", 0.15f }, { "Rifle", 0.18f } };
            foreach (string guid in AssetDatabase.FindAssets("t:WeaponData"))
            {
                var data = AssetDatabase.LoadAssetAtPath<WeaponData>(AssetDatabase.GUIDToAssetPath(guid));
                if (data == null || data.kind == WeaponKind.Melee) continue;
                data.volume = 1f;
                if (aim.TryGetValue(data.name, out float spread)) data.aimSpread = spread;
                EditorUtility.SetDirty(data);
            }
        }

        private static void PatchPlayer()
        {
            GameObject player = PrefabUtility.LoadPrefabContents(Phase6GameLoopBuilder.PlayerPrefabPath);
            try
            {
                var weapons = player.GetComponentInChildren<WeaponController>(true);
                if (weapons != null) Phase6GameLoopBuilder.Set(weapons, ("aimZoomSpeed", 14f), ("aimRecoilMultiplier", 0.5f));
                var sway = player.GetComponentInChildren<WeaponSway>(true);
                if (sway != null) Phase6GameLoopBuilder.Set(sway, ("aimSpeed", 14f), ("aimSteadiness", 0.1f));

                var crosshair = player.GetComponentInChildren<CrosshairUI>(true);
                if (crosshair != null)
                {
                    Transform hud = crosshair.transform.parent;
                    Transform old = hud.Find("SpreadTicks");
                    if (old != null) Object.DestroyImmediate(old.gameObject);
                    // Beside the dot, not inside it: the dot's group fades separately.
                    var holder = new GameObject("SpreadTicks", typeof(RectTransform), typeof(CanvasGroup));
                    holder.layer = hud.gameObject.layer;
                    var hrt = (RectTransform)holder.transform;
                    hrt.SetParent(hud, false);
                    hrt.anchorMin = hrt.anchorMax = new Vector2(0.5f, 0.5f);
                    hrt.sizeDelta = Vector2.zero;
                    hrt.SetSiblingIndex(crosshair.transform.GetSiblingIndex());
                    var group = holder.GetComponent<CanvasGroup>();
                    group.blocksRaycasts = false;
                    group.interactable = false;
                    var ticks = new Object[4];
                    for (int i = 0; i < 4; i++)
                    {
                        Image tick = Phase6GameLoopBuilder.UiImage("Tick_" + i, hrt, new Color(1f, 1f, 1f, 0.55f), false);
                        tick.rectTransform.anchorMin = tick.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                        tick.rectTransform.sizeDelta = i < 2 ? new Vector2(9f, 2f) : new Vector2(2f, 9f);
                        ticks[i] = tick.rectTransform;
                    }
                    Phase6GameLoopBuilder.Set(crosshair, ("tickGroup", group));
                    Phase6GameLoopBuilder.SetArray(crosshair, "ticks", ticks);
                }
                PrefabUtility.SaveAsPrefabAsset(player, Phase6GameLoopBuilder.PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(player);
            }
        }

        // ============================================================================ Level 1: Sublevel 3
        //   west of the corridor: crew quarters (door z 9) -> washroom
        //   east of the corridor: generator room (door z 13) -> locker room -> workshop (dial lock)

        private static void Level1(Transform l, ObjectiveData objective)
        {
            Transform geo = P.Group("Geometry", l);
            Transform level = GameObject.Find("Level")?.transform;
            if (level != null)
            {
                CutWallZ(geo, level, "Wall_Left_A", Hole(9f));
                CutWallZ(geo, level, "Wall_Right_B", Hole(13f));
            }
            else Debug.LogWarning("[Phase 17] 'Level' not found: the new level 1 rooms have no doorways.");

            Slab("Crew", geo, -12.05f, -1.6f, 1f, 11.4f, K.floorMat);
            P.WallX("Wall_CrewN", geo, 11.45f, -12.1f, -1.6f, 0f, 3f, K.wallMat);
            P.WallX("Wall_CrewS", geo, 0.95f, -12.1f, -1.6f, 0f, 3f, K.wallMat);
            P.WallZ("Wall_CrewW", geo, -12.05f, 1f, 11.4f, 0f, 3f, K.wallMat, Hole(6f));
            Slab("Wash", geo, -19.5f, -12.05f, 1f, 11.4f, K.tileMat);
            P.WallX("Wall_WashN", geo, 11.45f, -19.6f, -12.1f, 0f, 3f, K.tileMat);
            P.WallX("Wall_WashS", geo, 0.95f, -19.6f, -12.1f, 0f, 3f, K.tileMat);
            P.WallZ("Wall_WashW", geo, -19.55f, 1f, 11.4f, 0f, 3f, K.tileMat);

            Slab("Generator", geo, 1.6f, 11.05f, 7.95f, 18f, K.plateMat, "Metal");
            Slab("Lockers", geo, 11.05f, 18f, 7.95f, 18f, K.floorMat);
            Slab("Workshop", geo, 5.8f, 18f, 0f, 7.95f, K.floorMat);
            P.WallX("Wall_GenN", geo, 18.05f, 1.6f, 18.1f, 0f, 3f, K.wallMat);
            P.WallX("Wall_GenS", geo, 7.95f, 1.6f, 18.1f, 0f, 3f, K.wallMat, Hole(14.5f));
            P.WallZ("Wall_GenE", geo, 11.05f, 8f, 18f, 0f, 3f, K.wallMat, Hole(13f));
            P.WallZ("Wall_EastEnd", geo, 18.05f, -0.1f, 18.1f, 0f, 3f, K.wallMat);
            P.WallX("Wall_ShopS", geo, -0.05f, 5.7f, 18.1f, 0f, 3f, K.wallMat);
            P.WallZ("Wall_ShopW", geo, 5.75f, 0f, 7.9f, 0f, 3f, K.wallMat);

            K.HingedDoor("Door_Crew", l, K.V(-1.55f, 0f, 9f), -90f, DoorLock.Unlocked, null, true);
            K.HingedDoor("Door_Wash", l, K.V(-12.05f, 0f, 6f), -90f, DoorLock.Unlocked, null, true);
            K.HingedDoor("Door_Generator", l, K.V(1.55f, 0f, 13f), 90f, DoorLock.Unlocked, null, true);
            K.HingedDoor("Door_Lockers", l, K.V(11.05f, 0f, 13f), 90f, DoorLock.Unlocked, null, true);
            Door shop = K.HingedDoor("Door_Workshop", l, K.V(14.5f, 0f, 7.95f), 180f, DoorLock.Jammed,
                "Locked. The dial lock beside it has four digits.", true);
            K.Sign(l, "CREW QUARTERS", K.V(-1.48f, 2.45f, 9f), -90f, 28, SignPale);
            K.Sign(l, "MAINTENANCE  -  GENERATOR", K.V(1.48f, 2.45f, 13f), 90f, 26, SignPale);
            K.Sign(l, "WASHROOM", K.V(-11.98f, 2.45f, 6f), -90f, 26, Cold);
            K.Sign(l, "LOCKERS  -  WORKSHOP", K.V(10.98f, 2.45f, 13f), 90f, 26, SignPale);
            K.Sign(l, "WORKSHOP", K.V(14.5f, 2.45f, 8.02f), 180f, 26, SignPale);

            // --- Crew quarters: four bunks, each with its number and owner (the workshop code is 8256).
            Transform crew = P.Group("CrewQuarters", l);
            (string who, int bunk, float x)[] bunks = { ("TOM", 5, -10.6f), ("VERA", 8, -8.4f), ("RUTH", 6, -6.2f), ("ILYA", 2, -4f) };
            foreach ((string who, int bunk, float x) in bunks)
            {
                Bunk(crew, x, 1.95f);
                K.Sign(crew, bunk.ToString(), K.V(x, 2.35f, 1.02f), 180f, 90, new Color(0.95f, 0.9f, 0.75f));
                K.Sign(crew, who, K.V(x, 2.05f, 1.02f), 180f, 34, Cold);
            }
            Table(crew, -6.5f, 8f, 2.2f, 1f, K.woodMat);
            foreach (float x in new[] { -7.3f, -5.6f }) K.Block("Stool", crew, K.V(x, 0.23f, 9f), new Vector3(0.4f, 0.46f, 0.4f), K.woodMat);
            K.Block("Locker_Crew", crew, K.V(-11.6f, 1f, 9.8f), new Vector3(0.7f, 2f, 1.6f), K.paintMat, "Metal");
            K.Block("Cabinet_Crew", crew, K.V(-2.4f, 0.5f, 11.1f), new Vector3(1.2f, 1f, 0.6f), K.woodMat);
            K.Lamp("Light_Crew", crew, K.V(-6.8f, 2.75f, 6f), Warm, 1.2f, 8f, true, true, true);

            // --- Washroom: sinks, a mirror with the note, cubicles. Something is in the last one.
            Transform wash = P.Group("Washroom", l);
            for (int i = 0; i < 3; i++)
            {
                K.Block("Sink_" + i, wash, K.V(-17f + i * 1.3f, 0.8f, 1.25f), new Vector3(0.7f, 0.2f, 0.5f), K.paperMat);
                K.Visual(PrimitiveType.Cylinder, wash, K.V(-17f + i * 1.3f, 0.35f, 1.2f), Vector3.zero, new Vector3(0.12f, 0.35f, 0.12f), K.pipeMat);
            }
            K.Visual(PrimitiveType.Cube, wash, K.V(-15.7f, 1.65f, 1.02f), Vector3.zero, new Vector3(3.4f, 0.9f, 0.03f), K.liftMat);
            K.NoteFlat("Note_Workshop", wash, K.V(-15.7f, 0.905f, 1.25f), 8f, NoteAsset("Note_L1_Workshop"));
            for (int i = 0; i <= 3; i++) K.Block("Stall_" + i, wash, K.V(-18.9f + i * 1.8f, 1.05f, 10.3f), new Vector3(0.06f, 2.1f, 2.2f), K.paintMat, "Metal");
            for (int i = 0; i < 3; i++) K.Block("Toilet_" + i, wash, K.V(-18f + i * 1.8f, 0.22f, 11f), new Vector3(0.4f, 0.44f, 0.6f), K.paperMat);
            Light washLight = K.Lamp("Light_Wash", wash, K.V(-15.8f, 2.75f, 5.5f), Cold, 1.1f, 7f, false, true, true);
            GameObject lurker = K.Monster("Crawler", wash, K.V(-18f, 0f, 9.9f), 180f, false);
            lurker.name = "Crawler_Washroom";
            Scare("Scare_Washroom", wash, K.V(-13.4f, 1.2f, 6f), new Vector3(1f, 2.4f, 2f), K.V(-18f, 1f, 10f), new[] { washLight }, 16f, 0f);

            // --- Generator room: the machine, the fuel router, the start panel.
            Transform gen = P.Group("GeneratorRoom", l);
            Machine(gen, 6.4f, 10.2f, 3.6f, 1.5f);
            K.Block("Tank_Fuel", gen, K.V(10.2f, 0.9f, 8.9f), new Vector3(1.2f, 1.8f, 1.2f), K.rustMat, "Metal");
            foreach (float y in new[] { 2.5f, 2.72f })
                K.Visual(PrimitiveType.Cylinder, gen, K.V(6.3f, y, 17.8f), new Vector3(0f, 0f, 90f), new Vector3(0.12f, 4.6f, 0.12f), K.pipeMat);
            K.Block("Crate_Gen", gen, K.V(2.3f, 0.35f, 17.4f), new Vector3(0.7f, 0.7f, 0.7f), K.woodMat);
            K.Lamp("Light_Gen", gen, K.V(4.2f, 2.75f, 14.8f), Red, 0.8f, 7f, false, true, true);
            Light genOn = K.Lamp("Light_GenOn", gen, K.V(8.2f, 2.75f, 14.2f), Warm, 1.9f, 9f, true, false, true);
            genOn.gameObject.SetActive(false);
            RouterPanel fuel = PuzzleKit.Router("Puzzle_FuelLine", gen, K.V(5.2f, 0f, 18f), 0f, "FUEL LINE", "ILLI/LLLI/LILI", 0, 2,
                new Color(1f, 0.55f, 0.1f), "Fuel hisses down the line. The start panel lights up.");
            SequencePanel start = PuzzleKit.Sequence("Puzzle_Generator", gen, K.V(8.4f, 0f, 18f), 0f, "GENERATOR START",
                new[] { "CLUTCH", "IGNITE", "LOAD", "PRIME", "VENT" }, new[] { 3, 4, 1, 0, 2 },
                "The generator coughs, then roars. The office console has power.");
            Phase6GameLoopBuilder.Set(start, ("requires", fuel), ("requiresMessage", "Dead. The fuel line beside it has to run from IN to OUT."));
            GameObject hum = Hum(gen, K.V(6.4f, 1.2f, 10.2f), 16f);
            GameObject stalker = K.Monster("Stalker", gen, K.V(16.6f, 0f, 16.4f), -90f, true);
            stalker.name = "Stalker_Lockers";
            stalker.SetActive(false);
            foreach (GameObject go in new[] { genOn.gameObject, hum, stalker })
                Phase17Enable(start, go);
            P.Completer(start.gameObject, PuzzleKit.Solved(start), objective);

            Transform console = GameObject.Find("Phase6_Content")?.transform.Find("PowerConsole");
            var consoleEvent = console != null ? console.GetComponent<InteractableEvent>() : null;
            if (consoleEvent != null)
            {
                Phase6GameLoopBuilder.Set(consoleEvent, ("needsPower", true), ("noPowerClip", SoundBuilder.Load("Puzzle/Missing")),
                    ("noPowerMessage", "No power. The generator in the maintenance wing is down."));
                UnityEventTools.AddPersistentListener(PuzzleKit.Solved(start), consoleEvent.PowerOn);
            }
            else Debug.LogWarning("[Phase 17] PowerConsole not found.");

            // --- Locker room and the dial lock.
            Transform lockers = P.Group("LockerRoom", l);
            for (int i = 0; i < 6; i++)
                K.Block("Locker_" + i, lockers, K.V(17.65f, 1f, 9.6f + i * 0.72f), new Vector3(0.6f, 2f, 0.68f), i % 3 == 1 ? K.rustMat : K.paintMat, "Metal");
            for (int i = 0; i < 5; i++)
                K.Block("LockerN_" + i, lockers, K.V(12f + i * 0.72f, 1f, 17.65f), new Vector3(0.68f, 2f, 0.6f), i == 3 ? K.rustMat : K.paintMat, "Metal");
            K.Block("Bench", lockers, K.V(14.5f, 0.23f, 13.6f), new Vector3(0.5f, 0.46f, 3f), K.woodMat);
            K.Lamp("Light_Lockers", lockers, K.V(14.5f, 2.75f, 13f), Warm, 1f, 7f, true, true, true);
            PuzzleKit.Dials("Puzzle_WorkshopLock", lockers, K.V(13f, 0f, 8f), 180f, "WORKSHOP", "8256", shop);

            // --- Workshop: benches, shelves, the start-up card.
            Transform work = P.Group("Workshop", l);
            Table(work, 9f, 7.3f, 3f, 0.8f, K.rustMat);
            Table(work, 12f, 3.6f, 2.4f, 1.1f, K.woodMat);
            Shelf(work, 11f, 0.45f, 5f, false);
            Shelf(work, 6.2f, 3.2f, 3f, true);
            K.NoteFlat("Note_ColdStart", work, K.V(12.3f, 0.805f, 3.6f), -12f, NoteAsset("Note_L1_ColdStart"));
            K.Lamp("Light_Work", work, K.V(12f, 2.75f, 4f), Warm, 1.3f, 8f, true, false, true);
            K.Monster("Crawler", work, K.V(7.6f, 0f, 1.8f), 45f, true).name = "Crawler_Workshop";

            Transform items = P.Group("Pickups", l);
            K.Place("Ammo_Pistol", items, K.V(-6.1f, 0.8f, 7.7f), 20f);
            K.Place("Medkit", items, K.V(-2.4f, 1f, 11.05f), 0f);
            K.Place("BatteryPickup", items, K.V(-13f, 0.02f, 1.8f), 0f);
            K.Place("Ammo_Shells", items, K.V(2.3f, 0.7f, 17.4f), 10f);
            K.Place("Ammo_Smg", items, K.V(9.3f, 0.8f, 7.3f), 0f);
            K.Place("Medkit", items, K.V(11.4f, 0.8f, 3.3f), 0f);
            K.Place("Ammo_Magnum", items, K.V(16.9f, 0.02f, 1.2f), 0f);
            K.Place("BatteryPickup", items, K.V(14.5f, 0.46f, 14.6f), 0f);
            K.AddCheckpoint(l, "sublevel3_generator", K.V(2.6f, 0f, 13f), 90f, new Vector3(1.6f, 2.4f, 0.8f));
            K.AddCheckpoint(l, "sublevel3_workshop", K.V(14.5f, 0f, 7f), 180f, new Vector3(1.6f, 2.4f, 0.8f));

            AmbienceMixer mixer = Mixer();
            Transform zones = P.Group("Ambience", l);
            K.Zone("Zone_Crew", zones, K.V(-6.8f, 1.5f, 6.2f), new Vector3(10.3f, 3f, 10.3f), "Ambience/LampBuzz", 0.3f, mixer, 0.6f, null);
            K.Zone("Zone_Wash", zones, K.V(-15.8f, 1.5f, 6.2f), new Vector3(7.3f, 3f, 10.3f), "Ambience/Drips", 0.55f, mixer, 0.5f, null);
            K.Zone("Zone_Gen", zones, K.V(6.3f, 1.5f, 13f), new Vector3(9.3f, 3f, 9.9f), "Ambience/LowDrone", 0.45f, mixer, 0.5f, null);
            K.Zone("Zone_Lockers", zones, K.V(14.5f, 1.5f, 13f), new Vector3(6.9f, 3f, 9.9f), "Ambience/VentWind", 0.35f, mixer, 0.6f, null);
            K.Zone("Zone_Work", zones, K.V(11.9f, 1.5f, 3.95f), new Vector3(12f, 3f, 7.8f), "Ambience/LampBuzz", 0.3f, mixer, 0.6f, null);
            GrowNavMesh(new Vector3(-0.8f, 0f, 0f), 40f);
        }

        // ============================================================================ Level 2: Sublevel 4
        //   west of the cold lab: autopsy (memory lock) -> morgue (fuse A)
        //   east of storage: loading dock (hydraulic router) -> supply cage (fuse B)

        private static void Level2(Transform l)
        {
            Transform geo = P.Group("Geometry", l);
            Slab("Autopsy", geo, -20f, -9.6f, 21.95f, 32f, K.tileMat);
            Slab("Morgue", geo, -20f, -9.7f, 8f, 21.95f, K.tileMat);
            P.WallX("Wall_AutN", geo, 32.05f, -20.1f, -9.7f, 0f, 3f, K.tileMat);
            P.WallX("Wall_AutS", geo, 21.95f, -20.1f, -9.7f, 0f, 3f, K.tileMat, Hole(-17f));
            P.WallZ("Wall_WestEnd", geo, -20.05f, 7.9f, 32.1f, 0f, 3f, K.tileMat);
            P.WallX("Wall_MorgS", geo, 7.95f, -20.1f, -9.6f, 0f, 3f, K.tileMat);
            P.WallZ("Wall_MorgE", geo, -9.65f, 8f, 21.9f, 0f, 3f, K.tileMat);
            Slab("Dock", geo, 10.6f, 19.5f, 15.95f, 30f, K.floorMat);
            Slab("Cage", geo, 5f, 19.5f, 5f, 15.95f, K.plateMat, "Metal");
            P.WallX("Wall_DockN", geo, 30.05f, 10.7f, 19.6f, 0f, 3f, K.wallMat);
            P.WallZ("Wall_DockE", geo, 19.55f, 4.9f, 30.1f, 0f, 3f, K.wallMat);
            P.WallX("Wall_DockS", geo, 15.95f, 10.7f, 19.6f, 0f, 3f, K.wallMat, Hole(14f));
            P.WallX("Wall_CageS", geo, 4.95f, 4.9f, 19.6f, 0f, 3f, K.wallMat);
            P.WallZ("Wall_CageW", geo, 4.95f, 5f, 15.9f, 0f, 3f, K.wallMat);

            K.HingedDoor("Door_Autopsy", l, K.V(-9.65f, 0f, 31.2f), -90f, DoorLock.Unlocked, null, true);
            Door morgue = K.HingedDoor("Door_Morgue", l, K.V(-17f, 0f, 21.95f), 180f, DoorLock.Jammed,
                "Locked. The pattern panel on the west wall controls it.", true);
            K.HingedDoor("Door_Dock", l, K.V(10.65f, 0f, 24f), 90f, DoorLock.Unlocked, null, true);
            Door cage = K.HingedDoor("Door_Cage", l, K.V(14f, 0f, 15.95f), 180f, DoorLock.Jammed,
                "Held shut by dead hydraulics. The line runs along the east wall.", true);
            K.Sign(l, "AUTOPSY", K.V(-9.58f, 2.45f, 31.2f), -90f, 28, Cold);
            K.Sign(l, "MORGUE", K.V(-17f, 2.45f, 22.02f), 180f, 28, Red);
            K.Sign(l, "LOADING DOCK", K.V(10.58f, 2.45f, 24f), 90f, 28, SignPale);
            K.Sign(l, "SUPPLY CAGE", K.V(14f, 2.45f, 16.02f), 180f, 28, SignPale);

            // --- Autopsy
            Transform aut = P.Group("Autopsy", l);
            foreach (float z in new[] { 25f, 28f })
            {
                K.Block("Slab_" + z, aut, K.V(-14.2f, 0.85f, z), new Vector3(2.1f, 0.1f, 0.85f), K.liftMat, "Metal");
                K.Block("SlabLeg_" + z, aut, K.V(-14.2f, 0.4f, z), new Vector3(0.5f, 0.8f, 0.5f), K.rustMat, "Metal");
            }
            GameObject covered = K.Visual(PrimitiveType.Capsule, aut, K.V(-14.2f, 0.901f, 28f), Vector3.zero, Vector3.one, K.paperMat);
            covered.name = "CoveredBody";
            covered.GetComponent<MeshFilter>().sharedMesh = SheetMesh.Get();
            K.Block("Cabinet_Aut", aut, K.V(-12f, 1f, 22.4f), new Vector3(1.8f, 2f, 0.6f), K.paintMat, "Metal");
            K.Block("Trolley", aut, K.V(-12.3f, 0.45f, 26.5f), new Vector3(0.6f, 0.9f, 1f), K.rustMat, "Metal");
            K.NoteFlat("Note_Morgue", aut, K.V(-12.3f, 0.905f, 26.6f), 20f, NoteAsset("Note_L2_Morgue"));
            Light autLight = K.Lamp("Light_Autopsy", aut, K.V(-14.2f, 2.6f, 26.5f), Cold, 1.6f, 8f, true, true, true);
            MemoryPanel memory = PuzzleKit.Memory("Puzzle_MorgueLock", aut, K.V(-20f, 0f, 27f), -90f, "MORGUE LOCK  -  REPEAT THE PATTERN",
                new[] { 3, 4, 5 }, "Pattern accepted. The morgue door releases, and something inside shifts.");
            Phase6GameLoopBuilder.Set(memory, ("door", morgue));

            // --- Morgue: drawers, fuse A on the end slab, two sleepers.
            Transform mor = P.Group("MorgueRoom", l);
            foreach (float side in new[] { -19.6f, -10.1f })
                for (int i = 0; i < 9; i++)
                    for (int row = 0; row < 3; row++)
                    {
                        bool open = row == 1 && (i * 5 + (side < -15f ? 0 : 3)) % 7 == 2;
                        float into = open ? (side < -15f ? 0.6f : -0.6f) : 0f;
                        K.Block("Drawer", mor, K.V(side + into, 0.45f + row * 0.72f, 9f + i * 1.15f), new Vector3(0.8f + (open ? 0.7f : 0f), 0.66f, 1.08f), open ? K.rustMat : K.liftMat, "Metal");
                    }
            K.Block("Slab_End", mor, K.V(-15f, 0.45f, 9.4f), new Vector3(2.2f, 0.9f, 0.9f), K.liftMat, "Metal");
            P.Body(mor, K.V(-12.3f, 0f, 20.4f), 200f);
            K.Lamp("Light_Morgue", mor, K.V(-15f, 2.75f, 14f), Cold, 0.9f, 8f, true, true, true);
            Move("Phase11_Content/ColdLab/Fuse_A", K.V(-15.4f, 0.93f, 9.4f));
            GameObject sleeper = K.Monster("Stalker", mor, K.V(-15f, 0f, 11.4f), 0f, false);
            sleeper.name = "Stalker_Morgue";
            sleeper.SetActive(false);
            Phase17Enable(memory, sleeper);
            Scare("Scare_Morgue", mor, K.V(-16f, 1.2f, 18.6f), new Vector3(6f, 2.4f, 1f), K.V(-10.6f, 1f, 13f), new[] { autLight }, 20f, 9f);

            // --- Loading dock
            Transform dock = P.Group("LoadingDock", l);
            Crates(dock, 17.6f, 28.4f);
            Crates(dock, 12f, 18f);
            K.Block("Pallets", dock, K.V(15f, 0.25f, 27.6f), new Vector3(1.4f, 0.5f, 1.2f), K.woodMat);
            K.Block("Forklift_Body", dock, K.V(15f, 0.7f, 22.2f), new Vector3(1.2f, 1f, 1.9f), K.Lit("L3_Warning", new Color(0.85f, 0.6f, 0.08f), 0.2f, 0.4f), "Metal");
            K.Block("Forklift_Mast", dock, K.V(15f, 1.15f, 23.3f), new Vector3(1f, 2.3f, 0.15f), K.rustMat, "Metal");
            foreach (float x in new[] { 14.7f, 15.3f }) K.Block("Forklift_Fork", dock, K.V(x, 0.1f, 23.9f), new Vector3(0.14f, 0.06f, 1.1f), K.rustMat, "Metal");
            K.Lamp("Light_DockN", dock, K.V(15f, 2.75f, 26f), Warm, 1.1f, 8f, false, true, true);
            K.Lamp("Light_DockS", dock, K.V(15f, 2.75f, 19f), Warm, 1.2f, 7f, true, false, true);
            RouterPanel hydraulics = PuzzleKit.Router("Puzzle_Hydraulics", dock, K.V(19.5f, 0f, 21f), 90f, "CAGE HYDRAULICS", "LILI/ILLL/LILI/ILIL", 3, 0,
                new Color(0.2f, 0.75f, 1f), "Pressure builds. The supply cage swings open.");
            Phase6GameLoopBuilder.Set(hydraulics, ("door", cage));
            K.Monster("Crawler", dock, K.V(17.6f, 0f, 25.6f), -90f, true).name = "Crawler_Dock";

            // --- Supply cage: shelves, fuse B at the far end
            Transform cageRoom = P.Group("SupplyCage", l);
            foreach (float x in new[] { 7.5f, 11.5f, 17f }) Shelf(cageRoom, x, 9.4f, 5f, true);
            K.Block("Crate_Fuse", cageRoom, K.V(5.7f, 0.4f, 5.8f), new Vector3(0.9f, 0.8f, 0.9f), K.woodMat);
            Move("Phase11_Content/Storage/Fuse_B", K.V(5.7f, 0.83f, 5.8f));
            K.Lamp("Light_Cage", cageRoom, K.V(13.8f, 2.75f, 13.4f), Red, 1f, 8f, true, true, true);
            K.Monster("Crawler", cageRoom, K.V(9.4f, 0f, 6.4f), 45f, true).name = "Crawler_CageA";
            K.Monster("Crawler", cageRoom, K.V(18.4f, 0f, 6.4f), 0f, true).name = "Crawler_CageB";

            Transform items = P.Group("Pickups", l);
            K.Place("Ammo_Shells", items, K.V(-10.6f, 0.02f, 22.6f), 0f);
            K.Place("Medkit", items, K.V(-19.2f, 0.02f, 31.4f), 0f);
            K.Place("Ammo_Magnum", items, K.V(-14.4f, 0.9f, 9.4f), 0f);
            K.Place("Ammo_Smg", items, K.V(15f, 0.5f, 27.6f), 15f);
            K.Place("BatteryPickup", items, K.V(11.4f, 0.02f, 29.4f), 0f);
            K.Place("Medkit", items, K.V(18.9f, 0.02f, 15.3f), 0f);
            K.Place("Ammo_Flares", items, K.V(13.5f, 0.02f, 5.6f), 0f);
            K.Place("Ammo_Pistol", items, K.V(9.6f, 0.02f, 14.9f), 0f);
            K.AddCheckpoint(l, "sublevel4_autopsy", K.V(-10.7f, 0f, 31.2f), -90f, new Vector3(1.4f, 2.4f, 0.8f));
            K.AddCheckpoint(l, "sublevel4_dock", K.V(11.7f, 0f, 24f), 90f, new Vector3(1.6f, 2.4f, 0.8f));

            AmbienceMixer mixer = Mixer();
            Transform zones = P.Group("Ambience", l);
            K.Zone("Zone_Autopsy", zones, K.V(-14.8f, 1.5f, 27f), new Vector3(10.2f, 3f, 9.9f), "Ambience/LampBuzz", 0.35f, mixer, 0.5f, null);
            K.Zone("Zone_Morgue", zones, K.V(-14.8f, 1.5f, 15f), new Vector3(10.2f, 3f, 13.8f), "Ambience/Drips", 0.5f, mixer, 0.4f, null);
            K.Zone("Zone_Dock", zones, K.V(15.1f, 1.5f, 23f), new Vector3(8.7f, 3f, 13.9f), "Ambience/VentWind", 0.5f, mixer, 0.4f, null);
            K.Zone("Zone_Cage", zones, K.V(12.2f, 1.5f, 10.4f), new Vector3(14.4f, 3f, 10.8f), "Ambience/LowDrone", 0.45f, mixer, 0.5f, null);
            GrowNavMesh(new Vector3(0f, 0f, 0f), 41f);
        }

        // ============================================================================ Level 3: Sublevel 5
        //   east of the hall: filter plant (coolant router: unlocks pump control) -> turbine room (floodgate order)
        //   north of pump control: pump gallery (the floodgate order is written down here)

        private static void Level3(Transform l, ObjectiveData floodObjective)
        {
            Transform geo = P.Group("Geometry", l);
            Slab("Filter", geo, 9f, 20f, 8f, 19.05f, K.plateMat, "Metal");
            Slab("Turbine", geo, 9.1f, 20f, 19.05f, 30f, K.floorMat);
            P.WallX("Wall_FilterS", geo, 7.95f, 9.1f, 20.1f, 0f, 3f, K.wallMat);
            P.WallX("Wall_FilterN", geo, 19.05f, 9.1f, 20.1f, 0f, 3f, K.wallMat, Hole(15f));
            P.WallZ("Wall_EastEnd", geo, 20.05f, 7.9f, 30.1f, 0f, 3f, K.wallMat);
            P.WallX("Wall_TurbN", geo, 30.05f, 9f, 20.1f, 0f, 3f, K.wallMat);
            P.WallZ("Wall_TurbW", geo, 9.05f, 22f, 30f, 0f, 3f, K.wallMat);
            Slab("Gallery", geo, -20f, -9.1f, 16f, 28f, K.plateMat, "Metal");
            P.WallX("Wall_GalS", geo, 16.05f, -20.1f, -15.1f, 0f, 3f, K.wallMat);
            P.WallX("Wall_GalN", geo, 28.05f, -20.1f, -9f, 0f, 3f, K.wallMat);
            P.WallZ("Wall_GalW", geo, -20.05f, 16f, 28.1f, 0f, 3f, K.wallMat);
            P.WallZ("Wall_GalE", geo, -9.05f, 22f, 28f, 0f, 3f, K.wallMat);

            K.HingedDoor("Door_Filter", l, K.V(9.05f, 0f, 13f), 90f, DoorLock.Unlocked, null, true);
            K.HingedDoor("Door_Turbine", l, K.V(15f, 0f, 19.05f), 0f, DoorLock.Unlocked, null, true);
            K.HingedDoor("Door_Gallery", l, K.V(-13.6f, 0f, 16.05f), 0f, DoorLock.Unlocked, null, true);
            K.Sign(l, "FILTER PLANT", K.V(8.98f, 2.5f, 13f), 90f, 28, Cold);
            K.Sign(l, "TURBINE ROOM  -  FLOODGATE", K.V(15f, 2.45f, 18.98f), 0f, 26, SignPale);
            K.Sign(l, "PUMP GALLERY", K.V(-13.6f, 2.45f, 15.98f), 0f, 26, SignPale);

            // --- Filter plant
            Transform filter = P.Group("FilterPlant", l);
            foreach (float x in new[] { 11.6f, 14.2f, 16.8f })
            {
                K.Prim(PrimitiveType.Cylinder, filter, K.V(x, 1.15f, 9.6f), Vector3.zero, new Vector3(1.7f, 1.15f, 1.7f), K.rustMat, true).tag = "Metal";
                K.Visual(PrimitiveType.Cylinder, filter, K.V(x, 2.6f, 9.6f), Vector3.zero, new Vector3(0.25f, 0.4f, 0.25f), K.pipeMat);
            }
            K.Visual(PrimitiveType.Cylinder, filter, K.V(14.5f, 2.75f, 9.6f), new Vector3(0f, 0f, 90f), new Vector3(0.2f, 5.3f, 0.2f), K.pipeMat);
            K.Block("Cabinet_Filter", filter, K.V(10f, 1f, 18.6f), new Vector3(1.6f, 2f, 0.6f), K.paintMat, "Metal");
            Table(filter, 18.8f, 17.6f, 1.8f, 0.8f, K.rustMat);
            K.Lamp("Light_Filter", filter, K.V(14.5f, 2.75f, 14f), Sick, 1.3f, 9f, true, true, true);
            RouterPanel coolant = PuzzleKit.Router("Puzzle_Coolant", filter, K.V(20f, 0f, 13f), 90f, "FILTER LOOP", "LILIL/L.I.L/ILLIL", 1, 1,
                new Color(0.25f, 1f, 0.55f), "The filters start to churn. Across the hall, a pressure lock releases.");
            Door control = FindDoor("Phase12_Content/Sublevel5/Door_Control");
            Phase6GameLoopBuilder.Set(coolant, ("door", control));
            GameObject churn = Hum(filter, K.V(14.2f, 1.2f, 9.6f), 14f);
            Phase17Enable(coolant, churn);
            K.Monster("Crawler", filter, K.V(17.6f, 0f, 16f), -120f, true).name = "Crawler_Filter";

            // --- Turbine room
            Transform turb = P.Group("TurbineRoom", l);
            Machine(turb, 12.8f, 24.6f, 4f, 1.9f);
            K.Prim(PrimitiveType.Cylinder, turb, K.V(17.6f, 1f, 24.6f), new Vector3(0f, 0f, 90f), new Vector3(2f, 1.1f, 2f), K.rustMat, true).tag = "Metal";
            Crates(turb, 10.3f, 28.8f);
            K.Lamp("Light_TurbineA", turb, K.V(15f, 2.75f, 21.4f), Red, 1f, 7f, false, true, true);
            K.Lamp("Light_TurbineB", turb, K.V(15f, 2.75f, 28f), Warm, 1.1f, 7f, true, false, true);
            SequencePanel gate = PuzzleKit.Sequence("Puzzle_Floodgate", turb, K.V(15f, 0f, 30f), 0f, "FLOODGATE RELEASE",
                new[] { "BLEED", "CLUTCH", "HOIST", "LATCH" }, new[] { 3, 0, 1, 0, 2 }, "Chains scream somewhere below. The floodgate is open.");
            Phase6GameLoopBuilder.Set(gate, ("door", FindDoor("Phase12_Content/Sublevel5/Door_Floodgate")));
            P.Completer(gate.gameObject, PuzzleKit.Solved(gate), floodObjective);
            K.Monster("Stalker", turb, K.V(18.6f, 0f, 21.4f), -90f, true).name = "Stalker_Turbine";

            // --- Pump gallery
            Transform gal = P.Group("PumpGallery", l);
            foreach (float z in new[] { 19f, 22.2f, 25.4f }) Machine(gal, -17.2f, z, 2.4f, 1.3f);
            foreach (float x in new[] { -19.7f, -19.4f })
                K.Visual(PrimitiveType.Cylinder, gal, K.V(x, 2.6f, 22f), new Vector3(90f, 0f, 0f), new Vector3(0.18f, 5.9f, 0.18f), K.pipeMat);
            Table(gal, -10.4f, 26.8f, 1.6f, 0.9f, K.rustMat);
            P.Body(gal, K.V(-10f, 0f, 23.4f), -90f);
            K.NoteFlat("Note_Floodgate", gal, K.V(-10.5f, 0.805f, 26.8f), 14f, NoteAsset("Note_L3_Floodgate"));
            K.Lamp("Light_GalleryA", gal, K.V(-12.4f, 2.75f, 19f), Sick, 1f, 7f, true, true, true);
            K.Lamp("Light_GalleryB", gal, K.V(-12.4f, 2.75f, 25.4f), Warm, 1.1f, 7f, false, false, true);
            K.Monster("Crawler", gal, K.V(-14.4f, 0f, 27.2f), 180f, true).name = "Crawler_Gallery";

            Transform items = P.Group("Pickups", l);
            K.Place("Ammo_Shells", items, K.V(18.6f, 0.8f, 17.6f), 0f);
            K.Place("Medkit", items, K.V(11.4f, 0.02f, 18.5f), 0f);
            K.Place("Ammo_Smg", items, K.V(19.3f, 0.02f, 29.2f), 0f);
            K.Place("Ammo_Magnum", items, K.V(9.8f, 0.02f, 20f), 0f);
            K.Place("Ammo_Pistol", items, K.V(-10f, 0.8f, 26.6f), 0f);
            K.Place("BatteryPickup", items, K.V(-19.3f, 0.02f, 17f), 0f);
            K.Place("Medkit", items, K.V(-19.2f, 0.02f, 27.3f), 0f);
            K.AddCheckpoint(l, "sublevel5_filter", K.V(10.2f, 0f, 13f), 90f, new Vector3(1.6f, 2.4f, 0.8f));
            K.AddCheckpoint(l, "sublevel5_turbine", K.V(15f, 0f, 20.2f), 0f, new Vector3(1.6f, 2.4f, 0.8f));

            AmbienceMixer mixer = Mixer();
            Transform zones = P.Group("Ambience", l);
            K.Zone("Zone_Filter", zones, K.V(14.5f, 1.5f, 13.5f), new Vector3(10.8f, 3f, 10.9f), "Ambience/Drips", 0.5f, mixer, 0.5f, null);
            K.Zone("Zone_Turbine", zones, K.V(14.6f, 1.5f, 24.5f), new Vector3(10.7f, 3f, 10.8f), "Ambience/LowDrone", 0.5f, mixer, 0.4f, null);
            K.Zone("Zone_Gallery", zones, K.V(-14.5f, 1.5f, 22f), new Vector3(10.8f, 3f, 11.8f), "Ambience/VentWind", 0.45f, mixer, 0.5f, null);
            GrowNavMesh(new Vector3(0f, 0f, 0f), 41f);
        }

        // ============================================================================ Level 4: Sublevel 6
        //   off the entry corridor: observation (west), server room (east)
        //   off the south wing: specimen lab (west), med bay (east)
        //   Each override lever is locked out until its puzzle is solved.

        private static void Level4(Transform l)
        {
            Transform geo = P.Group("Geometry", l);
            foreach (float s in new[] { -1f, 1f })
            {
                string side = s < 0f ? "W" : "E";
                Slab("North" + side, geo, Mathf.Min(s * 1.6f, s * 14f), Mathf.Max(s * 1.6f, s * 14f), 22.1f, 30f, s < 0f ? K.tileMat : K.plateMat, s < 0f ? null : "Metal");
                P.WallX($"Wall_North{side}N", geo, 30.05f, Mathf.Min(s * 1.6f, s * 14.1f), Mathf.Max(s * 1.6f, s * 14.1f), 0f, 3f, K.wallMat);
                P.WallX($"Wall_North{side}S", geo, 22.05f, Mathf.Min(s * 10.1f, s * 14.1f), Mathf.Max(s * 10.1f, s * 14.1f), 0f, 3f, K.wallMat);
                P.WallZ($"Wall_North{side}End", geo, s * 14.05f, 22f, 30.1f, 0f, 3f, K.wallMat);
                Slab("South" + side, geo, Mathf.Min(s * 5f, s * 18f), Mathf.Max(s * 5f, s * 18f), -6f, 3.9f, K.tileMat);
                P.WallX($"Wall_South{side}N", geo, 3.95f, Mathf.Min(s * 10.1f, s * 18.1f), Mathf.Max(s * 10.1f, s * 18.1f), 0f, 3f, K.tileMat);
                P.WallX($"Wall_South{side}S", geo, -6.05f, Mathf.Min(s * 5.1f, s * 18.1f), Mathf.Max(s * 5.1f, s * 18.1f), 0f, 3f, K.tileMat);
                P.WallZ($"Wall_South{side}End", geo, s * 18.05f, -6.1f, 4f, 0f, 3f, K.tileMat);
            }
            K.HingedDoor("Door_Observation", l, K.V(-1.55f, 0f, 26f), -90f, DoorLock.Unlocked, null, true);
            K.HingedDoor("Door_Servers", l, K.V(1.55f, 0f, 26f), 90f, DoorLock.Unlocked, null, true);
            K.HingedDoor("Door_Specimen", l, K.V(-5.05f, 0f, 1.5f), -90f, DoorLock.Unlocked, null, true);
            K.HingedDoor("Door_MedBay", l, K.V(5.05f, 0f, 1.5f), 90f, DoorLock.Unlocked, null, true);
            K.Sign(l, "OBSERVATION  -  WEST LOCK-OUT", K.V(-1.48f, 2.45f, 26f), -90f, 22, Red);
            K.Sign(l, "SERVERS  -  EAST LOCK-OUT", K.V(1.48f, 2.45f, 26f), 90f, 22, Red);
            K.Sign(l, "SPECIMEN LAB  -  SOUTH LOCK-OUT", K.V(-4.98f, 2.45f, 1.5f), -90f, 22, Red);
            K.Sign(l, "MED BAY", K.V(4.98f, 2.45f, 1.5f), 90f, 26, Cold);

            // --- Observation (memory) -> west override
            Transform obs = P.Group("Observation", l);
            for (int i = 0; i < 3; i++)
            {
                Table(obs, -5.5f - i * 2.6f, 23f, 2f, 0.8f, K.paintMat);
                K.Block("Monitor", obs, K.V(-5.5f - i * 2.6f, 1.05f, 22.8f), new Vector3(0.7f, 0.5f, 0.1f), K.darkMat);
                K.Visual(PrimitiveType.Cube, obs, K.V(-5.5f - i * 2.6f, 1.05f, 22.86f), Vector3.zero, new Vector3(0.6f, 0.4f, 0.01f), i == 1 ? K.redGlow : K.deadLamp);
            }
            K.Block("Cabinet_Obs", obs, K.V(-4f, 1f, 29.6f), new Vector3(3f, 2f, 0.6f), K.paintMat, "Metal");
            K.Lamp("Light_Obs", obs, K.V(-8f, 2.75f, 26f), Cold, 1.2f, 8f, true, true, true);
            MemoryPanel west = PuzzleKit.Memory("Puzzle_WestLockout", obs, K.V(-14f, 0f, 26f), -90f, "WEST LOCK-OUT  -  REPEAT THE PATTERN",
                new[] { 3, 5, 6 }, "West lock-out cleared. The bolt lever is live.");
            K.Monster("Stalker", obs, K.V(-11f, 0f, 28.6f), 90f, false).name = "Stalker_Observation";

            // --- Server room (router) -> east override
            Transform servers = P.Group("Servers", l);
            foreach (float z in new[] { 24f, 28f })
                for (int i = 0; i < 4; i++)
                {
                    float x = 4.4f + i * 2f;
                    K.Block("Rack", servers, K.V(x, 1.05f, z), new Vector3(1.2f, 2.1f, 0.8f), K.darkMat, "Metal");
                    for (int n = 0; n < 4; n++)
                        K.Visual(PrimitiveType.Cube, servers, K.V(x - 0.4f + n * 0.25f, 0.6f + (n * 7 + i * 3) % 5 * 0.28f, z + (z < 26f ? 0.41f : -0.41f)), Vector3.zero,
                            new Vector3(0.05f, 0.03f, 0.02f), (n + i) % 3 == 0 ? K.redGlow : K.greenGlow);
                }
            K.Lamp("Light_Servers", servers, K.V(8f, 2.75f, 26f), Sick, 1.1f, 8f, true, true, true);
            RouterPanel east = PuzzleKit.Router("Puzzle_EastLockout", servers, K.V(14f, 0f, 26f), 90f, "EAST LOCK-OUT", "LILI/ILLL/LILI/ILIL", 3, 0,
                new Color(1f, 0.3f, 0.9f), "The circuit closes. East lock-out cleared.");
            K.Monster("Crawler", servers, K.V(11.6f, 0f, 29.3f), -90f, true).name = "Crawler_Servers";

            // --- Specimen lab (order of waking) -> south override; the order is in the med bay
            Transform lab = P.Group("SpecimenLab", l);
            for (int i = 0; i < 4; i++)
            {
                Transform tank = P.Group("Tank_" + i, lab);
                tank.position = K.V(-8f - i * 2.6f, 0f, -4.9f);
                K.Prim(PrimitiveType.Cylinder, tank, new Vector3(0f, 0.15f, 0f), Vector3.zero, new Vector3(1.3f, 0.15f, 1.3f), K.rustMat, true);
                K.Prim(PrimitiveType.Cylinder, tank, new Vector3(0f, 1.25f, 0f), Vector3.zero, new Vector3(1.2f, 0.95f, 1.2f), K.glassMat, true);
                K.Prim(PrimitiveType.Cylinder, tank, new Vector3(0f, 2.3f, 0f), Vector3.zero, new Vector3(1.3f, 0.12f, 1.3f), K.rustMat, false);
                K.Visual(PrimitiveType.Capsule, tank, new Vector3(0f, 1.1f, 0f), new Vector3(15f, 40f * i, 20f), new Vector3(0.4f, 0.55f, 0.35f), K.fleshMat);
                K.Visual(PrimitiveType.Sphere, tank, new Vector3(-0.1f, 1.65f, 0.05f), Vector3.zero, Vector3.one * 0.28f, K.fleshMat);
            }
            K.Lamp("Light_TankGlow", lab, K.V(-12f, 1.4f, -4f), new Color(0.35f, 1f, 0.75f), 1f, 6f, false, true, false);
            Table(lab, -11f, 0f, 3f, 1.1f, K.liftMat);
            K.Lamp("Light_Lab", lab, K.V(-11.5f, 2.75f, 0f), Cold, 1.1f, 8f, true, true, true);
            SequencePanel south = PuzzleKit.Sequence("Puzzle_SouthLockout", lab, K.V(-18f, 0f, -1f), -90f, "SOUTH LOCK-OUT  -  ORDER OF WAKING",
                new[] { "HEART", "LUNGS", "EYES", "SPINE", "TONGUE" }, new[] { 2, 1, 4, 3, 0 }, "South lock-out cleared. Behind you, something taps on the glass.");
            K.Monster("Crawler", lab, K.V(-15.8f, 0f, 2.6f), 90f, true).name = "Crawler_Specimen";

            // --- Med bay
            Transform med = P.Group("MedBay", l);
            for (int i = 0; i < 4; i++)
            {
                float x = 7.6f + i * 2.8f;
                K.Block("Bed", med, K.V(x, 0.4f, -4.8f), new Vector3(1f, 0.2f, 2.1f), K.paperMat);
                K.Block("BedFrame", med, K.V(x, 0.15f, -4.8f), new Vector3(0.9f, 0.3f, 1.9f), K.rustMat, "Metal");
                if (i < 3) K.Block("Screen", med, K.V(x + 1.4f, 0.95f, -4.8f), new Vector3(0.05f, 1.9f, 2f), K.paperMat);
            }
            Table(med, 14f, 3.3f, 2.4f, 0.8f, K.paintMat);
            K.NoteFlat("Note_Order", med, K.V(13.6f, 0.805f, 3.3f), -10f, NoteAsset("Note_L4_Order"));
            Light medLight = K.Lamp("Light_Med", med, K.V(11.5f, 2.75f, 0f), Cold, 1.2f, 8f, true, true, true);
            K.Monster("Stalker", med, K.V(16.6f, 0f, -2.4f), -45f, true).name = "Stalker_MedBay";
            Scare("Scare_MedBay", med, K.V(7.4f, 1.2f, 1.2f), new Vector3(1f, 2.4f, 4f), K.V(16f, 1f, -5f), new[] { medLight }, 16f, 8f);

            Lockout(west, "Override_West", "Locked out. Clear the west lock-out in Observation, off the entry corridor.");
            Lockout(east, "Override_East", "Locked out. Clear the east lock-out in the server room, off the entry corridor.");
            Lockout(south, "Override_South", "Locked out. Clear the south lock-out in the specimen lab next door.");

            Transform items = P.Group("Pickups", l);
            K.Place("Ammo_Smg", items, K.V(-8.7f, 0.8f, 23.1f), 0f);
            K.Place("Medkit", items, K.V(-6.2f, 0.02f, 29.5f), 0f);
            K.Place("Ammo_Shells", items, K.V(13.3f, 0.02f, 22.8f), 0f);
            K.Place("BatteryPickup", items, K.V(2.4f, 0.02f, 29.4f), 0f);
            K.Place("Ammo_Magnum", items, K.V(-10.4f, 0.8f, 0.35f), 0f);
            K.Place("Ammo_Flares", items, K.V(-17.4f, 0.02f, 3.2f), 0f);
            K.Place("Medkit", items, K.V(14.6f, 0.8f, 3.3f), 0f);
            K.Place("Medkit", items, K.V(17.4f, 0.02f, 3.3f), 0f);
            K.Place("Ammo_Pistol", items, K.V(6f, 0.02f, -5.4f), 0f);
            K.AddCheckpoint(l, "sublevel6_entry", K.V(0f, 0f, 27.6f), 180f, new Vector3(2.8f, 2.4f, 0.6f));
            K.AddCheckpoint(l, "sublevel6_lab", K.V(-6.2f, 0f, 1.5f), -90f, new Vector3(1.6f, 2.4f, 0.8f));

            AmbienceMixer mixer = Mixer();
            Transform zones = P.Group("Ambience", l);
            K.Zone("Zone_Observation", zones, K.V(-7.8f, 1.5f, 26f), new Vector3(12.2f, 3f, 7.7f), "Ambience/LampBuzz", 0.4f, mixer, 0.5f, null);
            K.Zone("Zone_Servers", zones, K.V(7.8f, 1.5f, 26f), new Vector3(12.2f, 3f, 7.7f), "Ambience/ElectricBuzz", 0.25f, mixer, 0.5f, null);
            K.Zone("Zone_Specimen", zones, K.V(-11.5f, 1.5f, -1f), new Vector3(12.8f, 3f, 9.7f), "Ambience/Drips", 0.5f, mixer, 0.4f, null);
            K.Zone("Zone_MedBay", zones, K.V(11.5f, 1.5f, -1f), new Vector3(12.8f, 3f, 9.7f), "Ambience/VentWind", 0.4f, mixer, 0.5f, null);
        }

        private static void Lockout(PuzzlePanel panel, string lever, string message)
        {
            var sw = GameObject.Find("Phase12_Content")?.transform.Find("Sublevel6/" + lever)?.GetComponent<StateSwitch>();
            if (sw == null) { Debug.LogError("[Phase 17] " + lever + " not found."); return; }
            Phase6GameLoopBuilder.Set(sw, ("lockedOut", true), ("lockedMessage", message), ("lockedClip", SoundBuilder.Load("Puzzle/Missing")));
            UnityEventTools.AddPersistentListener(PuzzleKit.Solved(panel), sw.Release);
        }

        // ============================================================================ pieces

        private static Vector3 Hole(float centre) => new Vector3(centre, DoorW, DoorH);

        /// <summary>Floor and ceiling of a 3 m high room.</summary>
        internal static void Slab(string name, Transform p, float x0, float x1, float z0, float z1, Material floor, string tag = null)
        {
            Vector3 centre = K.V((x0 + x1) * 0.5f, 0f, (z0 + z1) * 0.5f), size = new Vector3(x1 - x0, 0.1f, z1 - z0);
            K.Block("Floor_" + name, p, centre + Vector3.down * 0.05f, size, floor, tag);
            K.Block("Ceiling_" + name, p, centre + Vector3.up * 3.05f, size, K.ceilingMat);
        }

        /// <summary>
        /// Swaps a wall of the original level 1 (made by Phases 4-5, outside this chain) for a copy
        /// with doorways. The original is only switched off, so running this again works the same.
        /// </summary>
        private static void CutWallZ(Transform geo, Transform level, string wall, params Vector3[] holes)
        {
            Transform t = level.Find(wall);
            if (t == null) { Debug.LogError($"[Phase 17] {wall} not found: no doorway there."); return; }
            Vector3 c = t.position, s = t.localScale;
            P.WallZ("Cut_" + wall, geo, c.x, c.z - s.z * 0.5f, c.z + s.z * 0.5f, 0f, 3f, t.GetComponent<MeshRenderer>().sharedMaterial, holes);
            t.gameObject.SetActive(false);
        }

        /// <summary>Widens this level's RuntimeNavMesh box so monsters can use the new rooms.</summary>
        private static void GrowNavMesh(Vector3 offset, float width)
        {
            foreach (RuntimeNavMesh nav in Object.FindObjectsByType<RuntimeNavMesh>(FindObjectsInactive.Include))
            {
                if (Mathf.Abs(nav.transform.position.x - K.OX) > 25f) continue;
                Vector3 size = new SerializedObject(nav).FindProperty("size").vector3Value;
                size.x = width;
                Phase6GameLoopBuilder.Set(nav, ("size", size));
                nav.transform.position = new Vector3(K.OX + offset.x, nav.transform.position.y, nav.transform.position.z);
                return;
            }
            Debug.LogError($"[Phase 17] No RuntimeNavMesh near x {K.OX}.");
        }

        internal static void InsertObjective(ObjectiveData objective, string before)
        {
            var gm = Object.FindAnyObjectByType<GameManager>();
            SerializedProperty arr = new SerializedObject(gm).FindProperty("objectives");
            var list = new List<Object>();
            for (int i = 0; i < arr.arraySize; i++) list.Add(arr.GetArrayElementAtIndex(i).objectReferenceValue);
            list.Remove(objective);
            int at = list.FindIndex(o => o != null && o.name == before);
            list.Insert(at < 0 ? list.Count : at, objective);
            Phase6GameLoopBuilder.SetArray(gm, "objectives", list.ToArray());
        }

        private static void Phase17Enable(PuzzlePanel panel, GameObject target) =>
            UnityEventTools.AddBoolPersistentListener(PuzzleKit.Solved(panel), target.SetActive, true);

        private static Door FindDoor(string path)
        {
            int slash = path.IndexOf('/');
            Door door = GameObject.Find(path.Substring(0, slash))?.transform.Find(path.Substring(slash + 1))?.GetComponent<Door>();
            if (door == null) Debug.LogError("[Phase 17] Door not found: " + path);
            return door;
        }

        private static void Move(string path, Vector3 position)
        {
            int slash = path.IndexOf('/');
            Transform t = GameObject.Find(path.Substring(0, slash))?.transform.Find(path.Substring(slash + 1));
            if (t == null) Debug.LogError("[Phase 17] Not found: " + path);
            else t.position = position;
        }

        internal static AmbienceMixer Mixer() => Object.FindAnyObjectByType<AmbienceMixer>();

        private static NoteData NoteAsset(string file) => AssetDatabase.LoadAssetAtPath<NoteData>("Assets/_Project/Settings/Notes/" + file + ".asset");

        private static GameObject Hum(Transform parent, Vector3 position, float range)
        {
            var go = new GameObject("MachineHum");
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            AudioSource s = K.Audio3D(go, range);
            s.clip = SoundBuilder.Load("Ambience/GeneratorHum");
            s.loop = true;
            s.playOnAwake = true;
            s.volume = 0.6f;
            go.SetActive(false);
            return go;
        }

        private static void Scare(string name, Transform parent, Vector3 centre, Vector3 size, Vector3 noise, Light[] lights, float fear, float noiseRadius)
        {
            var go = new GameObject(name);
            go.layer = 2;
            go.transform.SetParent(parent, false);
            go.transform.position = centre;
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = size;
            var sting = go.AddComponent<AudioSource>();
            sting.playOnAwake = false;
            sting.spatialBlend = 0f;
            Transform point = K.Node("NoisePoint", go.transform, noise);
            var scare = go.AddComponent<ScareEvent>();
            Phase6GameLoopBuilder.Set(scare, ("trigger", ScareTrigger.OnEnter), ("delay", 0.5f), ("sting", SoundBuilder.Load("Scares/Sting_1")),
                ("stingSource", sting), ("worldClip", SoundBuilder.Load("Scares/Bang")), ("worldClipPoint", point),
                ("flickerTime", 1.5f), ("showTime", 0f), ("fear", fear), ("cameraShake", 0.2f), ("noiseRadius", noiseRadius));
            Phase6GameLoopBuilder.SetArray(scare, "flickerLights", lights);
        }

        private static void Table(Transform p, float x, float z, float w, float d, Material m)
        {
            string tag = m == K.woodMat ? null : "Metal";
            K.Block("TableTop", p, K.V(x, 0.77f, z), new Vector3(w, 0.06f, d), m, tag);
            foreach (float sx in new[] { -1f, 1f })
                foreach (float sz in new[] { -1f, 1f })
                    K.Block("TableLeg", p, K.V(x + sx * (w * 0.5f - 0.06f), 0.37f, z + sz * (d * 0.5f - 0.06f)), new Vector3(0.07f, 0.74f, 0.07f), m, tag);
        }

        internal static void Shelf(Transform p, float x, float z, float length, bool alongZ)
        {
            Vector3 Size(float l, float h, float d) => alongZ ? new Vector3(d, h, l) : new Vector3(l, h, d);
            Vector3 Offset(float along, float across) => alongZ ? new Vector3(across, 0f, along) : new Vector3(along, 0f, across);
            foreach (float a in new[] { -1f, 0f, 1f })
                foreach (float s in new[] { -0.24f, 0.24f })
                    K.Block("Upright", p, K.V(x, 1.1f, z) + Offset(a * (length * 0.5f - 0.05f), s), new Vector3(0.05f, 2.2f, 0.05f), K.rustMat, "Metal");
            foreach (float y in new[] { 0.35f, 1.1f, 1.85f }) K.Block("Board", p, K.V(x, y, z), Size(length, 0.05f, 0.55f), K.rustMat, "Metal");
            for (int i = 0; i < (int)(length / 0.75f); i++)
            {
                if ((i * 5 + (int)(x + z)) % 4 == 0) continue;
                float s = 0.3f + 0.12f * Mathf.Abs(Mathf.Sin(i * 1.9f + x)), y = (i % 3) switch { 0 => 0.375f, 1 => 1.125f, _ => 1.875f };
                K.Block("Box", p, K.V(x, y + s * 0.5f, z) + Offset(-length * 0.5f + 0.45f + i * 0.75f, 0f), Size(s * 1.2f, s, s), K.woodMat);
            }
        }

        private static void Bunk(Transform p, float x, float z)
        {
            foreach (float y in new[] { 0.4f, 1.45f })
            {
                K.Block("BunkFrame", p, K.V(x, y, z), new Vector3(0.95f, 0.08f, 1.9f), K.rustMat, "Metal");
                K.Block("Mattress", p, K.V(x, y + 0.11f, z), new Vector3(0.88f, 0.14f, 1.82f), K.paperMat);
            }
            foreach (float sx in new[] { -0.46f, 0.46f })
                foreach (float sz in new[] { -0.92f, 0.92f })
                    K.Block("BunkPost", p, K.V(x + sx, 0.9f, z + sz), new Vector3(0.05f, 1.8f, 0.05f), K.rustMat, "Metal");
        }

        private static void Machine(Transform p, float x, float z, float w, float d)
        {
            K.Block("Machine_Base", p, K.V(x, 0.12f, z), new Vector3(w + 0.3f, 0.24f, d + 0.3f), K.floorMat);
            K.Block("Machine_Body", p, K.V(x, 0.84f, z), new Vector3(w, 1.2f, d), K.paintMat, "Metal");
            K.Block("Machine_Top", p, K.V(x - w * 0.15f, 1.65f, z), new Vector3(w * 0.55f, 0.42f, d * 0.7f), K.rustMat, "Metal");
            K.Visual(PrimitiveType.Cylinder, p, K.V(x + w * 0.35f, 2.2f, z), Vector3.zero, new Vector3(0.22f, 0.8f, 0.22f), K.pipeMat);
            K.Visual(PrimitiveType.Cylinder, p, K.V(x + w * 0.2f, 0.95f, z + d * 0.5f), new Vector3(90f, 0f, 0f), new Vector3(0.7f, 0.06f, 0.7f), K.darkMat);
        }

        internal static void Crates(Transform p, float x, float z)
        {
            K.Block("Crate_A", p, K.V(x, 0.5f, z), new Vector3(1f, 1f, 1f), K.woodMat);
            K.Block("Crate_B", p, K.V(x - 1.05f, 0.4f, z + 0.1f), new Vector3(0.8f, 0.8f, 0.8f), K.woodMat);
            K.Block("Crate_C", p, K.V(x - 0.1f, 1.3f, z), new Vector3(0.6f, 0.6f, 0.6f), K.woodMat);
        }
    }
}
