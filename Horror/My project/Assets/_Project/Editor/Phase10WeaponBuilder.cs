using System;
using System.Collections.Generic;
using System.Linq;
using HorrorGame.Interaction;
using HorrorGame.UI;
using HorrorGame.Weapons;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// One-click setup for Phase 10 (weapons): menu Horror > Build Phase 10 Weapons.
    /// Runs Phases 6-9 first, then adds four weapons the player finds in the facility:
    /// - 4 Revolver  - Magnum rounds, huge damage, the bullet passes through one body.
    /// - 5 SMG       - full-auto, eats ammo fast.
    /// - 6 Flare Gun - fires a burning flare that lights the area red and sets creatures on fire.
    /// - 7 Fire Axe  - slow, very heavy melee.
    /// Each starts locked and is unlocked by a WeaponPickup in the level; new ammo boxes are
    /// placed too. Stats live in Settings/Weapons/*.asset (only set when first created).
    /// </summary>
    public static class Phase10WeaponBuilder
    {
        private const string Root = "Assets/_Project";
        private const string WeaponsDir = Root + "/Settings/Weapons";
        private const string PickupsDir = Root + "/Prefabs/Pickups";
        private const string WeaponPrefabDir = Root + "/Prefabs/Weapons";
        private const string MaterialsDir = Root + "/Materials";
        private const string Title = "Phase 10 builder";

        /// <summary>Materials shared by the view models and the pickups.</summary>
        private class Mats
        {
            public Material gunMetal, wood, orange, black, axeRed, steel, glow;
        }

        [MenuItem("Horror/Build Phase 10 Weapons", priority = 9)]
        [MenuItem("Tools/Horror/Build Phase 10 Weapons", priority = 9)]
        [MenuItem("Assets/Horror/Build Phase 10 Weapons", priority = 9)]
        public static void Build()
        {
            if (!Run()) return;
            EditorUtility.DisplayDialog(Title,
                "Done! The MainMenu scene is open - press Play.\n\n" +
                "Four new weapons are hidden in the facility:\n" +
                "  6 FLARE GUN - on a crate near the start\n" +
                "  7 FIRE AXE - in a wall mount in the corridor\n" +
                "  4 REVOLVER - on the security office desk\n" +
                "  5 SMG - in the side room, behind the Crawler\n\n" +
                "Keys 1-7 or the mouse wheel switch weapons; the slot bar above the ammo shows what you own.\n\n" +
                "If you re-run an earlier phase builder, run this one again afterwards.",
                "OK");
        }

        /// <summary>Phases 6-10 without dialogs. False if it stopped.</summary>
        internal static bool Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(Title, "Stop Play mode first, then run the builder again.", "OK");
                return false;
            }
            if (!Phase9MonsterBuilder.Run()) return false;
            try
            {
                EditorUtility.DisplayProgressBar(Title, "Weapons...", 0.3f);
                SoundBuilder.EnsureGenerated();
                if (!AssetDatabase.IsValidFolder(WeaponPrefabDir)) AssetDatabase.CreateFolder(Root + "/Prefabs", "Weapons");

                Mats m = LoadMaterials();
                Projectile flare = BuildFlarePrefab(m);

                WeaponData revolver = WeaponAsset("Revolver", InitRevolver);
                WeaponData smg = WeaponAsset("Smg", InitSmg);
                WeaponData flareGun = WeaponAsset("FlareGun", InitFlareGun);
                WeaponData axe = WeaponAsset("FireAxe", InitAxe);
                WeaponData rifle = WeaponAsset("Rifle", InitRifle);
                flareGun.projectilePrefab = flare;
                AssignAudio(revolver, smg, flareGun, axe);
                EditorUtility.SetDirty(rifle);
                foreach (WeaponData d in new[] { revolver, smg, flareGun, axe }) EditorUtility.SetDirty(d);

                EditorUtility.DisplayProgressBar(Title, "Player...", 0.5f);
                if (!BuildPlayer(revolver, smg, flareGun, axe, rifle, m)) return false;

                EditorUtility.DisplayProgressBar(Title, "Pickups...", 0.7f);
                GameObject magnumBox = AmmoBox("Ammo_Magnum", AmmoType.Magnum, 6, new Vector3(0.09f, 0.05f, 0.07f),
                    Lit("AmmoBox_Magnum", new Color(0.25f, 0.3f, 0.45f), 0.2f, 0.4f), new Color(0.6f, 0.75f, 1f));
                GameObject smgBox = AmmoBox("Ammo_Smg", AmmoType.Smg, 30, new Vector3(0.14f, 0.07f, 0.09f),
                    Lit("AmmoBox_Smg", new Color(0.25f, 0.35f, 0.18f), 0.2f, 0.35f), new Color(0.7f, 1f, 0.5f));
                AmmoBox("Ammo_Rifle", AmmoType.Rifle, 30, new Vector3(0.16f, 0.08f, 0.1f),
                    Lit("AmmoBox_Rifle", new Color(0.3f, 0.28f, 0.16f), 0.2f, 0.35f), new Color(1f, 0.85f, 0.45f)); // placed by Phase 22
                GameObject flareBox = AmmoBox("Ammo_Flares", AmmoType.Flare, 2, new Vector3(0.16f, 0.06f, 0.07f),
                    m.orange, new Color(1f, 0.5f, 0.3f));

                var scene = EditorSceneManager.OpenScene(Phase6GameLoopBuilder.GameScenePath, OpenSceneMode.Single);
                PlaceContent(revolver, smg, flareGun, axe, m, magnumBox, smgBox, flareBox);
                Phase6GameLoopBuilder.AssignSaveIds();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                EditorSceneManager.OpenScene(Phase6GameLoopBuilder.MenuScenePath, OpenSceneMode.Single);
                AssetDatabase.SaveAssets();
                Debug.Log("[Phase 10] Weapons built: Revolver, SMG, Flare Gun, Fire Axe.");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
            return true;
        }

        // ============================================================================
        // Weapon stats (only applied when the asset is first created: tune them freely)
        // ============================================================================

        private static WeaponData WeaponAsset(string name, Action<WeaponData> init)
        {
            string path = WeaponsDir + "/" + name + ".asset";
            var data = AssetDatabase.LoadAssetAtPath<WeaponData>(path);
            if (data != null) return data;
            data = ScriptableObject.CreateInstance<WeaponData>();
            init(data);
            AssetDatabase.CreateAsset(data, path);
            return data;
        }

        private static void InitRevolver(WeaponData d)
        {
            d.displayName = "Revolver";
            d.kind = WeaponKind.Hitscan;
            d.damage = 80f; d.range = 50f; d.impactForce = 9f;
            d.damageFalloff = AnimationCurve.Linear(0f, 1f, 1f, 0.8f);
            d.fireRate = 1.3f; d.automatic = false; d.pelletsPerShot = 1;
            d.penetration = 1; d.penetrationDamageLoss = 0.35f;
            d.hipSpread = 1f; d.aimSpread = 0.15f; d.moveSpreadMultiplier = 2f;
            d.ammoType = AmmoType.Magnum; d.magazineSize = 6; d.startLoaded = 6; d.reloadTime = 2.6f;
            d.recoilUp = 5f; d.recoilSide = 1.2f; d.viewKickBack = 0.09f; d.viewKickRotation = 18f;
            d.equipTime = 0.45f; d.aimFov = 50f;
            d.flashIntensity = 14f; d.flashRange = 11f; d.flashDuration = 0.06f;
            d.noiseRadius = 45f;
        }

        private static void InitSmg(WeaponData d)
        {
            d.displayName = "SMG";
            d.kind = WeaponKind.Hitscan;
            d.damage = 11f; d.range = 35f; d.impactForce = 2f;
            d.damageFalloff = AnimationCurve.Linear(0f, 1f, 1f, 0.5f);
            d.fireRate = 11f; d.automatic = true; d.pelletsPerShot = 1;
            d.hipSpread = 3.2f; d.aimSpread = 1.4f; d.moveSpreadMultiplier = 1.5f;
            d.ammoType = AmmoType.Smg; d.magazineSize = 30; d.startLoaded = 30; d.reloadTime = 2f;
            d.recoilUp = 0.8f; d.recoilSide = 0.5f; d.viewKickBack = 0.025f; d.viewKickRotation = 3f;
            d.equipTime = 0.4f; d.aimFov = 58f;
            d.flashIntensity = 8f; d.flashRange = 9f; d.flashDuration = 0.035f;
            d.noiseRadius = 30f;
        }

        private static void InitRifle(WeaponData d)
        {
            d.displayName = "Assault Rifle";
            d.kind = WeaponKind.Hitscan;
            d.damage = 32f; d.range = 60f; d.impactForce = 5f;
            d.damageFalloff = AnimationCurve.Linear(0f, 1f, 1f, 0.75f);
            d.fireRate = 9f; d.automatic = true; d.pelletsPerShot = 1;
            d.penetration = 1; d.penetrationDamageLoss = 0.4f;
            d.hipSpread = 2.6f; d.aimSpread = 0.18f; d.moveSpreadMultiplier = 1.7f;
            d.ammoType = AmmoType.Rifle; d.magazineSize = 30; d.startLoaded = 30; d.reloadTime = 2.4f;
            d.recoilUp = 1.15f; d.recoilSide = 0.55f; d.viewKickBack = 0.035f; d.viewKickRotation = 3.5f;
            d.equipTime = 0.5f; d.aimFov = 48f;
            d.flashIntensity = 12f; d.flashRange = 11f; d.flashDuration = 0.04f;
            d.noiseRadius = 40f; d.volume = 1f;
        }

        private static void InitFlareGun(WeaponData d)
        {
            d.displayName = "Flare Gun";
            d.kind = WeaponKind.Projectile;
            d.damage = 30f; d.range = 60f; d.impactForce = 3f;
            d.fireRate = 0.8f; d.automatic = false; d.pelletsPerShot = 1;
            d.hipSpread = 1.5f; d.aimSpread = 0.4f; d.moveSpreadMultiplier = 1.5f;
            d.ammoType = AmmoType.Flare; d.magazineSize = 1; d.startLoaded = 1; d.reloadTime = 1.6f;
            d.projectileSpeed = 26f;
            d.recoilUp = 3.5f; d.recoilSide = 0.8f; d.viewKickBack = 0.06f; d.viewKickRotation = 12f;
            d.equipTime = 0.4f; d.aimFov = 60f;
            d.flashColor = new Color(1f, 0.3f, 0.2f); d.flashIntensity = 12f; d.flashRange = 10f; d.flashDuration = 0.12f;
            d.noiseRadius = 20f;
        }

        private static void InitAxe(WeaponData d)
        {
            d.displayName = "Fire Axe";
            d.kind = WeaponKind.Melee;
            d.damage = 75f; d.range = 2.1f; d.impactForce = 10f;
            d.damageFalloff = AnimationCurve.Constant(0f, 1f, 1f);
            d.fireRate = 0.75f; d.automatic = true; d.pelletsPerShot = 1;
            d.ammoType = AmmoType.None; d.magazineSize = 0; d.startLoaded = 0;
            d.meleeRadius = 0.4f; d.meleeHitDelay = 0.3f;
            d.recoilUp = 1.5f; d.recoilSide = 1.5f; d.viewKickBack = 0f; d.viewKickRotation = 0f;
            d.equipTime = 0.45f; d.aimFov = 70f;
            d.noiseRadius = 10f;
        }

        /// <summary>Generated sounds into any empty slot (your own clips are kept).</summary>
        private static void AssignAudio(WeaponData revolver, WeaponData smg, WeaponData flare, WeaponData axe)
        {
            AudioClip L(string n) => SoundBuilder.Load("Weapons/" + n);
            AudioClip[] Many(string prefix, int count) =>
                Enumerable.Range(1, count).Select(i => L(prefix + "_" + i)).Where(c => c != null).ToArray();
            void Fill(ref AudioClip slot, AudioClip clip) { if (slot == null) slot = clip; }
            void FillMany(ref AudioClip[] slot, AudioClip[] clips) { if (slot == null || slot.Length == 0) slot = clips; }

            FillMany(ref revolver.fireClips, Many("Revolver_Fire", 2));
            Fill(ref revolver.dryFireClip, L("Revolver_Dry"));
            Fill(ref revolver.reloadStartClip, L("Revolver_Open"));
            Fill(ref revolver.reloadEndClip, L("Revolver_Close"));
            Fill(ref revolver.equipClip, L("Revolver_Equip"));

            FillMany(ref smg.fireClips, Many("Smg_Fire", 3));
            Fill(ref smg.dryFireClip, L("Smg_Dry"));
            Fill(ref smg.reloadStartClip, L("Smg_MagOut"));
            Fill(ref smg.reloadEndClip, L("Smg_MagIn"));
            Fill(ref smg.equipClip, L("Smg_Equip"));

            FillMany(ref flare.fireClips, new[] { L("Flare_Fire") }.Where(c => c != null).ToArray());
            Fill(ref flare.dryFireClip, L("Flare_Dry"));
            Fill(ref flare.reloadStartClip, L("Flare_Open"));
            Fill(ref flare.reloadEndClip, L("Flare_Close"));
            Fill(ref flare.equipClip, L("Flare_Equip"));

            FillMany(ref axe.fireClips, Many("Axe_Swing", 2));
            Fill(ref axe.meleeHitWorldClip, L("Axe_HitWorld"));
            Fill(ref axe.meleeHitFleshClip, L("Axe_HitFlesh"));
            Fill(ref axe.equipClip, L("Axe_Equip"));
        }

        // ============================================================================
        // Materials
        // ============================================================================

        private static Mats LoadMaterials() => new Mats
        {
            gunMetal = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/GunMetal.mat")
                       ?? Lit("GunMetal", new Color(0.12f, 0.12f, 0.13f), 0.8f, 0.45f),
            wood = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/HD/M_Wood.mat")
                   ?? Lit("GripWood", new Color(0.3f, 0.18f, 0.1f), 0f, 0.35f),
            orange = Lit("FlareOrange", new Color(0.9f, 0.32f, 0.05f), 0f, 0.55f),
            black = Lit("GunBlack", new Color(0.03f, 0.03f, 0.03f), 0.3f, 0.3f),
            axeRed = Lit("AxeRed", new Color(0.55f, 0.04f, 0.03f), 0.3f, 0.6f),
            steel = Lit("AxeSteel", new Color(0.55f, 0.56f, 0.58f), 0.95f, 0.55f),
            glow = Glow("FlareGlow", new Color(8f, 1.2f, 0.5f)),
        };

        private static Material Lit(string name, Color color, float metallic, float smoothness)
        {
            string path = MaterialsDir + "/" + name + ".mat";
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
            return mat;
        }

        private static Material Glow(string name, Color hdr)
        {
            Material mat = Lit(name, Color.black, 0f, 0.5f);
            mat.SetColor("_EmissionColor", hdr);
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
            return mat;
        }

        // ============================================================================
        // Models (built from primitives; used for both the view model and the pickup)
        // ============================================================================

        private static Vector3 BuildRevolver(Transform t, Mats m)
        {
            Part(t, PrimitiveType.Cylinder, new Vector3(0f, 0.022f, 0.13f), new Vector3(90f, 0f, 0f), new Vector3(0.024f, 0.09f, 0.024f), m.gunMetal);
            Part(t, PrimitiveType.Cube, new Vector3(0f, 0.004f, 0.12f), Vector3.zero, new Vector3(0.02f, 0.018f, 0.15f), m.gunMetal);
            Part(t, PrimitiveType.Cylinder, new Vector3(0f, 0.013f, 0.005f), new Vector3(90f, 0f, 0f), new Vector3(0.052f, 0.028f, 0.052f), m.gunMetal);
            Part(t, PrimitiveType.Cube, new Vector3(0f, 0.043f, 0.01f), Vector3.zero, new Vector3(0.022f, 0.012f, 0.11f), m.gunMetal);
            Part(t, PrimitiveType.Cube, new Vector3(0f, 0.01f, -0.045f), Vector3.zero, new Vector3(0.028f, 0.05f, 0.04f), m.gunMetal);
            Part(t, PrimitiveType.Cube, new Vector3(0f, -0.05f, -0.07f), new Vector3(18f, 0f, 0f), new Vector3(0.032f, 0.09f, 0.045f), m.wood);
            Part(t, PrimitiveType.Cube, new Vector3(0f, 0.045f, -0.062f), new Vector3(-30f, 0f, 0f), new Vector3(0.01f, 0.022f, 0.014f), m.gunMetal);
            Part(t, PrimitiveType.Cube, new Vector3(0f, -0.018f, -0.02f), Vector3.zero, new Vector3(0.008f, 0.03f, 0.008f), m.black);
            Part(t, PrimitiveType.Cube, new Vector3(0f, 0.036f, 0.215f), Vector3.zero, new Vector3(0.006f, 0.012f, 0.012f), m.gunMetal);
            return new Vector3(0f, 0.022f, 0.225f);
        }

        private static Vector3 BuildSmg(Transform t, Mats m)
        {
            Part(t, PrimitiveType.Cube, new Vector3(0f, 0.012f, 0.02f), Vector3.zero, new Vector3(0.045f, 0.06f, 0.26f), m.black);
            Part(t, PrimitiveType.Cylinder, new Vector3(0f, 0.02f, 0.21f), new Vector3(90f, 0f, 0f), new Vector3(0.018f, 0.07f, 0.018f), m.gunMetal);
            Part(t, PrimitiveType.Cylinder, new Vector3(0f, 0.02f, 0.165f), new Vector3(90f, 0f, 0f), new Vector3(0.034f, 0.05f, 0.034f), m.gunMetal);
            Part(t, PrimitiveType.Cube, new Vector3(0f, -0.085f, 0.07f), new Vector3(8f, 0f, 0f), new Vector3(0.026f, 0.15f, 0.038f), m.gunMetal);
            Part(t, PrimitiveType.Cube, new Vector3(0f, -0.055f, -0.06f), new Vector3(15f, 0f, 0f), new Vector3(0.032f, 0.09f, 0.04f), m.black);
            Part(t, PrimitiveType.Cube, new Vector3(0f, 0.012f, -0.18f), Vector3.zero, new Vector3(0.016f, 0.016f, 0.16f), m.gunMetal);
            Part(t, PrimitiveType.Cube, new Vector3(0f, -0.012f, -0.265f), Vector3.zero, new Vector3(0.03f, 0.07f, 0.015f), m.black);
            Part(t, PrimitiveType.Cube, new Vector3(0f, 0.05f, 0.11f), Vector3.zero, new Vector3(0.01f, 0.02f, 0.02f), m.gunMetal);
            Part(t, PrimitiveType.Cube, new Vector3(0f, 0.05f, -0.07f), Vector3.zero, new Vector3(0.02f, 0.02f, 0.02f), m.gunMetal);
            Part(t, PrimitiveType.Cube, new Vector3(0.024f, 0.02f, 0.03f), Vector3.zero, new Vector3(0.006f, 0.012f, 0.03f), m.gunMetal); // charging handle
            return new Vector3(0f, 0.02f, 0.285f);
        }

        private static Vector3 BuildFlareGun(Transform t, Mats m)
        {
            Part(t, PrimitiveType.Cylinder, new Vector3(0f, 0.022f, 0.09f), new Vector3(90f, 0f, 0f), new Vector3(0.05f, 0.08f, 0.05f), m.orange);
            Part(t, PrimitiveType.Cylinder, new Vector3(0f, 0.022f, 0.171f), new Vector3(90f, 0f, 0f), new Vector3(0.036f, 0.004f, 0.036f), m.black);
            Part(t, PrimitiveType.Cube, new Vector3(0f, 0.016f, -0.01f), Vector3.zero, new Vector3(0.045f, 0.058f, 0.09f), m.orange);
            Part(t, PrimitiveType.Cube, new Vector3(0f, -0.055f, -0.05f), new Vector3(15f, 0f, 0f), new Vector3(0.04f, 0.1f, 0.05f), m.orange);
            Part(t, PrimitiveType.Cube, new Vector3(0f, 0.048f, -0.045f), new Vector3(-25f, 0f, 0f), new Vector3(0.012f, 0.025f, 0.02f), m.black);
            Part(t, PrimitiveType.Cube, new Vector3(0f, -0.02f, 0.005f), Vector3.zero, new Vector3(0.009f, 0.03f, 0.01f), m.black);
            Part(t, PrimitiveType.Cylinder, new Vector3(0f, -0.006f, 0.045f), new Vector3(0f, 0f, 90f), new Vector3(0.012f, 0.026f, 0.012f), m.black); // hinge
            return new Vector3(0f, 0.022f, 0.18f);
        }

        private static void BuildAxe(Transform t, Mats m)
        {
            // Handle along local "up" tilted forward 55 degrees, like the pipe.
            Quaternion tilt = Quaternion.Euler(55f, 0f, 0f);
            Vector3 axis = tilt * Vector3.up, blade = tilt * Vector3.forward;
            Vector3 centre = new Vector3(0f, 0.1f, 0.1f);
            Vector3 top = centre + axis * 0.3f;
            Part(t, PrimitiveType.Cylinder, centre, new Vector3(55f, 0f, 0f), new Vector3(0.034f, 0.3f, 0.034f), m.axeRed);
            Part(t, PrimitiveType.Cylinder, centre - axis * 0.26f, new Vector3(55f, 0f, 0f), new Vector3(0.04f, 0.05f, 0.04f), m.black); // grip
            Part(t, PrimitiveType.Cube, top + blade * 0.055f, new Vector3(55f, 0f, 0f), new Vector3(0.018f, 0.09f, 0.11f), m.axeRed);
            Part(t, PrimitiveType.Cube, top + blade * 0.125f, new Vector3(55f, 0f, 0f), new Vector3(0.012f, 0.13f, 0.04f), m.steel);   // edge
            Part(t, PrimitiveType.Cube, top - blade * 0.05f, new Vector3(55f, 0f, 0f), new Vector3(0.016f, 0.03f, 0.07f), m.axeRed);    // back spike
        }

        /// <summary>A model part with no collider. View-model parts also cast no shadows.</summary>
        private static void Part(Transform parent, PrimitiveType type, Vector3 position, Vector3 euler, Vector3 scale, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = type.ToString();
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static void NoShadows(Transform root)
        {
            foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = true;
            }
        }

        // ============================================================================
        // Flare projectile
        // ============================================================================

        private static Projectile BuildFlarePrefab(Mats m)
        {
            var root = new GameObject("Flare");
            var body = root.AddComponent<Rigidbody>();
            body.mass = 0.2f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.angularDamping = 2f;
            var col = root.AddComponent<CapsuleCollider>();
            col.direction = 2;
            col.radius = 0.025f;
            col.height = 0.14f;

            Part(root.transform, PrimitiveType.Cylinder, Vector3.zero, new Vector3(90f, 0f, 0f), new Vector3(0.035f, 0.06f, 0.035f), m.glow);
            NoShadows(root.transform);

            var lightGo = new GameObject("Light");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.05f, -0.08f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.28f, 0.15f);
            light.range = 11f;
            light.intensity = 7f;
            light.shadows = LightShadows.Soft;

            var fxAdd = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/FX_Additive.mat");
            var fxAlpha = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/FX_Alpha.mat");
            ParticleSystem sparks = Emitter("Sparks", root.transform, fxAdd, 45f, new Vector2(0.2f, 0.6f), new Vector2(0.4f, 2f),
                new Vector2(0.01f, 0.035f), new Color(1f, 0.55f, 0.3f), new Color(1f, 0.2f, 0.1f), 0.6f, 35f, 0f);
            Emitter("Smoke", root.transform, fxAlpha, 7f, new Vector2(1.8f, 3f), new Vector2(0.1f, 0.35f),
                new Vector2(0.12f, 0.3f), new Color(0.5f, 0.35f, 0.33f, 0.25f), new Color(0.3f, 0.25f, 0.25f, 0.18f), -0.04f, 20f, 2.5f);

            var audio = root.AddComponent<AudioSource>();
            audio.clip = SoundBuilder.Load("Weapons/Flare_Burn");
            audio.loop = true;
            audio.playOnAwake = true;
            audio.spatialBlend = 1f;
            audio.rolloffMode = AudioRolloffMode.Linear;
            audio.minDistance = 1f;
            audio.maxDistance = 14f;
            audio.volume = 0.45f;

            var flare = root.AddComponent<FlareProjectile>();
            Phase6GameLoopBuilder.Set(flare, ("flareLight", light), ("sparks", sparks), ("burnAudio", audio),
                ("impactClip", SoundBuilder.Load("Weapons/Flare_Impact")));

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, WeaponPrefabDir + "/Flare.prefab");
            Object.DestroyImmediate(root);
            return prefab.GetComponent<Projectile>();
        }

        /// <summary>A looping emitter (sparks or smoke). sizeGrowth > 0 makes particles grow over their life.</summary>
        private static ParticleSystem Emitter(string name, Transform parent, Material mat, float rate, Vector2 life, Vector2 speed,
            Vector2 size, Color a, Color b, float gravity, float cone, float sizeGrowth)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f); // emit upwards
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life.x, life.y);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
            main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            main.startColor = new ParticleSystem.MinMaxGradient(a, b);
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 120;
            var emission = ps.emission;
            emission.rateOverTime = rate;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = cone;
            shape.radius = 0.01f;
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, sizeGrowth > 0f
                ? AnimationCurve.Linear(0f, 1f, 1f, sizeGrowth)
                : AnimationCurve.Linear(0f, 1f, 1f, 0.1f));
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = fade;
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return ps;
        }

        // ============================================================================
        // Player: weapon slots 4-7, ammo, HUD slot bar
        // ============================================================================

        private static bool BuildPlayer(WeaponData revolver, WeaponData smg, WeaponData flareGun, WeaponData axe, WeaponData rifle, Mats m)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(Phase6GameLoopBuilder.PlayerPrefabPath);
            try
            {
                var controller = root.GetComponentInChildren<WeaponController>(true);
                var ammo = root.GetComponentInChildren<AmmoInventory>(true);
                if (controller == null || ammo == null)
                {
                    EditorUtility.DisplayDialog(Title, "The Player has no weapons. Run the Phase 2 builder first.", "OK");
                    return false;
                }
                Transform holder = controller.transform;
                int layer = holder.gameObject.layer;

                foreach (string n in new[] { "Revolver", "SMG", "FlareGun", "FireAxe", "Rifle" })
                {
                    Transform old = holder.Find(n);
                    if (old != null) Object.DestroyImmediate(old.gameObject);
                }

                Weapon w4 = Gun(holder, "Revolver", revolver, new Vector3(0.16f, -0.15f, 0.34f), t => BuildRevolver(t, m));
                Weapon w5 = Gun(holder, "SMG", smg, new Vector3(0.15f, -0.16f, 0.32f), t => BuildSmg(t, m));
                Weapon w6 = Gun(holder, "FlareGun", flareGun, new Vector3(0.16f, -0.15f, 0.36f), t => BuildFlareGun(t, m));
                Weapon w7 = Melee(holder, "FireAxe", axe, new Vector3(0.22f, -0.24f, 0.3f), t => BuildAxe(t, m));
                Weapon w8 = Gun(holder, "Rifle", rifle, new Vector3(0.12f, -0.17f, 0.25f), t => new Vector3(0f, 0.041f, 0.6f)); // model comes from WeaponArt
                foreach (Weapon w in new[] { w4, w5, w6, w7, w8 })
                {
                    Phase6GameLoopBuilder.SetLayerRecursively(w.gameObject, layer);
                    NoShadows(w.transform);
                }

                // Keep slots 1-3 (pistol, shotgun, pipe) as they are: saves store weapons by slot.
                var so = new SerializedObject(controller);
                SerializedProperty list = so.FindProperty("weapons");
                if (list.arraySize < 3) list.arraySize = 3;
                list.arraySize = 8;
                list.GetArrayElementAtIndex(3).objectReferenceValue = w4;
                list.GetArrayElementAtIndex(4).objectReferenceValue = w5;
                list.GetArrayElementAtIndex(5).objectReferenceValue = w6;
                list.GetArrayElementAtIndex(6).objectReferenceValue = w7;
                list.GetArrayElementAtIndex(7).objectReferenceValue = w8;
                so.ApplyModifiedPropertiesWithoutUndo();

                AddAmmoSlots(ammo, (AmmoType.Rifle, 0, 120), (AmmoType.Magnum, 0, 24), (AmmoType.Smg, 0, 150), (AmmoType.Flare, 0, 8));
                BuildSlotBar(root.transform.Find("HUD"), controller);

                PrefabUtility.SaveAsPrefabAsset(root, Phase6GameLoopBuilder.PlayerPrefabPath);
                return true;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static Weapon Gun(Transform holder, string name, WeaponData data, Vector3 modelPos, Func<Transform, Vector3> build)
        {
            var go = new GameObject(name);
            go.transform.SetParent(holder, false);
            var model = new GameObject("Model").transform;
            model.SetParent(go.transform, false);
            model.localPosition = modelPos;
            Vector3 muzzlePos = build(model);

            var muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(model, false);
            muzzle.localPosition = muzzlePos;
            var light = muzzle.gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = data.flashColor;
            light.range = data.flashRange;
            light.intensity = data.flashIntensity;
            light.shadows = LightShadows.None;
            light.enabled = false;

            var weapon = go.AddComponent<RangedWeapon>();
            Phase6GameLoopBuilder.Set(weapon, ("data", data), ("model", model), ("muzzle", muzzle), ("muzzleLight", light),
                ("startUnlocked", false));
            return weapon;
        }

        private static Weapon Melee(Transform holder, string name, WeaponData data, Vector3 modelPos, Action<Transform> build)
        {
            var go = new GameObject(name);
            go.transform.SetParent(holder, false);
            var model = new GameObject("Model").transform;
            model.SetParent(go.transform, false);
            model.localPosition = modelPos;
            build(model);
            var weapon = go.AddComponent<MeleeWeapon>();
            Phase6GameLoopBuilder.Set(weapon, ("data", data), ("model", model), ("startUnlocked", false));
            return weapon;
        }

        private static void AddAmmoSlots(AmmoInventory ammo, params (AmmoType type, int start, int max)[] slots)
        {
            var so = new SerializedObject(ammo);
            SerializedProperty list = so.FindProperty("slots");
            foreach (var (type, start, max) in slots)
            {
                SerializedProperty slot = null;
                for (int i = 0; i < list.arraySize; i++)
                    if (list.GetArrayElementAtIndex(i).FindPropertyRelative("type").intValue == (int)type)
                        slot = list.GetArrayElementAtIndex(i);
                if (slot == null)
                {
                    list.arraySize++;
                    slot = list.GetArrayElementAtIndex(list.arraySize - 1);
                    slot.FindPropertyRelative("type").intValue = (int)type;
                    slot.FindPropertyRelative("startAmount").intValue = start;
                    slot.FindPropertyRelative("maxCarry").intValue = max;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildSlotBar(Transform hud, WeaponController controller)
        {
            if (hud == null) { Debug.LogWarning("[Phase 10] No HUD under the Player; skipped the weapon slot bar."); return; }
            Transform old = hud.Find("WeaponSlots");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var ammoPanel = hud.Find("AmmoPanel") as RectTransform;

            Phase6GameLoopBuilder.InitUi();
            var bar = new GameObject("WeaponSlots", typeof(RectTransform)).GetComponent<RectTransform>();
            bar.gameObject.layer = hud.gameObject.layer;
            bar.SetParent(hud, false);
            bar.anchorMin = bar.anchorMax = new Vector2(1f, 0f);
            bar.pivot = new Vector2(1f, 0f);
            bar.anchoredPosition = ammoPanel != null
                ? ammoPanel.anchoredPosition + new Vector2(0f, ammoPanel.sizeDelta.y + 6f)
                : new Vector2(-60f, 136f);
            bar.sizeDelta = new Vector2(760f, 24f);
            var layout = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.LowerRight;
            layout.spacing = 16f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            var labels = new Object[8];
            for (int i = 0; i < 8; i++)
            {
                Text t = Phase6GameLoopBuilder.Label("Slot" + (i + 1), bar, 15, TextAnchor.LowerRight, new Color(0.6f, 0.6f, 0.58f, 0.75f));
                t.gameObject.layer = hud.gameObject.layer;
                t.text = (i + 1) + " ---";
                labels[i] = t;
            }
            var slots = bar.gameObject.AddComponent<WeaponSlotsHUD>();
            Phase6GameLoopBuilder.Set(slots, ("weapons", controller));
            Phase6GameLoopBuilder.SetArray(slots, "labels", labels);
        }

        // ============================================================================
        // Pickups
        // ============================================================================

        private static GameObject AmmoBox(string name, AmmoType type, int amount, Vector3 size, Material mat, Color glowColor)
        {
            string path = PickupsDir + "/" + name + ".prefab";
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            var box = go.GetComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(0.5f / size.x, 0.5f / size.y, 0.5f / size.z); // ~0.5 m walk-over zone
            var pickup = go.AddComponent<AmmoPickup>();
            var so = new SerializedObject(pickup);
            so.FindProperty("ammoType").intValue = (int)type;
            so.FindProperty("amount").intValue = amount;
            so.FindProperty("pickupClip").objectReferenceValue = SoundBuilder.Load("Pickups/Ammo");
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

        /// <summary>A weapon pickup: the model in a pose, a soft glow so it can be found, and an E prompt.</summary>
        private static GameObject WeaponPickupObject(string name, Transform parent, WeaponData data, int bonus, string hint,
            Vector3 position, float yaw, Quaternion pose, Vector3 poseOffset, Vector3 colliderCentre, Vector3 colliderSize,
            Action<Transform> build)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            var model = new GameObject("Model").transform;
            model.SetParent(go.transform, false);
            model.localPosition = poseOffset;
            model.localRotation = pose;
            build(model);

            var col = go.AddComponent<BoxCollider>();
            col.center = colliderCentre;
            col.size = colliderSize;

            var glowGo = new GameObject("Glow");
            glowGo.transform.SetParent(go.transform, false);
            glowGo.transform.localPosition = colliderCentre + Vector3.up * 0.15f;
            var light = glowGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.85f, 0.6f);
            light.intensity = 0.6f;
            light.range = 0.9f;
            light.shadows = LightShadows.None;

            var pickup = go.AddComponent<WeaponPickup>();
            Phase6GameLoopBuilder.Set(pickup, ("weapon", data), ("bonusAmmo", bonus), ("hint", hint),
                ("pickupClip", SoundBuilder.Load(data.kind == WeaponKind.Melee ? "Weapons/Axe_Equip" : "Pickups/Ammo")));
            return go;
        }

        // ============================================================================
        // Scene
        // ============================================================================

        /// <summary>The downloaded model if there is one, else the simple shapes.</summary>
        private static void PickupModel(string weapon, Transform model, bool lying, Action simple)
        {
            if (WeaponArt.Has(weapon)) WeaponArt.BuildPickup(weapon, model, lying);
            else simple();
        }

        /// <summary>A gun lying on something, ready to take. For the later builders.</summary>
        internal static GameObject LyingGun(string name, Transform parent, string weapon, WeaponData data, int bonus, string hint, Vector3 position, float yaw, Vector3 boxSize) =>
            WeaponPickupObject(name, parent, data, bonus, hint, position, yaw, Quaternion.Euler(0f, 0f, 90f), new Vector3(0f, 0.03f, 0f),
                new Vector3(0f, boxSize.y * 0.5f, 0.03f), boxSize, t => WeaponArt.BuildPickup(weapon, t, true));

        private static void PlaceContent(WeaponData revolver, WeaponData smg, WeaponData flareGun, WeaponData axe, Mats m,
            GameObject magnumBox, GameObject smgBox, GameObject flareBox)
        {
            GameObject existing = GameObject.Find("Phase10_Content");
            if (existing != null) Object.DestroyImmediate(existing);
            Transform root = new GameObject("Phase10_Content").transform;

            // Guns lie on their side: roll 90 degrees, lifted so they rest on the surface.
            Quaternion lying = Quaternion.Euler(0f, 0f, 90f);
            var lift = new Vector3(0f, 0.03f, 0f);
            var gunBox = new Vector3(0.28f, 0.1f, 0.45f);
            var gunCentre = new Vector3(0f, 0.05f, 0.03f);

            Material crateMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/HD/M_Wood.mat") ?? m.wood;

            // 6 Flare gun: on its own crate against the right corridor wall, clear of the loose Phase 2 crates - you'll want light early.
            WeaponPickupObject("Pickup_FlareGun", root, flareGun, 2, "6 to equip; flares light up the dark",
                new Vector3(1.15f, 0.6f, 7.9f), 35f, lying, lift, gunCentre, gunBox, t => PickupModel("FlareGun", t, true, () => BuildFlareGun(t, m)));

            // 7 Fire axe: emergency wall mount on the corridor's right wall.
            Transform board = Block("AxeMount_Board", root, new Vector3(1.53f, 1.15f, 10.6f), new Vector3(0.04f, 0.9f, 0.5f), m.axeRed);
            board.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
            Block("AxeMount_ClipTop", root, new Vector3(1.49f, 1.42f, 10.58f), new Vector3(0.04f, 0.03f, 0.06f), m.steel);
            Block("AxeMount_ClipLow", root, new Vector3(1.49f, 0.92f, 10.58f), new Vector3(0.04f, 0.03f, 0.06f), m.steel);
            WeaponPickupObject("Pickup_FireAxe", root, axe, 0, "7 to equip; slow but brutal",
                new Vector3(1.47f, 1.0f, 10.6f), 0f, Quaternion.Euler(-55f, 0f, 0f), Vector3.zero,
                new Vector3(-0.03f, 0.15f, 0.05f), new Vector3(0.12f, 0.75f, 0.3f), t => PickupModel("FireAxe", t, false, () => BuildAxe(t, m)));

            // 4 Revolver: on the security office desk (needs the keycard).
            WeaponPickupObject("Pickup_Revolver", root, revolver, 6, "4 to equip; one shot can go through two creatures",
                new Vector3(4.6f, 0.8f, 5.42f), 70f, lying, lift, gunCentre, gunBox, t => PickupModel("Revolver", t, true, () => BuildRevolver(t, m)));
            Place(magnumBox, root, new Vector3(2.2f, 0.02f, 6.0f), 15f);

            // 5 SMG: on a supply crate in the side room's back corner, past the Crawler.
            // (its own crate: the big one in the corner belongs to Phase 4 and swallowed the gun)
            Block("SupplyCrate", root, new Vector3(-5.7f, 0.3f, 13f), new Vector3(0.7f, 0.6f, 0.7f), crateMat);
            WeaponPickupObject("Pickup_SMG", root, smg, 30, "5 to equip; full-auto, watch your ammo",
                new Vector3(-5.7f, 0.6f, 13f), 70f, lying, lift, gunCentre, new Vector3(0.3f, 0.12f, 0.6f), t => PickupModel("SMG", t, true, () => BuildSmg(t, m)));

            // Spare ammo along the way.
            Place(flareBox, root, new Vector3(-2.3f, 0.02f, 15.1f), -10f);
            Place(smgBox, root, new Vector3(0.9f, 0.02f, 28.6f), 30f);
            Place(smgBox, root, new Vector3(-0.95f, 0.02f, 31.4f), -40f);
            Place(magnumBox, root, new Vector3(-0.9f, 0.02f, 27.2f), 0f);

            // Added later, so it goes last: save ids use each object's place in this list.
            Block("FlareCrate", root, new Vector3(1.15f, 0.3f, 7.9f), new Vector3(0.6f, 0.6f, 0.6f), crateMat);
        }

        private static Transform Block(string name, Transform parent, Vector3 position, Vector3 size, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return go.transform;
        }

        private static void Place(GameObject prefab, Transform parent, Vector3 position, float yaw)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.SetPositionAndRotation(position + Vector3.up * prefab.transform.localScale.y * 0.5f, Quaternion.Euler(0f, yaw, 0f));
        }
    }
}
