using System.Collections.Generic;
using System.Linq;
using HorrorGame.Healing;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using K = HorrorGame.EditorTools.Phase11LevelBuilder;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// Phase 21, part 1: real furniture. The old boxes stay as invisible colliders (cover, pickups lying
    /// on them and saved games depend on them); a model is fitted to each. Extra props fill the rooms.
    /// Everything it adds sits under one object at the end of the scene, so it can be run again at any time.
    /// </summary>
    public static class Phase21Furniture
    {
        private const string RootName = "Phase21_Furniture";
        private const string L1 = "Phase17_Content/Sublevel3/", L2 = "Phase17_Content/Sublevel4/", L3 = "Phase17_Content/Sublevel5/", L4 = "Phase17_Content/Sublevel6/";
        private const string Q2 = "Phase11_Content/", Q3 = "Phase12_Content/Sublevel5/", Q4 = "Phase12_Content/Sublevel6/";

        private static Transform root;
        private static int swapped, props;
        private static readonly Dictionary<string, Bounds> sizes = new Dictionary<string, Bounds>();

        /// <summary>For the bridge: refurnishes the saved game scene without rebuilding the rest.</summary>
        public static void Apply()
        {
            var scene = EditorSceneManager.OpenScene(Phase6GameLoopBuilder.GameScenePath, OpenSceneMode.Single);
            Furnish();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        public static void Furnish()
        {
            sizes.Clear();
            swapped = props = 0;
            FurnitureImporter.Import();
            DeadWorker.Make();
            K.LoadMaterials();
            GameObject old = GameObject.Find(RootName);
            if (old != null) Object.DestroyImmediate(old);
            root = new GameObject(RootName).transform;
            root.gameObject.AddComponent<AI.NotWalkable>();

            Level1();
            Level2();
            Level3();
            Level4();
            Medkits();
            Bodies();
            Specimens();
            Physics.SyncTransforms();
            Dress();
            Physics.SyncTransforms();
            int hiding = Phase21Hiding.Place(root, (model, at, yaw) => Put(model, at, yaw), Size);
            Debug.Log($"[Furniture] {swapped} pieces fitted, {props} props added, {hiding} places to hide.");
        }

        // ============================================================================ the rooms

        private static void Level1()
        {
            Swap(One("Level/SecurityOffice/Desk"), "Desk", 180f);
            Swap(One("Level/SecurityOffice/Locker"), "Locker", 180f);
            Screen("Level/SecurityOffice/Monitor", "Level/SecurityOffice/Cube", 180f);
            Swap(One("Level/SideRoom/Table"), "TableSmall", 0f);
            Swap(One("Level/SideRoom/Shelf"), "Rack", 0f, 2);
            Crates("Level/SideRoom/Crate_A", "Level/SideRoom/Crate_B", "Phase2_Content/Crate", "Phase10_Content/SupplyCrate", "Phase10_Content/FlareCrate");

            // Crew quarters
            foreach (Transform frame in All(L1 + "CrewQuarters/BunkFrame").Where(t => t.position.y < 1f))
                Swap(Near(frame, 1.3f, L1 + "CrewQuarters/BunkFrame", L1 + "CrewQuarters/Mattress", L1 + "CrewQuarters/BunkPost"), "Bunk", 90f);
            Tables(L1 + "CrewQuarters", "TablePainted", 0f);
            foreach (Transform stool in All(L1 + "CrewQuarters/Stool")) Swap(new[] { stool }, "Stool", 20f * stool.position.x);
            Swap(One(L1 + "CrewQuarters/Locker_Crew"), "Locker", 90f, 2);
            Swap(One(L1 + "CrewQuarters/Cabinet_Crew"), "ToolCart", 180f);

            // Washroom
            for (int i = 0; i < 3; i++)
            {
                Transform sink = One(L1 + "Washroom/Sink_" + i)[0];
                Hide(sink);
                Put("Sink", new Vector3(sink.position.x, 0.42f, 1.02f + Size("Sink").size.z * 0.5f), 0f);
                Transform toilet = One(L1 + "Washroom/Toilet_" + i)[0];
                Hide(toilet);
                string model = i == 1 ? "ToiletOld" : "Toilet";
                Put(model, new Vector3(toilet.position.x, i == 1 ? 0.012f : 0f, 11.36f - Size(model).size.z * 0.5f), 180f);
            }
            Material mirror = K.Lit("L1_Mirror", new Color(0.72f, 0.76f, 0.75f), 1f, 0.93f);
            foreach (Transform glass in All(L1 + "Washroom/Cube")) if (glass.localScale.x > 3f) glass.GetComponent<MeshRenderer>().sharedMaterial = mirror;
            foreach (Transform pipe in All(L1 + "Washroom/Cylinder").Where(t => t.position.z < 1.5f)) Hide(pipe);
            Transform tip = One(L1 + "Washroom/Note_Workshop")[0]; // lay on the sink that now has a basin: taped to the wall instead
            tip.SetPositionAndRotation(new Vector3(-13.6f, 1.45f, 1.025f), Quaternion.Euler(90f, 180f, 0f));

            // Generator room
            Machine(L1 + "GeneratorRoom", 0, "BigGenerator");
            Swap(One(L1 + "GeneratorRoom/Tank_Fuel"), "BarrelC", 0f, 2, 2, 2);
            Crates(L1 + "GeneratorRoom/Crate_Gen");

            // Locker room
            for (int i = 0; i < 6; i++) Swap(One(L1 + "LockerRoom/Locker_" + i), "Locker", -90f);
            Swap(Enumerable.Range(0, 5).SelectMany(i => One(L1 + "LockerRoom/LockerN_" + i)).ToArray(), "LockerBlue", 180f, 2);
            Swap(One(L1 + "LockerRoom/Bench"), "TableLow", 90f, 2);

            // Workshop
            Tables(L1 + "Workshop", null, 180f);
            Shelves(L1 + "Workshop");
        }

        private static void Level2()
        {
            Swap(One(Q2 + "ColdLab/Workbench"), "TablePainted", 0f);
            Swap(One(Q2 + "ColdLab/Cabinet_Lab"), "Locker", 180f);
            foreach (Transform sheet in All(Q2 + "ColdLab/Cube").Where(t => t.position.y > 0.7f)) Hide(sheet);
            Hide(One(Q2 + "ColdLab/Gurney")[0]);
            foreach (Transform leg in All(Q2 + "ColdLab/Leg").Concat(All(Q2 + "ColdLab/GurneyLeg"))) Hide(leg);
            Put("AsylumChair", new Vector3(55.8f, 0f, 24.2f), 90f);
            Crates(Q2 + "Lobby/Crate_Lobby_1", Q2 + "Lobby/Crate_Lobby_2", Q2 + "Storage/Crate_Big", Q2 + "Storage/Crate_Small", L2 + "SupplyCage/Crate_Fuse",
                L2 + "LoadingDock/Crate_A", L2 + "LoadingDock/Crate_B", L2 + "LoadingDock/Crate_C");
            Transform barrier = One(Q2 + "Lobby/Barrier")[0];
            Hide(barrier);
            Put("RoadBarrier", Floor(barrier), 0f);
            barrier.localScale = new Vector3(1.55f, 0.84f, 0.5f);
            barrier.position = new Vector3(barrier.position.x, 0.42f, barrier.position.z);

            Swap(One(Q2 + "Records/Desk"), "Desk", 180f);
            for (int i = 0; i < 6; i++)
            {
                Bounds b = Box(One(Q2 + "Records/Filing_" + i)[0]);
                Hide(One(Q2 + "Records/Filing_" + i)[0]);
                for (int k = 0; k < 2; k++)
                    Put((i * 2 + k) % 5 == 1 ? "Filing" : "FilingClosed", new Vector3(b.min.x + 0.33f, 0f, b.center.z + (k - 0.5f) * 0.44f), 90f);
            }
            Swap(One(Q2 + "Records/Shelf_Records"), "Bookshelf", 0f, 2);
            Swap(One(Q2 + "Storage/Pallet"), "Pallet", 90f);
            foreach (int z in new[] { 18, 22, 26 }) Shelves(Q2 + "Storage/Shelf_" + z);

            // Autopsy and morgue
            Swap(All(L2 + "Autopsy/Slab_25").Concat(All(L2 + "Autopsy/SlabLeg_25")).ToArray(), "Autopsy", LongSide("Autopsy", true));
            Hide(One(L2 + "Autopsy/Slab_28")[0]);
            Hide(One(L2 + "Autopsy/SlabLeg_28")[0]);
            Hide(One(L2 + "Autopsy/CoveredBody")[0]);
            Put("CoveredBody", new Vector3(45.8f, 0f, 28f), 90f);
            Swap(One(L2 + "Autopsy/Cabinet_Aut"), "Locker", 0f, 2);
            Swap(One(L2 + "Autopsy/Trolley"), "ToolCart", 90f);
            MorgueDrawers();
            Swap(One(L2 + "MorgueRoom/Slab_End"), "StorageCart", 0f, 2);

            // Loading dock and cage
            Swap(One(L2 + "LoadingDock/Pallets"), "Pallet", 90f, 1, 3);
            Hide(One(L2 + "LoadingDock/Forklift_Body")[0]);
            Hide(One(L2 + "LoadingDock/Forklift_Mast")[0]);
            foreach (Transform fork in All(L2 + "LoadingDock/Forklift_Fork")) Hide(fork);
            Put("Forklift", new Vector3(75f, 0f, 22.85f), 0f);
            Shelves(L2 + "SupplyCage");
        }

        private static void Level3()
        {
            Swap(One(Q3 + "Junction/Bench_Junction"), "TablePainted", 0f);
            for (int i = 0; i < 3; i++) Swap(One(Q3 + "Junction/Cabinet_" + i), "ServerRack", -90f);
            Swap(One(Q3 + "ControlRoom/Desk_Control"), "Desk", 180f);
            Swap(One(L3 + "FilterPlant/Cabinet_Filter"), "Locker", 180f, 2);
            Tables(L3 + "FilterPlant", null, 180f);
            Tables(L3 + "PumpGallery", null, 180f);
            for (int i = 0; i < 3; i++) Machine(L3 + "PumpGallery", i, "Generator");
            Machine(L3 + "TurbineRoom", 0, "BigGenerator");
            Crates(L3 + "TurbineRoom/Crate_A", L3 + "TurbineRoom/Crate_B", L3 + "TurbineRoom/Crate_C");
        }

        private static void Level4()
        {
            Swap(One(Q4 + "Notes/Desk_W"), "Desk", 0f);
            Swap(One(Q4 + "Notes/Desk_E"), "Desk", 180f);
            Crates(Q4 + "Notes/Crate_S");
            Tables(L4 + "Observation", "Desk", 0f);
            Screens(L4 + "Observation/Monitor", L4 + "Observation/Cube");
            Swap(One(L4 + "Observation/Cabinet_Obs"), "Locker", 180f, 3);
            foreach (Transform rack in All(L4 + "Servers/Rack")) Swap(new[] { rack }, "ServerRack", rack.position.z < 26f ? 0f : 180f, 2);
            Tables(L4 + "SpecimenLab", "TablePainted", 0f);
            Tables(L4 + "MedBay", "Desk", 180f);
            foreach (Transform bed in All(L4 + "MedBay/Bed"))
            {
                Hide(bed);
                Put("HospitalBed", new Vector3(bed.position.x, 0f, bed.position.z), 0f, 0.88f);
            }
            foreach (Transform frame in All(L4 + "MedBay/BedFrame")) Hide(frame);
            Material cloth = K.Lit("L4_WardCurtain", new Color(0.36f, 0.45f, 0.43f), 0f, 0.15f);
            foreach (Transform screen in All(L4 + "MedBay/Screen"))
            {
                Hide(screen);
                var go = new GameObject("WardScreen").transform;
                go.SetParent(root, false);
                go.position = Floor(screen);
                Part(go, PropMeshes.Curtain(), cloth, new Vector3(0f, 0.18f, 0f));
                Part(go, PropMeshes.CurtainFrame(), K.pipeMat, Vector3.zero);
                swapped++;
            }
        }

        /// <summary>First-aid kits: the white case from the wall, lying down.</summary>
        private static void Medkits()
        {
            foreach (MedkitPickup kit in Object.FindObjectsByType<MedkitPickup>(FindObjectsInactive.Include))
            {
                Transform visual = kit.transform.Find("Visual");
                if (visual == null) continue;
                Transform before = visual.Find("Case");
                if (before != null) Object.DestroyImmediate(before.gameObject);
                foreach (MeshRenderer r in visual.GetComponentsInChildren<MeshRenderer>(true))
                    if (r.GetComponent<TextMesh>() == null) r.enabled = false;
                GameObject model = Object.Instantiate(ArtImporter.Prefab("F_Medkit"), visual, false);
                model.name = "Case";
                model.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                model.transform.localPosition = new Vector3(0f, 0.055f, 0.11f);
                swapped++;
            }
        }

        /// <summary>The dead workers were capsules.</summary>
        private static void Bodies()
        {
            foreach (string path in new[] { L2 + "MorgueRoom/Body", Q3 + "Pit/Body", L3 + "PumpGallery/Body" })
                foreach (Transform body in All(path))
                {
                    foreach (MeshRenderer r in body.GetComponentsInChildren<MeshRenderer>())
                        if (!r.sharedMaterial.name.Contains("Blood")) r.enabled = false;
                    Put("DeadSitting", body.TransformPoint(new Vector3(0f, 0f, -0.05f)), body.eulerAngles.y);
                }
        }

        /// <summary>What floats in the tanks.</summary>
        private static void Specimens()
        {
            int i = 0;
            foreach (string room in new[] { Q2 + "ColdLab", L4 + "SpecimenLab" })
                for (int n = 0; n < 5; n++)
                {
                    Transform tank = GameObject.Find($"{room}/Tank_{n}")?.transform;
                    Transform capsule = tank != null ? tank.Find("Capsule") : null;
                    if (capsule == null) continue;
                    foreach (MeshRenderer r in tank.GetComponentsInChildren<MeshRenderer>())
                        if (r.name == "Capsule" || r.name == "Sphere") r.enabled = false;
                    Bounds fluid = Box(tank.Find("Cylinder"));
                    i++;
                    Transform body = Put("DeadFloating", new Vector3(fluid.center.x, 0.42f + 0.06f * (i % 3), fluid.center.z), 70f + i * 47f, 0.88f);
                    body.name = "F_Corpse"; // see Phase21Scares.Corpse
                    body.localScale = new Vector3(0.72f, 0.86f, 0.72f); // so it fits the glass
                    body.rotation *= Quaternion.Euler(4f * (i % 2), 0f, 5f - 3f * (i % 4));
                }
        }

        // ============================================================================ extra props

        /// <summary>Things people left behind. Each is placed only where the spot is really free.</summary>
        private static void Dress()
        {
            // Level 1
            Prop("ChairSchool", 4.3f, 0f, 4.7f, 160f); Prop("TrashCan", -2.4f, 0f, 19.8f, 200f, 0.7f);
            Prop("Clipboard", 4.95f, 0.8f, 5.75f, 170f);
            Prop("ToolChest", -5.3f, 0.8f, 17.7f, 180f, 0.8f); Prop("CardboardBox", -3.2f, 0f, 18.4f, 25f);
            Prop("TrashBag", -11.4f, 0f, 7.2f, 40f); Prop("TelevisionA", -7.2f, 0.8f, 8.1f, 180f); Prop("ChairPlastic", -9.2f, 0f, 9.6f, 200f);
            Prop("ChairSchool", -4.6f, 0f, 9.3f, 215f); Prop("Extinguisher", -2.2f, 0f, 6.6f, -90f);
            Prop("WetFloorSign", -15.2f, 0f, 5f, 35f); Prop("TrashCan", -18.2f, 0f, 3f, 80f, 0.75f);
            Prop("Jerrycan", 9.3f, 0f, 9.1f, 70f); Prop("Jerrycan", 9.2f, 0f, 9.5f, 20f); Prop("PortableGenerator", 3.1f, 0f, 15.4f, 65f); Prop("PropaneTank", 2.1f, 0f, 14.2f, 0f);
            Prop("TrashBag", 12f, 0f, 9f, 0f); Prop("Crutches", 17.3f, 0f, 14.4f, -80f);
            Prop("Vice", 10.1f, 0.89f, 7.1f, 180f); Prop("Toolbox", 8.4f, 0.8f, 7.3f, 200f); Prop("HandTruck", 13.4f, 0f, 5.6f, -100f); Prop("DeskLamp", 12.9f, 0.89f, 3.7f, 200f); Prop("StoolTall", 11.2f, 0f, 4.6f, 0f);
            // Level 2
            Prop("Microscope", 54.75f, 0.9f, 31.45f, 160f); Prop("ChemistrySet", 55.35f, 0.9f, 31.55f, 180f, 0.7f); Prop("Wheelchair", 57.3f, 0f, 23.6f, 215f);
            Prop("Stool", 54.9f, 0f, 30.3f, 0f); Prop("ChairGreen", 54.7f, 0f, 14.9f, 20f); Prop("Binder", 55.75f, 0.8f, 16.05f, 200f);
            Prop("CardboardBox", 57.6f, 0f, 9.2f, 60f); Prop("CardboardBox", 57.75f, 0f, 9.8f, 10f); Prop("StorageCart", 68.7f, 0f, 20f, 85f); Prop("BarrelA", 69.6f, 0f, 14.5f, 0f); Prop("BarrelB", 69.55f, 0f, 13.8f, 60f);
            Prop("Wheelchair", 48.6f, 0f, 27.4f, 240f); Prop("AsylumChair", 42.2f, 0f, 24.2f, 60f); Prop("FirstAidOpen", 47.65f, 0.9f, 26.2f, 100f, 0.9f);
            Prop("BodyBag", 42.6f, 0f, 18.9f, 80f); Prop("BodyBag", 44.1f, 0f, 19.2f, 95f); Prop("Gurney", 45.2f, 0f, 14.6f, 12f);
            Prop("HandTruck", 78.6f, 0f, 25.4f, -80f); Prop("RoadBarrier", 72.4f, 0f, 26.8f, 25f); Prop("BarrelC", 66.4f, 0f, 27.6f, 0f); Prop("BarrelA", 67f, 0f, 28.1f, 100f); Prop("Pallet", 77.4f, 0f, 18.6f, 15f);
            Prop("Compressor", 68.6f, 0f, 24.6f, 20f); Prop("AmmoBox", 69.3f, 0f, 6f, 30f); Prop("MilitaryCrateLow", 72.6f, 0f, 6f, 5f);
            // Level 3
            Prop("Toolbox", 125.1f, 0.9f, 28.5f, 190f); Prop("GasMask", 127.3f, 0f, 27.6f, -80f); Prop("ChairSchool", 108.7f, 0f, 14.6f, 10f); Prop("TelevisionB", 109.6f, 0.8f, 15.6f, 180f);
            Prop("Radio", 108.3f, 0.8f, 15.65f, 180f, 0.8f); Prop("ToolCart", 138.9f, 0f, 15.6f, 90f); Prop("BarrelA", 139f, 0f, 11.2f, 0f); Prop("BarrelC", 138.9f, 0f, 11.9f, 0f);
            Prop("Motor", 110f, 0f, 19.6f, -90f); Prop("Extinguisher", 110.6f, 0f, 25.4f, -90f); Prop("Compressor", 139f, 0f, 27.6f, 180f); Prop("HandTruck", 131.2f, 0f, 29.2f, 180f);
            // Level 4
            Prop("ChairSchool", 169.3f, 0f, 23.9f, 190f); Prop("ChairSchool", 171.6f, 0f, 24.1f, 230f); Prop("ChairSchool", 174.9f, 0f, 23.9f, 170f); Prop("Binder", 170f, 0.8f, 23.1f, 10f); Prop("Clipboard", 174f, 0.8f, 23.15f, -15f);
            Prop("ServerConsole", 193f, 0f, 28.8f, 180f); Prop("ChemistrySet", 168.1f, 0.8f, 0.1f, 180f, 0.9f); Prop("Microscope", 170f, 0.8f, 0.2f, 200f); Prop("StoolTall", 168.6f, 0f, 1.1f, 0f);
            Prop("Wheelchair", 197.2f, 0f, -1.4f, -60f); Prop("Gurney", 190.2f, 0f, 1.2f, 80f); Prop("FirstAidOpen", 193.1f, 0.8f, 3.4f, 190f); Prop("Crutches", 187.1f, 0f, 3.5f, 90f);
            Prop("CoveredBody", 164.6f, 0f, 2.4f, 90f); Prop("DeadLying", 174.6f, 0f, 27.6f, 200f); Prop("DeadLying", 183.4f, 0f, 29f, 110f);
        }

        private static void Prop(string model, float x, float y, float z, float yaw, float scale = 1f)
        {
            Bounds size = Size(model);
            var centre = new Vector3(x, y + size.size.y * scale * 0.5f + 0.03f, z);
            var half = new Vector3(size.extents.x * scale * 0.9f, size.extents.y * scale * 0.9f, size.extents.z * scale * 0.9f);
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
            Collider hit = Physics.OverlapBox(centre, half, turn, ~0, QueryTriggerInteraction.Collide).FirstOrDefault(c => !c.isTrigger || c.GetComponentInParent<Interaction.Interactable>() != null || c.GetComponent<MedkitPickup>() != null);
            if (hit != null) { Debug.LogWarning($"[Furniture] No room for {model} at {x:0.0},{z:0.0}: {hit.transform.parent?.name}/{hit.name}"); return; }
            if (!Physics.Raycast(centre, Vector3.down, half.y + 0.25f, ~0, QueryTriggerInteraction.Ignore)) { Debug.LogWarning($"[Furniture] Nothing under {model} at {x:0.0},{z:0.0}"); return; }
            Transform t = Put(model, new Vector3(x, y, z), yaw, scale);
            swapped--;
            props++;
            if (size.size.y * scale < 0.15f) return;
            var box = t.gameObject.AddComponent<BoxCollider>();
            box.center = size.center;
            box.size = Vector3.Scale(size.size, new Vector3(0.92f, 1f, 0.92f));
            if (model != "CardboardBox" && model != "TrashBag" && !model.StartsWith("BodyBag") && !model.StartsWith("Dead")) t.gameObject.tag = "Metal";
        }

        // ============================================================================ fitting

        /// <summary>Hides some blocks and fills their space with copies of a model: across (along its width), up and deep.</summary>
        private static void Swap(Transform[] blocks, string model, float yaw, int across = 1, int up = 1, int deep = 1)
        {
            if (blocks.Length == 0) { Debug.LogWarning("[Furniture] Nothing to replace with " + model); return; }
            Bounds space = Box(blocks[0]);
            foreach (Transform t in blocks) { space.Encapsulate(Box(t)); Hide(t); }
            Fill(space, model, yaw, across, up, deep);
        }

        private static void Fill(Bounds space, string model, float yaw, int across = 1, int up = 1, int deep = 1)
        {
            Bounds size = Size(model);
            bool turned = Mathf.Abs(Mathf.Sin(yaw * Mathf.Deg2Rad)) > 0.9f;
            float width = (turned ? space.size.z : space.size.x) / across, depth = (turned ? space.size.x : space.size.z) / deep, height = space.size.y / up;
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
            for (int i = 0; i < across; i++)
                for (int j = 0; j < up; j++)
                    for (int k = 0; k < deep; k++)
                    {
                        Vector3 at = new Vector3(space.center.x, space.min.y + j * height, space.center.z)
                                     + turn * new Vector3((i - (across - 1) * 0.5f) * width, 0f, (k - (deep - 1) * 0.5f) * depth);
                        Transform t = Put(model, at, yaw);
                        t.localScale = new Vector3(width / size.size.x, height / size.size.y, depth / size.size.z);
                    }
        }

        private static Transform Put(string model, Vector3 at, float yaw, float scale = 1f)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(ArtImporter.Prefab("F_" + model), root);
            go.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            go.transform.localScale = Vector3.one * scale;
            foreach (Transform t in go.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
            swapped++;
            return go.transform;
        }

        // Boxy models that a wooden crate can become.
        private static readonly string[] CrateModels = { "MilitaryCrate", "CrateLong", "CrateLow", "CardboardBox" };

        /// <summary>Fills a cube with a pile of whichever crates need the least stretching.</summary>
        private static void Crates(params string[] paths)
        {
            foreach (string path in paths)
                foreach (Transform block in One(path))
                {
                    Bounds b = Box(block);
                    string best = null;
                    float bestCost = float.MaxValue, bestYaw = 0f;
                    int bx = 1, by = 1, bz = 1;
                    foreach (string model in CrateModels)
                        foreach (float yaw in new[] { 0f, 90f })
                            for (int x = 1; x <= 2; x++) for (int y = 1; y <= 3; y++) for (int z = 1; z <= 3; z++)
                            {
                                Vector3 s = Size(model).size, w = yaw > 0f ? new Vector3(b.size.z, b.size.y, b.size.x) : b.size;
                                float a = Mathf.Log(w.x / x / s.x), c = Mathf.Log(w.y / y / s.y), d = Mathf.Log(w.z / z / s.z);
                                float cost = Mathf.Max(Mathf.Abs(a - c), Mathf.Max(Mathf.Abs(c - d), Mathf.Abs(a - d))) + 0.5f * Mathf.Abs(a + c + d) / 3f + 0.03f * x * y * z + (model == "CardboardBox" && b.size.y > 0.75f ? 0.4f : 0f);
                                if (cost < bestCost) { bestCost = cost; best = model; bestYaw = yaw; bx = x; by = y; bz = z; }
                            }
                    Hide(block);
                    Fill(b, best, bestYaw + (Mathf.RoundToInt(b.center.x * 3f) % 2 == 0 ? 0f : 180f), bx, by, bz);
                }
        }

        /// <summary>Tables made of a top and four legs. Without a model name, one is picked by material and width.</summary>
        private static void Tables(string room, string model, float yaw)
        {
            foreach (Transform top in All(room + "/TableTop"))
            {
                Bounds b = Box(top);
                bool wood = top.GetComponent<MeshRenderer>().sharedMaterial.name.Contains("Wood");
                string pick = model ?? (wood ? "TablePainted" : "Desk");
                int n = pick == "Desk" && b.size.x > 2.6f ? 2 : 1;
                Transform[] all = All(room + "/TableLeg").Where(l => b.Contains(new Vector3(l.position.x, b.center.y, l.position.z))).Append(top).ToArray();
                Swap(all, pick, yaw, n);
            }
        }

        private static void Machine(string room, int index, string model)
        {
            Transform body = All(room + "/Machine_Body")[index];
            Bounds b = Box(body);
            Hide(body);
            foreach (Transform top in All(room + "/Machine_Top").Where(t => Mathf.Abs(t.position.z - b.center.z) < 0.5f)) { b.Encapsulate(Box(top)); Hide(top); }
            foreach (Transform wheel in All(room + "/Cylinder").Where(t => t.localScale.y < 0.1f && Mathf.Abs(t.position.z - b.max.z) < 0.4f)) Hide(wheel);
            Bounds size = Size(model);
            Fill(b, model, size.size.z > size.size.x ? 90f : 0f);
        }

        /// <summary>Shelves made of boards, uprights and boxes become racks full of real things.</summary>
        private static void Shelves(string room)
        {
            float[] levels = Levels("Rack");
            foreach (IGrouping<string, Transform> unit in room.Contains("/Shelf_")
                         ? All(room + "/Board_0.4").Concat(All(room + "/Board_1.2")).Concat(All(room + "/Board_2")).GroupBy(_ => "all").ToArray()
                         : All(room + "/Board").GroupBy(t => $"{t.position.x:0.0},{t.position.z:0.0}").ToArray())
            {
                Transform[] boards = unit.OrderBy(t => t.position.y).ToArray();
                Bounds b = Box(boards[0]);
                foreach (Transform t in boards) Hide(t);
                var area = new Bounds(new Vector3(b.center.x, 1.2f, b.center.z), new Vector3(b.size.x + 0.1f, 2.6f, b.size.z + 0.1f));
                foreach (Transform t in All(room + "/Upright").Where(t => area.Contains(t.position))) Hide(t);
                bool alongZ = b.size.z > b.size.x;
                float length = Mathf.Max(b.size.x, b.size.z);
                int n = Mathf.RoundToInt(length / 0.98f);
                const float height = 2.15f;
                Fill(new Bounds(new Vector3(b.center.x, height * 0.5f, b.center.z), new Vector3(b.size.x, height, b.size.z)), "Rack", alongZ ? 90f : 0f, n);

                // The boards and what lies on them move to the real shelves.
                float scale = height / Size("Rack").size.y;
                Transform[] boxes = All(room + "/Box").Where(t => area.Contains(t.position)).ToArray();
                for (int i = 0; i < boards.Length; i++)
                {
                    float before = Box(boards[i]).max.y, after = levels[Mathf.Min(i, levels.Length - 1)] * scale;
                    foreach (Transform box in boxes.Where(t => t.position.y > before - 0.05f && t.position.y < before + 0.5f)) OnShelf(box, after, alongZ);
                    foreach (Transform item in Pickups().Where(t => area.Contains(t.position) && Mathf.Abs(t.position.y - before) < 0.25f))
                        item.position += Vector3.up * (after - before);
                    boards[i].position += Vector3.up * (after - before);
                }
            }
        }

        private static readonly string[] ShelfThings = { "CardboardBox", "PlasticCrate", "CrateLow", "CardboardBox", "Toolbox", "AmmoBox", "MedicalBox", "CardboardBox", "Jerrycan" };

        private static void OnShelf(Transform box, float height, bool alongZ)
        {
            Hide(box);
            string model = ShelfThings[Mathf.Abs(Mathf.RoundToInt(box.position.x * 7f + box.position.z * 13f)) % ShelfThings.Length];
            Vector3 size = Size(model).size;
            float scale = Mathf.Min(1f, Mathf.Min(0.46f / size.y, Mathf.Min(0.62f / size.x, 0.5f / size.z)));
            var at = new Vector3(box.position.x, height, box.position.z);
            float turn = Mathf.Sin(box.position.x * 5f + box.position.z) * 12f;
            Put(model, at, (alongZ ? 90f : 0f) + turn, scale);
            box.localScale = alongZ ? new Vector3(size.z, size.y, size.x) * scale : size * scale;
            box.position = at + Vector3.up * (size.y * scale * 0.5f);
        }

        /// <summary>The heights of a shelf model's boards, lowest first, from its mesh: where most of the upward faces are.</summary>
        private static float[] Levels(string model)
        {
            Mesh mesh = ArtImporter.Prefab("F_" + model).GetComponentInChildren<MeshFilter>().sharedMesh;
            Vector3[] v = mesh.vertices;
            int[] t = mesh.triangles;
            var area = new SortedDictionary<int, float>();
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 n = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]);
                if (n.y < n.magnitude * 0.9f) continue;
                int key = Mathf.RoundToInt((v[t[i]].y + v[t[i + 1]].y + v[t[i + 2]].y) / 3f * 50f);
                area.TryGetValue(key, out float sum);
                area[key] = sum + n.magnitude * 0.5f;
            }
            float most = area.Values.Max();
            var levels = new List<float>();
            foreach (var a in area.Where(a => a.Value > most * 0.4f))
                if (levels.Count == 0 || a.Key / 50f - levels[levels.Count - 1] > 0.1f) levels.Add(a.Key / 50f); else levels[levels.Count - 1] = a.Key / 50f;
            return levels.ToArray();
        }

        private static void Screen(string monitor, string glow, float yaw)
        {
            Transform m = One(monitor)[0], g = One(glow)[0];
            Place(m, g, yaw);
        }

        private static void Screens(string monitors, string glow)
        {
            Transform[] lit = All(glow);
            foreach (Transform m in All(monitors))
                Place(m, lit.OrderBy(g => (g.position - m.position).sqrMagnitude).First(), 0f);
        }

        /// <summary>A tube monitor instead of a flat box; its old glowing quad becomes the picture.</summary>
        private static void Place(Transform monitor, Transform glow, float yaw)
        {
            Bounds b = Box(monitor);
            Hide(monitor);
            Transform t = Put("Monitor", new Vector3(b.center.x, 0.8f, b.center.z), yaw, 1.05f);
            Bounds size = Size("Monitor");
            glow.SetPositionAndRotation(t.TransformPoint(new Vector3(0f, size.size.y * 0.56f, size.extents.z * 0.86f)), Quaternion.Euler(0f, yaw, 0f));
            glow.localScale = new Vector3(0.25f, 0.2f, 0.004f);
        }

        private static void MorgueDrawers()
        {
            Material steel = K.Lit("L2_MorgueSteel", new Color(0.46f, 0.48f, 0.49f), 0.75f, 0.48f);
            var normal = K.liftMat.GetTexture("_BumpMap");
            foreach (Transform d in All(L2 + "MorgueRoom/Drawer"))
            {
                Bounds b = Box(d);
                float side = b.center.x < 45f ? 1f : -1f; // which way it opens
                bool open = b.size.x > 1f;
                Hide(d);
                var go = new GameObject("MorgueDrawer").transform;
                go.SetParent(root, false);
                go.SetPositionAndRotation(new Vector3(side > 0f ? b.max.x : b.min.x, b.center.y, b.center.z), Quaternion.Euler(0f, side * 90f, 0f));
                Part(go, PropMeshes.MorgueFront(), steel, Vector3.zero);
                Part(go, PropMeshes.MorgueHandle(), K.darkMat, Vector3.zero);
                Part(go, PropMeshes.MorgueLabel(), K.paperMat, Vector3.zero);
                if (open)
                {
                    Part(go, PropMeshes.MorgueTray(), steel, Vector3.zero);
                    Transform bag = Put("BodyBag", go.TransformPoint(new Vector3(0f, -0.2f, -0.75f)), side * 90f + 90f, 0.72f);
                    bag.localScale = new Vector3(0.68f, 0.8f, 0.8f);
                }
                else Part(go, PropMeshes.MorgueSides(), steel, Vector3.zero);
                swapped++;
            }
        }

        private static void Part(Transform parent, Mesh mesh, Material material, Vector3 at)
        {
            var go = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            go.isStatic = true;
        }

        // ============================================================================ finding things

        internal static Bounds Size(string model)
        {
            if (sizes.TryGetValue(model, out Bounds b)) return b;
            GameObject prefab = ArtImporter.Prefab("F_" + model);
            if (prefab == null) throw new System.InvalidOperationException("Furniture model missing: " + model);
            bool any = false;
            foreach (MeshFilter f in prefab.GetComponentsInChildren<MeshFilter>())
            {
                Bounds m = f.sharedMesh.bounds;
                m.center += f.transform.localPosition;
                if (any) b.Encapsulate(m); else { b = m; any = true; }
            }
            return sizes[model] = b;
        }

        /// <summary>The yaw that lays a model's long side along x (or z).</summary>
        private static float LongSide(string model, bool alongX)
        {
            Vector3 s = Size(model).size;
            return s.x > s.z == alongX ? 0f : 90f;
        }

        private static Transform[] All(string path)
        {
            int cut = path.LastIndexOf('/');
            Transform parent = GameObject.Find(path.Substring(0, cut))?.transform;
            if (parent == null) return new Transform[0];
            string name = path.Substring(cut + 1);
            return parent.Cast<Transform>().Where(t => t.name == name).ToArray();
        }

        private static Transform[] One(string path)
        {
            Transform[] found = All(path);
            if (found.Length == 0) throw new System.InvalidOperationException("Not in the scene: " + path);
            return found;
        }

        private static Transform[] Near(Transform centre, float reach, params string[] paths) =>
            paths.SelectMany(All).Where(t => Vector2.Distance(new Vector2(t.position.x, t.position.z), new Vector2(centre.position.x, centre.position.z)) < reach
                                             && Mathf.Abs(t.position.x - centre.position.x) < 0.7f).ToArray();

        private static Transform[] pickups;
        private static IEnumerable<Transform> Pickups() =>
            pickups != null && pickups.Length > 0 && pickups[0] != null ? pickups : pickups =
                Object.FindObjectsByType<Weapons.AmmoPickup>(FindObjectsInactive.Include).Select(p => p.transform)
                    .Concat(Object.FindObjectsByType<MedkitPickup>(FindObjectsInactive.Include).Select(p => p.transform))
                    .Concat(Object.FindObjectsByType<Interaction.Interactable>(FindObjectsInactive.Include).Where(i => i is Interaction.ItemPickup || i is Interaction.NotePickup || i is Interaction.WeaponPickup).Select(p => p.transform)).ToArray();

        /// <summary>The space a block takes up: all of them are upright cubes, cylinders or nothing at all.</summary>
        private static Bounds Box(Transform t)
        {
            var r = t.GetComponent<MeshRenderer>();
            return r != null ? r.bounds : new Bounds(t.position, Vector3.zero);
        }

        private static Vector3 Floor(Transform t) { Bounds b = Box(t); return new Vector3(b.center.x, b.min.y, b.center.z); }

        private static void Hide(Transform t)
        {
            var r = t.GetComponent<MeshRenderer>();
            if (r != null) r.enabled = false;
        }
    }
}
