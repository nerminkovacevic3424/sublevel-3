using System.Collections.Generic;
using System.Linq;
using HorrorGame.AI;
using HorrorGame.Core;
using HorrorGame.Environment;
using HorrorGame.Events;
using HorrorGame.Interaction;
using HorrorGame.Items;
using HorrorGame.Story;
using HorrorGame.Surfaces;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Rendering;
using K = HorrorGame.EditorTools.Phase11LevelBuilder;
using P6 = HorrorGame.EditorTools.Phase6GameLoopBuilder;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// Phase 22: the forest above the mine, where the game begins. Everything stands 200 m west of the
    /// first level, in the same scene. All numbers here are metres from the middle of the forest's
    /// south edge: x to the east, z to the north. From south to north:
    /// waking up by the ventilation shaft, the lamps between the trees, a crashed car (pipe), the road
    /// with the police cars (pistol) and the army roadblock, the guard's hut (key), the gate, the yard,
    /// and the cage that goes down.
    /// </summary>
    internal static class Phase22Forest
    {
        internal const float OX = -200f;
        internal const string RootName = "Phase22_Forest";
        private const string Mats = "Assets/_Project/Art/Materials/Forest";
        private const string Pics = "Assets/_Project/Art/Textures/Forest";
        private const string MeshPath = "Assets/_Project/Generated/ForestMeshes.asset";
        private const string SettingsPath = "Assets/_Project/Settings/ForestAtmosphere.asset";
        private const float West = -36f, East = 34f, South = -6f, CliffZ = 84f, FenceZ = 63f, GateX = -6f;

        internal static readonly Vector3 WakeAt = new Vector3(OX - 18f, 0.02f, 4.5f);
        internal static readonly Vector3 WakeEye = new Vector3(OX - 18.3f, 0.3f, 3.6f), WakeLook = new Vector3(OX - 15.5f, 1.5f, 9f);
        private const float WakeYaw = 42f;

        private static readonly Vector2[] Trail = { P(-18, 3), P(-15, 8), P(-9, 13), P(-2, 17), P(5, 21), P(9.5f, 27), P(8, 34), P(3, 40), P(0, 46) };
        private static readonly Vector2[] Road = { P(-40, 45), P(-20, 46.5f), P(0, 46), P(18, 45.5f), P(40, 47) };
        private static readonly Vector2[] Drive = { P(0, 46), P(-1, 52), P(-4, 58), P(-6, 63), P(-6, 72), P(-6, 82) };
        // Level ground: (x, z, half width, half depth)
        private static readonly Vector4[] Level = { new Vector4(-19, 3, 4, 3.5f), new Vector4(12.5f, 31, 4.5f, 3.5f), new Vector4(0, 47, 13, 5.5f), new Vector4(28, 46.5f, 8, 8), new Vector4(5, 58, 5, 4), new Vector4(-6, 73, 15, 11), new Vector4(-6, 92, 12, 13) };

        internal static readonly (float x, float z, string name)[] Rooms =
        {
            (-18f, 2f, "Ventilation shaft"), (-3f, 20f, "Forest path"), (8f, 32f, "Crashed car"), (0f, 47f, "Police scene"), (29f, 46f, "Army roadblock"),
            (-27f, 46f, "West road"), (5f, 58f, "Guard hut"), (-6f, 71f, "Mine yard"), (-6f, 91f, "Mine entrance"),
        };

        private static Transform root;
        private static System.Random random;
        private static List<Mesh> meshes;

        private static Vector2 P(float x, float z) => new Vector2(x, z);
        private static Vector3 W(float x, float y, float z) => new Vector3(OX + x, y, z);
        private static float R(float min, float max) => min + (float)random.NextDouble() * (max - min);

        // ============================================================================ the ground

        private static float Along(Vector2[] line, Vector2 p)
        {
            float best = 1e9f;
            for (int i = 0; i + 1 < line.Length; i++)
            {
                Vector2 a = line[i], d = line[i + 1] - a;
                best = Mathf.Min(best, (p - a - d * Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude)).magnitude);
            }
            return best;
        }

        /// <summary>Metres to the nearest path or clearing; 0 on it.</summary>
        private static float Clear(float x, float z)
        {
            Vector2 p = P(x, z);
            float d = Mathf.Min(Along(Trail, p) - 1.6f, Mathf.Min(Along(Road, p) - 3.6f, Along(Drive, p) - 2.4f));
            foreach (Vector4 c in Level) d = Mathf.Min(d, Mathf.Max(Mathf.Abs(x - c.x) - c.z, Mathf.Abs(z - c.y) - c.w));
            return Mathf.Max(0f, d);
        }

        internal static float Height(float x, float z)
        {
            float bumps = Mathf.PerlinNoise(x * 0.11f + 50f, z * 0.11f + 50f) * 1.1f + Mathf.PerlinNoise(x * 0.4f + 9f, z * 0.4f + 9f) * 0.22f;
            float outside = Mathf.Max(0f, Mathf.Max(West - x, x - East), Mathf.Max(South - z, 0f));
            return (bumps - 0.25f) * Mathf.SmoothStep(0f, 1f, Clear(x, z) / 6f) + Mathf.SmoothStep(0f, 1f, outside / 14f) * 4f * Mathf.SmoothStep(0f, 1f, Clear(x, z) / 3f);
        }

        internal static bool Playable(float x, float z) => x > West && x < East && z > South && z < CliffZ || (Mathf.Abs(x - GateX) < 1.9f && z >= CliffZ - 1f && z < 97f);

        private static Mesh Keep(Mesh m) { m.RecalculateBounds(); AssetDatabase.AddObjectToAsset(m, MeshPath); meshes.Add(m); return m; }

        private static void Ground()
        {
            const int x0 = -62, x1 = 60, z0 = -32, z1 = 106;
            int w = x1 - x0 + 1, h = z1 - z0 + 1;
            var v = new Vector3[w * h];
            var uv = new Vector2[w * h];
            var t = new List<int>();
            for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                {
                    int x = x0 + i, z = z0 + j, k = j * w + i;
                    v[k] = new Vector3(x, Height(x, z), z);
                    uv[k] = new Vector2(x, z) / 3.2f;
                    if (i + 1 < w && j + 1 < h) t.AddRange(new[] { k, k + w, k + 1, k + 1, k + w, k + w + 1 });
                }
            var m = new Mesh { name = "Ground", indexFormat = IndexFormat.UInt32, vertices = v, uv = uv, triangles = t.ToArray() };
            m.RecalculateNormals();
            m.RecalculateTangents();
            GameObject go = Solid("Ground", Keep(m), Material("M_ForestFloor", "forest_leaves_03_diff.jpg", "forest_leaves_03_nor.png", new Color(0.95f, 0.92f, 0.86f)));
            go.AddComponent<MeshCollider>().sharedMesh = m;
            P6.Set(go.AddComponent<SurfaceIdentifier>(), ("surface", SurfaceType.Dirt));
            Strip("Trail", Trail, 1.5f, 0.012f, "brown_mud_leaves_01");
            Strip("Drive", Drive, 2.6f, 0.016f, "gravel_road");
            Strip("Road", Road, 3.9f, 0.024f, "gravel_road");
        }

        private static GameObject Solid(string name, Mesh mesh, Material material)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(root, false);
            go.transform.position = W(0f, 0f, 0f);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        /// <summary>A path or road: a ribbon on the ground whose edges are ragged because the picture is cut out.</summary>
        private static void Strip(string name, Vector2[] line, float half, float lift, string picture)
        {
            var points = new List<Vector2>();
            for (int i = 0; i + 1 < line.Length; i++)
                for (int s = 0; s < 8; s++)
                {
                    Vector2 a = line[Mathf.Max(0, i - 1)], b = line[i], c = line[i + 1], d = line[Mathf.Min(line.Length - 1, i + 2)];
                    float t = s / 8f;
                    points.Add(0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t));
                }
            points.Add(line[line.Length - 1]);
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var tri = new List<int>();
            float along = 0f;
            for (int i = 0; i < points.Count; i++)
            {
                if (i > 0) along += (points[i] - points[i - 1]).magnitude;
                Vector2 f = (points[Mathf.Min(points.Count - 1, i + 1)] - points[Mathf.Max(0, i - 1)]).normalized, side = new Vector2(f.y, -f.x);
                foreach (float u in new[] { -1f, 0f, 1f })
                {
                    Vector2 p = points[i] + side * (u * half);
                    v.Add(new Vector3(p.x, Height(p.x, p.y) + lift, p.y));
                    uv.Add(new Vector2(0.5f + 0.5f * u, along / (2f * half)));
                }
                if (i == 0) continue;
                int k = i * 3;
                foreach (int o in new[] { 0, 1 }) tri.AddRange(new[] { k - 3 + o, k + o, k - 2 + o, k - 2 + o, k + o, k + 1 + o });
            }
            var m = new Mesh { name = name, vertices = v.ToArray(), uv = uv.ToArray(), triangles = tri.ToArray() };
            m.RecalculateNormals();
            m.RecalculateTangents();
            Solid(name, Keep(m), Material("M_" + picture, picture + "_edge.png", picture + "_nor.png", new Color(0.9f, 0.9f, 0.9f), true)).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        private static Material Material(string name, string picture, string normal, Color tint, bool cut = false, bool bothSides = false)
        {
            string path = $"{Mats}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetTexture("_BaseMap", Picture(picture, false, cut));
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_Smoothness", 0.12f);
            m.SetFloat("_Metallic", 0f);
            if (normal != null) { m.SetTexture("_BumpMap", Picture(normal, true, false)); m.EnableKeyword("_NORMALMAP"); }
            if (cut)
            {
                m.SetFloat("_AlphaClip", 1f);
                m.SetFloat("_Cutoff", 0.4f);
                m.EnableKeyword("_ALPHATEST_ON");
                m.renderQueue = (int)RenderQueue.AlphaTest;
            }
            m.SetFloat("_Cull", (float)(bothSides ? CullMode.Off : CullMode.Back));
            m.doubleSidedGI = bothSides;
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Texture2D Picture(string file, bool normal, bool cut)
        {
            string path = $"{Pics}/{file}";
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            TextureImporterType type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (ti.textureType != type || ti.mipMapsPreserveCoverage != cut || ti.anisoLevel != 8)
            {
                ti.textureType = type;
                ti.mipMapsPreserveCoverage = cut;
                ti.alphaTestReferenceValue = 0.4f;
                ti.alphaIsTransparency = cut;
                ti.anisoLevel = 8;
                ti.maxTextureSize = 2048;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ============================================================================ putting things down

        /// <summary>A model on the ground. solid: null = walk through it, 'b' = a box around it, 'm' = its exact shape.</summary>
        private static Transform Put(string prefab, float x, float z, float yaw, float scale = 1f, char solid = '-', float sink = 0.02f, Transform parent = null, float tilt = 0f)
        {
            GameObject asset = ArtImporter.Prefab(prefab);
            if (asset == null) { Debug.LogError("[Forest] No model " + prefab); return root; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent != null ? parent : root);
            Transform t = go.transform;
            t.localScale *= scale;
            t.SetPositionAndRotation(W(x, 0f, z), Quaternion.identity);
            foreach (Collider c in go.GetComponentsInChildren<Collider>()) c.enabled = solid != '-';
            Bounds b = PrefabSizes.Of(go);
            if (solid == 'b')
            {
                foreach (Collider c in go.GetComponentsInChildren<Collider>()) c.enabled = false;
                var box = go.AddComponent<BoxCollider>();
                box.center = t.InverseTransformPoint(b.center);
                box.size = new Vector3(b.size.x / t.lossyScale.x, b.size.y / t.lossyScale.y, b.size.z / t.lossyScale.z);
                go.AddComponent<NotWalkable>();
            }
            if (solid == 'm')
            {
                foreach (Collider c in go.GetComponentsInChildren<Collider>()) c.enabled = false;
                foreach (MeshFilter f in go.GetComponentsInChildren<MeshFilter>()) f.gameObject.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh;
                go.AddComponent<NotWalkable>();
            }
            t.SetPositionAndRotation(W(x, Height(x, z) - b.min.y - sink, z), Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(tilt, 0f, 0f));
            return t;
        }

        private static GameObject Box(string name, float x, float y, float z, float sx, float sy, float sz, Material m, string tag = null, float yaw = 0f)
        {
            GameObject go = K.Block(name, root, W(x, y, z), new Vector3(sx, sy, sz), m, tag);
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            go.isStatic = false;
            return go;
        }

        private static void Wall(string name, float x, float z, float sx, float sz)
        {
            var go = new GameObject(name) { layer = 2 };
            go.transform.SetParent(root, false);
            go.transform.position = W(x, 4f, z);
            go.AddComponent<BoxCollider>().size = new Vector3(sx, 12f, sz);
        }

        // ============================================================================ trees

        private static void Trees()
        {
            Transform trees = K.Node("Trees", root, W(0f, 0f, 0f));
            var stands = new List<Vector2>();
            bool Free(float x, float z, float gap) => stands.All(s => (s - P(x, z)).sqrMagnitude > gap * gap);
            void Tree(float x, float z, bool solid)
            {
                stands.Add(P(x, z));
                bool dead = random.NextDouble() < 0.14;
                Transform t = Put(dead ? "F_PineDead" : "F_Pine", x, z, R(0f, 360f), R(0.8f, 1.45f), '-', 0.12f, trees, R(-2.5f, 2.5f));
                if (!solid) return;
                var trunk = new GameObject("Trunk"); // its own object: the model may be tilted and scaled
                trunk.transform.SetParent(t, true);
                trunk.transform.SetPositionAndRotation(t.position + Vector3.up * 2.4f, Quaternion.identity);
                var c = trunk.AddComponent<CapsuleCollider>();
                c.radius = 0.24f / t.lossyScale.x;
                c.height = 5.5f / t.lossyScale.y;
                trunk.tag = "Wood";
                trunk.AddComponent<NotWalkable>();
            }
            for (int i = 0; i < 6000 && stands.Count < 330; i++) // where one can walk
            {
                float x = R(West - 1f, East + 1f), z = R(South - 1f, CliffZ - 1f);
                float clear = Clear(x, z);
                if (clear < 0.9f || Mathf.Abs(z - FenceZ) < 1.3f || !Free(x, z, clear < 5f ? 2.5f : 2.9f)) continue;
                Tree(x, z, true);
            }
            int inside = stands.Count;
            for (int i = 0; i < 5000 && stands.Count < inside + 230; i++) // and behind, only to be looked at
            {
                float x = R(-58f, 56f), z = R(-28f, 100f);
                if (x > West - 1.5f && x < East + 1.5f && z > South - 1.5f && z < CliffZ + 5f || Clear(x, z) < 0.8f || !Free(x, z, 2.7f) || Mathf.Abs(x - GateX) < 9f && z > 80f) continue;
                Tree(x, z, false);
            }

            Transform low = K.Node("Undergrowth", root, W(0f, 0f, 0f));
            void Scatter(string prefab, int count, float min, float max, float from, float to, char solid = '-', float sink = 0.03f)
            {
                for (int i = 0, tries = 0; i < count && tries < count * 40; tries++)
                {
                    float x = R(West, East), z = R(South, CliffZ - 2f), clear = Clear(x, z);
                    if (clear < from || clear > to || Mathf.Abs(z - FenceZ) < 0.8f || solid != '-' && !Free(x, z, 1.6f)) continue;
                    Put(prefab, x, z, R(0f, 360f), R(min, max), solid, sink, low);
                    i++;
                }
            }
            Scatter("F_Fern", 260, 0.8f, 1.7f, 0.1f, 14f);
            Scatter("F_Shrub", 120, 2.5f, 4.5f, 0.2f, 10f);
            Scatter("F_Branches", 60, 0.8f, 1.5f, 0.1f, 12f);
            Scatter("F_Stump", 16, 0.8f, 1.3f, 0.8f, 12f, 'b');
            Scatter("F_RockA", 18, 3.5f, 8f, 0.9f, 14f, 'b', 0.12f);
            Scatter("F_RockB", 18, 7f, 14f, 0.9f, 14f, 'b', 0.12f);
            Debug.Log($"[Forest] {stands.Count} trees ({inside} of them can be touched)");
        }

        // ============================================================================ places

        private static Light Lamp(string name, Transform parent, Vector3 at, Color colour, float intensity, float range, bool flicker, bool shadows = false)
        {
            Light l = K.Lamp(name, parent, at, colour, intensity, range, shadows, flicker, false);
            return l;
        }

        /// <summary>A work lamp on a wooden post. on: 0 = dead, 1 = burning, 2 = flickering.</summary>
        private static void Post(float x, float z, float yaw, int on)
        {
            Transform p = K.Node("LampPost", root, W(x, Height(x, z), z));
            p.rotation = Quaternion.Euler(on == 0 ? 7f : 1.5f, yaw, 2f);
            K.Visual(PrimitiveType.Cylinder, p, new Vector3(0f, 1.6f, 0f), Vector3.zero, new Vector3(0.13f, 1.7f, 0.13f), K.woodMat);
            K.Visual(PrimitiveType.Cube, p, new Vector3(0f, 3.1f, 0.25f), new Vector3(0f, 0f, 0f), new Vector3(0.06f, 0.06f, 0.6f), K.rustMat);
            K.Visual(PrimitiveType.Cylinder, p, new Vector3(0f, 3.02f, 0.5f), Vector3.zero, new Vector3(0.36f, 0.04f, 0.36f), K.rustMat);
            K.NoShadow(K.Visual(PrimitiveType.Sphere, p, new Vector3(0f, 2.94f, 0.5f), Vector3.zero, Vector3.one * 0.12f, on > 0 ? K.amberGlow : K.deadLamp));
            var c = p.gameObject.AddComponent<CapsuleCollider>();
            c.radius = 0.1f; c.height = 3.2f; c.center = Vector3.up * 1.6f;
            p.gameObject.AddComponent<NotWalkable>();
            if (on > 0) Lamp("Lamp", p, p.TransformPoint(new Vector3(0f, 2.8f, 0.55f)), new Color(1f, 0.72f, 0.4f), 11f, 15f, on == 2);
        }

        private static void WakingPlace()
        {
            // The ventilation shaft Dan crawled out of.
            Material m = K.wallMat;
            Box("Shaft_N", -20.5f, 0.6f, 3.9f, 2.4f, 1.3f, 0.25f, m); Box("Shaft_S", -20.5f, 0.6f, 1.6f, 2.4f, 1.3f, 0.25f, m);
            Box("Shaft_W", -21.6f, 0.6f, 2.75f, 0.25f, 1.3f, 2.1f, m); Box("Shaft_E", -19.4f, 0.6f, 2.75f, 0.25f, 1.3f, 2.1f, m);
            Box("Shaft_Dark", -20.5f, 0.5f, 2.75f, 2.1f, 0.05f, 2.1f, K.darkMat);
            for (int i = 0; i < 5; i++) Box("Shaft_Bar", -21.2f + 0.33f * i, 1.27f, 2.75f, 0.05f, 0.05f, 2.4f, K.rustMat, "Metal");
            Transform hatch = Box("Shaft_Grille", -18.9f, 0.08f, 1.4f, 1.2f, 0.05f, 1.5f, K.plateMat, "Metal").transform; // thrown off from below
            hatch.rotation = Quaternion.Euler(4f, 25f, 7f);
            Lamp("ShaftGlow", root, W(-20.5f, 1.1f, 2.75f), new Color(0.35f, 0.55f, 1f), 7f, 8f, true); // the blue light under the ground
            K.Place("BatteryPickup", root, W(-16.6f, Height(-16.6f, 6.4f) + 0.03f, 6.4f), 20f);
        }

        private static void CrashedCar()
        {
            Put("F_BurnedCarA", 13.5f, 31.5f, 64f, 1f, 'b');
            Transform wheel = Put("F_Tyre", 10.6f, 33.6f, 30f);
            wheel.name = "F_Tyre_Lost";
            Lamp("CarFire", root, W(14.4f, 1.1f, 31.8f), new Color(1f, 0.42f, 0.12f), 9f, 10f, true);
            Put("F_DeadFallen", 9.6f, 30.4f, 200f).name = "Body_Miner";
            K.NoteFlat("Note_L0_Miner", root, W(9.1f, 0.02f, 32.1f), 25f, K.Note("Note_L0_Miner", "Page from a shift book",
                "NIGHT SHIFT, 02:20\n\nIt went white and then it went blue. No sound. The rock was warm afterwards, like something had been sleeping on it.\n\nSix of us walked out to the road. Petrov had stopped talking by the shaft. Then he stopped blinking.\n\nWhoever finds this: keep low, keep to the dark. They HEAR you before they see you. Don't run unless you have to.\n\nI took his pipe off him. It isn't enough. Aim for the head."));
            // The pipe, against the car.
            var pipe = Weapon("Pipe");
            Phase10WeaponBuilder.LyingGun("Pickup_Pipe", root, "Pipe", pipe, 0, "3 to equip; left mouse to swing", W(10.4f, 0.03f, 31.4f), 70f, new Vector3(0.4f, 0.16f, 0.9f));
        }

        private static Weapons.WeaponData Weapon(string name)
        {
            var d = AssetDatabase.LoadAssetAtPath<Weapons.WeaponData>($"Assets/_Project/Settings/Weapons/{name}.asset");
            if (d == null) Debug.LogError("[Forest] No weapon " + name);
            return d;
        }

        private static void PoliceCar(float x, float z, float yaw, float offset)
        {
            Transform car = Put("F_PoliceCar", x, z, yaw, 1f, 'b');
            Bounds b = PrefabSizes.Of(car.gameObject);
            Transform bar = K.Node("LightBar", car, new Vector3(b.center.x, b.max.y + 0.12f, b.center.z));
            bar.rotation = car.rotation;
            var lights = new List<Object>();
            foreach (float side in new[] { -0.45f, 0.45f })
            {
                Light l = Lamp("Blue", bar, bar.TransformPoint(new Vector3(side, 0.05f, 0f)), side < 0f ? new Color(0.15f, 0.3f, 1f) : new Color(1f, 0.1f, 0.12f), 16f, 20f, false);
                K.NoShadow(K.Visual(PrimitiveType.Cube, l.transform, new Vector3(0f, -0.06f, 0f), Vector3.zero, new Vector3(0.4f, 0.1f, 0.22f), side < 0f ? K.Glow("Forest_Blue", new Color(0.2f, 0.6f, 4f)) : K.redGlow));
                lights.Add(l);
            }
            var beacon = bar.gameObject.AddComponent<BeaconLight>();
            P6.Set(beacon, ("period", 1.15f), ("offset", offset));
            P6.SetArray(beacon, "lights", lights.ToArray());
        }

        private static void Tape(float x0, float z0, float x1, float z1)
        {
            Vector3 a = W(x0, Height(x0, z0) + 1f, z0), b = W(x1, Height(x1, z1) + 0.95f, z1);
            GameObject go = K.NoShadow(K.Visual(PrimitiveType.Cube, root, Vector3.zero, Vector3.zero, new Vector3(0.004f, 0.075f, (b - a).magnitude), Material("M_Tape", "tape.png", null, new Color(0.85f, 0.85f, 0.85f))));
            go.name = "Tape";
            go.transform.SetPositionAndRotation((a + b) * 0.5f, Quaternion.LookRotation(b - a) * Quaternion.Euler(0f, 0f, 6f));
        }

        private static GameObject Infected(string name, float x, float z, float yaw, bool wanders, bool awake = true)
        {
            GameObject m = K.Monster("Infected", root, W(x, Height(x, z) + 0.02f, z), yaw, wanders);
            m.name = name;
            m.SetActive(awake);
            return m;
        }

        private static void PoliceScene(ObjectiveData lamps, ObjectiveData gun)
        {
            PoliceCar(-5.5f, 47.6f, 105f, 0f);
            PoliceCar(6.5f, 45.4f, 62f, 0.4f);
            Put("F_Ambulance", -14.5f, 44.8f, 9f, 1f, 'b');
            // Three officers. The first one still has his gun.
            Put("F_OfficerFallen", 1.2f, 48.6f, 215f).name = "Body_Officer1";
            Put("F_OfficerLying", -2.6f, 44.2f, 70f).name = "Body_Officer2";
            Transform sitting = Put("F_OfficerSitting", 6.9f, 47.2f, -28f);
            sitting.name = "Body_Officer3";
            foreach ((float x, float z, float s) in new[] { (1.2f, 48.5f, 1.5f), (-2.6f, 44.3f, 1.3f), (6.9f, 47.6f, 1.2f), (10.2f, 30.7f, 1.2f) }) Blood(x, z, s);
            GameObject pistol = Phase10WeaponBuilder.LyingGun("Pickup_Pistol", root, "Pistol", Weapon("Pistol"), 14, "1 to equip; right mouse to aim, left mouse to fire", W(0.35f, 0.04f, 47.9f), 35f, new Vector3(0.45f, 0.16f, 0.5f));
            Lamp("PistolGlow", pistol.transform, pistol.transform.position + Vector3.up * 0.35f, new Color(1f, 0.85f, 0.6f), 1.3f, 2.2f, false);
            UnityEngine.Events.UnityEvent taken = P6.GetEvent(pistol.GetComponent<WeaponPickup>(), "onTaken");
            var done = pistol.AddComponent<ObjectiveCompleter>();
            P6.Set(done, ("objective", gun));
            UnityEventTools.AddPersistentListener(taken, done.Complete);
            // Two of them get up behind the cars when it is taken.
            UnityEventTools.AddBoolPersistentListener(taken, Infected("Infected_Police1", -13.5f, 49.2f, 100f, true, false).SetActive, true);
            UnityEventTools.AddBoolPersistentListener(taken, Infected("Infected_Police2", 12.5f, 50.6f, 240f, true, false).SetActive, true);
            K.Place("Ammo_Pistol", root, W(-3.6f, 0.03f, 45.3f), 30f);
            K.Place("Ammo_Pistol", root, W(8.4f, 0.03f, 47.9f), 80f);
            K.Place("Medkit", root, W(-10.4f, 0.03f, 46.6f), 15f);
            Tape(-9f, 42f, -1f, 41.4f); Tape(3.4f, 41.6f, 11f, 42.4f); Tape(-9f, 42f, -10f, 50.5f); Tape(11f, 42.4f, 12.4f, 49f);
            foreach ((float x, float z) in new[] { (-9f, 42f), (-1f, 41.4f), (3.4f, 41.6f), (11f, 42.4f), (-10f, 50.5f), (12.4f, 49f) })
                Box("TapePost", x, Height(x, z) + 0.55f, z, 0.05f, 1.15f, 0.05f, K.rustMat, "Metal");
            K.NoteFlat("Note_L0_Police", root, W(2.7f, 0.02f, 47.4f), 200f, K.Note("Note_L0_Police", "Officer's notebook",
                "Harrow mine, 23:40.\n\nCalled out for \"a blast and lights\". Nobody at the gate but the guard, and he won't open his eyes.\n\nMen are coming out of the trees. Miners, from the overalls. I told them to sit down and wait for the ambulance.\n\nThey aren't cold. They're steaming.\n\nThe army is setting up on the road behind us. I asked their captain when we get relieved. He looked at my hands and asked if I had touched any of them."));
            // Reaching the road is the first objective.
            Trigger("Reach_Road", 0f, 42.5f, 30f, 4f, lamps);
            // The west end: a rock slide and trees across the road.
            Put("F_CliffB", -36.5f, 46f, 80f, 2.6f, 'm', 0.5f);
            foreach ((float z, float yaw) in new[] { (41.8f, 20f), (45.5f, 172f), (49f, 8f) })
            {
                Transform t = Put("F_PineDead", -31f, z, yaw, 1.2f, '-', 0f);
                t.SetPositionAndRotation(W(-31f, 0.35f, z - 4f), Quaternion.Euler(86f, yaw * 0.12f, yaw));
            }
            Wall("WestBlock", -33.5f, 46f, 3f, 12f);
        }

        private static void Blood(float x, float z, float size)
        {
            var m = AssetDatabase.FindAssets("Blood t:Material", new[] { "Assets/_Project" }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p).Select(AssetDatabase.LoadAssetAtPath<Material>).FirstOrDefault(a => a.shader.name.Contains("Decal"));
            if (m == null) return;
            var d = new GameObject("BloodDecal").AddComponent<UnityEngine.Rendering.Universal.DecalProjector>();
            d.transform.SetParent(root, false);
            d.transform.SetPositionAndRotation(W(x, 0.3f, z), Quaternion.Euler(90f, R(0f, 360f), 0f));
            d.material = m;
            d.size = new Vector3(size * 1.4f, size * 1.4f, 1f);
            d.pivot = Vector3.zero;
        }

        private static void Trigger(string name, float x, float z, float sx, float sz, ObjectiveData objective)
        {
            var go = new GameObject(name) { layer = 2 };
            go.transform.SetParent(root, false);
            go.transform.position = W(x, 1.5f, z);
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(sx, 4f, sz);
            P6.Set(go.AddComponent<ObjectiveTrigger>(), ("objective", objective));
        }

        private static void Roadblock()
        {
            for (int i = 0; i < 6; i++) Box("Barrier", 27.4f + 0.12f * (i % 2), 0.45f, 41.2f + i * 2f, 0.5f, 0.95f, 1.85f, K.wallMat, null, i % 2 == 0 ? 4f : -5f);
            Fence(27.5f, 30f, 27.5f, 39.9f);
            Fence(27.5f, 52.6f, 27.5f, FenceZ);
            Put("F_ArmyTruck", 31.8f, 43f, 200f, 1f, 'b');
            Put("F_ArmyTent", 38f, 56.5f, 90f, 1f, 'b');
            Wall("ArmyLine", 28.6f, 46f, 1f, 40f);
            // The searchlight, on the truck.
            Transform mast = K.Node("Searchlight", root, W(30.6f, 3.9f, 47.2f));
            K.Visual(PrimitiveType.Cylinder, mast, new Vector3(0f, -2f, 0f), Vector3.zero, new Vector3(0.12f, 2f, 0.12f), K.rustMat);
            Transform head = K.Node("Head", mast, mast.position);
            head.rotation = Quaternion.Euler(16f, 270f, 0f);
            K.NoShadow(K.Visual(PrimitiveType.Cylinder, head, new Vector3(0f, 0f, 0f), new Vector3(90f, 0f, 0f), new Vector3(0.55f, 0.18f, 0.55f), K.darkMat));
            K.NoShadow(K.Visual(PrimitiveType.Cylinder, head, new Vector3(0f, 0f, 0.19f), new Vector3(90f, 0f, 0f), new Vector3(0.5f, 0.01f, 0.5f), K.Glow("Forest_Beam", new Color(5f, 5.4f, 6f))));
            var spot = new GameObject("Beam").AddComponent<Light>();
            spot.transform.SetParent(head, false);
            spot.transform.localPosition = new Vector3(0f, 0f, 0.25f);
            spot.type = LightType.Spot;
            spot.color = new Color(0.85f, 0.93f, 1f);
            spot.intensity = 900f;
            spot.range = 45f;
            spot.spotAngle = 26f;
            spot.innerSpotAngle = 12f;
            spot.shadows = LightShadows.Soft;
            P6.Set(head.gameObject.AddComponent<BeaconLight>(), ("period", 0f), ("sweep", 24f), ("sweepSeconds", 13f));
            Lamp("TentLight", root, W(31f, 2f, 51f), new Color(1f, 0.85f, 0.6f), 9f, 14f, false);
            K.Sign(root, "MILITARY CORDON\nNO EXIT", W(27.1f, 1.7f, 52.9f), 90f, 24, new Color(0.95f, 0.8f, 0.25f));
            Put("F_DeadLying", 24.2f, 45.2f, 80f).name = "Body_Shot"; // somebody who tried
            Blood(24.3f, 45.2f, 1.6f);
            Lamp("RoadFlare", root, W(22.4f, 0.25f, 47.6f), new Color(1f, 0.2f, 0.12f), 7f, 13f, true);
        }

        // ------------------------------------------------------------------ fence

        private static void Fence(float x0, float z0, float x1, float z1)
        {
            Vector3 a = W(x0, 0f, z0), b = W(x1, 0f, z1), d = b - a;
            int n = Mathf.Max(1, Mathf.RoundToInt(d.magnitude / 3f));
            Transform f = K.Node("Fence", root, a);
            f.rotation = Quaternion.LookRotation(d);
            float step = d.magnitude / n;
            Material wire = Material("M_Wire", "wire.png", null, new Color(0.75f, 0.75f, 0.75f), true, true);
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            for (int i = 0; i <= n; i++)
            {
                Vector3 p = a + d * (i / (float)n);
                float y = Height(p.x - OX, p.z);
                K.Visual(PrimitiveType.Cylinder, f, new Vector3(0f, y + 1.25f, i * step), Vector3.zero, new Vector3(0.07f, 1.35f, 0.07f), K.rustMat);
                v.Add(new Vector3(0f, y - 0.1f, i * step)); v.Add(new Vector3(0f, y + 2.45f, i * step));
                uv.Add(new Vector2(i * step / 0.55f, 0f)); uv.Add(new Vector2(i * step / 0.55f, 2.55f / 0.55f));
                if (i == 0) continue;
                int k = i * 2;
                tri.AddRange(new[] { k - 2, k - 1, k, k, k - 1, k + 1 });
                foreach (float top in new[] { 2.45f, 2.6f }) // barbed wire
                    K.NoShadow(K.Visual(PrimitiveType.Cube, f, new Vector3(0f, y + top, (i - 0.5f) * step), Vector3.zero, new Vector3(0.012f, 0.012f, step), K.rustMat));
            }
            var m = new Mesh { name = "Wire", vertices = v.ToArray(), uv = uv.ToArray(), triangles = tri.ToArray() };
            m.RecalculateNormals();
            var go = new GameObject("Wire", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(f, false);
            go.GetComponent<MeshFilter>().sharedMesh = Keep(m);
            go.GetComponent<MeshRenderer>().sharedMaterial = wire;
            var box = f.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 1.6f, d.magnitude * 0.5f);
            box.size = new Vector3(0.1f, 4f, d.magnitude);
            f.gameObject.tag = "Metal";
            f.gameObject.AddComponent<NotWalkable>();
        }

        private static void GuardAndGate(ItemData key, ObjectiveData keyObjective)
        {
            Fence(West - 4f, FenceZ, GateX - 2.1f, FenceZ);
            Fence(GateX + 2.1f, FenceZ, East + 4f, FenceZ);
            foreach (float x in new[] { GateX - 2.1f, GateX + 2.1f }) Box("GatePost", x, 1.45f, FenceZ, 0.22f, 2.9f, 0.22f, K.rustMat, "Metal");

            Door gate = K.SlidingDoor("Door_MineGate", root, W(GateX, 0f, FenceZ), 0f, 4f, 2.4f, new Vector3(4.1f, 0f, 0f), DoorLock.Keycard, "", "Open the gate", "Doors/Shutter", 3f);
            P6.Set(gate, ("requiredItem", key), ("lockedMessage", "A chain and a padlock."));
            Transform panel = gate.transform.Find("Slider/Panel");
            panel.GetComponent<MeshRenderer>().sharedMaterial = Material("M_WireGate", "wire.png", null, new Color(0.75f, 0.75f, 0.75f), true, true);
            panel.GetComponent<MeshRenderer>().sharedMaterial.SetTextureScale("_BaseMap", new Vector2(7f, 4.3f));
            Transform slider = panel.parent;
            foreach (float y in new[] { 0.08f, 1.2f, 2.36f }) K.Visual(PrimitiveType.Cube, slider, new Vector3(0f, y, 0f), Vector3.zero, new Vector3(4f, 0.07f, 0.08f), K.rustMat);
            foreach (float x in new[] { -1.97f, 0f, 1.97f }) K.Visual(PrimitiveType.Cube, slider, new Vector3(x, 1.2f, 0f), Vector3.zero, new Vector3(0.07f, 2.36f, 0.08f), K.rustMat);
            K.Sign(root, "HARROW MINE", W(GateX + 5.2f, 1.9f, FenceZ - 0.08f), 0f, 34, new Color(0.85f, 0.8f, 0.65f));
            K.Sign(root, "PROPERTY OF THE MERIDIAN INSTITUTE\nAUTHORISED STAFF ONLY", W(GateX + 5.2f, 1.45f, FenceZ - 0.08f), 0f, 14, new Color(0.8f, 0.75f, 0.6f));

            // The guard sits outside his hut; the key is by his hand.
            Put("F_GuardHut", 5.5f, 59.4f, 180f, 1f, 'b');
            Put("F_DeadSitting", 3.1f, 57.6f, 200f).name = "Body_Guard";
            Blood(3f, 57.2f, 1.2f);
            Lamp("HutLamp", root, W(3.6f, 2.5f, 57f), new Color(1f, 0.8f, 0.5f), 7f, 11f, true);
            Phase12StoryBuilder.KeyPickup("Pickup_GateKey", root, W(2.35f, 0.02f, 56.9f), key);
            K.Place("Ammo_Pistol", root, W(7.6f, 0.03f, 57.2f), 10f);
            Infected("Infected_Hut", 14f, 57.5f, 260f, true);
            K.AddCheckpoint(root, "forest_gate", W(-2.5f, 0f, 55f), 0f, new Vector3(9f, 3f, 2f));
        }

        private static void Yard()
        {
            Put("F_MineCart", -11.5f, 70f, 12f, 1f, 'b'); Put("F_MineCart", -12f, 74.5f, 178f, 1f, 'b');
            Put("F_CoveredCar", 4.8f, 67.6f, 95f, 1f, 'b');
            Put("F_BurnedCarA", 5.4f, 77f, 30f, 1f, 'b');
            Put("F_Tyre", 2.2f, 69.6f, 0f); Put("F_Tyre", 2.9f, 70.4f, 60f);
            Put("F_Pallet", -15.6f, 78f, 20f, 1f, 'b');
            for (int i = 0; i < 5; i++) Box("Timber", -16.5f + 0.32f * (i % 3), 0.14f + 0.28f * (i / 3), 71f, 0.28f, 0.28f, 4.5f, K.woodMat, "Wood", 2f * i);
            Post(-10.5f, 67f, 90f, 2); Post(0.2f, 79f, 200f, 1);
            Infected("Infected_Yard1", 1.5f, 74f, 200f, true);
            Infected("Infected_Yard2", -12.5f, 79f, 140f, true);
            Put("F_DeadLying", -8.6f, 77.6f, 160f).name = "Body_Shift"; Blood(-8.6f, 77.6f, 1.3f);
            K.Place("Ammo_Pistol", root, W(-13.6f, 0.03f, 72.2f), 50f);
            K.Place("Medkit", root, W(-15.2f, 0.03f, 75.6f), 0f);
            K.Place("BatteryPickup", root, W(3.4f, 0.03f, 72.4f), 0f);
        }

        private static void Mine(LiftSetup lift)
        {
            // The hill the mine goes into.
            Transform hill = K.Node("Hill", root, W(0f, 0f, 0f));
            for (int i = 0; i < 13; i++)
            {
                float x = -46f + i * 7.2f;
                if (Mathf.Abs(x - GateX) > 6.6f) Put(i % 2 == 0 ? "F_CliffA" : "F_CliffB", x, CliffZ + 4f + (i % 3) * 0.7f, i % 2 == 0 ? 180f : 174f, i % 2 == 0 ? 2.1f : 3.4f, '-', 0.7f, hill);
            }
            foreach ((float x, float y, float z, float s) in new[] { (GateX - 6.6f, 0f, 88.2f, 1.9f), (GateX + 6.6f, 0f, 88.2f, 1.9f), (GateX - 5.4f, 0f, 86.3f, 1.25f), (GateX + 5.4f, 0f, 86.3f, 1.25f), (GateX - 2.2f, 3.6f, 87f, 1.5f), (GateX + 3.4f, 3.7f, 87.4f, 1.6f) }) // beside and above the mouth
                Put("F_CliffA", x, z, 180f, s, '-', 0.3f - y, hill);
            Put("F_MineFrame", GateX, 86.2f, 0f, 1.06f, '-', 0.24f);
            // The tunnel, x -7.9..-4.1
            const float a = 82.5f, b = 96.6f, mid = (a + b) * 0.5f, len = b - a;
            Box("Tunnel_Floor", GateX, -0.03f, mid, 4.2f, 0.1f, len, K.floorMat);
            Box("Tunnel_Roof", GateX, 3.05f, mid + 0.6f, 4.6f, 0.2f, len - 1.2f, K.wallMat);
            Box("Tunnel_W", GateX - 2.05f, 1.5f, mid + 0.6f, 0.2f, 3.2f, len - 1.2f, K.wallMat);
            Box("Tunnel_E", GateX + 2.05f, 1.5f, mid + 0.6f, 0.2f, 3.2f, len - 1.2f, K.wallMat);
            Box("Tunnel_End", GateX, 1.5f, b, 4.4f, 3.2f, 0.2f, K.wallMat);
            Box("Portal_Top", GateX, 3.35f, 83.6f, 6.6f, 0.9f, 1.2f, K.wallMat);
            foreach (float s in new[] { -1f, 1f }) Box("Portal_Side", GateX + s * 2.7f, 1.5f, 83.6f, 1.2f, 3.2f, 1.2f, K.wallMat);
            K.Sign(root, "HARROW  1911", W(GateX, 3.4f, 82.95f), 0f, 44, new Color(0.75f, 0.72f, 0.62f));
            for (int i = 0; i < 4; i++) // timber sets
            {
                float z = 85f + i * 2.5f;
                foreach (float s in new[] { -1.8f, 1.8f }) Box("Prop", GateX + s, 1.45f, z, 0.2f, 2.9f, 0.2f, K.woodMat, "Wood");
                Box("Beam", GateX, 2.85f, z, 3.8f, 0.2f, 0.22f, K.woodMat, "Wood");
            }
            foreach (float s in new[] { -0.45f, 0.45f }) Box("Rail", GateX + s, 0.05f, 85f, 0.07f, 0.07f, 16f, K.rustMat, "Metal");
            Lamp("TunnelLamp1", root, W(GateX, 2.6f, 86.3f), new Color(1f, 0.75f, 0.45f), 3f, 7f, true);
            Lamp("TunnelLamp2", root, W(GateX, 2.6f, 91.3f), new Color(1f, 0.75f, 0.45f), 2.6f, 7f, false);
            // The cage
            const float c = 94.9f;
            Box("Cage_Floor", GateX, 0.03f, c, 2.4f, 0.06f, 2.4f, K.plateMat, "Metal");
            Box("Cage_Roof", GateX, 2.5f, c, 2.4f, 0.06f, 2.4f, K.plateMat, "Metal");
            foreach (float s in new[] { -1.2f, 1.2f })
            {
                foreach (float z in new[] { -1.15f, 1.15f }) Box("Cage_Post", GateX + s, 1.25f, c + z, 0.09f, 2.5f, 0.09f, K.rustMat, "Metal");
                for (int i = 0; i < 9; i++) Box("Cage_Bar", GateX + s, 1.25f, c - 0.95f + i * 0.24f, 0.03f, 2.4f, 0.03f, K.rustMat, "Metal");
                Box("Side_Block", GateX + s * 1.33f, 1.4f, 93.75f, 0.75f, 2.9f, 0.12f, K.plateMat, "Metal"); // no way past it
            }
            Lamp("CageLamp", root, W(GateX, 2.3f, c), new Color(1f, 0.6f, 0.3f), 2.4f, 4f, false);
            K.Sign(root, "CAGE  -  MAX 12 MEN", W(GateX, 2.68f, 93.5f), 0f, 22, new Color(0.95f, 0.8f, 0.3f));

            var go = new GameObject("LiftRide") { layer = 2 };
            go.transform.SetParent(root, false);
            go.transform.position = W(GateX, 1.1f, c + 0.35f);
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(2f, 2f, 1.3f);
            var audio = go.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 0f;
            Transform depart = K.Node("DepartAnchor", root, W(GateX, 0f, 93.7f)), arrive = K.Node("ArriveAnchor", root, new Vector3(0f, 0.02f, 0.5f));
            P6.Set(go.AddComponent<LiftRide>(), ("requiredObjective", lift.required), ("completesObjective", lift.completes), ("departAnchor", depart), ("arriveAnchor", arrive),
                ("checkpointId", "sublevel3_arrival"), ("audioSource", audio),
                ("departClip", SoundBuilder.Load("Events/LiftDepart")), ("travelClip", SoundBuilder.Load("Events/LiftTravel")));
            K.AddCheckpoint(root, "forest_yard", W(GateX, 0f, 66f), 0f, new Vector3(4f, 3f, 1.5f));
        }

        internal struct LiftSetup { public ObjectiveData required, completes; }

        // ============================================================================ sky, sound, paths for the monsters

        private static void Air()
        {
            var outside = AssetDatabase.LoadAssetAtPath<AtmosphereSettings>(SettingsPath);
            if (outside == null) { outside = ScriptableObject.CreateInstance<AtmosphereSettings>(); AssetDatabase.CreateAsset(outside, SettingsPath); }
            outside.ambientColor = new Color(0.27f, 0.33f, 0.44f);
            outside.fogColor = new Color(0.095f, 0.13f, 0.185f);
            outside.fogDensity = 0.026f;
            EditorUtility.SetDirty(outside);
            var atmosphere = Object.FindAnyObjectByType<AtmosphereController>();
            var inside = AssetDatabase.LoadAssetAtPath<AtmosphereSettings>("Assets/_Project/Settings/AtmosphereSettings.asset");

            var moon = new GameObject("Moon").AddComponent<Light>();
            moon.transform.SetParent(root, false);
            moon.transform.rotation = Quaternion.Euler(41f, 158f, 0f); // from the north west, so the trees stand dark against it
            moon.type = LightType.Directional;
            moon.color = new Color(0.62f, 0.74f, 1f);
            moon.intensity = 2.6f;
            moon.shadows = LightShadows.Soft;
            moon.shadowStrength = 0.8f;
            moon.gameObject.SetActive(false);

            var wind = new GameObject("Wind").AddComponent<AudioSource>();
            wind.transform.SetParent(root, false);
            wind.clip = HorrorSounds.Clip("Forest_Wind");
            wind.loop = true; wind.playOnAwake = true; wind.spatialBlend = 0f; wind.volume = 0.22f;
            wind.gameObject.AddComponent<HushForVoices>();
            wind.gameObject.SetActive(false);

            var area = new GameObject("Outdoors").AddComponent<OutdoorArea>();
            area.transform.SetParent(root, false);
            area.transform.position = W(0f, 10f, 40f);
            P6.Set(area, ("atmosphere", atmosphere), ("outside", outside), ("inside", inside));
            P6.SetArray(area, "onlyOutside", new Object[] { moon.gameObject, wind.gameObject });

            var mixer = Object.FindAnyObjectByType<AmbienceMixer>();
            K.Zone("Zone_Forest", root, W(0f, 4f, 40f), new Vector3(90f, 14f, 100f), "Ambience/LowDrone", 0.16f, mixer, 1f, HorrorSounds.Clips("Twig").Concat(HorrorSounds.Clips("Night")).ToArray());

            // One box for the open ground, one for the tunnel would be cut off from it: a single one covers both.
            var nav = new GameObject("NavMesh_Forest");
            nav.transform.SetParent(root, false);
            nav.transform.position = W((West + East) * 0.5f, 1.5f, (South + 97f) * 0.5f);
            P6.Set(nav.AddComponent<RuntimeNavMesh>(), ("size", new Vector3(East - West, 9f, 97f - South)), ("voxelSize", 0.17f), ("agentHeight", 1.8f));

            Wall("Edge_W", West - 0.5f, 40f, 1f, 100f); Wall("Edge_E", East + 0.5f, 40f, 1f, 100f); Wall("Edge_S", 0f, South - 0.5f, 80f, 1f);
            Wall("Edge_N1", (West + GateX - 2.6f) * 0.5f, CliffZ, GateX - 2.6f - West, 1f); Wall("Edge_N2", (East + GateX + 2.6f) * 0.5f, CliffZ, East - GateX - 2.6f, 1f);
        }

        // ============================================================================

        /// <summary>Builds everything. Returns the objectives of the forest, in order.</summary>
        internal static ObjectiveData[] Build()
        {
            GameObject old = GameObject.Find(RootName);
            if (old != null) Object.DestroyImmediate(old);
            System.IO.Directory.CreateDirectory(Mats);
            AssetDatabase.Refresh();
            AssetDatabase.DeleteAsset(MeshPath);
            AssetDatabase.CreateAsset(new Mesh { name = "ForestMeshes" }, MeshPath);
            meshes = new List<Mesh>();
            random = new System.Random(1987);
            root = new GameObject(RootName).transform;
            float usual = K.OX;
            K.LoadMaterials();
            try
            {
                ObjectiveData lamps = K.Objective("Obj_0a_Lamps", "Follow the lamps through the trees"), gun = K.Objective("Obj_0b_Gun", "Look for a weapon among the dead policemen"),
                    find = K.Objective("Obj_0c_Key", "Find the key to the mine gate at the guard's hut"), down = K.Objective("Obj_0d_Mine", "Open the gate and take the cage down to Tom");
                ItemData key = K.Item("Key_Gate", "Gate key", "On a ring with a brass tag: HARROW, MAIN GATE. The ring is still warm.");
                find.completeOnItem = key;
                down.closesLevel = true;
                foreach (ObjectiveData o in new[] { lamps, gun, find, down }) EditorUtility.SetDirty(o);

                Ground();
                WakingPlace();
                foreach ((float x, float z, float yaw, int on) in new[] { (-13.4f, 11.6f, 130f, 2), (-3.4f, 18.8f, 130f, 1), (4.6f, 23.2f, 120f, 0), (7.3f, 28.4f, 90f, 2), (5.6f, 37.8f, 230f, 1), (-11f, 50.9f, 180f, 0), (17.5f, 49.4f, 180f, 2), (-6.4f, 55.4f, 90f, 1) }) Post(x, z, yaw, on);
                CrashedCar();
                PoliceScene(lamps, gun);
                Roadblock();
                GuardAndGate(key, find);
                Yard();
                Mine(new LiftSetup { required = find, completes = down });
                // Somebody is already in the woods, a little off the path.
                Infected("Infected_Woods", -14f, 24f, 90f, true);
                Trees();
                Air();
                BoxUvMesher.Apply("Phase1_Test_Forest", root.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.GetComponent<BoxCollider>() != null
                    && new[] { K.floorMat, K.wallMat, K.plateMat, K.rustMat, K.woodMat }.Contains(r.sharedMaterial)));
                foreach (NotePickup n in root.GetComponentsInChildren<NotePickup>()) Phase15PolishBuilder.LabelNote(n.transform);

                Transform player = Object.FindAnyObjectByType<Player.PlayerMotor>().transform;
                player.SetPositionAndRotation(WakeAt, Quaternion.Euler(0f, WakeYaw, 0f));
                return new[] { lamps, gun, find, down };
            }
            finally { K.OX = usual; }
        }
    }
}
