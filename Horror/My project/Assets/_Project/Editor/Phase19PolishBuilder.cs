using HorrorGame.Core;
using HorrorGame.Environment;
using HorrorGame.Fear;
using HorrorGame.Lighting;
using HorrorGame.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// Phase 19: brighter levels, a sharp picture, recorded weapon sounds, and level 1 without the
    /// old test objects. Running it rebuilds everything before it too.
    /// </summary>
    public static class Phase19PolishBuilder
    {
        private const string Title = "Phase 19 - Light, sharpness and weapon sounds";
        private const string Settings = "Assets/_Project/Settings/";

        // Brightness: the whole look is tuned here.
        private const float LampBrightness = 1.6f, LampReach = 1.35f, Exposure = 0.55f;
        private static readonly Color Ambient = new Color(0.2f, 0.208f, 0.23f);
        private static readonly Color Fog = new Color(0.045f, 0.05f, 0.058f);
        private const float FogDensity = 0.022f;

        // Shooting-range targets from phase 2; nothing in the game uses them.
        private static readonly string[] Leftovers = { "Dummy_A", "Dummy_B", "SteelPlate" };

        [MenuItem("Horror/Build Phase 19 (Everything)", priority = 0)]
        public static void Build()
        {
            if (Run()) EditorUtility.DisplayDialog(Title, "Done. Open the MainMenu scene and press Play.", "OK");
        }

        public static bool Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(Title, "Stop Play mode first, then run the builder again.", "OK");
                return false;
            }
            EditScene(() => Lamps(1f, 1f)); // earlier phases read the lamps' own values
            if (!Phase18ModelBuilder.Run()) return false;
            int lamps = 0, hidden = 0;
            EditScene(() =>
            {
                lamps = Lamps(LampBrightness, LampReach);
                hidden = HideLeftovers();
                SurfaceTags.Apply();
                foreach (SettingsApplier applier in Object.FindObjectsByType<SettingsApplier>(FindObjectsInactive.Include))
                    Phase6GameLoopBuilder.Set(applier, ("baseExposure", Exposure), ("exposureRange", 1.6f));
            });
            Atmosphere();
            Picture();
            Sharpness();
            CoreLook();
            int clips = WeaponSounds.Run();
            EditorSceneManager.OpenScene(Phase6GameLoopBuilder.MenuScenePath, OpenSceneMode.Single);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Phase 19] {lamps} lamps brightened, {hidden} leftovers hidden, {clips} different weapon clips.");
            return true;
        }

        private static void EditScene(System.Action edit)
        {
            Scene scene = EditorSceneManager.OpenScene(Phase6GameLoopBuilder.GameScenePath, OpenSceneMode.Single);
            edit();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static int Lamps(float brightness, float reach)
        {
            int count = 0;
            foreach (Light lamp in Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
            {
                if (lamp.type == LightType.Directional || lamp.GetComponentInParent<PlayerMotor>(true) != null) continue;
                var original = lamp.GetComponent<LampBase>();
                if (original == null)
                {
                    original = lamp.gameObject.AddComponent<LampBase>();
                    original.Remember(lamp);
                }
                original.Apply(lamp, brightness, reach);
                EditorUtility.SetDirty(original);
                EditorUtility.SetDirty(lamp);
                count++;
            }
            return count;
        }

        /// <summary>Switched off rather than deleted: saves find objects by their place in the list.</summary>
        private static int HideLeftovers()
        {
            Transform content = GameObject.Find("Phase2_Content")?.transform;
            int count = 0;
            foreach (string name in Leftovers)
            {
                Transform t = content != null ? content.Find(name) : null;
                if (t == null) { Debug.LogWarning("[Phase 19] Leftover not found: " + name); continue; }
                t.gameObject.SetActive(false);
                count++;
            }
            return count;
        }

        private static void Atmosphere()
        {
            var air = AssetDatabase.LoadAssetAtPath<AtmosphereSettings>(Settings + "AtmosphereSettings.asset");
            air.ambientColor = Ambient;
            air.reflectionIntensity = 0.5f;
            air.fogColor = Fog;
            air.fogDensity = FogDensity;
            EditorUtility.SetDirty(air);

            // Fear reads the same lights. Scaled with them, so dark places are as frightening as before.
            var fear = AssetDatabase.LoadAssetAtPath<FearSettings>(Settings + "FearSettings.asset");
            fear.fullyLitLevel = 0.5f * LampBrightness;
            fear.ambientWeight = 0.075f * LampBrightness / Ambient.grayscale;
            EditorUtility.SetDirty(fear);

            var torch = AssetDatabase.LoadAssetAtPath<FlashlightSettings>(Settings + "FlashlightSettings.asset");
            torch.intensity = 30f;
            torch.range = 32f;
            torch.outerSpotAngle = 64f;
            EditorUtility.SetDirty(torch);
        }

        /// <summary>Less of everything that hides or smears the picture.</summary>
        private static void Picture()
        {
            var look = AssetDatabase.LoadAssetAtPath<VolumeProfile>(Settings + "HorrorVolumeProfile.asset");
            if (look.TryGet(out ColorAdjustments color))
            {
                color.contrast.Override(8f);
                color.saturation.Override(-12f);
                color.colorFilter.Override(new Color(0.96f, 0.98f, 0.97f));
            }
            if (look.TryGet(out Vignette edge)) edge.intensity.Override(0.27f);
            if (look.TryGet(out FilmGrain grain)) { grain.type.Override(FilmGrainLookup.Thin1); grain.intensity.Override(0.1f); }
            if (look.TryGet(out ChromaticAberration fringe)) fringe.intensity.Override(0f);
            if (look.TryGet(out Bloom bloom)) { bloom.intensity.Override(0.35f); bloom.scatter.Override(0.5f); bloom.threshold.Override(1.1f); }
            Dirty(look);

            var fear = AssetDatabase.LoadAssetAtPath<VolumeProfile>(Settings + "FearVolumeProfile.asset");
            if (fear.TryGet(out ChromaticAberration fearFringe)) fearFringe.intensity.Override(0.35f);
            if (fear.TryGet(out Vignette fearEdge)) fearEdge.intensity.Override(0.42f);
            Dirty(fear);
        }

        /// <summary>The level 4 core: currents of light and dark instead of one flat green.</summary>
        private static void CoreLook()
        {
            Material mat = null;
            foreach (string guid in AssetDatabase.FindAssets("L4_Core t:Material"))
                mat = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
            if (mat == null) { Debug.LogWarning("[Phase 19] Core material not found."); return; }
            const string path = "Assets/_Project/Textures/Generated/CoreCurrents.png";
            const int w = 512, h = 512;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)w, v = y / (float)h;
                    // Sampled on a circle, so the picture meets itself at the back of the column.
                    float cx = Mathf.Cos(u * Mathf.PI * 2f) * 2.2f + 10f, cy = Mathf.Sin(u * Mathf.PI * 2f) * 2.2f + 10f;
                    float bend = Mathf.PerlinNoise(cx, cy + v * 3f) * 1.6f;
                    float veins = 1f - Mathf.Abs(Mathf.PerlinNoise(cx * 2.4f + bend, cy * 2.4f + v * 5f) * 2f - 1f);
                    float cloud = Mathf.PerlinNoise(cx * 1.1f + 40f, cy * 1.1f + v * 2.5f + bend);
                    float g = Mathf.Clamp01(0.05f + Mathf.Pow(veins, 7f) * 0.95f + cloud * cloud * 0.3f);
                    tex.SetPixel(x, y, new Color(g, g, g));
                }
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            mat.SetColor("_BaseColor", new Color(0.25f, 1.5f, 0.5f)); // an unlit material: this is its glow
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(path));
            EditorUtility.SetDirty(mat);
        }

        private static void Dirty(VolumeProfile profile)
        {
            foreach (VolumeComponent c in profile.components) EditorUtility.SetDirty(c);
            EditorUtility.SetDirty(profile);
        }

        /// <summary>FSR 1 at full resolution only runs its sharpening step.</summary>
        private static void Sharpness()
        {
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp == null) { Debug.LogWarning("[Phase 19] No render pipeline asset."); return; }
            var so = new SerializedObject(urp);
            SerializedProperty list = so.FindProperty("m_UpscalerPriority");
            list.arraySize = 1;
            list.GetArrayElementAtIndex(0).FindPropertyRelative("upscalerId").stringValue = "amd.fsr1";
            list.GetArrayElementAtIndex(0).FindPropertyRelative("upscalerName").stringValue = "FidelityFX Super Resolution 1.0";
            so.FindProperty("m_FsrOverrideSharpness").boolValue = true;
            so.FindProperty("m_FsrSharpness").floatValue = 0.75f;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(urp);
        }
    }
}
