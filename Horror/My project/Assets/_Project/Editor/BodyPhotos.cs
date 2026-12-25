using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HorrorGame.EditorTools
{
    /// <summary>Photographs every dead monster where it lies (Temp/Bodies), and writes how high it is above what is under it. Changes nothing.</summary>
    public static class BodyPhotos
    {
        private const string Folder = "Temp/Bodies";
        private static readonly string[] Kinds = { "F_Dead", "F_Officer", "F_Soldier" };

        public static void All()
        {
            EditorSceneManager.OpenScene(Phase6GameLoopBuilder.GameScenePath, OpenSceneMode.Single);
            Directory.CreateDirectory(Folder);
            var go = new GameObject("PhotoCam") { hideFlags = HideFlags.HideAndDontSave };
            var cam = go.AddComponent<Camera>();
            cam.nearClipPlane = 0.02f;
            var lamp = new GameObject("Lamp") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.range = 9f;
            lamp.intensity = 5f;
            var target = new RenderTexture(480, 320, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.targetTexture = target;
            var tex = new Texture2D(480, 320, TextureFormat.RGB24, false);
            Object.FindAnyObjectByType<Player.PlayerMotor>().gameObject.SetActive(false);
            Physics.SyncTransforms();

            var bodies = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)
                .Select(t => (t, path: PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject) ? PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject) : ""))
                .Where(b => Kinds.Any(k => Path.GetFileName(b.path).StartsWith(k))).OrderBy(b => b.t.position.x).ThenBy(b => b.t.position.z).ToList();
            int n = 0;
            foreach ((Transform t, string path) in bodies)
            {
                MeshFilter skin = t.GetComponentInChildren<MeshFilter>(true);
                if (skin == null || skin.sharedMesh == null) { Debug.Log($"[Body] {n} {t.name} HAS NO MESH ({path})"); n++; continue; }
                Matrix4x4 m = skin.transform.localToWorldMatrix;
                Vector3[] all = skin.sharedMesh.vertices.Where((_, i) => i % 7 == 0).Select(v => m.MultiplyPoint3x4(v)).ToArray();
                float low = all.Select(v => v.y).OrderBy(y => y).ElementAt(all.Length / 40);
                Vector3 mid = all.Aggregate(Vector3.zero, (a, v) => a + v) / all.Length;
                float under = Physics.RaycastAll(mid + Vector3.up * 0.3f, Vector3.down, 5f, ~0, QueryTriggerInteraction.Ignore).Where(h => !h.transform.IsChildOf(t)).Select(h => h.point.y).DefaultIfEmpty(-99f).Max();
                Debug.Log($"[Body] {n} {Path.GetFileNameWithoutExtension(path)} '{t.name}' at {mid:0.0} above {low - under:0.00} shown {t.gameObject.activeInHierarchy} in {t.parent?.name}");
                for (Transform p = t; p != null; p = p.parent) p.gameObject.SetActive(true);
                // The side with the clearest view.
                Vector3 best = mid + Vector3.up * 2f;
                float room = 0f;
                for (int a = 0; a < 12; a++)
                {
                    Vector3 way = Quaternion.Euler(0f, a * 30f, 0f) * new Vector3(0f, 0.75f, 1f).normalized;
                    float free = Physics.Raycast(mid, way, out RaycastHit h, 2.4f, ~0, QueryTriggerInteraction.Ignore) && !h.transform.IsChildOf(t) ? h.distance - 0.1f : 2.4f;
                    if (free > room + 0.05f) { room = free; best = mid + way * free; }
                }
                go.transform.position = lamp.transform.position = best;
                lamp.transform.position += Vector3.up * 0.2f;
                go.transform.LookAt(mid);
                cam.fieldOfView = 62f;
                cam.Render();
                RenderTexture.active = target;
                tex.ReadPixels(new Rect(0, 0, 480, 320), 0, 0);
                RenderTexture.active = null;
                File.WriteAllBytes($"{Folder}/{n:000}.png", tex.EncodeToPNG());
                n++;
            }
            Object.DestroyImmediate(go);
            Object.DestroyImmediate(lamp.gameObject);
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(tex);
            EditorSceneManager.OpenScene(Phase6GameLoopBuilder.GameScenePath, OpenSceneMode.Single); // as it was
        }
    }
}
