using System.Collections.Generic;
using System.IO;
using System.Linq;
using HorrorGame.Lighting;
using HorrorGame.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// One-click setup for Phase 8 (graphics): menu Horror > Build Phase 8 Graphics.
    /// Runs Phases 6-7 first, then:
    /// - Real materials from the CC0 scans in Textures/CC0 (concrete, tiles, diamond plate,
    ///   painted and rusty metal, wood, corrugated steel), with tiling in real metres.
    /// - Lamp fixtures with glowing bulbs that follow their light (flicker, power cuts).
    /// - Flashlight: a lens cookie (hot spot, ring, dirt) and soft shadows. Dust in the air.
    /// - Stronger ambient occlusion, softer shadows, bloom on the bulbs, less washed-out colour.
    /// - Removes the Phase 3 test figure that ended up in front of the lift.
    /// </summary>
    public static class Phase8GraphicsBuilder
    {
        private const string Root = "Assets/_Project";
        private const string Title = "Phase 8 builder";
        private const string GeneratedTextures = Root + "/Textures/Generated";

        private static readonly MaterialLibrary.Spec[] Specs =
        {
            MaterialLibrary.Make("M_ConcreteWall", "Concrete034", 2.5f, new Color(0.86f, 0.85f, 0.82f)),
            MaterialLibrary.Make("M_ConcreteFloor", "Concrete047A", 3f, new Color(0.8f, 0.79f, 0.76f)),
            MaterialLibrary.Make("M_Ceiling", "Concrete048", 3f, new Color(1f, 1f, 0.97f)),
            MaterialLibrary.Make("M_Tiles", "Tiles141", 1.2f, new Color(0.82f, 0.86f, 0.84f)),
            MaterialLibrary.Make("M_DiamondPlate", "DiamondPlate008A", 1.5f, new Color(0.85f, 0.85f, 0.85f)),
            MaterialLibrary.Make("M_PaintedMetal", "PaintedMetal006", 1.5f, Color.white),
            MaterialLibrary.Make("M_RustMetal", "Metal064", 1.5f, Color.white),
            MaterialLibrary.Make("M_RustPipe", "Metal063", 1f, Color.white),
            MaterialLibrary.Make("M_Wood", "Planks037A", 1.5f, new Color(0.85f, 0.8f, 0.75f)),
            MaterialLibrary.Make("M_DoorPlates", "MetalPlates013", 1.2f, new Color(0.9f, 0.9f, 0.9f)),
            MaterialLibrary.Make("M_Corrugated", "CorrugatedSteel007A", 1.5f, new Color(0.85f, 0.85f, 0.85f)),
            MaterialLibrary.Make("M_Walkway", "MetalWalkway014", 1f, Color.white), // for the later levels
        };

        [MenuItem("Horror/Build Phase 8 Graphics", priority = 7)]
        [MenuItem("Tools/Horror/Build Phase 8 Graphics", priority = 7)]
        [MenuItem("Assets/Horror/Build Phase 8 Graphics", priority = 7)]
        public static void Build()
        {
            if (!Run(out int textured, out int fixtures)) return;
            EditorUtility.DisplayDialog(Title,
                "Done! The MainMenu scene is open - press Play.\n\n" +
                $"{textured} level surfaces now use real scanned materials (concrete, tiles, diamond plate, rusty and painted " +
                $"metal, wood), {fixtures} lamps have glowing fixtures that flicker with their light, the flashlight has a " +
                "real lens pattern and soft shadows, and dust hangs in the air.\n\n" +
                "The black figure in front of the lift is gone.\n\n" +
                "If you re-run an earlier phase builder, run this one again afterwards.",
                "OK");
        }

        /// <summary>Phases 6-8 without dialogs (later builders call this first). False if it stopped.</summary>
        internal static bool Run(out int textured, out int fixtures)
        {
            textured = fixtures = 0;
            if (!Directory.Exists(Root + "/Textures/CC0"))
            {
                EditorUtility.DisplayDialog(Title, "The CC0 textures are missing (Assets/_Project/Textures/CC0).", "OK");
                return false;
            }
            if (!Phase7PolishBuilder.Run(out _, out _)) return false;

            try
            {
                EditorUtility.DisplayProgressBar(Title, "Building materials (first run packs textures, ~1 min)...", 0.1f);
                var materials = new Dictionary<string, Material>();
                foreach (MaterialLibrary.Spec spec in Specs)
                {
                    Material m = MaterialLibrary.Build(spec);
                    if (m != null) materials[spec.name] = m;
                }
                Material bulb = MaterialLibrary.Bulb();
                Texture2D cookie = FlashlightCookie();
                Material dust = DustMaterial();

                EditorUtility.DisplayProgressBar(Title, "Player: flashlight and dust...", 0.4f);
                UpdatePlayer(cookie, dust);

                EditorUtility.DisplayProgressBar(Title, "Level: materials and lamps...", 0.55f);
                var game = EditorSceneManager.OpenScene(Phase6GameLoopBuilder.GameScenePath, OpenSceneMode.Single);
                RemoveLiftFigure();
                textured += Retexture("Phase1_Test", materials);
                fixtures += AddFixtures(GameObject.Find("Level"), materials, bulb);
                EditorSceneManager.MarkSceneDirty(game);
                EditorSceneManager.SaveScene(game);

                EditorUtility.DisplayProgressBar(Title, "Main menu: materials and lamps...", 0.75f);
                var menu = EditorSceneManager.OpenScene(Phase6GameLoopBuilder.MenuScenePath, OpenSceneMode.Single);
                textured += Retexture("MainMenu", materials);
                foreach (Light l in Object.FindObjectsByType<Light>())
                    if (l.transform.parent == null) fixtures += AddFixture(l, materials, bulb) ? 1 : 0;
                EditorSceneManager.MarkSceneDirty(menu);
                EditorSceneManager.SaveScene(menu);

                EditorUtility.DisplayProgressBar(Title, "Lighting and post-processing...", 0.9f);
                TunePostProcessing();
                TuneRenderer();
                AssetDatabase.SaveAssets();
                Debug.Log($"[Phase 8] Graphics: {textured} surfaces re-textured, {fixtures} lamp fixtures.");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
            return true;
        }

        // ============================================================================
        // Level
        // ============================================================================

        /// <summary>The Phase 3 "Presence" test figure stood at the old dead end, now the lift doorway.</summary>
        private static void RemoveLiftFigure()
        {
            Transform content = GameObject.Find("Phase3_Content")?.transform;
            Transform figure = content != null ? content.Find("Presence (fear source)") : null;
            if (figure != null) Object.DestroyImmediate(figure.gameObject);
        }

        /// <summary>Swaps the flat placeholder materials for the scanned ones and re-UVs the blocks.</summary>
        private static int Retexture(string sceneName, Dictionary<string, Material> materials)
        {
            var hd = new HashSet<Material>(materials.Values);
            var textured = new List<MeshRenderer>();
            foreach (MeshRenderer r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
            {
                if (EditorUtility.IsPersistent(r) || r.GetComponentInParent<PlayerMotor>(true) != null) continue;
                string pick = Pick(r);
                if (pick != null && materials.TryGetValue(pick, out Material m)) r.sharedMaterial = m;
                if (r.sharedMaterial != null && hd.Contains(r.sharedMaterial)) textured.Add(r);
            }
            BoxUvMesher.Apply(sceneName, textured);
            return textured.Count;
        }

        /// <summary>Which scanned material replaces a placeholder, by old material and object name.</summary>
        private static string Pick(Renderer r)
        {
            Material current = r.sharedMaterial;
            if (current == null) return null;
            string n = r.gameObject.name;
            switch (current.name)
            {
                case "Concrete":
                case "MenuConcrete":
                case "Concrete_Fallback":
                    if (n.StartsWith("Floor") || n.StartsWith("Ramp") || n.StartsWith("Ledge")) return "M_ConcreteFloor";
                    if (n.StartsWith("Ceiling")) return "M_Ceiling";
                    if (n.StartsWith("Wall") && HasAncestor(r.transform, "SecurityOffice")) return "M_Tiles";
                    return "M_ConcreteWall";
                case "MetalGrate":
                    if (n.StartsWith("Floor")) return "M_DiamondPlate";
                    if (n.StartsWith("Handrail")) return "M_RustMetal";
                    return "M_PaintedMetal";
                case "Crate": return "M_Wood";
                case "DoorMetal": return "M_DoorPlates";
                case "LiftCab": return "M_Corrugated";
                case "SteamPipe":
                case "RustyPipe":
                case "SteelPlate":
                    return "M_RustPipe";
                case "MenuMetal": return "M_RustMetal";
                default: return null;
            }
        }

        private static bool HasAncestor(Transform t, string name)
        {
            for (; t != null; t = t.parent)
                if (t.name == name) return true;
            return false;
        }

        private static int AddFixtures(GameObject level, Dictionary<string, Material> materials, Material bulb)
        {
            if (level == null) return 0;
            int count = 0;
            foreach (Light l in level.GetComponentsInChildren<Light>(true))
                if (AddFixture(l, materials, bulb)) count++;
            return count;
        }

        /// <summary>A hanging lamp at the light: metal shade, glowing bulb (synced to the light), cable to the ceiling.</summary>
        private static bool AddFixture(Light light, Dictionary<string, Material> materials, Material bulb)
        {
            if (light.type != LightType.Point && light.type != LightType.Spot) return false;
            if (light.name.Contains("Monitor") || light.name.Contains("Screen")) return false;
            Physics.SyncTransforms(); // edit-mode raycasts need current collider positions
            Transform old = light.transform.Find("Fixture");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            materials.TryGetValue("M_PaintedMetal", out Material shadeMat);
            var root = new GameObject("Fixture").transform;
            root.SetParent(light.transform, false);

            GameObject shade = Part(PrimitiveType.Cylinder, root, new Vector3(0f, 0.07f, 0f), new Vector3(0.3f, 0.025f, 0.3f), shadeMat);
            shade.name = "Shade";
            GameObject glow = Part(PrimitiveType.Sphere, root, Vector3.zero, Vector3.one * 0.085f, bulb);
            glow.name = "Bulb";
            glow.AddComponent<EmissiveSync>().SetSource(light);

            // Cable up to whatever is above (ceiling), if it's close.
            Vector3 top = light.transform.position + Vector3.up * 0.09f;
            if (Physics.Raycast(top, Vector3.up, out RaycastHit hit, 2f, ~0, QueryTriggerInteraction.Ignore) && hit.distance > 0.05f)
            {
                GameObject cable = Part(PrimitiveType.Cylinder, root, new Vector3(0f, 0.09f + hit.distance * 0.5f, 0f),
                    new Vector3(0.012f, hit.distance * 0.5f, 0.012f), shadeMat);
                cable.name = "Cable";
            }
            return true;
        }

        private static GameObject Part(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 scale, Material m)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = ShadowCastingMode.Off; // never block the lamp's own light
            r.receiveShadows = false;
            return go;
        }

        // ============================================================================
        // Player: flashlight cookie, dust
        // ============================================================================

        private static void UpdatePlayer(Texture2D cookie, Material dust)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(Phase6GameLoopBuilder.PlayerPrefabPath);
            try
            {
                Flashlight flashlight = root.GetComponentInChildren<Flashlight>(true);
                Light light = flashlight != null ? flashlight.GetComponent<Light>() : null;
                if (light != null)
                {
                    light.cookie = cookie;
                    light.shadows = LightShadows.Soft;
                    light.shadowStrength = 0.92f;
                    light.shadowNearPlane = 0.1f;
                    light.innerSpotAngle = light.spotAngle * 0.45f;
                }

                Camera cam = root.GetComponentInChildren<Camera>(true);
                if (cam != null)
                {
                    Transform old = cam.transform.Find("DustMotes");
                    if (old != null) Object.DestroyImmediate(old.gameObject);
                    Dust(cam.transform, dust);
                }
                PrefabUtility.SaveAsPrefabAsset(root, Phase6GameLoopBuilder.PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>Tiny lit motes drifting around the player; they only show where light hits them.</summary>
        private static void Dust(Transform camera, Material material)
        {
            var go = new GameObject("DustMotes");
            go.transform.SetParent(camera, false);
            go.transform.localPosition = new Vector3(0f, 0f, 2.5f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.duration = 10f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(9f, 15f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.01f, 0.04f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.004f, 0.011f);
            main.startColor = new Color(1f, 0.97f, 0.9f, 0.55f);
            main.maxParticles = 350;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 28f;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(6f, 3f, 6f);

            ParticleSystem.NoiseModule noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.05f;
            noise.frequency = 0.25f;
            noise.scrollSpeed = 0.05f;

            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
            col.color = fade;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            ps.Play();
        }

        private static Material DustMaterial()
        {
            string path = Root + "/Materials/HD/M_Dust.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Particles/Simple Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetTexture("_BaseMap", SoftDot());
            m.SetColor("_BaseColor", Color.white);
            // Transparent, alpha blended, no depth write.
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
            return m;
        }

        // ============================================================================
        // Generated textures
        // ============================================================================

        /// <summary>A flashlight lens pattern: soft edge, a brighter centre, a faint reflector ring and smudges.</summary>
        private static Texture2D FlashlightCookie()
        {
            const int size = 256;
            return GenerateTexture("FlashlightCookie.png", size, (x, y) =>
            {
                float dx = (x + 0.5f) / size - 0.5f, dy = (y + 0.5f) / size - 0.5f;
                float r = Mathf.Sqrt(dx * dx + dy * dy) / 0.5f;
                float body = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 0.98f, r));
                float hot = 0.35f * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.4f, r)));
                float ring = 0.18f * Mathf.Exp(-Mathf.Pow((r - 0.66f) / 0.045f, 2f));
                float smudge = 0.88f + 0.12f * Mathf.PerlinNoise(x * 0.035f + 3.1f, y * 0.035f + 7.7f);
                float v = Mathf.Clamp01((body * 0.72f + hot + ring) * smudge);
                if (r >= 0.99f) v = 0f;
                return new Color(v, v, v, v);
            }, wrapClamp: true);
        }

        private static Texture2D SoftDot()
        {
            const int size = 32;
            return GenerateTexture("SoftDot.png", size, (x, y) =>
            {
                float dx = (x + 0.5f) / size - 0.5f, dy = (y + 0.5f) / size - 0.5f;
                float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) * 2f);
                return new Color(1f, 1f, 1f, a * a);
            }, wrapClamp: true);
        }

        private static Texture2D GenerateTexture(string file, int size, System.Func<int, int, Color> pixel, bool wrapClamp)
        {
            if (!AssetDatabase.IsValidFolder(GeneratedTextures)) AssetDatabase.CreateFolder(Root + "/Textures", "Generated");
            string path = GeneratedTextures + "/" + file;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    tex.SetPixel(x, y, pixel(x, y));
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            if (AssetImporter.GetAtPath(path) is TextureImporter ti)
            {
                ti.sRGBTexture = false;
                ti.wrapMode = wrapClamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                ti.alphaSource = TextureImporterAlphaSource.FromInput;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ============================================================================
        // Post-processing and renderer
        // ============================================================================

        private static void TunePostProcessing()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(Root + "/Settings/HorrorVolumeProfile.asset");
            if (profile == null) return;
            if (profile.TryGet(out ColorAdjustments ca))
            {
                ca.saturation.Override(-22f); // let the materials' colour (rust, tiles) come through
                ca.contrast.Override(18f);
            }
            if (profile.TryGet(out Bloom bloom))
            {
                bloom.threshold.Override(0.95f); // bulbs and status lights glow
                bloom.intensity.Override(0.55f);
            }
            if (!profile.TryGet(out ShadowsMidtonesHighlights smh))
            {
                smh = profile.Add<ShadowsMidtonesHighlights>();
                smh.name = nameof(ShadowsMidtonesHighlights);
                smh.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(smh, profile);
            }
            smh.shadows.Override(new Vector4(0.93f, 0.99f, 1.06f, 0f));    // cold shadows
            smh.highlights.Override(new Vector4(1.05f, 1.0f, 0.94f, 0f));  // warm lamp light
            EditorUtility.SetDirty(profile);
        }

        /// <summary>Stronger, wider ambient occlusion; high-quality soft shadows.</summary>
        private static void TuneRenderer()
        {
            RenderPipelineAsset rp = GraphicsSettings.currentRenderPipeline;
            if (rp == null) return;
            var so = new SerializedObject(rp);
            SerializedProperty soft = so.FindProperty("m_SoftShadowQuality");
            if (soft != null) soft.intValue = 3; // High
            so.ApplyModifiedPropertiesWithoutUndo();

            SerializedProperty list = so.FindProperty("m_RendererDataList");
            if (list == null || list.arraySize == 0) return;
            Object rendererData = list.GetArrayElementAtIndex(0).objectReferenceValue;
            if (rendererData == null) return;
            foreach (Object sub in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(rendererData))
                         .Where(o => o != null && o.GetType().Name == "ScreenSpaceAmbientOcclusion"))
            {
                var ssao = new SerializedObject(sub);
                SetFloat(ssao, "m_Settings.Intensity", 0.85f);
                SetFloat(ssao, "m_Settings.Radius", 0.45f);
                SetFloat(ssao, "m_Settings.DirectLightingStrength", 0.35f);
                ssao.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(sub);
            }
        }

        private static void SetFloat(SerializedObject so, string path, float value)
        {
            SerializedProperty p = so.FindProperty(path);
            if (p != null) p.floatValue = value;
        }
    }
}
