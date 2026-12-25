using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// Turns the downloaded furniture (Art/Models/Source~/Furniture) into prefabs named "F_...":
    /// real size, standing on the floor with its origin at the bottom centre and its front facing +z.
    /// Runs only for models that are missing. Credits and licences: Docs/Phase21_Setup.md.
    /// </summary>
    public static class FurnitureImporter
    {
        private const int Version = 1;
        private static string Folder => ArtImporter.Source + "/Furniture/";

        private sealed class Item
        {
            public string name, file;
            public float size;                       // height in metres; 0 keeps the file's own scale
            public char axis = 'y';                  // which measure "size" is
            public Vector3 turn;                     // so that the front faces +z
            public string[] skip = new string[0];    // nodes left out (ground planes, loose bits)
            public string only;                      // a material: everything else is left out
            public string[] moving = new string[0];  // nodes that stay separate, turning around their edge
            public Color tint = Color.white;
            public float smoothness = 0.8f;
            public bool leaves;                      // pictures with holes: cut out, both sides lit
        }

        private static Item I(string name, string file, float size = 0f, float yaw = 0f) =>
            new Item { name = "F_" + name, file = file, size = size, turn = new Vector3(0f, yaw, 0f) };

        /// <summary>A Poly Haven model (CC0): folder and file share the name, and it is already in metres.</summary>
        private static Item P(string name, string id, float yaw = 0f) => I(name, $"{id}/{id}.gltf", 0f, yaw);

        private static readonly Item[] Items =
        {
            // --- Poly Haven, CC0
            P("Desk", "metal_office_desk"), P("StoolTall", "metal_stool_01"), P("Stool", "metal_stool_02"),
            P("CrateLow", "wooden_crate_01"), P("CrateLong", "wooden_crate_02"), P("ShelfSmall", "steel_frame_shelves_02"),
            P("ShelfBig", "steel_frame_shelves_03"), P("Rack", "worn_metal_rack"), P("BarrelA", "Barrel_01"),
            P("BarrelB", "Barrel_02"), P("BarrelC", "barrel_03"), P("Bench", "painted_wooden_bench"),
            P("CardboardBox", "cardboard_box_01"), P("PlasticCrate", "plastic_crate_02"), P("StorageCart", "industrial_storage_cart"),
            P("HandTruck", "hand_truck"), P("TableSmall", "wooden_table_02"), P("TableLow", "WoodenTable_01"),
            P("TablePainted", "painted_wooden_table"), P("ChairSchool", "SchoolChair_01"), P("ChairGreen", "GreenChair_01"),
            P("TrashCan", "metal_trash_can"), P("Toolbox", "metal_toolbox"), P("MedicalBox", "medical_box"),
            P("PortableGenerator", "portable_generator"), P("MilitaryCrateLow", "old_military_crate"), P("MilitaryCrate", "wooden_military_crate"),
            P("UtilityBoxA", "utility_box_01"), P("UtilityBoxB", "utility_box_02"), P("PowerBox", "power_box_01"),
            P("TelevisionA", "Television_01"), P("TelevisionB", "television_02"), P("DrawerCabinet", "drawer_cabinet"),
            P("CabinetPainted", "painted_wooden_cabinet_02"), P("CabinetVintage", "vintage_cabinet_01"), P("Bookshelf", "wooden_bookshelf_worn"),
            P("DeskLamp", "desk_lamp_arm_01"), P("Clipboard", "clipboard"), P("Extinguisher", "korean_fire_extinguisher_01"),
            P("Wheelchair", "wheelchair_01"), P("Crutches", "vintage_crutches_01"), P("WetFloorSign", "WetFloorSign_01"),
            P("TrashBag", "trashbag"), P("Jerrycan", "metal_jerrycan"), P("GasMask", "old_gas_mask"),
            P("CagedLight", "caged_hanging_light"), P("WallLamp", "industrial_wall_lamp"), P("ToolCart", "tool_cart"),
            P("ToolChest", "metal_tool_chest"), P("AmmoBox", "ammo_box"), P("RoadBarrier", "concrete_road_barrier"),
            P("Compressor", "old_military_compressor"), P("ChemistrySet", "chemistry_set"), P("Microscope", "vintage_microscope"),
            P("Radio", "vintage_radio_transceiver"), P("ChairPlastic", "plastic_monobloc_chair_01"), P("Camera", "security_camera_01"),
            P("Vice", "bench_vice_01"), P("Binder", "binder_notebook"), P("Laptop", "classic_laptop"), P("PropaneTank", "propane_tank"),

            // --- Sketchfab, CC BY 4.0 (authors in the credits)
            new Item { name = "F_Locker", file = "bc0d0d9e.glb", size = 1.95f, moving = new[] { "Door1", "Door2" }, skip = new[] { "Padlock" } },
            I("LockerBlue", "6ab96c76.glb", 2f),
            I("Bunk", "ea60847a.glb", 1.8f),
            I("HospitalBed", "3b2ccb0c.glb", 1.15f), I("Gurney", "a74239ec.glb", 1.15f), new Item { name = "F_Autopsy", file = "5ceaaa44.glb", only = "DissectionTable_2048", smoothness = 0.55f, tint = new Color(0.62f, 0.64f, 0.66f) }, I("AsylumChair", "43736bb6.glb"),
            I("Forklift", "31c9702d.glb", 2.1f), I("Sink", "ce1a06f7.glb", 0.55f), I("Washbasin", "06292c9f.glb", 0.6f),
            I("ToiletOld", "1f07c148.glb", 0.8f), I("Toilet", "adb3b931.glb", 0.85f, -90f),
            I("Filing", "619484b7.glb", 1.4f), I("FilingClosed", "2a542407.glb", 1.4f),
            I("ServerRack", "62f6779c.glb", 2.1f), I("ServerConsole", "24ebe6f1.glb", 2.1f, 180f),
            I("BigGenerator", "5bddb9b3.glb", 2f), I("Generator", "eda91f75.glb", 1.6f), I("Motor", "05cb0187.glb", 1.4f),
            new Item { name = "F_Medkit", file = "e5bbfa70.glb", size = 0.34f, axis = 'x', tint = new Color(0.78f, 0.78f, 0.76f), smoothness = 0.6f }, new Item { name = "F_FirstAidOpen", file = "5a8e5955.glb", size = 0.4f, axis = 'x' },
            new Item { name = "F_BodyBag", file = "b04951e5.glb", size = 1.95f, axis = 'x' }, I("CoveredBody", "fdfca2c1.glb", 1.15f),
            new Item { name = "F_Pallet", file = "f2f21a29.glb", size = 1.2f, axis = 'z' }, I("Monitor", "b005d212.glb", 0.42f, 180f),
            new Item { name = "F_Corpse", file = "bb2ebca8.glb", size = 1.75f, tint = new Color(0.62f, 0.5f, 0.44f) },

            // --- Phase 22, the forest: Poly Haven CC0
            new Item { name = "F_Fern", file = "fern_02/fern_02.gltf", leaves = true }, new Item { name = "F_Shrub", file = "shrub_sorrel_01/shrub_sorrel_01.gltf", leaves = true },
            P("Branches", "dry_branches_medium_01"), P("Stump", "tree_stump_01"), P("RockA", "rock_07"), P("RockB", "rock_09"),
            P("CliffA", "rock_face_01"), P("CliffB", "rock_face_02"), P("CoveredCar", "covered_car"), P("Tyre", "old_tyre"),
            P("FallenTrunk", "dead_quiver_trunk"), P("StreetLamp", "street_lamp_02"),
            // --- Sketchfab, CC BY 4.0
            new Item { name = "F_Pine", file = "pine.glb", leaves = true, smoothness = 0.4f }, new Item { name = "F_PineDead", file = "pine_dead.glb", leaves = true, smoothness = 0.4f, tint = new Color(0.75f, 0.72f, 0.7f) },
            new Item { name = "F_PoliceCar", file = "9f30d360.glb", size = 5.4f, axis = 'z' },
            new Item { name = "F_BurnedCarA", file = "ad16f708.glb", size = 5.2f, axis = 'z', only = "Material_98" },
            new Item { name = "F_BurnedCarB", file = "ad16f708.glb", size = 5.2f, axis = 'z', only = "Material_99" },
            I("ArmyTent", "979c0784.glb", 2.9f), new Item { name = "F_MineCart", file = "0b391322.glb", size = 2f, axis = 'z' },
            I("MineFrame", "00b563b6.glb", 2.9f), I("ArmyTruck", "5d19c751.glb", 2.9f), I("Ambulance", "fbeafdb3.glb", 2.3f), I("GuardHut", "9dca98f8.glb", 2.7f),
        };

        public static IEnumerable<string> Names => Items.Select(i => i.name);

        /// <summary>For the bridge: imports what is missing, for up to about a minute and a half per call.</summary>
        public static void ImportSome() => Import(80f);

        [MenuItem("Horror/Tools/Import Furniture Again")]
        public static void ForceImport()
        {
            foreach (Item item in Items) File.Delete(Stamp(item));
            Import();
        }

        private static string Stamp(Item item) => $"{ArtImporter.Output}/{item.name}/version.txt";

        // Changing an item's line in the table above imports that one again.
        private static string Recipe(Item i) =>
            $"{Version}|{i.file}|{i.size}|{i.axis}|{i.turn}|{string.Join(",", i.skip)}|{i.only}|{string.Join(",", i.moving)}|{i.tint}|{i.smoothness}{(i.leaves ? "|leaves" : "")}";

        public static void Import(float seconds = float.MaxValue)
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            int done = 0, left = 0;
            ArtImporter.PictureSize = 1024;
            ArtImporter.PictureQuality = TextureImporterCompression.Compressed;
            try
            {
                foreach (Item item in Items)
                {
                    if (ArtImporter.Prefab(item.name) != null && File.Exists(Stamp(item)) && File.ReadAllText(Stamp(item)) == Recipe(item)) continue;
                    if (watch.Elapsed.TotalSeconds > seconds) { left++; continue; }
                    if (Make(item)) { File.WriteAllText(Stamp(item), Recipe(item)); done++; }
                }
            }
            finally
            {
                ArtImporter.PictureSize = 2048;
                ArtImporter.PictureQuality = TextureImporterCompression.CompressedHQ;
            }
            if (done > 0) AssetDatabase.SaveAssets();
            Debug.Log($"[Furniture] {done} imported, {left} left, {watch.Elapsed.TotalSeconds:0} s.");
        }

        private static bool Make(Item item)
        {
            string file = Folder + item.file;
            if (!File.Exists(file)) { Debug.LogWarning("[Furniture] Missing " + file); return false; }
            var gltf = new GltfModel(file);
            Quaternion turn = Quaternion.Euler(item.turn);

            // Read every mesh node; node 0 of "groups" is the body, the others are moving parts.
            var groups = new List<List<GltfModel.Primitive>> { new List<GltfModel.Primitive>() };
            foreach (string _ in item.moving) groups.Add(new List<GltfModel.Primitive>());
            Bounds all = default;
            bool any = false;
            for (int n = 0; n < gltf.Nodes.Count; n++)
            {
                if (gltf.Nodes[n].mesh < 0 || !gltf.IsInScene(n)) continue;
                string label = gltf.Nodes[n].name ?? "";
                if (item.skip.Any(label.StartsWith)) continue;
                int moving = System.Array.FindIndex(item.moving, label.StartsWith);
                foreach (GltfModel.Primitive p in gltf.Read(n))
                {
                    if (p.triangles.Length == 0) continue;
                    if (item.only != null && gltf.ReadMaterial(p.material).name != item.only) continue;
                    for (int i = 0; i < p.positions.Length; i++) p.positions[i] = turn * p.positions[i];
                    if (p.normals != null) for (int i = 0; i < p.normals.Length; i++) p.normals[i] = turn * p.normals[i];
                    foreach (Vector3 v in p.positions) if (any) all.Encapsulate(v); else { all = new Bounds(v, Vector3.zero); any = true; }
                    groups[moving + 1].Add(p);
                }
            }
            if (!any) { Debug.LogWarning("[Furniture] Nothing in " + file); return false; }
            float measure = item.axis == 'x' ? all.size.x : item.axis == 'z' ? all.size.z : all.size.y;
            float scale = item.size > 0f ? item.size / measure : 1f;
            var origin = new Vector3(all.center.x, all.min.y, all.center.z);

            var root = new GameObject(item.name);
            var meshes = new List<Mesh>();
            var materials = new Dictionary<int, Material>();
            for (int g = 0; g < groups.Count; g++)
            {
                if (groups[g].Count == 0) continue;
                Vector3 pivot = Vector3.zero;
                if (g > 0)
                {
                    // A door turns around its outer upright edge.
                    Bounds b = default;
                    bool first = true;
                    foreach (GltfModel.Primitive p in groups[g])
                        foreach (Vector3 v in p.positions) if (first) { b = new Bounds(v, Vector3.zero); first = false; } else b.Encapsulate(v);
                    pivot = (new Vector3(b.center.x > all.center.x ? b.max.x : b.min.x, b.min.y, b.center.z) - origin) * scale;
                }
                Mesh mesh = Combine(groups[g], g == 0 ? "Body" : item.moving[g - 1], origin, scale, pivot, out List<int> used);
                foreach (int m in used)
                    if (!materials.ContainsKey(m))
                    {
                        GltfModel.MaterialInfo info = gltf.ReadMaterial(m);
                        materials[m] = ArtImporter.SaveMaterial(info, item.name, $"{item.name}_{m}", item.tint, item.smoothness);
                        if (item.leaves) CutOut(materials[m]);
                    }
                meshes.Add(mesh);
                var go = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = pivot;
                go.GetComponent<MeshFilter>().sharedMesh = mesh;
                go.GetComponent<MeshRenderer>().sharedMaterials = used.Select(m => materials[m]).ToArray();
            }
            ArtImporter.Save(root, item.name, meshes);
            return true;
        }

        /// <summary>Leaves and wire: holes where the picture is empty, visible from behind.</summary>
        private static void CutOut(Material mat)
        {
            mat.SetFloat("_AlphaClip", 1f);
            mat.SetFloat("_Cutoff", 0.35f);
            mat.SetFloat("_Cull", (float)CullMode.Off);
            mat.EnableKeyword("_ALPHATEST_ON");
            mat.doubleSidedGI = true;
            mat.enableInstancing = true;
            mat.renderQueue = (int)RenderQueue.AlphaTest;
            string path = AssetDatabase.GetAssetPath(mat.GetTexture("_BaseMap"));
            if (AssetImporter.GetAtPath(path) is TextureImporter t && !t.mipMapsPreserveCoverage)
            {
                t.alphaIsTransparency = true;
                t.mipMapsPreserveCoverage = true; // far leaves do not thin out
                t.alphaTestReferenceValue = 0.35f;
                t.SaveAndReimport();
            }
            EditorUtility.SetDirty(mat);
        }

        /// <summary>One mesh, one submesh per material, with coarser versions for a distance.</summary>
        private static Mesh Combine(List<GltfModel.Primitive> parts, string name, Vector3 origin, float scale, Vector3 pivot, out List<int> used)
        {
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            used = parts.Select(p => p.material).Distinct().ToList();
            var tris = used.Select(_ => new List<int>()).ToList();
            bool noNormals = false;
            foreach (GltfModel.Primitive p in parts)
            {
                int first = verts.Count;
                foreach (Vector3 v in p.positions) verts.Add((v - origin) * scale - pivot);
                if (p.normals != null) normals.AddRange(p.normals); else { noNormals = true; normals.AddRange(new Vector3[p.positions.Length]); }
                uvs.AddRange(p.uvs);
                List<int> list = tris[used.IndexOf(p.material)];
                foreach (int t in p.triangles) list.Add(first + t);
            }
            var mesh = new Mesh { name = name, indexFormat = verts.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = tris.Count;
            for (int i = 0; i < tris.Count; i++) mesh.SetTriangles(tris[i], i);
            if (noNormals) mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            if (verts.Count > 1500) MeshLodUtility.GenerateMeshLods(mesh);
            return mesh;
        }

        /// <summary>A picture of every piece in Temp/Photos, with a one-metre post for size.</summary>
        public static void Photos() => Photos(null);
        public static void ForestPhotos() => Photos(Items.SkipWhile(i => i.name != "F_Fern").Select(i => i.name).ToArray());

        private static void Photos(string[] only)
        {
            foreach (string name in Names.Where(n => only == null || only.Contains(n)))
            {
                GameObject prefab = ArtImporter.Prefab(name);
                if (prefab == null) continue;
                using (var stage = new ModelPhotos.Stage(480, 360))
                {
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, stage.Scene);
                    Bounds b = go.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((x, y) => { x.Encapsulate(y); return x; });
                    GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(post, stage.Scene);
                    post.transform.localScale = new Vector3(0.03f, 1f, 0.03f);
                    post.transform.position = new Vector3(b.min.x - 0.1f, 0.5f, b.max.z);
                    b.Encapsulate(post.GetComponent<Renderer>().bounds);
                    // Seen from the front right, a little above: the front (+z) is on the left side of the picture.
                    Vector3 look = new Vector3(-0.55f, -0.35f, -0.8f).normalized;
                    stage.Camera.orthographic = true;
                    stage.Camera.orthographicSize = b.extents.magnitude * 0.85f;
                    stage.Camera.transform.SetPositionAndRotation(b.center - look * 10f, Quaternion.LookRotation(look));
                    stage.Save(name);
                }
            }
        }
    }
}
