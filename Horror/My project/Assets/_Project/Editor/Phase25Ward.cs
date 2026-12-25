using System.Collections.Generic;
using System.Linq;
using HorrorGame.AI;
using HorrorGame.Core;
using HorrorGame.Events;
using HorrorGame.Interaction;
using HorrorGame.Items;
using HorrorGame.Story;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;
using K = HorrorGame.EditorTools.Phase11LevelBuilder;
using P = HorrorGame.EditorTools.Phase12StoryBuilder;
using P6 = HorrorGame.EditorTools.Phase6GameLoopBuilder;
using Kit = HorrorGame.EditorTools.Phase25Kit;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// The Ward: the hospital Meridian hid between Sublevels 4 and 5. The lift falls into it, the Warden takes
    /// the player's guns, and the player has to get past him to reception. One corridor, rooms on both sides
    /// that also connect to each other, so there is always a second way out.
    /// </summary>
    internal static class Phase25Ward
    {
        internal const float OX = 240f;
        internal const string RootName = "Phase25_Ward";
        internal const string CellCode = "417";

        private static readonly Color Cold = new Color(0.78f, 0.92f, 1f), Sick = new Color(0.8f, 0.95f, 0.7f), Red = new Color(1f, 0.16f, 0.1f), Warm = new Color(1f, 0.78f, 0.5f);
        private static Transform root;
        private static readonly List<Mesh> cloths = new List<Mesh>();

        internal static EnemyBrain Warden { get; private set; }
        internal static Door ArrivalDoor { get; private set; }
        internal static Door LiftDoor { get; private set; }
        internal static WardIntake Intake { get; private set; }
        internal static ObjectiveData Cell, Power, Charts, Key, Lamp, Guns, Lift;

        internal static ObjectiveData[] Objectives()
        {
            Cell = K.Objective("Obj_7b_Cell", "Get out of the cell");
            Power = K.Objective("Obj_7c_WardPower", "Bring the ward's generator up in the treatment room. Don't let him see you");
            Charts = K.Objective("Obj_7d_Charts", "Find the three patient charts and hang them on the right beds");
            Key = K.Objective("Obj_7e_WardKey", "Search the doctor's office for the surgery key");
            Key.completeOnItem = K.Item("Key_Surgery", "Surgery key", "A steel key. The tag says SURGERY - LAMP CABINET.");
            Lamp = K.Objective("Obj_7f_Surgery", "Get into the surgery and light the big lamp: it runs the shutters");
            Guns = K.Objective("Obj_7g_Guns", "Get to reception and take your guns back");
            Lift = K.Objective("Obj_7h_WardLift", "Take the elevator down");
            Lift.closesLevel = true;
            foreach (ObjectiveData o in new[] { Key, Lift }) EditorUtility.SetDirty(o);
            return new[] { Cell, Power, Charts, Key, Lamp, Guns, Lift };
        }

        internal static Transform Build()
        {
            GameObject old = GameObject.Find(RootName);
            if (old != null) Object.DestroyImmediate(old);
            K.OX = OX;
            root = new GameObject(RootName).transform;

            Shell();
            P.NavMesh(root, K.V(0f, 1.5f, 17f), new Vector3(50f, 5f, 60f));
            GameObject lights = Lights();
            Furnish();
            Physics.SyncTransforms();
            Play(lights);
            Hiding();
            Ambience();
            Kit.Finish(root, "Phase1_Test_Ward");
            const string path = "Assets/_Project/Generated/P25_Cloth.asset";
            AssetDatabase.DeleteAsset(path);
            var holder = new Mesh { name = "P25_Cloth" };
            AssetDatabase.CreateAsset(holder, path);
            foreach (Mesh m in cloths) AssetDatabase.AddObjectToAsset(m, holder);
            K.OX = 60f;
            return root;
        }

        // ============================================================================ walls

        private static void Shell()
        {
            Transform s = P.Group("Shell", root);
            Material t = K.tileMat, w = K.wallMat;
            Kit.Floor("Hall", s, -2f, 2f, 0f, 34f, t, K.ceilingMat, "Concrete");
            Kit.Floor("West", s, -12f, -2f, 2f, 34f, t, K.ceilingMat, "Concrete");
            Kit.Floor("Showers", s, -22f, -12f, 13f, 24f, t, K.ceilingMat, "Concrete");
            Kit.Floor("East", s, 2f, 12f, 2f, 34f, t, K.ceilingMat, "Concrete");
            Kit.Floor("Theatre", s, 12f, 22f, 14f, 34f, K.woodMat, K.ceilingMat, "Wood");
            Kit.Floor("Surgery", s, -8f, 8f, 34f, 44f, t, K.ceilingMat, "Concrete");
            Kit.Floor("Reception", s, -8f, 8f, -10f, 0f, t, K.ceilingMat, "Concrete");

            Kit.Z("HallW", s, -2f, 0f, 34f, t, Kit.D(8f), Kit.D(16f), Kit.D(22f), Kit.D(29f));
            Kit.Z("HallE", s, 2f, 0f, 34f, t, Kit.D(10f), Kit.D(17f), Kit.D(23f), Kit.D(29f));
            Kit.X("HallS", s, 0f, -8f, 8f, t, new Vector3(0f, 2f, 2.4f));
            Kit.X("North", s, 34f, -12f, 22f, t, new Vector3(0f, 2f, 2.4f), new Vector3(7f, 0.5f, 2.2f));
            // west
            Kit.Z("West", s, -12f, 2f, 34f, t, Kit.D(20f));
            Kit.X("WestS", s, 2f, -12f, -2f, w);
            Kit.X("Laundry", s, 13f, -22f, -2f, t, Kit.D(-9f));
            Kit.X("Isolation", s, 24f, -22f, -2f, t, Kit.D(-5f));
            Kit.Z("Cells", s, -8.5f, 24f, 34f, w, Kit.D(32.2f), Kit.D(28.8f), Kit.D(25.6f));
            Kit.X("Cell1", s, 30.5f, -12f, -8.5f, w);
            Kit.X("Cell2", s, 27.2f, -12f, -8.5f, w);
            Kit.Z("ShowersW", s, -22f, 13f, 24f, t);
            // east
            Kit.Z("East", s, 12f, 2f, 34f, t, Kit.D(20f), Kit.D(30f));
            Kit.X("EastS", s, 2f, 2f, 12f, w);
            Kit.X("Office", s, 14f, 2f, 22f, t);
            Kit.X("Treatment", s, 25f, 2f, 12f, t, Kit.D(6f));
            Kit.Z("TheatreE", s, 22f, 14f, 34f, w);
            // north and south
            Kit.Z("SurgeryW", s, -8f, 34f, 44f, t);
            Kit.Z("SurgeryE", s, 8f, 34f, 44f, t);
            Kit.X("SurgeryN", s, 44f, -8f, 8f, t, new Vector3(0f, 1.1f, 2.2f));
            Kit.Z("ReceptionW", s, -8f, -10f, 0f, t);
            Kit.Z("ReceptionE", s, 8f, -10f, 0f, t);
            Kit.X("ReceptionS", s, -10f, -8f, 8f, t, new Vector3(0f, 1.1f, 2.2f));

            // Unnumbered lift on both ends of the corridor.
            ArrivalDoor = P.Cab("WreckedLift", root, K.V(0f, 0f, 44f), 0f, DoorLock.Jammed, "Crushed. It isn't going anywhere.", null);
            LiftDoor = P.Cab("WardLift", root, K.V(0f, 0f, -10f), 180f, DoorLock.Jammed, "Dead. The release is on the property desk.", null);

            // Green line at hand height, as in every hospital; and the doors.
            Material line = K.Lit("Ward_Line", new Color(0.18f, 0.34f, 0.27f), 0f, 0.35f);
            foreach (float x in new[] { -1.945f, 1.945f })
                foreach ((float a, float b) in x < 0f ? new[] { (0f, 7.4f), (8.6f, 15.4f), (16.6f, 21.4f), (22.6f, 28.4f), (29.6f, 34f) } : new[] { (0f, 9.4f), (10.6f, 16.4f), (17.6f, 22.4f), (23.6f, 28.4f), (29.6f, 34f) })
                    K.NoShadow(K.Visual(PrimitiveType.Cube, s, K.V(x, 1.05f, (a + b) * 0.5f), Vector3.zero, new Vector3(0.012f, 0.16f, b - a), line));
        }

        private static GameObject Lights()
        {
            // Before the generator runs: a few red emergency lamps and a tired tube. After it: the ward as it was.
            Transform dim = P.Group("Emergency", root);
            foreach ((float x, float z) in new[] { (0f, 3f), (0f, 13f), (0f, 26f), (-5.5f, 31f), (7f, 32f), (-7f, 20f), (17f, 24f), (-17f, 18f), (7f, 18f), (-6f, 6f) })
                Kit.Lamp(dim, x, z, Red, 1.5f, 8.5f, false, false, 2.6f);
            Kit.Lamp(dim, -10.3f, 32.2f, Warm, 1.7f, 5.5f, true);
            Kit.Lamp(dim, 0f, 30f, Cold, 2.2f, 8f, true);
            Kit.Lamp(dim, 0f, -5f, Warm, 2.6f, 10f, false, true);
            Kit.Lamp(dim, 5.5f, 38f, Red, 1.8f, 9f, false);

            GameObject on = Kit.Switched("PowerLights", root, false);
            foreach ((float x, float z, bool bad) in new[] { (0f, 6f, false), (0f, 15f, true), (0f, 21f, false), (0f, 31f, false), (-7f, 16f, false), (-7f, 21.5f, true), (-6f, 9f, false), (-17f, 20.5f, true), (6f, 28f, false),
                         (7f, 16.5f, true), (7f, 22.5f, false), (7f, 8f, false), (17f, 18f, true), (17f, 29f, false), (-5f, 26.5f, true) })
                Kit.Lamp(on.transform, x, z, x == 7f && z == 8f ? Warm : bad ? Sick : Cold, 3.4f, 9.5f, bad);
            return on;
        }

        // ============================================================================ furniture

        private static void Furnish()
        {
            Transform f = P.Group("Furniture", root);
            cloths.Clear();
            void Put(string m, float x, float z, float yaw, float y = 0f, float scale = 1f, bool solid = true) => Kit.Put(f, m, x, z, yaw, y, scale, solid);
            // cells
            Put("HospitalBed", -11.3f, 33f, 0f); Put("ToiletOld", -9.2f, 31.1f, 180f);
            Put("HospitalBed", -11.3f, 29.2f, 0f); Put("SoldierSitting", -9.5f, 27.65f, 0f, 0f, 1f, false);
            Put("HospitalBed", -11.3f, 25.6f, 0f); Put("Wheelchair", -9.4f, 24.8f, 220f);
            Put("Desk", -3f, 26.2f, 90f); Put("ChairPlastic", -4f, 26.2f, 80f); Put("Gurney", -6.6f, 32.9f, 90f); Put("AsylumChair", -6.9f, 25.2f, 30f);
            // patient ward: the three beds of the chart puzzle are on the west wall, empty ones on the south
            foreach (float z in new[] { 14.6f, 17.4f, 22.6f }) Put("HospitalBed", -10.8f, z, 90f);
            Put("HospitalBed", -7f, 14.3f, 0f); Put("HospitalBed", -5f, 14.3f, 0f); Put("CoveredBody", -4.6f, 22.7f, 90f); Put("StorageCart", -2.6f, 19f, 90f); Put("Crutches", -2.4f, 14.2f, 200f, 0f, 1f, false);
            // laundry
            foreach (float z in new[] { 4f, 6f }) Put("StorageCart", -11.2f, z, 90f);
            Put("ShelfBig", -5.5f, 2.5f, 0f); Put("BodyBag", -8.5f, 4.6f, 70f); Put("BodyBag", -7.3f, 4.2f, 95f); Put("TableLow", -10.9f, 11.4f, 90f); Put("Generator", -3.1f, 11.5f, 270f); Put("TrashBag", -4.2f, 3.4f, 10f);
            // showers
            foreach (float z in new[] { 14.3f, 16.2f, 18.1f }) K.Block("Stall", f, K.V(-20.7f, 1.05f, z + 0.9f), new Vector3(2.5f, 2.1f, 0.06f), K.tileMat);
            Put("Sink", -14f, 23.6f, 180f, 0f, 1f, false); Put("Sink", -15.6f, 23.6f, 180f, 0f, 1f, false); Put("Bench", -17f, 13.8f, 0f); Put("Wheelchair", -13f, 14.4f, 300f);
            K.Block("Tub", f, K.V(-19.3f, 0.3f, 22.2f), new Vector3(0.9f, 0.6f, 2f), K.paintMat, "Metal");
            // treatment
            Put("Gurney", 4.8f, 32.8f, 90f); Put("ChemistrySet", 11.2f, 27f, 270f, 0.8f, 1f, false); Put("TableSmall", 11.3f, 27f, 90f); Put("CabinetPainted", 11.5f, 32.7f, 270f); Put("Autopsy", 8f, 28.6f, 20f); Put("BigGenerator", 4f, 26.4f, 0f, 0f, 0.6f);
            // day room
            Put("TelevisionA", 11.4f, 16.2f, 270f, 0.72f, 1f, false); Put("TableSmall", 11.4f, 16.2f, 90f);
            foreach ((float x, float z, float yaw) in new[] { (9f, 16f, 90f), (9.2f, 17.4f, 105f), (7.4f, 15.7f, 80f) }) Put("ChairPlastic", x, z, yaw);
            Put("Wheelchair", 7.5f, 17.6f, 95f); Put("DeadSitting", 11.55f, 22.5f, 270f, 0f, 1f, false); Put("TableLow", 5.6f, 21.4f, 0f); Put("Bookshelf", 4f, 14.35f, 0f); Put("ChairGreen", 4.5f, 22.4f, 150f);
            // doctor's office
            Put("Desk", 8f, 5.2f, 0f); Put("ChairGreen", 8f, 4.1f, 0f); Put("Filing", 11.5f, 3.4f, 270f); Put("Filing", 11.5f, 4.3f, 270f); Put("FilingClosed", 11.5f, 5.2f, 270f); Put("Bookshelf", 10f, 13.6f, 180f); Put("CabinetVintage", 3f, 2.6f, 0f);
            Put("DeskLamp", 7.3f, 5.3f, 30f, 0.76f, 1f, false); Put("TableLow", 4.6f, 12.9f, 0f); Put("Rack", 11.4f, 8.2f, 270f);
            // the theatre where he showed them to the investors
            K.Block("Stage", f, K.V(17f, 0.14f, 31.4f), new Vector3(8f, 0.28f, 4.2f), K.woodMat, "Wood");
            Put("AsylumChair", 17f, 31.4f, 180f, 0.28f); Put("Camera", 17f, 27.4f, 0f);
            foreach (float z in new[] { 16.5f, 18.6f, 22.7f, 24.8f }) foreach (float x in new[] { 14.6f, 15.8f, 18.4f, 19.6f }) if ((x + z * 3f) % 5f > 0.9f) Put("ChairSchool", x, z, Mathf.Sin(x * 7f + z) * 16f);
            // surgery
            Put("Autopsy", 0f, 39f, 0f); Put("ToolCart", 1.6f, 39.6f, 20f); Put("CabinetPainted", -7.5f, 41f, 90f); Put("Washbasin", -7.6f, 36.5f, 90f, 0f, 1f, false); Put("Gurney", -5f, 43f, 90f); Put("CoveredBody", 5.6f, 42.9f, 90f); Put("DeadLying", -4.6f, 38.2f, 60f, 0f, 1f, false);
            // reception: the cage with other people's things
            foreach (float x in new[] { 3.2f, 4.4f, 5.6f, 6.8f }) K.Block("CageBar", f, K.V(x, 1.5f, -4.4f), new Vector3(0.05f, 3f, 0.05f), K.rustMat, "Metal");
            K.Block("CageWire", f, K.V(5.4f, 2.4f, -4.4f), new Vector3(5.2f, 0.05f, 0.05f), K.rustMat, "Metal");
            Put("ShelfBig", 5.2f, -0.6f, 180f); Put("Desk", -4.4f, -4f, 180f); Put("ChairPlastic", -4.4f, -3f, 175f); Put("Bench", -7.4f, -7f, 90f); Put("Wheelchair", -2.6f, -1.2f, 200f); Put("TrashCan", 2.4f, -9.3f, 0f);

            // Curtains between the beds and laundry on the lines: something to hide behind, and something for him to stand behind.
            Material cloth = K.Lit("Ward_Sheet", new Color(0.62f, 0.6f, 0.54f), 0f, 0.1f), curtain = K.Lit("Ward_Curtain", new Color(0.3f, 0.42f, 0.37f), 0f, 0.1f);
            void Cloth(float x, float z, float length, bool alongX, float bottom, float top, Material m)
            {
                Transform c = K.Node("Cloth", f, K.V(x, 0f, z));
                c.rotation = Quaternion.Euler(0f, alongX ? 0f : 90f, 0f);
                K.Visual(PrimitiveType.Cylinder, c, new Vector3(0f, top + 0.03f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.025f, length * 0.5f + 0.1f, 0.025f), K.rustMat);
                var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
                int n = Mathf.CeilToInt(length / 0.06f);
                for (int i = 0; i <= n; i++)
                    for (int j = 0; j <= 6; j++)
                    {
                        float a = i / (float)n, b = j / 6f;
                        v.Add(new Vector3((a - 0.5f) * length, Mathf.Lerp(top, bottom + 0.03f * Mathf.Sin(a * 9f + x), b), (0.02f + 0.045f * b) * Mathf.Sin(a * length * 17f + Mathf.Sin(a * 5f + z) * 2f)));
                        uv.Add(new Vector2(a * length, b * 2f));
                        if (i == n || j == 6) continue;
                        int k = i * 7 + j;
                        tri.AddRange(new[] { k, k + 7, k + 1, k + 1, k + 7, k + 8, k, k + 1, k + 7, k + 1, k + 8, k + 7 });
                    }
                var mesh = new Mesh { name = "Cloth", vertices = v.ToArray(), uv = uv.ToArray(), triangles = tri.GetRange(0, tri.Count).ToArray() };
                mesh.RecalculateNormals();
                // Both sides share their corners, so the normals cancel: point them at the front.
                mesh.normals = Enumerable.Range(0, v.Count).Select(i => new Vector3(-Mathf.Cos(v[i].x * 17f) * 0.6f, 0.1f, -1f).normalized).ToArray();
                cloths.Add(mesh);
                var go = new GameObject("Sheet", typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(c, false);
                go.GetComponent<MeshFilter>().sharedMesh = mesh;
                go.GetComponent<MeshRenderer>().sharedMaterial = m;
                var solid = go.AddComponent<BoxCollider>();
                solid.center = new Vector3(0f, (top + bottom) * 0.5f, 0f);
                solid.size = new Vector3(length, top - bottom, 0.08f);
            }
            foreach (float z in new[] { 16f, 21f }) Cloth(-10.6f, z, 2.4f, true, 0.35f, 2.1f, curtain);
            Cloth(-6f, 15.1f, 2.1f, false, 0.35f, 2.1f, curtain); Cloth(-4.4f, 18.6f, 2.2f, true, 0.35f, 2.1f, curtain);
            foreach ((float x, float z, float l) in new[] { (-9.6f, 7.4f, 2.4f), (-5.4f, 6.4f, 2.2f), (-8.4f, 10.6f, 2.2f), (-4.6f, 9.8f, 1.6f) }) Cloth(x, z, l, true, 0.5f, 2.25f, cloth);
            Cloth(6.6f, 30.6f, 2.4f, true, 0.35f, 2.1f, curtain); Cloth(9.8f, 28.4f, 2.2f, false, 0.35f, 2.1f, curtain); Cloth(4.6f, 27.6f, 1.6f, false, 0.35f, 2.1f, curtain);
            Cloth(-2.6f, 37.4f, 2.4f, true, 0.35f, 2.1f, curtain); Cloth(3.2f, 41f, 2.2f, false, 0.35f, 2.1f, curtain);
            Cloth(-6.4f, 28.6f, 2.2f, false, 0.35f, 2.1f, curtain);
            // broken plaster, paper and pillows
            var r25 = new System.Random(4);
            for (int i = 0; i < 90; i++)
            {
                float x = -11.5f + 23f * (float)r25.NextDouble(), z = 0.5f + 33f * (float)r25.NextDouble();
                bool page = i % 3 == 0;
                K.NoShadow(K.Visual(PrimitiveType.Cube, f, K.V(x, 0.006f, z), new Vector3(0f, i * 37f, 0f), page ? new Vector3(0.21f, 0.003f, 0.29f) : new Vector3(0.05f + 0.12f * (float)r25.NextDouble(), 0.02f, 0.05f + 0.1f * (float)r25.NextDouble()), page ? K.paperMat : K.wallMat));
            }

            K.Sign(root, "ISOLATION", K.V(-1.93f, 2.45f, 29f), 270f, 30, new Color(0.8f, 0.82f, 0.78f));
            K.Sign(root, "PATIENTS", K.V(-1.93f, 2.45f, 16f), 270f, 30, new Color(0.8f, 0.82f, 0.78f));
            K.Sign(root, "LAUNDRY", K.V(-1.93f, 2.45f, 8f), 270f, 30, new Color(0.8f, 0.82f, 0.78f));
            K.Sign(root, "TREATMENT", K.V(1.93f, 2.45f, 29f), 90f, 30, new Color(0.8f, 0.82f, 0.78f));
            K.Sign(root, "DAY ROOM", K.V(1.93f, 2.45f, 17f), 90f, 30, new Color(0.8f, 0.82f, 0.78f));
            K.Sign(root, "DR. HALE", K.V(1.93f, 2.45f, 10f), 90f, 30, new Color(0.8f, 0.82f, 0.78f));
            K.Sign(root, "SURGERY", K.V(0f, 2.62f, 33.93f), 0f, 34, new Color(0.85f, 0.3f, 0.25f));
            K.Sign(root, "RECEPTION", K.V(0f, 2.62f, 0.07f), 180f, 34, new Color(0.8f, 0.82f, 0.78f));
            K.Sign(root, "MERIDIAN INSTITUTE\nWARD FOR LONG-TERM CARE", K.V(-4.4f, 2.1f, -9.93f), 180f, 34, new Color(0.55f, 0.75f, 0.68f));
        }

        // ============================================================================ what happens

        private static void Play(GameObject powerLights)
        {
            Transform g = P.Group("Game", root);

            // ---- doors
            Door cell = Kit.Hinge("Cell", g, -8.5f, 32.2f, true, DoorLock.Jammed, "Locked. There is a dial lock on the inside. Why on the inside?");
            Kit.Hinge("Cell2", g, -8.5f, 28.8f, true, DoorLock.Jammed, "Somebody is sitting against it.");
            Kit.Hinge("Cell3", g, -8.5f, 25.6f, true);
            Kit.Hinge("Isolation", g, -2f, 29f, true);
            Kit.Hinge("IsolationS", g, -5f, 24f, false);
            Kit.Hinge("WardN", g, -2f, 22f, true);
            Kit.Hinge("WardS", g, -2f, 16f, true);
            Kit.Hinge("LaundryN", g, -9f, 13f, false);
            Kit.Hinge("Laundry", g, -2f, 8f, true);
            Kit.Hinge("Showers", g, -12f, 20f, true);
            Kit.Hinge("Treatment", g, 2f, 29f, true);
            Kit.Hinge("TreatmentS", g, 6f, 25f, false);
            Kit.Hinge("DayN", g, 2f, 23f, true);
            Kit.Hinge("DayS", g, 2f, 17f, true);
            Door office = Kit.Hinge("Office", g, 2f, 10f, true, DoorLock.Jammed, "An electric lock. A card reads: \"Opens when the charts are in order. H.\"");
            Kit.Hinge("TheatreS", g, 12f, 20f, true);
            Kit.Hinge("TheatreN", g, 12f, 30f, true);
            Door shutter = K.SlidingDoor("Door_SurgeryShutter", g, K.V(0f, 0f, 34f), 0f, 2f, 2.4f, new Vector3(0f, 2.35f, 0f), DoorLock.Jammed, "A steel shutter. It has to be raised from the other side.", "Raise the shutter", "Doors/Shutter", 1.6f);
            Door gate = K.SlidingDoor("Door_ReceptionGate", g, K.V(0f, 0f, 0f), 180f, 2f, 2.4f, new Vector3(0f, 2.35f, 0f), DoorLock.Jammed, "It runs on the same circuit as the surgery shutter.", "Raise the gate", "Doors/Shutter", 1.2f);

            // ---- the Warden and his round
            Warden = K.Monster("Warden", g, K.V(0f, 0f, 4f), 0f, true).GetComponent<EnemyBrain>();
            Warden.name = "Warden_Ward";
            var round = new[] { (0f, 4f), (0f, 19f), (-6f, 18.5f), (0f, 27f), (6f, 29.5f), (7f, 20f), (0f, 12f), (-6f, 8f), (0f, 32f), (16f, 21f) }
                .Select((p, i) => (Object)K.Node("Round_" + i, g, K.V(p.Item1, 0f, p.Item2))).ToArray();
            P6.SetArray(Warden, "patrolPoints", round);
            Warden.gameObject.SetActive(false);

            // ---- 1. the cell. He counts his patients in the morning, at noon and at night.
            string[] counts = { "IIII", "I", "IIII II I" };
            for (int i = 0; i < 3; i++)
            {
                Text t = K.WorldText("Tally_" + i, g, K.V(-11.94f, 1.95f - i * 0.36f, 31.6f), Quaternion.Euler(0f, 270f, 0f), 0.005f, 58, new Color(0.62f, 0.08f, 0.05f));
                t.text = new[] { "MORNING  ", "NOON  ", "NIGHT  " }[i] + counts[i];
            }
            DialLock dials = PuzzleKit.Dials("Puzzle_CellLock", g, K.V(-8.56f, 0f, 31.1f), 90f, "HOW MANY OF US", CellCode, cell);
            P.Completer(dials.gameObject, Kit.Event(dials, "onSolved"), Cell);
            Kit.Note(g, Phase25Story.N("Note_W_Cell"), -10.2f, 32.9f, 80f);

            // ---- 2. the generator
            GaugePanel gauges = Phase25Puzzles.Gauges("Puzzle_WardGenerator", g, K.V(6f, 0f, 33.94f), 0f, "WARD GENERATOR  -  PRESSURE", new[] { "STEAM", "OIL", "AIR" },
                new[] { 3, 1, 0, 0, 2, 1, -1, 0, 3 }, new[] { 1, 1, 1 }, new[] { 6, 5, 5 }, new[] { 6, 5, 6 }, "The generator catches. The lights come up. So does his head.");
            UnityEventTools.AddBoolPersistentListener(PuzzleKit.Solved(gauges), powerLights.SetActive, true);
            P.Completer(gauges.gameObject, PuzzleKit.Solved(gauges), Power);
            Kit.Note(g, Phase25Story.N("Note_W_Generator"), 11.2f, 27.6f, 260f);

            // ---- 3. the charts
            var charts = new[]
            {
                K.Item("Chart_Lind", "Chart: M. Lind", "Marta Lind, night nurse. Exposure: SHE LISTENED. Keep her ears packed."),
                K.Item("Chart_Brandt", "Chart: J. Sommer", "Jan Sommer, driver. Exposure: HE LOOKED. No glass, no mirrors, nothing that shines."),
                K.Item("Chart_Room9", "Chart: Room 9", "Brandt, Novak, Reyes, Dunn: four names on one sheet, crossed out. Below them: THEY HELD ON TO EACH OTHER. Double straps. Do not separate."),
            };
            Kit.Item("Pickup_ChartLind", g, -5.6f, 5.4f, charts[0], "Clipboard", 20f);
            Kit.Item("Pickup_ChartBrandt", g, -17f, 14.6f, charts[1], "Clipboard", 80f);
            Kit.Item("Pickup_ChartRoom9", g, 5.6f, 21.4f, charts[2], "Clipboard", 140f);
            ChartPanel panel = Phase25Puzzles.Charts("Puzzle_Charts", g, new[] { K.V(-9.55f, 0.6f, 14.6f), K.V(-9.55f, 0.6f, 17.4f), K.V(-9.55f, 0.6f, 22.6f) }, 270f, charts,
                new[] { "M. LIND", "J. SOMMER", "ROOM 9" }, new[] { 1, 2, 0 }, office, "Something clicks across the corridor.");
            P6.Set(panel, ("requires", gauges), ("requiresMessage", "The board over the beds is dead. No power."));
            P.Completer(panel.gameObject, PuzzleKit.Solved(panel), Charts);
            // the clues: a mirror covered with a sheet; torn straps; cotton and a sign
            K.Block("CoveredMirror", g, K.V(-11.92f, 1.7f, 14.6f), new Vector3(0.05f, 0.9f, 0.6f), K.Lit("Ward_Sheet", new Color(0.62f, 0.6f, 0.54f), 0f, 0.1f));
            K.Sign(g, "MIRROR COVERED BY ORDER", K.V(-11.93f, 1.12f, 14.6f), 270f, 13, new Color(0.75f, 0.72f, 0.62f));
            foreach (float z in new[] { 16.85f, 17.15f, 17.7f, 18f }) K.NoShadow(K.Visual(PrimitiveType.Cube, g, K.V(-10.6f, 0.62f, z), new Vector3(0f, z * 40f, 6f), new Vector3(1.1f, 0.02f, 0.06f), K.Lit("Ward_Leather", new Color(0.2f, 0.11f, 0.06f), 0f, 0.35f)));
            K.Sign(g, "FOUR STRAPS EACH SIDE", K.V(-11.93f, 1.5f, 17.4f), 270f, 13, new Color(0.75f, 0.72f, 0.62f));
            for (int i = 0; i < 7; i++) K.NoShadow(K.Visual(PrimitiveType.Sphere, g, K.V(-10.4f + 0.09f * (i % 3), 0.66f, 22.3f + 0.08f * i), Vector3.zero, Vector3.one * 0.05f, K.Lit("Ward_Cotton", new Color(0.85f, 0.83f, 0.8f), 0f, 0.05f)));
            K.Sign(g, "SILENCE.  SHE HEARS YOU THINK.", K.V(-11.93f, 1.5f, 22.6f), 270f, 13, new Color(0.75f, 0.72f, 0.62f));
            Kit.Note(g, Phase25Story.N("Note_W_Rules"), -2.7f, 26.2f, 90f);

            // ---- 4. the office, the key, and the first chase
            Kit.Checkpoint(g, "ward_office", 3.6f, 10f, 90f, new Vector3(2f, 2.4f, 2f));
            Kit.Note(g, Phase25Story.N("Note_W_Warden"), 8.5f, 5.3f, 10f);
            Kit.Note(g, Phase25Story.N("Note_W_Dan"), 4.6f, 12.9f, 170f);
            GameObject key = Kit.Item("Pickup_SurgeryKey", g, 7.7f, 5.1f, Key.completeOnItem, "Binder", 200f, 0.6f);
            key.name = "Pickup_SurgeryKey";
            ChaseRun first = Kit.Chase("Chase_WardA", g, new[] { Warden }, new[] { K.Node("ChaseA_Start", g, K.V(0f, 0f, 3.5f)) }, 0.5f, null, "He heard the drawer. RUN. The gap in the treatment room!");
            first.transform.position = K.V(7f, 1.2f, 33.5f);
            GameObject go = Kit.Trigger("Chase_WardA_Begin", g, K.V(3.2f, 1.2f, 10f), new Vector3(1.4f, 2.4f, 2f));
            P6.Set(go.AddComponent<ChaseTrigger>(), ("chase", first), ("ends", false));
            P6.Set(first, ("needs", Key));
            Squeeze gap = Kit.Gap("Squeeze_Surgery", g, 7f, 34f, 0.75f, false, 2.2f);
            P6.Set(gap, ("needs", Key), ("notYet", "Broken glass on both sides. I'd have to be desperate."));
            UnityEventTools.AddPersistentListener(Kit.Event(gap, "onThrough"), first.End);

            // ---- 5. the surgery lamp, and the second chase
            Kit.Checkpoint(g, "ward_surgery", 5.6f, 36.4f, 270f, new Vector3(3f, 2.4f, 3f));
            Light big = Kit.Lamp(g, 0f, 39f, new Color(1f, 0.96f, 0.88f), 0.5f, 13f, false, true, 2.3f);
            big.name = "SurgeryLamp";
            LampsPanel lamps = Phase25Puzzles.Lamps("Puzzle_SurgeryLamp", g, K.V(-7.94f, 0f, 39f), 270f, "OPERATING LAMP  -  ALL NINE", new[] { 0, 5, 6, 4 }, big, "The shutters go up. All of them. Something moves in the wrecked lift.");
            P.Completer(lamps.gameObject, PuzzleKit.Solved(lamps), Lamp);
            ChaseRun second = Kit.Chase("Chase_WardB", g, new[] { Warden }, new[] { K.Node("ChaseB_Start", g, K.V(0f, 0f, 42.4f)) }, 1.3f, gate, "RECEPTION. Down the corridor. GO!");
            foreach (Door d in new[] { shutter, gate })
            {
                UnityEventTools.AddPersistentListener(PuzzleKit.Solved(lamps), d.Unlock);
                Opener(g, d, PuzzleKit.Solved(lamps));
            }
            g.Find("ChaseB_Start").rotation = Quaternion.Euler(0f, 180f, 0f);
            UnityEventTools.AddPersistentListener(PuzzleKit.Solved(lamps), second.Begin);
            Kit.ChaseEnd(second, g, K.V(0f, 1.2f, -2.4f), new Vector3(8f, 2.4f, 2.6f));
            Kit.Note(g, Phase25Story.N("Note_W_Surgery"), 1.6f, 39.6f, 30f);

            // ---- 6. reception
            Kit.Checkpoint(g, "ward_reception", 0f, -4f, 180f, new Vector3(6f, 2.4f, 2f));
            var desk = new GameObject("PropertyDesk");
            desk.transform.SetParent(g, false);
            desk.transform.position = K.V(4.9f, 0f, -3.2f);
            K.Block("DeskBody", desk.transform, K.V(4.9f, 0.45f, -3.2f), new Vector3(2f, 0.9f, 0.7f), K.paintMat, "Metal");
            GameObject shown = new GameObject("YourGuns");
            shown.transform.SetParent(desk.transform, false);
            WeaponArt.BuildPickup("Shotgun", Child(shown.transform, K.V(4.6f, 0.905f, -3.25f), 80f), true);
            WeaponArt.BuildPickup("Pistol", Child(shown.transform, K.V(5.5f, 0.905f, -3.3f), 110f), true);
            var reach = desk.AddComponent<BoxCollider>();
            reach.center = new Vector3(0f, 1f, 0f);
            reach.size = new Vector3(2.1f, 0.5f, 0.9f);
            var locker = desk.AddComponent<WeaponLocker>();
            P6.Set(locker, ("prompt", "Take your guns back"), ("shownWhileFull", shown), ("takeClip", SoundBuilder.Load("Pickups/Ammo")));
            P.Completer(desk, Kit.Event(locker, "onTaken"), Guns);
            UnityEventTools.AddPersistentListener(Kit.Event(locker, "onTaken"), LiftDoor.Unlock);
            K.Sign(g, "PATIENTS' PROPERTY", K.V(5.4f, 2.62f, -4.47f), 0f, 22, new Color(0.9f, 0.8f, 0.4f));
            Kit.Lamp(g, 4.9f, -2.2f, Warm, 2.2f, 5f);

            Transform cellFloor = K.Node("CellFloor", g, K.V(-10f, 0.02f, 32.6f));
            cellFloor.rotation = Quaternion.Euler(0f, 140f, 0f);
            Intake = new GameObject("Intake").AddComponent<WardIntake>();
            Intake.transform.SetParent(g, false);
            P6.Set(Intake, ("locker", locker), ("cell", cellFloor));

            // ---- what little there is
            foreach ((string what, float x, float z, float yaw) in new[] { ("BatteryPickup", -4.9f, 27.5f, 10f), ("Medkit", 9.8f, 24.3f, 200f), ("BatteryPickup", -18f, 15.2f, 60f), ("BatteryPickup", 19.8f, 15f, 30f), ("Medkit", -6.8f, 36f, 60f), ("Ammo_Pistol", 6.7f, -1.6f, 20f), ("Ammo_Shells", 6.2f, -2f, 60f), ("Medkit", -5.6f, -8.8f, 0f) })
                K.Place(what, g, K.V(x, 0.03f, z), yaw);
        }

        private static Transform Child(Transform p, Vector3 at, float yaw)
        {
            Transform place = K.Node("Place", p, at);
            place.rotation = Quaternion.Euler(0f, yaw, 0f);
            var t = new GameObject("Gun").transform; // BuildPickup lays it down at the place's origin
            t.SetParent(place, false);
            return t;
        }

        /// <summary>Raises a shutter for good when something happens elsewhere.</summary>
        private static void Opener(Transform p, Door door, UnityEngine.Events.UnityEvent when)
        {
            var o = new GameObject("Opener_" + door.name).AddComponent<DoorOpener>();
            o.transform.SetParent(p, false);
            P6.Set(o, ("door", door));
            UnityEventTools.AddPersistentListener(when, o.Open);
        }

        private static void Hiding()
        {
            Transform h = P.Group("Hiding", root);
            Transform Put(string model, Vector3 at, float yaw) => Kit.PutWorld(h, model, at, yaw);
            foreach ((float x, float z, Vector3 to) in new[] { (-6f, 32f, Vector3.forward), (-5f, 20f, Vector3.right), (-7f, 9.5f, Vector3.forward), (-14.6f, 17f, Vector3.right), (9f, 23.5f, Vector3.forward), (9.5f, 10f, Vector3.right),
                         (14f, 17f, Vector3.left), (20f, 26f, Vector3.right), (9.5f, 31f, Vector3.right), (-5f, 5f, Vector3.right), (0f, 12.5f, Vector3.left), (0f, 25.5f, Vector3.right) })
                Phase21Hiding.WallLocker(OX + x, z, to, Put, Phase21Furniture.Size);
            Physics.SyncTransforms();
            Object[] open = Phase21Hiding.Clips("LockerOpen", "DoorCreak"), close = Phase21Hiding.Clips("LockerClose", "DoorClose");
            int n = 0;
            foreach (Transform t in h.Cast<Transform>().ToArray()) if (Phase21Hiding.Locker(t, Phase21Furniture.Size("Locker"), open, close)) n++;
            foreach (Transform t in root.Find("Furniture").Cast<Transform>().Where(t => t.name == "F_HospitalBed" && t.position.x > OX - 9f).ToArray())
            {
                foreach (Collider c in t.GetComponents<Collider>()) Object.DestroyImmediate(c);
                if (Phase21Hiding.Bed(t, Phase21Furniture.Size("HospitalBed"))) n++;
            }
            Debug.Log($"[Phase 25] The Ward has {n} places to hide.");
        }

        private static void Ambience()
        {
            Transform z = P.Group("Zones", root);
            var mixer = Phase17LevelBuilder.Mixer();
            AudioClip[] far = HorrorSounds.Clips("Far");
            void Zone(string n, float x0, float x1, float z0, float z1, string clip, float volume) =>
                K.Zone("Zone_" + n, z, K.V((x0 + x1) * 0.5f, 1.5f, (z0 + z1) * 0.5f), new Vector3(x1 - x0 - 0.1f, 3f, z1 - z0 - 0.1f), clip, volume, mixer, 0.4f, far);
            Zone("WardHall", -2f, 2f, 0f, 34f, "Ambience/VentWind", 0.35f);
            Zone("WardIsolation", -12f, -2f, 24f, 34f, "Ambience/LampBuzz", 0.35f);
            Zone("WardPatients", -12f, -2f, 13f, 24f, "Ambience/LowDrone", 0.4f);
            Zone("WardLaundry", -12f, -2f, 2f, 13f, "Ambience/Drips", 0.45f);
            Zone("WardShowers", -22f, -12f, 13f, 24f, "Ambience/Drips", 0.65f);
            Zone("WardTreatment", 2f, 12f, 25f, 34f, "Ambience/FacilityHum", 0.4f);
            Zone("WardDay", 2f, 12f, 14f, 25f, "Ambience/ElectricBuzz", 0.22f);
            Zone("WardOffice", 2f, 12f, 2f, 14f, "Ambience/LowDrone", 0.5f);
            Zone("WardTheatre", 12f, 22f, 14f, 34f, "Ambience/LowDrone", 0.45f);
            Zone("WardSurgery", -8f, 8f, 34f, 44f, "Ambience/VentWind", 0.45f);
            Zone("WardReception", -8f, 8f, -10f, 0f, "Ambience/FacilityHum", 0.35f);
        }
    }
}
