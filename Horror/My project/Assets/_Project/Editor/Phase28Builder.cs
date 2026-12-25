using System.Diagnostics;
using HorrorGame.Core;
using HorrorGame.Story;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;
using K = HorrorGame.EditorTools.Phase11LevelBuilder;
using P6 = HorrorGame.EditorTools.Phase6GameLoopBuilder;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// Phase 28: the whole story from Docs/Phase28_Story.md. Tapes, scenes, the radio that waits for an answer, the hum, bed 17,
    /// Dr. Hale, three overrides, Tom's room, three endings, and a reactor with something alive in it. Safe to run again.
    /// </summary>
    public static class Phase28Builder
    {
        [MenuItem("Horror/Build Phase 28 (Everything)", priority = -6)]
        public static void Build()
        {
            if (Run()) EditorUtility.DisplayDialog("Phase 28", "Done. Open the MainMenu scene and press Play.", "OK");
        }

        /// <summary>From the first level up. Sounds first: the levels ask for them.</summary>
        public static bool Run()
        {
            HorrorSounds.Render();
            return Phase27Builder.Run() && Only();
        }

        /// <summary>Only what this phase puts on top of the others (they have to be there).</summary>
        public static void BuildOnly() => Only();

        private static bool Only()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("[Phase 28] Stop Play mode first."); return false; }
            var clock = Stopwatch.StartNew();
            P6.InitUi(); // the names on things need the font
            Phase28Figures.Make();
            int heard = 0;
            GameObject player = PrefabUtility.LoadPrefabContents(P6.PlayerPrefabPath);
            try
            {
                P6.InitUi();
                Phase28Places.Patch(player, player.transform.Find("HUD"));
                NotePages.Hands();
                NotePages.Reader(player.transform.Find("HUD"));
                heard += RecordedSounds.Apply(new[] { player });
                RecordedSounds.Credits(player.transform.Find("HUD"));
                PrefabUtility.SaveAsPrefabAsset(player, P6.PlayerPrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(player); }

            Scene scene = EditorSceneManager.OpenScene(P6.GameScenePath, OpenSceneMode.Single);
            P6.InitUi();
            K.LoadMaterials();
            Phase28Core.Place();
            int scenes = Phase28Places.Place();
            SignPlates.Dress();
            NotePages.Sheets();
            heard += RecordedSounds.Apply(scene.GetRootGameObjects());
            MapBaker.PlaceTracker(MapBaker.Bake());
            K.RefreshDatabase();
            int ids = P6.AssignSaveIds();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Scene menu = EditorSceneManager.OpenScene(P6.MenuScenePath, OpenSceneMode.Single);
            heard += RecordedSounds.Apply(menu.GetRootGameObjects());
            EditorSceneManager.MarkSceneDirty(menu);
            EditorSceneManager.SaveScene(menu);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Phase 28] {scenes} scenes, {ids} save ids, {heard} recorded door and menu sounds, {clock.Elapsed.TotalSeconds:0} s.");
            return true;
        }
    }
}
