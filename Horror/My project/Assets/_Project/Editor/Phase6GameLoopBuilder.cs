using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HorrorGame.AI;
using HorrorGame.Core;
using HorrorGame.Environment;
using HorrorGame.Events;
using HorrorGame.Healing;
using HorrorGame.Interaction;
using HorrorGame.Items;
using HorrorGame.Lighting;
using HorrorGame.Player;
using HorrorGame.Saving;
using HorrorGame.UI;
using HorrorGame.Weapons;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// One-click setup for Phase 6: menu Assets > Horror > Build Phase 6 Game Loop (also under
    /// Horror and Tools > Horror). Run after Phases 1-5.
    /// - Data: four objectives (Settings/Objectives, kept if they exist), the ItemDatabase
    ///   (refreshed with every item and note in the project) and a brightness Volume profile.
    /// - Player HUD: objective panel (top-left), pause menu, settings, ending screen.
    /// - Level: a service lift behind the end wall with a dead sliding door; a power console in
    ///   the security office that brings it back (and wakes everything); the ending trigger;
    ///   the GameManager; save ids on every door, pickup, scare, switch and enemy.
    /// - A new MainMenu scene (first in Build Settings): Continue, New Game, Settings, Quit.
    /// </summary>
    public static class Phase6GameLoopBuilder
    {
        private const string Root = "Assets/_Project";
        internal const string GameScenePath = Root + "/Scenes/Phase1_Test.unity";
        internal const string MenuScenePath = Root + "/Scenes/MainMenu.unity";
        private const string GameSceneName = "Phase1_Test";
        private const string MenuSceneName = "MainMenu";
        internal const string PlayerPrefabPath = Root + "/Prefabs/Player.prefab";
        private const string ObjectivesDir = Root + "/Settings/Objectives";
        private const string MaterialsDir = Root + "/Materials";
        private const string Title = "Phase 6 builder";

        private static Font font;
        private static DefaultControls.Resources uiResources;

        internal static readonly Color TextColor = new Color(0.88f, 0.84f, 0.74f);
        internal static readonly Color DimText = new Color(0.55f, 0.52f, 0.46f);

        [MenuItem("Horror/Build Phase 6 Game Loop", priority = 5)]
        [MenuItem("Tools/Horror/Build Phase 6 Game Loop", priority = 5)]
        [MenuItem("Assets/Horror/Build Phase 6 Game Loop", priority = 5)]
        public static void Build()
        {
            if (!Run()) return;
            EditorUtility.DisplayDialog(Title,
                "Done! The MainMenu scene is now open: press Play to start from the title screen.\n\n" +
                "Objectives show top-left. Esc pauses (Resume, Settings, Load Last Checkpoint, Main Menu).\n\n" +
                "Every checkpoint now saves to disk: quit, then press Continue to carry on with your inventory, " +
                "opened doors, taken pickups and killed enemies.\n\n" +
                "The way out: the service lift behind the far end wall. It has no power until you use the console " +
                "in the security office - which every creature down there will hear.\n\n" +
                "To test the level directly, open Scenes/Phase1_Test and press Play as before.\n" +
                "If you re-run an earlier phase builder, run this one again afterwards.",
                "OK");
        }

        /// <summary>Builds everything without the final dialog (the Phase 7 builder calls this first). False if it stopped.</summary>
        internal static bool Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(Title, "Stop Play mode first, then run this again.", "OK");
                return false;
            }
            if (!File.Exists(GameScenePath) || !File.Exists(PlayerPrefabPath))
            {
                EditorUtility.DisplayDialog(Title, "Run the Phase 1-5 builders first.", "OK");
                return false;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;

            var scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
            Transform level = GameObject.Find("Level")?.transform;
            GameObject phase5 = GameObject.Find("Phase5_Content");
            if (level == null || phase5 == null || level.Find("SecurityOffice") == null)
            {
                EditorUtility.DisplayDialog(Title, "The level is missing the Phase 5 content. Run the Phase 5 builder first.", "OK");
                return false;
            }

            try
            {
                EditorUtility.DisplayProgressBar(Title, "Generating sounds...", 0.1f);
                SoundBuilder.EnsureGenerated();
                EnsureFolder(ObjectivesDir);
                InitUi();

                // --- Data ---------------------------------------------------------------
                var keycard = AssetDatabase.LoadAssetAtPath<ItemData>(Root + "/Settings/Items/Keycard_Security.asset");
                ObjectiveData objKeycard = Objective("Obj_1_Keycard", "Find the security office keycard", keycard);
                ObjectiveData objOffice = Objective("Obj_2_Office", "Get into the security office", null);
                ObjectiveData objPower = Objective("Obj_3_Power", "Restore power to the service lift", null);
                ObjectiveData objEscape = Objective("Obj_4_Escape", "Take the service lift at the end of the corridor", null);
                ItemDatabase database = RefreshDatabase();
                VolumeProfile brightness = BrightnessProfile();

                // --- Player -------------------------------------------------------------
                EditorUtility.DisplayProgressBar(Title, "Updating the Player HUD...", 0.3f);
                if (!UpdatePlayer()) return false;

                // --- Level --------------------------------------------------------------
                EditorUtility.DisplayProgressBar(Title, "Building the lift...", 0.5f);
                BuildLift(level);
                BuildContent(level, phase5.transform, database, brightness,
                    new[] { objKeycard, objOffice, objPower, objEscape }, objOffice, objPower, objEscape);
                int ids = AssignSaveIds();
                EnsureUiInput();

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);

                // --- Main menu ------------------------------------------------------------
                EditorUtility.DisplayProgressBar(Title, "Building the main menu...", 0.8f);
                BuildMainMenu();
                SetBuildScenes();
                AssetDatabase.SaveAssets();
                Debug.Log($"[Phase 6] Game loop built: objectives, saves ({ids} saveable objects), pause/settings, lift ending, main menu.");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
            return true;
        }

        /// <summary>Loads the font and default UI sprites the UI helpers use.</summary>
        internal static void InitUi()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            uiResources = new DefaultControls.Resources
            {
                standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
                background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
                knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"),
                checkmark = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd"),
            };
        }

        /// <summary>Gives every SaveableEntity in the open scene a fresh id from its place in the hierarchy.</summary>
        [MenuItem("Horror/Fix Save IDs", priority = 30)]
        [MenuItem("Tools/Horror/Fix Save IDs", priority = 30)]
        public static void FixSaveIds()
        {
            int n = AssignSaveIds();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorUtility.DisplayDialog("Save IDs", $"{n} saveable objects now have unique ids. Save the scene.", "OK");
        }

        // ============================================================================
        // Data
        // ============================================================================

        private static ObjectiveData Objective(string file, string text, ItemData item)
        {
            var o = LoadOrCreate<ObjectiveData>(ObjectivesDir + "/" + file + ".asset", out bool created);
            if (created)
            {
                o.text = text;
                o.completeOnItem = item;
                EditorUtility.SetDirty(o);
            }
            return o;
        }

        internal static ItemDatabase RefreshDatabase()
        {
            var db = LoadOrCreate<ItemDatabase>(Root + "/Settings/ItemDatabase.asset", out _);
            db.items = FindAll<ItemData>();
            db.notes = FindAll<NoteData>();
            EditorUtility.SetDirty(db);
            return db;
        }

        private static T[] FindAll<T>() where T : Object =>
            AssetDatabase.FindAssets("t:" + typeof(T).Name)
                .Select(g => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(a => a != null).OrderBy(a => a.name).ToArray();

        private static VolumeProfile BrightnessProfile()
        {
            string path = Root + "/Settings/BrightnessProfile.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile != null) return profile;
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            var ca = profile.Add<ColorAdjustments>();
            ca.postExposure.Override(0f);
            ca.name = nameof(ColorAdjustments);
            ca.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(ca, profile);
            EditorUtility.SetDirty(profile);
            return profile;
        }

        // ============================================================================
        // Player HUD
        // ============================================================================

        private static bool UpdatePlayer()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                Transform hud = root.transform.Find("HUD");
                var input = root.GetComponent<PlayerInputHandler>();
                var menus = root.GetComponent<MenuStack>();
                AudioSource uiAudio = root.transform.Find("UIAudio")?.GetComponent<AudioSource>();
                if (hud == null || input == null || menus == null || uiAudio == null)
                {
                    EditorUtility.DisplayDialog(Title, "The Player is missing Phase 5 parts. Run the Phase 5 builder first.", "OK");
                    return false;
                }

                foreach (string n in new[] { "Objective", "PauseMenu", "Settings", "Ending" })
                {
                    Transform existing = hud.Find(n);
                    if (existing != null) Object.DestroyImmediate(existing.gameObject);
                }

                BuildObjectiveHud(hud, uiAudio);
                SettingsUI settings = BuildSettingsPanel(hud, menus);
                PauseMenuUI pause = BuildPauseMenu(hud, input, menus, settings, uiAudio);
                settings.transform.SetAsLastSibling(); // settings draw above the pause menu
                Transform death = hud.Find("DeathScreen");
                if (death != null) death.SetAsLastSibling();
                BuildEnding(hud, menus, uiAudio).transform.SetAsLastSibling();

                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
                return pause != null;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void BuildObjectiveHud(Transform hud, AudioSource uiAudio)
        {
            RectTransform rt = Rect("Objective", hud);
            TopLeft(rt, new Vector2(36f, -30f), new Vector2(640f, 90f));
            var group = rt.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            Text header = Label("Header", rt, 15, TextAnchor.UpperLeft, DimText);
            TopLeft(header.rectTransform, Vector2.zero, new Vector2(640f, 22f));
            header.text = "OBJECTIVE";
            Text body = Label("Text", rt, 21, TextAnchor.UpperLeft, TextColor);
            TopLeft(body.rectTransform, new Vector2(0f, -24f), new Vector2(640f, 60f));
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            foreach (Text t in new[] { header, body }) t.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(1.5f, -1.5f);

            var ui = rt.gameObject.AddComponent<ObjectiveUI>();
            Set(ui, ("group", group), ("header", header), ("body", body), ("uiAudio", uiAudio),
                ("newObjectiveClip", SoundBuilder.Load("UI/Objective")));
        }

        private static PauseMenuUI BuildPauseMenu(Transform hud, PlayerInputHandler input, MenuStack menus, SettingsUI settings,
            AudioSource uiAudio)
        {
            RectTransform holder = FullScreen("PauseMenu", hud);
            RectTransform content = FullScreen("Content", holder);
            var group = content.gameObject.AddComponent<CanvasGroup>();
            Stretch(UiImage("Backdrop", content, new Color(0f, 0f, 0f, 0.72f), true).rectTransform);

            Text title = Label("Title", content, 56, TextAnchor.MiddleCenter, TextColor);
            Centre(title.rectTransform, new Vector2(0f, 230f), new Vector2(800f, 80f));
            title.text = "PAUSED";
            Text objective = Label("Objective", content, 20, TextAnchor.MiddleCenter, DimText);
            Centre(objective.rectTransform, new Vector2(0f, 160f), new Vector2(1000f, 40f));

            Button resume = MakeButton(content, "Resume", "Resume", new Vector2(0f, 60f));
            Button settingsButton = MakeButton(content, "Settings", "Settings", new Vector2(0f, -10f));
            Button checkpoint = MakeButton(content, "LoadCheckpoint", "Load Last Checkpoint", new Vector2(0f, -80f));
            Button mainMenu = MakeButton(content, "MainMenu", "Quit to Main Menu", new Vector2(0f, -150f));

            Text hint = Label("Hint", content, 17, TextAnchor.MiddleCenter, DimText);
            Centre(hint.rectTransform, new Vector2(0f, -250f), new Vector2(800f, 30f));
            hint.text = "[Esc] Resume      Progress is saved at checkpoints";

            var ui = holder.gameObject.AddComponent<PauseMenuUI>();
            Set(ui, ("input", input), ("menus", menus), ("settings", settings), ("group", group), ("objectiveText", objective),
                ("resumeButton", resume), ("settingsButton", settingsButton), ("checkpointButton", checkpoint),
                ("mainMenuButton", mainMenu), ("fallbackMainMenuScene", MenuSceneName), ("uiAudio", uiAudio),
                ("openClip", SoundBuilder.Load("UI/Open")), ("closeClip", SoundBuilder.Load("UI/Close")));
            content.gameObject.SetActive(false);
            return ui;
        }

        /// <summary>The options screen; used in the game HUD (with a MenuStack) and the main menu (without).</summary>
        private static SettingsUI BuildSettingsPanel(Transform parent, MenuStack menus)
        {
            RectTransform holder = FullScreen("Settings", parent);
            RectTransform content = FullScreen("Content", holder);
            var group = content.gameObject.AddComponent<CanvasGroup>();
            Stretch(UiImage("Backdrop", content, new Color(0f, 0f, 0f, 0.6f), true).rectTransform);
            Image panel = UiImage("Panel", content, new Color(0.06f, 0.06f, 0.06f, 0.96f), true);
            Centre(panel.rectTransform, Vector2.zero, new Vector2(820f, 840f));
            Transform p = panel.transform;

            Text title = Label("Title", p, 40, TextAnchor.MiddleCenter, TextColor);
            Centre(title.rectTransform, new Vector2(0f, 360f), new Vector2(600f, 60f));
            title.text = "SETTINGS";

            (Slider volume, Text volumeValue) = SliderRow(p, "Volume", "Master volume", 280f);
            (Slider sensitivity, Text sensitivityValue) = SliderRow(p, "Sensitivity", "Look sensitivity", 215f);
            (Slider fov, Text fovValue) = SliderRow(p, "Fov", "Field of view", 150f);
            (Slider bright, Text brightValue) = SliderRow(p, "Brightness", "Brightness", 85f);
            (Slider quality, Text qualityValue) = SliderRow(p, "Quality", "Graphics quality", 20f);
            Toggle vSync = ToggleRow(p, "VSync", "V-sync", -45f);
            Toggle fps = ToggleRow(p, "ShowFps", "Show FPS", -110f);
            Toggle fullscreen = ToggleRow(p, "Fullscreen", "Fullscreen (built game)", -175f);

            Text note = Label("Note", p, 16, TextAnchor.MiddleCenter, DimText);
            Centre(note.rectTransform, new Vector2(0f, -240f), new Vector2(760f, 30f));
            note.text = "Low: no shadows, lower resolution.  Medium: shadows, FXAA.  High: full resolution, SMAA.";

            Button reset = MakeButton(p, "Reset", "Defaults", new Vector2(-140f, -340f), new Vector2(240f, 50f));
            Button back = MakeButton(p, "Back", "Back", new Vector2(140f, -340f), new Vector2(240f, 50f));

            var ui = holder.gameObject.AddComponent<SettingsUI>();
            Set(ui, ("menus", menus), ("group", group), ("volumeSlider", volume), ("sensitivitySlider", sensitivity),
                ("fovSlider", fov), ("brightnessSlider", bright), ("qualitySlider", quality),
                ("volumeValue", volumeValue), ("sensitivityValue", sensitivityValue), ("fovValue", fovValue),
                ("brightnessValue", brightValue), ("qualityValue", qualityValue),
                ("vSyncToggle", vSync), ("fpsToggle", fps), ("fullscreenToggle", fullscreen),
                ("resetButton", reset), ("backButton", back));
            content.gameObject.SetActive(false);
            return ui;
        }

        private static (Slider, Text) SliderRow(Transform parent, string name, string label, float y)
        {
            Text l = Label(name + "Label", parent, 22, TextAnchor.MiddleLeft, TextColor);
            Centre(l.rectTransform, new Vector2(-230f, y), new Vector2(260f, 40f));
            l.text = label;

            GameObject go = DefaultControls.CreateSlider(uiResources);
            go.name = name + "Slider";
            go.transform.SetParent(parent, false);
            SetLayerRecursively(go, parent.gameObject.layer);
            var rt = (RectTransform)go.transform;
            Centre(rt, new Vector2(70f, y), new Vector2(320f, 22f));
            go.transform.Find("Background").GetComponent<Image>().color = new Color(0.2f, 0.2f, 0.2f);
            go.transform.Find("Fill Area/Fill").GetComponent<Image>().color = new Color(0.75f, 0.55f, 0.25f);
            go.transform.Find("Handle Slide Area/Handle").GetComponent<Image>().color = TextColor;
            var slider = go.GetComponent<Slider>();
            slider.colors = ButtonColors();

            Text v = Label(name + "Value", parent, 20, TextAnchor.MiddleRight, DimText);
            Centre(v.rectTransform, new Vector2(300f, y), new Vector2(100f, 40f));
            return (slider, v);
        }

        private static Toggle ToggleRow(Transform parent, string name, string label, float y)
        {
            Text l = Label(name + "Label", parent, 22, TextAnchor.MiddleLeft, TextColor);
            Centre(l.rectTransform, new Vector2(-230f, y), new Vector2(260f, 40f));
            l.text = label;

            GameObject go = DefaultControls.CreateToggle(uiResources);
            go.name = name + "Toggle";
            go.transform.SetParent(parent, false);
            SetLayerRecursively(go, parent.gameObject.layer);
            Centre((RectTransform)go.transform, new Vector2(70f, y), new Vector2(320f, 30f));
            Object.DestroyImmediate(go.transform.Find("Label").gameObject); // the row label is on the left
            var box = (RectTransform)go.transform.Find("Background");
            box.anchoredPosition = new Vector2(15f, -15f);
            box.sizeDelta = new Vector2(30f, 30f);
            box.GetComponent<Image>().color = Color.white;
            var check = (RectTransform)box.Find("Checkmark");
            check.sizeDelta = new Vector2(26f, 26f);
            check.GetComponent<Image>().color = new Color(0.9f, 0.65f, 0.3f);
            var toggle = go.GetComponent<Toggle>();
            ColorBlock c = ButtonColors();
            c.normalColor = new Color(0.2f, 0.2f, 0.2f, 1f);
            toggle.colors = c;
            return toggle;
        }

        private static EndingUI BuildEnding(Transform hud, MenuStack menus, AudioSource uiAudio)
        {
            RectTransform holder = FullScreen("Ending", hud);
            RectTransform blackout = FullScreen("Blackout", holder);
            var blackoutGroup = blackout.gameObject.AddComponent<CanvasGroup>();
            Stretch(UiImage("Black", blackout, Color.black, false).rectTransform);

            RectTransform content = FullScreen("Content", holder);
            var group = content.gameObject.AddComponent<CanvasGroup>();
            Text title = Label("Title", content, 52, TextAnchor.MiddleCenter, TextColor);
            Centre(title.rectTransform, new Vector2(0f, 320f), new Vector2(1400f, 80f));
            title.text = "YOU ESCAPED SUBLEVEL 3";
            Text stats = Label("Stats", content, 24, TextAnchor.MiddleCenter, DimText);
            Centre(stats.rectTransform, new Vector2(0f, 225f), new Vector2(800f, 80f));

            RectTransform viewport = Rect("CreditsViewport", content);
            Centre(viewport, new Vector2(0f, -70f), new Vector2(900f, 400f));
            viewport.gameObject.AddComponent<RectMask2D>();
            Text credits = Label("Credits", viewport, 24, TextAnchor.UpperCenter, TextColor);
            RectTransform crt = credits.rectTransform;
            crt.anchorMin = new Vector2(0f, 1f);
            crt.anchorMax = new Vector2(1f, 1f);
            crt.pivot = new Vector2(0.5f, 1f);
            crt.sizeDelta = new Vector2(0f, 400f);
            credits.horizontalOverflow = HorizontalWrapMode.Wrap;
            credits.lineSpacing = 1.2f;
            credits.text =
                "SUBLEVEL 3\n\n\n" +
                "DESIGN AND DIRECTION\nYou\n\n" +
                "PROGRAMMING\nBuilt phase by phase with Claude\n\n" +
                "ENGINE\nUnity 6 - Universal Render Pipeline\n\n" +
                "SOUND\nSynthesised in the editor\n\n" +
                "MODELS\n" +
                "Service Pistol - Mateusz Sadek, Poly Haven (CC0)\n" +
                "Industrial Pipes - Jorge Camacho, Poly Haven (CC0)\n" +
                "Classic Shotgun, Remington M31 - minghau (CC BY 4.0)\n" +
                "Smith & Wesson Revolver - meesjevanhout (CC BY 4.0)\n" +
                "UZI - creationwasteland (CC BY 4.0)\n" +
                "Flare Gun - soidev (CC BY 4.0)\n" +
                "Fire Axe - kegor (CC BY 4.0)\n" +
                "FP Arms - bumstrum (CC BY 4.0)\n" +
                "Army soldier Character - joneborden123 (CC BY 4.0)\n" +
                "CC BY models from sketchfab.com, adapted for this game\n" +
                "Licence: creativecommons.org/licenses/by/4.0\n\n\n" +
                "Thanks for playing.\n\n\n\n\n" +
                "The others are still down there.";

            Text prompt = Label("Prompt", content, 20, TextAnchor.MiddleCenter, DimText);
            Centre(prompt.rectTransform, new Vector2(0f, -330f), new Vector2(800f, 30f));

            var ui = holder.gameObject.AddComponent<EndingUI>();
            Set(ui, ("menus", menus), ("blackout", blackoutGroup), ("content", group), ("title", title), ("stats", stats),
                ("credits", crt), ("prompt", prompt), ("musicSource", uiAudio), ("music", SoundBuilder.Load("Music/Ending")));
            blackout.gameObject.SetActive(false);
            content.gameObject.SetActive(false);
            return ui;
        }

        // ============================================================================
        // Level: a service lift behind the end wall
        // ============================================================================

        private static void BuildLift(Transform level)
        {
            Transform wall = level.Find("Wall_End");
            if (wall != null)
            {
                Material wallMat = wall.GetComponent<MeshRenderer>().sharedMaterial;
                Object.DestroyImmediate(wall.gameObject);
                // 1.1 m doorway at x 0.25-1.35, right of the ledge (which ends at x 0).
                Block("Wall_End_L", level, new Vector3(-0.675f, 1.5f, 34.05f), new Vector3(1.85f, 3f, 0.1f), wallMat);
                Block("Wall_End_R", level, new Vector3(1.475f, 1.5f, 34.05f), new Vector3(0.25f, 3f, 0.1f), wallMat);
                Block("Doorway_Top_End", level, new Vector3(0.8f, 2.6f, 34.05f), new Vector3(1.1f, 0.8f, 0.1f), wallMat);
            }
            if (level.Find("ServiceLift") != null) return;

            Material metal = MaterialOf(level, "Floor_Metal");
            Material cab = LitMaterial("LiftCab", new Color(0.3f, 0.28f, 0.24f), 0.7f, 0.45f);
            Transform lift = new GameObject("ServiceLift").transform;
            lift.SetParent(level, false);
            Block("Floor", lift, new Vector3(0.8f, -0.05f, 34.9f), new Vector3(1.8f, 0.1f, 1.7f), metal, "Metal");
            Block("Ceiling", lift, new Vector3(0.8f, 2.45f, 34.9f), new Vector3(1.8f, 0.1f, 1.7f), cab);
            Block("Wall_Back", lift, new Vector3(0.8f, 1.2f, 35.8f), new Vector3(1.8f, 2.5f, 0.1f), cab);
            Block("Wall_L", lift, new Vector3(-0.05f, 1.2f, 34.9f), new Vector3(0.1f, 2.5f, 1.7f), cab);
            Block("Wall_R", lift, new Vector3(1.65f, 1.2f, 34.9f), new Vector3(0.1f, 2.5f, 1.7f), cab);
            Block("Handrail", lift, new Vector3(0.8f, 0.95f, 35.7f), new Vector3(1.4f, 0.05f, 0.06f), metal, "Metal");
            Visual(PrimitiveType.Cube, lift, new Vector3(1.58f, 1.3f, 34.5f), Vector3.zero, new Vector3(0.02f, 0.3f, 0.15f),
                LitMaterial("ReaderBody", new Color(0.05f, 0.05f, 0.05f), 0.2f, 0.5f));

            var lamp = new GameObject("Lift_Lamp").AddComponent<Light>();
            lamp.transform.SetParent(lift, false);
            lamp.transform.localPosition = new Vector3(0.8f, 2.25f, 34.9f);
            lamp.type = LightType.Point;
            lamp.color = new Color(1f, 0.85f, 0.6f);
            lamp.intensity = 1.4f;
            lamp.range = 3.5f;
            lamp.shadows = LightShadows.None;
            lamp.gameObject.AddComponent<LightFlicker>();
        }

        private static void BuildContent(Transform level, Transform phase5, ItemDatabase database, VolumeProfile brightness,
            ObjectiveData[] objectives, ObjectiveData objOffice, ObjectiveData objPower, ObjectiveData objEscape)
        {
            GameObject existing = GameObject.Find("Phase6_Content");
            if (existing != null) Object.DestroyImmediate(existing);
            Transform root = new GameObject("Phase6_Content").transform;

            // --- GameManager (+ settings: brightness volume)
            var gmGo = new GameObject("GameManager");
            gmGo.transform.SetParent(root, false);
            var gm = gmGo.AddComponent<GameManager>();
            Set(gm, ("database", database), ("mainMenuScene", MenuSceneName), ("saveToDisk", true));
            SetArray(gm, "objectives", objectives);
            var volGo = new GameObject("BrightnessVolume");
            volGo.layer = 0; // URP volumes must be on the Default layer
            volGo.transform.SetParent(gmGo.transform, false);
            var volume = volGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 50f;
            volume.sharedProfile = brightness;
            Set(gmGo.AddComponent<SettingsApplier>(), ("brightnessVolume", volume));

            // --- The lift door: dead until the power comes back
            Material doorMat = LitMaterial("DoorMetal", new Color(0.2f, 0.21f, 0.22f), 0.6f, 0.35f);
            Material readerMat = LitMaterial("ReaderBody", new Color(0.05f, 0.05f, 0.05f), 0.2f, 0.5f);
            Material lockedMat = GlowMaterial("StatusLocked", new Color(3f, 0.12f, 0.05f));
            Material unlockedMat = GlowMaterial("StatusUnlocked", new Color(0.1f, 2.6f, 0.45f));
            Door lift = BuildLiftDoor(root, doorMat, readerMat, lockedMat, unlockedMat);

            // --- Ending trigger, deep in the cab
            var endGo = new GameObject("EndingTrigger");
            endGo.layer = 2;
            endGo.transform.SetParent(root, false);
            endGo.transform.position = new Vector3(0.8f, 1.1f, 35.25f);
            var endBox = endGo.AddComponent<BoxCollider>();
            endBox.isTrigger = true;
            endBox.size = new Vector3(1.2f, 2f, 0.8f);
            var endAudio = endGo.AddComponent<AudioSource>();
            endAudio.playOnAwake = false;
            endAudio.spatialBlend = 0f;
            Set(endGo.AddComponent<EndingTrigger>(), ("requiredObjective", objPower), ("finalObjective", objEscape),
                ("liftDoor", lift), ("audioSource", endAudio), ("departClip", SoundBuilder.Load("Events/LiftDepart")));

            // --- The power surge: every light stutters and the whole level hears it
            ScareEvent surge = BuildSurge(root, level);

            // --- Power console on the office desk
            BuildConsole(root, lift, surge, objPower, readerMat, lockedMat, unlockedMat);

            // --- "Get into the office" completes when its door unlocks
            Transform officeDoor = phase5.Find("Doors/Door_SecurityOffice");
            if (officeDoor != null)
            {
                var completer = GetOrAdd<ObjectiveCompleter>(officeDoor.gameObject);
                Set(completer, ("objective", objOffice));
                UnityEvent unlocked = GetEvent(officeDoor.GetComponent<Door>(), "onUnlocked");
                ClearListeners(unlocked);
                UnityEventTools.AddPersistentListener(unlocked, completer.Complete);
                EditorUtility.SetDirty(officeDoor.GetComponent<Door>());
            }
        }

        private static Door BuildLiftDoor(Transform parent, Material doorMat, Material readerMat, Material lockedMat, Material unlockedMat)
        {
            const float width = 1.1f, height = 2.2f;
            var go = new GameObject("Door_Lift");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(0.8f, 0f, 34.05f); // local +z points into the cab
            var audio = go.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 1f;
            audio.rolloffMode = AudioRolloffMode.Linear;
            audio.minDistance = 1f;
            audio.maxDistance = 18f;

            // Just inside the cab, so it slides away behind the left wall.
            Transform slider = Node("Slider", go.transform, new Vector3(0f, 0f, 0.09f));
            GameObject panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            panel.name = "Panel";
            panel.tag = "Metal";
            panel.transform.SetParent(slider, false);
            panel.transform.localPosition = new Vector3(0f, height * 0.5f, 0f);
            panel.transform.localScale = new Vector3(width + 0.04f, height - 0.02f, 0.06f);
            panel.GetComponent<MeshRenderer>().sharedMaterial = doorMat;
            Visual(PrimitiveType.Cube, slider, new Vector3(0f, 1.5f, -0.035f), Vector3.zero, new Vector3(0.5f, 0.25f, 0.01f), readerMat);

            var obstacle = slider.gameObject.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.center = new Vector3(0f, height * 0.5f, 0f);
            obstacle.size = new Vector3(width, height, 0.3f);
            obstacle.carving = true;
            obstacle.enabled = false;

            // Call panel on the right of the doorway: red = no power, green = ready.
            Block("CallPanel", go.transform, new Vector3(0.67f, 1.25f, -0.09f), new Vector3(0.1f, 0.2f, 0.04f), readerMat);
            Renderer status = Visual(PrimitiveType.Cube, go.transform, new Vector3(0.67f, 1.32f, -0.112f), Vector3.zero,
                new Vector3(0.06f, 0.025f, 0.008f), lockedMat).GetComponent<Renderer>();

            var door = go.AddComponent<Door>();
            Set(door, ("prompt", "Open lift"), ("panel", slider), ("audioSource", audio), ("blocker", obstacle), ("statusLight", status),
                ("lockedLight", lockedMat), ("unlockedLight", unlockedMat), ("motion", DoorMotion.Sliding),
                ("slideOffset", new Vector3(-1.2f, 0f, 0f)), ("openTime", 1.5f), ("lockMode", DoorLock.Jammed),
                ("jammedMessage", "No power. The lift is dead."), ("enemiesCanOpen", false),
                ("openClip", SoundBuilder.Load("Doors/Slide")), ("closeClip", SoundBuilder.Load("Doors/Slide")),
                ("lockedClip", SoundBuilder.Load("Doors/Locked")), ("unlockClip", SoundBuilder.Load("Doors/Unlock")));
            return door;
        }

        private static ScareEvent BuildSurge(Transform parent, Transform level)
        {
            var go = new GameObject("Scare_PowerSurge");
            go.layer = 2;
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(0f, -10f, 0f); // its trigger is unused (Manual)
            go.AddComponent<BoxCollider>().isTrigger = true;
            var sting = go.AddComponent<AudioSource>();
            sting.playOnAwake = false;
            sting.spatialBlend = 0f;
            Transform noisePoint = Node("NoisePoint", parent, Vector3.zero);
            noisePoint.position = new Vector3(0f, 1f, 20f);

            var lights = new List<Object>();
            foreach (string path in new[] { "Light_Warm", "Light_Sickly", "Light_Ledge", "SideRoom/Light_Emergency", "SecurityOffice/Monitor_Light" })
            {
                Light l = level.Find(path)?.GetComponent<Light>();
                if (l != null) lights.Add(l);
            }

            var scare = go.AddComponent<ScareEvent>();
            Set(scare, ("trigger", ScareTrigger.Manual), ("delay", 1.2f), ("sting", SoundBuilder.Load("Scares/Sting_2")),
                ("stingSource", sting), ("worldClip", SoundBuilder.Load("Scares/Bang")), ("worldClipPoint", noisePoint),
                ("flickerTime", 2.4f), ("showTime", 0f), ("fear", 25f), ("cameraShake", 0.4f), ("noiseRadius", 45f));
            SetArray(scare, "flickerLights", lights.ToArray());
            return scare;
        }

        private static void BuildConsole(Transform parent, Door lift, ScareEvent surge, ObjectiveData objPower,
            Material readerMat, Material lockedMat, Material unlockedMat)
        {
            var go = new GameObject("PowerConsole");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(new Vector3(3.95f, 0.8f, 5.7f), Quaternion.Euler(0f, 10f, 0f));
            Visual(PrimitiveType.Cube, go.transform, new Vector3(0f, 0.07f, 0f), new Vector3(-12f, 0f, 0f), new Vector3(0.38f, 0.14f, 0.26f), readerMat);
            Visual(PrimitiveType.Cube, go.transform, new Vector3(-0.08f, 0.15f, -0.02f), new Vector3(-12f, 0f, 0f),
                new Vector3(0.14f, 0.01f, 0.08f), GlowMaterial("ConsoleLabel", new Color(1.4f, 1.1f, 0.4f)));
            GameObject off = Visual(PrimitiveType.Sphere, go.transform, new Vector3(0.09f, 0.155f, -0.02f), Vector3.zero, Vector3.one * 0.045f, lockedMat);
            off.name = "Lamp_NoPower";
            GameObject on = Visual(PrimitiveType.Sphere, go.transform, new Vector3(0.09f, 0.155f, -0.02f), Vector3.zero, Vector3.one * 0.045f, unlockedMat);
            on.name = "Lamp_Power";
            on.SetActive(false);
            GetOrAdd<SaveableEntity>(off);
            GetOrAdd<SaveableEntity>(on);

            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.1f, 0f);
            col.size = new Vector3(0.45f, 0.25f, 0.32f);

            var completer = go.AddComponent<ObjectiveCompleter>();
            Set(completer, ("objective", objPower));
            var ev = go.AddComponent<InteractableEvent>();
            Set(ev, ("prompt", "Restore lift power"), ("onlyOnce", true),
                ("message", "Lift power restored... and everything down here heard it."),
                ("clip", SoundBuilder.Load("Events/PowerOn")), ("volume", 0.9f));
            UnityEvent onInteract = GetEvent(ev, "onInteract");
            ClearListeners(onInteract);
            UnityEventTools.AddPersistentListener(onInteract, lift.Unlock);
            UnityEventTools.AddPersistentListener(onInteract, completer.Complete);
            UnityEventTools.AddPersistentListener(onInteract, surge.Play);
            UnityEventTools.AddBoolPersistentListener(onInteract, off.SetActive, false);
            UnityEventTools.AddBoolPersistentListener(onInteract, on.SetActive, true);
        }

        /// <summary>
        /// Puts a SaveableEntity on everything whose state should survive a reload and gives each
        /// a stable id from its place in the hierarchy (same layout = same ids across rebuilds).
        /// </summary>
        /// <summary>Everything in the scene that refers to one object refers to the other from now on (events, lists).</summary>
        internal static void Redirect(GameObject from, GameObject to)
        {
            foreach (MonoBehaviour m in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
            {
                if (m == null || m.transform.IsChildOf(from.transform) || m.transform.IsChildOf(to.transform)) continue;
                var so = new SerializedObject(m);
                SerializedProperty p = so.GetIterator();
                bool changed = false;
                while (p.Next(true))
                {
                    if (p.propertyType != SerializedPropertyType.ObjectReference || p.propertyPath == "m_GameObject") continue;
                    Object o = p.objectReferenceValue;
                    if (o == from) { p.objectReferenceValue = to; changed = true; }
                    else if (o is Component c && c.gameObject == from) { p.objectReferenceValue = to.GetComponent(c.GetType()); changed = true; }
                }
                if (changed) so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        internal static int AssignSaveIds()
        {
            var types = new[]
            {
                typeof(Door), typeof(ScareEvent), typeof(InteractableEvent), typeof(ItemPickup),
                typeof(AmmoPickup), typeof(MedkitPickup), typeof(BatteryPickup), typeof(EnemyBrain), typeof(WeaponPickup),
                typeof(FuseBox), typeof(DialLock), typeof(BreakerPanel), typeof(LiftRide),
            }.Concat(TypeCache.GetTypesDerivedFrom<ISaveable>().Where(t => !t.IsAbstract && typeof(MonoBehaviour).IsAssignableFrom(t)))
             .Distinct().ToArray(); // every puzzle that remembers its state, including new ones
            foreach (Type t in types)
                foreach (Object o in Object.FindObjectsByType(t, FindObjectsInactive.Include))
                {
                    var c = (Component)o;
                    if (EditorUtility.IsPersistent(c)) continue;
                    GetOrAdd<SaveableEntity>(c.gameObject);
                    if (c is EnemyBrain) Set(GetOrAdd<EnemySaveState>(c.gameObject), ("brain", c));
                }

            var used = new HashSet<string>();
            int count = 0;
            foreach (SaveableEntity e in Object.FindObjectsByType<SaveableEntity>(FindObjectsInactive.Include))
            {
                if (EditorUtility.IsPersistent(e)) continue;
                string id = PathId(e.transform);
                while (!used.Add(id)) id += "+";
                Set(e, ("id", id));
                if (e.GetComponent<EnemySaveState>() is EnemySaveState s) Set(s, ("entity", e));
                count++;
            }
            return count;
        }

        /// <summary>Menus need the EventSystem's default UI actions (navigate, submit, point, click).</summary>
        private static void EnsureUiInput()
        {
            foreach (InputSystemUIInputModule m in Object.FindObjectsByType<InputSystemUIInputModule>())
            {
                if (m.actionsAsset == null) m.AssignDefaultActions();
                EditorUtility.SetDirty(m);
            }
        }

        private static string PathId(Transform t)
        {
            var parts = new List<string>();
            for (; t != null; t = t.parent) parts.Add(t.name + "#" + t.GetSiblingIndex());
            parts.Reverse();
            return string.Join("/", parts);
        }

        // ============================================================================
        // Main menu scene
        // ============================================================================

        private static void BuildMainMenu()
        {
            var menu = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.025f, 0.025f, 0.03f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.11f;
            RenderSettings.fogColor = new Color(0.01f, 0.01f, 0.012f);

            // Camera looking down a dead corridor.
            var camGo = new GameObject("MenuCamera") { tag = "MainCamera" };
            camGo.transform.SetPositionAndRotation(new Vector3(0.2f, 1.55f, 0f), Quaternion.Euler(3f, 8f, 0f));
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.005f, 0.005f, 0.006f);
            cam.fieldOfView = 55f;
            camGo.AddComponent<AudioListener>();
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;

            var horrorProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(Root + "/Settings/HorrorVolumeProfile.asset");
            if (horrorProfile != null)
            {
                var v = new GameObject("Global Volume").AddComponent<Volume>();
                v.isGlobal = true;
                v.sharedProfile = horrorProfile;
            }

            Material concrete = LitMaterial("MenuConcrete", new Color(0.33f, 0.33f, 0.31f), 0f, 0.25f);
            Material metal = LitMaterial("MenuMetal", new Color(0.25f, 0.24f, 0.22f), 0.8f, 0.4f);
            Transform set = new GameObject("Set").transform;
            Block("Floor", set, new Vector3(0f, -0.05f, 14f), new Vector3(3.2f, 0.1f, 30f), concrete);
            Block("Ceiling", set, new Vector3(0f, 3.05f, 14f), new Vector3(3.2f, 0.1f, 30f), concrete);
            Block("Wall_L", set, new Vector3(-1.65f, 1.5f, 14f), new Vector3(0.1f, 3f, 30f), concrete);
            Block("Wall_R", set, new Vector3(1.65f, 1.5f, 14f), new Vector3(0.1f, 3f, 30f), concrete);
            Visual(PrimitiveType.Cylinder, set, new Vector3(1.2f, 2.7f, 14f), new Vector3(90f, 0f, 0f), new Vector3(0.14f, 15f, 0.14f), metal);
            Visual(PrimitiveType.Cylinder, set, new Vector3(0.85f, 2.82f, 14f), new Vector3(90f, 0f, 0f), new Vector3(0.08f, 15f, 0.08f), metal);
            for (int i = 0; i < 9; i++)
                Block("Rib_" + i, set, new Vector3(0f, 2.9f, 2f + i * 3f), new Vector3(3.2f, 0.2f, 0.2f), metal);
            Block("Crate", set, new Vector3(-1.05f, 0.4f, 6.5f), new Vector3(0.8f, 0.8f, 0.8f), metal);

            var lamp = new GameObject("Lamp").AddComponent<Light>();
            lamp.transform.position = new Vector3(0.3f, 2.6f, 5f);
            lamp.type = LightType.Point;
            lamp.color = new Color(1f, 0.72f, 0.45f);
            lamp.intensity = 3f;
            lamp.range = 9f;
            lamp.shadows = LightShadows.Soft;
            lamp.gameObject.AddComponent<LightFlicker>();
            var red = new GameObject("FarLight").AddComponent<Light>();
            red.transform.position = new Vector3(-0.4f, 1.3f, 16f);
            red.type = LightType.Point;
            red.color = new Color(1f, 0.12f, 0.08f);
            red.intensity = 1.6f;
            red.range = 5f;

            var audioGo = new GameObject("MenuAudio");
            AudioSource drone = AmbientLoop(audioGo, "Ambience/LowDrone", 0.55f);
            AmbientLoop(audioGo, "Ambience/FacilityHum", 0.25f);
            var uiAudioGo = new GameObject("UIAudio");
            var uiAudio = uiAudioGo.AddComponent<AudioSource>();
            uiAudio.playOnAwake = false;
            uiAudio.spatialBlend = 0f;

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            EnsureUiInput();

            // --- Canvas
            var canvasGo = new GameObject("MenuCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.layer = 5; // UI
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            Transform canvas = canvasGo.transform;

            Text title = Label("Title", canvas, 92, TextAnchor.MiddleLeft, new Color(0.72f, 0.1f, 0.07f));
            LeftMiddle(title.rectTransform, new Vector2(140f, 270f), new Vector2(1000f, 120f));
            title.text = "SUBLEVEL 3";
            title.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(3f, -3f);
            Text subtitle = Label("Subtitle", canvas, 22, TextAnchor.MiddleLeft, DimText);
            LeftMiddle(subtitle.rectTransform, new Vector2(146f, 195f), new Vector2(1000f, 40f));
            subtitle.text = "A research facility, three floors underground. Something got out.";

            RectTransform buttonsRt = Rect("Buttons", canvas);
            LeftMiddle(buttonsRt, new Vector2(140f, -40f), new Vector2(420f, 320f));
            var buttons = buttonsRt.gameObject.AddComponent<CanvasGroup>();
            Button cont = MakeButton(buttonsRt, "Continue", "Continue", new Vector2(0f, 100f));
            Button newGame = MakeButton(buttonsRt, "NewGame", "New Game", new Vector2(0f, 30f));
            Button settingsButton = MakeButton(buttonsRt, "Settings", "Settings", new Vector2(0f, -40f));
            Button quit = MakeButton(buttonsRt, "Quit", "Quit", new Vector2(0f, -110f));
            Text info = Label("ContinueInfo", canvas, 17, TextAnchor.MiddleLeft, DimText);
            LeftMiddle(info.rectTransform, new Vector2(590f, 60f), new Vector2(500f, 30f));

            Text hint = Label("Hint", canvas, 16, TextAnchor.LowerLeft, DimText);
            hint.rectTransform.anchorMin = hint.rectTransform.anchorMax = hint.rectTransform.pivot = Vector2.zero;
            hint.rectTransform.anchoredPosition = new Vector2(40f, 30f);
            hint.rectTransform.sizeDelta = new Vector2(900f, 30f);
            hint.text = "Headphones recommended.   Mouse, keyboard or gamepad.";

            SettingsUI settings = BuildSettingsPanel(canvas, null);

            Image fader = UiImage("Fader", canvas, Color.black, true);
            Stretch(fader.rectTransform);
            var faderGroup = fader.gameObject.AddComponent<CanvasGroup>();
            faderGroup.alpha = 1f;

            var ui = canvasGo.AddComponent<MainMenuUI>();
            Set(ui, ("gameScene", GameSceneName), ("continueButton", cont), ("newGameButton", newGame),
                ("settingsButton", settingsButton), ("quitButton", quit), ("continueInfo", info), ("buttons", buttons),
                ("settings", settings), ("fader", faderGroup), ("uiAudio", uiAudio),
                ("clickClip", SoundBuilder.Load("UI/Navigate")), ("startClip", SoundBuilder.Load("Doors/Bash")));
            drone.volume = 0.55f;

            EditorSceneManager.SaveScene(menu, MenuScenePath);
        }

        private static AudioSource AmbientLoop(GameObject go, string clip, float volume)
        {
            var source = go.AddComponent<AudioSource>();
            source.clip = SoundBuilder.Load(clip);
            source.loop = true;
            source.playOnAwake = true;
            source.spatialBlend = 0f;
            source.volume = volume;
            return source;
        }

        /// <summary>MainMenu first (it's what a build starts with), then the level, then anything else.</summary>
        private static void SetBuildScenes()
        {
            var scenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(MenuScenePath, true),
                new EditorBuildSettingsScene(GameScenePath, true),
            };
            foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
                if (s.path != MenuScenePath && s.path != GameScenePath) scenes.Add(s);
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        // ============================================================================
        // UI helpers
        // ============================================================================

        internal static Button MakeButton(Transform parent, string name, string label, Vector2 position, Vector2? size = null)
        {
            GameObject go = DefaultControls.CreateButton(uiResources);
            go.name = name;
            go.transform.SetParent(parent, false);
            SetLayerRecursively(go, parent.gameObject.layer);
            Centre((RectTransform)go.transform, position, size ?? new Vector2(400f, 56f));
            go.GetComponent<Image>().color = Color.white;
            var button = go.GetComponent<Button>();
            button.colors = ButtonColors();
            Text text = go.GetComponentInChildren<Text>();
            text.text = label;
            text.font = font;
            text.fontSize = 24;
            text.color = TextColor;
            text.alignment = TextAnchor.MiddleCenter;
            return button;
        }

        internal static ColorBlock ButtonColors()
        {
            ColorBlock c = ColorBlock.defaultColorBlock;
            c.normalColor = new Color(0.11f, 0.11f, 0.11f, 0.88f);
            c.highlightedColor = new Color(0.42f, 0.32f, 0.18f, 0.95f);
            c.selectedColor = new Color(0.42f, 0.32f, 0.18f, 0.95f);
            c.pressedColor = new Color(0.62f, 0.45f, 0.22f, 1f);
            c.disabledColor = new Color(0.08f, 0.08f, 0.08f, 0.45f);
            c.colorMultiplier = 1f;
            c.fadeDuration = 0.08f;
            return c;
        }

        internal static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        private static RectTransform FullScreen(string name, Transform parent)
        {
            RectTransform rt = Rect(name, parent);
            Stretch(rt);
            return rt;
        }

        internal static Image UiImage(string name, Transform parent, Color color, bool raycast)
        {
            RectTransform rt = Rect(name, parent);
            var image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = raycast;
            return image;
        }

        internal static Text Label(string name, Transform parent, int size, TextAnchor alignment, Color color)
        {
            RectTransform rt = Rect(name, parent);
            var text = rt.gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.alignment = alignment;
            text.color = color;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        internal static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        internal static void Centre(RectTransform rt, Vector2 position, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }

        internal static void TopLeft(RectTransform rt, Vector2 position, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }

        internal static void LeftMiddle(RectTransform rt, Vector2 position, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }

        internal static void SetLayerRecursively(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform) SetLayerRecursively(child.gameObject, layer);
        }

        // ============================================================================
        // Scene and asset helpers
        // ============================================================================

        internal static UnityEvent GetEvent(Object target, string field)
        {
            // Private fields of a base class only show up when asking that class itself.
            for (Type t = target.GetType(); t != null; t = t.BaseType)
            {
                FieldInfo f = t.GetField(field, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly);
                if (f != null) return f.GetValue(target) as UnityEvent;
            }
            return null;
        }

        private static void ClearListeners(UnityEvent ev)
        {
            if (ev == null) return;
            for (int i = ev.GetPersistentEventCount() - 1; i >= 0; i--) UnityEventTools.RemovePersistentListener(ev, i);
        }

        private static Transform Node(string name, Transform parent, Vector3 localPosition)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = localPosition;
            return t;
        }

        /// <summary>A collider-less primitive for looks.</summary>
        private static GameObject Visual(PrimitiveType type, Transform parent, Vector3 position, Vector3 euler, Vector3 scale, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = type.ToString();
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        private static GameObject Block(string name, Transform parent, Vector3 position, Vector3 size, Material material, string tag = null)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            if (tag != null) go.tag = tag;
            go.isStatic = true;
            return go;
        }

        private static Material MaterialOf(Transform level, string child)
        {
            Transform t = level.Find(child);
            var r = t != null ? t.GetComponent<MeshRenderer>() : null;
            return r != null ? r.sharedMaterial : LitMaterial("Concrete_Fallback", new Color(0.4f, 0.4f, 0.38f), 0f, 0.2f);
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

        private static Material GlowMaterial(string name, Color hdrColor)
        {
            string path = MaterialsDir + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            material.SetColor("_BaseColor", hdrColor);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        private static T LoadOrCreate<T>(string path, out bool created) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            created = asset == null;
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        internal static T GetOrAdd<T>(GameObject go) where T : Component
        {
            T component = go.GetComponent<T>();
            return component != null ? component : go.AddComponent<T>();
        }

        /// <summary>Sets serialized fields by name (float, int/LayerMask, bool, string, enum, vectors, object references).</summary>
        internal static void Set(Object target, params (string field, object value)[] values)
        {
            var so = new SerializedObject(target);
            foreach ((string field, object value) in values)
            {
                SerializedProperty p = so.FindProperty(field);
                if (p == null) { Debug.LogWarning($"[Phase 6] {target.GetType().Name}.{field} not found."); continue; }
                switch (value)
                {
                    case float f: p.floatValue = f; break;
                    case int i: p.intValue = i; break;
                    case bool b: p.boolValue = b; break;
                    case string s: p.stringValue = s; break;
                    case Enum e: p.enumValueIndex = Convert.ToInt32(e); break;
                    case Vector2 v2: p.vector2Value = v2; break;
                    case Vector3 v3: p.vector3Value = v3; break;
                    case Object o: p.objectReferenceValue = o; break;
                    case null: p.objectReferenceValue = null; break;
                    default: p.boxedValue = value; break;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void SetArray(Object target, string field, Object[] items)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(field);
            p.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
