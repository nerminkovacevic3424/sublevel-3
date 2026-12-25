using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using HorrorGame.Interaction;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// Finds leftovers in a level: lists every solid object of level 1 with its place and size, and
    /// photographs the level from above without ceilings. Output: Temp/Audit. Changes nothing.
    /// </summary>
    public static class LevelAudit
    {
        private const string OutDir = "Temp/Audit";

        [MenuItem("Horror/Tools/Audit Level 1")]
        internal static string Level1()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return "stop Play mode first";
            Directory.CreateDirectory(OutDir);
            EditorSceneManager.OpenScene(Phase6GameLoopBuilder.GameScenePath, OpenSceneMode.Single);
            var area = new Bounds(new Vector3(0f, 1.5f, 16f), new Vector3(60f, 12f, 60f));
            var text = new StringBuilder();
            int count = 0;
            foreach (MeshRenderer r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include)
                         .Where(r => area.Contains(r.bounds.center)).OrderBy(r => Path(r.transform)))
            {
                string path = Path(r.transform);
                if (path.Contains("/Decals/") || path.Contains("Fixture") || path.EndsWith("Shaft")) continue;
                Bounds b = r.bounds;
                bool used = r.GetComponentInParent<Interactable>(true) != null;
                text.AppendLine($"{path} | {b.center.x:F1},{b.center.y:F2},{b.center.z:F1} | {b.size.x:F2}x{b.size.y:F2}x{b.size.z:F2} | " +
                                $"{(r.sharedMaterial != null ? r.sharedMaterial.name : "NONE")}{(used ? " | used" : "")}{(r.gameObject.activeInHierarchy ? "" : " | off")}");
                count++;
            }
            File.WriteAllText(OutDir + "/level1.txt", text.ToString());
            TopView("top_all", new Vector3(0f, 0f, 16f), 24f);
            TopView("top_corridor", new Vector3(0f, 0f, 16.5f), 18f);
            EditorSceneManager.OpenScene(Phase6GameLoopBuilder.MenuScenePath, OpenSceneMode.Single);
            return count + " objects";
        }

        private static void TopView(string name, Vector3 centre, float half)
        {
            var go = new GameObject("AuditCam") { hideFlags = HideFlags.HideAndDontSave };
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = half;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 12f;
            cam.transform.SetPositionAndRotation(centre + Vector3.up * 2.75f, Quaternion.Euler(90f, 0f, 0f));
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.1f, 0.12f, 0.2f);
            bool fog = RenderSettings.fog;
            Color ambient = RenderSettings.ambientLight;
            RenderSettings.fog = false;
            RenderSettings.ambientLight = Color.white;
            var target = new RenderTexture(1600, 1600, 24);
            cam.targetTexture = target;
            cam.Render();
            RenderTexture.active = target;
            var picture = new Texture2D(1600, 1600, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, 1600, 1600), 0, 0);
            File.WriteAllBytes($"{OutDir}/{name}.png", picture.EncodeToPNG());
            RenderTexture.active = null;
            RenderSettings.fog = fog;
            RenderSettings.ambientLight = ambient;
            Object.DestroyImmediate(picture);
            Object.DestroyImmediate(go);
            target.Release();
        }

        private static string Path(Transform t)
        {
            var names = new List<string>();
            for (; t != null; t = t.parent) names.Insert(0, t.name);
            return string.Join("/", names);
        }
    }
}
