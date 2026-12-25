using System.Diagnostics;
using HorrorGame.AI;
using UnityEditor;
using Debug = UnityEngine.Debug;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// Phase 27: the Warden as a giant mutant soldier, worn weapons made in Blender (Tools/Weapons), new hands and jacket
    /// (Tools/Player), and a proper hold on every gun. Safe to run again.
    /// </summary>
    public static class Phase27Builder
    {
        [MenuItem("Horror/Build Phase 27 (Everything)", priority = -5)]
        public static void Build()
        {
            if (Run()) EditorUtility.DisplayDialog("Phase 27", "Done. Open the MainMenu scene and press Play.", "OK");
        }

        public static bool Run()
        {
            Reach();
            return Phase26Builder.Run();
        }

        /// <summary>He is a head taller and bends far forward: he has to stop and strike from further away, or the player looks out of his chest.</summary>
        private static void Reach()
        {
            var data = AssetDatabase.LoadAssetAtPath<EnemyData>("Assets/_Project/Settings/Enemies/Warden.asset");
            if (data == null) return; // a new one gets it from the Phase 9 builder
            data.attackRange = 2.7f;
            data.attackReach = 0.2f;
            data.lungeDistance = 0f;
            EditorUtility.SetDirty(data);
        }

        /// <summary>Only the Warden's prefab (for tuning).</summary>
        public static void Warden()
        {
            var clock = Stopwatch.StartNew();
            Reach();
            Phase9MonsterBuilder.One("Warden");
            AssetDatabase.SaveAssets();
            Debug.Log($"[Phase 27] The Warden, in {clock.Elapsed.TotalSeconds:0} s.");
        }
    }
}
