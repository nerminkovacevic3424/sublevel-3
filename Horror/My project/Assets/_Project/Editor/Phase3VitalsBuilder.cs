using System.IO;
using System.Linq;
using System.Reflection;
using HorrorGame.Combat;
using HorrorGame.Fear;
using HorrorGame.Feedback;
using HorrorGame.Healing;
using HorrorGame.Lighting;
using HorrorGame.Player;
using HorrorGame.Saving;
using HorrorGame.UI;
using HorrorGame.Weapons;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// One-click setup for Phase 3: menu Assets > Horror > Build Phase 3 Health and Fear
    /// (also under Horror and Tools > Horror). Run after Phases 1 and 2.
    /// Adds to the Player prefab: Health, medkits, fall damage, fear meter and effects,
    /// damage feedback, heartbeat, death handling, checkpoint state, the HUD bars, medkit
    /// counter, checkpoint notice and death screen. Generates placeholder sounds (heartbeat,
    /// whispers, hurt, medkit, death), a red screen-edge texture and two post-processing
    /// profiles. Adds a steam leak, medkits, checkpoints and a fear "presence" to the scene.
    /// Safe to re-run: settings assets and generated files you've changed are kept.
    /// </summary>
    public static class Phase3VitalsBuilder
    {
        private const string Root = "Assets/_Project";
        private const string SettingsDir = Root + "/Settings";
        private const string PrefabsDir = Root + "/Prefabs";
        private const string PickupsDir = PrefabsDir + "/Pickups";
        private const string TexturesDir = Root + "/Textures";
        private const string MaterialsDir = Root + "/Materials";
        private const string GeneratedAudioDir = Root + "/Audio/Player/Generated";
        private const string ScenePath = Root + "/Scenes/Phase1_Test.unity";
        private const string PlayerPrefabPath = PrefabsDir + "/Player.prefab";
        private const int SampleRate = 44100;

        [MenuItem("Horror/Build Phase 3 Health and Fear", priority = 2)]
        [MenuItem("Tools/Horror/Build Phase 3 Health and Fear", priority = 2)]
        [MenuItem("Assets/Horror/Build Phase 3 Health and Fear", priority = 2)]
        public static void Build()
        {
            if (!File.Exists(ScenePath) || !File.Exists(PlayerPrefabPath))
            {
                EditorUtility.DisplayDialog("Phase 3 builder", "Run 'Build Phase 1 Test Scene' and 'Build Phase 2 Weapons' first.", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            // Open the scene before loading assets (opening a scene unloads unused assets).
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            int playerLayer = LayerMask.NameToLayer("Player");
            if (playerLayer < 0)
            {
                EditorUtility.DisplayDialog("Phase 3 builder", "The 'Player' layer is missing. Run the Phase 1 builder first.", "OK");
                return;
            }
            int worldMask = ~((1 << playerLayer) | (1 << 2)); // everything except Player and Ignore Raycast

            foreach (string folder in new[] { SettingsDir, PickupsDir, TexturesDir, MaterialsDir, GeneratedAudioDir })
                EnsureFolder(folder);

            // --- Settings and generated content -------------------------------------
            var vitals = LoadOrCreate<VitalsSettings>(SettingsDir + "/VitalsSettings.asset");
            var fearSettings = LoadOrCreate<FearSettings>(SettingsDir + "/FearSettings.asset");

            AudioClip heartbeat = MakeWav("Heartbeat", 0.75f, HeartbeatSamples);
            AudioClip whispers = MakeWav("Whispers", 8f, WhisperSamples);
            AudioClip hurtA = MakeWav("Hurt_1", 0.35f, n => HurtSamples(n, 1));
            AudioClip hurtB = MakeWav("Hurt_2", 0.35f, n => HurtSamples(n, 2));
            AudioClip medkitClip = MakeWav("MedkitUse", 2f, MedkitSamples);
            AudioClip deathClip = MakeWav("Death", 3f, DeathSamples);

            if (vitals.heartbeatClip == null) vitals.heartbeatClip = heartbeat;
            if (vitals.hurtClips == null || vitals.hurtClips.Length == 0) vitals.hurtClips = new[] { hurtA, hurtB };
            if (vitals.medkitUseClip == null) vitals.medkitUseClip = medkitClip;
            if (vitals.deathClip == null) vitals.deathClip = deathClip;
            EditorUtility.SetDirty(vitals);

            Sprite edgeSprite = MakeEdgeSprite(TexturesDir + "/UI_DamageEdges.png");
            VolumeProfile fearProfile = FearProfile(SettingsDir + "/FearVolumeProfile.asset");
            VolumeProfile lowHealthProfile = LowHealthProfile(SettingsDir + "/LowHealthVolumeProfile.asset");

            Material white = LitMaterial("MedkitWhite", new Color(0.8f, 0.8f, 0.78f), 0f, 0.4f);
            Material red = LitMaterial("MedkitRed", new Color(0.6f, 0.04f, 0.03f), 0f, 0.4f);
            Material pipeMat = LitMaterial("SteamPipe", new Color(0.25f, 0.24f, 0.22f), 0.7f, 0.35f);
            Material shadowMat = UnlitMaterial("Presence", new Color(0.005f, 0.005f, 0.006f));

            // --- Player prefab --------------------------------------------------------
            if (!BuildPlayer(vitals, fearSettings, whispers, edgeSprite, fearProfile, lowHealthProfile, white, red, worldMask, playerLayer))
                return;

            // --- Scene ----------------------------------------------------------------
            EnsureEventSystem();
            GameObject medkitPrefab = MedkitPickupPrefab(white, red);
            BuildSceneContent(medkitPrefab, pipeMat, shadowMat);
            AddSceneToBuildSettings();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log("[Phase 3] Health and fear built. H = medkit. The steam leak on the metal floor hurts; the dark figure at the end raises fear.");
            EditorUtility.DisplayDialog("Phase 3 builder",
                "Done! Press Play.\n\n" +
                "H = use a medkit (takes 2 s; sprint or fire to cancel).\n" +
                "The steam leak on the right of the metal floor hurts you.\n" +
                "Darkness and the figure at the far end raise fear; lamps calm you.\n" +
                "Green triggers at z 10 and z 23 are checkpoints.\n\n" +
                "If you re-run the Phase 1 or Phase 2 builder later, run this one again afterwards.",
                "OK");
        }

        // ============================================================================
        // Player prefab
        // ============================================================================

        private static bool BuildPlayer(VitalsSettings vitals, FearSettings fearSettings, AudioClip whispers, Sprite edgeSprite,
            VolumeProfile fearProfile, VolumeProfile lowHealthProfile, Material white, Material red, int worldMask, int playerLayer)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                Transform cameraRoot = root.transform.Find("CameraRoot");
                Transform cameraTf = root.transform.Find("CameraRoot/PlayerCamera");
                Transform hud = root.transform.Find("HUD");
                var weapons = root.GetComponentInChildren<WeaponController>(true);
                if (cameraTf == null || hud == null || weapons == null)
                {
                    EditorUtility.DisplayDialog("Phase 3 builder",
                        "The Player prefab is missing its camera, HUD or weapons. Run the Phase 1 and Phase 2 builders first.", "OK");
                    return false;
                }

                var input = root.GetComponent<PlayerInputHandler>();
                var motor = root.GetComponent<PlayerMotor>();
                var look = root.GetComponent<PlayerLook>();
                var headBob = cameraTf.GetComponent<HeadBob>();
                var flashlight = root.GetComponentInChildren<Flashlight>(true);
                var ammo = root.GetComponent<AmmoInventory>();

                // Components on the root (kept if they exist, so Inspector tweaks survive).
                var health = GetOrAdd<Health>(root);
                var fall = GetOrAdd<FallDamage>(root);
                var medkits = GetOrAdd<PlayerMedkits>(root);
                var death = GetOrAdd<PlayerDeath>(root);
                var fear = GetOrAdd<PlayerFear>(root);
                var fearFx = GetOrAdd<FearEffects>(root);
                var damageFx = GetOrAdd<DamageFeedback>(root);
                var heart = GetOrAdd<HeartbeatAudio>(root);
                var checkpointState = GetOrAdd<PlayerCheckpointState>(root);

                // Audio sources, one per job so stopping one never cuts another.
                AudioSource vitalsAudio = ChildAudio(root.transform, "Audio_Vitals", false);
                AudioSource heartAudio = ChildAudio(root.transform, "Audio_Heartbeat", false);
                AudioSource whisperAudio = ChildAudio(root.transform, "Audio_Whispers", true);
                AudioSource medkitAudio = ChildAudio(root.transform, "Audio_Medkit", false);
                whisperAudio.clip = whispers;

                // Volumes. They must be on the Default layer: the camera's volume mask ignores the Player layer.
                Volume fearVolume = ChildVolume(root.transform, "Volume_Fear", fearProfile, 10f);
                Volume lowVolume = ChildVolume(root.transform, "Volume_LowHealth", lowHealthProfile, 11f);

                // Medkit view model (under the camera, not the weapon holder, which lowers while healing).
                Transform medkitModel = BuildMedkitViewModel(cameraTf, white, red, playerLayer);

                // --- Wiring
                SetRef(fall, "settings", vitals); SetRef(fall, "motor", motor); SetRef(fall, "health", health);

                SetRef(medkits, "settings", vitals); SetRef(medkits, "input", input); SetRef(medkits, "motor", motor);
                SetRef(medkits, "health", health); SetRef(medkits, "weapons", weapons);
                SetRef(medkits, "audioSource", medkitAudio); SetRef(medkits, "medkitModel", medkitModel);

                SetRef(death, "settings", vitals); SetRef(death, "health", health); SetRef(death, "input", input);
                SetRef(death, "motor", motor); SetRef(death, "look", look); SetRef(death, "headBob", headBob);
                SetRef(death, "weapons", weapons); SetRef(death, "medkits", medkits);
                SetRef(death, "cameraRoot", cameraRoot); SetRef(death, "audioSource", vitalsAudio);

                SetRef(fear, "settings", fearSettings); SetRef(fear, "health", health);
                SetRef(fear, "flashlight", flashlight); SetRef(fear, "head", cameraTf);
                SetInt(fear, "occlusionMask", worldMask);

                SetRef(fearFx, "settings", fearSettings); SetRef(fearFx, "fear", fear); SetRef(fearFx, "look", look);
                SetRef(fearFx, "fearVolume", fearVolume); SetRef(fearFx, "whisperSource", whisperAudio);

                SetRef(heart, "settings", vitals); SetRef(heart, "health", health);
                SetRef(heart, "fear", fear); SetRef(heart, "audioSource", heartAudio);

                SetRef(checkpointState, "characterController", root.GetComponent<CharacterController>());
                SetRef(checkpointState, "look", look); SetRef(checkpointState, "health", health);
                SetRef(checkpointState, "medkits", medkits); SetRef(checkpointState, "flashlight", flashlight);
                SetRef(checkpointState, "ammo", ammo); SetRef(checkpointState, "weapons", weapons);

                // --- HUD
                BuildHud(hud, vitals, health, fear, medkits, death, damageFx, look, heart, lowVolume, vitalsAudio, edgeSprite);

                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
                return true;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static Transform BuildMedkitViewModel(Transform cameraTf, Material white, Material red, int layer)
        {
            Transform old = cameraTf.Find("MedkitModel");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var model = new GameObject("MedkitModel").transform;
            model.SetParent(cameraTf, false);
            model.localPosition = new Vector3(-0.1f, -0.16f, 0.36f);
            model.localRotation = Quaternion.Euler(-15f, 18f, -5f);
            ViewPart(model, new Vector3(0f, 0f, 0f), new Vector3(0.18f, 0.12f, 0.05f), white);
            ViewPart(model, new Vector3(0f, 0f, -0.027f), new Vector3(0.11f, 0.03f, 0.005f), red);
            ViewPart(model, new Vector3(0f, 0f, -0.027f), new Vector3(0.03f, 0.08f, 0.005f), red);
            SetLayerRecursively(model.gameObject, layer);
            return model;
        }

        private static void ViewPart(Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static AudioSource ChildAudio(Transform parent, string name, bool loop)
        {
            Transform t = parent.Find(name);
            if (t == null)
            {
                t = new GameObject(name).transform;
                t.SetParent(parent, false);
                t.gameObject.layer = parent.gameObject.layer;
            }
            var source = GetOrAdd<AudioSource>(t.gameObject);
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.loop = loop;
            return source;
        }

        private static Volume ChildVolume(Transform parent, string name, VolumeProfile profile, float priority)
        {
            Transform t = parent.Find(name);
            if (t == null)
            {
                t = new GameObject(name).transform;
                t.SetParent(parent, false);
            }
            t.gameObject.layer = 0;
            var volume = GetOrAdd<Volume>(t.gameObject);
            volume.isGlobal = true;
            volume.priority = priority;
            volume.weight = 0f;
            volume.sharedProfile = profile;
            return volume;
        }

        // ============================================================================
        // HUD
        // ============================================================================

        private static void BuildHud(Transform hud, VitalsSettings vitals, Health health, PlayerFear fear, PlayerMedkits medkits,
            PlayerDeath death, DamageFeedback damageFx, PlayerLook look, HeartbeatAudio heart, Volume lowVolume,
            AudioSource vitalsAudio, Sprite edgeSprite)
        {
            if (hud.GetComponent<GraphicRaycaster>() == null) hud.gameObject.AddComponent<GraphicRaycaster>();

            foreach (string n in new[] { "DamageEdges", "HealthBar", "FearBar", "MedkitPanel", "MedkitProgress", "CheckpointNotice", "DeathScreen" })
            {
                Transform existing = hud.Find(n);
                if (existing != null) Object.DestroyImmediate(existing.gameObject);
            }

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Sprite uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            int layer = hud.gameObject.layer;

            // Red screen edges (behind everything else).
            Image edges = UiImage("DamageEdges", hud, new Color(0.6f, 0.02f, 0.02f, 0f), edgeSprite);
            Stretch(edges.rectTransform);
            edges.transform.SetAsFirstSibling();

            SetRef(damageFx, "settings", vitals); SetRef(damageFx, "health", health); SetRef(damageFx, "look", look);
            SetRef(damageFx, "fear", fear); SetRef(damageFx, "heartbeat", heart); SetRef(damageFx, "edgeImage", edges);
            SetRef(damageFx, "lowHealthVolume", lowVolume); SetRef(damageFx, "audioSource", vitalsAudio);

            // Health and fear bars, stacked above the battery bar (bottom left).
            MeterBarUI healthBar = Bar(hud, "HealthBar", "HEALTH", new Vector2(170f, 85f), new Vector2(220f, 12f),
                new Color(0.7f, 0.1f, 0.08f, 0.95f), font, uiSprite);
            MeterBarUI fearBar = Bar(hud, "FearBar", "FEAR", new Vector2(170f, 130f), new Vector2(220f, 8f),
                new Color(0.5f, 0.35f, 0.65f, 0.9f), font, uiSprite);
            AddFloatListener(health, "onHealthChanged", healthBar.SetValue);
            AddFloatListener(fear, "onFearChanged", fearBar.SetValue);

            // Medkit count (bottom left, above the bars) and use progress (centre, below the dot).
            var panel = new GameObject("MedkitPanel", typeof(RectTransform));
            panel.layer = layer;
            var prt = (RectTransform)panel.transform;
            prt.SetParent(hud, false);
            prt.anchorMin = prt.anchorMax = Vector2.zero;
            prt.pivot = Vector2.zero;
            prt.anchoredPosition = new Vector2(60f, 165f);
            prt.sizeDelta = new Vector2(320f, 24f);
            Text count = UiText("Count", prt, font, 16, TextAnchor.LowerLeft, new Color(0.7f, 0.7f, 0.65f, 0.9f));
            Stretch(count.rectTransform);

            var progress = new GameObject("MedkitProgress", typeof(RectTransform), typeof(CanvasGroup));
            progress.layer = layer;
            var grt = (RectTransform)progress.transform;
            grt.SetParent(hud, false);
            grt.anchorMin = grt.anchorMax = new Vector2(0.5f, 0.5f);
            grt.anchoredPosition = new Vector2(0f, -70f);
            grt.sizeDelta = new Vector2(180f, 6f);
            Stretch(UiImage("Background", grt, new Color(0f, 0f, 0f, 0.5f), null).rectTransform);
            Image fill = UiImage("Fill", grt, new Color(0.85f, 0.85f, 0.8f, 0.9f), uiSprite);
            Stretch(fill.rectTransform);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            fill.fillAmount = 0f;
            progress.GetComponent<CanvasGroup>().alpha = 0f;

            var medkitHud = panel.AddComponent<MedkitHUD>();
            SetRef(medkitHud, "medkits", medkits);
            SetRef(medkitHud, "countText", count);
            SetRef(medkitHud, "progressFill", fill);
            SetRef(medkitHud, "progressGroup", progress.GetComponent<CanvasGroup>());

            // "Checkpoint reached" (top centre).
            var notice = new GameObject("CheckpointNotice", typeof(RectTransform), typeof(CanvasGroup));
            notice.layer = layer;
            var nrt = (RectTransform)notice.transform;
            nrt.SetParent(hud, false);
            nrt.anchorMin = nrt.anchorMax = new Vector2(0.5f, 1f);
            nrt.pivot = new Vector2(0.5f, 1f);
            nrt.anchoredPosition = new Vector2(0f, -80f);
            nrt.sizeDelta = new Vector2(600f, 40f);
            Text noticeText = UiText("Label", nrt, font, 22, TextAnchor.MiddleCenter, new Color(0.75f, 0.75f, 0.7f, 1f));
            Stretch(noticeText.rectTransform);
            var noticeUi = notice.AddComponent<CheckpointNoticeUI>();
            SetRef(noticeUi, "label", noticeText);

            BuildDeathScreen(hud, vitals, death, font);
        }

        private static void BuildDeathScreen(Transform hud, VitalsSettings vitals, PlayerDeath death, Font font)
        {
            int layer = hud.gameObject.layer;
            var screen = new GameObject("DeathScreen", typeof(RectTransform), typeof(CanvasGroup));
            screen.layer = layer;
            var srt = (RectTransform)screen.transform;
            srt.SetParent(hud, false);
            Stretch(srt);
            screen.transform.SetAsLastSibling();

            var blackoutGo = new GameObject("Blackout", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            blackoutGo.layer = layer;
            var brt = (RectTransform)blackoutGo.transform;
            brt.SetParent(srt, false);
            Stretch(brt);
            blackoutGo.GetComponent<Image>().color = Color.black;

            var content = new GameObject("Content", typeof(RectTransform), typeof(CanvasGroup));
            content.layer = layer;
            var crt = (RectTransform)content.transform;
            crt.SetParent(srt, false);
            Stretch(crt);

            Text title = UiText("Title", crt, font, 64, TextAnchor.MiddleCenter, new Color(0.55f, 0.05f, 0.04f, 1f));
            title.text = "YOU DIED";
            title.rectTransform.anchorMin = title.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            title.rectTransform.anchoredPosition = new Vector2(0f, 70f);
            title.rectTransform.sizeDelta = new Vector2(800f, 100f);

            var buttonGo = new GameObject("LoadCheckpoint", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonGo.layer = layer;
            var btr = (RectTransform)buttonGo.transform;
            btr.SetParent(crt, false);
            btr.anchorMin = btr.anchorMax = new Vector2(0.5f, 0.5f);
            btr.anchoredPosition = new Vector2(0f, -40f);
            btr.sizeDelta = new Vector2(380f, 56f);
            var buttonImage = buttonGo.GetComponent<Image>();
            buttonImage.color = Color.white;
            var button = buttonGo.GetComponent<Button>();
            button.targetGraphic = buttonImage;
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(0.13f, 0.13f, 0.13f, 0.95f);
            colors.highlightedColor = new Color(0.35f, 0.06f, 0.05f, 1f);
            colors.selectedColor = new Color(0.35f, 0.06f, 0.05f, 1f);
            colors.pressedColor = new Color(0.5f, 0.08f, 0.06f, 1f);
            button.colors = colors;

            Text label = UiText("Label", btr, font, 24, TextAnchor.MiddleCenter, new Color(0.85f, 0.85f, 0.8f, 1f));
            Stretch(label.rectTransform);
            label.text = "Load last checkpoint";

            var ui = screen.AddComponent<DeathScreenUI>();
            SetRef(ui, "playerDeath", death);
            SetRef(ui, "settings", vitals);
            SetRef(ui, "blackout", blackoutGo.GetComponent<CanvasGroup>());
            SetRef(ui, "content", content.GetComponent<CanvasGroup>());
            SetRef(ui, "loadCheckpointButton", button);

            // Hidden in the prefab; DeathScreenUI controls it at runtime.
            screen.GetComponent<CanvasGroup>().alpha = 0f;
            screen.GetComponent<CanvasGroup>().blocksRaycasts = false;
        }

        private static MeterBarUI Bar(Transform hud, string name, string labelText, Vector2 position, Vector2 size,
            Color fillColor, Font font, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup));
            go.layer = hud.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(hud, false);
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;

            Stretch(UiImage("Background", rt, new Color(0f, 0f, 0f, 0.5f), null).rectTransform);
            Image fill = UiImage("Fill", rt, fillColor, sprite);
            Stretch(fill.rectTransform);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            fill.fillAmount = 1f;

            Text label = UiText("Label", rt, font, 14, TextAnchor.LowerLeft, new Color(0.7f, 0.7f, 0.65f, 0.9f));
            label.text = labelText;
            var lrt = label.rectTransform;
            lrt.anchorMin = new Vector2(0f, 1f);
            lrt.anchorMax = new Vector2(1f, 1f);
            lrt.pivot = new Vector2(0.5f, 0f);
            lrt.anchoredPosition = new Vector2(0f, 4f);
            lrt.sizeDelta = new Vector2(0f, 20f);

            var meter = go.AddComponent<MeterBarUI>();
            var so = new SerializedObject(meter);
            so.FindProperty("fill").objectReferenceValue = fill;
            so.FindProperty("hideWhenFull").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            return meter;
        }

        private static Image UiImage(string name, Transform parent, Color color, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = color;
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        private static Text UiText(string name, Transform parent, Font font, int size, TextAnchor alignment, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.color = color;
            text.raycastTarget = false;
            return text;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        // ============================================================================
        // Scene content
        // ============================================================================

        private static void BuildSceneContent(GameObject medkitPrefab, Material pipeMat, Material shadowMat)
        {
            GameObject existing = GameObject.Find("Phase3_Content");
            if (existing != null) Object.DestroyImmediate(existing);
            Transform root = new GameObject("Phase3_Content").transform;

            // Checkpoints across the corridor (respawn facing down the corridor, +Z).
            CheckpointTrigger(root, "Checkpoint_MetalFloor", "cp_metal", new Vector3(0f, 0f, 10.3f));
            CheckpointTrigger(root, "Checkpoint_BeforeVent", "cp_vent", new Vector3(0f, 0f, 23f));

            // Medkits.
            Place(medkitPrefab, root, new Vector3(0.95f, 0.02f, 7.2f));
            Place(medkitPrefab, root, new Vector3(-1.1f, 0.02f, 13.4f));
            Place(medkitPrefab, root, new Vector3(-0.75f, 1.52f, 32.8f));

            SteamLeak(root, new Vector3(1.15f, 0f, 12.5f), pipeMat);
            Presence(root, new Vector3(0.9f, 0f, 33.4f), shadowMat);
        }

        private static void CheckpointTrigger(Transform parent, string name, string id, Vector3 position)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0f, 1.25f, 0f);
            box.size = new Vector3(3f, 2.5f, 0.6f);
            var cp = go.AddComponent<Checkpoint>();
            var so = new SerializedObject(cp);
            so.FindProperty("checkpointId").stringValue = id;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SteamLeak(Transform parent, Vector3 position, Material pipeMat)
        {
            var go = new GameObject("SteamLeak (hurts)");
            go.transform.SetParent(parent, false);
            go.transform.position = position;

            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0f, 1f, 0f);
            box.size = new Vector3(0.75f, 2f, 1.1f);
            var zone = go.AddComponent<DamageZone>();
            var so = new SerializedObject(zone);
            so.FindProperty("damagePerTick").floatValue = 8f;
            so.FindProperty("tickInterval").floatValue = 0.5f;
            so.ApplyModifiedPropertiesWithoutUndo();

            // Broken pipe along the wall.
            GameObject pipe = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pipe.name = "Pipe";
            Object.DestroyImmediate(pipe.GetComponent<Collider>());
            pipe.transform.SetParent(go.transform, false);
            pipe.transform.localPosition = new Vector3(0.25f, 1.4f, 0f);
            pipe.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            pipe.transform.localScale = new Vector3(0.14f, 1.2f, 0.14f);
            pipe.GetComponent<MeshRenderer>().sharedMaterial = pipeMat;

            // Steam jet towards the corridor.
            var steamGo = new GameObject("Steam");
            steamGo.transform.SetParent(go.transform, false);
            steamGo.transform.localPosition = new Vector3(0.18f, 1.4f, 0f);
            steamGo.transform.localRotation = Quaternion.Euler(10f, -90f, 0f); // emit along -X, slightly down
            var ps = steamGo.AddComponent<ParticleSystem>();
            ConfigureSteam(ps, AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/FX_Alpha.mat"));

            // Dim warning light: makes the hazard readable in the dark.
            var lightGo = new GameObject("WarningLight");
            lightGo.transform.SetParent(go.transform, false);
            lightGo.transform.localPosition = new Vector3(0.2f, 2.1f, 0f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.45f, 0.15f);
            light.intensity = 1.2f;
            light.range = 3f;
            light.shadows = LightShadows.None;
        }

        private static void ConfigureSteam(ParticleSystem ps, Material material)
        {
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.duration = 2f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.8f, 0.8f, 0.8f, 0.35f), new Color(0.6f, 0.6f, 0.6f, 0.25f));
            main.gravityModifier = -0.05f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 120;

            var emission = ps.emission;
            emission.rateOverTime = 45f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 18f;
            shape.radius = 0.03f;

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.5f, 1f, 2.5f));

            var color = ps.colorOverLifetime;
            color.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
            color.color = fade;

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            if (material != null) renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private static void Presence(Transform parent, Vector3 position, Material material)
        {
            var go = new GameObject("Presence (fear source)");
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Figure";
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.transform.SetParent(go.transform, false);
            body.transform.localPosition = new Vector3(0f, 1f, 0f);
            body.transform.localScale = new Vector3(0.42f, 1f, 0.3f);
            body.GetComponent<MeshRenderer>().sharedMaterial = material;

            var source = go.AddComponent<FearSource>();
            var so = new SerializedObject(source);
            so.FindProperty("radius").floatValue = 7f;
            so.FindProperty("fearPerSecond").floatValue = 15f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject MedkitPickupPrefab(Material white, Material red)
        {
            string path = PickupsDir + "/Medkit.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;

            var go = new GameObject("Medkit");
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0f, 0.2f, 0f);
            box.size = new Vector3(0.6f, 0.5f, 0.6f);
            go.AddComponent<MedkitPickup>();

            WorldPart(go.transform, new Vector3(0f, 0.06f, 0f), new Vector3(0.3f, 0.12f, 0.2f), white);
            WorldPart(go.transform, new Vector3(0f, 0.122f, 0f), new Vector3(0.18f, 0.005f, 0.05f), red);
            WorldPart(go.transform, new Vector3(0f, 0.122f, 0f), new Vector3(0.05f, 0.005f, 0.14f), red);

            var glow = new GameObject("Glow");
            glow.transform.SetParent(go.transform, false);
            glow.transform.localPosition = new Vector3(0f, 0.3f, 0f);
            var light = glow.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.75f, 0.7f);
            light.intensity = 0.6f;
            light.range = 0.9f;
            light.shadows = LightShadows.None;

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static void WorldPart(Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static void Place(GameObject prefab, Transform parent, Vector3 position)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.transform.position = position;
        }

        /// <summary>The death screen button needs an EventSystem that uses the new Input System.</summary>
        private static void EnsureEventSystem()
        {
            var eventSystem = Object.FindAnyObjectByType<EventSystem>();
            if (eventSystem == null)
            {
                var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                go.transform.SetAsLastSibling();
                return;
            }
            var oldModule = eventSystem.GetComponent<StandaloneInputModule>();
            if (oldModule != null) Object.DestroyImmediate(oldModule);
            if (eventSystem.GetComponent<InputSystemUIInputModule>() == null)
                eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
        }

        /// <summary>Loading a checkpoint reloads the scene by name, which only works for scenes in Build Settings.</summary>
        private static void AddSceneToBuildSettings()
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.Any(s => s.path == ScenePath)) return;
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        // ============================================================================
        // Assets: settings, materials, post-processing, texture
        // ============================================================================

        private static VolumeProfile FearProfile(string path)
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile != null) return profile;
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);

            var lens = AddOverride<LensDistortion>(profile);
            lens.intensity.Override(-0.4f);
            lens.scale.Override(1.05f);
            var chroma = AddOverride<ChromaticAberration>(profile);
            chroma.intensity.Override(0.8f);
            var vignette = AddOverride<Vignette>(profile);
            vignette.color.Override(Color.black);
            vignette.intensity.Override(0.5f);
            vignette.smoothness.Override(0.8f);
            var adjust = AddOverride<ColorAdjustments>(profile);
            adjust.saturation.Override(-25f);
            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static VolumeProfile LowHealthProfile(string path)
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile != null) return profile;
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);

            var adjust = AddOverride<ColorAdjustments>(profile);
            adjust.saturation.Override(-75f);
            adjust.contrast.Override(15f);
            var vignette = AddOverride<Vignette>(profile);
            vignette.color.Override(new Color(0.25f, 0f, 0f));
            vignette.intensity.Override(0.4f);
            vignette.smoothness.Override(0.7f);
            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static T AddOverride<T>(VolumeProfile profile) where T : VolumeComponent
        {
            T component = profile.Add<T>(false);
            component.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(component, profile);
            return component;
        }

        private static Sprite MakeEdgeSprite(string path)
        {
            if (!File.Exists(path))
            {
                const int size = 256;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                var pixels = new Color[size * size];
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f);
                    float angle = Mathf.Atan2(p.y, p.x);
                    float noise = Mathf.PerlinNoise(Mathf.Cos(angle) * 2.5f + 5f, Mathf.Sin(angle) * 2.5f + 5f) - 0.5f;
                    float d = p.magnitude + noise * 0.25f;
                    float a = Mathf.Clamp01((d - 0.6f) / 0.65f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a * a * (3f - 2f * a));
                }
                texture.SetPixels(pixels);
                texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path);

                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Material LitMaterial(string name, Color color, float metallic, float smoothness)
        {
            string path = MaterialsDir + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static Material UnlitMaterial(string name, Color color)
        {
            string path = MaterialsDir + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            material.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        // ============================================================================
        // Generated placeholder audio (16-bit mono WAV). Replace with real sounds any time:
        // drag your clip into the matching slot on Settings/VitalsSettings.
        // ============================================================================

        private static AudioClip MakeWav(string name, float seconds, System.Func<int, float[]> generate)
        {
            string path = GeneratedAudioDir + "/" + name + ".wav";
            if (!File.Exists(path))
            {
                float[] samples = generate(Mathf.CeilToInt(seconds * SampleRate));
                Normalize(samples, 0.9f);
                WriteWav(path, samples);
                AssetDatabase.ImportAsset(path);
            }
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        private static void WriteWav(string path, float[] samples)
        {
            using (var stream = new FileStream(path, FileMode.Create))
            using (var writer = new BinaryWriter(stream))
            {
                int dataBytes = samples.Length * 2;
                writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
                writer.Write(36 + dataBytes);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
                writer.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
                writer.Write(16);              // fmt chunk size
                writer.Write((short)1);        // PCM
                writer.Write((short)1);        // mono
                writer.Write(SampleRate);
                writer.Write(SampleRate * 2);  // byte rate
                writer.Write((short)2);        // block align
                writer.Write((short)16);       // bits per sample
                writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
                writer.Write(dataBytes);
                foreach (float s in samples)
                    writer.Write((short)Mathf.Clamp(Mathf.RoundToInt(s * 32767f), -32768, 32767));
            }
        }

        private static void Normalize(float[] samples, float peak)
        {
            float max = 0f;
            foreach (float s in samples) max = Mathf.Max(max, Mathf.Abs(s));
            if (max < 1e-5f) return;
            float gain = peak / max;
            for (int i = 0; i < samples.Length; i++) samples[i] *= gain;
        }

        /// <summary>Low "lub-dub": two pitched-down sine thumps with a soft attack.</summary>
        private static float[] HeartbeatSamples(int n)
        {
            var s = new float[n];
            Thump(s, 0f, 1f, 58f, 0.05f);
            Thump(s, 0.24f, 0.7f, 50f, 0.045f);
            return s;
        }

        private static void Thump(float[] s, float start, float amp, float freq, float decay)
        {
            var rng = new System.Random(Mathf.RoundToInt(freq * 100));
            int first = Mathf.RoundToInt(start * SampleRate);
            int length = Mathf.RoundToInt(0.25f * SampleRate);
            float phase = 0f, noise = 0f;
            for (int i = 0; i < length && first + i < s.Length; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Exp(-t / decay) * (1f - Mathf.Exp(-t / 0.004f));
                phase += 2f * Mathf.PI * (freq - 22f * Mathf.Min(t / 0.2f, 1f)) / SampleRate;
                noise += ((float)rng.NextDouble() * 2f - 1f - noise) * 0.05f; // low-passed noise
                s[first + i] += amp * env * (Mathf.Sin(phase) + noise * 0.6f);
            }
        }

        /// <summary>A body-hit thud: low sweep plus a short noise burst.</summary>
        private static float[] HurtSamples(int n, int variant)
        {
            var s = new float[n];
            var rng = new System.Random(variant * 31);
            float baseFreq = variant == 1 ? 95f : 75f;
            float phase = 0f, noise = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                phase += 2f * Mathf.PI * (baseFreq - 45f * Mathf.Min(t / 0.15f, 1f)) / SampleRate;
                noise += ((float)rng.NextDouble() * 2f - 1f - noise) * 0.2f;
                s[i] = Mathf.Exp(-t / 0.07f) * Mathf.Sin(phase) + Mathf.Exp(-t / 0.018f) * noise * 1.5f;
            }
            return s;
        }

        /// <summary>Two tape/velcro rips, a cap click and a short spray hiss.</summary>
        private static float[] MedkitSamples(int n)
        {
            var s = new float[n];
            var rng = new System.Random(5);
            Rip(s, rng, 0.1f, 0.32f, 0.8f);
            Rip(s, rng, 0.6f, 0.25f, 0.7f);
            Click(s, 1.25f, 0.9f);
            float high = 0f, prev = 0f;
            for (int i = Mathf.RoundToInt(1.45f * SampleRate); i < Mathf.Min(n, Mathf.RoundToInt(1.85f * SampleRate)); i++)
            {
                float t = i / (float)SampleRate - 1.45f;
                float white = (float)rng.NextDouble() * 2f - 1f;
                high = 0.9f * (high + white - prev); // high-pass: hiss
                prev = white;
                float env = Mathf.Clamp01(t / 0.03f) * Mathf.Clamp01((0.4f - t) / 0.1f);
                s[i] += high * env * 0.35f;
            }
            return s;
        }

        private static void Rip(float[] s, System.Random rng, float start, float length, float amp)
        {
            int first = Mathf.RoundToInt(start * SampleRate);
            int count = Mathf.RoundToInt(length * SampleRate);
            float band = 0f;
            for (int i = 0; i < count && first + i < s.Length; i++)
            {
                float t = i / (float)SampleRate;
                float white = (float)rng.NextDouble() * 2f - 1f;
                band += (white - band) * 0.35f;
                float crackle = Mathf.Abs(Mathf.Sin(t * 2f * Mathf.PI * 90f)) > 0.6f ? 1f : 0.35f; // rough texture
                float env = Mathf.Sin(Mathf.PI * t / length);
                s[first + i] += band * crackle * env * amp;
            }
        }

        private static void Click(float[] s, float start, float amp)
        {
            int first = Mathf.RoundToInt(start * SampleRate);
            for (int i = 0; i < 600 && first + i < s.Length; i++)
            {
                float t = i / (float)SampleRate;
                s[first + i] += Mathf.Sin(2f * Mathf.PI * 2200f * t) * Mathf.Exp(-t / 0.002f) * amp;
            }
        }

        /// <summary>A heavy fall, then a low drone and faint ringing that fade out.</summary>
        private static float[] DeathSamples(int n)
        {
            var s = new float[n];
            Thump(s, 0f, 1f, 70f, 0.12f);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float fade = Mathf.Clamp01(t / 0.3f) * Mathf.Exp(-t / 1.2f);
                s[i] += fade * 0.35f * (Mathf.Sin(2f * Mathf.PI * 45f * t) + Mathf.Sin(2f * Mathf.PI * 47.5f * t));
                s[i] += fade * 0.04f * Mathf.Sin(2f * Mathf.PI * 3300f * t);
            }
            return s;
        }

        /// <summary>
        /// Murmured whispering: three "voices" of band-passed noise shaped into syllables and
        /// words, plus the odd hissed "s". Quiet at both ends so it loops without a click.
        /// </summary>
        private static float[] WhisperSamples(int n)
        {
            var s = new float[n];
            var rng = new System.Random(13);
            for (int voice = 0; voice < 3; voice++)
            {
                float gain = 1f - voice * 0.25f;
                float t = 0.15f + (float)rng.NextDouble() * 0.6f;
                float end = n / (float)SampleRate - 0.25f;
                while (t < end)
                {
                    int syllables = rng.Next(2, 6);
                    for (int k = 0; k < syllables && t < end; k++)
                    {
                        float length = 0.07f + (float)rng.NextDouble() * 0.17f;
                        float centre = 1100f + (float)rng.NextDouble() * 2400f + voice * 250f;
                        bool hiss = rng.NextDouble() < 0.15;
                        Syllable(s, rng, t, Mathf.Min(length, end - t), hiss ? 6500f : centre, hiss ? 1.2f : 2.5f, gain * (hiss ? 0.5f : 1f));
                        t += length + 0.02f + (float)rng.NextDouble() * 0.05f;
                    }
                    t += 0.25f + (float)rng.NextDouble() * 0.7f;
                }
            }
            return s;
        }

        private static void Syllable(float[] s, System.Random rng, float start, float length, float centre, float q, float amp)
        {
            int first = Mathf.RoundToInt(start * SampleRate);
            int count = Mathf.RoundToInt(length * SampleRate);
            float f = 2f * Mathf.Sin(Mathf.PI * Mathf.Min(centre, SampleRate * 0.2f) / SampleRate);
            float damping = 1f / q;
            float low = 0f, band = 0f;
            float drift = ((float)rng.NextDouble() - 0.5f) * 0.4f; // pitch glide per syllable
            for (int i = 0; i < count && first + i < s.Length; i++)
            {
                float u = i / (float)count;
                float white = (float)rng.NextDouble() * 2f - 1f;
                float fi = f * (1f + drift * u);
                // State-variable band-pass filter.
                low += fi * band;
                float high = white - low - damping * band;
                band += fi * high;
                float env = Mathf.Sin(Mathf.PI * u);
                s[first + i] += band * env * env * amp;
            }
        }

        // ============================================================================
        // Small helpers
        // ============================================================================

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static T GetOrAdd<T>(GameObject go) where T : Component
        {
            T component = go.GetComponent<T>();
            return component != null ? component : go.AddComponent<T>();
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
            if (p == null) { Debug.LogWarning($"[Phase 3] {target.GetType().Name}.{field} not found."); return; }
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetInt(Object target, string field, int value)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(field);
            if (p == null) { Debug.LogWarning($"[Phase 3] {target.GetType().Name}.{field} not found."); return; }
            p.intValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Replaces a UnityEvent&lt;float&gt; field's listeners with one persistent call.</summary>
        private static void AddFloatListener(Object target, string field, UnityAction<float> call)
        {
            FieldInfo info = target.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance);
            if (info == null) { Debug.LogWarning($"[Phase 3] {target.GetType().Name}.{field} not found."); return; }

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
