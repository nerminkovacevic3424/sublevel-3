using System.IO;
using System.Linq;
using HorrorGame.Combat;
using HorrorGame.Player;
using HorrorGame.Pooling;
using HorrorGame.Surfaces;
using HorrorGame.UI;
using HorrorGame.Weapons;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// One-click setup for Phase 2: menu Horror > Build Phase 2 Weapons
    /// (also under Assets > Horror and Tools > Horror).
    /// Needs the Phase 1 scene and Player prefab. Adds to the Player prefab: ammo inventory,
    /// pistol, shotgun and pipe with view models and muzzle flashes, the weapon controller,
    /// ammo HUD and aim dot. Creates weapon stats, impact particles, bullet-hole and blood
    /// decals (with generated textures) and the impact library. Adds ammo pickups, shooting
    /// dummies, a metal target and physics crates to the test scene.
    /// Safe to re-run: weapon stats and libraries you've tweaked are kept.
    /// Audio: drop clips into Assets/_Project/Audio/Weapons/Pistol|Shotgun|Pipe named
    /// fire*, dry*, reloadstart*, insert*, reloadend*, equip*, hitflesh*, hitworld*, then re-run.
    /// </summary>
    public static class Phase2WeaponBuilder
    {
        private const string Root = "Assets/_Project";
        private const string SettingsDir = Root + "/Settings";
        private const string WeaponsDir = SettingsDir + "/Weapons";
        private const string PrefabsDir = Root + "/Prefabs";
        private const string EffectsDir = PrefabsDir + "/Effects";
        private const string PickupsDir = PrefabsDir + "/Pickups";
        private const string TexturesDir = Root + "/Textures";
        private const string MaterialsDir = Root + "/Materials";
        private const string WeaponAudioDir = Root + "/Audio/Weapons";
        private const string ScenePath = Root + "/Scenes/Phase1_Test.unity";
        private const string PlayerPrefabPath = PrefabsDir + "/Player.prefab";

        [MenuItem("Horror/Build Phase 2 Weapons", priority = 1)]
        [MenuItem("Tools/Horror/Build Phase 2 Weapons", priority = 1)]
        [MenuItem("Assets/Horror/Build Phase 2 Weapons", priority = 1)]
        public static void Build()
        {
            if (!File.Exists(ScenePath) || !File.Exists(PlayerPrefabPath))
            {
                EditorUtility.DisplayDialog("Phase 2 builder", "Run 'Build Phase 1 Test Scene' first.", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            // Open the scene before loading any assets (opening a scene unloads unused assets).
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            int playerLayer = LayerMask.NameToLayer("Player");
            if (playerLayer < 0)
            {
                EditorUtility.DisplayDialog("Phase 2 builder", "The 'Player' layer is missing. Run the Phase 1 builder first.", "OK");
                return;
            }
            int hitMask = ~((1 << playerLayer) | (1 << 2)); // everything except Player and Ignore Raycast

            CreateFolders();

            // --- Textures and materials -------------------------------------------
            Texture2D softDot = MakeTexture(TexturesDir + "/FX_SoftDot.png", 64, SoftDotPixels);
            Texture2D bloodTex = MakeTexture(TexturesDir + "/Decal_BloodSplat.png", 256, BloodSplatPixels);
            Texture2D holeTex = MakeTexture(TexturesDir + "/Decal_BulletHole.png", 64, BulletHolePixels);

            Material fxAdditive = ParticleMaterial("FX_Additive", softDot, additive: true);
            Material fxAlpha = ParticleMaterial("FX_Alpha", softDot, additive: false);
            Material bloodMat = DecalMaterial("Decal_Blood", bloodTex, smoothness: 0.6f);
            Material holeMat = DecalMaterial("Decal_BulletHole", holeTex, smoothness: 0.1f);
            Material gunMetal = LitMaterial("GunMetal", new Color(0.12f, 0.12f, 0.13f), 0.8f, 0.45f);
            Material rust = LitMaterial("RustyPipe", new Color(0.35f, 0.2f, 0.12f), 0.5f, 0.25f);
            Material dummyMat = LitMaterial("Dummy", new Color(0.45f, 0.38f, 0.33f), 0f, 0.2f);
            Material plateMat = LitMaterial("SteelPlate", new Color(0.3f, 0.32f, 0.34f), 0.9f, 0.5f);
            Material crateMat = LitMaterial("Crate", new Color(0.35f, 0.27f, 0.18f), 0f, 0.15f);
            Material pistolAmmoMat = LitMaterial("AmmoBox_Pistol", new Color(0.55f, 0.5f, 0.2f), 0.2f, 0.4f);
            Material shellsMat = LitMaterial("AmmoBox_Shells", new Color(0.55f, 0.12f, 0.1f), 0.1f, 0.3f);

            // --- Pooled effects ---------------------------------------------------
            PooledEffect dust = EffectPrefab("Impact_Concrete", fxAlpha, 1.5f, 20, 14,
                new Vector2(0.4f, 1.2f), new Vector2(0.3f, 1.6f), new Vector2(0.03f, 0.12f),
                new Color(0.45f, 0.43f, 0.4f, 0.7f), new Color(0.3f, 0.29f, 0.27f, 0.5f), 0.3f, 35f, stretch: false);
            PooledEffect sparks = EffectPrefab("Impact_Metal", fxAdditive, 1f, 20, 16,
                new Vector2(0.15f, 0.5f), new Vector2(2f, 6f), new Vector2(0.01f, 0.03f),
                new Color(1f, 0.8f, 0.4f), new Color(1f, 0.5f, 0.1f), 1.2f, 50f, stretch: true);
            PooledEffect splash = EffectPrefab("Impact_Water", fxAlpha, 1.2f, 20, 20,
                new Vector2(0.3f, 0.8f), new Vector2(1f, 3f), new Vector2(0.03f, 0.08f),
                new Color(0.55f, 0.6f, 0.6f, 0.6f), new Color(0.35f, 0.4f, 0.4f, 0.4f), 1.5f, 25f, stretch: false);
            PooledEffect flesh = EffectPrefab("Impact_Flesh", fxAlpha, 1.2f, 20, 18,
                new Vector2(0.3f, 0.9f), new Vector2(0.8f, 3f), new Vector2(0.03f, 0.09f),
                new Color(0.35f, 0.02f, 0.02f, 0.9f), new Color(0.18f, 0.01f, 0.01f, 0.9f), 1.4f, 30f, stretch: false);
            PooledEffect holeDecal = DecalPrefab("Decal_BulletHole", holeMat, 120f, 60);
            PooledEffect bloodDecal = DecalPrefab("Decal_Blood", bloodMat, 180f, 40);

            var footstepLibrary = AssetDatabase.LoadAssetAtPath<FootstepLibrary>(SettingsDir + "/FootstepLibrary.asset");
            var impacts = LoadOrCreate<ImpactEffectLibrary>(SettingsDir + "/ImpactEffectLibrary.asset");
            ConfigureImpacts(impacts, footstepLibrary, dust, sparks, splash, flesh, holeDecal, bloodDecal);

            // --- Weapon stats ------------------------------------------------------
            WeaponData pistol = WeaponAsset("Pistol", InitPistol);
            WeaponData shotgun = WeaponAsset("Shotgun", InitShotgun);
            WeaponData pipe = WeaponAsset("Pipe", InitPipe);
            AssignWeaponAudio(pistol, WeaponAudioDir + "/Pistol");
            AssignWeaponAudio(shotgun, WeaponAudioDir + "/Shotgun");
            AssignWeaponAudio(pipe, WeaponAudioDir + "/Pipe");

            // --- Player prefab and scene -------------------------------------------
            BuildPlayerWeapons(pistol, shotgun, pipe, impacts, gunMetal, rust, fxAdditive, hitMask, playerLayer);

            GameObject pistolAmmo = AmmoPickupPrefab("Ammo_Pistol", AmmoType.Pistol, 8, new Vector3(0.12f, 0.06f, 0.08f), pistolAmmoMat, new Color(1f, 0.9f, 0.5f));
            GameObject shellsAmmo = AmmoPickupPrefab("Ammo_Shells", AmmoType.Shells, 4, new Vector3(0.1f, 0.06f, 0.1f), shellsMat, new Color(1f, 0.5f, 0.4f));
            BuildSceneContent(dummyMat, plateMat, crateMat, pistolAmmo, shellsAmmo);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log("[Phase 2] Weapons built. Press Play: 1 pistol, 2 shotgun, 3 pipe, R reload, right mouse aim.");
            EditorUtility.DisplayDialog("Phase 2 builder",
                "Done! Press Play.\n\n1 = pistol, 2 = shotgun, 3 = pipe, mouse wheel to switch.\n" +
                "Left mouse fire, right mouse aim, R reload.\n\n" +
                "Weapon sounds: drop clips into Assets/_Project/Audio/Weapons/Pistol, Shotgun, Pipe and run this again.",
                "OK");
        }

        // ============================================================================
        // Setup helpers
        // ============================================================================

        private static void CreateFolders()
        {
            foreach (string folder in new[]
                     {
                         WeaponsDir, EffectsDir, PickupsDir, TexturesDir, MaterialsDir,
                         WeaponAudioDir + "/Pistol", WeaponAudioDir + "/Shotgun", WeaponAudioDir + "/Pipe"
                     })
                EnsureFolder(folder);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        // ============================================================================
        // Weapon stats (only applied when the asset is first created)
        // ============================================================================

        private static WeaponData WeaponAsset(string name, System.Action<WeaponData> init)
        {
            string path = WeaponsDir + "/" + name + ".asset";
            var data = AssetDatabase.LoadAssetAtPath<WeaponData>(path);
            if (data != null) return data;

            data = ScriptableObject.CreateInstance<WeaponData>();
            init(data);
            AssetDatabase.CreateAsset(data, path);
            return data;
        }

        private static void InitPistol(WeaponData d)
        {
            d.displayName = "Pistol";
            d.kind = WeaponKind.Hitscan;
            d.damage = 25f; d.range = 40f; d.impactForce = 4f;
            d.damageFalloff = AnimationCurve.Linear(0f, 1f, 1f, 0.6f);
            d.fireRate = 4f; d.automatic = false; d.pelletsPerShot = 1;
            d.hipSpread = 1.2f; d.aimSpread = 0.3f; d.moveSpreadMultiplier = 1.8f;
            d.ammoType = AmmoType.Pistol; d.magazineSize = 8; d.startLoaded = 8; d.reloadTime = 1.6f;
            d.recoilUp = 2.2f; d.recoilSide = 0.6f; d.viewKickBack = 0.05f; d.viewKickRotation = 8f;
            d.equipTime = 0.35f; d.aimFov = 55f;
            d.flashIntensity = 10f; d.flashRange = 10f; d.flashDuration = 0.05f;
            d.noiseRadius = 25f;
        }

        private static void InitShotgun(WeaponData d)
        {
            d.displayName = "Shotgun";
            d.kind = WeaponKind.Hitscan;
            d.damage = 14f; d.range = 18f; d.impactForce = 3f;
            d.damageFalloff = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.4f, 0.8f), new Keyframe(1f, 0.15f));
            d.fireRate = 1.1f; d.automatic = false; d.pelletsPerShot = 8;
            d.hipSpread = 6f; d.aimSpread = 4.5f; d.moveSpreadMultiplier = 1.3f;
            d.ammoType = AmmoType.Shells; d.magazineSize = 5; d.startLoaded = 3;
            d.reloadOneAtATime = true; d.reloadTime = 0.55f; d.reloadStartDelay = 0.35f;
            d.recoilUp = 6f; d.recoilSide = 1.5f; d.viewKickBack = 0.12f; d.viewKickRotation = 16f;
            d.equipTime = 0.5f; d.aimFov = 60f;
            d.flashIntensity = 16f; d.flashRange = 12f; d.flashDuration = 0.07f;
            d.noiseRadius = 40f;
        }

        private static void InitPipe(WeaponData d)
        {
            d.displayName = "Pipe";
            d.kind = WeaponKind.Melee;
            d.damage = 35f; d.range = 1.9f; d.impactForce = 6f;
            d.damageFalloff = AnimationCurve.Constant(0f, 1f, 1f);
            d.fireRate = 1.4f; d.automatic = true; d.pelletsPerShot = 1;
            d.ammoType = AmmoType.None; d.magazineSize = 0; d.startLoaded = 0;
            d.meleeRadius = 0.35f; d.meleeHitDelay = 0.15f;
            d.recoilUp = 0.8f; d.recoilSide = 1f; d.viewKickBack = 0f; d.viewKickRotation = 0f;
            d.equipTime = 0.3f; d.aimFov = 70f;
            d.noiseRadius = 8f;
        }

        /// <summary>Fills empty audio slots from a folder, by file-name prefix.</summary>
        private static void AssignWeaponAudio(WeaponData d, string folder)
        {
            AudioClip[] clips = AssetDatabase.FindAssets("t:AudioClip", new[] { folder })
                .Select(g => AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(c => c != null).ToArray();
            if (clips.Length == 0) return;

            string Key(AudioClip c) => c.name.ToLowerInvariant().Replace("_", "").Replace("-", "").Replace(" ", "");
            AudioClip Pick(params string[] prefixes) => clips.FirstOrDefault(c => prefixes.Any(p => Key(c).StartsWith(p)));

            if (d.fireClips == null || d.fireClips.Length == 0)
                d.fireClips = clips.Where(c => Key(c).StartsWith("fire") || Key(c).StartsWith("shot") || Key(c).StartsWith("swing")).ToArray();
            if (d.dryFireClip == null) d.dryFireClip = Pick("dry", "empty");
            if (d.reloadStartClip == null) d.reloadStartClip = Pick("reloadstart", "magout");
            if (d.reloadInsertClip == null) d.reloadInsertClip = Pick("insert", "shell");
            if (d.reloadEndClip == null) d.reloadEndClip = Pick("reloadend", "magin", "rack", "pump");
            if (d.equipClip == null) d.equipClip = Pick("equip", "draw");
            if (d.meleeHitFleshClip == null) d.meleeHitFleshClip = Pick("hitflesh");
            if (d.meleeHitWorldClip == null) d.meleeHitWorldClip = Pick("hitworld", "hitwall");
            EditorUtility.SetDirty(d);
        }

        private static void ConfigureImpacts(ImpactEffectLibrary lib, FootstepLibrary rules, PooledEffect dust,
            PooledEffect sparks, PooledEffect splash, PooledEffect flesh, PooledEffect hole, PooledEffect blood)
        {
            var so = new SerializedObject(lib);
            SetIfEmpty(so, "surfaceRules", rules);
            SetIfEmpty(so, "defaultEffect", dust);
            SetIfEmpty(so, "defaultDecal", hole);
            SetIfEmpty(so, "fleshEffect", flesh);
            SetIfEmpty(so, "bloodDecal", blood);

            SerializedProperty surfaces = so.FindProperty("surfaces");
            if (surfaces.arraySize == 0)
            {
                surfaces.arraySize = 3;
                SetSurface(surfaces.GetArrayElementAtIndex(0), SurfaceType.Concrete, dust, hole);
                SetSurface(surfaces.GetArrayElementAtIndex(1), SurfaceType.Metal, sparks, hole);
                SetSurface(surfaces.GetArrayElementAtIndex(2), SurfaceType.Water, splash, null);
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetSurface(SerializedProperty entry, SurfaceType type, PooledEffect effect, PooledEffect decal)
        {
            entry.FindPropertyRelative("surface").enumValueIndex = (int)type;
            entry.FindPropertyRelative("effect").objectReferenceValue = effect;
            entry.FindPropertyRelative("decal").objectReferenceValue = decal;
        }

        private static void SetIfEmpty(SerializedObject so, string field, Object value)
        {
            SerializedProperty p = so.FindProperty(field);
            if (p != null && p.objectReferenceValue == null) p.objectReferenceValue = value;
        }

        // ============================================================================
        // Player prefab: weapons, ammo, HUD
        // ============================================================================

        private static void BuildPlayerWeapons(WeaponData pistol, WeaponData shotgun, WeaponData pipe,
            ImpactEffectLibrary impacts, Material gunMetal, Material rust, Material fx, int hitMask, int playerLayer)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                Transform cameraTf = root.transform.Find("CameraRoot/PlayerCamera");
                if (cameraTf == null) throw new System.InvalidOperationException("Player prefab has no CameraRoot/PlayerCamera.");

                Transform old = cameraTf.Find("WeaponHolder");
                if (old != null) Object.DestroyImmediate(old.gameObject);

                AmmoInventory ammo = root.GetComponent<AmmoInventory>();
                if (ammo == null) ammo = root.AddComponent<AmmoInventory>();

                var holder = new GameObject("WeaponHolder");
                holder.transform.SetParent(cameraTf, false);
                var audio = holder.AddComponent<AudioSource>();
                audio.playOnAwake = false;
                audio.spatialBlend = 0f;
                var controller = holder.AddComponent<WeaponController>();

                Weapon pistolWeapon = BuildGun(holder.transform, "Pistol", pistol, new Vector3(0.16f, -0.15f, 0.35f),
                    new Vector3(0f, 0.015f, 0.12f), fx, model =>
                    {
                        Part(model, PrimitiveType.Cube, new Vector3(0f, 0.015f, 0.02f), Vector3.zero, new Vector3(0.035f, 0.045f, 0.19f), gunMetal);
                        Part(model, PrimitiveType.Cube, new Vector3(0f, -0.012f, 0f), Vector3.zero, new Vector3(0.033f, 0.025f, 0.16f), gunMetal);
                        Part(model, PrimitiveType.Cube, new Vector3(0f, -0.06f, -0.05f), new Vector3(15f, 0f, 0f), new Vector3(0.03f, 0.09f, 0.045f), gunMetal);
                    });

                Weapon shotgunWeapon = BuildGun(holder.transform, "Shotgun", shotgun, new Vector3(0.17f, -0.17f, 0.38f),
                    new Vector3(0f, 0.02f, 0.37f), fx, model =>
                    {
                        Part(model, PrimitiveType.Cylinder, new Vector3(0f, 0.02f, 0.12f), new Vector3(90f, 0f, 0f), new Vector3(0.035f, 0.25f, 0.035f), gunMetal);
                        Part(model, PrimitiveType.Cylinder, new Vector3(0f, -0.012f, 0.1f), new Vector3(90f, 0f, 0f), new Vector3(0.03f, 0.2f, 0.03f), gunMetal);
                        Part(model, PrimitiveType.Cylinder, new Vector3(0f, -0.012f, 0.06f), new Vector3(90f, 0f, 0f), new Vector3(0.045f, 0.07f, 0.045f), rust);
                        Part(model, PrimitiveType.Cube, new Vector3(0f, 0.005f, -0.16f), Vector3.zero, new Vector3(0.05f, 0.07f, 0.16f), gunMetal);
                        Part(model, PrimitiveType.Cube, new Vector3(0f, -0.03f, -0.36f), new Vector3(-8f, 0f, 0f), new Vector3(0.045f, 0.08f, 0.25f), rust);
                    });

                Weapon pipeWeapon = BuildMelee(holder.transform, "Pipe", pipe, new Vector3(0.2f, -0.2f, 0.35f), model =>
                {
                    Part(model, PrimitiveType.Cylinder, new Vector3(0f, 0.1f, 0.1f), new Vector3(55f, 0f, 0f), new Vector3(0.035f, 0.3f, 0.035f), rust);
                    Part(model, PrimitiveType.Cylinder, new Vector3(0f, 0.27f, 0.22f), new Vector3(55f, 0f, 0f), new Vector3(0.05f, 0.03f, 0.05f), rust);
                });

                // Controller references
                SetRef(controller, "input", root.GetComponent<PlayerInputHandler>());
                SetRef(controller, "look", root.GetComponent<PlayerLook>());
                SetRef(controller, "motor", root.GetComponent<PlayerMotor>());
                SetRef(controller, "ammo", ammo);
                SetRef(controller, "playerCamera", cameraTf.GetComponent<Camera>());
                SetRef(controller, "impacts", impacts);
                SetRef(controller, "audioSource", audio);
                SetInt(controller, "hitMask", hitMask);
                var so = new SerializedObject(controller);
                SerializedProperty list = so.FindProperty("weapons");
                list.arraySize = 3;
                list.GetArrayElementAtIndex(0).objectReferenceValue = pistolWeapon;
                list.GetArrayElementAtIndex(1).objectReferenceValue = shotgunWeapon;
                list.GetArrayElementAtIndex(2).objectReferenceValue = pipeWeapon;
                so.ApplyModifiedPropertiesWithoutUndo();

                SetLayerRecursively(holder, playerLayer);
                BuildWeaponHud(root.transform.Find("HUD"), controller);

                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static Weapon BuildGun(Transform holder, string name, WeaponData data, Vector3 modelPosition,
            Vector3 muzzlePosition, Material fx, System.Action<Transform> buildModel)
        {
            var go = new GameObject(name);
            go.transform.SetParent(holder, false);
            Transform model = Child("Model", go.transform, modelPosition);
            buildModel(model);

            Transform muzzle = Child("Muzzle", model, muzzlePosition);
            var light = muzzle.gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = data.flashColor;
            light.range = data.flashRange;
            light.intensity = data.flashIntensity;
            light.shadows = LightShadows.None;
            light.enabled = false;

            var flashGo = new GameObject("MuzzleFlash");
            flashGo.transform.SetParent(muzzle, false);
            var particles = flashGo.AddComponent<ParticleSystem>();
            ConfigureBurst(particles, fx, 6, new Vector2(0.03f, 0.06f), new Vector2(0.5f, 2f), new Vector2(0.04f, 0.1f),
                new Color(1f, 0.85f, 0.5f), new Color(1f, 0.55f, 0.2f), 0f, 15f, stretch: false);
            var main = particles.main;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;

            var weapon = go.AddComponent<RangedWeapon>();
            SetRef(weapon, "data", data);
            SetRef(weapon, "model", model);
            SetRef(weapon, "muzzle", muzzle);
            SetRef(weapon, "muzzleLight", light);
            SetRef(weapon, "muzzleParticles", particles);
            return weapon;
        }

        private static Weapon BuildMelee(Transform holder, string name, WeaponData data, Vector3 modelPosition, System.Action<Transform> buildModel)
        {
            var go = new GameObject(name);
            go.transform.SetParent(holder, false);
            Transform model = Child("Model", go.transform, modelPosition);
            buildModel(model);

            var weapon = go.AddComponent<MeleeWeapon>();
            SetRef(weapon, "data", data);
            SetRef(weapon, "model", model);
            return weapon;
        }

        /// <summary>A view-model part: no collider (so it never blocks bullets) and no shadows (so it doesn't block the flashlight).</summary>
        private static void Part(Transform parent, PrimitiveType type, Vector3 position, Vector3 euler, Vector3 scale, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static void BuildWeaponHud(Transform hud, WeaponController controller)
        {
            if (hud == null) { Debug.LogWarning("[Phase 2] No HUD under Player; skipped ammo HUD."); return; }

            foreach (string n in new[] { "AmmoPanel", "Crosshair" })
            {
                Transform existing = hud.Find(n);
                if (existing != null) Object.DestroyImmediate(existing.gameObject);
            }

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Phase 1 bars: thicker, labelled, always on screen.
            StyleBar(hud.Find("BatteryBar"), "BATTERY", new Vector2(170f, 40f), new Vector2(220f, 10f), font);
            StyleBar(hud.Find("StaminaBar"), "STAMINA", new Vector2(0f, 50f), new Vector2(280f, 10f), font);

            // Ammo panel, bottom-right
            var panel = new GameObject("AmmoPanel", typeof(RectTransform), typeof(CanvasGroup));
            panel.layer = hud.gameObject.layer;
            var rt = (RectTransform)panel.transform;
            rt.SetParent(hud, false);
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 0f);
            rt.anchoredPosition = new Vector2(-60f, 40f);
            rt.sizeDelta = new Vector2(360f, 90f);

            Text nameText = HudText(panel.transform, "WeaponName", font, 20, new Vector2(0f, 0.6f), Vector2.one, new Color(0.7f, 0.7f, 0.65f));
            Text ammoText = HudText(panel.transform, "Ammo", font, 36, Vector2.zero, new Vector2(1f, 0.65f), new Color(0.85f, 0.85f, 0.8f));

            var ammoHud = panel.AddComponent<AmmoHUD>();
            SetRef(ammoHud, "weapons", controller);
            SetRef(ammoHud, "weaponNameText", nameText);
            SetRef(ammoHud, "ammoText", ammoText);

            // Aim dot, centre (only visible while aiming)
            var crosshair = new GameObject("Crosshair", typeof(RectTransform), typeof(CanvasGroup));
            crosshair.layer = hud.gameObject.layer;
            var crt = (RectTransform)crosshair.transform;
            crt.SetParent(hud, false);
            crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 0.5f);
            crt.sizeDelta = new Vector2(4f, 4f);
            crt.anchoredPosition = Vector2.zero;

            var dot = new GameObject("Dot", typeof(RectTransform), typeof(Image));
            dot.layer = hud.gameObject.layer;
            var drt = (RectTransform)dot.transform;
            drt.SetParent(crt, false);
            drt.anchorMin = Vector2.zero;
            drt.anchorMax = Vector2.one;
            drt.offsetMin = drt.offsetMax = Vector2.zero;
            var dotImage = dot.GetComponent<Image>();
            dotImage.color = new Color(1f, 1f, 1f, 0.8f);
            dotImage.raycastTarget = false;

            var crosshairUi = crosshair.AddComponent<CrosshairUI>();
            SetRef(crosshairUi, "weapons", controller);
        }

        private static void StyleBar(Transform bar, string label, Vector2 position, Vector2 size, Font font)
        {
            if (bar == null) return;
            var rt = (RectTransform)bar;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;

            var meter = bar.GetComponent<MeterBarUI>();
            if (meter != null)
            {
                var so = new SerializedObject(meter);
                SerializedProperty hide = so.FindProperty("hideWhenFull");
                if (hide != null) hide.boolValue = false;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            var group = bar.GetComponent<CanvasGroup>();
            if (group != null) group.alpha = 1f;

            Transform old = bar.Find("Label");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var go = new GameObject("Label", typeof(RectTransform), typeof(Text));
            go.layer = bar.gameObject.layer;
            var lrt = (RectTransform)go.transform;
            lrt.SetParent(bar, false);
            lrt.anchorMin = new Vector2(0f, 1f);
            lrt.anchorMax = new Vector2(1f, 1f);
            lrt.pivot = new Vector2(0.5f, 0f);
            lrt.anchoredPosition = new Vector2(0f, 4f);
            lrt.sizeDelta = new Vector2(0f, 20f);
            var text = go.GetComponent<Text>();
            text.font = font;
            text.fontSize = 14;
            text.alignment = TextAnchor.LowerLeft;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.color = new Color(0.7f, 0.7f, 0.65f, 0.9f);
            text.raycastTarget = false;
            text.text = label;
        }

        private static Text HudText(Transform parent, string name, Font font, int size, Vector2 anchorMin, Vector2 anchorMax, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.layer = parent.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var text = go.GetComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.alignment = TextAnchor.LowerRight;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.color = color;
            text.raycastTarget = false;
            text.text = string.Empty;
            return text;
        }

        // ============================================================================
        // Scene content: targets, crates, ammo
        // ============================================================================

        private static void BuildSceneContent(Material dummyMat, Material plateMat, Material crateMat, GameObject pistolAmmo, GameObject shellsAmmo)
        {
            GameObject existing = GameObject.Find("Phase2_Content");
            if (existing != null) Object.DestroyImmediate(existing);
            Transform root = new GameObject("Phase2_Content").transform;

            // Flesh dummies (blood) and a steel plate (sparks, no blood).
            Target(root, "Dummy_A", PrimitiveType.Capsule, new Vector3(0.6f, 0.9f, 9f), new Vector3(0.6f, 0.9f, 0.6f), dummyMat, bleeds: true);
            Target(root, "Dummy_B", PrimitiveType.Capsule, new Vector3(-0.6f, 0.9f, 20.5f), new Vector3(0.6f, 0.9f, 0.6f), dummyMat, bleeds: true);
            Target(root, "SteelPlate", PrimitiveType.Cube, new Vector3(0.7f, 0.9f, 14.5f), new Vector3(0.6f, 0.9f, 0.08f), plateMat, bleeds: false);

            // Physics crates to knock around.
            Crate(root, new Vector3(-0.9f, 0.25f, 6f), crateMat);
            Crate(root, new Vector3(-0.9f, 0.75f, 6f), crateMat);
            Crate(root, new Vector3(-0.85f, 0.25f, 6.55f), crateMat);

            // Scarce ammo.
            Place(pistolAmmo, root, new Vector3(-0.9f, 0.05f, 11.5f));
            Place(shellsAmmo, root, new Vector3(0.9f, 0.05f, 17.5f));
            Place(pistolAmmo, root, new Vector3(-0.75f, 1.55f, 31.2f));
        }

        private static void Target(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 scale, Material material, bool bleeds)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            var body = go.AddComponent<Rigidbody>();
            body.mass = 60f;
            body.isKinematic = true;
            var target = go.AddComponent<TestTarget>();
            var so = new SerializedObject(target);
            so.FindProperty("bleeds").boolValue = bleeds;
            so.FindProperty("maxHealth").floatValue = bleeds ? 60f : 200f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Crate(Transform parent, Vector3 position, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Crate";
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = Vector3.one * 0.5f;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            go.AddComponent<Rigidbody>().mass = 8f;
        }

        private static void Place(GameObject prefab, Transform parent, Vector3 position)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.transform.position = position;
        }

        private static GameObject AmmoPickupPrefab(string name, AmmoType type, int amount, Vector3 size, Material material, Color glowColor)
        {
            string path = PickupsDir + "/" + name + ".prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;

            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            var box = go.GetComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(0.5f / size.x, 0.5f / size.y, 0.5f / size.z); // ~0.5 m pickup zone

            var pickup = go.AddComponent<AmmoPickup>();
            var so = new SerializedObject(pickup);
            so.FindProperty("ammoType").enumValueIndex = (int)type;
            so.FindProperty("amount").intValue = amount;
            so.ApplyModifiedPropertiesWithoutUndo();

            var glow = new GameObject("Glow");
            glow.transform.SetParent(go.transform, false);
            var light = glow.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = glowColor;
            light.intensity = 0.5f;
            light.range = 0.8f;
            light.shadows = LightShadows.None;

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        // ============================================================================
        // Effects
        // ============================================================================

        private static PooledEffect EffectPrefab(string name, Material material, float lifetime, int maxActive, int count,
            Vector2 particleLifetime, Vector2 speed, Vector2 size, Color colorA, Color colorB, float gravity, float coneAngle, bool stretch)
        {
            string path = EffectsDir + "/" + name + ".prefab";
            var existing = AssetDatabase.LoadAssetAtPath<PooledEffect>(path);
            if (existing != null) return existing;

            var go = new GameObject(name);
            var particles = go.AddComponent<ParticleSystem>();
            ConfigureBurst(particles, material, count, particleLifetime, speed, size, colorA, colorB, gravity, coneAngle, stretch);
            AddPooledEffect(go, lifetime, maxActive);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab.GetComponent<PooledEffect>();
        }

        private static PooledEffect DecalPrefab(string name, Material material, float lifetime, int maxActive)
        {
            string path = EffectsDir + "/" + name + ".prefab";
            var existing = AssetDatabase.LoadAssetAtPath<PooledEffect>(path);
            if (existing != null) return existing;

            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            AddPooledEffect(go, lifetime, maxActive);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab.GetComponent<PooledEffect>();
        }

        private static void AddPooledEffect(GameObject go, float lifetime, int maxActive)
        {
            var effect = go.AddComponent<PooledEffect>();
            var so = new SerializedObject(effect);
            so.FindProperty("lifetime").floatValue = lifetime;
            so.FindProperty("maxActive").intValue = maxActive;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>A one-shot burst: cone emission, shrinking and fading particles.</summary>
        private static void ConfigureBurst(ParticleSystem ps, Material material, int count, Vector2 lifetime, Vector2 speed,
            Vector2 size, Color colorA, Color colorB, float gravity, float coneAngle, bool stretch)
        {
            var main = ps.main;
            main.duration = 0.5f;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime.x, lifetime.y);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
            main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            main.startColor = new ParticleSystem.MinMaxGradient(colorA, colorB);
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = Mathf.Max(count * 2, 20);

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = coneAngle;
            shape.radius = 0.02f;

            var sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));

            var colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            colorOverLifetime.color = fade;

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = stretch ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
            if (stretch) renderer.velocityScale = 0.04f;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        // ============================================================================
        // Materials and generated textures
        // ============================================================================

        private static Material LitMaterial(string name, Color color, float metallic, float smoothness)
        {
            string path = MaterialsDir + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;

            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        /// <summary>Lit, alpha-clipped material: decals stay dark until your light hits them.</summary>
        private static Material DecalMaterial(string name, Texture2D texture, float smoothness)
        {
            string path = MaterialsDir + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;

            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_AlphaClip", 1f);
            material.SetFloat("_Cutoff", 0.3f);
            material.EnableKeyword("_ALPHATEST_ON");
            material.renderQueue = (int)RenderQueue.AlphaTest;
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static Material ParticleMaterial(string name, Texture2D texture, bool additive)
        {
            string path = MaterialsDir + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;

            material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Surface", 1f);                 // transparent
            material.SetFloat("_Blend", additive ? 2f : 0f);   // additive or alpha
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static Texture2D MakeTexture(string path, int size, System.Func<int, Color[]> generate)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null) return existing;

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.SetPixels(generate(size));
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Color[] SoftDotPixels(int size)
        {
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2((x + 0.5f) / size, (y + 0.5f) / size), new Vector2(0.5f, 0.5f));
                float a = Mathf.Clamp01(1f - d / 0.5f);
                pixels[y * size + x] = new Color(1f, 1f, 1f, a * a);
            }
            return pixels;
        }

        private static Color[] BulletHolePixels(int size)
        {
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2((x + 0.5f) / size - 0.5f, (y + 0.5f) / size - 0.5f);
                float d = p.magnitude;
                float angle = Mathf.Atan2(p.y, p.x);
                float jag = Mathf.PerlinNoise(Mathf.Cos(angle) * 3f + 4f, Mathf.Sin(angle) * 3f + 9f) * 0.08f;

                Color c;
                if (d < 0.1f + jag * 0.3f) c = new Color(0.02f, 0.02f, 0.02f, 1f);                  // hole
                else if (d < 0.3f + jag) c = new Color(0.12f, 0.11f, 0.1f, 1f - (d - 0.1f) / (0.2f + jag)); // scorched ring
                else c = new Color(0f, 0f, 0f, 0f);
                pixels[y * size + x] = c;
            }
            return pixels;
        }

        private static Color[] BloodSplatPixels(int size)
        {
            var rng = new System.Random(7);
            var drops = new Vector3[16]; // x, y = centre (-0.5..0.5), z = radius
            for (int i = 0; i < drops.Length; i++)
            {
                float a = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                float r = 0.25f + (float)rng.NextDouble() * 0.2f;
                drops[i] = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0.012f + (float)rng.NextDouble() * 0.035f);
            }

            var pixels = new Color[size * size];
            Color dark = new Color(0.16f, 0.01f, 0.01f);
            Color fresh = new Color(0.32f, 0.02f, 0.02f);

            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2((x + 0.5f) / size - 0.5f, (y + 0.5f) / size - 0.5f);
                float d = p.magnitude;
                float angle = Mathf.Atan2(p.y, p.x);
                float edgeNoise = Mathf.PerlinNoise(Mathf.Cos(angle) * 1.7f + 3.1f, Mathf.Sin(angle) * 1.7f + 7.3f);
                float edge = 0.18f + 0.17f * edgeNoise;
                float alpha = Mathf.Clamp01((edge - d) / 0.015f);

                foreach (Vector3 drop in drops)
                {
                    float dd = Vector2.Distance(p, new Vector2(drop.x, drop.y));
                    alpha = Mathf.Max(alpha, Mathf.Clamp01((drop.z - dd) / 0.006f));
                }

                float tone = Mathf.PerlinNoise(x * 0.04f, y * 0.04f);
                Color c = Color.Lerp(dark, fresh, tone);
                c.a = alpha;
                pixels[y * size + x] = c;
            }
            return pixels;
        }

        // ============================================================================
        // Small helpers
        // ============================================================================

        private static Transform Child(string name, Transform parent, Vector3 localPosition)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            return go.transform;
        }

        private static void SetLayerRecursively(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform) SetLayerRecursively(child.gameObject, layer);
        }

        private static void SetRef(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(field);
            if (p == null) { Debug.LogWarning($"[Phase 2] {target.GetType().Name}.{field} not found."); return; }
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetInt(Object target, string field, int value)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(field);
            if (p == null) { Debug.LogWarning($"[Phase 2] {target.GetType().Name}.{field} not found."); return; }
            p.intValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
