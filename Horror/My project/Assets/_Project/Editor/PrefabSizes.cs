using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace HorrorGame.EditorTools
{
    /// <summary>Logs how big every furniture prefab is: needed when placing them by code.</summary>
    public static class PrefabSizes
    {
        internal static Bounds Of(GameObject go)
        {
            var all = go.GetComponentsInChildren<Renderer>(true);
            Bounds b = all[0].bounds;
            foreach (Renderer r in all) b.Encapsulate(r.bounds);
            return b;
        }

        public static void Log()
        {
            var text = new StringBuilder("[Sizes]\n");
            foreach (string path in AssetDatabase.FindAssets("F_ t:Prefab").Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p))
            {
                var go = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
                Bounds b = Of(go);
                text.AppendLine($"{System.IO.Path.GetFileNameWithoutExtension(path)} size {b.size:0.00} centre {b.center:0.00} colliders {go.GetComponentsInChildren<Collider>().Length}");
                Object.DestroyImmediate(go);
            }
            Debug.Log(text);
        }
    }
}
