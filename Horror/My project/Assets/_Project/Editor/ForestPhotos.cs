using System.IO;
using HorrorGame.Environment;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace HorrorGame.EditorTools
{
    /// <summary>Pictures of the forest straight from the editor, to judge it without building the game.</summary>
    public static class ForestPhotos
    {
        private static readonly (string name, Vector3 at, Vector3 look)[] Views =
        {
            ("01_wake", V(-18f, 1.6f, 4.5f), V(-13f, 1.6f, 11f)), ("02_shaft", V(-16.5f, 1.6f, 6.5f), V(-20.5f, 0.6f, 2.5f)), ("03_path", V(-9f, 1.6f, 13f), V(3f, 1.4f, 20f)),
            ("04_car", V(7.6f, 1.6f, 28.5f), V(12.5f, 0.6f, 31.5f)), ("05_police", V(3f, 1.6f, 39.5f), V(0f, 0.8f, 48f)), ("06_pistol", V(-1.4f, 1.6f, 47f), V(1f, 0f, 48.3f)),
            ("07_west", V(-20f, 1.6f, 46f), V(-34f, 1f, 46f)), ("08_roadblock", V(17f, 1.6f, 46.5f), V(30f, 1.6f, 46.8f)), ("09_hut", V(-1f, 1.6f, 53.5f), V(4.5f, 0.8f, 58.5f)),
            ("10_gate", V(-5f, 1.6f, 57.5f), V(-5f, 1.5f, 64f)), ("11_yard", V(-6f, 1.6f, 65.5f), V(-6f, 2f, 84f)), ("12_yardside", V(-2f, 1.6f, 68f), V(6f, 0.6f, 76f)),
            ("13_mine", V(-6f, 1.6f, 76f), V(-6f, 2.4f, 86f)), ("14_tunnel", V(-6f, 1.6f, 85.2f), V(-6f, 1.4f, 95f)), ("15_cage", V(-6f, 1.6f, 95.4f), V(-6f, 1.5f, 80f)), ("17_yard_west", V(-15f, 1.6f, 79f), V(4f, 1.2f, 80f)), ("18_yard_east", V(4.5f, 1.6f, 71f), V(-4f, 1.2f, 80f)), ("16_above", V(0f, 70f, -10f), V(0f, 0f, 46f)),
        };

        private static Vector3 V(float x, float y, float z) => new Vector3(Phase22Forest.OX + x, y, z);

        public static void Run()
        {
            EditorSceneManager.OpenScene(Phase6GameLoopBuilder.GameScenePath, OpenSceneMode.Single);
            Transform root = GameObject.Find(Phase22Forest.RootName).transform;
            root.Find("Moon").gameObject.SetActive(true);
            var outside = UnityEditor.AssetDatabase.LoadAssetAtPath<AtmosphereSettings>("Assets/_Project/Settings/ForestAtmosphere.asset");
            var inside = UnityEditor.AssetDatabase.LoadAssetAtPath<AtmosphereSettings>("Assets/_Project/Settings/AtmosphereSettings.asset");
            Object.FindAnyObjectByType<AtmosphereController>().SetSettings(outside);
            Object.FindAnyObjectByType<Player.PlayerMotor>().gameObject.SetActive(false);
            var cam = new GameObject("Photo").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = outside.fogColor;
            cam.fieldOfView = 62f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 140f;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            var rt = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var picture = new Texture2D(960, 540, TextureFormat.RGB24, false);
            cam.targetTexture = rt;
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "Photos", "Forest"));
            Directory.CreateDirectory(dir);
            foreach ((string name, Vector3 at, Vector3 look) in Views)
            {
                RenderSettings.fog = !name.EndsWith("above");
                cam.transform.SetPositionAndRotation(at, Quaternion.LookRotation(look - at));
                cam.Render();
                RenderTexture.active = rt;
                picture.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
                RenderTexture.active = null;
                File.WriteAllBytes($"{dir}/{name}.png", picture.EncodeToPNG());
            }
            Object.FindAnyObjectByType<AtmosphereController>().SetSettings(inside);
            EditorSceneManager.OpenScene(Phase6GameLoopBuilder.MenuScenePath, OpenSceneMode.Single); // nothing is saved
        }
    }
}
