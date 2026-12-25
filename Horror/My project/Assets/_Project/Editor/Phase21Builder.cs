using System.Diagnostics;
using HorrorGame.Map;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// Phase 21: real furniture, hiding places, a map, a new HUD, new monster sounds and scares, and the
    /// story. "Everything" rebuilds all earlier phases first; "Only" redoes this phase on the game as it is.
    /// </summary>
    public static class Phase21Builder
    {
        private const string Title = "Phase 21 - Furniture, hiding, map, HUD, scares and story";

        [MenuItem("Horror/Build Phase 21 (Everything)", priority = 0)]
        public static void Build()
        {
            if (Run()) EditorUtility.DisplayDialog(Title, "Done. Open the MainMenu scene and press Play.", "OK");
        }

        [MenuItem("Horror/Build Phase 21 Only", priority = 1)]
        public static void BuildOnly() => Only();

        public static bool Run() => Phase19PolishBuilder.Run() && Only();

        public static bool Only()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[Phase 21] Stop Play mode first.");
                return false;
            }
            var clock = Stopwatch.StartNew();
            HorrorSounds.Render();
            Phase6GameLoopBuilder.InitUi();
            Phase21Hud.PatchPlayer();
            Scene scene = EditorSceneManager.OpenScene(Phase6GameLoopBuilder.GameScenePath, OpenSceneMode.Single);
            MoveSteamPipe();
            Phase21Furniture.Furnish();
            HorrorSounds.Apply();
            int scares = Phase21Scares.Place();
            int beats = Phase21Story.Place();
            MapData map = MapBaker.Bake();
            MapBaker.PlaceTracker(map);
            Phase21Hud.Scene();
            int ids = Phase6GameLoopBuilder.AssignSaveIds();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            scene = EditorSceneManager.OpenScene(Phase6GameLoopBuilder.MenuScenePath, OpenSceneMode.Single);
            Phase21Hud.Fonts();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Phase 21] Done, {scares} new scares, {beats} story beats, {ids} saved objects, {clock.Elapsed.TotalSeconds:0} s.");
            return true;
        }

        /// <summary>The leaking pipe on level 1 used to hang across the generator room's door.</summary>
        private static void MoveSteamPipe()
        {
            GameObject leak = GameObject.Find("Phase3_Content/SteamLeak (hurts)");
            if (leak == null) return;
            Transform pipe = leak.transform.Find("Pipe");
            leak.transform.position += Vector3.forward * (10f - pipe.position.z);
        }
    }
}
