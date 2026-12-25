using System.IO;
using System.Linq;
using HorrorGame.Interaction;
using HorrorGame.Items;
using HorrorGame.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using P6 = HorrorGame.EditorTools.Phase6GameLoopBuilder;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// Notes written by hand: every writer has a handwriting and an ink, the reader shows a creased sheet with ruled lines,
    /// and the sheets that lie about have their own words on them. Pictures: Tools/Notes/pages.py.
    /// </summary>
    internal static class NotePages
    {
        private const string Fonts = "Assets/_Project/Art/Fonts/", Pictures = "Assets/_Project/Art/Textures/Notes/", Materials = "Assets/_Project/Art/Materials/Notes";

        // In a hurry, hurt, or not quite themselves any more.
        private static readonly string[] Scrawled = { "Note_L0_Miner", "Note_TornPage", "Note_L3_Okafor", "Note_W_Cell", "Note_W_Dan", "Note_L4_Final", "Note_D_Crew", "Note_D_Bell" };
        // Neat: rules, lists, reports.
        private static readonly string[] Neat =
        {
            "Note_L1_Letter", "Note_L1_Notice", "Note_L1_ColdStart", "Note_L2_Survey", "Note_L2_Names", "Note_L2_Records", "Note_L2_Combination", "Note_L3_Chart", "Note_L4_Protocol", "Note_L4_Order",
            "Note_W_Rules", "Note_W_Warden", "Note_W_Surgery", "Note_W_Generator", "Note_W_Card", "Note_W_Night", "Note_IncidentReport", "Note_D_Paper", "Note_D_Drill",
        };

        private static Font Load(string name) => AssetDatabase.LoadAssetAtPath<Font>(Fonts + name + ".ttf");

        internal static void Hands()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:NoteData"))
            {
                var note = AssetDatabase.LoadAssetAtPath<NoteData>(AssetDatabase.GUIDToAssetPath(guid));
                (string font, int size, Color ink) = Scrawled.Contains(note.name) ? ("ReenieBeanie", 41, new Color(0.13f, 0.11f, 0.11f))
                    : Neat.Contains(note.name) ? ("PatrickHand-Regular", 29, new Color(0.08f, 0.08f, 0.1f)) : ("Kalam-Regular", 26, new Color(0.07f, 0.11f, 0.29f));
                P6.Set(note, ("hand", Load(font)), ("handSize", size), ("ink", ink));
            }
        }

        /// <summary>The sheet in the reader, on the player's prefab.</summary>
        internal static void Reader(Transform hud)
        {
            Transform paper = hud.Find("NoteReader/Content/Paper"), view = paper.Find("Viewport"), old = view.Find("Lines");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var sheet = paper.GetComponent<Image>();
            sheet.sprite = Sprite("Sheet");
            sheet.color = Color.white;
            sheet.type = Image.Type.Simple;
            sheet.rectTransform.sizeDelta = new Vector2(800f, 960f);
            var vp = (RectTransform)view;
            vp.offsetMin = new Vector2(78f, 86f);
            vp.offsetMax = new Vector2(-72f, -128f);
            foreach (Shadow drop in paper.GetComponentsInChildren<Shadow>(true)) Object.DestroyImmediate(drop); // ink has none
            hud.Find("NoteReader").SetAsLastSibling(); // nothing of the HUD shows through the sheet
            RectTransform l = P6.Rect("Lines", view);
            P6.Stretch(l);
            l.SetAsFirstSibling();
            var lines = l.gameObject.AddComponent<RawImage>();
            lines.texture = Texture("Rule", TextureWrapMode.Repeat);
            lines.raycastTarget = false;
            P6.Set(hud.Find("NoteReader").GetComponent<NoteReaderUI>(), ("lines", lines));

            Text credits = hud.GetComponentsInChildren<Text>(true).FirstOrDefault(t => t.text.Contains("SOUND\n") && t.text.Length > 300);
            if (credits == null) Debug.LogError("[Notes] No credits to put the fonts in.");
            else if (!credits.text.Contains("Kalam")) credits.text = credits.text.Replace("SOUND\n", "FONTS (SIL Open Font License)\nBarlow - The Barlow Project Authors\nKalam - Indian Type Foundry\nPatrick Hand - Patrick Wagesreiter\nReenie Beanie - James Grieshaber\n\nSOUND\n");
        }

        /// <summary>The words on the sheets that lie about in the scene.</summary>
        internal static void Sheets()
        {
            Directory.CreateDirectory(Materials);
            int done = 0;
            foreach (NotePickup pickup in Object.FindObjectsByType<NotePickup>(FindObjectsInactive.Include))
            {
                var note = new SerializedObject(pickup).FindProperty("note").objectReferenceValue as NoteData;
                if (note == null) continue;
                foreach (MeshRenderer r in pickup.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (r.sharedMaterial == null || (r.sharedMaterial.name != "Paper" && !r.sharedMaterial.name.StartsWith("Page_")) || r.transform.localScale.y > 0.01f || r.transform.localScale.x < 0.15f) continue;
                    Texture2D words = Texture("Page_" + note.name, TextureWrapMode.Clamp);
                    if (words == null) { Debug.LogError("[Notes] No page for " + note.name + ". Run Tools/Notes/pages.py."); continue; }
                    string path = $"{Materials}/Page_{note.name}.mat";
                    var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
                    m.SetTexture("_BaseMap", words);
                    m.SetFloat("_Smoothness", 0.08f);
                    r.sharedMaterial = m;
                    done++;
                }
            }
            Debug.Log($"[Notes] {done} written sheets.");
        }

        internal static Texture2D Texture(string name, TextureWrapMode wrap)
        {
            string path = Pictures + name + ".png";
            if (!File.Exists(path)) return null;
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.wrapMode != wrap || importer.npotScale != TextureImporterNPOTScale.None)
            {
                importer.wrapMode = wrap; importer.npotScale = TextureImporterNPOTScale.None; importer.alphaIsTransparency = true; importer.anisoLevel = 8;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Sprite Sprite(string name)
        {
            string path = Pictures + name + ".png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single; importer.mipmapEnabled = false; importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
