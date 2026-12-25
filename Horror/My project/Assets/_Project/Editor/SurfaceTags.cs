using HorrorGame.Surfaces;
using UnityEditor;
using UnityEngine;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// Tells the game what untagged objects are made of, from the material they are drawn with, so
    /// crates sound like wood and lockers like metal. Tags set by the level builders are kept.
    /// </summary>
    internal static class SurfaceTags
    {
        private static readonly string[] Metal = { "M_Rust", "M_Paint", "M_Corrugated", "M_DiamondPlate", "M_Door", "M_Pipe", "M_Metal", "M_Steel" };

        internal static void Apply()
        {
            EnsureTag(nameof(SurfaceType.Wood));
            int wood = 0, metal = 0;
            foreach (MeshRenderer r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
            {
                if (!r.CompareTag("Untagged") || r.sharedMaterial == null || !r.TryGetComponent(out Collider _)) continue;
                string name = r.sharedMaterial.name;
                if (name.Contains("Wood") || name.Contains("Crate")) { r.gameObject.tag = nameof(SurfaceType.Wood); wood++; }
                else if (System.Array.Exists(Metal, m => name.StartsWith(m))) { r.gameObject.tag = nameof(SurfaceType.Metal); metal++; }
                else continue;
                EditorUtility.SetDirty(r.gameObject);
            }
            Debug.Log($"[Surfaces] {wood} wooden and {metal} metal objects tagged.");
        }

        private static void EnsureTag(string tag)
        {
            var manager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty tags = manager.FindProperty("tags");
            for (int i = 0; i < tags.arraySize; i++) if (tags.GetArrayElementAtIndex(i).stringValue == tag) return;
            tags.arraySize++;
            tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = tag;
            manager.ApplyModifiedProperties();
        }
    }
}
