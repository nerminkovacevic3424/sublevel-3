using HorrorGame.Events;
using HorrorGame.Feedback;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// One-click setup for Phase 13 (sound overhaul): menu Horror > Build Phase 13 Sound.
    /// Runs Phases 6-12 first, then:
    /// - adaptive music (MusicDirector: calm / tension / chase layers plus stingers),
    /// - distant atmospheric sounds around the player,
    /// - a reverb zone sized to every ambience zone (halls echo, small rooms stay dry),
    /// - low-health muffling on the player's ears (HurtAudioFilter).
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Phase13SoundBuilder
    {
        private const string Title = "Phase 13 builder";

        [MenuItem("Horror/Build Phase 13 Sound", priority = 12)]
        [MenuItem("Tools/Horror/Build Phase 13 Sound", priority = 12)]
        [MenuItem("Assets/Horror/Build Phase 13 Sound", priority = 12)]
        public static void Build()
        {
            if (!Run()) return;
            EditorUtility.DisplayDialog(Title,
                "Done! The MainMenu scene is open - press Play.\n\n" +
                "Music now follows the danger: a calm drone, a tension pulse when something is searching, " +
                "drums when you're being chased. Rooms echo, the facility groans in the distance and " +
                "low health muffles your hearing.\n\nIf you re-run an earlier phase builder, run this one again afterwards.",
                "OK");
        }

        internal static bool Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(Title, "Stop Play mode first, then run the builder again.", "OK");
                return false;
            }
            if (!Phase17LevelBuilder.Run()) return false;
            try
            {
                EditorUtility.DisplayProgressBar(Title, "Generating music...", 0.2f);
                SoundBuilder.EnsureGenerated();
                AssetDatabase.Refresh();
                SetStreaming("Music/Near", "Music/Calm", "Music/Tension", "Music/Chase", "Music/Menu", "Music/Ending");
                PatchPlayer();

                EditorUtility.DisplayProgressBar(Title, "Scene audio...", 0.6f);
                var scene = EditorSceneManager.OpenScene(Phase6GameLoopBuilder.GameScenePath, OpenSceneMode.Single);
                GameObject old = GameObject.Find("Phase13_Audio");
                if (old != null) Object.DestroyImmediate(old);
                var root = new GameObject("Phase13_Audio").transform;
                BuildMusic(root);
                BuildDistant(root);
                int zones = BuildReverb();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                EditorSceneManager.OpenScene(Phase6GameLoopBuilder.MenuScenePath, OpenSceneMode.Single);
                AssetDatabase.SaveAssets();
                Debug.Log($"[Phase 13] Sound overhaul built ({zones} reverb zones).");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
            return true;
        }

        private static void SetStreaming(params string[] names)
        {
            foreach (string n in names)
            {
                AudioClip clip = SoundBuilder.Load(n);
                if (clip == null) continue;
                var importer = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(clip)) as AudioImporter;
                if (importer == null) continue;
                AudioImporterSampleSettings s = importer.defaultSampleSettings;
                if (s.loadType == AudioClipLoadType.Streaming) continue;
                s.loadType = AudioClipLoadType.Streaming;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.6f;
                importer.defaultSampleSettings = s;
                importer.SaveAndReimport();
            }
        }

        private static void BuildMusic(Transform root)
        {
            var go = new GameObject("MusicDirector");
            go.transform.SetParent(root, false);
            AudioSource Layer(string name, string clip)
            {
                var child = new GameObject(name);
                child.transform.SetParent(go.transform, false);
                var s = child.AddComponent<AudioSource>();
                s.clip = SoundBuilder.Load(clip);
                s.loop = true;
                s.playOnAwake = false;
                s.spatialBlend = 0f;
                s.volume = 0f;
                s.priority = 16;
                s.bypassReverbZones = true;
                return s;
            }
            AudioSource calm = Layer("Calm", "Music/Calm");
            AudioSource tension = Layer("Tension", "Music/Tension");
            AudioSource chase = Layer("Chase", "Music/Chase");
            AudioSource near = Layer("Near", "Music/Near");
            AudioSource stinger = Layer("Stinger", "Music/Stinger_1");
            stinger.clip = null;
            stinger.loop = false;
            stinger.volume = 1f;
            var director = go.AddComponent<MusicDirector>();
            Phase6GameLoopBuilder.Set(director, ("calm", calm), ("tension", tension), ("chase", chase), ("near", near), ("stingerSource", stinger));
            Phase6GameLoopBuilder.SetArray(director, "stingers", new Object[] { SoundBuilder.Load("Music/Stinger_1"), SoundBuilder.Load("Music/Stinger_2") });
        }

        private static void BuildDistant(Transform root)
        {
            var go = new GameObject("DistantSounds");
            go.transform.SetParent(root, false);
            var d = go.AddComponent<DistantSounds>();
            Phase6GameLoopBuilder.SetArray(d, "clips", new Object[]
            {
                SoundBuilder.Load("Distant/MetalGroan"), SoundBuilder.Load("Distant/Scream"), SoundBuilder.Load("Distant/Knock"),
                SoundBuilder.Load("Distant/PipeBang"), SoundBuilder.Load("Distant/Steps"), SoundBuilder.Load("Distant/Whisper"),
                SoundBuilder.Load("Distant/Moan"), SoundBuilder.Load("Distant/Drag"),
            });
        }

        /// <summary>One reverb zone per ambience zone, its character picked from the room's size and shape.</summary>
        private static int BuildReverb()
        {
            int count = 0;
            foreach (AmbientAudioZone zone in Object.FindObjectsByType<AmbientAudioZone>(FindObjectsInactive.Include))
            {
                var box = zone.GetComponent<BoxCollider>();
                if (box == null) continue;
                var old = zone.GetComponent<AudioReverbZone>();
                if (old != null) Object.DestroyImmediate(old);
                Vector3 size = Vector3.Scale(box.size, zone.transform.lossyScale);
                float small = Mathf.Min(size.x, size.z), large = Mathf.Max(size.x, size.z);
                float area = size.x * size.z, height = size.y;
                var reverb = zone.gameObject.AddComponent<AudioReverbZone>();
                string n = zone.name.ToLowerInvariant();
                reverb.reverbPreset =
                    n.Contains("tunnel") || n.Contains("vent") ? AudioReverbPreset.SewerPipe :
                    area > 250f || height > 5f ? AudioReverbPreset.Cave :
                    large / Mathf.Max(small, 0.1f) > 2.5f ? AudioReverbPreset.Hallway :
                    area < 45f ? AudioReverbPreset.Room :
                    AudioReverbPreset.Stoneroom;
                reverb.minDistance = small * 0.5f;
                reverb.maxDistance = large * 0.5f + 1.5f;
                count++;
            }
            return count;
        }

        private static void PatchPlayer()
        {
            GameObject player = PrefabUtility.LoadPrefabContents(Phase6GameLoopBuilder.PlayerPrefabPath);
            try
            {
                var listener = player.GetComponentInChildren<AudioListener>(true);
                if (listener == null) { Debug.LogWarning("[Phase 13] No AudioListener in the player prefab."); return; }
                GameObject ears = listener.gameObject;
                if (ears.GetComponent<AudioLowPassFilter>() == null) ears.AddComponent<AudioLowPassFilter>().cutoffFrequency = 22000f;
                var filter = ears.GetComponent<HurtAudioFilter>() ?? ears.AddComponent<HurtAudioFilter>();
                Phase6GameLoopBuilder.Set(filter, ("health", player.GetComponent<HorrorGame.Combat.Health>()));
                PrefabUtility.SaveAsPrefabAsset(player, Phase6GameLoopBuilder.PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(player);
            }
        }
    }
}
