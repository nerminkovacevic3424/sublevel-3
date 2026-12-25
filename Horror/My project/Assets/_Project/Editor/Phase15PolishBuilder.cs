using System.Collections.Generic;
using System.Linq;
using HorrorGame.Interaction;
using HorrorGame.Items;
using HorrorGame.Player;
using HorrorGame.UI;
using HorrorGame.Weapons;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// One-click setup for Phase 15 (weapons, HUD, pickups): menu Horror > Build Phase 15 Polish.
    /// Runs Phases 6-14 first, then:
    /// - new first-person weapon models with gloved hands and sleeves, a soft light so you can
    ///   see them in the dark, sway / walk bob / sprint pose / aim-down-sights (WeaponSway),
    /// - a redesigned HUD: icon-led vitals with numbers, a big ammo counter with the ammo type,
    ///   and a weapon selector with a silhouette card per weapon,
    /// - every pickup gets its own model (an ammo box per calibre, battery, medkit) and a
    ///   floating icon + name tag that fades in as you get close; fuses, keys, notes and
    ///   weapons lying in the levels get tags too.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Phase15PolishBuilder
    {
        private const string Title = "Phase 15 builder";
        private const string PickupDir = "Assets/_Project/Prefabs/Pickups";
        private static readonly Color Accent = new Color(0.86f, 0.13f, 0.08f);
        private static readonly Color Dim = new Color(0.72f, 0.69f, 0.64f);
        private static Font font;
        private static Sprite gradient;
        private static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

        [MenuItem("Horror/Build Phase 15 Polish", priority = 14)]
        [MenuItem("Tools/Horror/Build Phase 15 Polish", priority = 14)]
        [MenuItem("Assets/Horror/Build Phase 15 Polish", priority = 14)]
        public static void Build()
        {
            if (!Run()) return;
            EditorUtility.DisplayDialog(Title,
                "Done! The MainMenu scene is open - press Play.\n\n" +
                "New weapon models with hands, weapon sway and aiming, a redesigned HUD and weapon selector, " +
                "and every pickup now has its own model and a floating name tag.\n\n" +
                "If you re-run an earlier phase builder, run this one again afterwards.", "OK");
        }

        internal static bool Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(Title, "Stop Play mode first, then run the builder again.", "OK");
                return false;
            }
            if (!Phase14MenuBuilder.Run()) return false;
            try
            {
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                gradient = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Textures/UI/UI_Gradient.png");
                mats.Clear();
                ViewModelKit.Reset();
                EditorUtility.DisplayProgressBar(Title, "Downloaded models...", 0.05f);
                ArtImporter.Import();
                EditorUtility.DisplayProgressBar(Title, "Icons...", 0.1f);
                foreach (string icon in IconPainter.Library.Keys.ToArray()) IconPainter.Get(icon, 96, true);

                EditorUtility.DisplayProgressBar(Title, "Weapons and HUD...", 0.3f);
                int weapons = PatchPlayer();
                EditorUtility.DisplayProgressBar(Title, "Pickups...", 0.6f);
                int prefabs = RestylePickupPrefabs();
                EditorUtility.DisplayProgressBar(Title, "Level items...", 0.8f);
                var scene = EditorSceneManager.OpenScene(Phase6GameLoopBuilder.GameScenePath, OpenSceneMode.Single);
                int tagged = TagSceneItems();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                EditorSceneManager.OpenScene(Phase6GameLoopBuilder.MenuScenePath, OpenSceneMode.Single);
                AssetDatabase.SaveAssets();
                Debug.Log($"[Phase 15] Polish: {weapons} weapon models, {prefabs} pickup prefabs, {tagged} level items tagged.");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
            return true;
        }

        // ============================================================================ player

        private static int PatchPlayer()
        {
            GameObject player = PrefabUtility.LoadPrefabContents(Phase6GameLoopBuilder.PlayerPrefabPath);
            int count = 0;
            try
            {
                Transform cam = player.transform.Find("CameraRoot/PlayerCamera");
                Transform holder = cam != null ? cam.Find("WeaponHolder") : null;
                if (holder == null) { Debug.LogWarning("[Phase 15] WeaponHolder not found."); return 0; }

                var icons = new Dictionary<string, Sprite>();
                foreach (Weapon w in holder.GetComponentsInChildren<Weapon>(true))
                {
                    Transform model = w.transform.Find("Model");
                    if (model == null) continue;
                    ViewModelKit.Spec spec = ViewModelKit.Build(w.name, model);
                    model.localPosition = spec.rest;
                    model.localRotation = Quaternion.Euler(spec.euler);
                    Transform muzzle = model.Find("Muzzle");
                    if (muzzle != null) muzzle.localPosition = spec.muzzle;
                    Phase6GameLoopBuilder.Set(w, ("sightHeight", spec.sightHeight),
                        ("aimPull", spec.aimPull != 0f ? spec.aimPull : 0.05f), ("rig", w.GetComponent<WeaponRig>()));
                    Phase6GameLoopBuilder.SetLayerRecursively(model.gameObject, holder.gameObject.layer);
                    icons[w.name] = IconPainter.WeaponSilhouette(w.name, model);
                    count++;
                }

                var sway = holder.GetComponent<WeaponSway>() ?? holder.gameObject.AddComponent<WeaponSway>();
                Phase6GameLoopBuilder.Set(sway, ("controller", holder.GetComponent<WeaponController>()),
                    ("input", player.GetComponent<PlayerInputHandler>()), ("motor", player.GetComponent<PlayerMotor>()));

                Transform oldLight = cam.Find("ViewModelLight");
                if (oldLight != null) Object.DestroyImmediate(oldLight.gameObject);
                var light = new GameObject("ViewModelLight").AddComponent<Light>();
                light.transform.SetParent(cam, false);
                light.transform.localPosition = new Vector3(-0.1f, 0.4f, -0.12f);
                light.type = LightType.Point;
                light.color = new Color(1f, 0.88f, 0.72f);
                light.intensity = 1.9f;
                light.range = 1.8f;
                light.shadows = LightShadows.None;
                // Lights only what is in the hands, so the gun can be read without brightening the room.
                light.GetUniversalAdditionalLightData().renderingLayers = WeaponArt.ViewLayer;

                Transform hud = player.transform.Find("HUD");
                if (hud != null)
                {
                    RestyleVitals(hud);
                    RestyleAmmo(hud);
                    BuildWeaponMenu(hud, holder.GetComponent<WeaponController>(), icons);
                }
                PrefabUtility.SaveAsPrefabAsset(player, Phase6GameLoopBuilder.PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(player);
            }
            return count;
        }

        // ============================================================================ HUD

        private static void RestyleVitals(Transform hud)
        {
            if (hud.Find("VitalsBack") == null)
            {
                Image back = Phase6GameLoopBuilder.UiImage("VitalsBack", hud, new Color(0f, 0f, 0f, 0.62f), false);
                back.sprite = gradient;
                RectTransform rt = back.rectTransform;
                rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.zero;
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = new Vector2(600f, 190f);
                back.transform.SetSiblingIndex(1);
            }
            Bar(hud, "HealthBar", new Vector2(104f, 92f), new Vector2(250f, 14f), "Heart", new Color(0.86f, 0.12f, 0.08f), true, 0.3f);
            Bar(hud, "FearBar", new Vector2(104f, 64f), new Vector2(250f, 8f), "Eye", new Color(0.55f, 0.32f, 0.8f), false, 0f);
            Bar(hud, "BatteryBar", new Vector2(104f, 38f), new Vector2(250f, 8f), "Battery", new Color(0.98f, 0.82f, 0.3f), true, 0.2f);

            Transform medkit = hud.Find("MedkitPanel");
            if (medkit != null)
            {
                var rt = (RectTransform)medkit;
                rt.anchorMin = rt.anchorMax = Vector2.zero;
                rt.pivot = new Vector2(0f, 0.5f);
                rt.anchoredPosition = new Vector2(104f, 126f);
                rt.sizeDelta = new Vector2(320f, 26f);
                Text count = medkit.GetComponentInChildren<Text>(true);
                if (count != null) { count.fontSize = 17; count.alignment = TextAnchor.MiddleLeft; count.fontStyle = FontStyle.Bold; }
                Icon(medkit, "Medkit", new Vector2(-24f, 0f), 24f, new Color(0.95f, 0.92f, 0.88f));
            }
            Transform stamina = hud.Find("StaminaBar");
            if (stamina != null)
            {
                Image fill = stamina.Find("Fill")?.GetComponent<Image>();
                if (fill != null) fill.color = new Color(0.82f, 0.8f, 0.74f, 0.85f);
                Image bg = stamina.Find("Background")?.GetComponent<Image>();
                if (bg != null) bg.color = new Color(1f, 1f, 1f, 0.1f);
            }
        }

        private static void Bar(Transform hud, string name, Vector2 position, Vector2 size, string icon, Color color, bool showValue, float pulse)
        {
            Transform bar = hud.Find(name);
            if (bar == null) return;
            var rt = (RectTransform)bar;
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            Transform label = bar.Find("Label");
            if (label != null) label.gameObject.SetActive(false);
            Image fill = bar.Find("Fill")?.GetComponent<Image>();
            if (fill != null) fill.color = color;
            Image bg = bar.Find("Background")?.GetComponent<Image>();
            if (bg != null) bg.color = new Color(1f, 1f, 1f, 0.09f);
            Icon(bar, icon, new Vector2(-24f, 0f), 24f, color);

            var meter = bar.GetComponent<MeterBarUI>();
            if (meter == null) return;
            Text value = null;
            if (showValue)
            {
                Transform old = bar.Find("Value");
                if (old != null) Object.DestroyImmediate(old.gameObject);
                value = Phase6GameLoopBuilder.Label("Value", bar, 18, TextAnchor.MiddleLeft, Dim);
                RectTransform vr = value.rectTransform;
                vr.anchorMin = vr.anchorMax = new Vector2(1f, 0.5f);
                vr.pivot = new Vector2(0f, 0.5f);
                vr.anchoredPosition = new Vector2(10f, 0f);
                vr.sizeDelta = new Vector2(60f, 24f);
                value.fontStyle = FontStyle.Bold;
                value.text = "100";
            }
            Phase6GameLoopBuilder.Set(meter, ("valueText", value), ("pulseBelow", pulse));
        }

        private static Image Icon(Transform parent, string icon, Vector2 position, float size, Color color)
        {
            Transform old = parent.Find("Icon");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            Image img = Phase6GameLoopBuilder.UiImage("Icon", parent, color, false);
            img.sprite = IconPainter.Get(icon);
            img.preserveAspect = true;
            RectTransform rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = position;
            rt.sizeDelta = new Vector2(size, size);
            return img;
        }

        private static void RestyleAmmo(Transform hud)
        {
            Transform panel = hud.Find("AmmoPanel");
            if (panel == null) return;
            if (hud.Find("AmmoBack") == null)
            {
                Image back = Phase6GameLoopBuilder.UiImage("AmmoBack", hud, new Color(0f, 0f, 0f, 0.62f), false);
                back.sprite = gradient;
                RectTransform br = back.rectTransform;
                br.anchorMin = br.anchorMax = br.pivot = new Vector2(1f, 0f);
                br.anchoredPosition = Vector2.zero;
                br.sizeDelta = new Vector2(760f, 260f);
                br.localScale = new Vector3(-1f, 1f, 1f); // mirror the gradient: dark at the right edge
                back.transform.SetSiblingIndex(1);
            }
            var rt = (RectTransform)panel;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 0f);
            rt.anchoredPosition = new Vector2(-46f, 30f);
            rt.sizeDelta = new Vector2(420f, 110f);

            Text name = panel.Find("WeaponName")?.GetComponent<Text>();
            if (name != null)
            {
                name.alignment = TextAnchor.LowerRight;
                name.fontSize = 18;
                name.fontStyle = FontStyle.Bold;
                name.color = Dim;
                name.rectTransform.anchorMin = new Vector2(0f, 0.66f);
                name.rectTransform.anchorMax = Vector2.one;
                name.rectTransform.offsetMin = name.rectTransform.offsetMax = Vector2.zero;
            }
            Text ammo = panel.Find("Ammo")?.GetComponent<Text>();
            if (ammo == null) return;
            ammo.alignment = TextAnchor.MiddleRight;
            ammo.fontSize = 56;
            ammo.fontStyle = FontStyle.Bold;
            ammo.rectTransform.anchorMin = Vector2.zero;
            ammo.rectTransform.anchorMax = new Vector2(1f, 0.68f);
            ammo.rectTransform.offsetMin = Vector2.zero;
            ammo.rectTransform.offsetMax = new Vector2(-96f, 0f);
            if (ammo.GetComponent<Shadow>() == null) ammo.gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.8f);

            Transform oldReserve = panel.Find("Reserve");
            if (oldReserve != null) Object.DestroyImmediate(oldReserve.gameObject);
            Text reserve = Phase6GameLoopBuilder.Label("Reserve", panel, 26, TextAnchor.MiddleLeft, Dim);
            RectTransform rr = reserve.rectTransform;
            rr.anchorMin = new Vector2(1f, 0f);
            rr.anchorMax = new Vector2(1f, 0.68f);
            rr.pivot = new Vector2(1f, 0.5f);
            rr.anchoredPosition = Vector2.zero;
            rr.sizeDelta = new Vector2(92f, 0f);

            Transform oldIcon = panel.Find("AmmoIcon");
            if (oldIcon != null) Object.DestroyImmediate(oldIcon.gameObject);
            Image icon = Phase6GameLoopBuilder.UiImage("AmmoIcon", panel, new Color(0.95f, 0.8f, 0.45f, 0.9f), false);
            icon.preserveAspect = true;
            RectTransform ir = icon.rectTransform;
            ir.anchorMin = ir.anchorMax = new Vector2(1f, 0.34f);
            ir.pivot = new Vector2(0.5f, 0.5f);
            ir.anchoredPosition = new Vector2(-196f, 0f);
            ir.sizeDelta = new Vector2(42f, 42f);

            var sprites = new Object[]
            {
                null, IconPainter.Get("AmmoPistol"), IconPainter.Get("AmmoShells"), IconPainter.Get("AmmoMagnum"),
                IconPainter.Get("AmmoSmg"), IconPainter.Get("AmmoFlare"), IconPainter.Get("AmmoRifle"),
            };
            var hudScript = panel.GetComponent<AmmoHUD>();
            Phase6GameLoopBuilder.Set(hudScript, ("reserveText", reserve), ("ammoIcon", icon));
            Phase6GameLoopBuilder.SetArray(hudScript, "ammoIcons", sprites);
        }

        private static void BuildWeaponMenu(Transform hud, WeaponController controller, Dictionary<string, Sprite> icons)
        {
            Transform oldSlots = hud.Find("WeaponSlots");
            if (oldSlots != null) Object.DestroyImmediate(oldSlots.gameObject);
            Transform oldMenu = hud.Find("WeaponMenu");
            if (oldMenu != null) Object.DestroyImmediate(oldMenu.gameObject);

            RectTransform menu = Phase6GameLoopBuilder.Rect("WeaponMenu", hud);
            menu.anchorMin = menu.anchorMax = menu.pivot = new Vector2(1f, 0f);
            menu.anchoredPosition = new Vector2(-46f, 150f);
            menu.sizeDelta = new Vector2(900f, 84f);
            var layout = menu.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.LowerRight;
            layout.spacing = 8f;
            layout.childControlWidth = layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            menu.gameObject.AddComponent<CanvasGroup>();

            var list = controller != null ? controller.GetComponentsInChildren<Weapon>(true) : new Weapon[0];
            // Slot order is the controller's list order.
            var so = new SerializedObject(controller);
            SerializedProperty prop = so.FindProperty("weapons");
            int n = prop != null ? prop.arraySize : list.Length;
            var cards = new Object[n];
            var bgs = new Object[n];
            var iconImgs = new Object[n];
            var accents = new Object[n];
            var keys = new Object[n];
            var ammoTexts = new Object[n];
            menu.sizeDelta = new Vector2(Mathf.Max(900f, n * 120f), 84f); // wide enough for every slot
            for (int i = 0; i < n; i++)
            {
                var weapon = prop != null ? prop.GetArrayElementAtIndex(i).objectReferenceValue as Weapon : list[i];
                RectTransform card = Phase6GameLoopBuilder.Rect("Slot" + (i + 1), menu);
                card.sizeDelta = new Vector2(112f, 70f);
                RectTransform body = Phase6GameLoopBuilder.Rect("Body", card);
                Phase6GameLoopBuilder.Stretch(body);
                Image bg = Phase6GameLoopBuilder.UiImage("Background", body, new Color(0.03f, 0.03f, 0.03f, 0.6f), false);
                Phase6GameLoopBuilder.Stretch(bg.rectTransform);
                var outline = bg.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(1f, 1f, 1f, 0.07f);
                Image accent = Phase6GameLoopBuilder.UiImage("Accent", body, Accent, false);
                accent.rectTransform.anchorMin = Vector2.zero;
                accent.rectTransform.anchorMax = new Vector2(1f, 0f);
                accent.rectTransform.pivot = new Vector2(0.5f, 0f);
                accent.rectTransform.sizeDelta = new Vector2(0f, 3f);
                accent.rectTransform.anchoredPosition = Vector2.zero;
                Image icon = Phase6GameLoopBuilder.UiImage("Icon", body, Dim, false);
                icon.preserveAspect = true;
                icon.sprite = weapon != null && icons.TryGetValue(weapon.name, out Sprite s) ? s : IconPainter.Get("Weapon");
                icon.rectTransform.anchorMin = Vector2.zero;
                icon.rectTransform.anchorMax = Vector2.one;
                icon.rectTransform.offsetMin = new Vector2(8f, 18f);
                icon.rectTransform.offsetMax = new Vector2(-6f, -8f);
                Text key = Phase6GameLoopBuilder.Label("Key", body, 15, TextAnchor.UpperLeft, Dim);
                key.fontStyle = FontStyle.Bold;
                key.text = (i + 1).ToString();
                key.rectTransform.anchorMin = Vector2.zero;
                key.rectTransform.anchorMax = Vector2.one;
                key.rectTransform.offsetMin = new Vector2(6f, 0f);
                key.rectTransform.offsetMax = new Vector2(0f, -3f);
                Text ammo = Phase6GameLoopBuilder.Label("Ammo", body, 13, TextAnchor.LowerRight, Dim);
                ammo.rectTransform.anchorMin = Vector2.zero;
                ammo.rectTransform.anchorMax = Vector2.one;
                ammo.rectTransform.offsetMin = new Vector2(0f, 4f);
                ammo.rectTransform.offsetMax = new Vector2(-6f, 0f);
                cards[i] = card; bgs[i] = bg; iconImgs[i] = icon; accents[i] = accent; keys[i] = key; ammoTexts[i] = ammo;
            }
            var hudScript = menu.gameObject.AddComponent<WeaponMenuHUD>();
            Phase6GameLoopBuilder.Set(hudScript, ("weapons", controller));
            Phase6GameLoopBuilder.SetArray(hudScript, "cards", cards);
            Phase6GameLoopBuilder.SetArray(hudScript, "backgrounds", bgs);
            Phase6GameLoopBuilder.SetArray(hudScript, "icons", iconImgs);
            Phase6GameLoopBuilder.SetArray(hudScript, "accents", accents);
            Phase6GameLoopBuilder.SetArray(hudScript, "keys", keys);
            Phase6GameLoopBuilder.SetArray(hudScript, "ammoTexts", ammoTexts);
            Phase6GameLoopBuilder.SetLayerRecursively(menu.gameObject, hud.gameObject.layer);
        }

        // ============================================================================ pickups

        private static int RestylePickupPrefabs()
        {
            int count = 0;
            var jobs = new (string path, string label, string icon, Color color, System.Action<Transform> model)[]
            {
                (PickupDir + "/Ammo_Pistol.prefab", "PISTOL AMMO", "AmmoPistol", new Color(1f, 0.85f, 0.45f), AmmoPistol),
                (PickupDir + "/Ammo_Shells.prefab", "SHOTGUN SHELLS", "AmmoShells", new Color(1f, 0.55f, 0.4f), AmmoShells),
                (PickupDir + "/Ammo_Magnum.prefab", "MAGNUM ROUNDS", "AmmoMagnum", new Color(0.6f, 0.75f, 1f), AmmoMagnum),
                (PickupDir + "/Ammo_Rifle.prefab", "RIFLE MAGAZINE", "AmmoRifle", new Color(1f, 0.85f, 0.45f), AmmoSmg),
                (PickupDir + "/Ammo_Smg.prefab", "SMG MAGAZINE", "AmmoSmg", new Color(0.7f, 1f, 0.55f), AmmoSmg),
                (PickupDir + "/Ammo_Flares.prefab", "FLARES", "AmmoFlare", new Color(1f, 0.6f, 0.3f), AmmoFlares),
                ("Assets/_Project/Prefabs/BatteryPickup.prefab", "BATTERY", "Battery", new Color(1f, 0.9f, 0.35f), BatteryModel),
                (PickupDir + "/Medkit.prefab", "MEDKIT", "Medkit", new Color(1f, 0.4f, 0.35f), MedkitModel),
            };
            foreach (var job in jobs)
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>(job.path) == null) { Debug.LogWarning("[Phase 15] Missing " + job.path); continue; }
                GameObject root = PrefabUtility.LoadPrefabContents(job.path);
                try
                {
                    var rootRenderer = root.GetComponent<MeshRenderer>();
                    if (rootRenderer != null) rootRenderer.enabled = false;
                    foreach (Transform child in root.transform.Cast<Transform>().ToArray())
                        if (child.GetComponent<Light>() == null) Object.DestroyImmediate(child.gameObject);
                    Transform visual = Unscaled("Visual", root.transform, Vector3.zero);
                    job.model(visual);
                    var amount = root.GetComponent<HorrorGame.Weapons.AmmoPickup>() != null
                        ? new SerializedObject(root.GetComponent<HorrorGame.Weapons.AmmoPickup>()).FindProperty("amount")?.intValue ?? 0 : 0;
                    string text = amount > 0 ? job.label + "  x" + amount : job.label;
                    AddLabel(root.transform, text, job.icon, job.color, 0.32f, visual);
                    PrefabUtility.SaveAsPrefabAsset(root, job.path);
                    count++;
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
            return count;
        }

        /// <summary>Labels for the one-off items placed in the levels: fuses, keys, cards, notes, weapons.</summary>
        private static int TagSceneItems()
        {
            int count = 0;
            foreach (ItemPickup p in Object.FindObjectsByType<ItemPickup>(FindObjectsInactive.Include))
            {
                var item = new SerializedObject(p).FindProperty("item").objectReferenceValue as ItemData;
                string name = item != null ? item.displayName : "Item";
                string lower = name.ToLowerInvariant();
                string icon = lower.Contains("fuse") ? "Fuse" : lower.Contains("card") ? "Keycard" : lower.Contains("key") ? "Key" : "Key";
                Color color = lower.Contains("fuse") ? new Color(0.45f, 0.8f, 1f) : new Color(0.55f, 1f, 0.6f);
                AddLabel(p.transform, name.ToUpperInvariant(), icon, color, 0.3f, null);
                count++;
            }
            foreach (NotePickup p in Object.FindObjectsByType<NotePickup>(FindObjectsInactive.Include))
            {
                AddLabel(p.transform, "NOTE", "Note", new Color(0.9f, 0.86f, 0.72f), 0.22f, null);
                count++;
            }
            foreach (WeaponPickup p in Object.FindObjectsByType<WeaponPickup>(FindObjectsInactive.Include))
            {
                var data = new SerializedObject(p).FindProperty("weapon").objectReferenceValue as WeaponData;
                AddLabel(p.transform, (data != null ? data.displayName : "Weapon").ToUpperInvariant(), "Weapon", new Color(1f, 0.62f, 0.3f), 0.35f, null);
                count++;
            }
            return count;
        }

        /// <summary>For notes that later phases lay out.</summary>
        internal static void LabelNote(Transform note)
        {
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            AddLabel(note, "NOTE", "Note", new Color(0.9f, 0.86f, 0.72f), 0.22f, null);
        }

        /// <summary>A world-space icon + name tag above a pickup, fading in when you are close.</summary>
        private static void AddLabel(Transform root, string text, string icon, Color color, float height, Transform spin)
        {
            Transform old = root.Find("Label");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            Transform holder = Unscaled("Label", root, new Vector3(0f, height * 0.8f, 0f));
            var canvasGo = new GameObject("Tag", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            canvasGo.transform.SetParent(holder, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)canvasGo.transform;
            rt.sizeDelta = new Vector2(360f, 40f);
            rt.localScale = Vector3.one * 0.00135f;
            var group = canvasGo.GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = group.blocksRaycasts = false;

            // Small and pale, no box and no picture: only a hint of the item's own colour.
            Color pale = Color.Lerp(new Color(0.8f, 0.79f, 0.74f), color, 0.22f);
            pale.a = 0.72f;
            Text label = Phase6GameLoopBuilder.Label("Text", canvasGo.transform, 28, TextAnchor.MiddleCenter, pale);
            label.font = font;
            label.text = text.Length > 1 ? text[0] + text.Substring(1).ToLowerInvariant() : text;
            Phase6GameLoopBuilder.Stretch(label.rectTransform);
            label.gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.6f);

            var tag = holder.gameObject.AddComponent<PickupLabel>();
            Phase6GameLoopBuilder.Set(tag, ("group", group), ("spinTarget", spin));
            foreach (Transform t in holder.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 0;
        }

        /// <summary>A child whose children are in metres no matter how the root is scaled.</summary>
        private static Transform Unscaled(string name, Transform root, Vector3 worldOffset)
        {
            var t = new GameObject(name).transform;
            t.SetParent(root, false);
            Vector3 s = root.lossyScale;
            t.localScale = new Vector3(1f / Mathf.Max(s.x, 1e-4f), 1f / Mathf.Max(s.y, 1e-4f), 1f / Mathf.Max(s.z, 1e-4f));
            t.position = root.position + worldOffset;
            t.rotation = Quaternion.Euler(0f, root.eulerAngles.y, 0f);
            return t;
        }

        // ------------------------------------------------------------------ pickup models

        private static void AmmoPistol(Transform v)
        {
            Box(v, new Vector3(0f, 0.032f, 0f), new Vector3(0.12f, 0.064f, 0.08f), Mat("PK_Card_Yellow", new Color(0.78f, 0.62f, 0.18f), 0f, 0.35f));
            Box(v, new Vector3(0f, 0.032f, 0f), new Vector3(0.122f, 0.02f, 0.082f), Mat("PK_Card_Dark", new Color(0.1f, 0.1f, 0.1f), 0f, 0.3f));
            for (int i = 0; i < 3; i++) Bullet(v, new Vector3(-0.03f + i * 0.03f, 0.064f, 0f), 0.011f, 0.03f);
        }

        private static void AmmoShells(Transform v)
        {
            Box(v, new Vector3(0f, 0.03f, 0f), new Vector3(0.14f, 0.06f, 0.095f), Mat("PK_Card_Red", new Color(0.55f, 0.07f, 0.05f), 0f, 0.35f));
            Box(v, new Vector3(0f, 0.04f, 0f), new Vector3(0.142f, 0.012f, 0.097f), Mat("PK_Card_White", new Color(0.85f, 0.83f, 0.78f), 0f, 0.35f));
            for (int i = 0; i < 3; i++)
            {
                Vector3 p = new Vector3(-0.04f + i * 0.04f, 0.06f, 0.01f);
                Cyl(v, p + new Vector3(0f, 0.03f, 0f), new Vector3(0.022f, 0.026f, 0.022f), Mat("PK_ShellRed", new Color(0.65f, 0.08f, 0.06f), 0f, 0.6f));
                Cyl(v, p + new Vector3(0f, 0.006f, 0f), new Vector3(0.024f, 0.006f, 0.024f), Brass());
            }
        }

        private static void AmmoMagnum(Transform v)
        {
            Box(v, new Vector3(0f, 0.025f, 0f), new Vector3(0.1f, 0.05f, 0.07f), Mat("PK_Card_Blue", new Color(0.12f, 0.2f, 0.45f), 0f, 0.4f));
            Box(v, new Vector3(0f, 0.051f, 0f), new Vector3(0.09f, 0.002f, 0.04f), Mat("PK_Card_White", new Color(0.85f, 0.83f, 0.78f), 0f, 0.35f));
            for (int i = 0; i < 2; i++) Bullet(v, new Vector3(-0.018f + i * 0.036f, 0.05f, 0f), 0.013f, 0.042f);
        }

        private static void AmmoSmg(Transform v)
        {
            Material mag = Mat("PK_Mag", new Color(0.12f, 0.13f, 0.14f), 0.8f, 0.55f);
            for (int i = 0; i < 2; i++)
            {
                Transform m = new GameObject("Mag").transform;
                m.SetParent(v, false);
                Box(m, new Vector3(0f, 0f, 0f), new Vector3(0.14f, 0.032f, 0.022f), mag);
                Box(m, new Vector3(0.05f, 0f, 0f), new Vector3(0.025f, 0.034f, 0.024f), Mat("PK_Tape_Green", new Color(0.25f, 0.45f, 0.15f), 0f, 0.3f));
                m.localRotation = Quaternion.Euler(90f, i * 15f, 0f);
                m.localPosition = new Vector3(-0.02f + i * 0.04f, 0.012f + i * 0.024f, 0f);
            }
        }

        private static void AmmoFlares(Transform v)
        {
            for (int i = 0; i < 2; i++)
            {
                Transform f = new GameObject("Flare").transform;
                f.SetParent(v, false);
                f.localPosition = new Vector3(0f, 0.022f, -0.025f + i * 0.05f);
                f.localRotation = Quaternion.Euler(0f, 0f, 90f);
                Cyl(f, Vector3.zero, new Vector3(0.042f, 0.075f, 0.042f), Mat("PK_FlareOrange", new Color(0.95f, 0.38f, 0.05f), 0f, 0.5f));
                Cyl(f, new Vector3(0f, 0.08f, 0f), new Vector3(0.044f, 0.012f, 0.044f), Mat("PK_FlareCap", new Color(0.55f, 0.05f, 0.04f), 0f, 0.5f));
                Cyl(f, new Vector3(0f, -0.02f, 0f), new Vector3(0.0425f, 0.015f, 0.0425f), Mat("PK_Card_White", new Color(0.85f, 0.83f, 0.78f), 0f, 0.35f));
            }
        }

        private static void BatteryModel(Transform v)
        {
            for (int i = 0; i < 2; i++)
            {
                Vector3 p = new Vector3(-0.022f + i * 0.044f, 0f, 0f);
                Cyl(v, p + new Vector3(0f, 0.045f, 0f), new Vector3(0.036f, 0.045f, 0.036f), Mat("PK_BatteryBody", new Color(0.06f, 0.06f, 0.06f), 0.2f, 0.55f));
                Cyl(v, p + new Vector3(0f, 0.065f, 0f), new Vector3(0.0365f, 0.022f, 0.0365f), Mat("PK_BatteryGold", new Color(0.9f, 0.68f, 0.12f), 0.6f, 0.6f));
                Cyl(v, p + new Vector3(0f, 0.093f, 0f), new Vector3(0.013f, 0.004f, 0.013f), Steel());
            }
        }

        private static void MedkitModel(Transform v)
        {
            Material white = Mat("PK_MedWhite", new Color(0.88f, 0.88f, 0.85f), 0f, 0.5f);
            Material red = Mat("PK_MedRed", new Color(0.75f, 0.06f, 0.05f), 0f, 0.45f);
            Box(v, new Vector3(0f, 0.05f, 0f), new Vector3(0.22f, 0.1f, 0.15f), white);
            Box(v, new Vector3(0f, 0.1f, 0f), new Vector3(0.226f, 0.006f, 0.156f), Mat("PK_MedTrim", new Color(0.3f, 0.3f, 0.3f), 0f, 0.4f));
            Box(v, new Vector3(0f, 0.104f, 0f), new Vector3(0.09f, 0.003f, 0.028f), red);
            Box(v, new Vector3(0f, 0.104f, 0f), new Vector3(0.028f, 0.003f, 0.09f), red);
            Box(v, new Vector3(0f, 0.05f, 0.0755f), new Vector3(0.06f, 0.02f, 0.002f), red);
            Box(v, new Vector3(0f, 0.05f, 0.0755f), new Vector3(0.02f, 0.06f, 0.002f), red);
            Box(v, new Vector3(0f, 0.125f, 0f), new Vector3(0.08f, 0.012f, 0.014f), Mat("PK_Card_Dark", new Color(0.1f, 0.1f, 0.1f), 0f, 0.3f));
        }

        private static void Bullet(Transform v, Vector3 at, float diameter, float length)
        {
            Cyl(v, at + new Vector3(0f, length * 0.32f, 0f), new Vector3(diameter, length * 0.32f, diameter), Brass());
            Cyl(v, at + new Vector3(0f, length * 0.72f, 0f), new Vector3(diameter * 0.9f, length * 0.1f, diameter * 0.9f), Mat("PK_Copper", new Color(0.72f, 0.38f, 0.2f), 1f, 0.65f));
            Make(PrimitiveType.Sphere, v, at + new Vector3(0f, length * 0.82f, 0f), new Vector3(diameter * 0.9f, length * 0.3f, diameter * 0.9f),
                Mat("PK_Copper", new Color(0.72f, 0.38f, 0.2f), 1f, 0.65f));
        }

        private static Material Brass() => Mat("PK_Brass", new Color(0.82f, 0.62f, 0.25f), 1f, 0.7f);
        private static Material Steel() => Mat("PK_Steel", new Color(0.6f, 0.6f, 0.62f), 1f, 0.6f);

        private static void Box(Transform p, Vector3 pos, Vector3 size, Material m) => Make(PrimitiveType.Cube, p, pos, size, m);
        private static void Cyl(Transform p, Vector3 pos, Vector3 scale, Material m) => Make(PrimitiveType.Cylinder, p, pos, scale, m);

        private static GameObject Make(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material m)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = ShadowCastingMode.On;
            return go;
        }

        private static Material Mat(string name, Color color, float metallic, float smoothness)
        {
            if (mats.TryGetValue(name, out Material cached)) return cached;
            const string dir = "Assets/_Project/Materials/Pickups";
            if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/_Project/Materials", "Pickups");
            string path = $"{dir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
            mats[name] = mat;
            return mat;
        }
    }
}
