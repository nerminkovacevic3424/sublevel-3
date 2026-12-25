using System.IO;
using System.Linq;
using HorrorGame.Core;
using HorrorGame.Environment;
using HorrorGame.Interaction;
using HorrorGame.UI;
using HorrorGame.Weapons;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// One-click setup for Phase 7: menu Horror > Build Phase 7 Polish (also under Tools and
    /// Assets > Horror). Re-runs the Phase 6 builder (which now makes the bigger settings screen),
    /// then adds the polish and optimisation on top:
    /// - Player: graphics-preset camera, hit marker, FPS counter.
    /// - Both scenes: static batching flags on level geometry; main menu camera preset and FPS counter.
    /// - Project: a larger point-light shadow atlas, single shadow cascade, compressed audio,
    ///   Windows player settings (name, fullscreen window).
    /// Horror > Build Windows Game makes the .exe in HorrorShooter/Build.
    /// </summary>
    public static class Phase7PolishBuilder
    {
        private const string Root = "Assets/_Project";
        private const string Title = "Phase 7 builder";
        private const string ProductName = "Sublevel 3";

        [MenuItem("Horror/Build Phase 7 Polish", priority = 6)]
        [MenuItem("Tools/Horror/Build Phase 7 Polish", priority = 6)]
        [MenuItem("Assets/Horror/Build Phase 7 Polish", priority = 6)]
        public static void Build()
        {
            if (!Run(out int statics, out int clips)) return;
            EditorUtility.DisplayDialog(Title,
                "Done! The MainMenu scene is open - press Play.\n\n" +
                "Settings now has field of view, graphics quality (Low / Medium / High), v-sync, an FPS counter " +
                "and fullscreen. Shots that land flash a hit marker (red on a kill). Pausing now pauses all sound.\n\n" +
                $"Optimised: {statics} level pieces batched, {clips} sounds compressed, point-light shadow atlas enlarged.\n\n" +
                "When you're happy, Horror > Build Windows Game makes the playable .exe in HorrorShooter\\Build.\n\n" +
                "If you re-run an earlier phase builder, run this one again afterwards.",
                "OK");
        }

        /// <summary>Phase 6 + Phase 7 without the final dialog (later builders call this first). False if it stopped.</summary>
        internal static bool Run(out int statics, out int clips)
        {
            statics = clips = 0;
            if (!Phase6GameLoopBuilder.Run()) return false; // also checks Play mode and earlier phases

            try
            {
                Phase6GameLoopBuilder.InitUi();
                EditorUtility.DisplayProgressBar(Title, "Polishing the Player...", 0.2f);
                if (!UpdatePlayer()) return false;

                EditorUtility.DisplayProgressBar(Title, "Optimising the level...", 0.4f);
                var game = EditorSceneManager.OpenScene(Phase6GameLoopBuilder.GameScenePath, OpenSceneMode.Single);
                statics = MarkStatic(GameObject.Find("Level"));
                EditorSceneManager.MarkSceneDirty(game);
                EditorSceneManager.SaveScene(game);

                EditorUtility.DisplayProgressBar(Title, "Polishing the main menu...", 0.55f);
                var menu = EditorSceneManager.OpenScene(Phase6GameLoopBuilder.MenuScenePath, OpenSceneMode.Single);
                statics += MarkStatic(GameObject.Find("Set"));
                PolishMenu();
                EditorSceneManager.MarkSceneDirty(menu);
                EditorSceneManager.SaveScene(menu);

                EditorUtility.DisplayProgressBar(Title, "Project settings...", 0.7f);
                TuneRenderPipeline();
                SetPlayerSettings();

                EditorUtility.DisplayProgressBar(Title, "Compressing audio...", 0.8f);
                clips = OptimiseAudio();
                AssetDatabase.SaveAssets();
                Debug.Log($"[Phase 7] Polish applied: {statics} static renderers, {clips} audio clips re-imported.");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
            return true;
        }

        // ============================================================================
        // Player prefab: camera preset, hit marker, FPS counter
        // ============================================================================

        private static bool UpdatePlayer()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(Phase6GameLoopBuilder.PlayerPrefabPath);
            try
            {
                Transform hud = root.transform.Find("HUD");
                Camera cam = root.GetComponentInChildren<Camera>(true);
                var weapons = root.GetComponentInChildren<WeaponController>(true);
                AudioSource uiAudio = root.transform.Find("UIAudio")?.GetComponent<AudioSource>();
                if (hud == null || cam == null || weapons == null)
                {
                    EditorUtility.DisplayDialog(Title, "The Player is missing parts from earlier phases. Run Phases 1-6 first.", "OK");
                    return false;
                }

                Phase6GameLoopBuilder.GetOrAdd<CameraQualityApplier>(cam.gameObject);
                if (uiAudio != null) uiAudio.ignoreListenerPause = true;

                foreach (string n in new[] { "HitMarker", "FpsCounter" })
                {
                    Transform old = hud.Find(n);
                    if (old != null) Object.DestroyImmediate(old.gameObject);
                }

                // Just above the crosshair, below every menu.
                Transform crosshair = hud.Find("Crosshair");
                int index = crosshair != null ? crosshair.GetSiblingIndex() + 1 : 0;
                HitMarker(hud, weapons, uiAudio).SetSiblingIndex(index);
                FpsCounter(hud, new Vector2(-28f, -24f)).SetSiblingIndex(index + 1);

                PrefabUtility.SaveAsPrefabAsset(root, Phase6GameLoopBuilder.PlayerPrefabPath);
                return true;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static Transform HitMarker(Transform hud, WeaponController weapons, AudioSource uiAudio)
        {
            RectTransform rt = Phase6GameLoopBuilder.Rect("HitMarker", hud);
            Phase6GameLoopBuilder.Centre(rt, Vector2.zero, new Vector2(40f, 40f));
            var group = rt.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;

            // Four short strokes on the diagonals, leaving the centre (and the crosshair) clear.
            var lines = new Graphic[4];
            for (int i = 0; i < 4; i++)
            {
                float angle = 45f + 90f * i;
                Vector2 dir = Quaternion.Euler(0f, 0f, angle) * Vector2.right;
                Image line = Phase6GameLoopBuilder.UiImage("Line" + i, rt, Color.white, false);
                Phase6GameLoopBuilder.Centre(line.rectTransform, dir * 11f, new Vector2(9f, 2f));
                line.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
                lines[i] = line;
            }

            var ui = rt.gameObject.AddComponent<HitMarkerUI>();
            Phase6GameLoopBuilder.Set(ui, ("weapons", weapons), ("group", group), ("uiAudio", uiAudio),
                ("hitClip", SoundBuilder.Load("UI/HitTick")), ("killClip", SoundBuilder.Load("UI/KillTick")));
            var so = new SerializedObject(ui);
            SerializedProperty p = so.FindProperty("lines");
            p.arraySize = lines.Length;
            for (int i = 0; i < lines.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = lines[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            return rt;
        }

        /// <summary>Top-right frame counter (hidden until Settings > Show FPS).</summary>
        private static Transform FpsCounter(Transform parent, Vector2 position)
        {
            Text label = Phase6GameLoopBuilder.Label("FpsCounter", parent, 18, TextAnchor.UpperRight, Phase6GameLoopBuilder.DimText);
            RectTransform rt = label.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = position;
            rt.sizeDelta = new Vector2(320f, 28f);
            label.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(1f, -1f);
            Phase6GameLoopBuilder.Set(label.gameObject.AddComponent<FpsCounterUI>(), ("label", label));
            return rt;
        }

        // ============================================================================
        // Scenes
        // ============================================================================

        private static void PolishMenu()
        {
            Camera cam = Camera.main;
            if (cam != null) Phase6GameLoopBuilder.GetOrAdd<CameraQualityApplier>(cam.gameObject);

            Transform canvas = GameObject.Find("MenuCanvas")?.transform;
            if (canvas == null) return;
            Transform old = canvas.Find("FpsCounter");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            Transform fps = FpsCounter(canvas, new Vector2(-28f, -24f));
            Transform fader = canvas.Find("Fader");
            if (fader != null) fps.SetSiblingIndex(fader.GetSiblingIndex()); // under the fade-in
        }

        /// <summary>
        /// Flags the level's non-moving meshes for static batching (fewer draw calls). Skips anything
        /// that moves or is interactive (doors, pickups, physics props, flickering lamps' bulbs).
        /// </summary>
        private static int MarkStatic(GameObject root)
        {
            if (root == null) return 0;
            const StaticEditorFlags flags = StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic;
            int count = 0;
            foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                GameObject go = r.gameObject;
                if (go.GetComponentInParent<Rigidbody>(true) != null || go.GetComponentInParent<Interactable>(true) != null ||
                    go.GetComponentInParent<NavMeshObstacle>(true) != null || go.GetComponentInParent<Animator>(true) != null ||
                    go.GetComponentInParent<LightFlicker>(true) != null)
                    continue;
                GameObjectUtility.SetStaticEditorFlags(go, GameObjectUtility.GetStaticEditorFlags(go) | flags);
                count++;
            }
            return count;
        }

        // ============================================================================
        // Project settings
        // ============================================================================

        /// <summary>
        /// A point light's shadow needs six maps; at 2048 they didn't fit, so URP halved them
        /// (the console warning). 4096 fits them at full size. Indoors one cascade is plenty.
        /// </summary>
        private static void TuneRenderPipeline()
        {
            RenderPipelineAsset rp = GraphicsSettings.currentRenderPipeline;
            if (rp == null) return;
            var so = new SerializedObject(rp);
            SetInt(so, "m_AdditionalLightsShadowmapResolution", 4096);
            SetInt(so, "m_ShadowCascadeCount", 1);
            SerializedProperty distance = so.FindProperty("m_ShadowDistance");
            if (distance != null) distance.floatValue = 30f;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(rp);
        }

        private static void SetInt(SerializedObject so, string field, int value)
        {
            SerializedProperty p = so.FindProperty(field);
            if (p != null) p.intValue = value;
            else Debug.LogWarning($"[Phase 7] {so.targetObject.name}.{field} not found.");
        }

        private static void SetPlayerSettings()
        {
            PlayerSettings.productName = ProductName;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = false;
            PlayerSettings.visibleInBackground = false;
            PlayerSettings.usePlayerLog = true;
        }

        /// <summary>
        /// Generated sounds are uncompressed WAVs. Short effects: Vorbis, decompressed on load
        /// (no CPU cost when played). Long loops and music: kept compressed in memory.
        /// </summary>
        private static int OptimiseAudio()
        {
            string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { Root + "/Audio" });
            int count = 0;
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string guid in guids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    var importer = AssetImporter.GetAtPath(path) as AudioImporter;
                    var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                    if (importer == null || clip == null) continue;

                    bool longClip = clip.length > 4f;
                    AudioImporterSampleSettings s = importer.defaultSampleSettings;
                    AudioClipLoadType load = longClip ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
                    float quality = longClip ? 0.6f : 0.8f;
                    if (s.loadType == load && s.compressionFormat == AudioCompressionFormat.Vorbis && Mathf.Approximately(s.quality, quality))
                        continue;
                    s.loadType = load;
                    s.compressionFormat = AudioCompressionFormat.Vorbis;
                    s.quality = quality;
                    importer.defaultSampleSettings = s;
                    importer.SaveAndReimport();
                    count++;
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            return count;
        }

        // ============================================================================
        // Windows build
        // ============================================================================

        [MenuItem("Horror/Build Windows Game", priority = 40)]
        [MenuItem("Tools/Horror/Build Windows Game", priority = 40)]
        public static void BuildWindows()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Build", "Stop Play mode first.", "OK");
                return;
            }
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0 || !scenes[0].EndsWith("MainMenu.unity"))
            {
                EditorUtility.DisplayDialog("Build", "Run Horror > Build Phase 7 Polish first (it sets up the scenes to build).", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            // HorrorShooter/Build, next to the Unity project folder (Assets -> My project -> Horror -> HorrorShooter).
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", "Build"));
            string exe = Path.Combine(folder, PlayerSettings.productName + ".exe");
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = exe,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[Build] {exe}  ({summary.totalSize / (1024f * 1024f):0} MB, {summary.totalTime.TotalSeconds:0} s)");
                EditorUtility.DisplayDialog("Build",
                    $"Built in {summary.totalTime.TotalSeconds:0} s ({summary.totalSize / (1024f * 1024f):0} MB):\n{exe}\n\n" +
                    "Copy the whole Build folder to share the game.", "OK");
                EditorUtility.RevealInFinder(exe);
            }
            else
            {
                EditorUtility.DisplayDialog("Build", $"The build {summary.result.ToString().ToLower()} with {summary.totalErrors} error(s). See the Console.", "OK");
            }
        }
    }
}
