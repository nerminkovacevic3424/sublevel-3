using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// Builds the finished game (no development overlay, no test mode) to ../Builds/Release.
    /// Installer/make.py then packs it into one setup file. "Release check" builds the same game with the
    /// automated tests left in, so the finished version itself can be tested.
    /// </summary>
    public static class ReleaseBuilder
    {
        private const string Version = "3.0.0", IconPath = "Assets/_Project/Textures/UI/AppIcon.png";

        [MenuItem("Horror/Build Game For Sharing", priority = 60)]
        public static void Build() => Make("../Builds/Release/SUBLEVEL3.exe");

        [MenuItem("Horror/Debug/Build Release Check", priority = 110)]
        public static void BuildCheck() => Make("../Builds/ReleaseCheck/SUBLEVEL3.exe", "AUTOTEST");

        public static void BuildWardrobe() => Make("../Builds/WardrobeCheck/SUBLEVEL3.exe", "AUTOTEST"); private static void Make(string path, params string[] defines)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("[Release] Stop Play mode first."); return; }
            PlayerSettings.productName = "Sublevel 3 GPT"; PlayerSettings.bundleVersion = Version; // separate saves for this edition
            SetIcon();
            string exe = Path.GetFullPath(path);
            Directory.CreateDirectory(Path.GetDirectoryName(exe));
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = exe,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
                extraScriptingDefines = defines,
            });
            if(report.summary.result != BuildResult.Succeeded) throw new System.Exception("Build failed");
            Debug.Log($"[Release] {report.summary.result}, {report.summary.totalErrors} errors, {report.summary.totalTime.TotalSeconds:0} s, {exe}");
        }

        private static void SetIcon()
        {
            if (AssetImporter.GetAtPath(IconPath) is TextureImporter importer && (importer.npotScale != TextureImporterNPOTScale.None || importer.mipmapEnabled || importer.textureCompression != TextureImporterCompression.Uncompressed))
            {
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (icon == null) { Debug.LogError("[Release] No icon at " + IconPath); return; }
            int sizes = PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Application).Length;
            PlayerSettings.SetIcons(NamedBuildTarget.Standalone, Enumerable.Repeat(icon, sizes).ToArray(), IconKind.Application);
        }
    }
}

