using System.Collections.Generic;
using HorrorGame.Player;
using HorrorGame.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using P6 = HorrorGame.EditorTools.Phase6GameLoopBuilder;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// Phase 21: the HUD with one condensed typeface, a health block with a trailing hit marker, slim
    /// secondary meters, a compass, subtitles, the view from a hiding place, and the map screen.
    /// Works on the player prefab and can be run again at any time.
    /// </summary>
    internal static class Phase21Hud
    {
        private const string FontDir = "Assets/_Project/Art/Fonts/", Textures = "Assets/_Project/Textures/UI/";
        private static readonly Color Ink = new Color(0.93f, 0.91f, 0.86f), Dim = new Color(0.68f, 0.66f, 0.61f), Red = new Color(0.86f, 0.13f, 0.08f),
            Amber = new Color(0.97f, 0.74f, 0.32f), Panel = new Color(0.02f, 0.022f, 0.025f, 0.62f);

        private static Font bold, medium;

        // ============================================================================ entry points

        internal static void PatchPlayer()
        {
            LoadFonts();
            GameObject player = PrefabUtility.LoadPrefabContents(P6.PlayerPrefabPath);
            try
            {
                PlayerHiding hiding = Phase21Hiding.AddToPlayer(player);
                Transform hud = player.transform.Find("HUD");
                Vitals(hud);
                Ammo(hud);
                Objective(hud);
                Compass(hud);
                Subtitles(hud, player);
                HideView(hud, hiding);
                MapScreen(hud, player);
                Prompts(hud);
                Phase21Story.Ending(hud);
                // On the left shoulder: from the right hand's side the beam burned out whatever was held in it.
                player.transform.Find("CameraRoot/PlayerCamera/Flashlight").localPosition = new Vector3(-0.3f, -0.12f, 0.2f);
                foreach (Text t in hud.GetComponentsInChildren<Text>(true)) SetFont(t);
                PrefabUtility.SaveAsPrefabAsset(player, P6.PlayerPrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(player); }
        }

        /// <summary>Text that lives in the scene rather than in the player.</summary>
        internal static void Scene() => Fonts();

        internal static void Fonts()
        {
            LoadFonts();
            foreach (Text t in Object.FindObjectsByType<Text>(FindObjectsInactive.Include))
                if (!PrefabUtility.IsPartOfPrefabInstance(t) || t.GetComponentInParent<PlayerMotor>(true) == null) SetFont(t);
        }

        private static void LoadFonts()
        {
            AssetDatabase.ImportAsset(FontDir + "BarlowCondensed-SemiBold.ttf");
            AssetDatabase.ImportAsset(FontDir + "BarlowCondensed-Medium.ttf");
            bold = AssetDatabase.LoadAssetAtPath<Font>(FontDir + "BarlowCondensed-SemiBold.ttf");
            medium = AssetDatabase.LoadAssetAtPath<Font>(FontDir + "BarlowCondensed-Medium.ttf");
        }

        /// <summary>The condensed face is narrower and a little smaller than the old one, so it is set larger, once.</summary>
        private static void SetFont(Text t)
        {
            if (t.font == bold || t.font == medium) return;
            bool strong = t.fontStyle == FontStyle.Bold || t.fontStyle == FontStyle.BoldAndItalic;
            t.font = strong ? bold : medium;
            t.fontStyle = t.fontStyle == FontStyle.Italic || t.fontStyle == FontStyle.BoldAndItalic ? FontStyle.Italic : FontStyle.Normal;
            t.fontSize = Mathf.RoundToInt(t.fontSize * 1.18f);
            if (t.resizeTextForBestFit) t.resizeTextMaxSize = Mathf.RoundToInt(t.resizeTextMaxSize * 1.18f);
            EditorUtility.SetDirty(t);
        }

        // ============================================================================ corners

        private static void Vitals(Transform hud)
        {
            Transform back = hud.Find("VitalsBack");
            if (back != null) back.gameObject.SetActive(false);
            RectTransform panel = Fresh("VitalsPanel", hud, 1);
            Corner(panel, Vector2.zero, new Vector2(34f, 30f), new Vector2(392f, 124f));
            Fill(panel, Panel);
            Edge(panel, Red);

            Row(hud, "HealthBar", new Vector2(110f, 108f), new Vector2(236f, 20f), 30f, new Color(0.84f, 0.12f, 0.08f), 34, true);
            Row(hud, "FearBar", new Vector2(110f, 77f), new Vector2(236f, 6f), 22f, new Color(0.62f, 0.42f, 0.86f), 0, false);
            Row(hud, "BatteryBar", new Vector2(110f, 53f), new Vector2(100f, 6f), 22f, Amber, 20, false);

            Transform kit = hud.Find("MedkitPanel");
            var rt = (RectTransform)kit;
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(306f, 53f);
            rt.sizeDelta = new Vector2(100f, 26f);
            var icon = (RectTransform)kit.Find("Icon");
            icon.anchoredPosition = new Vector2(-16f, 0f);
            icon.sizeDelta = new Vector2(24f, 24f);
            Text count = kit.Find("Count").GetComponent<Text>();
            Style(count, bold, 22, TextAnchor.MiddleLeft, Ink);
            Transform oldKey = kit.Find("Key");
            if (oldKey != null) Object.DestroyImmediate(oldKey.gameObject);
            KeyCap(kit, "Key", "H", new Vector2(56f, 0f), 22f);
            P6.Set(kit.GetComponent<MedkitHUD>(), ("format", "{0}/{1}"));

            var stamina = (RectTransform)hud.Find("StaminaBar");
            stamina.anchoredPosition = new Vector2(0f, 46f);
            stamina.sizeDelta = new Vector2(280f, 4f);
            stamina.Find("Background").GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.45f);
        }

        private static void Row(Transform hud, string name, Vector2 position, Vector2 size, float iconSize, Color color, int number, bool blocks)
        {
            var bar = (RectTransform)hud.Find(name);
            bar.anchoredPosition = position;
            bar.sizeDelta = size;
            Image background = bar.Find("Background").GetComponent<Image>(), fill = bar.Find("Fill").GetComponent<Image>();
            background.sprite = null;
            background.color = new Color(1f, 1f, 1f, 0.1f);
            fill.color = color;
            var icon = (RectTransform)bar.Find("Icon");
            icon.anchoredPosition = new Vector2(-34f, 0f);
            icon.sizeDelta = new Vector2(iconSize, iconSize);
            Transform value = bar.Find("Value");
            if (value != null && number > 0)
            {
                Text t = value.GetComponent<Text>();
                Style(t, bold, number, TextAnchor.MiddleLeft, Ink);
                t.rectTransform.anchoredPosition = new Vector2(12f, 0f);
            }
            foreach (string old in new[] { "Ghost", "Blocks" }) { Transform o = bar.Find(old); if (o != null) Object.DestroyImmediate(o.gameObject); }
            if (!blocks) return;

            Image ghost = P6.UiImage("Ghost", bar, new Color(1f, 0.86f, 0.72f, 0.75f), false);
            P6.Stretch(ghost.rectTransform);
            ghost.sprite = fill.sprite;
            ghost.type = Image.Type.Filled;
            ghost.fillMethod = Image.FillMethod.Horizontal;
            ghost.transform.SetSiblingIndex(fill.transform.GetSiblingIndex());
            var lag = P6.GetOrAdd<BarGhostUI>(bar.gameObject);
            P6.Set(lag, ("bar", fill), ("ghost", ghost));
            RectTransform lines = P6.Rect("Blocks", bar);
            P6.Stretch(lines);
            for (int i = 1; i < 10; i++)
            {
                Image line = P6.UiImage("Line", lines, new Color(0.02f, 0.02f, 0.022f, 0.9f), false);
                line.rectTransform.anchorMin = new Vector2(i / 10f, 0f);
                line.rectTransform.anchorMax = new Vector2(i / 10f, 1f);
                line.rectTransform.sizeDelta = new Vector2(3f, 0f);
            }
        }

        /// <summary>
        /// Bars filled with Unity's soft button picture fade out before their ends: health, fear, battery,
        /// stamina and healing all get a plain square picture, so the colour reaches every edge.
        /// </summary>
        internal static int SquareBars(Transform hud)
        {
            Sprite plain = PaintSprite("UI_BarFill", 8, 8, (x, y) => Color.white);
            int n = 0;
            foreach (Image image in hud.GetComponentsInChildren<Image>(true))
            {
                if (image.type != Image.Type.Filled || image.sprite == null || image.sprite.name != "UISprite") continue;
                image.sprite = plain;
                n++;
            }
            return n;
        }

        private static void Ammo(Transform hud)
        {
            Transform back = hud.Find("AmmoBack");
            if (back != null) back.gameObject.SetActive(false);
            RectTransform panel = Fresh("AmmoFrame", hud, 1);
            Corner(panel, new Vector2(1f, 0f), new Vector2(-34f, 30f), new Vector2(300f, 124f));
            Fill(panel, Panel);
            Edge(panel, Amber, true);
            var ammo = (RectTransform)hud.Find("AmmoPanel");
            ammo.anchoredPosition = new Vector2(-54f, 36f);
            ammo.sizeDelta = new Vector2(262f, 112f);
            Style(ammo.Find("WeaponName").GetComponent<Text>(), medium, 24, TextAnchor.MiddleRight, Dim);
            Style(ammo.Find("Ammo").GetComponent<Text>(), bold, 74, TextAnchor.MiddleRight, Ink);
            Style(ammo.Find("Reserve").GetComponent<Text>(), medium, 34, TextAnchor.MiddleLeft, Dim);
            ((RectTransform)ammo.Find("AmmoIcon")).anchoredPosition = new Vector2(-222f, 0f);
            var menu = (RectTransform)hud.Find("WeaponMenu");
            menu.anchoredPosition = new Vector2(-34f, 166f);
        }

        private static void Objective(Transform hud)
        {
            var o = (RectTransform)hud.Find("Objective");
            P6.TopLeft(o, new Vector2(34f, -30f), new Vector2(560f, 84f));
            Transform old = o.Find("Edge");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            Image edge = P6.UiImage("Edge", o, Amber, false);
            edge.rectTransform.anchorMin = new Vector2(0f, 1f);
            edge.rectTransform.anchorMax = new Vector2(0f, 1f);
            edge.rectTransform.pivot = new Vector2(0f, 1f);
            edge.rectTransform.anchoredPosition = Vector2.zero;
            edge.rectTransform.sizeDelta = new Vector2(4f, 60f);
            Text header = o.Find("Header").GetComponent<Text>(), text = o.Find("Text").GetComponent<Text>();
            Style(header, bold, 19, TextAnchor.UpperLeft, header.color);
            P6.TopLeft(header.rectTransform, new Vector2(16f, 0f), new Vector2(540f, 24f));
            Style(text, medium, 27, TextAnchor.UpperLeft, Ink);
            P6.TopLeft(text.rectTransform, new Vector2(16f, -24f), new Vector2(540f, 60f));
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            foreach (Text t in new[] { header, text }) Shade(t);
        }

        // ============================================================================ compass

        private static void Compass(Transform hud)
        {
            RectTransform root = Fresh("Compass", hud, hud.Find("Objective").GetSiblingIndex());
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 1f);
            root.anchoredPosition = new Vector2(0f, -22f);
            root.sizeDelta = new Vector2(520f, 80f);

            RectTransform strip = P6.Rect("Ticks", root);
            strip.anchorMin = strip.anchorMax = strip.pivot = new Vector2(0.5f, 1f);
            strip.anchoredPosition = new Vector2(0f, -26f);
            strip.sizeDelta = new Vector2(520f, 12f);
            var ticks = strip.gameObject.AddComponent<RawImage>();
            ticks.texture = Paint("UI_CompassTicks", 360, 12, true, (x, y) =>
            {
                // One 45-degree piece: a tick every 5 degrees, taller every 15.
                float d = x / 360f * 45f, near = Mathf.Abs(d - Mathf.Round(d / 5f) * 5f);
                float tall = Mathf.Abs(d - Mathf.Round(d / 15f) * 15f) < 1f ? 1f : 0.5f;
                return new Color(1f, 1f, 1f, near < 0.16f && y / 12f > 1f - tall ? 0.7f : 0f);
            });
            ticks.raycastTarget = false;
            ticks.color = new Color(0.9f, 0.88f, 0.82f, 0.75f);

            var letters = new Object[8];
            string[] names = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
            for (int i = 0; i < 8; i++)
            {
                Text t = P6.Label("Letter_" + names[i], root, 0, TextAnchor.LowerCenter, i == 0 ? Red : Ink);
                Style(t, i % 2 == 0 ? bold : medium, i % 2 == 0 ? 24 : 17, TextAnchor.LowerCenter, i == 0 ? new Color(0.95f, 0.3f, 0.22f) : Ink);
                t.text = names[i];
                t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(0.5f, 1f);
                t.rectTransform.pivot = new Vector2(0.5f, 0f);
                t.rectTransform.anchoredPosition = new Vector2(0f, -25f);
                t.rectTransform.sizeDelta = new Vector2(40f, 24f);
                Shade(t);
                letters[i] = t;
            }
            Image middle = P6.UiImage("Middle", root, Ink, false);
            middle.rectTransform.anchorMin = middle.rectTransform.anchorMax = middle.rectTransform.pivot = new Vector2(0.5f, 1f);
            middle.rectTransform.anchoredPosition = new Vector2(0f, -26f);
            middle.rectTransform.sizeDelta = new Vector2(2f, 16f);

            RectTransform marker = P6.Rect("Goal", root);
            marker.anchorMin = marker.anchorMax = marker.pivot = new Vector2(0.5f, 1f);
            marker.anchoredPosition = new Vector2(0f, -42f);
            marker.sizeDelta = new Vector2(60f, 30f);
            var group = marker.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            Image diamond = P6.UiImage("Diamond", marker, Amber, false);
            diamond.rectTransform.anchorMin = diamond.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            diamond.rectTransform.sizeDelta = new Vector2(10f, 10f);
            diamond.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            Text metres = P6.Label("Distance", marker, 0, TextAnchor.UpperCenter, Amber);
            Style(metres, bold, 18, TextAnchor.UpperCenter, Amber);
            P6.Stretch(metres.rectTransform);
            metres.rectTransform.offsetMax = new Vector2(0f, -8f);
            Shade(metres);
            Text room = P6.Label("Room", root, 0, TextAnchor.UpperCenter, Ink);
            Style(room, medium, 26, TextAnchor.UpperCenter, new Color(Ink.r, Ink.g, Ink.b, 0f));
            room.rectTransform.anchorMin = room.rectTransform.anchorMax = room.rectTransform.pivot = new Vector2(0.5f, 1f);
            room.rectTransform.anchoredPosition = new Vector2(0f, -78f);
            room.rectTransform.sizeDelta = new Vector2(600f, 34f);
            Shade(room);

            var compass = root.gameObject.AddComponent<CompassUI>();
            P6.Set(compass, ("ticks", ticks), ("marker", marker), ("markerGroup", group), ("distance", metres), ("roomName", room));
            P6.SetArray(compass, "letters", letters);
            // The save notice was in the same place.
            var notice = (RectTransform)hud.Find("CheckpointNotice");
            notice.anchoredPosition = new Vector2(0f, -150f);
        }

        // ============================================================================ subtitles, hiding, prompts

        private static void Subtitles(Transform hud, GameObject player)
        {
            RectTransform root = Fresh("Subtitles", hud, hud.Find("Inventory").GetSiblingIndex());
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0f);
            root.anchoredPosition = new Vector2(0f, 84f);
            root.sizeDelta = new Vector2(980f, 90f);
            var group = root.gameObject.AddComponent<CanvasGroup>();
            Text label = P6.Label("Text", root, 0, TextAnchor.LowerCenter, Ink);
            Style(label, medium, 30, TextAnchor.LowerCenter, Ink);
            label.supportRichText = true;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            P6.Stretch(label.rectTransform);
            Shade(label);
            var source = root.gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            P6.Set(root.gameObject.AddComponent<SubtitleUI>(), ("group", group), ("label", label), ("source", source));
        }

        private static void HideView(Transform hud, PlayerHiding hiding)
        {
            RectTransform root = Fresh("HideView", hud, 0);
            P6.Stretch(root);
            CanvasGroup Layer(string name, Sprite sprite)
            {
                Image image = P6.UiImage(name, root, Color.white, false);
                P6.Stretch(image.rectTransform);
                image.rectTransform.offsetMin = new Vector2(-20f, -40f);
                image.rectTransform.offsetMax = new Vector2(20f, 40f);
                image.sprite = sprite;
                var g = image.gameObject.AddComponent<CanvasGroup>();
                g.alpha = 0f;
                return g;
            }
            // Louvres in two doors: five slits each, soft edges, a seam of light in the middle.
            CanvasGroup slats = Layer("Slats", PaintSprite("UI_HideSlats", 960, 540, (x, y) =>
            {
                float u = x / 960f, v = y / 540f, open = 0f;
                for (int side = 0; side < 2; side++)
                    for (int i = 0; i < 6; i++)
                    {
                        float cx = side == 0 ? 0.27f : 0.73f, cy = 0.3f + i * 0.094f;
                        float dx = Mathf.Abs(u - cx) - 0.195f, dy = Mathf.Abs(v - cy) - 0.026f;
                        float d = new Vector2(Mathf.Max(dx * 1.78f, 0f), Mathf.Max(dy, 0f)).magnitude + Mathf.Min(Mathf.Max(dx * 1.78f, dy), 0f);
                        open = Mathf.Max(open, Mathf.Clamp01(0.5f - d / 0.006f));
                    }
                open = Mathf.Max(open, Mathf.Clamp01(1f - Mathf.Abs(u - 0.5f) / 0.0022f) * 0.6f * (v > 0.05f && v < 0.95f ? 1f : 0f));
                float metal = 0.022f + 0.02f * v + 0.006f * Mathf.PerlinNoise(x * 0.02f, y * 0.3f);
                return new Color(metal, metal * 1.05f, metal, 1f - open);
            }));
            CanvasGroup low = Layer("Low", PaintSprite("UI_HideLow", 480, 270, (x, y) =>
            {
                float u = x / 480f, v = y / 270f;
                float top = Mathf.InverseLerp(0.6f, 0.68f, v + 0.012f * Mathf.Sin(u * 21f) + 0.02f * Mathf.PerlinNoise(u * 14f, 3f));
                float side = Mathf.InverseLerp(0.36f, 0.5f, Mathf.Abs(u - 0.5f));
                return new Color(0.012f, 0.012f, 0.013f, Mathf.Clamp01(Mathf.Max(top, side * 0.95f)));
            }));
            P6.Set(root.gameObject.AddComponent<HideOverlayUI>(), ("hiding", hiding), ("slats", slats), ("low", low));
        }

        private static void Prompts(Transform hud)
        {
            Transform prompt = hud.Find("InteractPrompt");
            Text label = prompt.Find("Label").GetComponent<Text>();
            Style(label, medium, 28, TextAnchor.MiddleCenter, Ink);
            Shade(label);
            Text message = hud.Find("Message/Label").GetComponent<Text>();
            Style(message, medium, 26, TextAnchor.MiddleCenter, Ink);
            Shade(message);
        }

        // ============================================================================ the map screen

        private static void MapScreen(Transform hud, GameObject player)
        {
            RectTransform root = Fresh("Map", hud, hud.childCount); // above everything, the weapon row included
            P6.Stretch(root);
            RectTransform content = P6.Rect("Content", root);
            P6.Stretch(content);
            var group = content.gameObject.AddComponent<CanvasGroup>();
            Fill(content, new Color(0.012f, 0.014f, 0.016f, 0.99f));

            Text title = P6.Label("Title", content, 0, TextAnchor.UpperLeft, Ink);
            Style(title, bold, 46, TextAnchor.UpperLeft, Ink);
            P6.TopLeft(title.rectTransform, new Vector2(80f, -56f), new Vector2(800f, 56f));
            Text goal = P6.Label("Goal", content, 0, TextAnchor.UpperLeft, Amber);
            Style(goal, medium, 28, TextAnchor.UpperLeft, Amber);
            P6.TopLeft(goal.rectTransform, new Vector2(80f, -112f), new Vector2(330f, 200f));
            goal.horizontalOverflow = HorizontalWrapMode.Wrap;
            Text hint = P6.Label("Hint", content, 0, TextAnchor.LowerLeft, Dim);
            Style(hint, medium, 24, TextAnchor.LowerLeft, Dim);
            hint.text = "[M] Close     [W/S] Other levels";
            hint.rectTransform.anchorMin = hint.rectTransform.anchorMax = hint.rectTransform.pivot = Vector2.zero;
            hint.rectTransform.anchoredPosition = new Vector2(80f, 48f);
            hint.rectTransform.sizeDelta = new Vector2(500f, 30f);

            // Key to the marks
            (string icon, Color color, string text)[] legend =
            {
                ("MapArrow", Ink, "You"), ("MapGoal", Amber, "Objective"), (null, new Color(0.85f, 0.72f, 0.4f), "Door"),
                (null, new Color(0.92f, 0.2f, 0.14f), "Locked door"), ("MapHide", new Color(0.45f, 0.82f, 0.62f), "Hiding place"),
            };
            for (int i = 0; i < legend.Length; i++)
            {
                float y = 260f - i * 34f;
                Image mark = P6.UiImage("Key" + i, content, legend[i].color, false);
                if (legend[i].icon != null) mark.sprite = IconPainter.Get(legend[i].icon);
                mark.rectTransform.anchorMin = mark.rectTransform.anchorMax = Vector2.zero;
                mark.rectTransform.anchoredPosition = new Vector2(92f, y);
                mark.rectTransform.sizeDelta = legend[i].icon != null ? new Vector2(24f, 24f) : new Vector2(24f, 5f);
                Text t = P6.Label("KeyText" + i, content, 0, TextAnchor.MiddleLeft, Dim);
                Style(t, medium, 24, TextAnchor.MiddleLeft, Dim);
                t.text = legend[i].text;
                t.rectTransform.anchorMin = t.rectTransform.anchorMax = Vector2.zero;
                t.rectTransform.pivot = new Vector2(0f, 0.5f);
                t.rectTransform.anchoredPosition = new Vector2(118f, y);
                t.rectTransform.sizeDelta = new Vector2(240f, 30f);
            }

            RectTransform frame = P6.Rect("Frame", content);
            frame.anchorMin = Vector2.zero;
            frame.anchorMax = Vector2.one;
            frame.offsetMin = new Vector2(440f, 50f);
            frame.offsetMax = new Vector2(-70f, -50f);
            var plan = P6.Rect("Plan", frame).gameObject.AddComponent<RawImage>();
            plan.raycastTarget = false;

            T Mark<T>(T g, Vector2 size) where T : Graphic
            {
                g.rectTransform.SetParent(plan.transform, false);
                g.rectTransform.anchorMin = g.rectTransform.anchorMax = Vector2.zero;
                g.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                g.rectTransform.sizeDelta = size;
                return g;
            }
            Image Icon(string name, string icon, Color color, float size)
            {
                Image g = Mark(P6.UiImage(name, content, color, false), new Vector2(size, size));
                if (icon != null) g.sprite = IconPainter.Get(icon);
                return g;
            }
            Image door = Icon("DoorMark", null, Amber, 20f), hide = Icon("HideMark", "MapHide", new Color(0.45f, 0.82f, 0.62f), 20f);
            Text roomName = Mark(P6.Label("RoomName", content, 0, TextAnchor.MiddleCenter, Ink), new Vector2(150f, 60f));
            Style(roomName, medium, 25, TextAnchor.MiddleCenter, new Color(Ink.r, Ink.g, Ink.b, 0.9f));
            roomName.horizontalOverflow = HorizontalWrapMode.Wrap;
            Shade(roomName);
            Image me = Icon("Player", "MapArrow", Color.white, 34f), goalMark = Icon("GoalMark", "MapGoal", Amber, 30f);
            foreach (Graphic g in new Graphic[] { door, hide, roomName }) g.gameObject.SetActive(false);

            var ui = root.gameObject.AddComponent<MapUI>();
            var menus = player.GetComponentInChildren<MenuStack>(true);
            P6.Set(ui, ("input", player.GetComponent<PlayerInputHandler>()), ("menus", menus), ("group", group), ("plan", plan), ("title", title), ("goalText", goal),
                ("playerMark", me), ("goalMark", goalMark), ("doorTemplate", door), ("hideTemplate", hide), ("nameTemplate", roomName));
            var inventory = new SerializedObject(player.GetComponentInChildren<InventoryUI>(true));
            foreach (string field in new[] { "uiAudio", "openClip", "closeClip" })
                P6.Set(ui, (field, inventory.FindProperty(field).objectReferenceValue));
            content.gameObject.SetActive(false);
        }

        // ============================================================================ small things

        /// <summary>A new object with this name at this place in the drawing order, replacing the one from the last run.</summary>
        private static RectTransform Fresh(string name, Transform parent, int index)
        {
            Transform old = parent.Find(name);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            RectTransform rt = P6.Rect(name, parent);
            rt.SetSiblingIndex(Mathf.Min(index, parent.childCount - 1));
            return rt;
        }

        private static void Corner(RectTransform rt, Vector2 corner, Vector2 position, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = corner;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }

        private static void Fill(RectTransform rt, Color color)
        {
            var image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
        }

        private static void Edge(RectTransform panel, Color color, bool right = false)
        {
            Image edge = P6.UiImage("Edge", panel, color, false);
            edge.rectTransform.anchorMin = new Vector2(right ? 1f : 0f, 0f);
            edge.rectTransform.anchorMax = new Vector2(right ? 1f : 0f, 1f);
            edge.rectTransform.pivot = new Vector2(right ? 1f : 0f, 0.5f);
            edge.rectTransform.sizeDelta = new Vector2(4f, 0f);
        }

        internal static void KeyCap(Transform parent, string name, string key, Vector2 position, float size)
        {
            Image cap = P6.UiImage(name, parent, new Color(0.9f, 0.88f, 0.82f, 0.16f), false);
            cap.rectTransform.anchorMin = cap.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            cap.rectTransform.anchoredPosition = position;
            cap.rectTransform.sizeDelta = new Vector2(size, size);
            Text t = P6.Label("Letter", cap.transform, 0, TextAnchor.MiddleCenter, Ink);
            Style(t, bold, Mathf.RoundToInt(size * 0.78f), TextAnchor.MiddleCenter, Ink);
            t.text = key;
            P6.Stretch(t.rectTransform);
        }

        internal static void Font(Text t, bool strong)
        {
            if (medium == null) LoadFonts(); // when a later phase is built on its own: without a font the words are invisible
            t.font = strong ? bold : medium;
        }

        private static void Style(Text t, Font font, int size, TextAnchor anchor, Color color)
        {
            t.font = font;
            t.fontSize = size;
            t.fontStyle = FontStyle.Normal;
            t.alignment = anchor;
            t.color = color;
        }

        private static void Shade(Text t)
        {
            var s = P6.GetOrAdd<Shadow>(t.gameObject);
            s.effectColor = new Color(0f, 0f, 0f, 0.85f);
            s.effectDistance = new Vector2(1.5f, -1.5f);
        }

        private static Texture2D Paint(string name, int w, int h, bool repeat, System.Func<int, int, Color> pixel, bool sprite = false)
        {
            string path = Textures + name + ".png";
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = pixel(x, y);
            tex.SetPixels(px);
            byte[] png = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);
            if (!System.IO.File.Exists(path) || !System.Linq.Enumerable.SequenceEqual(System.IO.File.ReadAllBytes(path), png))
            {
                System.IO.File.WriteAllBytes(path, png);
                AssetDatabase.ImportAsset(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = sprite ? TextureImporterType.Sprite : TextureImporterType.Default;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Sprite PaintSprite(string name, int w, int h, System.Func<int, int, Color> pixel)
        {
            Paint(name, w, h, false, pixel, true);
            return AssetDatabase.LoadAssetAtPath<Sprite>(Textures + name + ".png");
        }
    }
}
