using System;
using System.IO;
using HorrorGame.AI;
using HorrorGame.Events;
using HorrorGame.Interaction;
using HorrorGame.Items;
using HorrorGame.Player;
using HorrorGame.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// One-click setup for Phase 5: menu Assets > Horror > Build Phase 5 Interaction (also under
    /// Horror and Tools > Horror). Run after Phases 1-4.
    /// Player: adds the E-to-use interactor, the inventory, the menu stack and four HUD pieces
    /// (prompt, messages, note reader, Tab inventory).
    /// Level: opens a doorway on the right near the start into a security office behind a
    /// keycard door, puts a door on the side room, places the keycard (next to the sleeping
    /// Crawler), three notes, two scares and four ambient audio zones, and generates the sounds.
    /// Item and note assets (Settings/Items, Settings/Notes) are kept if they already exist,
    /// so edit their text freely. Scene content is rebuilt on every run.
    /// </summary>
    public static class Phase5InteractionBuilder
    {
        private const string Root = "Assets/_Project";
        private const string ItemsDir = Root + "/Settings/Items";
        private const string NotesDir = Root + "/Settings/Notes";
        private const string MaterialsDir = Root + "/Materials";
        private const string ScenePath = Root + "/Scenes/Phase1_Test.unity";
        private const string PlayerPrefabPath = Root + "/Prefabs/Player.prefab";
        private const string Title = "Phase 5 builder";

        // Shared within one run.
        private static Font font;
        private static Material doorMat, readerMat, lockedMat, unlockedMat;

        [MenuItem("Horror/Build Phase 5 Interaction", priority = 4)]
        [MenuItem("Tools/Horror/Build Phase 5 Interaction", priority = 4)]
        [MenuItem("Assets/Horror/Build Phase 5 Interaction", priority = 4)]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(Title, "Stop Play mode first, then run this again.", "OK");
                return;
            }
            if (!File.Exists(ScenePath) || !File.Exists(PlayerPrefabPath) || !File.Exists(Root + "/Prefabs/Enemies/Crawler.prefab"))
            {
                EditorUtility.DisplayDialog(Title, "Run the Phase 1, 2, 3 and 4 builders first.", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            // Open the scene before loading assets (opening a scene unloads unused assets).
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            int playerLayer = LayerMask.NameToLayer("Player");
            if (playerLayer < 0)
            {
                EditorUtility.DisplayDialog(Title, "The 'Player' layer is missing. Run the Phase 1 builder first.", "OK");
                return;
            }

            try
            {
                EditorUtility.DisplayProgressBar(Title, "Generating sounds...", 0.1f);
                SoundBuilder.EnsureGenerated();
                foreach (string folder in new[] { ItemsDir, NotesDir, MaterialsDir }) EnsureFolder(folder);

                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                doorMat = LitMaterial("DoorMetal", new Color(0.2f, 0.21f, 0.22f), 0.6f, 0.35f);
                readerMat = LitMaterial("ReaderBody", new Color(0.05f, 0.05f, 0.05f), 0.2f, 0.5f);
                lockedMat = GlowMaterial("StatusLocked", new Color(3f, 0.12f, 0.05f));
                unlockedMat = GlowMaterial("StatusUnlocked", new Color(0.1f, 2.6f, 0.45f));

                // --- Data --------------------------------------------------------------
                ItemData keycard = LoadOrCreate<ItemData>(ItemsDir + "/Keycard_Security.asset", out bool newCard);
                if (newCard)
                {
                    keycard.displayName = "Security Keycard";
                    keycard.description = "A scuffed magnetic card on a snapped lanyard. SECURITY OFFICE - LEVEL 3.";
                    keycard.color = new Color(1f, 0.65f, 0.15f);
                    EditorUtility.SetDirty(keycard);
                }
                NoteData noteLog = Note("Note_ShiftLog", "Shift Log - Sublevel 3", ShiftLogText);
                NoteData noteReport = Note("Note_IncidentReport", "Incident Report 7-C", IncidentReportText);
                NoteData noteTorn = Note("Note_TornPage", "Torn Page", TornPageText);

                // --- Player ------------------------------------------------------------
                EditorUtility.DisplayProgressBar(Title, "Updating the Player...", 0.4f);
                if (!UpdatePlayer(playerLayer)) return;

                // --- Level -------------------------------------------------------------
                EditorUtility.DisplayProgressBar(Title, "Building the level...", 0.7f);
                Transform level = GameObject.Find("Level")?.transform;
                if (level == null || level.Find("SideRoom") == null)
                {
                    EditorUtility.DisplayDialog(Title, "The level is missing the Phase 4 side room. Run the Phase 4 builder first.", "OK");
                    return;
                }
                BuildOffice(level);
                WidenNavMesh();
                BuildContent(level, keycard, noteLog, noteReport, noteTorn);

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                AssetDatabase.SaveAssets();
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            Debug.Log("[Phase 5] Interaction built: doors, keycard, notes, inventory, scares and audio zones.");
            EditorUtility.DisplayDialog(Title,
                "Done! Press Play.\n\n" +
                "E uses what you look at (a prompt appears under the crosshair). Tab opens the inventory.\n\n" +
                "Read the note on the left wall at the start. The SECURITY OFFICE door on the right is locked: " +
                "its keycard lies on the table in the dark side room - next to the sleeping Crawler. " +
                "Both doors make noise; enemies can burst through unlocked doors but not locked ones.\n\n" +
                "Listen for the dripping water, the vent and the side room's drone. Something is waiting in the office.\n\n" +
                "If you re-run an earlier phase builder, run Phase 4 and then this one again afterwards.",
                "OK");
        }

        // ============================================================================
        // Player
        // ============================================================================

        private static bool UpdatePlayer(int playerLayer)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                Camera cam = root.GetComponentInChildren<Camera>(true);
                Transform hud = root.transform.Find("HUD");
                var input = root.GetComponent<PlayerInputHandler>();
                var death = root.GetComponentInChildren<PlayerDeath>(true);
                if (cam == null || hud == null || input == null || death == null)
                {
                    EditorUtility.DisplayDialog(Title, "The Player is missing Phase 1-3 parts. Run those builders first.", "OK");
                    return false;
                }

                var inventory = GetOrAdd<PlayerInventory>(root);
                var menus = GetOrAdd<MenuStack>(root);
                var interactor = GetOrAdd<PlayerInteractor>(root);

                Transform audioTf = root.transform.Find("UIAudio");
                if (audioTf == null)
                {
                    audioTf = new GameObject("UIAudio").transform;
                    audioTf.SetParent(root.transform, false);
                }
                var uiAudio = GetOrAdd<AudioSource>(audioTf.gameObject);
                uiAudio.playOnAwake = false;
                uiAudio.spatialBlend = 0f;
                uiAudio.ignoreListenerPause = true;

                foreach (string n in new[] { "InteractPrompt", "Message", "Inventory", "NoteReader" })
                {
                    Transform existing = hud.Find(n);
                    if (existing != null) Object.DestroyImmediate(existing.gameObject);
                }

                InteractPromptUI prompt = BuildPrompt(hud, interactor);
                BuildMessage(hud, interactor);
                InventoryUI inventoryUi = BuildInventory(hud, uiAudio);
                NoteReaderUI reader = BuildNoteReader(hud, menus, uiAudio);
                Set(inventoryUi, ("input", input), ("menus", menus), ("inventory", inventory), ("noteReader", reader));

                // The death screen stays on top of everything.
                Transform deathScreen = hud.Find("DeathScreen");
                if (deathScreen != null) deathScreen.SetAsLastSibling();

                Set(menus, ("input", input), ("death", death), ("uiAudio", uiAudio), ("navigateClip", SoundBuilder.Load("UI/Navigate")));
                int mask = ~((1 << playerLayer) | (1 << 2)); // not the player itself, not trigger volumes
                Set(interactor, ("input", input), ("view", cam.transform), ("inventory", inventory),
                    ("noteReader", reader), ("menus", menus), ("mask", mask));

                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
                return prompt != null;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static InteractPromptUI BuildPrompt(Transform hud, PlayerInteractor interactor)
        {
            RectTransform rt = Panel("InteractPrompt", hud, new Vector2(0f, -70f), new Vector2(700f, 40f));
            Text label = Label("Label", rt, 22, TextAnchor.MiddleCenter, new Color(0.88f, 0.84f, 0.72f));
            Stretch(label.rectTransform);
            label.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(1.5f, -1.5f);
            var ui = rt.gameObject.AddComponent<InteractPromptUI>();
            Set(ui, ("interactor", interactor), ("group", rt.GetComponent<CanvasGroup>()), ("label", label));
            return ui;
        }

        private static void BuildMessage(Transform hud, PlayerInteractor interactor)
        {
            RectTransform rt = Panel("Message", hud, new Vector2(0f, -112f), new Vector2(1000f, 36f));
            Text label = Label("Label", rt, 20, TextAnchor.MiddleCenter, new Color(0.78f, 0.72f, 0.6f));
            Stretch(label.rectTransform);
            label.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(1.5f, -1.5f);
            var ui = rt.gameObject.AddComponent<MessageUI>();
            Set(ui, ("interactor", interactor), ("group", rt.GetComponent<CanvasGroup>()), ("label", label));
        }

        private static NoteReaderUI BuildNoteReader(Transform hud, MenuStack menus, AudioSource uiAudio)
        {
            RectTransform holder = Rect("NoteReader", hud);
            Stretch(holder);
            RectTransform content = Rect("Content", holder);
            Stretch(content);
            var group = content.gameObject.AddComponent<CanvasGroup>();

            Stretch(UiImage("Backdrop", content, new Color(0f, 0f, 0f, 0.82f)).rectTransform);
            Image paper = UiImage("Paper", content, new Color(0.8f, 0.76f, 0.64f));
            paper.rectTransform.sizeDelta = new Vector2(760f, 920f);

            Text title = Label("Title", paper.rectTransform, 30, TextAnchor.MiddleCenter, new Color(0.12f, 0.1f, 0.08f));
            TopStrip(title.rectTransform, -40f, 50f, 80f);

            RectTransform viewport = Rect("Viewport", paper.rectTransform);
            Stretch(viewport);
            viewport.offsetMin = new Vector2(55f, 80f);
            viewport.offsetMax = new Vector2(-55f, -110f);
            viewport.gameObject.AddComponent<RectMask2D>();

            Text body = Label("Body", viewport, 22, TextAnchor.UpperLeft, new Color(0.14f, 0.12f, 0.1f));
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            body.lineSpacing = 1.15f;
            TopStrip(body.rectTransform, 0f, 100f, 0f);

            Text hint = Label("Hint", paper.rectTransform, 18, TextAnchor.MiddleCenter, new Color(0.32f, 0.28f, 0.22f));
            RectTransform hrt = hint.rectTransform;
            hrt.anchorMin = new Vector2(0f, 0f);
            hrt.anchorMax = new Vector2(1f, 0f);
            hrt.pivot = new Vector2(0.5f, 0f);
            hrt.anchoredPosition = new Vector2(0f, 30f);
            hrt.sizeDelta = new Vector2(0f, 30f);
            hint.text = "[E] Close";

            var ui = holder.gameObject.AddComponent<NoteReaderUI>();
            Set(ui, ("menus", menus), ("group", group), ("title", title), ("body", body), ("viewport", viewport),
                ("scrollHint", hint), ("uiAudio", uiAudio), ("openClip", SoundBuilder.Load("Items/Paper")),
                ("closeClip", SoundBuilder.Load("UI/Close")));
            content.gameObject.SetActive(false);
            return ui;
        }

        private static InventoryUI BuildInventory(Transform hud, AudioSource uiAudio)
        {
            RectTransform holder = Rect("Inventory", hud);
            Stretch(holder);
            RectTransform content = Rect("Content", holder);
            Stretch(content);
            var group = content.gameObject.AddComponent<CanvasGroup>();

            Stretch(UiImage("Backdrop", content, new Color(0f, 0f, 0f, 0.85f)).rectTransform);
            Image panel = UiImage("Panel", content, new Color(0.07f, 0.07f, 0.07f, 0.95f));
            panel.rectTransform.sizeDelta = new Vector2(1100f, 640f);
            RectTransform prt = panel.rectTransform;

            Text header = Label("Header", prt, 30, TextAnchor.MiddleLeft, new Color(0.78f, 0.72f, 0.6f));
            TopLeft(header.rectTransform, new Vector2(40f, -30f), new Vector2(600f, 44f));
            header.text = "INVENTORY";

            RectTransform list = Rect("List", prt);
            TopLeft(list, new Vector2(40f, -100f), new Vector2(420f, 480f));

            // Row template (copied per entry at runtime).
            Image row = UiImage("RowTemplate", list, new Color(1f, 1f, 1f, 0.04f));
            TopLeft(row.rectTransform, Vector2.zero, new Vector2(420f, 30f));
            Image swatch = UiImage("Swatch", row.rectTransform, Color.white);
            swatch.rectTransform.anchorMin = swatch.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            swatch.rectTransform.anchoredPosition = new Vector2(18f, 0f);
            swatch.rectTransform.sizeDelta = new Vector2(14f, 14f);
            Text rowLabel = Label("Label", row.rectTransform, 20, TextAnchor.MiddleLeft, new Color(0.85f, 0.82f, 0.74f));
            Stretch(rowLabel.rectTransform);
            rowLabel.rectTransform.offsetMin = new Vector2(40f, 0f);

            Text empty = Label("Empty", list, 20, TextAnchor.UpperLeft, new Color(0.5f, 0.48f, 0.44f));
            TopLeft(empty.rectTransform, new Vector2(0f, -4f), new Vector2(420f, 30f));
            empty.text = "Nothing here yet.";

            Text detailTitle = Label("DetailTitle", prt, 26, TextAnchor.MiddleLeft, new Color(0.88f, 0.84f, 0.72f));
            TopLeft(detailTitle.rectTransform, new Vector2(500f, -100f), new Vector2(560f, 40f));
            Text detailBody = Label("DetailBody", prt, 19, TextAnchor.UpperLeft, new Color(0.7f, 0.67f, 0.6f));
            TopLeft(detailBody.rectTransform, new Vector2(500f, -150f), new Vector2(560f, 400f));
            detailBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            detailBody.verticalOverflow = VerticalWrapMode.Truncate;
            detailBody.lineSpacing = 1.15f;

            Text hint = Label("Hint", prt, 18, TextAnchor.MiddleCenter, new Color(0.55f, 0.52f, 0.46f));
            RectTransform hrt = hint.rectTransform;
            hrt.anchorMin = new Vector2(0f, 0f);
            hrt.anchorMax = new Vector2(1f, 0f);
            hrt.pivot = new Vector2(0.5f, 0f);
            hrt.anchoredPosition = new Vector2(0f, 24f);
            hrt.sizeDelta = new Vector2(0f, 30f);

            var ui = holder.gameObject.AddComponent<InventoryUI>();
            Set(ui, ("group", group), ("listRoot", list), ("rowTemplate", row.rectTransform), ("detailTitle", detailTitle),
                ("detailBody", detailBody), ("emptyLabel", empty), ("hint", hint), ("uiAudio", uiAudio),
                ("openClip", SoundBuilder.Load("UI/Open")), ("closeClip", SoundBuilder.Load("UI/Close")));
            row.gameObject.SetActive(false);
            content.gameObject.SetActive(false);
            return ui;
        }

        // ============================================================================
        // Level: a security office behind the right wall near the start
        // ============================================================================

        private static void BuildOffice(Transform level)
        {
            Transform wall = level.Find("Wall_Right");
            if (wall != null)
            {
                Material wallMat = wall.GetComponent<MeshRenderer>().sharedMaterial;
                Object.DestroyImmediate(wall.gameObject);
                // 1.2 m doorway at z 3.4-4.6.
                Block("Wall_Right_A", level, new Vector3(1.55f, 1.5f, 1.2f), new Vector3(0.1f, 3f, 4.4f), wallMat);
                Block("Wall_Right_B", level, new Vector3(1.55f, 1.5f, 19.3f), new Vector3(0.1f, 3f, 29.4f), wallMat);
                Block("Doorway_Top_R", level, new Vector3(1.55f, 2.6f, 4f), new Vector3(0.1f, 0.8f, 1.2f), wallMat);
            }
            if (level.Find("SecurityOffice") != null) return;

            Material concrete = MaterialOf(level, "Floor_Concrete_A");
            Material metal = MaterialOf(level, "Floor_Metal");
            Transform room = new GameObject("SecurityOffice").transform;
            room.SetParent(level, false);

            Block("Floor", room, new Vector3(3.6f, -0.05f, 4f), new Vector3(4.1f, 0.1f, 6.2f), concrete, "Concrete");
            Block("Ceiling", room, new Vector3(3.6f, 3.05f, 4f), new Vector3(4.1f, 0.1f, 6.2f), concrete);
            Block("Wall_East", room, new Vector3(5.65f, 1.5f, 4f), new Vector3(0.1f, 3f, 6.2f), concrete);
            Block("Wall_South", room, new Vector3(3.6f, 1.5f, 0.95f), new Vector3(4.1f, 3f, 0.1f), concrete);
            Block("Wall_North", room, new Vector3(3.6f, 1.5f, 7.05f), new Vector3(4.1f, 3f, 0.1f), concrete);

            Block("Desk", room, new Vector3(4.6f, 0.4f, 5.6f), new Vector3(1.8f, 0.8f, 0.8f), metal, "Metal");
            Block("Locker", room, new Vector3(2.2f, 1f, 6.6f), new Vector3(0.7f, 2f, 0.6f), metal, "Metal");
            Block("Monitor", room, new Vector3(4.6f, 1.02f, 5.85f), new Vector3(0.55f, 0.4f, 0.08f), readerMat);
            Visual(PrimitiveType.Cube, room, new Vector3(4.6f, 1.02f, 5.805f), Vector3.zero, new Vector3(0.48f, 0.33f, 0.005f),
                GlowMaterial("MonitorGlow", new Color(0.2f, 1.1f, 0.85f)));

            // Only the monitor lights the room (named so the lamp-buzz pass leaves it alone).
            var lightGo = new GameObject("Monitor_Light");
            lightGo.transform.SetParent(room, false);
            lightGo.transform.localPosition = new Vector3(4.6f, 1.2f, 5.3f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(0.4f, 1f, 0.85f);
            light.intensity = 1.6f;
            light.range = 4.5f;
            light.shadows = LightShadows.Soft;
        }

        /// <summary>Grows the Phase 4 runtime NavMesh box so it also covers the office (x up to 6.3).</summary>
        private static void WidenNavMesh()
        {
            var nav = Object.FindAnyObjectByType<RuntimeNavMesh>();
            if (nav == null) return;
            var so = new SerializedObject(nav);
            SerializedProperty size = so.FindProperty("size");
            if (size == null) return;
            Vector3 s = size.vector3Value;
            const float minX = -8.75f, maxX = 6.3f;
            s.x = maxX - minX;
            size.vector3Value = s;
            so.ApplyModifiedPropertiesWithoutUndo();
            Vector3 p = nav.transform.position;
            nav.transform.position = new Vector3((minX + maxX) * 0.5f, p.y, p.z);
        }

        // ============================================================================
        // Scene content
        // ============================================================================

        private static void BuildContent(Transform level, ItemData keycard, NoteData noteLog, NoteData noteReport, NoteData noteTorn)
        {
            GameObject existing = GameObject.Find("Phase5_Content");
            if (existing != null) Object.DestroyImmediate(existing);
            Transform root = new GameObject("Phase5_Content").transform;

            // --- Doors
            Transform doors = Group("Doors", root);
            BuildDoor("Door_SecurityOffice", doors, new Vector3(1.55f, 0f, 4f), 90f, 1.2f, 2.2f, DoorLock.Keycard, keycard);
            BuildDoor("Door_SideRoom", doors, new Vector3(-1.55f, 0f, 16f), -90f, 1.6f, 2.2f, DoorLock.Unlocked, null);

            // --- Keycard: on the side-room table, two steps from the sleeping Crawler
            Transform items = Group("Items", root);
            GameObject card = new GameObject("Keycard_Security");
            card.transform.SetParent(items, false);
            card.transform.SetPositionAndRotation(new Vector3(-4.55f, 0.8f, 17.45f), Quaternion.Euler(0f, 25f, 0f));
            Visual(PrimitiveType.Cube, card.transform, new Vector3(0f, 0.004f, 0f), Vector3.zero, new Vector3(0.086f, 0.006f, 0.054f),
                LitMaterial("KeycardPlastic", new Color(0.8f, 0.79f, 0.75f), 0f, 0.6f));
            Visual(PrimitiveType.Cube, card.transform, new Vector3(0f, 0.0045f, 0.014f), Vector3.zero, new Vector3(0.087f, 0.006f, 0.012f),
                GlowMaterial("KeycardStripe", new Color(2.6f, 1.5f, 0.25f)));
            var cardCol = card.AddComponent<BoxCollider>();
            cardCol.center = new Vector3(0f, 0.04f, 0f);
            cardCol.size = new Vector3(0.24f, 0.08f, 0.2f);
            var glow = new GameObject("Glow").AddComponent<Light>();
            glow.transform.SetParent(card.transform, false);
            glow.transform.localPosition = new Vector3(0f, 0.12f, 0f);
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.6f, 0.2f);
            glow.intensity = 0.35f;
            glow.range = 0.9f;
            glow.shadows = LightShadows.None;
            Set(card.AddComponent<ItemPickup>(), ("item", keycard), ("pickupClip", SoundBuilder.Load("Items/Keycard")));

            // Office loot: worth the trip.
            PlacePrefab(Root + "/Prefabs/Pickups/Ammo_Shells.prefab", items, new Vector3(5.15f, 0.8f, 5.55f), 20f);
            PlacePrefab(Root + "/Prefabs/BatteryPickup.prefab", items, new Vector3(2.85f, 0.02f, 6.4f), -30f);

            // --- Notes
            Transform notes = Group("Notes", root);
            NoteOnWall("Note_ShiftLog", notes, new Vector3(-1.49f, 1.45f, 2.2f), noteLog);
            NoteFlat("Note_IncidentReport", notes, new Vector3(4.2f, 0.802f, 5.5f), -15f, noteReport);
            NoteFlat("Note_TornPage", notes, new Vector3(-6.8f, 0.902f, 13.4f), 40f, noteTorn);

            // --- Scares
            Transform scares = Group("Scares", root);
            BuildOfficeScare(scares, level);
            BuildCorridorScare(scares, level);

            // --- Ambient audio zones
            Transform zones = Group("AudioZones", root);
            AmbienceMixer mixer = EnsureBaseAmbience();
            Zone("Zone_Water", zones, new Vector3(0f, 1.5f, 19f), new Vector3(3.2f, 3f, 6f), "Ambience/Drips", 0.45f, mixer, 0.75f, null);
            Zone("Zone_Vent", zones, new Vector3(0f, 1.5f, 25.5f), new Vector3(3.2f, 3f, 4.5f), "Ambience/VentWind", 0.4f, mixer, 0.6f, null);
            Zone("Zone_SideRoom", zones, new Vector3(-4.6f, 1.5f, 16.5f), new Vector3(6f, 3f, 8f), "Ambience/LowDrone", 0.5f, mixer, 0.35f,
                new[] { SoundBuilder.Load("Ambience/Creak_1"), SoundBuilder.Load("Ambience/Creak_2"), SoundBuilder.Load("Ambience/Creak_3") });
            Zone("Zone_Office", zones, new Vector3(3.6f, 1.5f, 4f), new Vector3(4f, 3f, 6f), "Ambience/LampBuzz", 0.15f, mixer, 0.6f, null);
        }

        private static Door BuildDoor(string name, Transform parent, Vector3 position, float yaw, float width, float height,
            DoorLock lockMode, ItemData item)
        {
            // Local axes: x across the opening, +z into the room behind it, origin at the floor in the middle.
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            var audio = go.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 1f;
            audio.rolloffMode = AudioRolloffMode.Linear;
            audio.minDistance = 1f;
            audio.maxDistance = 16f;

            Transform hinge = Node("Hinge", go.transform, new Vector3(-width * 0.5f, 0f, 0f));
            GameObject panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            panel.name = "Panel";
            panel.tag = "Metal";
            panel.transform.SetParent(hinge, false);
            panel.transform.localPosition = new Vector3(width * 0.5f, height * 0.5f, 0f);
            panel.transform.localScale = new Vector3(width - 0.03f, height - 0.02f, 0.06f);
            panel.GetComponent<MeshRenderer>().sharedMaterial = doorMat;
            foreach (float side in new[] { -1f, 1f })
                Visual(PrimitiveType.Cube, hinge, new Vector3(width - 0.12f, 1.02f, 0.05f * side), Vector3.zero,
                    new Vector3(0.14f, 0.03f, 0.035f), readerMat);

            // Locked: carve the doorway out of the NavMesh so enemies path around instead.
            var obstacle = hinge.gameObject.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.center = new Vector3(width * 0.5f, height * 0.5f, 0f);
            obstacle.size = new Vector3(width, height, 0.3f);
            obstacle.carving = true;
            obstacle.enabled = false;

            // Enemies walking into it from either side throw it open.
            Renderer status = null;
            if (lockMode == DoorLock.Keycard)
            {
                // Card reader on the near (corridor) side, beside the frame.
                Block("Reader", go.transform, new Vector3(width * 0.5f + 0.2f, 1.25f, -0.09f), new Vector3(0.12f, 0.2f, 0.04f), readerMat);
                status = Visual(PrimitiveType.Cube, go.transform, new Vector3(width * 0.5f + 0.2f, 1.32f, -0.112f), Vector3.zero,
                    new Vector3(0.07f, 0.025f, 0.008f), lockedMat).GetComponent<Renderer>();
            }

            var door = go.AddComponent<Door>();
            Set(door, ("prompt", "Open"), ("panel", hinge), ("audioSource", audio), ("blocker", obstacle), ("statusLight", status),
                ("lockedLight", lockedMat), ("unlockedLight", unlockedMat), ("lockMode", lockMode), ("requiredItem", item),
                ("openClip", SoundBuilder.Load("Doors/Hinge_Open")), ("closeClip", SoundBuilder.Load("Doors/Hinge_Close")),
                ("lockedClip", SoundBuilder.Load("Doors/Locked")), ("unlockClip", SoundBuilder.Load("Doors/Unlock")),
                ("bashClip", SoundBuilder.Load("Doors/Bash")));
            return door;
        }

        private static void BuildOfficeScare(Transform parent, Transform level)
        {
            // Look into the far corner of the office and something is standing there - for a moment.
            var go = new GameObject("Scare_Office");
            go.layer = 2;
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(3.6f, 1.2f, 4f);
            var trigger = go.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(3.8f, 2.4f, 5.8f);
            var sting = go.AddComponent<AudioSource>();
            sting.playOnAwake = false;
            sting.spatialBlend = 0f;

            Transform lookTarget = Node("LookTarget", parent, Vector3.zero);
            lookTarget.position = new Vector3(5.05f, 1.55f, 1.5f);

            Material skin = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/StalkerSkin.mat")
                            ?? LitMaterial("ApparitionSkin", new Color(0.06f, 0.05f, 0.05f), 0f, 0.3f);
            Material eyes = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/StalkerEyes.mat")
                            ?? GlowMaterial("ApparitionEyes", new Color(4f, 0.25f, 0.15f));
            Transform figure = Node("Apparition", parent, Vector3.zero);
            figure.SetPositionAndRotation(new Vector3(5.05f, 0f, 1.5f), Quaternion.LookRotation(new Vector3(-3f, 0f, 2.5f)));
            Visual(PrimitiveType.Capsule, figure, new Vector3(0f, 0.95f, 0f), Vector3.zero, new Vector3(0.42f, 0.95f, 0.32f), skin);
            Visual(PrimitiveType.Sphere, figure, new Vector3(0f, 1.82f, 0.03f), Vector3.zero, new Vector3(0.26f, 0.3f, 0.26f), skin);
            Visual(PrimitiveType.Sphere, figure, new Vector3(-0.055f, 1.85f, 0.14f), Vector3.zero, Vector3.one * 0.035f, eyes);
            Visual(PrimitiveType.Sphere, figure, new Vector3(0.055f, 1.85f, 0.14f), Vector3.zero, Vector3.one * 0.035f, eyes);

            Light monitor = level.Find("SecurityOffice/Monitor_Light")?.GetComponent<Light>();
            var scare = go.AddComponent<ScareEvent>();
            Set(scare, ("trigger", ScareTrigger.OnLookAt), ("lookTarget", lookTarget), ("lookAngle", 14f), ("sightMask", 1),
                ("sting", SoundBuilder.Load("Scares/Sting_1")), ("stingSource", sting), ("showTime", 0.45f),
                ("flickerTime", 1.1f), ("fear", 40f), ("cameraShake", 0.7f));
            if (monitor != null) SetArray(scare, "flickerLights", new Object[] { monitor });
            SetArray(scare, "showObjects", new Object[] { figure.gameObject });
            figure.gameObject.SetActive(false);
        }

        private static void BuildCorridorScare(Transform parent, Transform level)
        {
            // Leaving the water: a huge bang up in the vent ahead and the lamp behind you stutters.
            var go = new GameObject("Scare_Corridor");
            go.layer = 2;
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(0f, 1.2f, 22.6f);
            var trigger = go.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(3f, 2.4f, 0.8f);

            Transform bangPoint = Node("BangPoint", parent, Vector3.zero);
            bangPoint.position = new Vector3(0.4f, 2.6f, 27.5f);

            Light sickly = level.Find("Light_Sickly")?.GetComponent<Light>();
            var scare = go.AddComponent<ScareEvent>();
            Set(scare, ("trigger", ScareTrigger.OnEnter), ("worldClip", SoundBuilder.Load("Scares/Bang")), ("worldClipPoint", bangPoint),
                ("flickerTime", 1.6f), ("showTime", 0f), ("fear", 18f), ("cameraShake", 0.25f));
            if (sickly != null) SetArray(scare, "flickerLights", new Object[] { sickly });
        }

        private static AmbienceMixer EnsureBaseAmbience()
        {
            GameObject ambience = GameObject.Find("Ambience");
            if (ambience == null)
            {
                ambience = new GameObject("Ambience");
                var source = ambience.AddComponent<AudioSource>();
                source.clip = SoundBuilder.Load("Ambience/FacilityHum");
                source.loop = true;
                source.playOnAwake = true;
                source.spatialBlend = 0f;
                source.volume = 0.35f;
            }
            return GetOrAdd<AmbienceMixer>(ambience);
        }

        private static void Zone(string name, Transform parent, Vector3 center, Vector3 size, string loop, float volume,
            AmbienceMixer mixer, float duck, AudioClip[] oneShots)
        {
            var go = new GameObject(name);
            go.layer = 2;
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = size;
            var source = go.AddComponent<AudioSource>();
            source.clip = SoundBuilder.Load(loop);
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.volume = 0f;
            var zone = go.AddComponent<AmbientAudioZone>();
            Set(zone, ("loopSource", source), ("loopVolume", volume), ("baseAmbience", mixer), ("baseDuck", duck));
            if (oneShots != null) SetArray(zone, "oneShots", oneShots);
        }

        private static void NoteOnWall(string name, Transform parent, Vector3 position, NoteData note)
        {
            // Pinned to the left wall, facing into the corridor.
            GameObject go = NoteObject(name, parent, note);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, 3f));
            Visual(PrimitiveType.Cube, go.transform, Vector3.zero, Vector3.zero, new Vector3(0.006f, 0.297f, 0.21f), PaperMaterial());
            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(0.05f, 0.33f, 0.25f);
        }

        private static void NoteFlat(string name, Transform parent, Vector3 position, float yaw, NoteData note)
        {
            GameObject go = NoteObject(name, parent, note);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            Visual(PrimitiveType.Cube, go.transform, Vector3.zero, Vector3.zero, new Vector3(0.21f, 0.004f, 0.297f), PaperMaterial());
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.02f, 0f);
            col.size = new Vector3(0.25f, 0.05f, 0.33f);
        }

        private static GameObject NoteObject(string name, Transform parent, NoteData note)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Set(go.AddComponent<NotePickup>(), ("note", note), ("pickupClip", SoundBuilder.Load("Items/Paper")));
            return go;
        }

        private static Material PaperMaterial() => LitMaterial("Paper", new Color(0.82f, 0.79f, 0.68f), 0f, 0.1f);

        private static void PlacePrefab(string path, Transform parent, Vector3 position, float yaw)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) return;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        }

        // ============================================================================
        // Notes (assets are created once; edit their text in the Inspector)
        // ============================================================================

        private static NoteData Note(string file, string title, string body)
        {
            var note = LoadOrCreate<NoteData>(NotesDir + "/" + file + ".asset", out bool created);
            if (created)
            {
                note.title = title;
                note.body = body;
                EditorUtility.SetDirty(note);
            }
            return note;
        }

        private const string ShiftLogText =
            "Day 41.\n\n" +
            "Power is down to the emergency circuit again. Maintenance says the generators are fine. Maintenance says a lot of things.\n\n" +
            "Containment asked us to stop using the service corridor after the water section. Nobody explained why. " +
            "Nobody needed to - you can hear them in the walls when the hum drops.\n\n" +
            "I left the security office keycard in the storage room, on the table. If you need the office, take it. " +
            "Walk softly in there. Don't wake anything.\n\n" +
            "- R.";

        private const string IncidentReportText =
            "INCIDENT REPORT 7-C - CONTAINMENT BREACH, SUBLEVEL 3\n\n" +
            "SUBJECT CLASS: CRAWLER\n" +
            "Near-blind. Tracks by sound with frightening precision. Metal grating and standing water carry footsteps " +
            "much further than concrete. Staff moving slowly and crouched were not detected at four metres. " +
            "Gunfire draws every specimen within range. Light attracts them: a lit torch is visible to them " +
            "long before they are visible to you.\n\n" +
            "SUBJECT CLASS: STALKER\n" +
            "Excellent vision. Follows fixed routes. Observed to slow, almost to stop, while being looked at directly - " +
            "and to close the distance the moment observers look away. Do not turn your back on it. Aim for the head.\n\n" +
            "Both classes force open unlocked doors. Locked doors hold.\n\n" +
            "RECOMMENDATION\n" +
            "Seal sublevel 3. Do not attempt recovery of personnel.\n\n" +
            "ADDENDUM (handwritten)\n" +
            "They didn't seal it. They locked us in with them. If you found this, the office door still locks from the reader. " +
            "Lock yourself in and wait. That's what I'm going to do.\n\n" +
            "It's been standing in the corner for an hour.";

        private const string TornPageText =
            "...counted the footsteps above the ceiling again. Eleven. There are only nine of us left.\n\n" +
            "If you're reading this, keep your light low and keep moving.";

        // ============================================================================
        // UI helpers
        // ============================================================================

        private static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        /// <summary>A centred, fading panel (CanvasGroup) at an offset from the screen centre.</summary>
        private static RectTransform Panel(string name, Transform parent, Vector2 position, Vector2 size)
        {
            RectTransform rt = Rect(name, parent);
            rt.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return rt;
        }

        private static Image UiImage(string name, Transform parent, Color color)
        {
            RectTransform rt = Rect(name, parent);
            var image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static Text Label(string name, Transform parent, int size, TextAnchor alignment, Color color)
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

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        /// <summary>Full width (minus margin) strip hanging from the top edge.</summary>
        private static void TopStrip(RectTransform rt, float y, float height, float margin)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, y);
            rt.sizeDelta = new Vector2(-margin, height);
        }

        private static void TopLeft(RectTransform rt, Vector2 position, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }

        // ============================================================================
        // Scene helpers
        // ============================================================================

        private static Transform Group(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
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

        /// <summary>Unlit with an HDR colour, so bloom makes it glow in the dark.</summary>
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

        private static T GetOrAdd<T>(GameObject go) where T : Component
        {
            T component = go.GetComponent<T>();
            return component != null ? component : go.AddComponent<T>();
        }

        /// <summary>Sets serialized fields by name (float, int/LayerMask, bool, string, enum, vectors, object references).</summary>
        private static void Set(Object target, params (string field, object value)[] values)
        {
            var so = new SerializedObject(target);
            foreach ((string field, object value) in values)
            {
                SerializedProperty p = so.FindProperty(field);
                if (p == null) { Debug.LogWarning($"[Phase 5] {target.GetType().Name}.{field} not found."); continue; }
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
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetArray(Object target, string field, Object[] items)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(field);
            p.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
