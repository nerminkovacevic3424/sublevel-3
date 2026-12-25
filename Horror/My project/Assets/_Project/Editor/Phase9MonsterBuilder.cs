using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HorrorGame.AI;
using HorrorGame.Combat;
using HorrorGame.Fear;
using HorrorGame.Interaction;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;
using Unity.Scripting.LifecycleManagement;
using Object = UnityEngine.Object;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// One-click setup for Phase 9 (monsters): menu Horror > Build Phase 9 Monsters.
    /// Runs Phases 6-8 first, then turns the Mixamo downloads (HorrorShooter/MixamoDownloads)
    /// into the game's monsters:
    /// - Imports the models as Humanoid rigs and every animation as a retargetable clip.
    /// - Builds an Animator Controller per monster (locomotion blend tree, crawl, hit, and an
    ///   upper-body layer for attacks and screams) and darker, wetter skin materials.
    /// - Builds the prefabs: hitboxes on the bones (headshots count), which also form the
    ///   death ragdoll; glowing eyes; the same AI, audio and fear as before.
    /// - Swaps the level's Crawler and Stalker for the new ones, replaces the office apparition
    ///   with a real figure, and adds the Brute, which wakes when the lift power comes on.
    /// </summary>
    [NoAutoStaticsCleanup] // read-only monster definitions
    public static class Phase9MonsterBuilder
    {
        private const string Root = "Assets/_Project";
        private const string ArtDir = Root + "/Art/Monsters";
        private const string PrefabDir = Root + "/Prefabs/Enemies/Monsters";
        private const string DataDir = Root + "/Settings/Enemies";
        private const string Title = "Phase 9 builder";
        private const string ImportStamp = "phase22-v1";

        /// <summary>One way of moving. Files are "Folder/File"; mirrored variants come free.</summary>
        private class Gait
        {
            public string idle, walk, run;
            public bool mirror;
        }

        /// <summary>Everything that differs between the monsters.</summary>
        private class MonsterDef
        {
            public string type, folder, model;
            public Gait[] gaits;
            public Gait crawl;               // for vents (or for everything, if allCrawl)
            public (string file, float hit)[] attacks;
            public string[] hits = new string[0], screams = new string[0];
            public bool allCrawl;            // the Crawler's locomotion is all crawling
            public bool crawlUnderLowCeilings;
            public bool attackUpperBody = true;
            public float height;             // target standing height in metres
            public float headMultiplier = 2.5f;
            public Color tint = Color.white;
            public float smoothness = 0.5f;
            public Color glow = Color.black; // emission tint for a _glow texture
            public Color eyes;
            public float eyeSize = 0.022f;
            public float pitch, lift;        // leans the whole body back and up, when the crawl puts the hands through the floor
        }

        // The models in the Mutant... folders are made by Tools/Mutants (Blender) from the policeman, the soldier and the worker.
        // Where the animation packs are: A = Scary Zombie, B = Not So Scary Zombie, C = Creature.
        private const string A = "PackZombie/", B = "PackZombie2/", C = "PackCreature/";
        private static readonly string[] Folders = { "Stalker", "Crawler", "Brute", "PackZombie", "PackZombie2", "PackCreature", "Policeman", "Soldier", "Howler", "Warrok", "Maw", "Officer" };
        private static readonly string[] Flinches = { B + "zombie reaction hit", B + "zombie reaction hit (2)", "Stalker/Mutant@Zombie Reaction Hit" };

        private static readonly Gait Vent = new Gait { idle = A + "zombie crawl", walk = A + "zombie crawl", run = A + "running crawl" };

        private static readonly MonsterDef Stalker = new MonsterDef
        {
            type = "Stalker", folder = "MutantMiner", model = "MutantMiner",
            gaits = new[]
            {
                new Gait { idle = "Stalker/Mutant@Zombie Idle", walk = "Stalker/Mutant@Zombie Walk", run = "Stalker/Mutant@Zombie Running" },
                new Gait { idle = B + "zombie idle (3)", walk = B + "walking (2)", run = A + "zombie run" },
                new Gait { idle = B + "zombie scratch idle", walk = A + "zombie walk", run = B + "zombie running", mirror = true },
            },
            attacks = new[] { ("Stalker/Mutant@Zombie Attack", 0.5f), (A + "zombie attack", 0.42f), (B + "zombie attack", 0.42f) },
            hits = Flinches, screams = new[] { "Stalker/Mutant@Zombie Scream", A + "zombie scream" },
            crawl = Vent, crawlUnderLowCeilings = true, height = 2.05f, headMultiplier = 2.5f,
            glow = new Color(1.5f, 1.5f, 1.5f), tint = new Color(0.92f, 0.9f, 0.88f), smoothness = 0.9f, eyes = new Color(4f, 0.25f, 0.15f),
        };

        private static readonly MonsterDef Crawler = new MonsterDef
        {
            type = "Crawler", folder = "MutantCrawler", model = "MutantCrawler", allCrawl = true, pitch = 7f, lift = 0.145f, attackUpperBody = false,
            gaits = new[] { Vent, new Gait { idle = Vent.idle, walk = Vent.walk, run = Vent.run, mirror = true } },
            attacks = new[] { ("Crawler/Mutant@Zombie Biting", 0.4f) },
            height = 1.8f, headMultiplier = 2f, glow = new Color(1.5f, 1.5f, 1.5f), tint = new Color(0.92f, 0.9f, 0.88f), smoothness = 0.9f,  eyes = new Color(2.4f, 2.2f, 1.1f), eyeSize = 0.018f,
        };

        private static readonly MonsterDef Brute = new MonsterDef
        {
            type = "Brute", folder = "MutantBrute", model = "MutantBrute",
            gaits = new[]
            {
                new Gait { idle = "Brute/Mutant@Mutant Idle", walk = "Brute/Mutant@Mutant Walking", run = "Brute/Mutant@Mutant Run" },
                new Gait { idle = C + "mutant breathing idle", walk = C + "mutant walking", run = C + "mutant run", mirror = true },
            },
            attacks = new[] { ("Brute/Mutant@Mutant Punch", 0.42f), (C + "mutant swiping", 0.4f) },
            hits = Flinches, screams = new[] { "Brute/Mutant@Mutant Roaring", C + "mutant flexing muscles" },
            height = 2.35f, headMultiplier = 2f,
            glow = new Color(1.5f, 1.5f, 1.5f), tint = new Color(0.92f, 0.9f, 0.88f), smoothness = 0.9f, eyes = new Color(4f, 1.1f, 0.1f), eyeSize = 0.028f,
        };

        /// <summary>The first and weakest: policemen who came to look. They shuffle, and drop to a few pistol rounds.</summary>
        private static readonly MonsterDef Infected = new MonsterDef
        {
            type = "Infected", folder = "MutantCop", model = "MutantCop",
            gaits = new[]
            {
                new Gait { idle = B + "zombie idle", walk = B + "walking", run = A + "zombie run" },
                new Gait { idle = B + "zombie idle (2)", walk = A + "zombie walk", run = B + "zombie running" },
                new Gait { idle = B + "zombie scratch idle", walk = B + "walking (2)", run = A + "zombie run", mirror = true },
                new Gait { idle = B + "zombie idle (4)", walk = B + "walking", run = B + "zombie running", mirror = true },
            },
            attacks = new[] { (B + "zombie attack", 0.42f), (B + "zombie punching", 0.4f), (B + "zombie headbutt", 0.4f) },
            hits = Flinches, screams = new[] { A + "zombie scream" },
            height = 1.96f, headMultiplier = 3f, glow = new Color(1.2f, 1.2f, 1.2f), tint = new Color(0.92f, 0.9f, 0.88f), smoothness = 0.85f, eyes = new Color(1.6f, 1.7f, 1.2f), eyeSize = 0.014f,
        };

        /// <summary>Soldiers from the cordon: armoured, so the pistol is no longer enough.</summary>
        private static readonly MonsterDef Soldier = new MonsterDef
        {
            type = "Soldier", folder = "MutantSoldier", model = "MutantSoldier",
            gaits = new[]
            {
                new Gait { idle = B + "zombie idle (3)", walk = B + "walking (2)", run = "Stalker/Mutant@Zombie Running" },
                new Gait { idle = A + "zombie idle", walk = "Stalker/Mutant@Zombie Walk", run = A + "zombie run", mirror = true },
                new Gait { idle = B + "zombie idle", walk = B + "walking", run = B + "zombie running" },
            },
            attacks = new[] { (A + "zombie attack", 0.42f), (B + "zombie punching (2)", 0.4f), (B + "zombie attack", 0.42f) },
            hits = Flinches, screams = new[] { "Stalker/Mutant@Zombie Scream" },
            height = 2.04f, headMultiplier = 2f, glow = new Color(1.6f, 1.6f, 1.6f), tint = new Color(0.95f, 0.93f, 0.9f), smoothness = 0.9f, eyes = new Color(3f, 1.2f, 0.2f), eyeSize = 0.016f,
        };

        /// <summary>Fast and frail. Her scream brings everything nearby.</summary>
        private static readonly MonsterDef Howler = new MonsterDef
        {
            type = "Howler", folder = "MutantHowler", model = "MutantHowler",
            gaits = new[]
            {
                new Gait { idle = B + "zombie agonizing", walk = B + "walking (2)", run = A + "zombie run" },
                new Gait { idle = B + "zombie idle (2)", walk = A + "zombie walk", run = "Stalker/Mutant@Zombie Running", mirror = true },
            },
            attacks = new[] { (B + "zombie attack", 0.42f), (A + "zombie attack", 0.42f) },
            hits = Flinches, screams = new[] { A + "zombie scream", "Stalker/Mutant@Zombie Scream" },
            height = 1.86f, headMultiplier = 3f, glow = new Color(1.5f, 1.5f, 1.5f), tint = new Color(0.92f, 0.9f, 0.88f), smoothness = 0.9f, eyes = new Color(2.6f, 2.6f, 2.8f), eyeSize = 0.015f,
        };

        /// <summary>The shift foreman, or what the core made of him. Deepest level only.</summary>
        private static readonly MonsterDef Overseer = new MonsterDef
        {
            type = "Overseer", folder = "MutantForeman", model = "MutantForeman",
            gaits = new[]
            {
                new Gait { idle = C + "mutant breathing idle", walk = C + "mutant walking", run = C + "mutant run" },
                new Gait { idle = C + "mutant idle", walk = C + "mutant walking", run = C + "mutant run", mirror = true },
            },
            attacks = new[] { (C + "mutant swiping", 0.4f), (C + "mutant punch", 0.42f) },
            hits = Flinches, screams = new[] { C + "mutant roaring" },
            height = 2.55f, headMultiplier = 1.8f, glow = new Color(1.5f, 1.5f, 1.5f), tint = new Color(0.92f, 0.9f, 0.88f), smoothness = 0.9f, eyes = new Color(0.6f, 4f, 0.8f), eyeSize = 0.028f,
        };

        /// <summary>He kept the Ward's keys before the accident, and he still does his rounds. Can't be killed.</summary>
        private static readonly MonsterDef Warden = new MonsterDef
        {
            type = "Warden", folder = "MutantWarden", model = "MutantWarden",
            gaits = new[] { new Gait { idle = C + "mutant breathing idle", walk = C + "mutant walking", run = C + "mutant run" } },
            attacks = new[] { (C + "mutant swiping", 0.4f), (C + "mutant punch", 0.42f) },
            hits = Flinches, screams = new[] { C + "mutant roaring" },
            height = 2.8f, headMultiplier = 1f, glow = new Color(1.7f, 1.7f, 1.7f), tint = new Color(0.92f, 0.9f, 0.88f), smoothness = 0.74f, eyes = new Color(5f, 0.35f, 0.1f), eyeSize = 0.022f,
        };

        /// <summary>Not monsters: the policemen and soldiers who lie dead around the mine (see DeadWorker).</summary>
        private static readonly MonsterDef DeadPolice = new MonsterDef { type = "DeadPolice", folder = "Policeman", model = "Copzombie", height = 1.88f, tint = new Color(0.8f, 0.78f, 0.76f), smoothness = 0.3f };
        private static readonly MonsterDef DeadSoldier = new MonsterDef { type = "Officer", folder = "Officer", model = "Officer", height = 1.82f, tint = new Color(0.86f, 0.88f, 0.68f), smoothness = 0.3f };

        /// <summary>A dead soldier in the scene, standing, at his real size.</summary>
        internal static GameObject MakeSoldier() => Stand(DeadSoldier);

        /// <summary>The same for a policeman.</summary>
        internal static GameObject MakeOfficer() => Stand(DeadPolice);

        /// <summary>A living one, standing, at its real size: its eyes and sores glow.</summary>
        internal static GameObject MakeStanding(string type) => Stand(All.First(d => d.type == type));

        /// <summary>A dead monster, standing, at its real size: nothing on it glows any more, so nobody takes it for a living one.</summary>
        internal static GameObject MakeDead(string type)
        {
            GameObject go = Stand(All.First(d => d.type == type));
            foreach (SkinnedMeshRenderer smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                smr.sharedMaterials = smr.sharedMaterials.Select(Extinguished).ToArray();
            return go;
        }

        private static Material Extinguished(Material like)
        {
            string path = $"{Root}/Art/Materials/Dead_{like.name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(like); AssetDatabase.CreateAsset(m, path); }
            m.shader = like.shader;
            m.CopyPropertiesFromMaterial(like);
            m.SetColor("_EmissionColor", Color.black);
            m.DisableKeyword("_EMISSION");
            Color c = m.GetColor("_BaseColor") * 0.8f;
            c.a = 1f;
            m.SetColor("_BaseColor", c);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static GameObject Stand(MonsterDef def)
        {
            GameObject go = Object.Instantiate(ImportModel(def));
            float h = MeasureHeight(go);
            go.transform.localScale = Vector3.one * (h > 0.1f ? def.height / h : 1f);
            foreach (SkinnedMeshRenderer smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                smr.sharedMaterials = smr.sharedMaterials.Select(m => SkinMaterial(def, m)).ToArray();
            return go;
        }

        private static readonly MonsterDef[] All = { Stalker, Crawler, Brute, Infected, Soldier, Howler, Overseer, Warden };

        [MenuItem("Horror/Build Phase 9 Monsters", priority = 8)]
        [MenuItem("Tools/Horror/Build Phase 9 Monsters", priority = 8)]
        [MenuItem("Assets/Horror/Build Phase 9 Monsters", priority = 8)]
        public static void Build()
        {
            if (!Run()) return;
            EditorUtility.DisplayDialog(Title,
                "Done! The MainMenu scene is open - press Play.\n\n" +
                "The Crawler and Stalker are now real, animated monsters: they walk, run, claw and scream, " +
                "headshots still count, and they collapse as ragdolls when killed. The Stalker drops to a crawl " +
                "in the vent. The office apparition is a real figure now.\n\n" +
                "New: the BRUTE. It wakes up when you restore the lift power - and stands between you and the lift.\n\n" +
                "If you re-run an earlier phase builder, run this one again afterwards.",
                "OK");
        }

        /// <summary>Phases 6-9 without dialogs (later builders call this first). False if it stopped.</summary>
        internal static bool Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(Title, "Stop Play mode first, then run the builder again.", "OK");
                return false;
            }
            string downloads = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", "MixamoDownloads"));
            if (!Directory.Exists(downloads))
            {
                EditorUtility.DisplayDialog(Title, "Can't find the Mixamo files in:\n" + downloads, "OK");
                return false;
            }
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            if (enemyLayer < 0)
            {
                EditorUtility.DisplayDialog(Title, "The 'Enemy' layer is missing. Run the Phase 4 builder first.", "OK");
                return false;
            }
            if (!Phase8GraphicsBuilder.Run(out _, out _)) return false;

            try
            {
                EditorUtility.DisplayProgressBar(Title, "Importing the Mixamo models (first run takes a while)...", 0.1f);
                CopyDownloads(downloads);
                Dictionary<string, GameObject> prefabs = BuildPrefabs(enemyLayer);
                if (prefabs == null) return false;

                EditorUtility.DisplayProgressBar(Title, "Placing the monsters...", 0.8f);
                var scene = EditorSceneManager.OpenScene(Phase6GameLoopBuilder.GameScenePath, OpenSceneMode.Single);
                SwapEnemies(prefabs);
                ReplaceApparition();
                PlaceBrute(prefabs["Brute"]);
                Phase6GameLoopBuilder.AssignSaveIds();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                EditorSceneManager.OpenScene(Phase6GameLoopBuilder.MenuScenePath, OpenSceneMode.Single);
                AssetDatabase.SaveAssets();
                Debug.Log("[Phase 9] Monsters built: " + string.Join(", ", All.Select(d => d.type)) + ".");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
            return true;
        }

        /// <summary>One monster's prefab, without touching the others.</summary>
        internal static void One(string type)
        {
            CopyDownloads(Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", "MixamoDownloads")));
            BuildMonster(All.First(d => d.type == type), Data(type), UpperBodyMask(), LayerMask.NameToLayer("Enemy"));
        }

        private static Dictionary<string, GameObject> BuildPrefabs(int enemyLayer)
        {
            AvatarMask upper = UpperBodyMask();
            var prefabs = new Dictionary<string, GameObject>();
            foreach (MonsterDef def in All)
            {
                EditorUtility.DisplayProgressBar(Title, "Building the " + def.type + "...", 0.3f + prefabs.Count * 0.07f);
                GameObject prefab = BuildMonster(def, Data(def.type), upper, enemyLayer);
                if (prefab == null) return null;
                prefabs[def.type] = prefab;
            }
            return prefabs;
        }

        /// <summary>Only the monsters themselves, without the earlier phases or the scene (for tuning).</summary>
        public static void PrefabsOnly()
        {
            CopyDownloads(Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", "MixamoDownloads")));
            BuildPrefabs(LayerMask.NameToLayer("Enemy"));
            EditorUtility.ClearProgressBar();
            AssetDatabase.SaveAssets();
        }

        // ============================================================================
        // Import
        // ============================================================================

        /// <summary>Copies the downloads into the project (only new or changed files).</summary>
        private static void CopyDownloads(string downloads)
        {
            foreach (string folder in Folders)
            {
                string src = Path.Combine(downloads, folder);
                if (!Directory.Exists(src)) continue;
                string dst = ArtDir + "/" + folder;
                Directory.CreateDirectory(dst);
                foreach (string file in Directory.GetFiles(src, "*.fbx"))
                {
                    if (Path.GetFileName(file).StartsWith("Ch15_")) continue; // the pack's own copy of the model
                    string target = Path.Combine(dst, Path.GetFileName(file));
                    if (File.Exists(target) && new FileInfo(target).Length == new FileInfo(file).Length) continue;
                    File.Copy(file, target, true);
                }
            }
            AssetDatabase.Refresh();
        }

        private static string FbxPath(string folder, string file) => $"{ArtDir}/{folder}/{file}.fbx";

        /// <summary>The character: Humanoid rig, its own avatar, materials from the file, textures extracted.</summary>
        private static GameObject ImportModel(MonsterDef def)
        {
            string path = FbxPath(def.folder, def.model);
            if (!(AssetImporter.GetAtPath(path) is ModelImporter mi))
            {
                EditorUtility.DisplayDialog(Title, $"Missing model: {path}\n(from MixamoDownloads/{def.folder}/{def.model}.fbx)", "OK");
                return null;
            }
            if (mi.userData != ImportStamp)
            {
                mi.animationType = ModelImporterAnimationType.Human;
                mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                mi.importAnimation = false;
                mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                mi.generateMeshLods = def.model.StartsWith("Mutant") && def.folder == def.model; // fewer triangles far away
                mi.userData = ImportStamp;
                mi.SaveAndReimport();
            }
            Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault();
            if (avatar == null || !avatar.isValid || !avatar.isHuman)
            {
                MapMixamoBones(mi, path);
                avatar = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault();
                if (avatar == null || !avatar.isValid)
                    Debug.LogWarning($"[Phase 9] {def.type}: the humanoid avatar is still invalid - its animations may not play.");
            }

            string texDir = $"{ArtDir}/{def.folder}/Textures";
            if (!AssetDatabase.IsValidFolder(texDir))
            {
                AssetDatabase.CreateFolder($"{ArtDir}/{def.folder}", "Textures");
                mi.ExtractTextures(texDir);
                AssetDatabase.Refresh();
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { texDir }))
            {
                string tp = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(tp) is TextureImporter ti)) continue;
                bool normal = Path.GetFileNameWithoutExtension(tp).ToLower().Contains("normal");
                bool data = normal || tp.ToLower().Contains("specular");
                // One picture covers a whole mutant, so it may be larger.
                int size = Path.GetFileName(tp).StartsWith("Mutant") && tp.Contains("_diffuse") ? 4096 : 2048;
                TextureImporterType type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                if (ti.textureType == type && ti.sRGBTexture == !data && ti.maxTextureSize == size) continue;
                ti.textureType = type;
                ti.sRGBTexture = !data;
                ti.maxTextureSize = size;
                ti.anisoLevel = 4;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        private static readonly (string human, string mixamo)[] MixamoMap =
        {
            ("Hips", "Hips"), ("Spine", "Spine"), ("Chest", "Spine1"), ("UpperChest", "Spine2"), ("Neck", "Neck"), ("Head", "Head"),
            ("LeftShoulder", "LeftShoulder"), ("LeftUpperArm", "LeftArm"), ("LeftLowerArm", "LeftForeArm"), ("LeftHand", "LeftHand"),
            ("RightShoulder", "RightShoulder"), ("RightUpperArm", "RightArm"), ("RightLowerArm", "RightForeArm"), ("RightHand", "RightHand"),
            ("LeftUpperLeg", "LeftUpLeg"), ("LeftLowerLeg", "LeftLeg"), ("LeftFoot", "LeftFoot"), ("LeftToes", "LeftToeBase"),
            ("RightUpperLeg", "RightUpLeg"), ("RightLowerLeg", "RightLeg"), ("RightFoot", "RightFoot"), ("RightToes", "RightToeBase"),
        };

        /// <summary>
        /// Unity's automatic humanoid mapping fails on some Mixamo rigs (e.g. the Mutant's
        /// finger-less hands). Map the standard mixamorig bone names by hand instead.
        /// </summary>
        private static void MapMixamoBones(ModelImporter mi, string path)
        {
            // Read the skeleton's rest pose from a Generic import.
            mi.animationType = ModelImporterAnimationType.Generic;
            mi.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            mi.SaveAndReimport();
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Transform[] all = model.GetComponentsInChildren<Transform>(true);

            var humans = new List<HumanBone>();
            foreach (var (human, mixamo) in MixamoMap)
            {
                Transform t = all.FirstOrDefault(x => x.name == "mixamorig:" + mixamo || x.name.EndsWith(":" + mixamo) || x.name == mixamo);
                if (t == null) continue;
                var hb = new HumanBone { humanName = human, boneName = t.name };
                hb.limit.useDefaultValues = true;
                humans.Add(hb);
            }
            var skeleton = all.Select(t => new SkeletonBone
            {
                name = t.name, position = t.localPosition, rotation = t.localRotation, scale = t.localScale,
            }).ToArray();

            HumanDescription desc = mi.humanDescription;
            desc.human = humans.ToArray();
            desc.skeleton = skeleton;
            desc.upperArmTwist = 0.5f; desc.lowerArmTwist = 0.5f; desc.upperLegTwist = 0.5f; desc.lowerLegTwist = 0.5f;
            desc.armStretch = 0.05f; desc.legStretch = 0.05f; desc.feetSpacing = 0f;
            desc.hasTranslationDoF = false;

            mi.animationType = ModelImporterAnimationType.Human;
            mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            mi.humanDescription = desc;
            mi.SaveAndReimport();
            Debug.Log($"[Phase 9] Mapped {humans.Count} Mixamo bones by name for {Path.GetFileName(path)}.");
        }

        /// <summary>
        /// One animation file ("Folder/File") as a Humanoid clip. Its travel across the floor becomes root
        /// motion, which the Animator then ignores: the body stays over the agent, and the agent moves it.
        /// (Baked into the pose, the body walks off by itself and snaps back at every loop.)
        /// </summary>
        private static AnimationClip ImportClip(string spec, bool loop)
        {
            if (string.IsNullOrEmpty(spec)) return null;
            string path = $"{ArtDir}/{spec}.fbx", clipName = Path.GetFileName(spec);
            if (!(AssetImporter.GetAtPath(path) is ModelImporter mi))
            {
                Debug.LogWarning($"[Phase 9] Missing animation {path} - skipped.");
                return null;
            }
            string stamp = ImportStamp + ":" + clipName + ":" + loop;
            if (mi.userData != stamp)
            {
                mi.animationType = ModelImporterAnimationType.Human;
                mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                mi.materialImportMode = ModelImporterMaterialImportMode.None;
                mi.importAnimation = true;
                ModelImporterClipAnimation[] defaults = mi.defaultClipAnimations;
                if (defaults.Length > 0)
                {
                    ModelImporterClipAnimation c = defaults[0];
                    c.name = clipName;
                    c.loopTime = loop;
                    c.loopPose = loop;
                    c.lockRootRotation = true;
                    c.keepOriginalOrientation = true;
                    c.lockRootHeightY = true;
                    c.keepOriginalPositionY = true;
                    c.heightFromFeet = false;
                    c.lockRootPositionXZ = false;
                    c.keepOriginalPositionXZ = false; // measured from the body's middle
                    mi.clipAnimations = new[] { c };
                }
                mi.userData = stamp;
                mi.SaveAndReimport();
            }
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                .FirstOrDefault(c => !c.name.StartsWith("__preview__"));
        }

        // ============================================================================
        // Animator
        // ============================================================================

        private static AvatarMask UpperBodyMask()
        {
            string path = ArtDir + "/UpperBody.mask";
            var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(path);
            if (mask == null)
            {
                if (!AssetDatabase.IsValidFolder(ArtDir)) Directory.CreateDirectory(ArtDir);
                mask = new AvatarMask();
                AssetDatabase.CreateAsset(mask, path);
            }
            foreach (AvatarMaskBodyPart part in Enum.GetValues(typeof(AvatarMaskBodyPart)))
            {
                if (part == AvatarMaskBodyPart.LastBodyPart) continue;
                bool on = part == AvatarMaskBodyPart.Body || part == AvatarMaskBodyPart.Head ||
                          part == AvatarMaskBodyPart.LeftArm || part == AvatarMaskBodyPart.RightArm ||
                          part == AvatarMaskBodyPart.LeftFingers || part == AvatarMaskBodyPart.RightFingers ||
                          part == AvatarMaskBodyPart.LeftHandIK || part == AvatarMaskBodyPart.RightHandIK;
                mask.SetHumanoidBodyPartActive(part, on);
            }
            EditorUtility.SetDirty(mask);
            return mask;
        }

        /// <summary>The clips of one gait and how fast they really walk and run on this body (m/s).</summary>
        private class GaitClips
        {
            public AnimationClip idle, walk, run;
            public bool mirror;
            public float walkSpeed, runSpeed;
        }

        private class Clips
        {
            public GaitClips[] gaits;
            public GaitClips crawl;
            public (AnimationClip clip, float hit)[] attacks;
            public AnimationClip[] hits, screams;
        }

        private static GaitClips Import(Gait g, Animator body)
        {
            if (g == null) return null;
            var c = new GaitClips { idle = ImportClip(g.idle, true), walk = ImportClip(g.walk, true), run = ImportClip(g.run, true), mirror = g.mirror };
            c.walkSpeed = Mathf.Max(0.2f, GaitProbe.Travel(body, c.walk));
            c.runSpeed = Mathf.Max(c.walkSpeed + 0.2f, GaitProbe.Travel(body, c.run));
            return c;
        }

        /// <summary>
        /// States Locomotion0.., Attack0.., Hit0.. and, on the upper-body layer, Attack0.. and Scream0..:
        /// the body picks one of each. "Pace" plays the steps at the speed the monster really moves.
        /// </summary>
        private static AnimatorController BuildController(MonsterDef def, Clips clips, AvatarMask upper)
        {
            string path = $"{ArtDir}/{def.folder}/{def.type}.controller";
            AssetDatabase.DeleteAsset(path);
            AnimatorController c = AnimatorController.CreateAnimatorControllerAtPath(path);
            foreach (string p in new[] { "Speed", "Pace", "AttackSpeed", "HitSpeed" }) c.AddParameter(p, AnimatorControllerParameterType.Float);
            AnimatorControllerParameter[] ps = c.parameters;
            for (int i = 0; i < ps.Length; i++)
                if (ps[i].name != "Speed") ps[i].defaultFloat = 1f;
            c.parameters = ps;

            AnimatorStateMachine sm = c.layers[0].stateMachine;
            void Moves(string name, GaitClips g, bool crawl)
            {
                AnimatorState s = c.CreateBlendTreeInController(name, out BlendTree tree, 0);
                Fill(tree, (g.idle, 0f, crawl ? 0.12f : 1f), (g.walk, g.walkSpeed, 1f), (g.run, g.runSpeed, 1f));
                s.mirror = g.mirror;
                s.speedParameterActive = true;
                s.speedParameter = "Pace";
                if (sm.defaultState == null || name == "Locomotion0") sm.defaultState = s;
            }
            for (int i = 0; i < clips.gaits.Length; i++) Moves("Locomotion" + i, clips.gaits[i], def.allCrawl);
            if (clips.crawl != null && !def.allCrawl) Moves("Crawl", clips.crawl, true);
            for (int i = 0; i < clips.hits.Length; i++) State(sm, "Hit" + i, clips.hits[i], "HitSpeed");
            for (int i = 0; i < clips.attacks.Length; i++) State(sm, "Attack" + i, clips.attacks[i].clip, "AttackSpeed");

            if (def.attackUpperBody || clips.screams.Length > 0)
            {
                var usm = new AnimatorStateMachine { name = "Upper", hideFlags = HideFlags.HideInHierarchy };
                AssetDatabase.AddObjectToAsset(usm, c);
                AnimatorState empty = usm.AddState("Empty");
                usm.defaultState = empty;
                if (def.attackUpperBody)
                    for (int i = 0; i < clips.attacks.Length; i++) State(usm, "Attack" + i, clips.attacks[i].clip, "AttackSpeed");
                for (int i = 0; i < clips.screams.Length; i++) State(usm, "Scream" + i, clips.screams[i], null);
                c.AddLayer(new AnimatorControllerLayer
                {
                    name = "Upper", stateMachine = usm, avatarMask = upper, defaultWeight = 0f,
                    blendingMode = AnimatorLayerBlendingMode.Override,
                });
            }
            EditorUtility.SetDirty(c);
            return c;
        }

        private static void Fill(BlendTree tree, params (AnimationClip clip, float threshold, float timeScale)[] children)
        {
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            foreach (var ch in children) tree.AddChild(ch.clip, ch.threshold);
            ChildMotion[] motions = tree.children;
            for (int i = 0; i < motions.Length; i++) motions[i].timeScale = children[i].timeScale;
            tree.children = motions;
        }

        private static AnimatorState State(AnimatorStateMachine sm, string name, AnimationClip clip, string speedParam)
        {
            AnimatorState s = sm.AddState(name);
            s.motion = clip;
            s.writeDefaultValues = true;
            if (speedParam != null)
            {
                s.speedParameterActive = true;
                s.speedParameter = speedParam;
            }
            return s;
        }

        // ============================================================================
        // Prefab
        // ============================================================================

        private static GameObject BuildMonster(MonsterDef def, EnemyData data, AvatarMask upper, int enemyLayer)
        {
            GameObject modelAsset = ImportModel(def);
            if (modelAsset == null) return null;

            // --- Root: same components as the Phase 4 enemies
            var root = new GameObject(def.type);
            var agent = root.AddComponent<NavMeshAgent>();
            agent.enabled = false;
            root.AddComponent<Health>();
            var perception = root.AddComponent<EnemyPerception>();
            var brain = root.AddComponent<EnemyBrain>();

            // --- Model, scaled to its target height
            var model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset, root.transform);
            model.name = "Model";
            float height = MeasureHeight(model);
            model.transform.localScale = Vector3.one * (height > 0.1f ? def.height / height : 1f);
            var animator = model.GetComponent<Animator>();
            if (animator == null) animator = model.AddComponent<Animator>();
            // Measuring poses the body: remember how it stood.
            Transform[] joints = model.GetComponentsInChildren<Transform>(true);
            var stood = joints.Select(t => (t.localPosition, t.localRotation, t.localScale)).ToArray();
            var clips = new Clips
            {
                gaits = def.gaits.Select(g => Import(g, animator)).ToArray(),
                crawl = Import(def.crawl, animator),
                attacks = def.attacks.Select(a => (ImportClip(a.file, false), a.hit)).ToArray(),
                hits = def.hits.Select(h => ImportClip(h, false)).ToArray(),
                screams = def.screams.Select(h => ImportClip(h, false)).ToArray(),
            };
            Debug.Log($"[Phase 9] {def.type}: walks at {data.walkSpeed:0.0} ({string.Join(", ", clips.gaits.Select(g => g.walkSpeed.ToString("0.00")))}), " +
                      $"runs at {data.runSpeed:0.0} ({string.Join(", ", clips.gaits.Select(g => g.runSpeed.ToString("0.00")))})");
            for (int i = 0; i < joints.Length; i++)
            {
                joints[i].SetLocalPositionAndRotation(stood[i].localPosition, stood[i].localRotation);
                joints[i].localScale = stood[i].localScale;
            }
            animator.runtimeAnimatorController = BuildController(def, clips, upper);
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            foreach (SkinnedMeshRenderer smr in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                smr.sharedMaterials = smr.sharedMaterials.Select(m => SkinMaterial(def, m)).ToArray();
                smr.updateWhenOffscreen = false;
            }

            var bones = new Bones(animator, model.transform);
            if (bones.hips == null || bones.head == null)
            {
                Object.DestroyImmediate(root);
                EditorUtility.DisplayDialog(Title, $"The {def.type} model has no humanoid skeleton. Was it downloaded as 'FBX for Unity' with skin?", "OK");
                return null;
            }

            // --- Hitboxes on the skeleton; the same bodies become the ragdoll on death
            Rigidbody hips = Part(bones.hips, null, bones.spine ?? bones.chest, 0.16f, 1f, 12f, 0f, 0f, sphere: true);
            Rigidbody chest = Part(bones.chest ?? bones.spine, hips, bones.neck ?? bones.head, 0.17f, 1f, 10f, 15f, 20f);
            Rigidbody head = HeadPart(bones.head, chest, def.headMultiplier);
            Rigidbody lua = Part(bones.leftUpperArm, chest, bones.leftLowerArm, 0.06f, 0.8f, 3f, 30f, 70f);
            Part(bones.leftLowerArm, lua, bones.leftHand, 0.05f, 0.8f, 2f, 10f, 80f);
            Rigidbody rua = Part(bones.rightUpperArm, chest, bones.rightLowerArm, 0.06f, 0.8f, 3f, 30f, 70f);
            Part(bones.rightLowerArm, rua, bones.rightHand, 0.05f, 0.8f, 2f, 10f, 80f);
            Rigidbody lul = Part(bones.leftUpperLeg, hips, bones.leftLowerLeg, 0.08f, 0.8f, 6f, 20f, 50f);
            Part(bones.leftLowerLeg, lul, bones.leftFoot, 0.065f, 0.8f, 4f, 10f, 70f);
            Rigidbody rul = Part(bones.rightUpperLeg, hips, bones.rightLowerLeg, 0.08f, 0.8f, 6f, 20f, 50f);
            Part(bones.rightLowerLeg, rul, bones.rightFoot, 0.065f, 0.8f, 4f, 10f, 70f);

            // --- Glowing eyes and the perception eye (both ride on the head bone)
            Vector3 headPos = bones.head.position;
            Vector3 fwd = root.transform.forward, upv = Vector3.up, right = root.transform.right;
            float s = def.height / 1.8f;
            Material eyeMat = EyeMaterial(def);
            foreach (float side in new[] { -1f, 1f })
            {
                GameObject eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.DestroyImmediate(eye.GetComponent<Collider>());
                eye.name = side < 0 ? "Eye_L" : "Eye_R";
                // Newer models have eye bones, a little behind the surface.
                Transform socket = bones.head.Cast<Transform>().FirstOrDefault(t => t.name.EndsWith(side < 0 ? "LeftEye" : "RightEye"));
                eye.transform.position = socket != null && socket.name.StartsWith("mixamorig") ? socket.position + fwd * 0.026f * s : headPos + (upv * 0.085f + fwd * 0.105f + right * 0.032f * side) * s;
                eye.transform.localScale = Vector3.one * def.eyeSize * s;
                eye.transform.SetParent(bones.head, true);
                var r = eye.GetComponent<MeshRenderer>();
                r.sharedMaterial = eyeMat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            var sight = new GameObject("Sight").transform;
            sight.SetPositionAndRotation(headPos + (upv * 0.08f + fwd * 0.08f) * s, root.transform.rotation);
            sight.SetParent(bones.head, true);

            // --- Body driver, audio, ragdoll, fear
            var body = root.AddComponent<EnemyAnimatorBody>();
            Phase6GameLoopBuilder.Set(body, ("animator", animator), ("attackUpperBody", def.attackUpperBody), ("alwaysCrawls", def.allCrawl),
                ("crawlUnderLowCeilings", def.crawlUnderLowCeilings), ("standingHeight", data.agentHeight), ("ceilingMask", 1));
            var so = new SerializedObject(body);
            void List<T>(string field, IEnumerable<T> values, Action<SerializedProperty, T> write)
            {
                T[] all = values.ToArray();
                SerializedProperty list = so.FindProperty(field);
                list.arraySize = all.Length;
                for (int i = 0; i < all.Length; i++) write(list.GetArrayElementAtIndex(i), all[i]);
            }
            List("gaits", clips.gaits, (p, g) => p.vector2Value = new Vector2(g.walkSpeed, g.runSpeed));
            if (clips.crawl != null) so.FindProperty("crawlGait").vector2Value = new Vector2(clips.crawl.walkSpeed, clips.crawl.runSpeed);
            List("attackClips", clips.attacks, (p, x) => p.objectReferenceValue = x.clip);
            List("attackHits", clips.attacks, (p, x) => p.floatValue = x.hit);
            List("hitClips", clips.hits, (p, x) => p.objectReferenceValue = x);
            List("screamClips", clips.screams, (p, x) => p.objectReferenceValue = x);
            so.ApplyModifiedPropertiesWithoutUndo();

            var voice = bones.head.gameObject.AddComponent<AudioSource>();
            var feet = root.AddComponent<AudioSource>();
            var enemyAudio = root.AddComponent<EnemyAudio>();
            Phase6GameLoopBuilder.Set(enemyAudio, ("voice", voice), ("feet", feet));

            var ragdoll = root.AddComponent<EnemyRagdoll>();
            Phase6GameLoopBuilder.Set(ragdoll, ("bodyRoot", bones.hips));

            var fear = root.AddComponent<FearSource>();
            Phase6GameLoopBuilder.Set(fear, ("radius", data.fearRadius), ("fearPerSecond", data.fearPerSecond), ("requireLineOfSight", true));

            int player = LayerMask.NameToLayer("Player"), corpse = LayerMask.NameToLayer("Corpse");
            int worldMask = ~((1 << Mathf.Max(player, 0)) | (1 << 2) | (1 << enemyLayer) | (corpse >= 0 ? 1 << corpse : 0));
            Phase6GameLoopBuilder.Set(perception, ("eye", sight), ("occlusionMask", worldMask));
            Phase6GameLoopBuilder.Set(brain, ("data", data), ("enemyAudio", enemyAudio), ("body", body),
                ("ragdoll", ragdoll), ("fearSource", fear));

            if (def == Warden)
            {
                var belt = new GameObject("Keys").AddComponent<AudioSource>();
                belt.transform.SetParent(bones.hips, false);
                belt.playOnAwake = false; belt.spatialBlend = 1f; belt.minDistance = 2.5f; belt.maxDistance = 24f; belt.rolloffMode = AudioRolloffMode.Linear; belt.dopplerLevel = 0f;
                var hunter = root.AddComponent<Hunter>();
                Phase6GameLoopBuilder.Set(hunter, ("keys", belt), ("knockClip", HorrorSounds.Clip("Knocks_2")));
                Phase6GameLoopBuilder.SetArray(hunter, "keyClips", HorrorSounds.Clips("Keys"));
                // Taller than any door in the mine.
                var duck = root.AddComponent<DoorDuck>();
                Phase6GameLoopBuilder.SetArray(duck, "spine", new Object[] { animator.GetBoneTransform(HumanBodyBones.Spine), animator.GetBoneTransform(HumanBodyBones.Chest), animator.GetBoneTransform(HumanBodyBones.UpperChest) });
                Phase6GameLoopBuilder.Set(duck, ("head", bones.head), ("headTop", 0.34f));
                // Runs like something heavy, not like a scaled-up person.
                var step = root.AddComponent<HeavyStep>();
                Phase6GameLoopBuilder.Set(step, ("animator", animator));
                Phase6GameLoopBuilder.SetArray(step, "feet", new Object[] { animator.GetBoneTransform(HumanBodyBones.LeftFoot), animator.GetBoneTransform(HumanBodyBones.RightFoot), animator.GetBoneTransform(HumanBodyBones.LeftToes), animator.GetBoneTransform(HumanBodyBones.RightToes) });
            }
            model.transform.SetLocalPositionAndRotation(Vector3.up * def.lift, Quaternion.Euler(-def.pitch, 0f, 0f));
            SetLayer(root, enemyLayer);
            if (!AssetDatabase.IsValidFolder(PrefabDir)) Directory.CreateDirectory(PrefabDir);
            AssetDatabase.Refresh();
            string prefabPath = $"{PrefabDir}/{def.type}.prefab";
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            // The animator controller was made anew. If the prefab's file did not change, Unity would keep the old, deleted one.
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(prefabPath, ImportAssetOptions.ForceUpdate);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab.GetComponentInChildren<Animator>(true).runtimeAnimatorController == null)
                throw new System.InvalidOperationException($"{def.type} has no animations.");
            return prefab;
        }

        private static float MeasureHeight(GameObject model)
        {
            var renderers = model.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return 0f;
            Bounds b = renderers[0].bounds;
            foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
            return b.size.y;
        }

        /// <summary>A capsule (or sphere) collider along a bone, a kinematic rigidbody, a hitbox and a ragdoll joint.</summary>
        private static Rigidbody Part(Transform bone, Rigidbody parent, Transform end, float radius, float multiplier, float mass,
            float twist, float swing, bool sphere = false)
        {
            if (bone == null) return parent;
            float scale = Mathf.Max(bone.lossyScale.x, 0.0001f);
            if (sphere || end == null)
            {
                var sc = bone.gameObject.AddComponent<SphereCollider>();
                sc.radius = radius / scale;
                sc.center = end != null ? bone.InverseTransformPoint(Vector3.Lerp(bone.position, end.position, 0.3f)) : Vector3.zero;
            }
            else
            {
                Vector3 local = bone.InverseTransformPoint(end.position);
                var cc = bone.gameObject.AddComponent<CapsuleCollider>();
                Vector3 a = new Vector3(Mathf.Abs(local.x), Mathf.Abs(local.y), Mathf.Abs(local.z));
                cc.direction = a.x > a.y && a.x > a.z ? 0 : a.y > a.z ? 1 : 2;
                cc.center = local * 0.5f;
                cc.radius = radius / scale;
                cc.height = local.magnitude + cc.radius * 2f;
            }
            var rb = bone.gameObject.AddComponent<Rigidbody>();
            rb.mass = mass;
            rb.isKinematic = true;
            rb.linearDamping = 0.2f;
            rb.angularDamping = 1f;
            Phase6GameLoopBuilder.Set(bone.gameObject.AddComponent<Hitbox>(), ("damageMultiplier", multiplier));
            if (parent != null) Joint(bone, parent, twist, swing);
            return rb;
        }

        private static Rigidbody HeadPart(Transform head, Rigidbody parent, float multiplier)
        {
            float scale = Mathf.Max(head.lossyScale.x, 0.0001f);
            var sc = head.gameObject.AddComponent<SphereCollider>();
            sc.radius = 0.12f / scale;
            sc.center = head.InverseTransformPoint(head.position + Vector3.up * 0.09f * (scale / Mathf.Max(scale, 0.0001f)));
            var rb = head.gameObject.AddComponent<Rigidbody>();
            rb.mass = 5f;
            rb.isKinematic = true;
            Phase6GameLoopBuilder.Set(head.gameObject.AddComponent<Hitbox>(), ("damageMultiplier", multiplier));
            if (parent != null) Joint(head, parent, 25f, 35f);
            return rb;
        }

        private static void Joint(Transform bone, Rigidbody parent, float twist, float swing)
        {
            var j = bone.gameObject.AddComponent<CharacterJoint>();
            j.connectedBody = parent;
            j.enableProjection = true;
            j.lowTwistLimit = new SoftJointLimit { limit = -twist };
            j.highTwistLimit = new SoftJointLimit { limit = twist };
            j.swing1Limit = new SoftJointLimit { limit = swing };
            j.swing2Limit = new SoftJointLimit { limit = swing * 0.5f };
        }

        /// <summary>The humanoid bones, from the avatar or, failing that, Mixamo's bone names.</summary>
        private class Bones
        {
            public Transform hips, spine, chest, neck, head;
            public Transform leftUpperArm, leftLowerArm, leftHand, rightUpperArm, rightLowerArm, rightHand;
            public Transform leftUpperLeg, leftLowerLeg, leftFoot, rightUpperLeg, rightLowerLeg, rightFoot;

            public Bones(Animator a, Transform model)
            {
                Transform B(HumanBodyBones b, string mixamo)
                {
                    Transform t = a != null && a.isHuman ? a.GetBoneTransform(b) : null;
                    return t != null ? t : model.GetComponentsInChildren<Transform>(true)
                        .FirstOrDefault(x => x.name == "mixamorig:" + mixamo || x.name.EndsWith(":" + mixamo) || x.name == mixamo);
                }
                hips = B(HumanBodyBones.Hips, "Hips");
                spine = B(HumanBodyBones.Spine, "Spine");
                chest = B(HumanBodyBones.UpperChest, "Spine2") ?? B(HumanBodyBones.Chest, "Spine1");
                neck = B(HumanBodyBones.Neck, "Neck");
                head = B(HumanBodyBones.Head, "Head");
                leftUpperArm = B(HumanBodyBones.LeftUpperArm, "LeftArm");
                leftLowerArm = B(HumanBodyBones.LeftLowerArm, "LeftForeArm");
                leftHand = B(HumanBodyBones.LeftHand, "LeftHand");
                rightUpperArm = B(HumanBodyBones.RightUpperArm, "RightArm");
                rightLowerArm = B(HumanBodyBones.RightLowerArm, "RightForeArm");
                rightHand = B(HumanBodyBones.RightHand, "RightHand");
                leftUpperLeg = B(HumanBodyBones.LeftUpperLeg, "LeftUpLeg");
                leftLowerLeg = B(HumanBodyBones.LeftLowerLeg, "LeftLeg");
                leftFoot = B(HumanBodyBones.LeftFoot, "LeftFoot");
                rightUpperLeg = B(HumanBodyBones.RightUpperLeg, "RightUpLeg");
                rightLowerLeg = B(HumanBodyBones.RightLowerLeg, "RightLeg");
                rightFoot = B(HumanBodyBones.RightFoot, "RightFoot");
            }
        }

        // ============================================================================
        // Materials
        // ============================================================================

        /// <summary>A darker, wetter URP Lit version of one of the model's materials.</summary>
        private static Material SkinMaterial(MonsterDef def, Material source)
        {
            if (source == null) return null;
            string dir = $"{ArtDir}/{def.folder}/Materials";
            if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder($"{ArtDir}/{def.folder}", "Materials");
            string safe = new string(source.name.Select(ch => char.IsLetterOrDigit(ch) ? ch : '_').ToArray());
            string path = $"{dir}/M_{def.type}_{safe}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }

            string texDir = $"{ArtDir}/{def.folder}/Textures";
            Texture baseTex = Tex(source, "_BaseMap", "_MainTex") ?? FindTexture(texDir, source.name, "diffuse");
            Texture normal = Tex(source, "_BumpMap", "_NormalMap") ?? FindTexture(texDir, source.name, "normal");
            // Only the material whose diffuse has a matching _glow map (skeletonZombie_diffuse -> skeletonZombie_glow).
            Texture glow = null;
            if (baseTex != null)
            {
                string glowPath = $"{texDir}/{baseTex.name.Replace("diffuse", "glow")}.png";
                if (glowPath != $"{texDir}/{baseTex.name}.png") glow = AssetDatabase.LoadAssetAtPath<Texture2D>(glowPath);
            }

            m.SetTexture("_BaseMap", baseTex);
            m.SetColor("_BaseColor", def.tint);
            m.SetFloat("_Smoothness", def.smoothness);
            m.SetFloat("_Metallic", 0f);
            // The mutants' pictures carry how wet each spot is in their alpha channel.
            bool painted = baseTex != null && baseTex.name.StartsWith("Mutant") && baseTex.name.EndsWith("_diffuse");
            m.SetFloat("_SmoothnessTextureChannel", painted ? 1f : 0f);
            if (painted) m.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A"); else m.DisableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
            m.SetTexture("_BumpMap", normal);
            m.SetFloat("_BumpScale", 1.3f);
            if (normal != null) m.EnableKeyword("_NORMALMAP"); else m.DisableKeyword("_NORMALMAP");
            if (glow != null && def.glow != Color.black)
            {
                m.SetTexture("_EmissionMap", glow);
                m.SetColor("_EmissionColor", def.glow);
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
            }
            else
            {
                m.SetColor("_EmissionColor", Color.black);
                m.DisableKeyword("_EMISSION");
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Texture Tex(Material m, params string[] props)
        {
            foreach (string p in props)
                if (m.HasProperty(p) && m.GetTexture(p) != null) return m.GetTexture(p);
            return null;
        }

        /// <summary>"parasiteZombie_body" + "diffuse" -> parasiteZombie_body_diffuse, else the closest match.</summary>
        private static Texture2D FindTexture(string dir, string materialName, string kind)
        {
            if (!AssetDatabase.IsValidFolder(dir)) return null;
            var all = AssetDatabase.FindAssets("t:Texture2D", new[] { dir })
                .Select(g => AssetDatabase.GUIDToAssetPath(g))
                .Where(p => Path.GetFileNameWithoutExtension(p).ToLower().Contains(kind)).ToList();
            if (all.Count == 0) return null;
            string mat = materialName.ToLower();
            string best = all.FirstOrDefault(p => Path.GetFileNameWithoutExtension(p).ToLower() == mat + "_" + kind)
                          ?? all.FirstOrDefault(p => Path.GetFileNameWithoutExtension(p).ToLower().StartsWith(mat))
                          ?? all.OrderBy(p => p.Length).First();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(best);
        }

        private static Material EyeMaterial(MonsterDef def)
        {
            string path = $"{ArtDir}/{def.folder}/Materials/M_{def.type}_EyeGlow.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", def.eyes);
            EditorUtility.SetDirty(m);
            return m;
        }

        // ============================================================================
        // Data
        // ============================================================================

        private static EnemyData Data(string type)
        {
            string path = $"{DataDir}/{type}.asset";
            var d = AssetDatabase.LoadAssetAtPath<EnemyData>(path);
            if (d != null) return d;
            d = ScriptableObject.CreateInstance<EnemyData>();
            if (type == "Brute") BruteDefaults(d);
            if (type == "Infected" || type == "Soldier" || type == "Howler" || type == "Overseer" || type == "Warden") EditorUtility.CopySerialized(AssetDatabase.LoadAssetAtPath<EnemyData>($"{DataDir}/{(type == "Overseer" || type == "Warden" ? "Brute" : "Stalker")}.asset"), d);
            NewDefaults(d, type);
            AssetDatabase.CreateAsset(d, path);
            return d;
        }

        /// <summary>
        /// How hard the phase 22 monsters are, easiest first: Infected (three pistol rounds, slow), Howler
        /// (frail, fast, calls others), Soldier (armoured), Overseer (more than a Brute).
        /// </summary>
        private static void NewDefaults(EnemyData d, string type)
        {
            switch (type)
            {
                case "Infected":
                    d.maxHealth = 55f; d.walkSpeed = 0.7f; d.runSpeed = 2.1f; d.acceleration = 6f; d.angularSpeed = 200f; d.agentHeight = 1.8f;
                    d.watchedSpeedMultiplier = 1f; d.attackRange = 1.45f; d.attackDamage = 9f; d.attackWindup = 0.75f; d.attackRecovery = 0.8f; d.attackCooldown = 1.1f;
                    d.staggerDamage = 22f; d.staggerDuration = 0.7f; d.staggerCooldown = 1.4f; d.sightRange = 10f; d.awarenessGain = 0.8f; d.fearRadius = 7f; d.fearPerSecond = 8f; d.stepLength = 0.75f;
                    break;
                case "Howler":
                    d.maxHealth = 90f; d.walkSpeed = 0.9f; d.runSpeed = 4.5f; d.acceleration = 12f; d.angularSpeed = 420f; d.agentHeight = 1.7f;
                    d.watchedSpeedMultiplier = 1f; d.attackRange = 1.4f; d.attackDamage = 16f; d.attackWindup = 0.45f; d.attackRecovery = 0.5f; d.attackCooldown = 0.7f;
                    d.staggerDamage = 25f; d.staggerDuration = 0.6f; d.staggerCooldown = 1.5f; d.hearingMultiplier = 1.5f; d.fearRadius = 12f; d.fearPerSecond = 14f; d.stepLength = 1.1f; d.callForHelpRadius = 18f;
                    break;
                case "Soldier":
                    d.maxHealth = 260f; d.walkSpeed = 0.9f; d.runSpeed = 3.4f; d.acceleration = 8f; d.angularSpeed = 260f; d.agentHeight = 1.9f;
                    d.watchedSpeedMultiplier = 1f; d.attackRange = 1.55f; d.attackDamage = 24f; d.attackWindup = 0.6f; d.attackRecovery = 0.6f; d.attackCooldown = 0.8f;
                    d.staggerDamage = 60f; d.staggerDuration = 0.6f; d.staggerCooldown = 2.5f; d.fearRadius = 9f; d.fearPerSecond = 12f; d.stepLength = 1f;
                    break;
                case "Overseer":
                    d.maxHealth = 900f; d.walkSpeed = 1.2f; d.runSpeed = 4f; d.attackDamage = 50f; d.attackWindup = 0.7f; d.attackCooldown = 0.9f;
                    d.staggerDamage = 140f; d.staggerCooldown = 6f; d.fearRadius = 15f; d.fearPerSecond = 20f;
                    break;
                case "Warden":
                    d.maxHealth = 1000f; d.walkSpeed = 1.45f; d.runSpeed = 4.2f; d.acceleration = 9f; d.angularSpeed = 260f; d.agentHeight = 2.2f; d.agentRadius = 0.42f;
                    d.attackRange = 2.7f; d.attackDamage = 45f; d.attackWindup = 0.65f; d.attackRecovery = 1f; d.attackCooldown = 1.3f; d.attackReach = 0.2f; d.lungeDistance = 0f;
                    d.staggerDamage = 130f; d.staggerDuration = 0.9f; d.staggerCooldown = 9f; d.staggerKnockback = 0.05f;
                    d.sightRange = 14f; d.hearingMultiplier = 1.2f; d.loseSightTime = 5f; d.trackingGrace = 0.9f; d.searchDuration = 22f; d.searchRadius = 9f;
                    d.idleTime = new Vector2(0.6f, 2.5f); d.wanderRadius = 14f; d.fearRadius = 14f; d.fearPerSecond = 15f; d.canOpenDoors = true; d.doorBreakTime = 2.4f; d.checksLockers = true;
                    break;
                default: return;
            }
            d.displayName = type;
        }

        /// <summary>Slow, huge, takes a magazine to drop; hits like a truck. Shares the Stalker's voice for now.</summary>
        private static void BruteDefaults(EnemyData d)
        {
            d.displayName = "Brute";
            d.maxHealth = 450f;
            d.walkSpeed = 1.0f; d.runSpeed = 3.5f; d.acceleration = 8f; d.angularSpeed = 220f;
            d.agentRadius = 0.45f; d.agentHeight = 2.2f;
            d.watchedSpeedMultiplier = 1f;

            d.sightRange = 12f; d.sightAngle = 100f; d.darkSightMultiplier = 0.5f;
            d.flashlightSightBonus = 5f; d.crouchSightMultiplier = 0.7f; d.proximityRadius = 1.6f;
            d.flashlightNoticeRange = 12f;
            d.awarenessGain = 1.1f; d.awarenessDecay = 0.12f; d.suspiciousAwareness = 0.3f;

            d.hearingMultiplier = 1.3f; d.occludedHearingMultiplier = 0.6f; d.urgentNoiseLoudness = 0.4f; d.noiseAwareness = 0.3f;

            d.idleTime = new Vector2(2f, 5f); d.wanderRadius = 8f; d.investigateLookTime = 3f;
            d.repathInterval = 0.3f; d.trackingGrace = 1.2f; d.loseSightTime = 6f;
            d.searchDuration = 20f; d.searchRadius = 8f;

            d.attackRange = 2f; d.attackDamage = 45f; d.attackWindup = 0.8f; d.attackRecovery = 0.8f;
            d.attackCooldown = 1.2f; d.attackAngle = 100f; d.attackReach = 0.8f; d.lungeDistance = 0.4f; d.attackForce = 9f;

            d.staggerDamage = 90f; d.staggerDuration = 0.8f; d.staggerCooldown = 4f; d.staggerKnockback = 0.15f;
            d.deathForceMultiplier = 1.5f;
            d.fearRadius = 11f; d.fearPerSecond = 16f; d.chaseFearMultiplier = 2.2f;

            d.voiceVolume = 1f; d.footstepVolume = 0.9f; d.idleSoundInterval = new Vector2(16f, 36f);
            d.alertCooldown = 10f; d.stepLength = 1.6f; d.audioMinDistance = 2.5f; d.audioMaxDistance = 35f;

            var stalker = AssetDatabase.LoadAssetAtPath<EnemyData>($"{DataDir}/Stalker.asset");
            if (stalker != null)
            {
                d.idleClips = stalker.idleClips; d.alertClips = stalker.alertClips; d.attackClips = stalker.attackClips;
                d.hurtClips = stalker.hurtClips; d.deathClips = stalker.deathClips; d.footstepClips = stalker.footstepClips;
            }
        }

        // ============================================================================
        // Scene
        // ============================================================================

        /// <summary>Replaces each old (primitive) enemy with the new prefab, keeping its place, patrol and settings.</summary>
        private static void SwapEnemies(Dictionary<string, GameObject> prefabs)
        {
            foreach (EnemyBrain old in Object.FindObjectsByType<EnemyBrain>(FindObjectsInactive.Include))
            {
                if (EditorUtility.IsPersistent(old)) continue;
                if (old.transform.parent != null && old.transform.parent.name == "Phase9_Content") continue;
                string type = old.Data != null ? old.Data.displayName : old.name;
                if (!prefabs.TryGetValue(type, out GameObject prefab)) continue;
                GameObject source = PrefabUtility.GetCorrespondingObjectFromSource(old.gameObject);
                if (source == prefab) continue; // already the new one

                Swap(old, prefab);
            }
        }

        /// <summary>Puts another kind of monster in this one's place, for the later phases.</summary>
        internal static void Swap(EnemyBrain old, string type) => Swap(old, AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/{type}.prefab"));

        private static void Swap(EnemyBrain old, GameObject prefab)
        {
                var oldSo = new SerializedObject(old);
                bool wanders = oldSo.FindProperty("wanders").boolValue;
                SerializedProperty patrol = oldSo.FindProperty("patrolPoints");
                var points = new Object[patrol.arraySize];
                for (int i = 0; i < points.Length; i++) points[i] = patrol.GetArrayElementAtIndex(i).objectReferenceValue;

                Transform t = old.transform;
                var fresh = (GameObject)PrefabUtility.InstantiatePrefab(prefab, t.parent);
                fresh.name = old.name;
                fresh.transform.SetPositionAndRotation(t.position, t.rotation);
                fresh.transform.SetSiblingIndex(t.GetSiblingIndex());
                fresh.SetActive(old.gameObject.activeSelf);
                var brain = fresh.GetComponent<EnemyBrain>();
                Phase6GameLoopBuilder.Set(brain, ("wanders", wanders));
                Phase6GameLoopBuilder.SetArray(brain, "patrolPoints", points);
                Phase6GameLoopBuilder.Redirect(old.gameObject, fresh); // puzzles and waves that wake it
                Object.DestroyImmediate(old.gameObject);
        }

        /// <summary>The office look-at scare: a real figure, mid-scream, instead of the capsule.</summary>
        private static void ReplaceApparition()
        {
            Transform content = GameObject.Find("Phase5_Content")?.transform;
            Transform figure = content != null ? content.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == "Apparition") : null;
            if (figure == null) return;
            for (int i = figure.childCount - 1; i >= 0; i--) Object.DestroyImmediate(figure.GetChild(i).gameObject);

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath(Stalker.folder, Stalker.model));
            AnimationClip scream = ImportClip(Stalker.screams[0], false);
            if (model == null) return;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(model, figure);
            go.name = "Figure";
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            float h = MeasureHeight(go);
            go.transform.localScale = Vector3.one * (h > 0.1f ? Stalker.height / h : 1f);
            foreach (SkinnedMeshRenderer smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                smr.sharedMaterials = smr.sharedMaterials.Select(m => SkinMaterial(Stalker, m)).ToArray();

            var animator = go.GetComponent<Animator>() ?? go.AddComponent<Animator>();
            string path = $"{ArtDir}/{Stalker.folder}/Apparition.controller";
            AssetDatabase.DeleteAsset(path);
            AnimatorController c = AnimatorController.CreateAnimatorControllerAtPath(path);
            AnimatorState s = c.layers[0].stateMachine.AddState("Scream");
            s.motion = scream;
            s.speed = 1.4f;
            c.layers[0].stateMachine.defaultState = s;
            animator.runtimeAnimatorController = c;
            animator.applyRootMotion = false;
        }

        /// <summary>The Brute waits, switched off, near the lift; the power console wakes it.</summary>
        private static void PlaceBrute(GameObject prefab)
        {
            GameObject old = GameObject.Find("Phase9_Content");
            if (old != null) Object.DestroyImmediate(old);
            var root = new GameObject("Phase9_Content").transform;

            var brute = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
            brute.name = "Brute";
            brute.transform.SetPositionAndRotation(new Vector3(0.4f, 0f, 30.2f), Quaternion.Euler(0f, 180f, 0f));
            Phase6GameLoopBuilder.Set(brute.GetComponent<EnemyBrain>(), ("wanders", true));
            brute.SetActive(false);

            var console = GameObject.Find("Phase6_Content")?.transform.Find("PowerConsole")?.GetComponent<InteractableEvent>();
            if (console == null)
            {
                Debug.LogWarning("[Phase 9] PowerConsole not found - the Brute will stay asleep.");
                return;
            }
            UnityEvent onInteract = Phase6GameLoopBuilder.GetEvent(console, "onInteract");
            if (onInteract == null) return;
            UnityEventTools.AddBoolPersistentListener(onInteract, brute.SetActive, true);
            EditorUtility.SetDirty(console);
        }

        private static void SetLayer(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform) SetLayer(child.gameObject, layer);
        }
    }
}
