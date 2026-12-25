using System.IO;
using System.Linq;
using HorrorGame.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// One-click setup for Phase 14 (menus + loading screen): menu Horror > Build Phase 14 Menus.
    /// Runs Phases 6-13 first, then restyles every menu (main menu, settings, pause, death,
    /// ending): gradient buttons with an animated red accent, a flickering neon title, a
    /// vignette and side shade, red sliders and toggles, a creeping menu camera and something
    /// standing at the end of the menu corridor. The loading screen with shader warm-up
    /// (SceneLoader) needs no setup - every scene change already goes through it.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Phase14MenuBuilder
    {
        private const string Title = "Phase 14 builder";
        private const string UiDir = "Assets/_Project/Textures/UI";
        private static readonly Color Accent = new Color(0.86f, 0.13f, 0.08f);
        private static readonly Color TextNormal = new Color(0.74f, 0.71f, 0.66f);

        private static Sprite gradient, vignette;

        [MenuItem("Horror/Build Phase 14 Menus", priority = 13)]
        [MenuItem("Tools/Horror/Build Phase 14 Menus", priority = 13)]
        [MenuItem("Assets/Horror/Build Phase 14 Menus", priority = 13)]
        public static void Build()
        {
            if (!Run()) return;
            EditorUtility.DisplayDialog(Title,
                "Done! The MainMenu scene is open - press Play.\n\nAll menus are restyled and every scene change " +
                "now goes through the loading screen, which also warms up the shaders.\n\n" +
                "If you re-run an earlier phase builder, run this one again afterwards.", "OK");
        }

        internal static bool Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(Title, "Stop Play mode first, then run the builder again.", "OK");
                return false;
            }
            if (!Phase13SoundBuilder.Run()) return false;
            try
            {
                EditorUtility.DisplayProgressBar(Title, "Menu textures...", 0.2f);
                gradient = MakeSprite("UI_Gradient", 256, 4, (x, y) => new Color(1f, 1f, 1f, Mathf.Pow(1f - x, 1.6f)));
                vignette = MakeSprite("UI_Vignette", 256, 256, (x, y) =>
                {
                    float d = new Vector2(x - 0.5f, y - 0.5f).magnitude / 0.7071f;
                    return new Color(0f, 0f, 0f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 1f, d)));
                });

                EditorUtility.DisplayProgressBar(Title, "Main menu...", 0.4f);
                StyleMainMenu();
                EditorUtility.DisplayProgressBar(Title, "In-game menus...", 0.7f);
                StylePlayerMenus();
                AssetDatabase.SaveAssets();
                Debug.Log("[Phase 14] Menus restyled; loading screen active.");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
            return true;
        }

        // ------------------------------------------------------------------ main menu

        private static void StyleMainMenu()
        {
            var scene = EditorSceneManager.OpenScene(Phase6GameLoopBuilder.MenuScenePath, OpenSceneMode.Single);
            GameObject canvasGo = GameObject.Find("MenuCanvas");
            if (canvasGo == null) { Debug.LogWarning("[Phase 14] MenuCanvas not found."); return; }
            Transform canvas = canvasGo.transform;
            AudioSource hover = HoverSource(canvas);

            // Backdrop: vignette + a dark shade behind the button column.
            Image vig = Phase6GameLoopBuilder.UiImage("Vignette", canvas, new Color(1f, 1f, 1f, 0.92f), false);
            vig.sprite = vignette;
            Phase6GameLoopBuilder.Stretch(vig.rectTransform);
            vig.transform.SetSiblingIndex(0);
            Image shade = Phase6GameLoopBuilder.UiImage("SideShade", canvas, new Color(0f, 0f, 0f, 0.82f), false);
            shade.sprite = gradient;
            shade.rectTransform.anchorMin = new Vector2(0f, 0f);
            shade.rectTransform.anchorMax = new Vector2(0f, 1f);
            shade.rectTransform.pivot = new Vector2(0f, 0.5f);
            shade.rectTransform.sizeDelta = new Vector2(1100f, 0f);
            shade.rectTransform.anchoredPosition = Vector2.zero;
            shade.transform.SetSiblingIndex(1);

            // Neon title with a glow copy behind it.
            Text title = canvas.Find("Title")?.GetComponent<Text>();
            if (title != null)
            {
                title.color = new Color(0.82f, 0.1f, 0.06f);
                title.fontSize = 104;
                title.fontStyle = FontStyle.Bold;
                var glowGo = Object.Instantiate(title.gameObject, canvas);
                glowGo.name = "TitleGlow";
                glowGo.transform.SetSiblingIndex(title.transform.GetSiblingIndex());
                Object.DestroyImmediate(glowGo.GetComponent<Shadow>());
                var glow = glowGo.GetComponent<Text>();
                glow.color = new Color(1f, 0.15f, 0.05f, 0.45f);
                var o1 = glowGo.AddComponent<Outline>();
                o1.effectColor = new Color(1f, 0.1f, 0.05f, 0.35f);
                o1.effectDistance = new Vector2(6f, 6f);
                var o2 = glowGo.AddComponent<Outline>();
                o2.effectColor = new Color(1f, 0.1f, 0.05f, 0.18f);
                o2.effectDistance = new Vector2(12f, -12f);
                Phase6GameLoopBuilder.Set(title.gameObject.AddComponent<TitleFlicker>(), ("main", title), ("glow", glow));

                Image line = Phase6GameLoopBuilder.UiImage("TitleRule", canvas, new Color(Accent.r, Accent.g, Accent.b, 0.9f), false);
                line.sprite = gradient;
                RectTransform rt = line.rectTransform;
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 0.5f);
                rt.anchoredPosition = new Vector2(146f, 222f);
                rt.sizeDelta = new Vector2(620f, 3f);
            }
            Text subtitle = canvas.Find("Subtitle")?.GetComponent<Text>();
            if (subtitle != null)
            {
                subtitle.fontStyle = FontStyle.Italic;
                subtitle.color = new Color(0.66f, 0.63f, 0.58f);
            }

            Text version = Phase6GameLoopBuilder.Label("Version", canvas, 15, TextAnchor.LowerRight, new Color(0.45f, 0.43f, 0.4f));
            RectTransform vr = version.rectTransform;
            vr.anchorMin = vr.anchorMax = vr.pivot = new Vector2(1f, 0f);
            vr.anchoredPosition = new Vector2(-40f, 30f);
            vr.sizeDelta = new Vector2(600f, 30f);
            version.text = "v2.0   -   7 levels   -   the facility remembers you";

            foreach (Button b in canvas.GetComponentsInChildren<Button>(true)) StyleButton(b, hover);
            foreach (Slider s in canvas.GetComponentsInChildren<Slider>(true)) StyleSlider(s);
            foreach (Toggle t in canvas.GetComponentsInChildren<Toggle>(true)) StyleToggle(t);
            foreach (Image panel in canvas.GetComponentsInChildren<Image>(true).Where(i => i.name == "Panel")) StylePanel(panel);

            // The corridor: a creeping camera, music, and something at the far end.
            GameObject cam = GameObject.Find("MenuCamera");
            if (cam != null && cam.GetComponent<MenuCameraDrift>() == null) cam.AddComponent<MenuCameraDrift>();
            GameObject audio = GameObject.Find("MenuAudio");
            if (audio != null)
            {
                var music = audio.AddComponent<AudioSource>();
                music.clip = SoundBuilder.Load("Music/Menu");
                music.loop = true;
                music.playOnAwake = true;
                music.spatialBlend = 0f;
                music.volume = 0.55f;
            }
            PlaceWatcher();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        /// <summary>A Stalker standing still in the red light at the end of the corridor.</summary>
        private static void PlaceWatcher()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemies/Monsters/Stalker.prefab");
            Transform model = prefab != null ? prefab.transform.Find("Model") : null;
            if (model == null) { Debug.LogWarning("[Phase 14] Stalker model not found; no watcher in the menu."); return; }
            var watcher = Object.Instantiate(model.gameObject);
            watcher.name = "Watcher";
            watcher.transform.SetPositionAndRotation(new Vector3(-0.35f, 0f, 17.2f), Quaternion.Euler(0f, 172f, 0f));
            watcher.transform.localScale = model.localScale;
            foreach (Joint j in watcher.GetComponentsInChildren<Joint>(true)) Object.DestroyImmediate(j);
            foreach (Rigidbody r in watcher.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(r);
            foreach (Collider c in watcher.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (MonoBehaviour m in watcher.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(m);
            var animator = watcher.GetComponent<Animator>();
            if (animator != null) animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            var rim = new GameObject("WatcherRim").AddComponent<Light>();
            rim.transform.position = new Vector3(-0.2f, 2.4f, 18.6f);
            rim.type = LightType.Point;
            rim.color = new Color(1f, 0.15f, 0.08f);
            rim.intensity = 1.4f;
            rim.range = 4f;
            rim.shadows = LightShadows.Soft;
        }

        // ------------------------------------------------------------------ in-game menus

        private static void StylePlayerMenus()
        {
            GameObject player = PrefabUtility.LoadPrefabContents(Phase6GameLoopBuilder.PlayerPrefabPath);
            try
            {
                Transform hud = player.transform.Find("HUD");
                if (hud == null) { Debug.LogWarning("[Phase 14] Player HUD not found."); return; }
                AudioSource hover = HoverSource(hud);
                foreach (Button b in hud.GetComponentsInChildren<Button>(true)) StyleButton(b, hover);
                foreach (Slider s in hud.GetComponentsInChildren<Slider>(true)) StyleSlider(s);
                foreach (Toggle t in hud.GetComponentsInChildren<Toggle>(true)) StyleToggle(t);
                foreach (Image panel in hud.GetComponentsInChildren<Image>(true).Where(i => i.name == "Panel")) StylePanel(panel);
                foreach (Image backdrop in hud.GetComponentsInChildren<Image>(true).Where(i => i.name == "Backdrop"))
                {
                    if (backdrop.transform.parent.Find("Vignette") != null) continue;
                    Image vig = Phase6GameLoopBuilder.UiImage("Vignette", backdrop.transform.parent, new Color(1f, 1f, 1f, 0.85f), false);
                    vig.sprite = vignette;
                    Phase6GameLoopBuilder.Stretch(vig.rectTransform);
                    vig.transform.SetSiblingIndex(backdrop.transform.GetSiblingIndex() + 1);
                    vig.gameObject.layer = backdrop.gameObject.layer;
                }
                foreach (Text t in hud.GetComponentsInChildren<Text>(true).Where(x => x.name == "Title"))
                {
                    t.color = new Color(0.82f, 0.12f, 0.07f);
                    t.fontStyle = FontStyle.Bold;
                    if (t.GetComponent<Shadow>() == null) t.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(3f, -3f);
                }
                PrefabUtility.SaveAsPrefabAsset(player, Phase6GameLoopBuilder.PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(player);
            }
        }

        // ------------------------------------------------------------------ widgets

        internal static AudioSource HoverSource(Transform parent)
        {
            Transform existing = parent.Find("UIHover");
            if (existing != null) return existing.GetComponent<AudioSource>();
            var go = new GameObject("UIHover");
            go.transform.SetParent(parent, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.ignoreListenerPause = true;
            return s;
        }

        internal static void StyleButton(Button b, AudioSource hover)
        {
            if (b.transform.Find("Accent") != null) return;
            var image = b.GetComponent<Image>();
            if (image != null)
            {
                image.sprite = gradient;
                image.type = Image.Type.Simple;
                image.color = Color.white;
            }
            ColorBlock c = b.colors;
            c.normalColor = new Color(0.05f, 0.05f, 0.05f, 0.6f);
            c.highlightedColor = new Color(0.42f, 0.06f, 0.04f, 0.8f);
            c.selectedColor = c.highlightedColor;
            c.pressedColor = new Color(0.7f, 0.1f, 0.06f, 0.95f);
            c.disabledColor = new Color(0.03f, 0.03f, 0.03f, 0.3f);
            c.fadeDuration = 0.1f;
            b.colors = c;

            Text label = b.GetComponentInChildren<Text>(true);
            if (label != null)
            {
                label.alignment = TextAnchor.MiddleLeft;
                label.rectTransform.offsetMin = new Vector2(30f, label.rectTransform.offsetMin.y);
                label.fontSize = Mathf.Max(label.fontSize, 24);
                label.text = label.text.ToUpperInvariant();
                label.color = TextNormal;
                if (label.GetComponent<Shadow>() == null) label.gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.8f);
            }

            Image accent = Phase6GameLoopBuilder.UiImage("Accent", b.transform, Accent, false);
            RectTransform rt = accent.rectTransform;
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.sizeDelta = new Vector2(0f, 0f);
            rt.anchoredPosition = Vector2.zero;
            accent.gameObject.layer = b.gameObject.layer;

            var fx = b.gameObject.AddComponent<MenuButtonFX>();
            Phase6GameLoopBuilder.Set(fx, ("accent", rt), ("label", label != null ? label.rectTransform : null), ("labelText", label),
                ("normalText", TextNormal), ("audioSource", hover), ("hoverClip", SoundBuilder.Load("UI/Navigate")));
        }

        private static void StyleSlider(Slider s)
        {
            if (s.fillRect != null && s.fillRect.TryGetComponent(out Image fill)) fill.color = Accent;
            if (s.handleRect != null && s.handleRect.TryGetComponent(out Image handle)) handle.color = new Color(0.92f, 0.88f, 0.8f);
            Transform bg = s.transform.Find("Background");
            if (bg != null && bg.TryGetComponent(out Image back)) back.color = new Color(1f, 1f, 1f, 0.12f);
        }

        private static void StyleToggle(Toggle t)
        {
            if (t.graphic != null) t.graphic.color = Accent;
            if (t.targetGraphic != null) t.targetGraphic.color = new Color(0.15f, 0.15f, 0.15f, 1f);
        }

        private static void StylePanel(Image panel)
        {
            panel.color = new Color(0.035f, 0.033f, 0.035f, 0.97f);
            if (panel.transform.Find("TopRule") != null) return;
            Image rule = Phase6GameLoopBuilder.UiImage("TopRule", panel.transform, Accent, false);
            RectTransform rt = rule.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(0f, 3f);
            rt.anchoredPosition = Vector2.zero;
            rule.gameObject.layer = panel.gameObject.layer;
            var outline = panel.GetComponent<Outline>() ?? panel.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 1f, 1f, 0.06f);
            outline.effectDistance = new Vector2(1f, -1f);
        }

        /// <summary>Writes a small generated texture as a PNG and imports it as a UI sprite.</summary>
        private static Sprite MakeSprite(string name, int w, int h, System.Func<float, float, Color> pixel)
        {
            string path = $"{UiDir}/{name}.png";
            if (!File.Exists(path))
            {
                Directory.CreateDirectory(UiDir);
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                        tex.SetPixel(x, y, pixel(x / (float)(w - 1), y / (float)(h - 1)));
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
