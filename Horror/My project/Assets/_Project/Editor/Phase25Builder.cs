using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using HorrorGame.AI;
using HorrorGame.Combat;
using HorrorGame.Core;
using HorrorGame.Environment;
using HorrorGame.Interaction;
using HorrorGame.Items;
using HorrorGame.Lighting;
using HorrorGame.Player;
using HorrorGame.Saving;
using HorrorGame.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Debug = UnityEngine.Debug;
using K = HorrorGame.EditorTools.Phase11LevelBuilder;
using P = HorrorGame.EditorTools.Phase12StoryBuilder;
using P6 = HorrorGame.EditorTools.Phase6GameLoopBuilder;
using Kit = HorrorGame.EditorTools.Phase25Kit;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// Phase 25: two new levels (the Ward, the drift of 1987), the Warden, night vision goggles, less ammunition, more
    /// stamina, a choice of difficulty, new puzzles, chases, scares, scenes and backstory. "Everything" rebuilds all earlier
    /// phases first; "Only" redoes this phase on the game as it is. Design: Docs/Phase25_Design.md.
    /// </summary>
    public static class Phase25Builder
    {
        private const string Title = "Phase 25 - The Ward and the first drift", MonsterDir = "Assets/_Project/Prefabs/Enemies/Monsters";

        [MenuItem("Horror/Build Phase 25 (Everything)", priority = -2)]
        public static void Build()
        {
            if (Run()) EditorUtility.DisplayDialog(Title, "Done. Open the MainMenu scene and press Play.", "OK");
        }

        [MenuItem("Horror/Build Phase 25 Only", priority = -1)]
        public static void BuildOnly() => Only();

        public static bool Run() => Phase22Builder.Run() && Only();

        /// <summary>Everything that is not in the scene: sounds, bodies, the Warden, the player, the menu.</summary>
        public static bool Assets()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("[Phase 25] Stop Play mode first."); return false; }
            var clock = Stopwatch.StartNew();
            HorrorSounds.Render();
            DeadWorker.Make();
            P6.InitUi();
            K.LoadMaterials();
            Phase9MonsterBuilder.One("Warden");
            Stamina();
            Phase25Drift.GogglesItem();
            PatchPlayer();
            Menu();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Phase 25] Assets ready, {clock.Elapsed.TotalSeconds:0} s.");
            return true;
        }

        public static bool Only() => Assets() && Levels();

        /// <summary>The scene.</summary>
        public static bool Levels()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("[Phase 25] Stop Play mode first."); return false; }
            var clock = Stopwatch.StartNew();
            Scene scene = EditorSceneManager.OpenScene(P6.GameScenePath, OpenSceneMode.Single);
            P6.InitUi();
            K.LoadMaterials();
            ObjectiveData[] ward = Phase25Ward.Objectives(), drift = Phase25Drift.Objectives();
            foreach (ObjectiveData o in ward) Phase17LevelBuilder.InsertObjective(o, "Obj_8_CutPower");
            foreach (ObjectiveData o in drift) Phase17LevelBuilder.InsertObjective(o, "Obj_12_Overrides");
            Phase25Ward.Build();
            Phase25Drift.Build();
            K.RefreshDatabase();
            Lifts();
            Radio();
            (int scares, int bodies) = Phase25Scares.Place();
            int beats = Phase25Story.Place();
            HorrorSounds.Apply();
            Phase22Lifts.Build();
            Regions();
            string supplies = Supplies();
            Transform probeRoot = Fresh("Phase25_Probes");
            int probes = Phase16GraphicsBuilder.AddProbes(probeRoot, z => z.transform.position.x > 210f);
            MapBaker.PlaceTracker(MapBaker.Bake());
            K.RefreshDatabase();
            int ids = P6.AssignSaveIds();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            EditorSceneManager.OpenScene(P6.MenuScenePath, OpenSceneMode.Single);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Phase 25] Done: {scares} scares, {bodies} bodies, {beats} story beats, {probes} probes, {supplies}, {VoiceLines.Missing} lines without a voice, {ids} saved objects, {clock.Elapsed.TotalSeconds:0} s.");
            return true;
        }

        private static Transform Fresh(string name)
        {
            GameObject old = GameObject.Find(name);
            if (old != null) Object.DestroyImmediate(old);
            return new GameObject(name).transform;
        }

        // ============================================================================ the ways between the levels

        private static void Lifts()
        {
            LiftRide[] rides = Object.FindObjectsByType<LiftRide>(FindObjectsInactive.Include);
            Door Arrival(float x) => Object.FindObjectsByType<Door>(FindObjectsInactive.Include).First(d => d.name == "Door_ArrivalLift" && Mathf.Abs(d.transform.position.x - x) < 26f);
            void Ride(string name, Transform root, Door from, Door to, ObjectiveData needs, ObjectiveData completes, string checkpoint) =>
                P.LiftRideAt(name, root, from.transform.position + from.transform.forward * 1.15f + Vector3.up * 1.1f, from, from.transform, to, to.transform, needs, completes, checkpoint);
            foreach ((string name, Door to, string checkpoint) in new[] { ("LiftRide_2to3", Phase25Ward.ArrivalDoor, "ward_cell"), ("LiftRide_3to4", Phase25Drift.ArrivalDoor, "drift_arrival") })
                P6.Set(rides.First(r => r.name == name), ("arriveDoor", to), ("arriveAnchor", to.transform), ("checkpointId", checkpoint));
            Ride("LiftRide_Ward", GameObject.Find(Phase25Ward.RootName).transform, Phase25Ward.LiftDoor, Arrival(120f), Phase25Ward.Guns, Phase25Ward.Lift, "sublevel5_arrival");
            Ride("LiftRide_Drift", GameObject.Find(Phase25Drift.RootName).transform, Phase25Drift.LiftDoor, Arrival(180f), Phase25Drift.Bell, Phase25Drift.Lift, "sublevel6_arrival");
        }

        /// <summary>Saves from before this phase that are already below the new levels must not be sent back to them.</summary>
        private static void Regions()
        {
            var so = new SerializedObject(Object.FindAnyObjectByType<GameManager>());
            SerializedProperty list = so.FindProperty("regions");
            var all = new[] { (94f, 146f, Phase25Ward.Lift), (154f, 206f, Phase25Drift.Lift) };
            list.arraySize = all.Length;
            for (int i = 0; i < all.Length; i++)
            {
                SerializedProperty r = list.GetArrayElementAtIndex(i);
                r.FindPropertyRelative("minX").floatValue = all[i].Item1;
                r.FindPropertyRelative("maxX").floatValue = all[i].Item2;
                r.FindPropertyRelative("passed").objectReferenceValue = all[i].Item3;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Every third medkit is gone on Normal, another third on Nightmare.</summary>
        private static string Supplies()
        {
            GameObject[] kits = Object.FindObjectsByType<HorrorGame.Healing.MedkitPickup>(FindObjectsInactive.Include).Select(m => m.gameObject).OrderBy(g => Mathf.Round(g.transform.position.x / 60f)).ThenBy(g => g.transform.position.z).ThenBy(g => g.transform.position.x).ToArray();
            var rules = Fresh("Phase25_Supplies").gameObject.AddComponent<SupplyRules>();
            Object[] a = kits.Where((_, i) => i % 3 == 1).ToArray(), b = kits.Where((_, i) => i % 3 == 2).ToArray();
            P6.SetArray(rules, "goneOnNormal", a);
            P6.SetArray(rules, "goneOnNightmare", b);
            return $"{kits.Length} medkits ({kits.Length - a.Length} on Normal, {kits.Length - a.Length - b.Length} on Nightmare)";
        }

        // ============================================================================ the forest radio

        private static void Radio()
        {
            Transform root = Fresh("Phase25_Radio");
            float X(float x) => Phase22Forest.OX + x;
            Physics.SyncTransforms();
            Vector3 Ground(float x, float z) => Physics.Raycast(new Vector3(X(x), 9f, z), Vector3.down, out RaycastHit hit, 14f, 1, QueryTriggerInteraction.Ignore) ? hit.point : new Vector3(X(x), 0f, z);
            Vector3 at = Ground(12.5f, 52f);
            if (Physics.CheckBox(at + Vector3.up * 1.3f, new Vector3(0.8f, 0.8f, 0.5f), Quaternion.identity, 1, QueryTriggerInteraction.Ignore)) Debug.LogWarning("[Phase 25] Something stands where the radio post should be.");
            // A rescue post: two poles, a board, and a box under it.
            foreach (float x in new[] { -0.6f, 0.6f }) K.Block("Pole", root, at + new Vector3(x, 1.05f, 0.07f), new Vector3(0.1f, 2.1f, 0.1f), K.rustMat, "Metal");
            K.Block("Board", root, at + new Vector3(0f, 1.45f, 0.04f), new Vector3(1.4f, 0.95f, 0.05f), K.woodMat, "Wood");
            TunerPanel radio = Phase25Puzzles.Tuner("Puzzle_ForestRadio", root, at, 0f, "MINE RESCUE  -  EMERGENCY SET", 966, Phase25Story.Broadcast(), "A click, and the lid of the rescue box under it springs open.");
            GameObject box = Kit.Switched("RescueBox", root, false);
            K.Place("Medkit", box.transform, at + new Vector3(-0.35f, 0.05f, -0.75f), 20f);
            K.Place("BatteryPickup", box.transform, at + new Vector3(0f, 0.05f, -0.85f), 60f);
            K.Place("Ammo_Pistol", box.transform, at + new Vector3(0.35f, 0.05f, -0.75f), 340f);
            UnityEventTools.AddBoolPersistentListener(PuzzleKit.Solved(radio), box.SetActive, true);
            K.OX = Phase22Forest.OX;
            Kit.Note(root, Phase25Story.N("Note_L0_Radio"), 1.2f, 44.8f, 35f, 5f);
            K.OX = 60f;
        }

        // ============================================================================ the player

        private static void Stamina()
        {
            var s = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/_Project/Settings/PlayerSettings.asset");
            P6.Set(s, ("sprintDrainPerSecond", 10f), ("regenPerSecond", 16f), ("regenDelay", 1f), ("jumpStaminaCost", 8f), ("exhaustionRecoveryThreshold", 25f));
            EditorUtility.SetDirty(s);
        }

        private static void PatchPlayer()
        {
            GameObject player = PrefabUtility.LoadPrefabContents(P6.PlayerPrefabPath);
            try
            {
                Transform cam = player.transform.Find("CameraRoot/PlayerCamera"), hud = player.transform.Find("HUD");
                foreach (Transform old in new[] { player.transform.Find("NightVision"), cam.Find("Infrared"), cam.Find("HandLight"), hud.Find("NightVision") }) if (old != null) Object.DestroyImmediate(old.gameObject);

                var lamp = new GameObject("Infrared").AddComponent<Light>();
                lamp.transform.SetParent(cam, false);
                lamp.transform.localPosition = new Vector3(0f, 0.05f, -0.05f);
                lamp.type = LightType.Spot;
                lamp.color = Color.white;
                lamp.intensity = 26f;
                lamp.range = 34f;
                lamp.spotAngle = 118f;
                lamp.innerSpotAngle = 60f;
                lamp.shadows = LightShadows.None;
                lamp.enabled = false;

                Light hands = new GameObject("HandLight").AddComponent<Light>();
                hands.transform.SetParent(cam, false);
                hands.transform.localPosition = new Vector3(-0.35f, 0.35f, -0.15f);
                hands.type = LightType.Point;
                hands.intensity = 0.1f;
                hands.range = 2.5f;
                hands.shadows = LightShadows.None;
                hands.enabled = false;
                hands.gameObject.AddComponent<UniversalAdditionalLightData>().renderingLayers = 2;
                var go = new GameObject("NightVision");
                go.transform.SetParent(player.transform, false);
                var volume = go.AddComponent<Volume>();
                volume.isGlobal = true;
                volume.priority = 60f;
                volume.sharedProfile = Picture();
                volume.enabled = false;
                AudioSource click = Quiet(go, false), hum = Quiet(go, true);
                hum.clip = SoundBuilder.Load("Ambience/ElectricBuzz");
                hum.volume = 0.05f;
                hum.pitch = 1.9f;

                // What the glass adds: dark edges, lines, a mark that it is on.
                RectTransform panel = P6.Rect("NightVision", hud);
                P6.Stretch(panel);
                panel.SetAsFirstSibling(); // under everything that has to be read
                var group = panel.gameObject.AddComponent<CanvasGroup>();
                group.blocksRaycasts = group.interactable = false;
                Image glass = P6.UiImage("Glass", panel, Color.white, false);
                glass.sprite = Glass();
                P6.Stretch(glass.rectTransform);
                Text mark = P6.Label("Mark", panel, 20, TextAnchor.UpperCenter, new Color(0.6f, 1f, 0.65f, 0.75f));
                mark.text = "NV";
                RectTransform mr = mark.rectTransform;
                mr.anchorMin = mr.anchorMax = mr.pivot = new Vector2(0.5f, 1f);
                mr.anchoredPosition = new Vector2(0f, -64f);
                mr.sizeDelta = new Vector2(200f, 30f);
                Phase21Hud.Font(mark, false);
                P6.SetLayerRecursively(panel.gameObject, hud.gameObject.layer);
                panel.gameObject.SetActive(false);

                P6.Set(go.AddComponent<NightVision>(), ("input", player.GetComponent<PlayerInputHandler>()), ("inventory", player.GetComponentInChildren<PlayerInventory>(true)), ("flashlight", player.GetComponentInChildren<HorrorGame.Lighting.Flashlight>(true)),
                    ("health", player.GetComponent<Health>()), ("goggles", Phase25Drift.Goggles), ("volume", volume), ("infrared", lamp), ("handLight", hands), ("overlay", group), ("audioSource", click), ("onClip", HorrorSounds.Clip("Goggles_On")), ("offClip", HorrorSounds.Clip("Goggles_Off")), ("hum", hum));
                PrefabUtility.SaveAsPrefabAsset(player, P6.PlayerPrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(player); }
        }

        private static AudioSource Quiet(GameObject go, bool loop)
        {
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false; s.spatialBlend = 0f; s.loop = loop;
            return s;
        }

        private static VolumeProfile Picture()
        {
            const string path = "Assets/_Project/Settings/NightVision.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null) { profile = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(profile, path); }
            foreach (VolumeComponent c in profile.components.ToArray()) if (c != null) Object.DestroyImmediate(c, true);
            profile.components.Clear();
            T Add<T>() where T : VolumeComponent
            {
                var c = profile.Add<T>(true);
                c.name = typeof(T).Name;
                AssetDatabase.AddObjectToAsset(c, profile);
                return c;
            }
            var colour = Add<ColorAdjustments>();
            colour.postExposure.value = 1.5f;
            colour.contrast.value = 12f;
            // Every colour becomes green light. (A colour filter would be greyed out again by the saturation, which comes after it.)
            var mix = Add<ChannelMixer>();
            foreach ((ClampedFloatParameter r, ClampedFloatParameter g, ClampedFloatParameter b, float k) in new[]
                     { (mix.redOutRedIn, mix.redOutGreenIn, mix.redOutBlueIn, 0.24f), (mix.greenOutRedIn, mix.greenOutGreenIn, mix.greenOutBlueIn, 1f), (mix.blueOutRedIn, mix.blueOutGreenIn, mix.blueOutBlueIn, 0.3f) })
            { r.value = 38f * k; g.value = 50f * k; b.value = 22f * k; }
            var grain = Add<FilmGrain>();
            grain.type.value = FilmGrainLookup.Medium4;
            grain.intensity.value = 0.85f;
            grain.response.value = 0.35f;
            var edge = Add<Vignette>();
            edge.intensity.value = 0.42f;
            edge.smoothness.value = 0.5f;
            var bloom = Add<Bloom>();
            bloom.threshold.value = 0.85f;
            bloom.intensity.value = 1.1f;
            bloom.scatter.value = 0.62f;
            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static Sprite Glass()
        {
            const string path = "Assets/_Project/Textures/UI/P25_Glass.png";
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (s != null) return s;
            const int w = 960, h = 540;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = (x - w / 2f) / (h / 2f), v = (y - h / 2f) / (h / 2f), d = float.PositiveInfinity;
                    foreach (float c in new[] { -0.55f, 0.55f }) d = Mathf.Min(d, new Vector2(u - c, v).magnitude); // two tubes that overlap
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.02f, 1.42f, d)) * 0.96f;
                    if (y % 4 < 2) a = Mathf.Max(a, 0.055f);
                    t.SetPixel(x, y, new Color(0f, 0.015f, 0.004f, a));
                }
            System.IO.File.WriteAllBytes(path, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path);
            var im = (TextureImporter)AssetImporter.GetAtPath(path);
            im.textureType = TextureImporterType.Sprite;
            im.alphaIsTransparency = true;
            im.mipmapEnabled = false;
            im.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // ============================================================================ how hard?

        private static void Menu()
        {
            Scene scene = EditorSceneManager.OpenScene(P6.MenuScenePath, OpenSceneMode.Single);
            Transform canvas = GameObject.Find("MenuCanvas").transform;
            Transform old = canvas.Find("Difficulty");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            RectTransform panel = P6.Rect("Difficulty", canvas);
            P6.LeftMiddle(panel, new Vector2(140f, -70f), new Vector2(760f, 420f));
            panel.SetSiblingIndex(canvas.Find("Buttons").GetSiblingIndex() + 1);
            var group = panel.gameObject.AddComponent<CanvasGroup>();
            AudioSource hover = canvas.GetComponentsInChildren<AudioSource>(true).FirstOrDefault(a => a.name.Contains("Hover"));
            if (hover == null) hover = Phase14MenuBuilder.HoverSource(canvas);
            var buttons = new List<Object>();
            (string name, string text)[] all =
            {
                ("Easy", "Enemies hit softly. Ammunition nearly as before."),
                ("Normal", "Half the ammunition, fewer medkits. The way it is meant."),
                ("Nightmare", "A handful of bullets. He finds you in the locker."),
            };
            RectTransform host = P6.Rect("List", panel);
            P6.LeftMiddle(host, new Vector2(0f, 0f), new Vector2(420f, 420f));
            for (int i = 0; i < 4; i++)
            {
                Button b = P6.MakeButton(host, i < 3 ? all[i].name : "Back", i < 3 ? all[i].name : "Back", new Vector2(0f, 130f - 82f * i - (i == 3 ? 14f : 0f)));
                Phase14MenuBuilder.StyleButton(b, hover);
                Phase21Hud.Font(b.GetComponentInChildren<Text>(), false);
                buttons.Add(b);
                if (i == 3) continue;
                Text t = P6.Label("Text_" + all[i].name, panel, 19, TextAnchor.MiddleLeft, new Color(0.68f, 0.64f, 0.58f));
                t.text = all[i].text;
                RectTransform rt = t.rectTransform;
                P6.LeftMiddle(rt, new Vector2(440f, 130f - 82f * i), new Vector2(520f, 60f));
                Phase21Hud.Font(t, false);
            }
            var menu = Object.FindAnyObjectByType<MainMenuUI>();
            P6.Set(menu, ("difficulty", group), ("difficultyBack", buttons[3]));
            P6.SetArray(menu, "difficultyButtons", buttons.Take(3).ToArray());
            Transform version = canvas.Find("Version");
            if (version != null) version.GetComponent<Text>().text = "v2.0   -   7 levels   -   the facility remembers you";
            panel.gameObject.SetActive(false);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
