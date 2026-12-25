using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using K = HorrorGame.EditorTools.Phase11LevelBuilder;
using P6 = HorrorGame.EditorTools.Phase6GameLoopBuilder;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// Room names as real enamel plates, screwed to the wall. The pictures come from Tools/Signs/signs.py, which reads
    /// the list that List() writes. The words stay on the sign as a (switched off) text, so this can be run again and again.
    /// </summary>
    public static class SignPlates
    {
        private const string Pictures = "Assets/_Project/Art/Textures/Signs", ListPath = "Temp/signs.txt";
        internal const float PixelsPerMetre = 600f;
        private const float Thick = 0.012f;

        /// <summary>The file name of a sign's picture: its words, size and kind.</summary>
        private static string Key(Text t) => Kind(t.color) + "_" + t.fontSize + "_" + string.Concat(t.text.Select(c => char.IsLetterOrDigit(c) ? c : '_'));

        /// <summary>What sort of plate, from the colour the words used to have.</summary>
        private static string Kind(Color c)
        {
            if (c.b > c.r + 0.1f) return "blue";
            if (c.g > c.r + 0.1f) return "green";
            if (c.r > 0.8f && c.g < 0.5f) return "red";
            if (c.r - c.b > 0.32f) return "yellow";
            return c.r < 0.72f ? "wood" : "white";
        }

        private static IEnumerable<Text> All() => Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include)
            .Where(c => c.name.StartsWith("Sign_")).Select(c => c.GetComponentInChildren<Text>(true)).Where(t => t != null);

        public static void List()
        {
            if (EditorSceneManager.GetActiveScene().path != P6.GameScenePath) EditorSceneManager.OpenScene(P6.GameScenePath, OpenSceneMode.Single);
            File.WriteAllLines(ListPath, All().Select(t => $"{Key(t)}|{Kind(t.color)}|{t.fontSize}|{t.text.Replace("\n", "\\n")}").Distinct());
        }

        internal static void Dress()
        {
            int done = 0;
            Physics.SyncTransforms();
            foreach (Text t in All())
            {
                Transform sign = t.GetComponentInParent<Canvas>(true).transform, before = sign.Find("Plate");
                if (before != null) Object.DestroyImmediate(before.gameObject);
                string path = $"{Pictures}/{Key(t)}.png";
                var picture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (picture == null) { Debug.LogError($"[Signs] No picture for \"{t.text}\". Run SignPlates.List and Tools/Signs/signs.py."); continue; }
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                if (importer.npotScale != TextureImporterNPOTScale.None) { importer.npotScale = TextureImporterNPOTScale.None; importer.anisoLevel = 8; importer.wrapMode = TextureWrapMode.Clamp; importer.SaveAndReimport(); picture = AssetDatabase.LoadAssetAtPath<Texture2D>(path); }
                t.GetComponentInParent<Canvas>(true).enabled = false;
                t.enabled = false;

                // Against whatever is behind it.
                Vector3 back = sign.forward, face = sign.position;
                if (Physics.Raycast(face - back * 0.1f, back, out RaycastHit wall, 0.4f, ~0, QueryTriggerInteraction.Ignore) && Vector3.Dot(wall.normal, back) < -0.9f) face = wall.point - back * (Thick + 0.002f);
                Vector2 size = new Vector2(picture.width, picture.height) / PixelsPerMetre;
                if (Kind(t.color) == "wood") // rock and pit props aren't flat: nailed to whatever sticks out furthest
                {
                    float near = 0.6f;
                    for (int i = -4; i <= 4; i++)
                        for (int j = -2; j <= 2; j++)
                            if (Physics.Raycast(sign.position + sign.right * (i * size.x / 8f) + sign.up * (j * size.y / 4f) - back * 0.35f, back, out RaycastHit bump, 0.6f, ~0, QueryTriggerInteraction.Ignore)) near = Mathf.Min(near, bump.distance);
                    if (near < 0.6f) face = sign.position + back * (near - 0.35f - Thick - 0.002f);
                }
                Transform plate = new GameObject("Plate").transform;
                plate.SetParent(sign, false);
                plate.SetPositionAndRotation(face, sign.rotation);
                Vector3 s = sign.lossyScale;
                plate.localScale = new Vector3(1f / s.x, 1f / s.y, 1f / s.z);
                Material enamel = Face(Key(t), picture), edge = K.Lit("Sign_Edge", new Color(0.1f, 0.085f, 0.075f), 0.5f, 0.35f), screw = K.Lit("Sign_Screw", new Color(0.33f, 0.31f, 0.29f), 0.8f, 0.5f);
                K.Visual(PrimitiveType.Cube, plate, new Vector3(0f, 0f, Thick * 0.5f), Vector3.zero, new Vector3(size.x, size.y, Thick), edge).name = "Back";
                K.Visual(PrimitiveType.Quad, plate, new Vector3(0f, 0f, -0.0006f), Vector3.zero, new Vector3(size.x, size.y, 1f), enamel).name = "Face";
                foreach (float x in new[] { -1f, 1f })
                    foreach (float y in size.y > 0.2f ? new[] { -1f, 1f } : new[] { 0f })
                        K.Visual(PrimitiveType.Sphere, plate, new Vector3(x * (size.x * 0.5f - 0.02f), y * (size.y * 0.5f - 0.02f), 0f), Vector3.zero, new Vector3(0.013f, 0.013f, 0.007f), screw).name = "Screw";
                foreach (Transform p in plate.GetComponentsInChildren<Transform>()) p.gameObject.layer = 0;
                done++;
            }
            Debug.Log($"[Signs] {done} plates.");
        }

        private static Material Face(string key, Texture2D picture)
        {
            const string dir = "Assets/_Project/Art/Materials/Signs";
            Directory.CreateDirectory(dir);
            string path = $"{dir}/{key}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetTexture("_BaseMap", picture);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", key.StartsWith("wood") ? 0.1f : 0.42f);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>One picture of every sign, from in front (Temp/Signs).</summary>
        public static void Photos()
        {
            if (EditorSceneManager.GetActiveScene().path != P6.GameScenePath) EditorSceneManager.OpenScene(P6.GameScenePath, OpenSceneMode.Single);
            Directory.CreateDirectory("Temp/Signs");
            var go = new GameObject("PhotoCam") { hideFlags = HideFlags.HideAndDontSave };
            var cam = go.AddComponent<Camera>();
            var light = go.AddComponent<Light>();
            light.type = LightType.Point; light.range = 9f; light.intensity = 2f;
            cam.fieldOfView = 50f; cam.nearClipPlane = 0.05f;
            var target = new RenderTexture(480, 270, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            cam.targetTexture = target;
            var tex = new Texture2D(480, 270, TextureFormat.RGB24, false);
            int i = 0;
            foreach (Text t in All())
            {
                Transform at = t.GetComponentInParent<Canvas>(true).transform;
                go.transform.position = at.position - at.forward * 1.9f + at.right * 0.45f + Vector3.down * 0.5f;
                go.transform.LookAt(at.position);
                cam.Render();
                RenderTexture.active = target;
                tex.ReadPixels(new Rect(0, 0, 480, 270), 0, 0);
                RenderTexture.active = null;
                File.WriteAllBytes($"Temp/Signs/{i++:00}.png", tex.EncodeToPNG());
            }
            Object.DestroyImmediate(go); Object.DestroyImmediate(target); Object.DestroyImmediate(tex);
        }
    }
}
