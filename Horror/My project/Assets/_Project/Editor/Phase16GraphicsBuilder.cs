using System.IO;
using HorrorGame.Events;
using HorrorGame.Interaction;
using HorrorGame.Lighting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// One-click setup for Phase 16 (graphics): menu Horror > Build Phase 16 Graphics.
    /// Runs Phases 6-15 first, then dresses every level with:
    /// - soft light shafts (fake volumetric cones) under ceiling lamps, following flicker and power cuts,
    /// - a box-projected reflection probe per room, so metal, wet floors and tiles reflect the room,
    /// - grime stains, dried blood, wet puddles on floors and rust drips down walls.
    /// Everything is generated (no downloads) and placed deterministically, so re-running gives
    /// the same result.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Phase16GraphicsBuilder
    {
        private const string Title = "Phase 16 builder";
        private const string TexDir = "Assets/_Project/Textures/Decals";
        private const string MatDir = "Assets/_Project/Materials/Decals";
        private const string ConePath = "Assets/_Project/Materials/Decals/LightShaftCone.asset";
        private const string RootName = "Phase16_Graphics";

        private static Material grime, blood, puddle, streak;
        private static Mesh cone;
        private static Shader shaftShader;

        [MenuItem("Horror/Build Phase 16 Graphics", priority = 15)]
        [MenuItem("Tools/Horror/Build Phase 16 Graphics", priority = 15)]
        [MenuItem("Assets/Horror/Build Phase 16 Graphics", priority = 15)]
        public static void Build()
        {
            if (!Run()) return;
            EditorUtility.DisplayDialog(Title,
                "Done! The MainMenu scene is open - press Play.\n\n" +
                "Lamps now cast soft light shafts, rooms have reflections, and the floors and walls are dirtier: " +
                "grime, blood, puddles and rust drips.\n\n" +
                "If you re-run an earlier phase builder, run this one again afterwards.", "OK");
        }

        internal static bool Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(Title, "Stop Play mode first, then run the builder again.", "OK");
                return false;
            }
            if (!Phase15PolishBuilder.Run()) return false;
            try
            {
                EditorUtility.DisplayProgressBar(Title, "Textures...", 0.1f);
                CreateAssets();
                EditorUtility.DisplayProgressBar(Title, "Dressing the levels...", 0.4f);
                var scene = EditorSceneManager.OpenScene(Phase6GameLoopBuilder.GameScenePath, OpenSceneMode.Single);
                GameObject old = GameObject.Find(RootName);
                if (old != null) Object.DestroyImmediate(old);
                Transform root = new GameObject(RootName).transform;
                Physics.SyncTransforms();
                int settled = PickupSettler.Run();
                int shafts = AddShafts();
                int probes = AddProbes(root);
                int decals = AddDecals(root);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                EditorSceneManager.OpenScene(Phase6GameLoopBuilder.MenuScenePath, OpenSceneMode.Single);
                AssetDatabase.SaveAssets();
                Debug.Log($"[Phase 16] Graphics: {shafts} light shafts, {probes} reflection probes, {decals} decals; {settled} pickups settled onto surfaces.");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
            return true;
        }

        // ============================================================================ light shafts

        private static int AddShafts()
        {
            int count = 0;
            var mats = new System.Collections.Generic.Dictionary<Color, Material>();
            foreach (Light light in Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
            {
                if (light.type != LightType.Point) continue;
                if (light.transform.Find("Fixture") == null && light.GetComponentInChildren<EmissiveSync>(true) == null) continue;
                Transform oldShaft = light.transform.Find("Shaft");
                if (oldShaft != null) Object.DestroyImmediate(oldShaft.gameObject);
                if (!Physics.Raycast(light.transform.position + Vector3.down * 0.12f, Vector3.down, out RaycastHit hit, 6f,
                        ~0, QueryTriggerInteraction.Ignore)) continue;
                float h = Mathf.Clamp(hit.distance + 0.12f, 0.6f, 5f);
                float strength = 0.03f * Mathf.Clamp(light.intensity, 0.5f, 3f) / 1.5f;
                Color c = new Color(light.color.r, light.color.g, light.color.b, strength);
                Color key = new Color(Mathf.Round(c.r * 20f) / 20f, Mathf.Round(c.g * 20f) / 20f, Mathf.Round(c.b * 20f) / 20f, 1f);
                if (!mats.TryGetValue(key, out Material mat))
                {
                    mat = ShaftMaterial($"Shaft_{mats.Count}", key);
                    mats[key] = mat;
                }

                var go = new GameObject("Shaft", typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(light.transform, false);
                go.transform.localPosition = new Vector3(0f, -0.06f, 0f);
                Vector3 s = light.transform.lossyScale;
                float spread = 0.5f;
                go.transform.localScale = new Vector3(spread * h / s.x, h / s.y, spread * h / s.z);
                go.GetComponent<MeshFilter>().sharedMesh = cone;
                var r = go.GetComponent<MeshRenderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                r.lightProbeUsage = LightProbeUsage.Off;
                r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                var shaft = go.AddComponent<LightShaft>();
                Phase6GameLoopBuilder.Set(shaft, ("source", light), ("cone", r), ("color", c));
                count++;
            }
            return count;
        }

        private static Material ShaftMaterial(string name, Color color)
        {
            string path = $"{MatDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shaftShader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shaftShader;
            mat.SetColor("_Color", new Color(color.r, color.g, color.b, 0.03f));
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>An open frustum: top ring at y = 0 (radius 0.18), bottom ring at y = -1 (radius 1). uv.y runs 0 to 1 downwards.</summary>
        private static Mesh MakeCone()
        {
            const int seg = 28;
            var verts = new Vector3[(seg + 1) * 2];
            var normals = new Vector3[verts.Length];
            var uvs = new Vector2[verts.Length];
            var tris = new int[seg * 6];
            float slope = (1f - 0.18f);
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 n = (dir + Vector3.up * slope).normalized;
                verts[i * 2] = dir * 0.18f;
                verts[i * 2 + 1] = dir * 1f + Vector3.down;
                normals[i * 2] = normals[i * 2 + 1] = n;
                uvs[i * 2] = new Vector2(i / (float)seg, 0f);
                uvs[i * 2 + 1] = new Vector2(i / (float)seg, 1f);
            }
            for (int i = 0; i < seg; i++)
            {
                int t = i * 6, v = i * 2;
                tris[t] = v; tris[t + 1] = v + 2; tris[t + 2] = v + 1;
                tris[t + 3] = v + 1; tris[t + 4] = v + 2; tris[t + 5] = v + 3;
            }
            var mesh = new Mesh { name = "LightShaftCone", vertices = verts, normals = normals, uv = uvs, triangles = tris };
            mesh.RecalculateBounds();
            return mesh;
        }

        // ============================================================================ reflection probes

        internal static int AddProbes(Transform root, System.Func<AmbientAudioZone, bool> only = null)
        {
            int count = 0;
            foreach (AmbientAudioZone zone in Object.FindObjectsByType<AmbientAudioZone>(FindObjectsInactive.Include))
            {
                var box = zone.GetComponent<BoxCollider>();
                if (box == null || (only != null && !only(zone))) continue;
                Vector3 size = Vector3.Scale(box.size, zone.transform.lossyScale);
                Vector3 centre = zone.transform.TransformPoint(box.center);
                var go = new GameObject("Probe_" + zone.name);
                go.transform.SetParent(root, false);
                float floor = centre.y - size.y * 0.5f;
                go.transform.position = new Vector3(centre.x, Mathf.Min(floor + 1.5f, centre.y + size.y * 0.5f - 0.2f), centre.z);
                var probe = go.AddComponent<ReflectionProbe>();
                probe.mode = ReflectionProbeMode.Realtime;
                probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
                probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
                probe.boxProjection = true;
                probe.size = size + new Vector3(0.4f, 0.4f, 0.4f);
                probe.center = centre - go.transform.position;
                probe.resolution = 128;
                probe.hdr = true;
                probe.blendDistance = 1f;
                probe.nearClipPlane = 0.1f;
                probe.farClipPlane = Mathf.Max(size.x, size.z) + 5f;
                probe.shadowDistance = 0f;
                probe.cullingMask = ~((1 << 5) | (1 << 6)); // not UI, not the view model
                probe.importance = 1;
                count++;
            }
            return count;
        }

        // ============================================================================ decals

        private static int AddDecals(Transform root)
        {
            Transform parent = new GameObject("Decals").transform;
            parent.SetParent(root, false);
            int count = 0;
            foreach (AmbientAudioZone zone in Object.FindObjectsByType<AmbientAudioZone>(FindObjectsInactive.Include))
            {
                var box = zone.GetComponent<BoxCollider>();
                if (box == null) continue;
                Vector3 size = Vector3.Scale(box.size, zone.transform.lossyScale);
                Vector3 centre = zone.transform.TransformPoint(box.center);
                var rng = new System.Random(Hash(zone.name));
                float area = size.x * size.z;
                int floorCount = Mathf.Clamp(Mathf.RoundToInt(area / 10f), 3, 14);
                for (int i = 0; i < floorCount * 3 && i < 60; i++)
                {
                    if (floorCount <= 0) break;
                    Vector3 p = new Vector3(centre.x + (Rand(rng) - 0.5f) * size.x * 0.9f, centre.y + size.y * 0.5f - 0.05f,
                        centre.z + (Rand(rng) - 0.5f) * size.z * 0.9f);
                    if (!Physics.Raycast(p, Vector3.down, out RaycastHit hit, size.y + 1f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (hit.normal.y < 0.97f || !Acceptable(hit.collider)) continue;
                    float roll = Rand(rng);
                    Material mat = roll < 0.45f ? grime : roll < 0.72f ? puddle : blood;
                    float scale = mat == puddle ? Mathf.Lerp(0.9f, 2.2f, Rand(rng)) : mat == blood ? Mathf.Lerp(0.5f, 1.3f, Rand(rng)) : Mathf.Lerp(0.8f, 2f, Rand(rng));
                    Quad(parent, hit.point + hit.normal * (0.004f + count % 5 * 0.0008f), hit.normal, Rand(rng) * 360f, new Vector2(scale, scale), mat);
                    count++;
                    floorCount--;
                }
                int wallCount = Mathf.Clamp(Mathf.RoundToInt(Mathf.Sqrt(area) / 3f), 1, 4);
                for (int i = 0; i < wallCount * 4 && wallCount > 0; i++)
                {
                    float a = Rand(rng) * Mathf.PI * 2f;
                    Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    Vector3 from = new Vector3(centre.x + (Rand(rng) - 0.5f) * size.x * 0.5f, centre.y - size.y * 0.5f + 1.6f,
                        centre.z + (Rand(rng) - 0.5f) * size.z * 0.5f);
                    if (!Physics.Raycast(from, dir, out RaycastHit hit, Mathf.Max(size.x, size.z), ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (Mathf.Abs(hit.normal.y) > 0.05f || !Acceptable(hit.collider)) continue;
                    float w = Mathf.Lerp(0.7f, 1.6f, Rand(rng));
                    Vector3 at = hit.point + hit.normal * 0.005f + Vector3.up * Mathf.Lerp(0.2f, 0.6f, Rand(rng));
                    Quad(parent, at, hit.normal, 0f, new Vector2(w, w * 1.6f), streak);
                    count++;
                    wallCount--;
                }
            }
            return count;
        }

        /// <summary>Only static level geometry: nothing that moves, opens or is picked up.</summary>
        private static bool Acceptable(Collider c)
        {
            if (c.attachedRigidbody != null) return false;
            if (c.GetComponentInParent<Door>() != null || c.GetComponentInParent<Interactable>() != null) return false;
            for (Transform t = c.transform; t != null; t = t.parent)
            {
                string n = t.name.ToLowerInvariant();
                if (n.Contains("lift") || n.Contains("cab") || n.Contains("elevator") || n.Contains("water") || n.Contains("door")
                    || n.Contains("player") || n.Contains("stalker") || n.Contains("crawler") || n.Contains("brute") || n.Contains("stair"))
                    return false;
            }
            return true;
        }

        private static void Quad(Transform parent, Vector3 position, Vector3 normal, float spin, Vector2 size, Material mat)
        {
            GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(q.GetComponent<Collider>());
            q.name = mat.name;
            q.transform.SetParent(parent, false);
            q.transform.position = position;
            // A quad faces -z: point -z along the surface normal, keep walls' streaks upright.
            Vector3 up = Mathf.Abs(normal.y) > 0.9f ? Quaternion.Euler(0f, spin, 0f) * Vector3.forward : Vector3.up;
            q.transform.rotation = Quaternion.LookRotation(-normal, up);
            q.transform.localScale = new Vector3(size.x, size.y, 1f);
            var r = q.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = true;
            GameObjectUtility.SetStaticEditorFlags(q, StaticEditorFlags.BatchingStatic);
        }

        // ============================================================================ assets

        private static void CreateAssets()
        {
            Directory.CreateDirectory(TexDir);
            Directory.CreateDirectory(MatDir);
            AssetDatabase.Refresh();
            shaftShader = Shader.Find("Horror/LightShaft");
            cone = AssetDatabase.LoadAssetAtPath<Mesh>(ConePath);
            if (cone == null)
            {
                cone = MakeCone();
                AssetDatabase.CreateAsset(cone, ConePath);
            }
            grime = DecalMaterial("Decal_Grime", Paint("Grime", GrimePixel), new Color(1f, 1f, 1f, 1f), 0.25f);
            blood = DecalMaterial("Decal_Blood", Paint("Blood", BloodPixel), Color.white, 0.6f);
            puddle = DecalMaterial("Decal_Puddle", Paint("Puddle", PuddlePixel), Color.white, 0.96f);
            streak = DecalMaterial("Decal_Streak", Paint("Streak", StreakPixel), Color.white, 0.35f);
        }

        private static Material DecalMaterial(string name, Texture2D tex, Color tint, float smoothness)
        {
            string path = $"{MatDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", tint);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", 0f);
            // Plain alpha blending: the shine has to fade out with the stain, or its square outline shows.
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            mat.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetFloat("_ReceiveShadows", 1f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetFloat("_BlendModePreserveSpecular", 0f);
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)RenderQueue.Transparent - 50;
            mat.SetShaderPassEnabled("DepthOnly", false);
            mat.SetShaderPassEnabled("ShadowCaster", false);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private delegate Color PixelFn(float u, float v);

        private static Texture2D Paint(string name, PixelFn fn)
        {
            string path = $"{TexDir}/Decal_{name}.png";
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    px[y * size + x] = fn((x + 0.5f) / size, (y + 0.5f) / size);
            tex.SetPixels(px);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = true;
            importer.sRGBTexture = true;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static float Fbm(float x, float y, int octaves = 4)
        {
            float sum = 0f, amp = 0.5f, f = 1f;
            for (int i = 0; i < octaves; i++)
            {
                sum += amp * Mathf.PerlinNoise(x * f + 31.7f * i, y * f + 11.3f * i);
                amp *= 0.5f;
                f *= 2.03f;
            }
            return sum; // ~0..1
        }

        private static Color Stain(Color rgb, float a) => new Color(rgb.r, rgb.g, rgb.b, Mathf.Clamp01(a));

        /// <summary>
        /// 0 at `from`, 1 at `to`, smooth between (either way round). Mathf.SmoothStep is something else: it
        /// blends between two values, which used to leave every stain a hard-edged square.
        /// </summary>
        private static float Fade(float from, float to, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, x));

        private static Color GrimePixel(float u, float v)
        {
            float dx = u - 0.5f, dy = v - 0.5f;
            float d = Mathf.Sqrt(dx * dx + dy * dy) * 2f;
            float n = Fbm(u * 5f, v * 5f, 5);
            float edge = Fade(1f, 0.25f, d + (n - 0.5f) * 0.8f);
            float a = edge * Mathf.Lerp(0.25f, 0.75f, Fbm(u * 14f + 5f, v * 14f, 3));
            return Stain(new Color(0.07f, 0.055f, 0.04f), a * 0.85f);
        }

        private static Color PuddlePixel(float u, float v)
        {
            float dx = u - 0.5f, dy = v - 0.5f;
            float d = Mathf.Sqrt(dx * dx + dy * dy) * 2f;
            float n = Fbm(u * 3.2f + 9f, v * 3.2f, 4);
            float edge = Fade(0.95f, 0.55f, d + (n - 0.5f) * 0.9f);
            return Stain(new Color(0.02f, 0.025f, 0.03f), edge * 0.55f);
        }

        private static Color BloodPixel(float u, float v)
        {
            float dx = u - 0.5f, dy = v - 0.5f;
            float d = Mathf.Sqrt(dx * dx + dy * dy) * 2f;
            float n = Fbm(u * 6f + 3f, v * 6f + 7f, 5);
            float core = Fade(0.62f, 0.5f, d + (n - 0.5f) * 0.55f);
            float drops = 0f;
            for (int i = 0; i < 14; i++)
            {
                float a = i * 2.39996f, r = 0.28f + (i * 0.618f % 1f) * 0.18f;
                float cx = 0.5f + Mathf.Cos(a) * r, cy = 0.5f + Mathf.Sin(a) * r;
                float rad = 0.012f + (i * 0.37f % 1f) * 0.025f;
                float dd = Mathf.Sqrt((u - cx) * (u - cx) + (v - cy) * (v - cy));
                drops = Mathf.Max(drops, Fade(rad, rad * 0.6f, dd));
            }
            float a2 = Mathf.Max(core, drops);
            float dark = Mathf.Lerp(0.6f, 1f, Fbm(u * 18f, v * 18f, 2));
            return Stain(new Color(0.22f * dark, 0.012f, 0.01f), a2 * 0.92f);
        }

        private static Color StreakPixel(float u, float v)
        {
            // v = 1 at the top. Drips start under a soft band at the top and run down to random lengths.
            float column = Fbm(u * 18f, 0.5f, 2);
            float length = Mathf.Lerp(0.15f, 0.95f, column);
            float fromTop = 1f - v;
            float drip = Fade(length, length - 0.25f, fromTop) * Fade(0.25f, 0.6f, Fbm(u * 26f + 2f, 1.3f, 2));
            float band = Fade(0.25f, 0f, fromTop) * Fbm(u * 6f, v * 6f, 3);
            float side = Fade(0f, 0.15f, u) * Fade(1f, 0.85f, u);
            float a = Mathf.Max(drip * 0.7f, band) * side;
            return Stain(new Color(0.22f, 0.11f, 0.05f), a * 0.8f);
        }

        private static float Rand(System.Random r) => (float)r.NextDouble();

        private static int Hash(string s)
        {
            unchecked
            {
                int h = 23;
                foreach (char c in s) h = h * 31 + c;
                return h;
            }
        }
    }
}
