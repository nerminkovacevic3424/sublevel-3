using System.Collections.Generic;
using System.Linq;
using HorrorGame.AI;
using HorrorGame.Core;
using HorrorGame.Environment;
using HorrorGame.Events;
using HorrorGame.Interaction;
using HorrorGame.Items;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using K = HorrorGame.EditorTools.Phase11LevelBuilder;
using P = HorrorGame.EditorTools.Phase12StoryBuilder;
using P6 = HorrorGame.EditorTools.Phase6GameLoopBuilder;
using Kit = HorrorGame.EditorTools.Phase25Kit;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// The first tunnels of 1987, between Sublevels 5 and 6. Pitch black: a flashlight shows the way and shows the player
    /// to everything that lives here; the goggles of a dead soldier do only the first. Ends with a blast, a run, and a
    /// wait for the old cage while the Warden comes through the door. The gap in the caved-in tunnel makes the level a ring.
    /// </summary>
    internal static class Phase25Drift
    {
        internal const float OX = 300f;
        internal const string RootName = "Phase25_Drift";

        private static readonly Color Amber = new Color(1f, 0.66f, 0.32f), Red = new Color(1f, 0.16f, 0.1f);
        private static Transform root;

        internal static Material Rock { get; private set; }
        internal static Material Timber { get; private set; }
        internal static Door ArrivalDoor { get; private set; }
        internal static Door LiftDoor { get; private set; }
        internal static EnemyBrain Warden { get; private set; }
        internal static ItemData Goggles;
        internal static ObjectiveData Find, Air, Dynamite, Blast, Bell, Lift;

        internal static ItemData GogglesItem() => Goggles = K.Item("NightVision", "Night vision goggles", "Army issue, green glass, a crack in the left eye. Press N to put them on. They draw on the flashlight's battery, but nothing down here can see their light.");

        internal static ObjectiveData[] Objectives()
        {
            GogglesItem();
            Find = K.Objective("Obj_11b_Goggles", "It is pitch black down here. See what the dead soldier was carrying");
            Find.completeOnItem = Goggles;
            Air = K.Objective("Obj_11c_Air", "The air smells of gas. Get the old fan running");
            Dynamite = K.Objective("Obj_11d_Dynamite", "Find something in the miners' camp that can clear the rockfall");
            Dynamite.completeOnItem = K.Item("Dynamite", "Dynamite", "Four sticks, a detonator, and a fuse shorter than you would like. HARROW 1987.");
            Blast = K.Objective("Obj_11e_Blast", "Blow the rockfall east of the fan. Then get to the station and shut the door behind you");
            Bell = K.Objective("Obj_11f_Bell", "Ring the cage down: the bell code is somewhere in the camp");
            Lift = K.Objective("Obj_11g_DriftLift", "Stay alive until the cage comes. Take it down");
            Lift.closesLevel = true;
            foreach (ObjectiveData o in new[] { Find, Dynamite, Lift }) EditorUtility.SetDirty(o);
            return new[] { Find, Air, Dynamite, Blast, Bell, Lift };
        }

        private static void Materials()
        {
            const string path = "Assets/_Project/Art/Materials/P25_Rock.mat", from = "Assets/_Project/Art/Textures/Drift/";
            Rock = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (Rock == null)
            {
                Rock = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(Rock, path);
            }
            var normal = (TextureImporter)AssetImporter.GetAtPath(from + "rock_face_03_nor_gl.jpg");
            if (normal.textureType != TextureImporterType.NormalMap) { normal.textureType = TextureImporterType.NormalMap; normal.SaveAndReimport(); }
            Rock.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(from + "rock_face_03_diff.jpg"));
            Rock.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(from + "rock_face_03_nor_gl.jpg"));
            Rock.EnableKeyword("_NORMALMAP");
            Rock.SetColor("_BaseColor", new Color(0.6f, 0.62f, 0.66f));
            Rock.SetFloat("_Smoothness", 0.22f);
            EditorUtility.SetDirty(Rock);
            Timber = K.woodMat;
        }

        internal static Transform Build()
        {
            GameObject old = GameObject.Find(RootName);
            if (old != null) Object.DestroyImmediate(old);
            Materials();
            K.OX = OX;
            root = new GameObject(RootName).transform;
            Shell();
            P.NavMesh(root, K.V(0f, 1.5f, 8f), new Vector3(50f, 5f, 52f));
            Furnish();
            Physics.SyncTransforms();
            Play();
            Ambience();
            Kit.Finish(root, "Phase1_Test_Drift");
            int rocks = RockMesher.Apply("Drift", Rock, root);
            Debug.Log($"[Phase 25] The drift has {rocks} blocks of rock.");
            K.OX = 60f;
            return root;
        }

        // ============================================================================ rock

        private static Vector3 Hole(float at, float width) => new Vector3(at, width, 2.55f);

        private static void Shell()
        {
            Transform s = P.Group("Shell", root);
            void Cave(string n, float x0, float x1, float z0, float z1) => Kit.Floor(n, s, x0, x1, z0, z1, Rock, Rock, "Dirt");
            void X(string n, float z, float a, float b, params Vector3[] h) => Kit.X(n, s, z, a, b, Rock, h);
            void Z(string n, float x, float a, float b, params Vector3[] h) => Kit.Z(n, s, x, a, b, Rock, h);
            Cave("Landing", -3f, 3f, 22f, 30f);
            Cave("Main", -1.6f, 1.6f, 4f, 22f);
            Cave("West", -14f, -1.6f, 12f, 15f);
            Cave("Camp", -22f, -14f, 8f, 20f);
            Cave("East", 1.6f, 12f, 16f, 19f);
            Cave("Drill", 12f, 22f, 10f, 24f);
            Cave("Fan", -6f, 6f, -8f, 4f);
            Cave("Passage", 6f, 10f, -8f, -5.5f);
            Cave("Tunnel", 15f, 18f, -4f, 10f);
            Kit.Floor("Station", s, 10f, 20f, -14f, -4f, K.floorMat, K.wallMat, "Concrete");

            X("LandingN", 30f, -3f, 3f, new Vector3(0f, 1.1f, 2.2f));
            X("LandingS", 22f, -3f, 3f, Hole(0f, 2.6f));
            Z("LandingW", -3f, 22f, 30f); Z("LandingE", 3f, 22f, 30f);
            Z("MainW", -1.6f, 4f, 22f, Hole(13.5f, 2.6f)); Z("MainE", 1.6f, 4f, 22f, Hole(17.5f, 2.6f));
            X("WestS", 12f, -14f, -1.6f); X("WestN", 15f, -14f, -1.6f);
            Z("CampE", -14f, 8f, 20f, Hole(13.5f, 2.6f)); Z("CampW", -22f, 8f, 20f); X("CampS", 8f, -22f, -14f); X("CampN", 20f, -22f, -14f);
            X("EastS", 16f, 1.6f, 12f); X("EastN", 19f, 1.6f, 12f);
            Z("DrillW", 12f, 10f, 24f, Hole(17.5f, 2.6f)); Z("DrillE", 22f, 10f, 24f); X("DrillN", 24f, 12f, 22f); X("DrillS", 10f, 12f, 22f, Hole(16.5f, 2.2f));
            X("FanN", 4f, -6f, 6f, Hole(0f, 2.6f)); X("FanS", -8f, -6f, 10f); Z("FanW", -6f, -8f, 4f); Z("FanE", 6f, -8f, 4f, Hole(-6.75f, 2.1f));
            X("PassageN", -5.5f, 6f, 10f);
            Z("TunnelW", 15f, -4f, 10f); Z("TunnelE", 18f, -4f, 10f);
            // The fall in the tunnel: only somebody thin, and desperate, gets through.
            X("Fall", 3f, 15f, 18f, new Vector3(16.5f, 0.5f, 2.2f));
            // The station is cut square and lined with concrete.
            Kit.Z("StationW", s, 10f, -14f, -4f, K.wallMat, Kit.D(-6.75f));
            Kit.Z("StationE", s, 20f, -14f, -4f, K.wallMat);
            Kit.X("StationS", s, -14f, 10f, 20f, K.wallMat, new Vector3(15f, 1.1f, 2.2f));
            Kit.X("StationN", s, -4f, 10f, 20f, K.wallMat, new Vector3(16.5f, 2.2f, 2.4f));

            ArrivalDoor = P.Cab("DriftArrival", root, K.V(0f, 0f, 30f), 0f, DoorLock.Jammed, "It went back up without me.", null);
            LiftDoor = P.Cab("DriftLift", root, K.V(15f, 0f, -14f), 180f, DoorLock.Jammed, "The cage isn't here. There is a bell to call it.", null);
        }

        private static void Furnish()
        {
            Transform f = P.Group("Furniture", root);
            void Put(string m, float x, float z, float yaw, float y = 0f, float scale = 1f, bool solid = true) => Kit.Put(f, m, x, z, yaw, y, scale, solid);
            // Timber sets every few metres, and rails down the middle.
            void Prop(float x, float z, float half, bool alongZ)
            {
                Vector3 Side(float k) => alongZ ? new Vector3(k, 0f, 0f) : new Vector3(0f, 0f, k);
                foreach (float k in new[] { -half, half }) K.Block("Prop", f, K.V(x, 1.3f, z) + Side(k), new Vector3(0.19f, 2.6f, 0.19f), Timber, "Wood");
                K.Block("RoofTimber", f, K.V(x, 2.62f, z), alongZ ? new Vector3(half * 2f + 0.4f, 0.22f, 0.22f) : new Vector3(0.22f, 0.22f, half * 2f + 0.4f), Timber, "Wood");
            }
            foreach (float z in new[] { 5.5f, 8.5f, 11.2f, 15.6f, 20.4f }) Prop(0f, z, 1.32f, true);
            foreach (float x in new[] { -4f, -7.5f, -11f }) Prop(x, 13.5f, 1.25f, false);
            foreach (float x in new[] { 4.5f, 8f, 11f }) Prop(x, 17.5f, 1.25f, false);
            foreach (float z in new[] { -1.8f, 0.8f, 5.6f, 8.4f }) Prop(16.5f, z, 1.25f, true);
            foreach (float x in new[] { -0.38f, 0.38f }) K.Visual(PrimitiveType.Cube, f, K.V(x, 0.05f, 11f), Vector3.zero, new Vector3(0.06f, 0.08f, 33f), K.rustMat);
            for (float z = -5f; z < 27f; z += 0.85f) K.Visual(PrimitiveType.Cube, f, K.V(0f, 0.015f, z), new Vector3(0f, Mathf.Sin(z * 9f) * 3f, 0f), new Vector3(1.15f, 0.06f, 0.2f), Timber);
            foreach (float z in new[] { 17.12f, 17.88f }) K.Visual(PrimitiveType.Cube, f, K.V(7f, 0.05f, z), Vector3.zero, new Vector3(11f, 0.08f, 0.06f), K.rustMat);

            // Lumps that came off the walls, out of everybody's way.
            int k25 = 0;
            foreach ((float x, float z, float size) in new[] { (-2.7f, 22.7f, 0.9f), (2.7f, 25f, 0.7f), (-1.5f, 7f, 0.5f), (1.5f, 9.8f, 0.45f), (-6f, 14.8f, 0.6f), (-9.5f, 12.2f, 0.55f), (-21.5f, 10.8f, 0.9f), (-14.5f, 15.7f, 0.8f), (6.2f, 18.8f, 0.5f), (9.6f, 16.2f, 0.5f), (12.5f, 13f, 1f), (21.4f, 20.6f, 1.2f), (16f, 23.5f, 0.9f), (-5.4f, 3.4f, 0.9f), (5.4f, -0.4f, 0.7f), (-5.4f, -4.4f, 0.7f), (17.6f, 6.8f, 0.6f), (15.3f, 1.6f, 0.7f) })
                RockMesher.Boulder(f, Rock, K.V(x, size * 0.12f, z), size, k25++);

            // landing: the squad that came down before him
            Put("CrateLow", -2.3f, 24f, 85f); Put("AmmoBox", -2.3f, 24f, 60f, 0.42f, 1f, false); Put("Radio", 2.4f, 28.4f, 250f, 0f, 1f, false);
            Put("SoldierLying", 1.6f, 23.8f, 20f, 0f, 1f, false);
            // camp
            Put("Bunk", -21.2f, 18.4f, 90f); Put("Bunk", -21.2f, 15.2f, 90f); Put("TableLow", -18f, 14f, 10f); Put("Bench", -18f, 12.8f, 0f); Put("CrateLong", -15f, 18.9f, 90f); Put("MilitaryCrate", -21.2f, 9.2f, 90f);
            Put("DeadSitting", -21.4f, 12.4f, 90f, 0f, 1f, false); Put("DeadLying", -16.4f, 16.6f, 70f, 0f, 1f, false); Put("Jerrycan", -14.7f, 9f, 40f, 0f, 1f, false); Put("GasMask", -18.4f, 14.1f, 200f, 0.42f, 1f, false); Put("ToolChest", -17.6f, 8.6f, 0f); Put("BarrelA", -19.4f, 8.7f, 0f);
            // drill chamber: the hole they should have left alone
            Put("Compressor", 13.6f, 22.4f, 140f); Put("Motor", 19.6f, 12.2f, 210f); Put("MineCart", 14.2f, 11.6f, 80f); Put("RockB", 21f, 22.8f, 40f); Put("DeadFallen", 18.6f, 21.9f, 200f, 0f, 1f, false); Put("CrateLow", 21f, 14.6f, 90f);
            Transform drill = P.Group("Drill", f);
            K.Block("Rig", drill, K.V(20.2f, 0.55f, 17.5f), new Vector3(2.2f, 1.1f, 1.5f), K.paintMat, "Metal");
            K.Visual(PrimitiveType.Cylinder, drill, K.V(19.9f, 1.5f, 17.5f), new Vector3(0f, 0f, 78f), new Vector3(0.22f, 1.9f, 0.22f), K.rustMat);
            Material skin = K.Lit("P25_Growth", new Color(0.16f, 0.2f, 0.12f), 0f, 0.7f);
            K.Visual(PrimitiveType.Sphere, drill, K.V(21.95f, 1.8f, 17.5f), Vector3.zero, new Vector3(0.5f, 2.5f, 3f), K.Lit("P25_Hollow", Color.black, 0f, 0f));
            for (int i = 0; i < 14; i++)
            {
                float a = i / 14f * 6.283f;
                K.Visual(PrimitiveType.Capsule, drill, K.V(21.75f, 1.75f + Mathf.Sin(a) * 1.2f, 17.5f + Mathf.Cos(a) * 1.5f), new Vector3(a * 57.3f, 0f, 20f), new Vector3(0.24f, 0.5f + 0.2f * Mathf.Sin(i * 5f), 0.2f), skin);
            }
            // fan room
            Put("BigGenerator", -4.4f, -6.4f, 0f, 0f, 0.7f); Put("CrateLong", 5.2f, 1.6f, 90f); Put("DeadSitting", 3.4f, 3.55f, 180f, 0f, 1f, false); Put("Toolbox", 1.7f, 3.4f, 20f, 0f, 1f, false); Put("RockB", -5f, 2.6f, 10f);
            // station
            Put("Bench", 12.6f, -13.4f, 0f); Put("Pallet", 18.6f, -5.2f, 10f); Put("PlasticCrate", 18.6f, -5.2f, 30f, 0.15f); Put("MineCart", 11.6f, -12f, 90f); Put("Locker", 19.6f, -8f, 270f); Put("SoldierSitting", 19.45f, -11.4f, 270f, 0f, 1f, false);
            Kit.Blood(f, K.V(1.6f, 0f, 23.8f), 1.5f); Kit.Blood(f, K.V(-20.8f, 0f, 12.4f), 1.4f); Kit.Blood(f, K.V(18.6f, 0f, 21.6f), 1.6f); Kit.Blood(f, K.V(18.9f, 0f, -11.4f), 1.4f);
            K.Sign(root, "HARROW 1987\nFIRST DRIFT", K.V(-2.93f, 1.9f, 27f), 270f, 30, new Color(0.7f, 0.62f, 0.45f));
            K.Sign(root, "<  CAMP", K.V(-1.52f, 1.85f, 11.3f), 270f, 26, new Color(0.7f, 0.62f, 0.45f));
            K.Sign(root, "DRILL FACE  >", K.V(1.52f, 1.85f, 15.2f), 90f, 26, new Color(0.7f, 0.62f, 0.45f));
            K.Sign(root, "CAGE", K.V(15f, 2.55f, -13.93f), 180f, 34, new Color(0.7f, 0.62f, 0.45f));
        }

        // ============================================================================ what happens

        private static void Play()
        {
            Transform g = P.Group("Game", root);
            Transform dark = K.Node("Dark", g, K.V(0f, 5f, 8f));
            var area = dark.gameObject.AddComponent<DarkArea>();
            var atmosphere = Object.FindAnyObjectByType<AtmosphereController>();
            var usual = AssetDatabase.LoadAssetAtPath<AtmosphereSettings>("Assets/_Project/Settings/AtmosphereSettings.asset");
            const string path = "Assets/_Project/Settings/DriftAtmosphere.asset";
            AtmosphereSettings night = K.LoadOrCreate<AtmosphereSettings>(path);
            EditorUtility.CopySerialized(usual, night);
            night.name = "DriftAtmosphere";
            var so = new SerializedObject(night);
            so.FindProperty("ambientColor").colorValue = new Color(0.012f, 0.012f, 0.014f);
            so.FindProperty("reflectionIntensity").floatValue = 0.05f;
            so.FindProperty("fogColor").colorValue = new Color(0.004f, 0.004f, 0.005f);
            so.FindProperty("fogDensity").floatValue = 0.05f;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(night);
            P6.Set(area, ("size", new Vector3(56f, 20f, 60f)), ("atmosphere", atmosphere), ("dark", night), ("usual", usual));

            // ---- 1. the soldier at the landing
            Kit.Put(g, "SoldierSitting", -2.55f, 26.4f, 90f, 0f, 1f, false);
            Kit.Blood(g, K.V(-2.1f, 0f, 26.4f), 1.5f);
            GameObject eyes = new GameObject("Pickup_Goggles");
            eyes.transform.SetParent(g, false);
            eyes.transform.SetPositionAndRotation(K.V(-1.75f, 0.03f, 25.9f), Quaternion.Euler(0f, 60f, 0f));
            GogglesModel(eyes.transform);
            var box = eyes.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.08f, 0f);
            box.size = new Vector3(0.36f, 0.26f, 0.36f);
            K.Lamp("Glow", eyes.transform, eyes.transform.position + Vector3.up * 0.3f, new Color(0.45f, 1f, 0.5f), 0.8f, 2f, false, false, false).name = "Glow";
            P6.Set(eyes.AddComponent<ItemPickup>(), ("item", Goggles), ("prompt", "Take the night vision goggles"), ("pickupClip", SoundBuilder.Load("Items/Keycard")));
            Kit.Lamp(g, 1.9f, 28.7f, Red, 1.1f, 4.5f, true, false, 0.5f, false);

            // ---- 2. the fan
            RouterPanel air = PuzzleKit.Router("Puzzle_DriftAir", g, K.V(-3.2f, 0f, -7.9f), 180f, "AIR LINE TO THE FAN", "LLILI/ILLLI/LILIL", 1, 1, new Color(0.4f, 1.6f, 2.4f), "The fan coughs, and turns. The air moves for the first time in years.");
            P.Completer(air.gameObject, PuzzleKit.Solved(air), Air);
            Fan(g, air);

            // ---- 3. the camp
            Kit.Item("Pickup_Dynamite", g, -21.2f, 9.2f, Dynamite.completeOnItem, "CardboardBox", 100f, 0.55f, 2f);
            Kit.Note(g, Phase25Story.N("Note_D_Bell"), -17.8f, 14.1f, 20f);
            Kit.Note(g, Phase25Story.N("Note_D_Crew"), -21f, 11.6f, 100f);
            Kit.Note(g, Phase25Story.N("Note_D_Soldier"), -1.9f, 27.2f, 70f);
            Kit.Note(g, Phase25Story.N("Note_D_Drill"), 21.6f, 17.4f, 80f);
            Kit.Lamp(g, -18f, 14f, Amber, 1f, 5f, true, true, 0.95f, false);

            // ---- 4. the rockfall
            Door station = K.HingedDoor("Door_Station", g, K.V(10f, 0f, -6.75f), 90f, DoorLock.Unlocked, "Shut, and it stays shut.", true);
            var blastGo = new GameObject("Rockfall");
            blastGo.transform.SetParent(g, false);
            blastGo.transform.position = K.V(7.4f, 0f, -6.75f);
            var rocks = new List<Object>();
            var solid = new GameObject("Rocks");
            solid.transform.SetParent(blastGo.transform, false);
            var block = solid.AddComponent<BoxCollider>();
            block.center = new Vector3(0.4f, 1.5f, 0f);
            block.size = new Vector3(1.6f, 3f, 2.6f);
            solid.isStatic = false;
            // The floor under the rocks belongs to the NavMesh: they only cut a hole in it while they are there.
            var hole = solid.AddComponent<UnityEngine.AI.NavMeshObstacle>();
            hole.shape = UnityEngine.AI.NavMeshObstacleShape.Box;
            hole.center = block.center;
            hole.size = block.size;
            hole.carving = true;
            hole.carveOnlyStationary = false;
            int n = 0;
            for (int layer = 0; layer < 2; layer++)
                for (int row = 0; row < 4; row++)
                    for (int i = 0; i < 4; i++, n++)
                        RockMesher.Boulder(solid.transform, Rock, blastGo.transform.position + new Vector3(0.05f * row + layer * 0.75f + 0.18f * Mathf.Sin(n * 5f), 0.3f + row * 0.72f, -1.05f + i * 0.7f + (row % 2) * 0.12f), 1.05f + 0.25f * Mathf.Sin(n * 3f), n);
            rocks.Add(solid);
            var rubble = new GameObject("Rubble");
            rubble.transform.SetParent(blastGo.transform, false);
            for (int i = 0; i < 16; i++)
                RockMesher.Boulder(rubble.transform, Rock, blastGo.transform.position + new Vector3(-0.9f + (i * 0.53f) % 2.8f, 0.08f, (i % 2 == 0 ? -1f : 1f) * (0.72f + 0.12f * (i % 4))), 0.3f + 0.07f * (i % 5), i);
            var hit = solid.AddComponent<BoxCollider>(); // where the hand reaches; gone with the rocks
            hit.center = new Vector3(-0.7f, 1.2f, 0f);
            hit.size = new Vector3(0.7f, 1.4f, 1.6f);
            GameObject charge = new GameObject("Charge");
            charge.transform.SetParent(blastGo.transform, false);
            charge.transform.localPosition = new Vector3(-0.75f, 1.05f, 0f);
            for (int i = 0; i < 3; i++) K.Visual(PrimitiveType.Cylinder, charge.transform, new Vector3(0f, 0f, (i - 1) * 0.06f), new Vector3(0f, 0f, 80f), new Vector3(0.05f, 0.11f, 0.05f), K.Lit("P25_Dynamite", new Color(0.5f, 0.06f, 0.04f), 0f, 0.3f));
            K.Lamp("Spark", charge.transform, charge.transform.position + new Vector3(-0.2f, 0.1f, 0f), Amber, 2f, 4f, false, true, false);
            Light flash = K.Lamp("Flash", blastGo.transform, blastGo.transform.position + new Vector3(-0.8f, 1.4f, 0f), new Color(1f, 0.75f, 0.45f), 60f, 22f, false, false, false);
            flash.enabled = false;
            var charges = blastGo.AddComponent<BlastCharge>();
            P6.Set(charges, ("prompt", "Place the dynamite and light it"), ("dynamite", Dynamite.completeOnItem), ("air", air), ("charge", charge), ("flash", flash), ("source", Kit.Speaker(blastGo, 70f, 0.6f)),
                ("dust", Kit.Dust("BlastDust", blastGo.transform, blastGo.transform.position + new Vector3(-0.5f, 1f, 0f), 2.2f, 7f, new Color(0.45f, 0.4f, 0.35f, 0.8f), false)),
                ("fuseClip", HorrorSounds.Clip("Fuse")), ("blastClip", HorrorSounds.Clip("Blast")));
            P6.SetArray(charges, "rocks", rocks.ToArray());
            P6.SetArray(charges, "rubble", new Object[] { rubble });
            P.Completer(blastGo, Kit.Event(charges, "onBlast"), Blast);
            Kit.Checkpoint(g, "drift_fan", 0f, 2f, 180f, new Vector3(3f, 2.4f, 2f));

            // ---- chase: everything that slept in the walls
            var pack = new List<EnemyBrain>();
            var from = new List<Transform>();
            for (int i = 0; i < 3; i++)
            {
                var c = K.Monster("Crawler", g, K.V(-0.8f + i * 0.8f, 0f, 9f + i), 180f, false).GetComponent<EnemyBrain>();
                c.name = "Crawler_Blast" + (i + 1);
                c.gameObject.SetActive(false);
                pack.Add(c);
                Transform t = K.Node("ChaseC_Start" + i, g, K.V(-0.7f + i * 0.7f, 0f, 9.5f + i));
                t.rotation = Quaternion.Euler(0f, 180f, 0f);
                from.Add(t);
            }
            ChaseRun crawl = Kit.Chase("Chase_Drift", g, pack.ToArray(), from.ToArray(), 2.2f, station, "The walls are moving. THROUGH THE DOOR!", 0.7f);
            UnityEventTools.AddPersistentListener(Kit.Event(charges, "onBlast"), crawl.Begin);
            Kit.ChaseEnd(crawl, g, K.V(12.2f, 1.2f, -7f), new Vector3(2.6f, 2.4f, 5f));

            // ---- 5. the bell, and the wait
            Kit.Checkpoint(g, "drift_station", 14f, -8.5f, 180f, new Vector3(3f, 2.4f, 8f));
            SequencePanel bell = PuzzleKit.Sequence("Puzzle_DriftBell", g, K.V(12.2f, 0f, -13.94f), 180f, "SHAFT SIGNALS", new[] { "STOP", "RAISE", "LOWER", "MEN", "SLOW" }, new[] { 3, 2, 4, 2, 0 }, "Far above, something heavy starts to come down.");
            P6.Set(bell, ("pressClip", HorrorSounds.Clip("ShaftBell")));
            P.Completer(bell.gameObject, PuzzleKit.Solved(bell), Bell);
            Warden = K.Monster("Warden", g, K.V(-2f, 0f, -2f), 90f, true).GetComponent<EnemyBrain>();
            Warden.name = "Warden_Drift";
            Warden.gameObject.SetActive(false);
            var hold = new GameObject("CageCall").AddComponent<HoldOutEvent>();
            hold.transform.SetParent(g, false);
            hold.transform.position = K.V(15f, 1f, -11f);
            P6.Set(hold, ("duration", 40f), ("noiseInterval", 8f), ("noiseRadius", 30f), ("elevatorDoor", LiftDoor), ("audioSource", Kit.Speaker(hold.gameObject, 60f, 0.3f)), ("alarmLoop", SoundBuilder.Load("Events/LiftTravel")), ("finishedClip", SoundBuilder.Load("Events/LiftArrive")));
            P6.SetArray(hold, "spawns", new Object[0]);
            UnityEventTools.AddPersistentListener(PuzzleKit.Solved(bell), hold.Begin);
            ChaseRun last = Kit.Chase("Chase_Cage", g, new[] { Warden }, new[] { K.Node("ChaseD_Start", g, K.V(2f, 0f, -4f)) }, 5f, null, "Keys. Behind the door. He followed me.");
            UnityEventTools.AddPersistentListener(Kit.Event(hold, "onBegin"), station.Unlock);
            UnityEventTools.AddPersistentListener(Kit.Event(hold, "onBegin"), last.Begin);
            Kit.ChaseEnd(last, g, K.V(15f, 1.1f, -15.15f), new Vector3(1.2f, 2f, 0.9f));
            Squeeze gap = Kit.Gap("Squeeze_Drift", g, 16.5f, 3f, 0.8f, false, 2.2f);
            P6.Set(gap, ("needs", Blast), ("notYet", "The roof came down here. There is a gap, but I'd have to be desperate."));
            Kit.Lamp(g, 13f, -7f, Amber, 1.6f, 7f, true, true);
            Kit.Lamp(g, 15f, -12.6f, Red, 1.4f, 6f);

            // ---- who lives here
            void Lives(string type, string name, float x, float z, float yaw) => K.Monster(type, g, K.V(x, 0f, z), yaw, true).name = name;
            Lives("Infected", "Infected_Drift1", -9f, 13.5f, 90f);
            Lives("Stalker", "Stalker_Camp", -20f, 10.4f, 40f);
            Lives("Crawler", "Crawler_Drill", 17f, 20.5f, 220f);
            Lives("Infected", "Infected_Drift2", 14.5f, 14f, 30f);
            Lives("Howler", "Howler_Fan", -3.6f, -1f, 20f);

            Kit.Checkpoint(g, "drift_camp", -12.6f, 13.5f, 270f, new Vector3(2f, 2.4f, 2.4f));
            foreach ((string what, float x, float z, float yaw) in new[] { ("BatteryPickup", -1.6f, 26.9f, 0f), ("Ammo_Rifle", -2.2f, 23.2f, 30f), ("BatteryPickup", -15.2f, 11f, 70f), ("Medkit", -20.4f, 17f, 20f), ("Ammo_Shells", -14.8f, 17.4f, 0f), ("BatteryPickup", 13f, 19.8f, 10f),
                         ("Ammo_Rifle", 21.2f, 11f, 0f), ("Ammo_Smg", 13f, 23.4f, 50f), ("Medkit", 4.8f, -2.2f, 0f), ("BatteryPickup", -5.2f, 0.4f, 0f), ("Ammo_Shells", 18.9f, -6.4f, 15f), ("Ammo_Magnum", 18.7f, -12.8f, 15f), ("Medkit", 17.6f, -13.3f, 0f), ("Ammo_Rifle", 19.2f, -10.2f, 80f) })
                K.Place(what, g, K.V(x, 0.03f, z), yaw);

            // a locker to hide in, and one in the camp
            Transform h = P.Group("Hiding", root);
            foreach ((float x, float z, Vector3 to) in new[] { (17f, 13f, Vector3.right), (-4f, -2f, Vector3.left), (-17.5f, 17f, Vector3.forward) })
                Phase21Hiding.WallLocker(OX + x, z, to, (model, at, yaw) => Kit.PutWorld(h, model, at, yaw), Phase21Furniture.Size);
            Physics.SyncTransforms();
            Object[] open = Phase21Hiding.Clips("LockerOpen", "DoorCreak"), close = Phase21Hiding.Clips("LockerClose", "DoorClose");
            int spots = h.Cast<Transform>().ToArray().Count(t => Phase21Hiding.Locker(t, Phase21Furniture.Size("Locker"), open, close));
            Debug.Log($"[Phase 25] The drift has {spots} places to hide.");
        }

        /// <summary>Two tubes, a bridge and a strap.</summary>
        internal static void GogglesModel(Transform p)
        {
            Material body = K.Lit("P25_Rubber", new Color(0.09f, 0.1f, 0.08f), 0.1f, 0.35f), strap = K.Lit("P25_Strap", new Color(0.2f, 0.21f, 0.14f), 0f, 0.1f);
            foreach (float x in new[] { -0.042f, 0.042f })
            {
                K.Visual(PrimitiveType.Cylinder, p, new Vector3(x, 0.045f, 0.06f), new Vector3(90f, 0f, 0f), new Vector3(0.065f, 0.05f, 0.065f), body);
                K.Visual(PrimitiveType.Cylinder, p, new Vector3(x, 0.045f, 0.112f), new Vector3(90f, 0f, 0f), new Vector3(0.052f, 0.004f, 0.052f), K.Glow("P25_Lens", new Color(0.1f, 1.1f, 0.25f)));
            }
            K.Visual(PrimitiveType.Cube, p, new Vector3(0f, 0.045f, 0f), Vector3.zero, new Vector3(0.19f, 0.085f, 0.04f), body);
            K.Visual(PrimitiveType.Cube, p, new Vector3(0f, 0.1f, 0.03f), Vector3.zero, new Vector3(0.05f, 0.04f, 0.07f), body);
            foreach (float x in new[] { -0.095f, 0.095f }) K.Visual(PrimitiveType.Cube, p, new Vector3(x, 0.03f, -0.07f), new Vector3(0f, x > 0f ? -14f : 14f, 0f), new Vector3(0.006f, 0.035f, 0.15f), strap);
            K.Visual(PrimitiveType.Cube, p, new Vector3(0f, 0.03f, -0.145f), Vector3.zero, new Vector3(0.16f, 0.035f, 0.006f), strap);
        }

        private static void Fan(Transform g, RouterPanel air)
        {
            var fan = new GameObject("Fan").transform;
            fan.SetParent(g, false);
            fan.SetPositionAndRotation(K.V(-5.8f, 1.6f, -2.4f), Quaternion.Euler(0f, 90f, 0f));
            for (int i = 0; i < 16; i++) K.Visual(PrimitiveType.Cube, fan, Quaternion.Euler(0f, 0f, i * 22.5f) * new Vector3(0f, 1.12f, 0.12f), new Vector3(0f, 0f, i * 22.5f), new Vector3(0.47f, 0.14f, 0.3f), K.rustMat);
            var blades = new GameObject("Blades").transform;
            blades.SetParent(fan, false);
            blades.localPosition = new Vector3(0f, 0f, 0.12f);
            for (int i = 0; i < 5; i++) K.Visual(PrimitiveType.Cube, blades, Quaternion.Euler(0f, 0f, i * 72f) * new Vector3(0f, 0.52f, 0f), Quaternion.Euler(0f, 0f, i * 72f).eulerAngles + new Vector3(0f, 24f, 0f), new Vector3(0.3f, 0.95f, 0.02f), K.paintMat);
            K.Visual(PrimitiveType.Sphere, blades, Vector3.zero, Vector3.zero, Vector3.one * 0.28f, K.rustMat);
            GameObject on = Kit.Switched("FanRunning", g, false);
            on.transform.position = fan.position;
            var spin = on.AddComponent<Spinner>();
            P6.Set(spin, ("target", blades), ("degreesPerSecond", new Vector3(0f, 0f, 210f)));
            var hum = Kit.Speaker(on, 22f);
            hum.clip = SoundBuilder.Load("Ambience/VentWind"); hum.loop = true; hum.playOnAwake = true; hum.volume = 0.8f;
            Kit.Lamp(on.transform, -4.6f, -4.6f, Amber, 1.4f, 7f, true);
            UnityEventTools.AddBoolPersistentListener(PuzzleKit.Solved(air), on.SetActive, true);
        }

        private static void Ambience()
        {
            Transform z = P.Group("Zones", root);
            var mixer = Phase17LevelBuilder.Mixer();
            AudioClip[] far = HorrorSounds.Clips("Far");
            void Zone(string n, float x0, float x1, float z0, float z1, string clip, float volume) =>
                K.Zone("Zone_" + n, z, K.V((x0 + x1) * 0.5f, 1.5f, (z0 + z1) * 0.5f), new Vector3(x1 - x0 - 0.1f, 3f, z1 - z0 - 0.1f), clip, volume, mixer, 0.3f, far);
            Zone("DriftLanding", -3f, 3f, 22f, 30f, "Ambience/VentWind", 0.4f);
            Zone("DriftMain", -1.6f, 1.6f, 4f, 22f, "Ambience/LowDrone", 0.5f);
            Zone("DriftWest", -14f, -1.6f, 12f, 15f, "Ambience/Drips", 0.4f);
            Zone("DriftCamp", -22f, -14f, 8f, 20f, "Ambience/LowDrone", 0.45f);
            Zone("DriftEast", 1.6f, 12f, 16f, 19f, "Ambience/Drips", 0.4f);
            Zone("DriftDrill", 12f, 22f, 10f, 24f, "Ambience/LowDrone", 0.65f);
            Zone("DriftFan", -6f, 6f, -8f, 4f, "Ambience/VentWind", 0.35f);
            Zone("DriftStation", 10f, 20f, -14f, -4f, "Ambience/VentWind", 0.35f);
            Zone("DriftTunnel", 15f, 18f, -4f, 10f, "Ambience/Drips", 0.5f);
        }
    }
}
