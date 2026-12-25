using System.Linq;
using HorrorGame.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using P6 = HorrorGame.EditorTools.Phase6GameLoopBuilder;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// Phase 26: the monsters are mutated policemen, soldiers and miners (models made in Blender by Tools/Mutants, put on by
    /// the Phase 9 builder), and the menu and the loading screen have paintings of them. "Everything" rebuilds all phases;
    /// "Only" redoes the monsters, the bodies and the menu on the game as it is.
    /// </summary>
    public static class Phase26Builder
    {
        private const string Title = "Phase 26 - Mutants and paintings", Ui = "Assets/_Project/Textures/UI/", Loading = "Assets/_Project/Resources/Loading";

        [MenuItem("Horror/Build Phase 26 (Everything)", priority = -4)]
        public static void Build()
        {
            if (Run()) EditorUtility.DisplayDialog(Title, "Done. Open the MainMenu scene and press Play.", "OK");
        }

        [MenuItem("Horror/Build Phase 26 Only", priority = -3)]
        public static void BuildOnly() => Only();

        public static bool Run() => Phase25Builder.Run() && Menu();

        public static bool Only()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("[Phase 26] Stop Play mode first."); return false; }
            Phase9MonsterBuilder.PrefabsOnly();
            return Phase25Builder.Only() && Menu();
        }

        /// <summary>The painting takes the place of the old corridor behind the main menu.</summary>
        public static bool Menu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("[Phase 26] Stop Play mode first."); return false; }
            foreach (string path in AssetDatabase.FindAssets("t:Texture2D", new[] { Loading }).Select(AssetDatabase.GUIDToAssetPath)) Import(path, false);
            Sprite lit = Import(Ui + "Menu_Lit.jpg", true), dark = Import(Ui + "Menu_Dark.jpg", true);

            Scene scene = EditorSceneManager.OpenScene(P6.MenuScenePath, OpenSceneMode.Single);
            foreach (string name in new[] { "Set", "Lamp", "FarLight", "Watcher", "WatcherRim" })
            {
                GameObject old = scene.GetRootGameObjects().FirstOrDefault(g => g.name == name);
                if (old != null) Object.DestroyImmediate(old);
            }
            Transform canvas = GameObject.Find("MenuCanvas").transform;
            Transform before = canvas.Find("Art");
            if (before != null) Object.DestroyImmediate(before.gameObject);
            RectTransform art = P6.Rect("Art", canvas);
            P6.Stretch(art);
            art.SetAsFirstSibling(); // the vignette, the shade and the buttons lie over it
            art.gameObject.AddComponent<RectMask2D>();
            RectTransform pictures = P6.Rect("Pictures", art);
            P6.Stretch(pictures);
            Picture("LampsOff", pictures, dark);
            Image on = Picture("LampsOn", pictures, lit);
            RectTransform dust = P6.Rect("Dust", art);
            P6.Stretch(dust);
            P6.Set(art.gameObject.AddComponent<MenuArt>(), ("lampsOn", on), ("pictures", pictures), ("dustRoot", dust),
                ("dustTexture", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Textures/FX_SoftDot.png")));

            Text subtitle = canvas.Find("Subtitle")?.GetComponent<Text>();
            if (subtitle != null) subtitle.color = new Color(0.78f, 0.74f, 0.68f);
            // The corners of the picture may stay a little lighter than those of the dark corridor.
            Image vignette = canvas.Find("Vignette")?.GetComponent<Image>();
            if (vignette != null) vignette.color = new Color(1f, 1f, 1f, 0.7f);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[Phase 26] The menu and the loading screen have their paintings.");
            return true;
        }

        private static Image Picture(string name, Transform parent, Sprite sprite)
        {
            Image image = P6.UiImage(name, parent, Color.white, false);
            image.sprite = sprite;
            var fit = image.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; // covers wide and square screens alike
            fit.aspectRatio = sprite.rect.width / sprite.rect.height;
            return image;
        }

        /// <summary>Full size and good compression: these are looked at, not walked past.</summary>
        private static Sprite Import(string path, bool sprite)
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            TextureImporterType type = sprite ? TextureImporterType.Sprite : TextureImporterType.Default;
            if (ti.textureType != type || ti.mipmapEnabled || ti.maxTextureSize != 4096 || ti.textureCompression != TextureImporterCompression.CompressedHQ)
            {
                ti.textureType = type;
                if (sprite) ti.spriteImportMode = SpriteImportMode.Single;
                ti.npotScale = TextureImporterNPOTScale.None;
                ti.mipmapEnabled = false;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.maxTextureSize = 4096;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
                ti.SaveAndReimport();
            }
            return sprite ? AssetDatabase.LoadAssetAtPath<Sprite>(path) : null;
        }
    }
}
