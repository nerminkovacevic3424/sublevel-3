using System.IO;
using System.Linq;
using System.Reflection;
using HorrorGame.Environment;
using HorrorGame.Lighting;
using HorrorGame.Player;
using HorrorGame.Surfaces;
using HorrorGame.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using HorrorPlayerSettings = HorrorGame.Player.PlayerSettings;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// One-click setup for Phase 1: menu Horror > Build Phase 1 Test Scene.
    /// Creates the folders, tags, Player layer, settings assets, post-processing profile,
    /// materials, a test corridor, the fully wired Player prefab, HUD bars and battery pickups.
    /// Safe to run again: existing settings assets are kept (your tweaks survive),
    /// only the test scene is rebuilt.
    /// Audio: drop clips into Assets/_Project/Audio/Footsteps/Concrete|Metal|Water and
    /// Audio/Player/Breathing, then run the builder again to assign them automatically.
    /// </summary>
    public static class Phase1SceneBuilder
    {
        private const string Root = "Assets/_Project";
        private const string SettingsDir = Root + "/Settings";
        private const string MaterialsDir = Root + "/Materials";
        private const string PrefabsDir = Root + "/Prefabs";
        private const string ScenesDir = Root + "/Scenes";
        private const string AudioDir = Root + "/Audio";
        private const string FootstepAudioDir = AudioDir + "/Footsteps";
        private const string BreathingAudioDir = AudioDir + "/Player/Breathing";
        private const string FlashlightAudioDir = AudioDir + "/Player/Flashlight";
        private const string ScenePath = ScenesDir + "/Phase1_Test.unity";

        public const string ScenePathPublic = ScenePath;

        // Same command in three places: top-level Horror menu, Tools menu, and
        // Assets menu (also the right-click menu in the Project window).
        [MenuItem("Horror/Build Phase 1 Test Scene", priority = 0)]
        [MenuItem("Tools/Horror/Build Phase 1 Test Scene", priority = 0)]
        [MenuItem("Assets/Horror/Build Phase 1 Test Scene", priority = 0)]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            if (File.Exists(ScenePath) &&
                !EditorUtility.DisplayDialog("Phase 1 builder",
                    "Phase1_Test.unity already exists. Rebuild the scene?\n\nYour settings assets are kept.",
                    "Rebuild", "Cancel"))
                return;

            // Open the new empty scene FIRST. Opening a scene unloads assets nothing references,
            // which would destroy the settings assets we load below.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // --- Project setup ------------------------------------------------------
            CreateFolders();
            int playerLayer = EnsureTagsAndPlayerLayer();
            int groundMask = ~(1 << playerLayer);

            var playerSettings = LoadOrCreate<HorrorPlayerSettings>(SettingsDir + "/PlayerSettings.asset");
            var flashlightSettings = LoadOrCreate<FlashlightSettings>(SettingsDir + "/FlashlightSettings.asset");
            var footstepLibrary = LoadOrCreate<FootstepLibrary>(SettingsDir + "/FootstepLibrary.asset");
            var atmosphereSettings = LoadOrCreate<AtmosphereSettings>(SettingsDir + "/AtmosphereSettings.asset");

            ConfigureFootstepLibrary(footstepLibrary);
            VolumeProfile volumeProfile = LoadOrCreateVolumeProfile();
            ConfigureUrpAsset();

            Material concrete = MakeMaterial("Concrete", new Color(0.32f, 0.32f, 0.31f), 0f, 0.15f);
            Material metal = MakeMaterial("MetalGrate", new Color(0.22f, 0.24f, 0.26f), 0.85f, 0.45f);
            Material water = MakeMaterial("Water", new Color(0.05f, 0.07f, 0.07f), 0f, 0.95f);
            Material battery = MakeMaterial("Battery", new Color(0.55f, 0.5f, 0.15f), 0.4f, 0.5f);

            // --- Scene ---------------------------------------------------------------
            // Re-fetch assets from disk in case anything above (saving, importing) unloaded them.
            playerSettings = AssetDatabase.LoadAssetAtPath<HorrorPlayerSettings>(SettingsDir + "/PlayerSettings.asset");
            flashlightSettings = AssetDatabase.LoadAssetAtPath<FlashlightSettings>(SettingsDir + "/FlashlightSettings.asset");
            footstepLibrary = AssetDatabase.LoadAssetAtPath<FootstepLibrary>(SettingsDir + "/FootstepLibrary.asset");
            atmosphereSettings = AssetDatabase.LoadAssetAtPath<AtmosphereSettings>(SettingsDir + "/AtmosphereSettings.asset");
            volumeProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(SettingsDir + "/HorrorVolumeProfile.asset");

            BuildAtmosphere(atmosphereSettings, volumeProfile);
            BuildCorridor(concrete, metal, water);
            GameObject batteryPrefab = CreateBatteryPrefab(battery);
            PlaceBattery(batteryPrefab, new Vector3(0.8f, 0.1f, 7f));
            PlaceBattery(batteryPrefab, new Vector3(-0.9f, 0.1f, 18.5f));
            PlaceBattery(batteryPrefab, new Vector3(-0.75f, 1.6f, 33f));

            BuildPlayer(playerSettings, flashlightSettings, footstepLibrary, playerLayer, groundMask);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log("[Phase 1] Test scene built at " + ScenePath +
                      ". Add audio clips to Assets/_Project/Audio and run the builder again to assign them.");
            EditorUtility.DisplayDialog("Phase 1 builder",
                "Done! Press Play to test.\n\nAudio clips are not included: drop them into Assets/_Project/Audio " +
                "(Footsteps/Concrete, Metal, Water; Player/Breathing; Player/Flashlight) and run the builder again.",
                "OK");
        }

        // ============================================================================
        // Project setup
        // ============================================================================

        private static void CreateFolders()
        {
            string[] folders =
            {
                SettingsDir, MaterialsDir, PrefabsDir, ScenesDir,
                FootstepAudioDir + "/Concrete", FootstepAudioDir + "/Metal", FootstepAudioDir + "/Water",
                BreathingAudioDir, FlashlightAudioDir
            };
            foreach (string folder in folders) EnsureFolder(folder);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        /// <summary>Adds the surface tags and a "Player" layer. Returns the Player layer index.</summary>
        private static int EnsureTagsAndPlayerLayer()
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);

            SerializedProperty tags = tagManager.FindProperty("tags");
            foreach (string tag in System.Enum.GetNames(typeof(SurfaceType)))
            {
                bool exists = false;
                for (int i = 0; i < tags.arraySize; i++)
                    if (tags.GetArrayElementAtIndex(i).stringValue == tag) { exists = true; break; }

                if (!exists)
                {
                    tags.InsertArrayElementAtIndex(tags.arraySize);
                    tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = tag;
                }
            }

            SerializedProperty layers = tagManager.FindProperty("layers");
            int playerLayer = -1;
            for (int i = 0; i < layers.arraySize; i++)
                if (layers.GetArrayElementAtIndex(i).stringValue == "Player") { playerLayer = i; break; }

            if (playerLayer < 0)
            {
                for (int i = 6; i < layers.arraySize; i++)
                {
                    SerializedProperty layer = layers.GetArrayElementAtIndex(i);
                    if (string.IsNullOrEmpty(layer.stringValue))
                    {
                        layer.stringValue = "Player";
                        playerLayer = i;
                        break;
                    }
                }
            }

            tagManager.ApplyModifiedPropertiesWithoutUndo();

            if (playerLayer < 0)
                throw new System.InvalidOperationException("No free layer slot for 'Player'. Free one in Tags and Layers.");
            return playerLayer;
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        /// <summary>One entry per surface; auto-fills clips found in Audio/Footsteps/&lt;Surface&gt;.</summary>
        private static void ConfigureFootstepLibrary(FootstepLibrary library)
        {
            var so = new SerializedObject(library);
            SerializedProperty surfaces = so.FindProperty("surfaces");
            string[] names = System.Enum.GetNames(typeof(SurfaceType));
            if (surfaces.arraySize < names.Length) surfaces.arraySize = names.Length;

            for (int i = 0; i < names.Length; i++)
            {
                SerializedProperty entry = surfaces.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("surface").enumValueIndex = i;

                SerializedProperty volume = entry.FindPropertyRelative("volume");
                if (volume.floatValue <= 0f) volume.floatValue = 0.7f;

                AudioClip[] clips = LoadClips(FootstepAudioDir + "/" + names[i]);
                if (clips.Length > 0)
                {
                    SerializedProperty footsteps = entry.FindPropertyRelative("footsteps");
                    footsteps.arraySize = clips.Length;
                    for (int c = 0; c < clips.Length; c++)
                        footsteps.GetArrayElementAtIndex(c).objectReferenceValue = clips[c];
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static AudioClip[] LoadClips(string folder)
        {
            if (!AssetDatabase.IsValidFolder(folder)) return new AudioClip[0];
            return AssetDatabase.FindAssets("t:AudioClip", new[] { folder })
                .Select(guid => AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(clip => clip != null)
                .ToArray();
        }

        /// <summary>Clip in a folder whose name contains a keyword (e.g. "on", "off"), or null.</summary>
        private static AudioClip FindClip(string folder, string keyword)
        {
            return LoadClips(folder).FirstOrDefault(c => c.name.ToLowerInvariant().Contains(keyword));
        }

        private static VolumeProfile LoadOrCreateVolumeProfile()
        {
            string path = SettingsDir + "/HorrorVolumeProfile.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile != null) return profile;

            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);

            var tonemapping = AddOverride<Tonemapping>(profile);
            tonemapping.mode.Override(TonemappingMode.ACES);

            var color = AddOverride<ColorAdjustments>(profile);
            color.postExposure.Override(-0.2f);
            color.contrast.Override(15f);
            color.colorFilter.Override(new Color(0.82f, 0.86f, 0.85f));
            color.saturation.Override(-35f);

            var grain = AddOverride<FilmGrain>(profile);
            grain.type.Override(FilmGrainLookup.Medium3);
            grain.intensity.Override(0.35f);
            grain.response.Override(0.8f);

            var vignette = AddOverride<Vignette>(profile);
            vignette.color.Override(Color.black);
            vignette.intensity.Override(0.42f);
            vignette.smoothness.Override(0.45f);

            var aberration = AddOverride<ChromaticAberration>(profile);
            aberration.intensity.Override(0.15f);

            var bloom = AddOverride<Bloom>(profile);
            bloom.threshold.Override(1.1f);
            bloom.intensity.Override(0.35f);
            bloom.scatter.Override(0.6f);

            foreach (VolumeComponent component in profile.components) EditorUtility.SetDirty(component);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        private static T AddOverride<T>(VolumeProfile profile) where T : VolumeComponent
        {
            T component = profile.Add<T>(false);
            component.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(component, profile);
            return component;
        }

        /// <summary>Turns on HDR, soft shadows and additional-light shadows (so the flashlight casts shadows).</summary>
        private static void ConfigureUrpAsset()
        {
            var asset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (asset == null)
            {
                Debug.LogWarning("[Phase 1] No URP asset is active; skipped URP settings.");
                return;
            }

            var so = new SerializedObject(asset);
            SetBoolIfExists(so, "m_SupportsHDR", true);
            SetBoolIfExists(so, "m_AdditionalLightShadowsSupported", true);
            SetBoolIfExists(so, "m_SoftShadowsSupported", true);
            so.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log("[Phase 1] Updated URP asset '" + asset.name + "' (HDR, soft shadows, additional light shadows).");
        }

        private static Material MakeMaterial(string name, Color color, float metallic, float smoothness)
        {
            string path = MaterialsDir + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void AddSceneToBuildSettings(string path)
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.Any(s => s.path == path)) return;
            scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        // ============================================================================
        // Scene content
        // ============================================================================

        private static void BuildAtmosphere(AtmosphereSettings settings, VolumeProfile profile)
        {
            RenderSettings.skybox = null;

            var atmosphereGo = new GameObject("_Atmosphere");
            var controller = atmosphereGo.AddComponent<AtmosphereController>();
            SetRef(controller, "settings", settings);
            controller.Apply();

            var postGo = new GameObject("PostFX");
            var volume = postGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        /// <summary>
        /// A 3 m wide corridor running along +Z:
        /// concrete (0-10 m) -> metal grate (10-16) -> shallow water (16-22) -> concrete with
        /// a low vent you must crouch through (24-27) and a ramp up to a 1.5 m ledge (28-34).
        /// </summary>
        private static void BuildCorridor(Material concrete, Material metal, Material water)
        {
            Transform level = new GameObject("Level").transform;

            Block("Floor_Concrete_A", level, new Vector3(0, -0.05f, 4.5f), new Vector3(3.2f, 0.1f, 11f), concrete, "Concrete");
            Block("Floor_Metal", level, new Vector3(0, -0.05f, 13f), new Vector3(3.2f, 0.1f, 6f), metal, "Metal");
            Block("Floor_Water", level, new Vector3(0, -0.05f, 19f), new Vector3(3.2f, 0.1f, 6f), water, "Water");
            Block("Floor_Concrete_B", level, new Vector3(0, -0.05f, 28f), new Vector3(3.2f, 0.1f, 12f), concrete, "Concrete");

            Block("Wall_Left", level, new Vector3(-1.55f, 1.5f, 16.5f), new Vector3(0.1f, 3f, 35f), concrete);
            Block("Wall_Right", level, new Vector3(1.55f, 1.5f, 16.5f), new Vector3(0.1f, 3f, 35f), concrete);
            Block("Wall_Start", level, new Vector3(0, 1.5f, -1.05f), new Vector3(3.2f, 3f, 0.1f), concrete);
            Block("Wall_End", level, new Vector3(0, 1.5f, 34.05f), new Vector3(3.2f, 3f, 0.1f), concrete);
            Block("Ceiling", level, new Vector3(0, 3.05f, 16.5f), new Vector3(3.2f, 0.1f, 35.2f), concrete);

            // Vent: ceiling drops to 1.2 m, so the player must crouch (crouch height 1.0 m).
            Block("Vent_LowCeiling", level, new Vector3(0, 2.1f, 25.5f), new Vector3(3f, 1.8f, 3f), metal, "Metal");

            // Ramp (26.6°) up to a 1.5 m ledge on the left half; drop off the right edge to test landing.
            Block("Ramp", level, new Vector3(-0.75f, 0.75f, 29.5f), new Vector3(1.5f, 0.1f, 3.354f), concrete, "Concrete",
                Quaternion.Euler(-26.57f, 0f, 0f));
            Block("Ledge", level, new Vector3(-0.75f, 0.75f, 32.5f), new Vector3(1.5f, 1.5f, 3f), concrete, "Concrete");

            // Sparse practical lights: islands of light between dark stretches.
            PointLight("Light_Warm", level, new Vector3(0, 2.7f, 5f), new Color(1f, 0.75f, 0.5f), 4f, 8f);
            PointLight("Light_Sickly", level, new Vector3(0, 2.7f, 19f), new Color(0.55f, 1f, 0.6f), 3f, 8f);
            PointLight("Light_Ledge", level, new Vector3(-0.75f, 2.7f, 32.5f), new Color(1f, 0.6f, 0.5f), 3.5f, 7f);
        }

        private static GameObject Block(string name, Transform parent, Vector3 position, Vector3 size,
            Material material, string tag = null, Quaternion? rotation = null)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = rotation ?? Quaternion.identity;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            if (tag != null) go.tag = tag;
            go.isStatic = true;
            return go;
        }

        private static void PointLight(string name, Transform parent, Vector3 position, Color color, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
            light.lightmapBakeType = LightmapBakeType.Realtime;
        }

        private static GameObject CreateBatteryPrefab(Material material)
        {
            string path = PrefabsDir + "/BatteryPickup.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;

            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "BatteryPickup";
            go.transform.localScale = new Vector3(0.08f, 0.15f, 0.08f);
            go.GetComponent<MeshRenderer>().sharedMaterial = material;

            var box = go.GetComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(6f, 3f, 6f); // ~0.5 m pickup zone in world space
            go.AddComponent<BatteryPickup>();

            // Faint glow so it can be spotted in the dark.
            var glow = new GameObject("Glow");
            glow.transform.SetParent(go.transform, false);
            var light = glow.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(0.5f, 1f, 0.5f);
            light.intensity = 0.4f;
            light.range = 0.8f;
            light.shadows = LightShadows.None;
            light.lightmapBakeType = LightmapBakeType.Realtime;

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static void PlaceBattery(GameObject prefab, Vector3 position)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.transform.position = position;
        }

        // ============================================================================
        // Player
        // ============================================================================

        private static void BuildPlayer(HorrorPlayerSettings ps, FlashlightSettings fs, FootstepLibrary library,
            int playerLayer, int groundMask)
        {
            // Root
            var player = new GameObject("Player");
            player.tag = "Player";
            player.transform.position = new Vector3(0f, 0f, 0.5f);

            var controller = player.AddComponent<CharacterController>();
            controller.height = ps.standingHeight;
            controller.radius = 0.35f;
            controller.center = new Vector3(0f, ps.standingHeight * 0.5f, 0f);
            controller.stepOffset = 0.3f;
            controller.skinWidth = 0.05f;
            controller.slopeLimit = 45f;

            var input = player.AddComponent<PlayerInputHandler>();
            var stamina = player.AddComponent<PlayerStamina>();
            var motor = player.AddComponent<PlayerMotor>();
            var look = player.AddComponent<PlayerLook>();
            var stepSource = player.AddComponent<AudioSource>();
            stepSource.playOnAwake = false;
            stepSource.spatialBlend = 0f;
            var footsteps = player.AddComponent<PlayerFootsteps>();

            // Camera rig
            Transform cameraRoot = Child("CameraRoot", player.transform, new Vector3(0f, ps.standingEyeHeight, 0f));
            Transform cameraTf = Child("PlayerCamera", cameraRoot, Vector3.zero);
            cameraTf.gameObject.tag = "MainCamera";
            var cam = cameraTf.gameObject.AddComponent<Camera>();
            cam.fieldOfView = 70f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 100f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cameraTf.gameObject.AddComponent<AudioListener>();
            var cameraData = cam.GetUniversalAdditionalCameraData();
            cameraData.renderPostProcessing = true;
            cameraData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            var headBob = cameraTf.gameObject.AddComponent<HeadBob>();

            // Flashlight
            Transform flashTf = Child("Flashlight", cameraTf, new Vector3(0.25f, -0.2f, 0.3f));
            var spot = flashTf.gameObject.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.shadows = LightShadows.Soft;
            spot.lightmapBakeType = LightmapBakeType.Realtime;
            spot.range = fs.range;
            spot.spotAngle = fs.outerSpotAngle;
            spot.innerSpotAngle = Mathf.Min(fs.innerSpotAngle, fs.outerSpotAngle);
            spot.color = fs.color;
            spot.intensity = fs.intensity;
            var flashAudio = flashTf.gameObject.AddComponent<AudioSource>();
            flashAudio.playOnAwake = false;
            flashAudio.spatialBlend = 0f;
            var flashlight = flashTf.gameObject.AddComponent<Flashlight>();

            // Breathing on its own child so it has its own AudioSource.
            Transform breathTf = Child("Audio_Breathing", player.transform, Vector3.zero);
            breathTf.gameObject.AddComponent<AudioSource>();
            var breathing = breathTf.gameObject.AddComponent<PlayerBreathing>();

            SetLayerRecursively(player, playerLayer);

            // HUD lives inside the player prefab so its UnityEvent links survive in the prefab.
            BuildHud(player.transform, out MeterBarUI staminaBar, out MeterBarUI batteryBar);

            // Wire references
            SetRef(stamina, "settings", ps);

            SetRef(motor, "settings", ps);
            SetRef(motor, "cameraRoot", cameraRoot);
            SetInt(motor, "groundMask", groundMask);

            SetRef(look, "settings", ps);
            SetRef(look, "input", input);
            SetRef(look, "yawTarget", player.transform);
            SetRef(look, "pitchTarget", cameraRoot);

            SetRef(footsteps, "settings", ps);
            SetRef(footsteps, "library", library);
            SetRef(footsteps, "motor", motor);
            SetInt(footsteps, "groundMask", groundMask);

            SetRef(headBob, "settings", ps);
            SetRef(headBob, "motor", motor);

            SetRef(flashlight, "settings", fs);
            SetRef(flashlight, "input", input);
            SetRef(flashlight, "audioSource", flashAudio);

            SetRef(breathing, "settings", ps);
            SetRef(breathing, "stamina", stamina);
            AudioClip[] breathClips = LoadClips(BreathingAudioDir);
            if (breathClips.Length > 0) SetRef(breathing, "breathingLoop", breathClips[0]);

            AssignFlashlightClips(fs);

            // UnityEvents -> HUD bars
            AddFloatListener(stamina, "onStaminaChanged", staminaBar.SetValue);
            AddFloatListener(flashlight, "onBatteryChanged", batteryBar.SetValue);

            PrefabUtility.SaveAsPrefabAssetAndConnect(player, PrefabsDir + "/Player.prefab", InteractionMode.AutomatedAction);
        }

        /// <summary>Fills empty flashlight clip slots from Audio/Player/Flashlight by file name.</summary>
        private static void AssignFlashlightClips(FlashlightSettings fs)
        {
            // Most specific names first, so "on" doesn't grab e.g. "battery_dead_tone".
            if (fs.emptyClickClip == null) fs.emptyClickClip = FindClip(FlashlightAudioDir, "empty");
            if (fs.batteryDeadClip == null) fs.batteryDeadClip = FindClip(FlashlightAudioDir, "dead");
            if (fs.toggleOffClip == null) fs.toggleOffClip = FindClip(FlashlightAudioDir, "off");
            if (fs.toggleOnClip == null)
                fs.toggleOnClip = LoadClips(FlashlightAudioDir).FirstOrDefault(c =>
                    c.name.ToLowerInvariant().Contains("on") &&
                    c != fs.emptyClickClip && c != fs.batteryDeadClip && c != fs.toggleOffClip);
            EditorUtility.SetDirty(fs);
        }

        private static void BuildHud(Transform parent, out MeterBarUI staminaBar, out MeterBarUI batteryBar)
        {
            var canvasGo = new GameObject("HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(parent, false);
            canvasGo.layer = LayerMask.NameToLayer("UI");

            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            staminaBar = MakeBar(canvasGo.transform, "StaminaBar", new Vector2(0.5f, 0f), new Vector2(0f, 50f),
                new Vector2(280f, 10f), new Color(0.85f, 0.85f, 0.85f, 0.9f), hideWhenFull: false);
            batteryBar = MakeBar(canvasGo.transform, "BatteryBar", new Vector2(0f, 0f), new Vector2(170f, 40f),
                new Vector2(220f, 10f), new Color(1f, 0.85f, 0.4f, 0.9f), hideWhenFull: false);
        }

        private static MeterBarUI MakeBar(Transform parent, string name, Vector2 anchor, Vector2 position,
            Vector2 size, Color fillColor, bool hideWhenFull)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup));
            go.layer = parent.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;

            Sprite sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

            UIImage("Background", rt, new Color(0f, 0f, 0f, 0.5f), null);
            Image fill = UIImage("Fill", rt, fillColor, sprite);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            fill.fillAmount = 1f;

            var meter = go.AddComponent<MeterBarUI>();
            SetRef(meter, "fill", fill);
            SetBool(meter, "hideWhenFull", hideWhenFull);
            return meter;
        }

        private static Image UIImage(string name, Transform parent, Color color, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.layer = parent.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        // ============================================================================
        // Helpers
        // ============================================================================

        private static Transform Child(string name, Transform parent, Vector3 localPosition)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            return go.transform;
        }

        private static void SetLayerRecursively(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform) SetLayerRecursively(child.gameObject, layer);
        }

        private static void SetRef(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(field);
            if (p == null) { Debug.LogWarning($"[Phase 1] {target.GetType().Name}.{field} not found."); return; }
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetInt(Object target, string field, int value)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(field);
            if (p == null) { Debug.LogWarning($"[Phase 1] {target.GetType().Name}.{field} not found."); return; }
            p.intValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetBool(Object target, string field, bool value)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(field);
            if (p == null) { Debug.LogWarning($"[Phase 1] {target.GetType().Name}.{field} not found."); return; }
            p.boolValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetBoolIfExists(SerializedObject so, string field, bool value)
        {
            SerializedProperty p = so.FindProperty(field);
            if (p != null) p.boolValue = value;
        }

        /// <summary>Adds a persistent (Inspector-visible) listener to a private UnityEvent&lt;float&gt; field.</summary>
        private static void AddFloatListener(Object target, string field, UnityAction<float> call)
        {
            FieldInfo info = target.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance);
            if (info == null) { Debug.LogWarning($"[Phase 1] {target.GetType().Name}.{field} not found."); return; }

            var evt = info.GetValue(target) as UnityEvent<float>;
            if (evt == null)
            {
                evt = new UnityEvent<float>();
                info.SetValue(target, evt);
            }

            for (int i = evt.GetPersistentEventCount() - 1; i >= 0; i--)
                UnityEventTools.RemovePersistentListener(evt, i);

            UnityEventTools.AddPersistentListener(evt, call);
            EditorUtility.SetDirty(target);
        }
    }
}
