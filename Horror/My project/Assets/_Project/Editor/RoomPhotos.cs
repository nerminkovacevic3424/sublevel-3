using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HorrorGame.EditorTools
{
    /// <summary>Photographs the rooms of the saved game scene without playing (Temp/Rooms). Changes nothing.</summary>
    public static class RoomPhotos
    {
        private const string Folder = "Temp/Rooms";

        // name, camera x y z, looking at x y z
        private static readonly (string, float[])[] Views =
        {
            ("1a_office", new[] { 2.6f, 1.7f, 4f, 4.6f, 0.8f, 6.2f }), ("1b_side", new[] { -3.2f, 1.7f, 13.2f, -5.4f, 0.6f, 18f }), ("1c_side2", new[] { -3.4f, 1.7f, 17f, -7f, 0.4f, 13.6f }),
            ("1d_crew", new[] { -2.4f, 1.7f, 9.8f, -8f, 0.8f, 3f }), ("1e_crew2", new[] { -4f, 1.7f, 3.8f, -9f, 0.6f, 10f }), ("1f_wash", new[] { -14f, 1.7f, 7f, -16.2f, 0.7f, 0.8f }), ("1g_wash2", new[] { -15.6f, 1.7f, 5f, -16.2f, 0.5f, 11f }),
            ("1h_gen", new[] { 3f, 1.7f, 13.4f, 8f, 0.9f, 9.6f }), ("1i_lockers", new[] { 12f, 1.7f, 10f, 17f, 1f, 16f }), ("1j_work", new[] { 13.6f, 1.7f, 6.6f, 8f, 0.7f, 2.4f }), ("1k_work2", new[] { 7.6f, 1.7f, 4.4f, 12.6f, 0.7f, 2.2f }),
            ("1l_lobby", new[] { 0f, 1.7f, 22.4f, 0.2f, 1.2f, 34f }), ("1m_lobby2", new[] { 3.6f, 1.7f, 33.4f, -4f, 0.8f, 25.5f }), ("1n_lobby3", new[] { -4.4f, 1.8f, 32.8f, 3.6f, 0.8f, 26f }), ("1o_cage", new[] { 0.6f, 1.6f, 3.4f, 0f, 1.4f, -2f }), ("1p_incage", new[] { 0f, 1.65f, -3.2f, 0f, 1.5f, 4f }), ("1q_lift", new[] { 0.8f, 1.65f, 35.4f, 0.8f, 1.45f, 30f }), ("0a_cage", new[] { -206f, 1.7f, 90.6f, -206f, 1.4f, 96f }),
            ("2a_lab", new[] { 57f, 1.7f, 27.4f, 54.6f, 0.7f, 31.6f }), ("2b_lab2", new[] { 57.6f, 1.7f, 27f, 53.6f, 0.6f, 23.4f }), ("2c_records", new[] { 57.4f, 1.7f, 12.5f, 52.4f, 0.7f, 9.5f }), ("2d_records2", new[] { 53f, 1.7f, 11f, 57f, 0.8f, 16f }), ("2d_records3", new[] { 54.4f, 1.7f, 12f, 57f, 0.9f, 7.4f }),
            ("2e_storage", new[] { 62.4f, 1.7f, 20f, 67f, 1f, 24f }), ("2f_storage2", new[] { 63f, 1.7f, 27.6f, 69.8f, 0.6f, 29f }), ("2g_lobby", new[] { 60f, 1.7f, -2f, 58f, 0.4f, 1f }), ("2h_autopsy", new[] { 48.8f, 1.7f, 23.6f, 44.6f, 0.7f, 28.4f }), ("2i_autopsy2", new[] { 44f, 1.7f, 27f, 48.4f, 0.8f, 22.4f }),
            ("2j_morgue", new[] { 45f, 1.7f, 18.6f, 42f, 0.9f, 10f }), ("2k_dock", new[] { 71.2f, 1.7f, 24.4f, 76.6f, 0.8f, 26.4f }), ("2l_dock2", new[] { 77.8f, 1.7f, 26f, 73f, 0.8f, 19.4f }), ("2m_cage", new[] { 69.4f, 1.7f, 6.4f, 70.4f, 1f, 10f }),
            ("3a_junction", new[] { 123.4f, 1.7f, 25f, 126.6f, 1f, 27f }), ("3b_control", new[] { 111f, 1.7f, 13f, 108.4f, 0.7f, 16f }), ("3c_filter", new[] { 133f, 1.7f, 14.6f, 138f, 0.7f, 17.6f }), ("3d_pumps", new[] { 107.6f, 1.7f, 24.6f, 102.6f, 0.8f, 20.6f }), ("3e_turbine", new[] { 130f, 1.7f, 27.4f, 134.6f, 0.9f, 23.8f }), ("3f_gallery", new[] { 107f, 1.7f, 24.6f, 110f, 0.7f, 26.8f }), ("3g_body", new[] { 108f, 1.5f, 24.6f, 110f, 0.3f, 23.4f }),
            ("4a_obs", new[] { 175.8f, 1.7f, 26.4f, 171f, 0.8f, 22.8f }), ("4b_obs2", new[] { 172f, 1.7f, 26f, 176f, 0.9f, 29.6f }), ("4c_servers", new[] { 183f, 1.7f, 26f, 190f, 1f, 26.4f }), ("4d_lab", new[] { 171.4f, 1.7f, 2.4f, 168f, 0.8f, -1f }), ("4e_med", new[] { 192f, 1.7f, 0f, 188.6f, 0.6f, -4.8f }), ("4f_med2", new[] { 190.8f, 1.7f, -1.6f, 194.4f, 0.7f, 3.4f }), ("4g_deskW", new[] { 163.4f, 1.7f, 12f, 161.4f, 0.6f, 9.6f }),
            ("5a_cell", new[] { 230.8f, 1.6f, 31.2f, 228.4f, 1.2f, 33f }), ("5b_iso", new[] { 237.4f, 1.7f, 24.8f, 233f, 0.8f, 33f }), ("5c_hall", new[] { 240f, 1.7f, 1f, 240f, 1.4f, 30f }), ("5d_ward", new[] { 237.4f, 1.7f, 13.8f, 229f, 0.7f, 20f }), ("5e_beds", new[] { 232.6f, 1.6f, 17.4f, 229.2f, 1f, 17.4f }), ("5f_laundry", new[] { 237.2f, 1.7f, 12.4f, 230f, 0.6f, 3f }), ("5g_showers", new[] { 227.4f, 1.7f, 14f, 219f, 0.8f, 22f }), ("5h_treat", new[] { 242.8f, 1.7f, 25.6f, 249f, 0.8f, 33.4f }), ("5i_gauges", new[] { 246f, 1.6f, 31.8f, 246f, 1.45f, 34f }), ("5j_day", new[] { 242.6f, 1.7f, 24.4f, 251f, 0.6f, 15.4f }), ("5k_office", new[] { 243f, 1.7f, 12.6f, 250f, 0.6f, 3f }), ("5l_theatre", new[] { 252.8f, 1.7f, 15f, 258f, 0.8f, 33f }), ("5m_surgery", new[] { 247f, 1.7f, 35f, 235f, 0.9f, 43f }), ("5n_lamps", new[] { 234.4f, 1.6f, 39f, 232f, 1.45f, 39f }), ("5o_recep", new[] { 233f, 1.7f, -9f, 245f, 1f, -1f }), ("5p_guns", new[] { 245f, 1.7f, -5.6f, 245f, 0.9f, -3f }), ("6a_landing", new[] { 302.4f, 1.7f, 29.4f, 297.8f, 0.5f, 25f }), ("6b_goggles", new[] { 299.2f, 1.3f, 26.4f, 298f, 0.1f, 26f }), ("6c_main", new[] { 300f, 1.7f, 21.8f, 300f, 1.2f, 5f }), ("6d_west", new[] { 297.6f, 1.7f, 13.5f, 286f, 1.3f, 13.5f }), ("6e_camp", new[] { 285.4f, 1.7f, 9f, 279f, 0.6f, 17f }), ("6f_camp2", new[] { 279f, 1.7f, 19.4f, 285f, 0.6f, 11f }), ("6g_drill", new[] { 312.8f, 1.7f, 23.2f, 320.4f, 1.2f, 15.6f }), ("6h_drill2", new[] { 314f, 1.6f, 17.5f, 321.5f, 1.6f, 17.5f }), ("6i_fan", new[] { 304.8f, 1.7f, 3.2f, 295f, 1.2f, -4f }), ("6j_pipes", new[] { 297.4f, 1.6f, -5.6f, 297f, 1.4f, -8f }), ("6k_rocks", new[] { 303.6f, 1.6f, -6.4f, 309f, 1.2f, -6.8f }), ("6l_station", new[] { 319f, 1.7f, -5f, 312f, 1f, -13.6f }), ("6m_tunnel", new[] { 316.5f, 1.7f, 8.8f, 316.5f, 1.1f, 2f }), ("6n_gap", new[] { 316.5f, 1.6f, -2.8f, 316.5f, 1.1f, 4f }), ("6o_bell", new[] { 313f, 1.6f, -11.6f, 312.4f, 1.4f, -14f }), ("7a_radio", new[] { -187.5f, 2.2f, 48.6f, -187.5f, 1.3f, 52f }), ("7b_gate", new[] { -206.4f, 1.9f, 66.5f, -206f, 2f, 86f }),
        };

        public static void All() => Take("");

        /// <summary>Only the views whose name starts with the text in Temp/rooms.txt (for a quick second look).</summary>
        public static void Some() => Take(File.ReadAllText("Temp/rooms.txt").Trim());

        private static void Take(string only)
        {
            if (EditorSceneManager.GetActiveScene().path != Phase6GameLoopBuilder.GameScenePath)
                EditorSceneManager.OpenScene(Phase6GameLoopBuilder.GameScenePath, OpenSceneMode.Single);
            if (Directory.Exists(Folder)) foreach (string f in Directory.GetFiles(Folder, "*.png")) File.Delete(f);
            Directory.CreateDirectory(Folder);
            var go = new GameObject("PhotoCam") { hideFlags = HideFlags.HideAndDontSave };
            var cam = go.AddComponent<Camera>();
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 12f;
            light.intensity = 3f;
            cam.fieldOfView = 70f;
            cam.nearClipPlane = 0.05f;
            var target = new RenderTexture(800, 450, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            cam.targetTexture = target;
            var tex = new Texture2D(800, 450, TextureFormat.RGB24, false);
            foreach ((string name, float[] v) in Views)
            {
                if (only.Length > 0 && !System.Array.Exists(only.Split(' '), name.StartsWith)) continue;
                var at = new Vector3(v[0], v[1], v[2]);
                go.transform.SetPositionAndRotation(at, Quaternion.LookRotation(new Vector3(v[3], v[4], v[5]) - at));
                cam.Render();
                RenderTexture.active = target;
                tex.ReadPixels(new Rect(0, 0, 800, 450), 0, 0);
                RenderTexture.active = null;
                File.WriteAllBytes($"{Folder}/{name}.png", tex.EncodeToPNG());
            }
            Object.DestroyImmediate(go);
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(tex);
        }
    }
}
