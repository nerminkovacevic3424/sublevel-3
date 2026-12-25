using System.Collections.Generic;
using System.Linq;
using HorrorGame.Core;
using HorrorGame.Environment;
using HorrorGame.Events;
using HorrorGame.Interaction;
using HorrorGame.Items;
using HorrorGame.Combat;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;
using K = HorrorGame.EditorTools.Phase11LevelBuilder;
using Object = UnityEngine.Object;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// One-click setup for Phase 12 (levels 3-4 + story): menu Horror > Build Phase 12 Levels 3-4.
    /// Runs Phases 6-11 first, then:
    /// - Level 2's lower lift rides on down instead of ending the game.
    /// - Level 3 "Sublevel 5 - Pumping Station" (x+120): an electrified flooded hall (cut the
    ///   power in the junction room), a pressure-valve puzzle that drains the hall, a pit with
    ///   the lift override key - and what was waiting under the water.
    /// - Level 4 "Sublevel 6 - Containment Core" (x+180): three wings with containment
    ///   overrides, then call the surface elevator and survive 75 seconds until it arrives.
    ///   Riding it up is the real ending.
    /// - Six story notes, eight objectives, the key item.
    /// Reuses the Phase 11 level kit (walls, doors, lamps, monsters, pickups).
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Phase12StoryBuilder
    {
        private const string Title = "Phase 12 builder";
        private const string ObjectivesDir = "Assets/_Project/Settings/Objectives";
        private const float L3 = 120f, L4 = 180f;

        private static Material waterMat, coreMat, warnMat;

        [MenuItem("Horror/Build Phase 12 Levels 3-4", priority = 11)]
        [MenuItem("Tools/Horror/Build Phase 12 Levels 3-4", priority = 11)]
        [MenuItem("Assets/Horror/Build Phase 12 Levels 3-4", priority = 11)]
        public static void Build()
        {
            if (!Run()) return;
            EditorUtility.DisplayDialog(Title,
                "Done! The MainMenu scene is open - press Play.\n\n" +
                "Level 2's lower lift now continues down:\n" +
                "  SUBLEVEL 5 - cut the power, solve the pressure valves, drain the pit, take the key\n" +
                "  SUBLEVEL 6 - disable three containment overrides, call the elevator, survive.\n\n" +
                "If you re-run an earlier phase builder, run this one again afterwards.",
                "OK");
        }

        internal static bool Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(Title, "Stop Play mode first, then run the builder again.", "OK");
                return false;
            }
            if (!Phase11LevelBuilder.Run()) return false;
            try
            {
                EditorUtility.DisplayProgressBar(Title, "Story data...", 0.2f);
                SoundBuilder.EnsureGenerated();
                Phase6GameLoopBuilder.InitUi();
                K.LoadMaterials();
                waterMat = Water();
                coreMat = K.Glow("L4_Core", new Color(0.12f, 0.85f, 0.3f));
                warnMat = K.Lit("L3_Warning", new Color(0.85f, 0.6f, 0.08f), 0.2f, 0.4f);

                ObjectiveData objBreakers = Load("Obj_6_Breakers");
                ObjectiveData objExit2 = Load("Obj_7_LowerLift");
                if (objBreakers == null || objExit2 == null) return false;
                objExit2.text = "Get through the shutter and take the lower lift down";
                EditorUtility.SetDirty(objExit2);

                ObjectiveData o31 = K.Objective("Obj_8_CutPower", "The water is live. Cut the power to the pump hall");
                ObjectiveData o32 = K.Objective("Obj_9_Drain", "Start the filter plant to unlock pump control, then drain the hall");
                ItemData key = K.Item("Key_LiftOverride", "Lift override key", "A heavy brass key on a lanyard. Opens the Sublevel 5 service lift.");
                ObjectiveData o33 = K.Objective("Obj_10_Key", "Find the lift override key in the drained pit");
                o33.completeOnItem = key;
                EditorUtility.SetDirty(o33);
                ObjectiveData o34 = K.Objective("Obj_11_Lift3", "Take the lift down to the core");
                ObjectiveData o41 = K.Objective("Obj_12_Overrides", "Draw the three bolts that hold the last door: west, east and south");
                ObjectiveData o42 = K.Objective("Obj_13_Call", "Call the surface elevator from the south wing");
                ObjectiveData o43 = K.Objective("Obj_14_Survive", "Survive until the elevator arrives");
                ObjectiveData o44 = K.Objective("Obj_15_Escape", "Escape to the surface");
                Notes();
                K.RefreshDatabase();

                EditorUtility.DisplayProgressBar(Title, "Building Sublevels 5 and 6...", 0.5f);
                var scene = EditorSceneManager.OpenScene(Phase6GameLoopBuilder.GameScenePath, OpenSceneMode.Single);
                GameObject old = GameObject.Find("Phase12_Content");
                if (old != null) Object.DestroyImmediate(old);
                Transform root = new GameObject("Phase12_Content").transform;

                // --- Level 3
                K.OX = L3;
                Transform l3 = Group("Sublevel5", root);
                Door arrive3 = Cab("ArrivalLift", l3, K.V(0f, 0f, 30f), 0f, DoorLock.Jammed, "The lift won't move.", null);
                LinkLevel2(root, arrive3, objBreakers, objExit2);
                Transform depart3 = BuildLevel3(l3, key, o31, o32, out Door lift3Door);

                // --- Level 4
                K.OX = L4;
                Transform l4 = Group("Sublevel6", root);
                Door arrive4 = Cab("ArrivalLift", l4, K.V(0f, 0f, 30f), 0f, DoorLock.Jammed, "The lift won't move.", null);
                LiftRideAt("LiftRide_3to4", root, depart3.position + depart3.forward * 1.15f + Vector3.up * 1.1f, lift3Door, depart3,
                    arrive4, arrive4.transform, o33, o34, "sublevel6_arrival");
                BuildLevel4(l4, o41, o42, o43, o44);
                K.OX = 60f;

                K.SetObjectives(new[] { o31, o32, o33, o34, o41, o42, o43, o44 });
                var hd = new HashSet<Material> { K.floorMat, K.wallMat, K.tileMat, K.ceilingMat, K.plateMat, K.rustMat, K.paintMat, K.woodMat, K.liftMat, K.doorMat, K.pipeMat };
                int textured = BoxUvMesher.Apply("Phase1_Test_Levels34",
                    root.GetComponentsInChildren<MeshRenderer>(true).Where(r => hd.Contains(r.sharedMaterial)));
                int ids = Phase6GameLoopBuilder.AssignSaveIds();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                EditorSceneManager.OpenScene(Phase6GameLoopBuilder.MenuScenePath, OpenSceneMode.Single);
                AssetDatabase.SaveAssets();
                Debug.Log($"[Phase 12] Sublevels 5 and 6 built ({textured} textured blocks, {ids} saveable objects).");
            }
            finally
            {
                K.OX = 60f;
                EditorUtility.ClearProgressBar();
            }
            return true;
        }

        private static ObjectiveData Load(string name)
        {
            var o = AssetDatabase.LoadAssetAtPath<ObjectiveData>(ObjectivesDir + "/" + name + ".asset");
            if (o == null) EditorUtility.DisplayDialog(Title, $"Objective {name} is missing. Run the Phase 11 builder first.", "OK");
            return o;
        }

        // ============================================================================
        // Story
        // ============================================================================

        private static void Notes()
        {
            K.Note("Note_L3_PumpLog", "Pump station log",
                "Day 3 of the flood. Sublevel 5 is under half a metre of water and the main feeder cable is down in it. " +
                "Anything that wades in gets cooked.\n\nCutoff lever is here in the junction room. Pull it and the hall goes " +
                "dark - lights and cable are on the same circuit. Your choice: drown in the dark or fry in the light.\n\n" +
                "Drain controls are in the control room, west side of the hall.\n\n- R. Okafor, maintenance");
            K.Note("Note_L3_Chart", "Pressure manifold - operating chart",
                "DRAIN PUMP INTERLOCK\n\nThe manifold has three valves (A, B, C) and three gauges. Each valve feeds TWO gauges:\n" +
                "  Gauge A reads valve A + valve C\n  Gauge B reads valve B + valve A\n  Gauge C reads valve C + valve B\n\n" +
                "The drain pumps engage only when ALL THREE needles sit in the GREEN band.\n\n" +
                "Each turn of a wheel moves it one quarter. Four quarters and it's back where it started.");
            K.Note("Note_L3_Letter", "A letter, never sent",
                "Danny,\n\nI found a file about you in Hale's office. It was years ago. I put it back and I never told you, and I've been ashamed of that every day since.\n\nIf I'd told you, you would know not to answer. So I'm telling you now: if anything down here ever says your name, don't answer it. Not even once. Not even if it's me.\n\nI'll give you this tomorrow. I will. I say that every night.\n\nLook after the dog.\n\n- Tom");
            K.Note("Note_L4_Journal", "Dr. Hale - private journal",
                "Entry 212. The specimens are not separate animals. When one is hurt, the others in the tanks flinch. " +
                "They share something - a nervous system with no body, and the Core is its heart.\n\nEntry 219. The board " +
                "wants it 'contained'. You cannot contain a thing that is already everywhere down here.\n\nEntry 220. " +
                "I've stopped dreaming in my own voice.");
            K.Note("Note_L4_Protocol", "Containment protocol 9",
                "IN THE EVENT OF A CORE BREACH:\n\n1. Three overrides close the Core in: one on Sublevel 4, one on 5, one on 6. A bare palm on the plate, for as long as it takes.\n\n2. The plates reject changed flesh. Nothing that lives down there can open them again.\n\n3. The LAST ONE CLOSES FROM INSIDE. The door beside the Core is then held by three bolts (WEST, EAST and SOUTH wings).\n\n4. The surface elevator stays dead while the last override is closed.\n\nNOTE: the elevator climbs from the deep shaft and takes approximately 75 seconds. The call alarm cannot be silenced.\n\n(Below, in ballpoint:)\nInside? Who is supposed to be INSIDE?");
            K.Note("Note_L4_Final", "Final entry",
                "If you made it this far you've seen what they are.\n\nI'm going to call the elevator. I'm going to stand " +
                "with my back to that door and I am not going to look at the Core while I wait.\n\nWhoever finds this: " +
                "don't look at it either. And when the doors open - don't wait for anyone.");
        }

        // ============================================================================
        // Level 2 -> 3
        // ============================================================================

        private static void LinkLevel2(Transform root, Door arrive3, ObjectiveData objBreakers, ObjectiveData objExit2)
        {
            Transform lobby = GameObject.Find("Phase11_Content")?.transform.Find("Lobby");
            if (lobby == null) { Debug.LogWarning("[Phase 12] Phase11_Content/Lobby not found."); return; }
            Transform ending = lobby.Find("EndingTrigger_LowerLift");
            if (ending != null) Object.DestroyImmediate(ending.gameObject);
            Door lower = lobby.Find("Door_LowerLift")?.GetComponent<Door>();
            Vector3 anchorPos = new Vector3(60f, 0f, -6.05f);
            var anchor = new GameObject("DepartAnchor_L2").transform;
            anchor.SetParent(root, false);
            anchor.SetPositionAndRotation(anchorPos, Quaternion.Euler(0f, 180f, 0f));
            LiftRideAt("LiftRide_2to3", root, new Vector3(60f, 1.1f, -7.2f), lower, anchor, arrive3, arrive3.transform,
                objBreakers, objExit2, "sublevel5_arrival");
        }

        internal static void LiftRideAt(string name, Transform root, Vector3 triggerPos, Door departDoor, Transform departAnchor,
            Door arriveDoor, Transform arriveAnchor, ObjectiveData required, ObjectiveData completes, string checkpointId)
        {
            var go = new GameObject(name);
            go.layer = 2;
            go.transform.SetParent(root, false);
            go.transform.position = triggerPos;
            go.transform.rotation = departAnchor.rotation;
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(1.2f, 2f, 0.8f);
            var audio = go.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 0f;
            Phase6GameLoopBuilder.Set(go.AddComponent<LiftRide>(), ("requiredObjective", required), ("completesObjective", completes),
                ("departDoor", departDoor), ("departAnchor", departAnchor), ("arriveDoor", arriveDoor), ("arriveAnchor", arriveAnchor),
                ("checkpointId", checkpointId), ("audioSource", audio),
                ("departClip", SoundBuilder.Load("Events/LiftDepart")), ("travelClip", SoundBuilder.Load("Events/LiftTravel")),
                ("arriveClip", SoundBuilder.Load("Events/LiftArrive")));
        }

        // ============================================================================
        // Level 3: Sublevel 5 - Pumping Station (origin x 120)
        // ============================================================================
        //   corridor z 22-30 (+ junction room east), pump hall x -9..9 z 4..22 (5 m tall,
        //   flooded, pit x -3..3 z 8..14 3 m deep with a ramp on its east side), control room
        //   west, floodgate in the pit's south wall -> tunnel (y -3) -> lower lift at z 1.

        private static Transform BuildLevel3(Transform l3, ItemData key, ObjectiveData o31, ObjectiveData o32, out Door liftDoor)
        {
            Transform geo = Group("Geometry", l3);
            // Entry corridor
            Room("Corridor", geo, -1.6f, 1.6f, 22f, 30f, 0f, 3f, K.floorMat);
            WallX("Wall_CorrN", geo, 30.05f, -1.6f, 1.6f, 0f, 3f, K.wallMat, new Vector3(0f, 1.1f, 2.2f));
            WallZ("Wall_CorrW", geo, -1.55f, 22f, 30f, 0f, 3f, K.wallMat);
            WallZ("Wall_CorrE", geo, 1.55f, 22f, 30f, 0f, 3f, K.wallMat, new Vector3(26f, 1.1f, 2.2f));
            // Junction room
            Room("Junction", geo, 1.6f, 7.6f, 23f, 29f, 0f, 3f, K.plateMat, "Metal");
            WallX("Wall_JuncN", geo, 29.05f, 1.6f, 7.7f, 0f, 3f, K.wallMat);
            WallX("Wall_JuncS", geo, 22.95f, 1.6f, 7.7f, 0f, 3f, K.wallMat);
            WallZ("Wall_JuncE", geo, 7.65f, 23f, 29f, 0f, 3f, K.wallMat);
            // Pump hall: floor around the pit, tall walls
            K.Block("Floor_HallN", geo, K.V(0f, -0.05f, 18f), new Vector3(18f, 0.1f, 8f), K.floorMat);
            K.Block("Floor_HallS", geo, K.V(0f, -0.05f, 6f), new Vector3(18f, 0.1f, 4f), K.floorMat);
            K.Block("Floor_HallW", geo, K.V(-6f, -0.05f, 11f), new Vector3(6f, 0.1f, 6f), K.floorMat);
            K.Block("Floor_HallE", geo, K.V(6f, -0.05f, 11f), new Vector3(6f, 0.1f, 6f), K.floorMat);
            K.Block("Ceiling_Hall", geo, K.V(0f, 5.05f, 13f), new Vector3(18.2f, 0.1f, 18.2f), K.ceilingMat);
            WallX("Wall_HallN", geo, 22.05f, -9.1f, 9.1f, 0f, 5f, K.wallMat, new Vector3(0f, 3.2f, 3f));
            WallX("Wall_HallS", geo, 3.95f, -9.1f, 9.1f, 0f, 5f, K.wallMat);
            WallZ("Wall_HallW", geo, -9.05f, 4f, 22f, 0f, 5f, K.wallMat, new Vector3(13f, 1.1f, 2.2f));
            WallZ("Wall_HallE", geo, 9.05f, 4f, 22f, 0f, 5f, K.wallMat, new Vector3(13f, 1.1f, 2.2f)); // filter plant (Phase 17)
            for (float x = -7f; x <= 7f; x += 3.5f) // roof beams
                K.Block("Beam_" + x, geo, K.V(x, 4.8f, 13f), new Vector3(0.3f, 0.4f, 18f), K.rustMat, "Metal");
            foreach (float z in new[] { 6f, 20f }) // big pipes along the hall
                K.Visual(PrimitiveType.Cylinder, geo, K.V(8.4f, 1.4f, z), new Vector3(90f, 0f, 0f), new Vector3(0.6f, 1.6f, 0.6f), K.pipeMat);
            K.Visual(PrimitiveType.Cylinder, geo, K.V(8.5f, 3.6f, 13f), new Vector3(90f, 0f, 0f), new Vector3(0.45f, 9f, 0.45f), K.pipeMat);
            // The pit and its ramp
            K.Block("Pit_Floor", geo, K.V(0f, -3.05f, 11f), new Vector3(6f, 0.1f, 6f), K.floorMat);
            WallZ("Pit_W", geo, -3.05f, 8f, 14f, -3f, 3f, K.wallMat);
            WallZ("Pit_E", geo, 3.05f, 8f, 14f, -3f, 3f, K.wallMat);
            WallX("Pit_N", geo, 14.05f, -3.1f, 3.1f, -3f, 3f, K.wallMat);
            WallX("Pit_S", geo, 7.95f, -3.1f, 3.1f, -3f, 3f, K.wallMat, new Vector3(0f, 1.3f, 2.2f));
            float rampLen = Mathf.Sqrt(36f + 9f), rampAngle = -Mathf.Atan2(3f, 6f) * Mathf.Rad2Deg;
            GameObject ramp = K.Block("Pit_Ramp", geo, K.V(2.3f, -1.6f, 11f), new Vector3(1.4f, 0.2f, rampLen), K.plateMat, "Metal");
            ramp.transform.rotation = Quaternion.Euler(rampAngle, 0f, 0f);
            // Railings around the pit (gap at the top of the ramp).
            K.Block("Rail_PitN", geo, K.V(-0.7f, 0.5f, 14.05f), new Vector3(4.6f, 1f, 0.08f), K.rustMat, "Metal");
            K.Block("Rail_PitS", geo, K.V(0f, 0.5f, 7.95f), new Vector3(6.1f, 1f, 0.08f), K.rustMat, "Metal");
            K.Block("Rail_PitW", geo, K.V(-3.05f, 0.5f, 11f), new Vector3(0.08f, 1f, 6.1f), K.rustMat, "Metal");
            K.Block("Rail_PitE", geo, K.V(3.05f, 0.5f, 11f), new Vector3(0.08f, 1f, 6.1f), K.rustMat, "Metal");
            K.Sign(l3, "DANGER  -  LIVE WATER  -  CUT POWER IN JUNCTION", K.V(-1.48f, 1.9f, 23.6f), -90f, 18, new Color(1f, 0.3f, 0.2f));
            K.Sign(geo, "DANGER  -  DEEP WATER", K.V(2.3f, 1.25f, 14.1f), 180f, 22, new Color(1f, 0.75f, 0.2f));
            var blocker = new GameObject("WaterBlocker");
            blocker.transform.SetParent(geo, false);
            blocker.transform.position = K.V(2.3f, 1f, 14.15f);
            blocker.AddComponent<BoxCollider>().size = new Vector3(1.5f, 2f, 0.2f);
            // Control room (west)
            Room("Control", geo, -15f, -9.1f, 10f, 16f, 0f, 3f, K.tileMat);
            WallX("Wall_CtrlN", geo, 16.05f, -15.1f, -9.1f, 0f, 3f, K.tileMat, new Vector3(-13.6f, 1.1f, 2.2f)); // pump gallery (Phase 17)
            WallX("Wall_CtrlS", geo, 9.95f, -15.1f, -9.1f, 0f, 3f, K.tileMat);
            WallZ("Wall_CtrlW", geo, -15.05f, 10f, 16f, 0f, 3f, K.tileMat);
            // Tunnel from the floodgate to the lower lift (y -3)
            Room("Tunnel", geo, -1.5f, 1.5f, 1f, 7.9f, -3f, 3f, K.floorMat);
            WallZ("Wall_TunW", geo, -1.55f, 1f, 7.9f, -3f, 3f, K.wallMat);
            WallZ("Wall_TunE", geo, 1.55f, 1f, 7.9f, -3f, 3f, K.wallMat);
            WallX("Wall_TunS", geo, 0.95f, -1.6f, 1.6f, -3f, 3f, K.wallMat, new Vector3(0f, 1.1f, 2.2f));

            // --- Doors
            K.HingedDoor("Door_Junction", l3, K.V(1.55f, 0f, 26f), 90f, DoorLock.Unlocked, null, true);
            K.HingedDoor("Door_Control", l3, K.V(-9.05f, 0f, 13f), -90f, DoorLock.Jammed,
                "Pressure lock. The filter plant across the hall has to run first.", true);
            K.HingedDoor("Door_Floodgate", l3, K.V(0f, -3f, 7.95f), 180f, DoorLock.Jammed,
                "The floodgate is latched. Its release panel is in the turbine room, behind the filter plant.", true);
            K.Sign(l3, "SUBLEVEL 5  -  PUMPING STATION", K.V(0f, 2.62f, 29.98f), 0f, 26, new Color(0.85f, 0.8f, 0.6f));
            K.Sign(l3, "JUNCTION", K.V(1.48f, 2.45f, 26f), 90f, 28, new Color(0.85f, 0.8f, 0.6f));
            K.Sign(l3, "PUMP CONTROL", K.V(-8.98f, 2.5f, 13f), -90f, 28, new Color(0.6f, 0.85f, 1f));

            // --- Lights: hall lamps and the live cable share a circuit; emergency lights come on when it's cut.
            Transform lights = Group("Lights", l3);
            K.Lamp("Light_Corr", lights, K.V(0f, 2.75f, 26f), new Color(1f, 0.85f, 0.65f), 1.2f, 7f, false, true, true);
            K.Lamp("Light_Junction", lights, K.V(4.6f, 2.75f, 26f), new Color(1f, 0.85f, 0.65f), 1.1f, 6f, true, false, true);
            K.Lamp("Light_Control", lights, K.V(-12f, 2.75f, 13f), new Color(0.7f, 0.9f, 1f), 1.2f, 6.5f, true, false, true);
            K.Lamp("Light_Tunnel", lights, K.V(0f, -0.3f, 4f), new Color(0.6f, 1f, 0.7f), 0.8f, 6f, false, true, false);
            var hallLamps = new List<GameObject>();
            foreach (Vector3 p in new[] { K.V(-5f, 4.4f, 18f), K.V(5f, 4.4f, 18f), K.V(-5f, 4.4f, 7f), K.V(5f, 4.4f, 7f) })
                hallLamps.Add(K.Lamp("Light_Hall", lights, p, new Color(1f, 0.9f, 0.75f), 2.2f, 11f, p.z > 15f && p.x < OXL(3), false, true).gameObject);
            var emergency = new List<GameObject>();
            foreach (Vector3 p in new[] { K.V(-8.8f, 3.5f, 13f), K.V(8.8f, 3.5f, 13f), K.V(0f, 3.5f, 21.8f) })
            {
                Light red = K.Lamp("Light_Emergency", lights, p, new Color(1f, 0.1f, 0.05f), 1.4f, 9f, false, true, false);
                K.Visual(PrimitiveType.Cube, red.transform, Vector3.zero, Vector3.zero, new Vector3(0.15f, 0.1f, 0.15f), K.redGlow);
                red.gameObject.SetActive(false);
                emergency.Add(red.gameObject);
            }

            // --- Water, the live cable, and the electrified zone
            Transform waterRoot = Group("Flood", l3);
            GameObject water = GameObject.CreatePrimitive(PrimitiveType.Cube);
            water.name = "Water";
            Object.DestroyImmediate(water.GetComponent<Collider>());
            water.transform.SetParent(waterRoot, false);
            water.transform.position = K.V(0f, 0.3f, 13f);
            water.transform.localScale = new Vector3(18f, 0.1f, 18f);
            water.GetComponent<MeshRenderer>().sharedMaterial = waterMat;
            water.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            var live = new GameObject("LiveWater");
            live.layer = 2;
            live.transform.SetParent(waterRoot, false);
            live.transform.position = K.V(0f, 0.25f, 13f);
            var liveBox = live.AddComponent<BoxCollider>();
            liveBox.isTrigger = true;
            liveBox.size = new Vector3(18f, 0.5f, 18f);
            var buzz = live.AddComponent<AudioSource>();
            buzz.clip = SoundBuilder.Load("Ambience/ElectricBuzz");
            buzz.loop = true;
            buzz.playOnAwake = true;
            buzz.spatialBlend = 1f;
            buzz.rolloffMode = AudioRolloffMode.Linear;
            buzz.maxDistance = 22f;
            buzz.volume = 0.6f;
            var zap = live.AddComponent<AudioSource>();
            zap.playOnAwake = false;
            zap.clip = SoundBuilder.Load("Ambience/ElectricBuzz");
            Phase6GameLoopBuilder.Set(live.AddComponent<DamageZone>(), ("damagePerTick", 12f), ("tickInterval", 0.4f), ("tickSound", zap), ("hurtsMonsters", false));
            GameObject cable = new GameObject("LiveCable");
            cable.transform.SetParent(waterRoot, false);
            cable.transform.position = K.V(-6f, 0.4f, 19f);
            K.Visual(PrimitiveType.Cylinder, cable.transform, new Vector3(0f, 1.6f, 0.6f), new Vector3(30f, 0f, 0f), new Vector3(0.08f, 1.8f, 0.08f), K.darkMat);
            K.Visual(PrimitiveType.Sphere, cable.transform, Vector3.zero, Vector3.zero, Vector3.one * 0.18f, K.Glow("L3_Spark", new Color(1.5f, 2.5f, 6f)));
            Light spark = K.Lamp("SparkLight", cable.transform, cable.transform.position + Vector3.up * 0.2f, new Color(0.5f, 0.7f, 1f), 2.5f, 8f, false, true, false);
            spark.name = "SparkLight";

            // --- Junction: the cutoff lever
            Transform junction = Group("Junction", l3);
            var objectsOff = new List<GameObject>(hallLamps) { live, cable };
            var ambush = new List<GameObject>();
            GameObject stalker = K.Monster("Stalker", junction, K.V(-6f, 0f, 6f), 0f, true);
            stalker.name = "Stalker_Hall";
            stalker.SetActive(false);
            ambush.Add(stalker);
            foreach (Vector3 p in new[] { K.V(6f, 0f, 9f), K.V(-7f, 0f, 20f) })
            {
                GameObject c = K.Monster("Crawler", junction, p, 180f, true);
                c.SetActive(false);
                ambush.Add(c);
            }
            StateSwitch cutoff = Lever("PowerCutoff", junction, K.V(7.6f, 0f, 26f), 90f, "Pull cutoff",
                "The hall goes black. The buzzing stops... and something splashes in the dark.",
                emergency.Concat(ambush).ToArray(), objectsOff.ToArray());
            Completer(cutoff.gameObject, Phase6GameLoopBuilder.GetEvent(cutoff, "onSwitched"), o31);
            K.NoteFlat("Note_PumpLog", junction, K.V(4.2f, 0.905f, 28.4f), 15f, NoteAsset("Note_L3_PumpLog"));
            K.Block("Bench_Junction", junction, K.V(4.4f, 0.45f, 28.5f), new Vector3(2.2f, 0.9f, 0.7f), K.rustMat, "Metal");
            for (int i = 0; i < 3; i++) // electrical cabinets
                K.Block("Cabinet_" + i, junction, K.V(7.25f, 1.1f, 23.6f + i * 0.9f), new Vector3(0.6f, 2.2f, 0.8f), K.paintMat, "Metal");

            // --- Control room: valves and gauges, the chart
            Transform control = Group("ControlRoom", l3);
            WaterLevel drain = DrainSetup(waterRoot, water.transform, blocker, l3, out GameObject brute);
            ValvePuzzle valves = Valves(control, K.V(-15f, 0f, 13f), drain, o32);
            K.Block("Desk_Control", control, K.V(-11f, 0.4f, 15.5f), new Vector3(2f, 0.8f, 0.8f), K.paintMat, "Metal");
            K.NoteFlat("Note_Chart", control, K.V(-11.3f, 0.805f, 15.4f), -10f, NoteAsset("Note_L3_Chart"));

            // --- Pit bottom: a body, the key, a letter
            Transform pit = Group("Pit", l3);
            Body(pit, K.V(-1.6f, -3f, 9.5f), 30f);
            KeyPickup("Key_LiftOverride", pit, K.V(-1.1f, -2.97f, 9.9f), key);
            K.NoteFlat("Note_Letter", pit, K.V(-2.1f, -2.995f, 10.3f), 40f, NoteAsset("Note_L3_Letter"));

            // --- The lower lift: needs the key
            Transform anchor = new GameObject("DepartAnchor_L3").transform;
            anchor.SetParent(l3, false);
            anchor.SetPositionAndRotation(K.V(0f, -3f, 0.95f), Quaternion.Euler(0f, 180f, 0f));
            liftDoor = Cab("LowerLift", l3, anchor.position, 180f, DoorLock.Keycard, "Locked. It needs the lift override key.", key);
            K.Sign(l3, "SERVICE LIFT  -  OVERRIDE KEY REQUIRED", K.V(0f, -0.55f, 1.02f), 180f, 20, new Color(1f, 0.75f, 0.4f));

            // --- Loot, checkpoints, ambience, navmesh
            Transform items = Group("Pickups", l3);
            K.Place("Ammo_Shells", items, K.V(3.7f, 0.9f, 28.3f), 20f);
            K.Place("BatteryPickup", items, K.V(2.2f, 0.02f, 23.5f), 0f);
            K.Place("Medkit", items, K.V(5.2f, 0.02f, 23.5f), 0f);
            K.Place("Ammo_Pistol", items, K.V(-10.6f, 0.8f, 15.5f), 0f);
            K.Place("Ammo_Smg", items, K.V(-14.4f, 0.02f, 10.5f), 30f);
            K.Place("Ammo_Magnum", items, K.V(1f, -2.98f, 12.8f), 0f);
            K.Place("Ammo_Flares", items, K.V(-1f, -2.98f, 3f), 0f);
            K.Place("Medkit", items, K.V(1f, -2.98f, 2f), 0f);
            K.Place("Ammo_Shells", items, K.V(-8.3f, 0.02f, 4.6f), 0f);
            Transform cps = Group("Checkpoints", l3);
            K.AddCheckpoint(cps, "sublevel5_control", K.V(-9.9f, 0f, 13f), -90f, new Vector3(1f, 2.4f, 1.1f));
            K.AddCheckpoint(cps, "sublevel5_tunnel", K.V(0f, -3f, 6.6f), 180f, new Vector3(3f, 2.4f, 0.6f));
            Transform zones = Group("Ambience", l3);
            var mixer = Object.FindAnyObjectByType<AmbienceMixer>();
            K.Zone("Zone_Hall", zones, K.V(0f, 1f, 13f), new Vector3(18f, 8f, 18f), "Ambience/Drips", 0.55f, mixer, 0.45f, null);
            K.Zone("Zone_Corridor", zones, K.V(3f, 1.5f, 26f), new Vector3(9f, 3f, 8f), "Ambience/LowDrone", 0.4f, mixer, 0.6f, null);
            K.Zone("Zone_Control", zones, K.V(-12f, 1.5f, 13f), new Vector3(6f, 3f, 6f), "Ambience/FacilityHum", 0.35f, mixer, 0.6f, null);
            K.Zone("Zone_Tunnel", zones, K.V(0f, -1.5f, 4.5f), new Vector3(3f, 3f, 7f), "Ambience/VentWind", 0.5f, mixer, 0.4f, null);
            NavMesh(l3, K.V(-3f, 1f, 15f), new Vector3(26f, 9f, 34f));
            return anchor;
        }

        /// <summary>The draining: water lowers, the ramp blocker goes, and the Brute that was under the water wakes.</summary>
        private static WaterLevel DrainSetup(Transform waterRoot, Transform water, GameObject blocker, Transform l3, out GameObject brute)
        {
            var go = new GameObject("DrainPumps");
            go.transform.SetParent(waterRoot, false);
            go.transform.position = K.V(0f, 0f, 4.5f);
            var src = go.AddComponent<AudioSource>();
            src.clip = SoundBuilder.Load("Ambience/Drain");
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = 0.4f;
            src.maxDistance = 40f;
            brute = K.Monster("Brute", l3, K.V(0f, -3f, 10.6f), 0f, true);
            brute.name = "Brute_Pit";
            brute.SetActive(false);
            var level = go.AddComponent<WaterLevel>();
            Phase6GameLoopBuilder.Set(level, ("water", water), ("drainedY", -3.4f), ("duration", 10f), ("drainSource", src));
            Phase6GameLoopBuilder.SetArray(level, "disableWhenDrained", new Object[] { blocker });
            UnityEventTools.AddBoolPersistentListener(Phase6GameLoopBuilder.GetEvent(level, "onDrained"), brute.SetActive, true);
            return level;
        }

        private static ValvePuzzle Valves(Transform parent, Vector3 wallPoint, WaterLevel drain, ObjectiveData objective)
        {
            // On the west wall, facing east (local +x = +z = the player's right).
            var go = new GameObject("ValveManifold");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(wallPoint + new Vector3(0.05f, 0f, 0f), Quaternion.Euler(0f, -90f, 0f));
            K.Visual(PrimitiveType.Cube, go.transform, new Vector3(0f, 1.55f, -0.03f), Vector3.zero, new Vector3(2.4f, 1.9f, 0.05f), K.paintMat);
            K.Visual(PrimitiveType.Cylinder, go.transform, new Vector3(0f, 1.05f, -0.12f), new Vector3(0f, 0f, 90f), new Vector3(0.14f, 1.2f, 0.14f), K.pipeMat);
            AudioSource audio = K.Audio3D(go, 14f);
            var puzzle = go.AddComponent<ValvePuzzle>();
            var wheels = new List<Object>();
            var needles = new List<Object>();
            Material face = K.Lit("L3_GaugeFace", new Color(0.85f, 0.83f, 0.75f), 0f, 0.6f);
            Material needleMat = K.Glow("L3_Needle", new Color(2.5f, 0.15f, 0.1f));
            string[] names = { "A", "B", "C" };
            for (int i = 0; i < 3; i++)
            {
                float x = -0.75f + i * 0.75f;
                // Valve
                var valveGo = new GameObject("Valve_" + names[i]);
                valveGo.transform.SetParent(go.transform, false);
                valveGo.transform.localPosition = new Vector3(x, 1.05f, -0.3f);
                valveGo.AddComponent<BoxCollider>().size = new Vector3(0.45f, 0.45f, 0.2f);
                K.Visual(PrimitiveType.Cylinder, valveGo.transform, new Vector3(0f, 0f, 0.12f), new Vector3(90f, 0f, 0f), new Vector3(0.08f, 0.12f, 0.08f), K.pipeMat);
                Transform wheel = new GameObject("Wheel").transform;
                wheel.SetParent(valveGo.transform, false);
                K.Visual(PrimitiveType.Cylinder, wheel, Vector3.zero, new Vector3(90f, 0f, 0f), new Vector3(0.38f, 0.015f, 0.38f), K.redGlow == null ? K.rustMat : K.Lit("L3_ValveRed", new Color(0.55f, 0.07f, 0.05f), 0.4f, 0.5f));
                K.Visual(PrimitiveType.Cube, wheel, new Vector3(0f, 0f, -0.02f), Vector3.zero, new Vector3(0.36f, 0.035f, 0.03f), K.rustMat);
                K.Visual(PrimitiveType.Cube, wheel, new Vector3(0f, 0f, -0.02f), Vector3.zero, new Vector3(0.035f, 0.36f, 0.03f), K.rustMat);
                K.Visual(PrimitiveType.Cube, wheel, new Vector3(0f, 0.16f, -0.04f), Vector3.zero, new Vector3(0.05f, 0.05f, 0.03f), K.amberGlow); // marker
                Phase6GameLoopBuilder.Set(valveGo.AddComponent<ValveWheel>(), ("puzzle", puzzle), ("index", i), ("prompt", "Turn valve " + names[i]));
                wheels.Add(wheel);
                Text(go.transform, "Valve " + names[i], new Vector3(x, 0.72f, -0.06f), 0.002f, 26, new Color(0.9f, 0.85f, 0.7f));

                // Gauge
                var gauge = new GameObject("Gauge_" + names[i]).transform;
                gauge.SetParent(go.transform, false);
                gauge.localPosition = new Vector3(x, 2.0f, -0.07f);
                K.Visual(PrimitiveType.Cylinder, gauge, Vector3.zero, new Vector3(90f, 0f, 0f), new Vector3(0.42f, 0.02f, 0.42f), face);
                Transform band = new GameObject("GreenBand").transform;
                band.SetParent(gauge, false);
                band.localPosition = new Vector3(0f, 0f, -0.025f);
                band.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(70f, -70f, 2f / 3f));
                K.Visual(PrimitiveType.Cube, band, new Vector3(0f, 0.15f, 0f), Vector3.zero, new Vector3(0.09f, 0.05f, 0.005f), K.greenGlow);
                Transform needle = new GameObject("Needle").transform;
                needle.SetParent(gauge, false);
                needle.localPosition = new Vector3(0f, 0f, -0.035f);
                K.Visual(PrimitiveType.Cube, needle, new Vector3(0f, 0.08f, 0f), Vector3.zero, new Vector3(0.015f, 0.16f, 0.006f), needleMat);
                needles.Add(needle);
                Text(go.transform, "Gauge " + names[i], new Vector3(x, 2.3f, -0.06f), 0.002f, 24, new Color(0.9f, 0.85f, 0.7f));
            }
            Text(go.transform, "DRAIN PUMP MANIFOLD - ALL NEEDLES TO GREEN", new Vector3(0f, 2.42f, -0.06f), 0.0022f, 26, new Color(1f, 0.75f, 0.4f));
            Phase6GameLoopBuilder.Set(puzzle, ("audioSource", audio), ("turnClip", HorrorSounds.Clip("PipeTurn_2")),
                ("solvedClip", SoundBuilder.Load("Puzzle/Solved")));
            Phase6GameLoopBuilder.SetArray(puzzle, "wheels", wheels.ToArray());
            Phase6GameLoopBuilder.SetArray(puzzle, "needles", needles.ToArray());
            UnityEvent ev = Phase6GameLoopBuilder.GetEvent(puzzle, "onSolved");
            UnityEventTools.AddPersistentListener(ev, drain.Drain);
            Completer(go, ev, objective);
            return puzzle;
        }

        // ============================================================================
        // Level 4: Sublevel 6 - Containment Core (origin x 180)
        // ============================================================================
        //   corridor z 22-30, core hall x -10..10 z 4..22 (6 m), west and east wings (z 9-17),
        //   south wing x -5..5 z -6..4 with the surface elevator in its south wall.

        private static void BuildLevel4(Transform l4, ObjectiveData o41, ObjectiveData o42, ObjectiveData o43, ObjectiveData o44)
        {
            Transform geo = Group("Geometry", l4);
            Room("Corridor", geo, -1.6f, 1.6f, 22f, 30f, 0f, 3f, K.plateMat, "Metal");
            WallX("Wall_CorrN", geo, 30.05f, -1.6f, 1.6f, 0f, 3f, K.wallMat, new Vector3(0f, 1.1f, 2.2f));
            WallZ("Wall_CorrW", geo, -1.55f, 22f, 30f, 0f, 3f, K.wallMat, new Vector3(26f, 1.1f, 2.2f)); // observation (Phase 17)
            WallZ("Wall_CorrE", geo, 1.55f, 22f, 30f, 0f, 3f, K.wallMat, new Vector3(26f, 1.1f, 2.2f));  // server room (Phase 17)
            Room("CoreHall", geo, -10f, 10f, 4f, 22f, 0f, 6f, K.floorMat);
            WallX("Wall_HallN", geo, 22.05f, -10.1f, 10.1f, 0f, 6f, K.wallMat, new Vector3(0f, 3.2f, 3f));
            WallX("Wall_HallS", geo, 3.95f, -10.1f, 10.1f, 0f, 6f, K.wallMat, new Vector3(0f, 2f, 2.6f));
            WallZ("Wall_HallW", geo, -10.05f, 4f, 22f, 0f, 6f, K.wallMat, new Vector3(13f, 2f, 2.6f));
            WallZ("Wall_HallE", geo, 10.05f, 4f, 22f, 0f, 6f, K.wallMat, new Vector3(13f, 2f, 2.6f));
            foreach (string side in new[] { "W", "E" })
            {
                float s = side == "W" ? -1f : 1f;
                float x0 = side == "W" ? -20f : 10.1f, x1 = side == "W" ? -10.1f : 20f;
                Room("Wing" + side, geo, x0, x1, 9f, 17f, 0f, 3f, K.tileMat);
                WallX("Wall_Wing" + side + "N", geo, 17.05f, x0, x1, 0f, 3f, K.tileMat);
                WallX("Wall_Wing" + side + "S", geo, 8.95f, x0, x1, 0f, 3f, K.tileMat);
                WallZ("Wall_Wing" + side + "End", geo, s * 20.05f, 9f, 17f, 0f, 3f, K.tileMat);
            }
            Room("WingS", geo, -5f, 5f, -6f, 3.9f, 0f, 3f, K.plateMat, "Metal");
            WallZ("Wall_WingSW", geo, -5.05f, -6f, 3.9f, 0f, 3f, K.wallMat, new Vector3(1.5f, 1.1f, 2.2f)); // specimen lab (Phase 17)
            WallZ("Wall_WingSE", geo, 5.05f, -6f, 3.9f, 0f, 3f, K.wallMat, new Vector3(1.5f, 1.1f, 2.2f)); // med bay (Phase 17)
            WallX("Wall_WingSS", geo, -6.05f, -5.1f, 5.1f, 0f, 3f, K.wallMat, new Vector3(0f, 1.6f, 2.4f));

            // The Core: a pulsing column behind a railing.
            Transform core = Group("Core", l4);
            K.Visual(PrimitiveType.Cylinder, core, K.V(0f, 3f, 13f), Vector3.zero, new Vector3(4.2f, 3f, 4.2f), coreMat);
            K.Prim(PrimitiveType.Cylinder, core, K.V(0f, 0.25f, 13f), Vector3.zero, new Vector3(5.4f, 0.25f, 5.4f), K.rustMat, true);
            K.Prim(PrimitiveType.Cylinder, core, K.V(0f, 5.8f, 13f), Vector3.zero, new Vector3(5.4f, 0.2f, 5.4f), K.rustMat, false);
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI / 6f;
                K.Block("CoreRail_" + i, core, K.V(Mathf.Cos(a) * 3.6f, 0.5f, 13f + Mathf.Sin(a) * 3.6f), new Vector3(0.08f, 1f, 1.9f), K.rustMat, "Metal")
                    .transform.rotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f);
                K.Visual(PrimitiveType.Cylinder, core, K.V(Mathf.Cos(a) * 2.25f, 5.3f, 13f + Mathf.Sin(a) * 2.25f), new Vector3(0f, 0f, 20f),
                    new Vector3(0.12f, 1.2f, 0.12f), K.pipeMat);
            }
            Light coreLight = K.Lamp("CoreLight", core, K.V(0f, 3f, 13f), new Color(0.45f, 1f, 0.55f), 4f, 16f, true, true, false);
            coreLight.shadows = LightShadows.Soft;

            // --- Doors and signs
            K.Sign(l4, "SUBLEVEL 6  -  CONTAINMENT CORE", K.V(0f, 2.62f, 29.98f), 0f, 26, new Color(0.85f, 0.8f, 0.6f));
            K.Sign(l4, "WEST CONTAINMENT", K.V(-9.98f, 2.9f, 13f), -90f, 28, new Color(1f, 0.45f, 0.35f));
            K.Sign(l4, "EAST CONTAINMENT", K.V(9.98f, 2.9f, 13f), 90f, 28, new Color(1f, 0.45f, 0.35f));
            K.Sign(l4, "SOUTH WING  -  SURFACE ELEVATOR", K.V(0f, 2.9f, 4.02f), 180f, 26, new Color(0.6f, 1f, 0.7f));

            // --- Lights
            Transform lights = Group("Lights", l4);
            K.Lamp("Light_Corr", lights, K.V(0f, 2.75f, 26f), new Color(1f, 0.85f, 0.65f), 1f, 7f, false, true, true);
            foreach (Vector3 p in new[] { K.V(-7f, 5.4f, 19f), K.V(7f, 5.4f, 19f), K.V(-7f, 5.4f, 7f), K.V(7f, 5.4f, 7f) })
                K.Lamp("Light_Hall", lights, p, new Color(1f, 0.85f, 0.7f), 2f, 12f, false, p.x < OXL(4), true);
            K.Lamp("Light_WingW", lights, K.V(-15f, 2.75f, 13f), new Color(1f, 0.3f, 0.25f), 1.2f, 8f, true, true, true);
            K.Lamp("Light_WingE", lights, K.V(15f, 2.75f, 13f), new Color(1f, 0.3f, 0.25f), 1.2f, 8f, false, true, true);
            K.Lamp("Light_WingS", lights, K.V(0f, 2.75f, -1f), new Color(0.7f, 1f, 0.75f), 1.4f, 9f, true, false, true);

            // --- The elevator console and the override switches
            Transform south = Group("SouthWing", l4);
            Door elevator = Cab("SurfaceElevator", l4, K.V(0f, 0f, -6.05f), 180f, DoorLock.Jammed,
                "Dead. It gets no power while the last override is closed.", null, wide: true);
            var consoleGo = new GameObject("ElevatorConsole");
            consoleGo.transform.SetParent(south, false);
            consoleGo.transform.SetPositionAndRotation(K.V(2.6f, 0f, -5.95f), Quaternion.Euler(0f, 180f, 0f));
            K.Visual(PrimitiveType.Cube, consoleGo.transform, new Vector3(0f, 0.55f, -0.15f), Vector3.zero, new Vector3(1f, 1.1f, 0.3f), K.paintMat);
            K.Visual(PrimitiveType.Cube, consoleGo.transform, new Vector3(0f, 1.5f, -0.02f), Vector3.zero, new Vector3(1f, 0.55f, 0.04f), K.paintMat);
            K.Visual(PrimitiveType.Cube, consoleGo.transform, new Vector3(0f, 1.12f, -0.18f), new Vector3(-30f, 0f, 0f), new Vector3(0.9f, 0.05f, 0.4f), K.darkMat);
            var lamps = new List<Object>();
            for (int i = 0; i < 3; i++)
            {
                GameObject lamp = K.Visual(PrimitiveType.Cube, consoleGo.transform, new Vector3(-0.25f + i * 0.25f, 1.45f, -0.05f), Vector3.zero, new Vector3(0.12f, 0.12f, 0.04f), K.redGlow);
                lamp.name = "OverrideLamp_" + i;
                lamps.Add(lamp.GetComponent<Renderer>());
            }
            Text(consoleGo.transform, "BOLTS   W  -  E  -  S", new Vector3(0f, 1.68f, -0.05f), 0.0022f, 24, new Color(1f, 0.75f, 0.4f));
            AudioSource consoleAudio = K.Audio3D(consoleGo, 25f);

            // Call button: dead until all three overrides are off.
            var hold = new GameObject("HoldOut").AddComponent<HoldOutEvent>();
            hold.transform.SetParent(south, false);
            hold.transform.position = K.V(0f, 1f, -3f);
            AudioSource alarm = K.Audio3D(hold.gameObject, 60f);
            alarm.spatialBlend = 0.3f;
            GameObject deadButton = K.Visual(PrimitiveType.Cylinder, consoleGo.transform, new Vector3(0f, 1.16f, -0.2f), new Vector3(-30f, 0f, 0f), new Vector3(0.14f, 0.03f, 0.14f), K.deadLamp);
            deadButton.name = "CallButton_Dead";
            var callGo = new GameObject("CallButton");
            callGo.transform.SetParent(consoleGo.transform, false);
            callGo.transform.localPosition = new Vector3(0f, 1.16f, -0.2f);
            callGo.AddComponent<BoxCollider>().size = new Vector3(0.3f, 0.2f, 0.3f);
            K.Visual(PrimitiveType.Cylinder, callGo.transform, Vector3.zero, new Vector3(-30f, 0f, 0f), new Vector3(0.14f, 0.03f, 0.14f), K.greenGlow);
            var call = callGo.AddComponent<StateSwitch>();
            Phase6GameLoopBuilder.Set(call, ("prompt", "Call the elevator"), ("audioSource", consoleAudio), ("clip", SoundBuilder.Load("Puzzle/Solved")));
            UnityEvent callEv = Phase6GameLoopBuilder.GetEvent(call, "onSwitched");
            UnityEventTools.AddPersistentListener(callEv, hold.Begin);
            Completer(callGo, callEv, o42);
            callGo.SetActive(false);

            var gate = consoleGo.AddComponent<CounterGate>();
            Phase6GameLoopBuilder.Set(gate, ("target", 3), ("lampOff", K.redGlow), ("lampOn", K.greenGlow), ("audioSource", consoleAudio),
                ("stepClip", SoundBuilder.Load("Puzzle/BreakerFlip")), ("completeClip", SoundBuilder.Load("Puzzle/PowerUp")));
            Phase6GameLoopBuilder.SetArray(gate, "lamps", lamps.ToArray());
            Phase6GameLoopBuilder.SetArray(gate, "enableWhenComplete", new Object[] { callGo });
            Phase6GameLoopBuilder.SetArray(gate, "disableWhenComplete", new Object[] { deadButton });
            Completer(consoleGo, Phase6GameLoopBuilder.GetEvent(gate, "onComplete"), o41);

            // Three overrides, each in its own wing, each guarded.
            Override("Override_West", l4, K.V(-20f, 0f, 13f), -90f, gate);
            Override("Override_East", l4, K.V(20f, 0f, 13f), 90f, gate);
            Override("Override_South", l4, K.V(-5f, 0f, -1.5f), -90f, gate);
            Transform guards = Group("Guards", l4);
            K.Monster("Stalker", guards, K.V(-17.5f, 0f, 15.5f), 90f, false);
            K.Monster("Crawler", guards, K.V(16f, 0f, 10.5f), -90f, true);
            K.Monster("Crawler", guards, K.V(17.5f, 0f, 15.8f), -90f, true);
            K.Monster("Stalker", guards, K.V(-6f, 0f, 9f), 45f, true);
            K.Monster("Crawler", guards, K.V(3f, 0f, -3f), 0f, true);

            // The hold-out waves (inactive until their time comes).
            Transform waves = Group("Waves", l4);
            var spawns = new List<Object>();
            var times = new List<float>();
            void Wave(string type, Vector3 p, float yaw, float t)
            {
                GameObject m = K.Monster(type, waves, p, yaw, true);
                m.SetActive(false);
                spawns.Add(m);
                times.Add(t);
            }
            Wave("Crawler", K.V(-16f, 0f, 11f), 90f, 4f);
            Wave("Crawler", K.V(-16f, 0f, 15f), 90f, 6f);
            Wave("Stalker", K.V(16f, 0f, 13f), -90f, 18f);
            Wave("Crawler", K.V(0f, 0f, 27f), 180f, 30f);
            Wave("Crawler", K.V(0.6f, 0f, 25f), 180f, 32f);
            Wave("Brute", K.V(0f, 0f, 20f), 180f, 45f);
            Wave("Stalker", K.V(-17f, 0f, 13f), 90f, 58f);
            Wave("Crawler", K.V(17f, 0f, 12f), -90f, 62f);
            Phase6GameLoopBuilder.Set(hold, ("duration", 75f), ("elevatorDoor", elevator), ("audioSource", alarm),
                ("alarmLoop", SoundBuilder.Load("Events/Alarm")), ("finishedClip", SoundBuilder.Load("Events/ElevatorArrive")));
            Phase6GameLoopBuilder.SetArray(hold, "spawns", spawns.ToArray());
            var so = new SerializedObject(hold);
            SerializedProperty tp = so.FindProperty("spawnTimes");
            tp.arraySize = times.Count;
            for (int i = 0; i < times.Count; i++) tp.GetArrayElementAtIndex(i).floatValue = times[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            Completer(hold.gameObject, Phase6GameLoopBuilder.GetEvent(hold, "onFinished"), o43);

            // The way out.
            var endGo = new GameObject("EndingTrigger_Surface");
            endGo.layer = 2;
            endGo.transform.SetParent(l4, false);
            endGo.transform.position = K.V(0f, 1.1f, -7.3f);
            var endBox = endGo.AddComponent<BoxCollider>();
            endBox.isTrigger = true;
            endBox.size = new Vector3(1.8f, 2f, 0.8f);
            var endAudio = endGo.AddComponent<AudioSource>();
            endAudio.playOnAwake = false;
            endAudio.spatialBlend = 0f;
            Phase6GameLoopBuilder.Set(endGo.AddComponent<EndingTrigger>(), ("requiredObjective", o43), ("finalObjective", o44),
                ("liftDoor", elevator), ("audioSource", endAudio), ("departClip", SoundBuilder.Load("Events/LiftDepart")));

            // --- Notes, loot, checkpoints, ambience, navmesh
            Transform notes = Group("Notes", l4);
            K.Block("Desk_W", notes, K.V(-18.5f, 0.4f, 9.7f), new Vector3(1.6f, 0.8f, 0.7f), K.paintMat, "Metal");
            K.NoteFlat("Note_Journal", notes, K.V(-18.6f, 0.805f, 9.7f), 10f, NoteAsset("Note_L4_Journal"));
            K.Block("Desk_E", notes, K.V(18.5f, 0.4f, 16.3f), new Vector3(1.6f, 0.8f, 0.7f), K.paintMat, "Metal");
            K.NoteFlat("Note_Protocol", notes, K.V(18.5f, 0.805f, 16.3f), -12f, NoteAsset("Note_L4_Protocol"));
            K.Block("Crate_S", notes, K.V(-3.8f, 0.4f, -4.8f), new Vector3(0.8f, 0.8f, 0.8f), K.woodMat);
            K.NoteFlat("Note_Final", notes, K.V(-3.8f, 0.805f, -4.8f), 25f, NoteAsset("Note_L4_Final"));
            Transform items = Group("Pickups", l4);
            K.Place("Ammo_Shells", items, K.V(-18.2f, 0.8f, 9.6f), 0f);
            K.Place("Medkit", items, K.V(-19.3f, 0.02f, 16.3f), 0f);
            K.Place("Ammo_Smg", items, K.V(18.7f, 0.8f, 16.2f), 0f);
            K.Place("Ammo_Magnum", items, K.V(19.2f, 0.02f, 9.6f), 0f);
            K.Place("BatteryPickup", items, K.V(-8.5f, 0.02f, 21f), 0f);
            K.Place("Medkit", items, K.V(8.5f, 0.02f, 5f), 0f);
            foreach (Vector3 p in new[] { K.V(4.3f, 0.02f, -5f), K.V(4.3f, 0.02f, -4.4f), K.V(-4.3f, 0.02f, 2.8f), K.V(4.3f, 0.02f, 2.8f) })
                K.Place(p.z < 0f ? "Ammo_Shells" : "Ammo_Pistol", items, p, 0f);
            K.Place("Ammo_Flares", items, K.V(-3.2f, 0.82f, -4.8f), 0f);
            K.Place("Medkit", items, K.V(-4.5f, 0.02f, -3.6f), 0f);
            Transform cps = Group("Checkpoints", l4);
            K.AddCheckpoint(cps, "sublevel6_core", K.V(0f, 0f, 21f), 180f, new Vector3(3.2f, 2.4f, 0.6f));
            K.AddCheckpoint(cps, "sublevel6_south", K.V(0f, 0f, 3.2f), 180f, new Vector3(2f, 2.4f, 0.6f));
            Transform zones = Group("Ambience", l4);
            var mixer = Object.FindAnyObjectByType<AmbienceMixer>();
            K.Zone("Zone_Core", zones, K.V(0f, 3f, 13f), new Vector3(20f, 6f, 18f), "Ambience/GeneratorHum", 0.5f, mixer, 0.4f, null);
            K.Zone("Zone_Wings", zones, K.V(0f, 1.5f, 13f), new Vector3(40f, 3f, 8f), "Ambience/LowDrone", 0.45f, mixer, 0.5f, null);
            K.Zone("Zone_South", zones, K.V(0f, 1.5f, -1f), new Vector3(10f, 3f, 10f), "Ambience/VentWind", 0.4f, mixer, 0.5f, null);
            NavMesh(l4, K.V(0f, 2f, 12f), new Vector3(42f, 7f, 42f));
        }

        private static void Override(string name, Transform parent, Vector3 wallPoint, float yaw, CounterGate gate)
        {
            StateSwitch sw = Lever(name, parent, wallPoint, yaw, "Draw the bolt",
                "Somewhere near the Core, a heavy bolt slides back.", null, null);
            UnityEventTools.AddPersistentListener(Phase6GameLoopBuilder.GetEvent(sw, "onSwitched"), gate.Increment);
            K.Sign(parent, "DOOR BOLT", wallPoint + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, 1.95f, -0.06f), yaw, 22, new Color(1f, 0.45f, 0.35f));
        }

        // ============================================================================
        // Pieces
        // ============================================================================

        private static float OXL(int level) => level == 3 ? L3 : L4;

        internal static Transform Group(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        private static NoteData NoteAsset(string file) => AssetDatabase.LoadAssetAtPath<NoteData>("Assets/_Project/Settings/Notes/" + file + ".asset");

        internal static void Completer(GameObject host, UnityEvent ev, ObjectiveData objective)
        {
            var completer = new GameObject("Completer_" + objective.name).AddComponent<ObjectiveCompleter>();
            completer.transform.SetParent(host.transform, false);
            Phase6GameLoopBuilder.Set(completer, ("objective", objective));
            UnityEventTools.AddPersistentListener(ev, completer.Complete);
        }

        internal static void Text(Transform parent, string text, Vector3 localPos, float scale, int size, Color color)
        {
            UnityEngine.UI.Text t = K.WorldText("Label", parent, Vector3.zero, Quaternion.identity, scale, size, color);
            t.transform.parent.localPosition = localPos;
            t.transform.parent.localRotation = Quaternion.identity;
            t.text = text;
        }

        /// <summary>Floor and ceiling of a box-shaped room (base y0, height h).</summary>
        internal static void Room(string name, Transform p, float x0, float x1, float z0, float z1, float y0, float h, Material floor, string tag = null)
        {
            K.Block("Floor_" + name, p, K.V((x0 + x1) * 0.5f, y0 - 0.05f, (z0 + z1) * 0.5f), new Vector3(x1 - x0, 0.1f, z1 - z0), floor, tag);
            K.Block("Ceiling_" + name, p, K.V((x0 + x1) * 0.5f, y0 + h + 0.05f, (z0 + z1) * 0.5f), new Vector3(x1 - x0, 0.1f, z1 - z0), K.ceilingMat);
        }

        /// <summary>A wall along x at z, base y0, height h, with (center x, width, height) openings.</summary>
        internal static void WallX(string name, Transform p, float z, float x0, float x1, float y0, float h, Material m, params Vector3[] holes)
        {
            float cur = x0;
            int i = 0;
            foreach (Vector3 o in holes.OrderBy(o => o.x))
            {
                float a = o.x - o.y * 0.5f, b = o.x + o.y * 0.5f;
                if (a - cur > 0.01f) K.Block($"{name}_{i++}", p, K.V((cur + a) * 0.5f, y0 + h * 0.5f, z), new Vector3(a - cur, h, 0.1f), m);
                if (h - o.z > 0.01f) K.Block($"{name}_Top{i++}", p, K.V(o.x, y0 + (h + o.z) * 0.5f, z), new Vector3(o.y, h - o.z, 0.1f), m);
                cur = b;
            }
            if (x1 - cur > 0.01f) K.Block($"{name}_{i}", p, K.V((cur + x1) * 0.5f, y0 + h * 0.5f, z), new Vector3(x1 - cur, h, 0.1f), m);
        }

        /// <summary>A wall along z at x, base y0, height h, with (center z, width, height) openings.</summary>
        internal static void WallZ(string name, Transform p, float x, float z0, float z1, float y0, float h, Material m, params Vector3[] holes)
        {
            float cur = z0;
            int i = 0;
            foreach (Vector3 o in holes.OrderBy(o => o.x))
            {
                float a = o.x - o.y * 0.5f, b = o.x + o.y * 0.5f;
                if (a - cur > 0.01f) K.Block($"{name}_{i++}", p, K.V(x, y0 + h * 0.5f, (cur + a) * 0.5f), new Vector3(0.1f, h, a - cur), m);
                if (h - o.z > 0.01f) K.Block($"{name}_Top{i++}", p, K.V(x, y0 + (h + o.z) * 0.5f, o.x), new Vector3(0.1f, h - o.z, o.y), m);
                cur = b;
            }
            if (z1 - cur > 0.01f) K.Block($"{name}_{i}", p, K.V(x, y0 + h * 0.5f, (cur + z1) * 0.5f), new Vector3(0.1f, h, z1 - cur), m);
        }

        /// <summary>
        /// A lift cab behind a sliding door at anchor (world), facing yaw (blue axis into the cab).
        /// Same size as the level 1-2 cabs so lift rides line up. wide = a 2.4 m elevator.
        /// </summary>
        internal static Door Cab(string name, Transform parent, Vector3 anchor, float yaw, DoorLock lockMode, string message, ItemData key, bool wide = false)
        {
            var cab = new GameObject(name).transform;
            cab.SetParent(parent, false);
            cab.SetPositionAndRotation(anchor, Quaternion.Euler(0f, yaw, 0f));
            float w = wide ? 2.4f : 1.6f, d = 1.75f, half = w * 0.5f + 0.05f;
            LBlock("Floor", cab, new Vector3(0f, -0.05f, d * 0.5f), new Vector3(w + 0.2f, 0.1f, d), K.plateMat, "Metal");
            LBlock("Ceiling", cab, new Vector3(0f, 2.45f, d * 0.5f), new Vector3(w + 0.2f, 0.1f, d), K.liftMat);
            LBlock("Wall_Back", cab, new Vector3(0f, 1.2f, d), new Vector3(w + 0.2f, 2.5f, 0.1f), K.liftMat);
            LBlock("Wall_L", cab, new Vector3(-half, 1.2f, d * 0.5f), new Vector3(0.1f, 2.5f, d), K.liftMat);
            LBlock("Wall_R", cab, new Vector3(half, 1.2f, d * 0.5f), new Vector3(0.1f, 2.5f, d), K.liftMat);
            LBlock("Handrail", cab, new Vector3(0f, 0.95f, d - 0.1f), new Vector3(w - 0.2f, 0.05f, 0.06f), K.rustMat, "Metal");
            Light lamp = K.Lamp("Lamp", cab, cab.TransformPoint(new Vector3(0f, 2.25f, d * 0.5f)), new Color(1f, 0.85f, 0.6f), 1.3f, 3.5f, false, true, false);
            lamp.name = "Lift_Lamp";
            Door door = K.SlidingDoor("Door_" + name, parent, anchor, yaw, wide ? 1.6f : 1.1f, 2.2f, new Vector3(wide ? -1.7f : -1.2f, 0f, 0f),
                lockMode, message, wide ? "Open elevator" : "Open lift", "Doors/Slide", wide ? 2.2f : 1.5f);
            if (key != null) Phase6GameLoopBuilder.Set(door, ("requiredItem", key), ("lockedMessage", message));
            return door;
        }

        private static GameObject LBlock(string name, Transform parent, Vector3 local, Vector3 size, Material m, string tag = null)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
            if (tag != null) go.tag = tag;
            go.isStatic = true;
            return go;
        }

        /// <summary>A big wall lever (StateSwitch) facing out of the wall at wallPoint.</summary>
        internal static StateSwitch Lever(string name, Transform parent, Vector3 wallPoint, float yaw, string prompt, string message,
            GameObject[] enableWhenOn, GameObject[] disableWhenOn)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(wallPoint, Quaternion.Euler(0f, yaw, 0f));
            K.Visual(PrimitiveType.Cube, go.transform, new Vector3(0f, 1.3f, -0.05f), Vector3.zero, new Vector3(0.45f, 0.75f, 0.08f), K.paintMat);
            K.Visual(PrimitiveType.Cube, go.transform, new Vector3(0f, 1.3f, -0.1f), Vector3.zero, new Vector3(0.1f, 0.55f, 0.04f), K.darkMat);
            GameObject status = K.Visual(PrimitiveType.Cube, go.transform, new Vector3(0f, 1.75f, -0.1f), Vector3.zero, new Vector3(0.08f, 0.08f, 0.03f), K.redGlow);
            Transform lever = new GameObject("Lever").transform;
            lever.SetParent(go.transform, false);
            lever.localPosition = new Vector3(0f, 1.3f, -0.12f);
            K.Visual(PrimitiveType.Cube, lever, new Vector3(0f, 0.17f, -0.03f), Vector3.zero, new Vector3(0.04f, 0.34f, 0.04f), K.rustMat);
            K.Visual(PrimitiveType.Cylinder, lever, new Vector3(0f, 0.34f, -0.03f), new Vector3(0f, 0f, 90f), new Vector3(0.05f, 0.1f, 0.05f), warnMat);
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.35f, -0.15f);
            col.size = new Vector3(0.5f, 0.9f, 0.3f);
            AudioSource audio = K.Audio3D(go, 20f);
            var sw = go.AddComponent<StateSwitch>();
            Phase6GameLoopBuilder.Set(sw, ("prompt", prompt), ("message", message), ("lever", lever),
                ("leverOffEuler", new Vector3(-35f, 0f, 0f)), ("leverOnEuler", new Vector3(145f, 0f, 0f)),
                ("statusLight", status.GetComponent<Renderer>()), ("offMaterial", K.redGlow), ("onMaterial", K.greenGlow),
                ("audioSource", audio), ("clip", SoundBuilder.Load("Puzzle/Lever")));
            if (enableWhenOn != null) Phase6GameLoopBuilder.SetArray(sw, "enableWhenOn", enableWhenOn);
            if (disableWhenOn != null) Phase6GameLoopBuilder.SetArray(sw, "disableWhenOn", disableWhenOn);
            return sw;
        }

        internal static void KeyPickup(string name, Transform parent, Vector3 position, ItemData item)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 35f, 0f));
            Material brass = K.Lit("L3_Brass", new Color(0.8f, 0.6f, 0.25f), 1f, 0.7f);
            K.Visual(PrimitiveType.Cylinder, go.transform, new Vector3(-0.05f, 0.01f, 0f), Vector3.zero, new Vector3(0.06f, 0.008f, 0.06f), brass);
            K.Visual(PrimitiveType.Cube, go.transform, new Vector3(0.03f, 0.01f, 0f), Vector3.zero, new Vector3(0.12f, 0.012f, 0.018f), brass);
            K.Visual(PrimitiveType.Cube, go.transform, new Vector3(0.08f, 0.01f, 0.015f), Vector3.zero, new Vector3(0.015f, 0.012f, 0.025f), brass);
            K.Visual(PrimitiveType.Cube, go.transform, new Vector3(-0.15f, 0.003f, 0.02f), new Vector3(0f, 20f, 0f), new Vector3(0.18f, 0.004f, 0.025f), K.redGlow);
            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(0.35f, 0.1f, 0.2f);
            var glow = new GameObject("Glow").AddComponent<Light>();
            glow.transform.SetParent(go.transform, false);
            glow.transform.localPosition = new Vector3(0f, 0.15f, 0f);
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.75f, 0.35f);
            glow.intensity = 0.6f;
            glow.range = 1.4f;
            glow.shadows = LightShadows.None;
            Phase6GameLoopBuilder.Set(go.AddComponent<ItemPickup>(), ("item", item), ("pickupClip", SoundBuilder.Load("Items/Keycard")));
        }

        /// <summary>A body in overalls, slumped against the pit wall.</summary>
        internal static void Body(Transform parent, Vector3 position, float yaw)
        {
            var go = new GameObject("Body");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            Material overalls = K.Lit("L3_Overalls", new Color(0.18f, 0.22f, 0.28f), 0f, 0.2f);
            Material skin = K.Lit("L3_DeadSkin", new Color(0.42f, 0.4f, 0.36f), 0f, 0.3f);
            K.Visual(PrimitiveType.Capsule, go.transform, new Vector3(0f, 0.45f, -0.1f), new Vector3(-20f, 0f, 0f), new Vector3(0.38f, 0.35f, 0.28f), overalls);
            K.Visual(PrimitiveType.Sphere, go.transform, new Vector3(0.05f, 0.86f, -0.22f), Vector3.zero, Vector3.one * 0.21f, skin);
            K.Visual(PrimitiveType.Capsule, go.transform, new Vector3(-0.12f, 0.12f, 0.35f), new Vector3(90f, 0f, 0f), new Vector3(0.14f, 0.38f, 0.14f), overalls);
            K.Visual(PrimitiveType.Capsule, go.transform, new Vector3(0.14f, 0.12f, 0.33f), new Vector3(90f, 10f, 0f), new Vector3(0.14f, 0.38f, 0.14f), overalls);
            K.Visual(PrimitiveType.Capsule, go.transform, new Vector3(-0.28f, 0.35f, 0.05f), new Vector3(60f, 0f, 20f), new Vector3(0.1f, 0.28f, 0.1f), overalls);
            K.Visual(PrimitiveType.Cylinder, go.transform, new Vector3(0f, 0.002f, 0.1f), Vector3.zero, new Vector3(1.4f, 0.002f, 1.1f), K.Lit("L3_Blood", new Color(0.18f, 0.02f, 0.02f), 0f, 0.8f));
        }

        internal static void NavMesh(Transform parent, Vector3 center, Vector3 size)
        {
            var go = new GameObject("NavMesh");
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            Phase6GameLoopBuilder.Set(go.AddComponent<HorrorGame.AI.RuntimeNavMesh>(), ("size", size));
        }

        private static Material Water()
        {
            const string path = "Assets/_Project/Materials/L3_Water.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetFloat("_Surface", 1f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.SetColor("_BaseColor", new Color(0.09f, 0.13f, 0.11f, 0.82f));
            m.SetFloat("_Smoothness", 0.97f);
            m.SetFloat("_Metallic", 0.1f);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }
    }
}
