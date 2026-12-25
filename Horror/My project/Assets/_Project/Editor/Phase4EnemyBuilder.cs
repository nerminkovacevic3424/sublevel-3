using System.IO;
using HorrorGame.AI;
using HorrorGame.Combat;
using HorrorGame.Fear;
using HorrorGame.Lighting;
using HorrorGame.Player;
using HorrorGame.Weapons;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// One-click setup for Phase 4: menu Assets > Horror > Build Phase 4 Enemies (also under
    /// Horror and Tools > Horror). Run after Phases 1-3.
    /// Creates Crawler and Stalker stats (Settings/Enemies, kept if they exist), builds both
    /// enemy prefabs from primitives (jointed ragdoll limbs, hitboxes, glowing eyes), adds
    /// PlayerTarget and PlayerNoiseEmitter to the Player, opens a doorway into a new dark side
    /// room, adds a runtime NavMesh, puts a sleeping Crawler in the room and a patrolling
    /// Stalker at the far end, and generates their sounds.
    /// The enemy prefabs are rebuilt on every run: tune enemies in their EnemyData assets.
    /// </summary>
    public static class Phase4EnemyBuilder
    {
        private const string Root = "Assets/_Project";
        private const string SettingsDir = Root + "/Settings/Enemies";
        private const string PrefabsDir = Root + "/Prefabs/Enemies";
        private const string MaterialsDir = Root + "/Materials";
        private const string ScenePath = Root + "/Scenes/Phase1_Test.unity";
        private const string PlayerPrefabPath = Root + "/Prefabs/Player.prefab";

        [MenuItem("Horror/Build Phase 4 Enemies", priority = 3)]
        [MenuItem("Tools/Horror/Build Phase 4 Enemies", priority = 3)]
        [MenuItem("Assets/Horror/Build Phase 4 Enemies", priority = 3)]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Phase 4 builder", "Stop Play mode first, then run this again.", "OK");
                return;
            }
            if (!File.Exists(ScenePath) || !File.Exists(PlayerPrefabPath))
            {
                EditorUtility.DisplayDialog("Phase 4 builder", "Run the Phase 1, 2 and 3 builders first.", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            // Open the scene before loading assets (opening a scene unloads unused assets).
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            int playerLayer = LayerMask.NameToLayer("Player");
            if (playerLayer < 0)
            {
                EditorUtility.DisplayDialog("Phase 4 builder", "The 'Player' layer is missing. Run the Phase 1 builder first.", "OK");
                return;
            }
            int enemyLayer = EnsureLayer("Enemy");
            int corpseLayer = EnsureLayer("Corpse");
            if (enemyLayer < 0 || corpseLayer < 0)
            {
                EditorUtility.DisplayDialog("Phase 4 builder", "No free layer slots for 'Enemy' and 'Corpse'. Free two in Tags and Layers.", "OK");
                return;
            }
            // What blocks enemy sight and hearing: level geometry, not players, enemies or bodies.
            int worldMask = ~((1 << playerLayer) | (1 << 2) | (1 << enemyLayer) | (1 << corpseLayer));

            foreach (string folder in new[] { SettingsDir, PrefabsDir, MaterialsDir }) EnsureFolder(folder);

            // --- Stats --------------------------------------------------------------
            var crawlerData = LoadOrCreate<EnemyData>(SettingsDir + "/Crawler.asset", out bool newCrawler);
            if (newCrawler) CrawlerDefaults(crawlerData);
            var stalkerData = LoadOrCreate<EnemyData>(SettingsDir + "/Stalker.asset", out bool newStalker);
            if (newStalker) StalkerDefaults(stalkerData);
            EditorUtility.SetDirty(crawlerData);
            EditorUtility.SetDirty(stalkerData);

            // --- Materials -----------------------------------------------------------
            Material crawlerSkin = LitMaterial("CrawlerSkin", new Color(0.52f, 0.5f, 0.44f), 0f, 0.7f);
            Material stalkerSkin = LitMaterial("StalkerSkin", new Color(0.07f, 0.06f, 0.06f), 0f, 0.25f);
            Material wound = LitMaterial("EnemyWound", new Color(0.25f, 0.02f, 0.02f), 0f, 0.8f);
            Material crawlerEyes = GlowMaterial("CrawlerEyes", new Color(2.4f, 2.2f, 1.1f));
            Material stalkerEyes = GlowMaterial("StalkerEyes", new Color(4f, 0.25f, 0.15f));

            // --- Prefabs ------------------------------------------------------------
            GameObject crawler = BuildCrawler(crawlerData, crawlerSkin, wound, crawlerEyes, enemyLayer, worldMask);
            GameObject stalker = BuildStalker(stalkerData, stalkerSkin, wound, stalkerEyes, enemyLayer, worldMask);

            if (!UpdatePlayer()) return;

            // --- Scene --------------------------------------------------------------
            if (!BuildSideRoom()) return;
            BuildSceneContent(crawler, stalker);

            int sounds = SoundBuilder.FillEnemySounds();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log($"[Phase 4] Enemies built ({sounds} sound slots filled). A Crawler sleeps in the side room; a Stalker patrols from the far end.");
            EditorUtility.DisplayDialog("Phase 4 builder",
                "Done! Press Play.\n\n" +
                "A CRAWLER sleeps in the new dark side room off the water section. It sees poorly but hears very well: " +
                "metal and water are loud, crouching (C) is quiet, gunshots carry far. It is drawn to your flashlight.\n\n" +
                "The STALKER patrols from the far end. It sees well, slows down while you look straight at it " +
                "and rushes when you look away. Headshots do extra damage.\n\n" +
                "Tip: select an enemy in the Hierarchy during Play to see its vision cone; its state shows above its head in the Scene view.\n\n" +
                "If you re-run an earlier phase builder, run this one again afterwards.",
                "OK");
        }

        // ============================================================================
        // Stats
        // ============================================================================

        private static void CrawlerDefaults(EnemyData d)
        {
            d.displayName = "Crawler";
            d.maxHealth = 60f;
            d.walkSpeed = 1.4f; d.runSpeed = 4.3f; d.acceleration = 14f; d.angularSpeed = 540f;
            d.agentRadius = 0.35f; d.agentHeight = 0.7f;
            d.watchedSpeedMultiplier = 1f;

            d.sightRange = 5f; d.sightAngle = 120f; d.darkSightMultiplier = 0.6f;
            d.flashlightSightBonus = 8f; d.crouchSightMultiplier = 0.7f; d.proximityRadius = 1.8f;
            d.flashlightNoticeRange = 16f;
            d.awarenessGain = 2f; d.awarenessDecay = 0.25f; d.suspiciousAwareness = 0.3f;

            d.hearingMultiplier = 1.6f; d.occludedHearingMultiplier = 0.5f; d.urgentNoiseLoudness = 0.45f; d.noiseAwareness = 0.3f;

            d.idleTime = new Vector2(3f, 7f); d.wanderRadius = 5f; d.investigateLookTime = 2.5f;
            d.repathInterval = 0.2f; d.trackingGrace = 0.6f; d.loseSightTime = 3f;
            d.searchDuration = 12f; d.searchRadius = 5f;

            d.attackRange = 1.3f; d.attackDamage = 12f; d.attackWindup = 0.35f; d.attackRecovery = 0.4f;
            d.attackCooldown = 0.5f; d.attackAngle = 100f; d.attackReach = 0.5f; d.lungeDistance = 0.9f; d.attackForce = 2f;

            d.staggerDamage = 20f; d.staggerDuration = 0.45f; d.staggerCooldown = 1.2f; d.staggerKnockback = 0.5f;
            d.deathForceMultiplier = 4f;
            d.fearRadius = 6f; d.fearPerSecond = 10f; d.chaseFearMultiplier = 2f;

            d.voiceVolume = 0.9f; d.footstepVolume = 0.5f; d.idleSoundInterval = new Vector2(18f, 40f);
            d.alertCooldown = 6f; d.stepLength = 0.45f; d.audioMinDistance = 1.2f; d.audioMaxDistance = 20f;
        }

        private static void StalkerDefaults(EnemyData d)
        {
            d.displayName = "Stalker";
            d.maxHealth = 200f;
            d.walkSpeed = 1.1f; d.runSpeed = 4.4f; d.acceleration = 8f; d.angularSpeed = 300f;
            d.agentRadius = 0.35f; d.agentHeight = 2.1f;
            d.watchedSpeedMultiplier = 0.3f; d.watchedAngle = 20f; d.watchedRange = 25f;

            d.sightRange = 14f; d.sightAngle = 110f; d.darkSightMultiplier = 0.45f;
            d.flashlightSightBonus = 6f; d.crouchSightMultiplier = 0.6f; d.proximityRadius = 1.4f;
            d.flashlightNoticeRange = 14f;
            d.awarenessGain = 1.2f; d.awarenessDecay = 0.15f; d.suspiciousAwareness = 0.3f;

            d.hearingMultiplier = 0.9f; d.occludedHearingMultiplier = 0.5f; d.urgentNoiseLoudness = 0.55f; d.noiseAwareness = 0.15f;

            d.idleTime = new Vector2(1.5f, 4f); d.wanderRadius = 10f; d.investigateLookTime = 4f;
            d.repathInterval = 0.3f; d.trackingGrace = 1f; d.loseSightTime = 5f;
            d.searchDuration = 18f; d.searchRadius = 7f;

            d.attackRange = 1.7f; d.attackDamage = 30f; d.attackWindup = 0.7f; d.attackRecovery = 0.6f;
            d.attackCooldown = 0.9f; d.attackAngle = 90f; d.attackReach = 0.6f; d.lungeDistance = 0f; d.attackForce = 5f;

            d.staggerDamage = 45f; d.staggerDuration = 0.7f; d.staggerCooldown = 2.5f; d.staggerKnockback = 0.3f;
            d.deathForceMultiplier = 3f;
            d.fearRadius = 9f; d.fearPerSecond = 14f; d.chaseFearMultiplier = 2f;

            d.voiceVolume = 1f; d.footstepVolume = 0.7f; d.idleSoundInterval = new Vector2(20f, 45f);
            d.alertCooldown = 8f; d.stepLength = 1.4f; d.audioMinDistance = 2f; d.audioMaxDistance = 30f;
        }

        // ============================================================================
        // Enemy prefabs
        // ============================================================================

        /// <summary>Low, pale, four-legged; front legs rear up to strike. Four glowing eyes.</summary>
        private static GameObject BuildCrawler(EnemyData data, Material skin, Material wound, Material eyes, int layer, int worldMask)
        {
            GameObject root = EnemyRoot("Crawler", out Transform body);
            Transform eye = Node("Eye", root.transform, new Vector3(0f, 0.5f, 0.62f));

            // Torso: a long, low capsule with a ridge of vertebrae.
            Transform torso = Node("Torso", body, new Vector3(0f, 0.45f, 0f));
            Rigidbody torsoRb = Bone(torso, 15f);
            var box = torso.gameObject.AddComponent<BoxCollider>();
            box.size = new Vector3(0.5f, 0.3f, 1f);
            AddHitbox(torso, 1f);
            Visual(PrimitiveType.Capsule, torso, Vector3.zero, new Vector3(90f, 0f, 0f), new Vector3(0.46f, 0.5f, 0.32f), skin);
            for (int i = -1; i <= 1; i++)
                Visual(PrimitiveType.Sphere, torso, new Vector3(0f, 0.14f, i * 0.28f), Vector3.zero, new Vector3(0.1f, 0.12f, 0.14f), skin);

            // Head.
            Transform head = Node("Head", torso, new Vector3(0f, 0.04f, 0.5f));
            Bone(head, 3f);
            var headCol = head.gameObject.AddComponent<SphereCollider>();
            headCol.center = new Vector3(0f, 0f, 0.14f);
            headCol.radius = 0.16f;
            AddHitbox(head, 2f);
            Joint(head, torsoRb, 20f, 30f);
            Visual(PrimitiveType.Sphere, head, new Vector3(0f, 0f, 0.14f), Vector3.zero, new Vector3(0.3f, 0.24f, 0.36f), skin);
            Visual(PrimitiveType.Cube, head, new Vector3(0f, -0.07f, 0.29f), new Vector3(20f, 0f, 0f), new Vector3(0.17f, 0.035f, 0.07f), wound);
            foreach (float x in new[] { -0.07f, 0.07f })
                Visual(PrimitiveType.Sphere, head, new Vector3(x, 0.05f, 0.28f), Vector3.zero, Vector3.one * 0.05f, eyes);
            foreach (float x in new[] { -0.115f, 0.115f })
                Visual(PrimitiveType.Sphere, head, new Vector3(x, 0.025f, 0.23f), Vector3.zero, Vector3.one * 0.03f, eyes);

            // Legs, splayed outwards. Front legs are "arms": they rear up in an attack.
            Transform legFL = CrawlerLeg("Leg_FL", torso, torsoRb, new Vector3(-0.2f, -0.02f, 0.35f), -40f, skin, wound);
            Transform legFR = CrawlerLeg("Leg_FR", torso, torsoRb, new Vector3(0.2f, -0.02f, 0.35f), 40f, skin, wound);
            Transform legBL = CrawlerLeg("Leg_BL", torso, torsoRb, new Vector3(-0.2f, -0.02f, -0.35f), -40f, skin, wound);
            Transform legBR = CrawlerLeg("Leg_BR", torso, torsoRb, new Vector3(0.2f, -0.02f, -0.35f), 40f, skin, wound);

            var enemyBody = root.AddComponent<EnemyBody>();
            Set(enemyBody, ("visualRoot", body), ("torso", torso), ("head", head),
                ("strideLength", 0.7f), ("legSwing", 35f), ("armSwing", 35f), ("bobHeight", 0.03f),
                ("leanPerSpeed", 0.6f), ("alertLean", 3f), ("breatheAngle", 1.5f),
                ("twitchInterval", new Vector2(0.8f, 3f)), ("twitchAngle", 35f),
                ("attackRearAngle", 12f), ("attackStrikeAngle", 16f), ("attackArmRaise", 70f), ("staggerAngle", 18f),
                ("standingHeight", 0.75f), ("ceilingMask", worldMask), ("minSquash", 0.6f));
            SetLimbs(enemyBody, "legs", (legBL, 0.5f), (legBR, 0f));
            SetLimbs(enemyBody, "arms", (legFL, 0f), (legFR, 0.5f));

            return FinishEnemy(root, body, head, eye, data, enemyBody, layer, worldMask, PrefabsDir + "/Crawler.prefab");
        }

        private static Transform CrawlerLeg(string name, Transform torso, Rigidbody torsoRb, Vector3 position, float splay, Material skin, Material claw)
        {
            Transform leg = Node(name, torso, position, new Vector3(0f, 0f, splay));
            Bone(leg, 2f);
            Capsule(leg, new Vector3(0f, -0.28f, 0f), 0.56f, 0.05f);
            AddHitbox(leg, 0.75f);
            Joint(leg, torsoRb, 15f, 35f);
            Visual(PrimitiveType.Capsule, leg, new Vector3(0f, -0.28f, 0f), Vector3.zero, new Vector3(0.09f, 0.28f, 0.09f), skin);
            Visual(PrimitiveType.Cube, leg, new Vector3(0f, -0.56f, 0.04f), new Vector3(30f, 0f, 0f), new Vector3(0.05f, 0.05f, 0.12f), claw);
            return leg;
        }

        /// <summary>Tall, thin, black; long arms with fingers, a bowed elongated head, red eyes.</summary>
        private static GameObject BuildStalker(EnemyData data, Material skin, Material wound, Material eyes, int layer, int worldMask)
        {
            GameObject root = EnemyRoot("Stalker", out Transform body);
            Transform eye = Node("Eye", root.transform, new Vector3(0f, 1.95f, 0.14f));

            Transform pelvis = Node("Pelvis", body, new Vector3(0f, 1f, 0f));
            Rigidbody pelvisRb = Bone(pelvis, 12f);
            var pelvisBox = pelvis.gameObject.AddComponent<BoxCollider>();
            pelvisBox.size = new Vector3(0.34f, 0.2f, 0.2f);
            AddHitbox(pelvis, 1f);
            Visual(PrimitiveType.Cube, pelvis, Vector3.zero, Vector3.zero, new Vector3(0.32f, 0.18f, 0.18f), skin);

            Transform torso = Node("Torso", pelvis, new Vector3(0f, 0.08f, 0f));
            Rigidbody torsoRb = Bone(torso, 20f);
            Capsule(torso, new Vector3(0f, 0.36f, 0f), 0.78f, 0.17f);
            AddHitbox(torso, 1f);
            Joint(torso, pelvisRb, 15f, 20f);
            Visual(PrimitiveType.Capsule, torso, new Vector3(0f, 0.36f, 0f), Vector3.zero, new Vector3(0.36f, 0.39f, 0.22f), skin);
            Visual(PrimitiveType.Sphere, torso, new Vector3(0f, 0.62f, -0.04f), Vector3.zero, new Vector3(0.44f, 0.16f, 0.26f), skin); // hunched shoulders
            Visual(PrimitiveType.Cube, torso, new Vector3(0.06f, 0.3f, 0.105f), new Vector3(0f, 0f, 25f), new Vector3(0.03f, 0.22f, 0.02f), wound);

            Transform head = Node("Head", torso, new Vector3(0f, 0.76f, 0.05f), new Vector3(12f, 0f, 0f));
            Bone(head, 4f);
            var headCol = head.gameObject.AddComponent<SphereCollider>();
            headCol.center = new Vector3(0f, 0.15f, 0.02f);
            headCol.radius = 0.13f;
            AddHitbox(head, 2.5f);
            Joint(head, torsoRb, 25f, 30f);
            Visual(PrimitiveType.Sphere, head, new Vector3(0f, 0.15f, 0.02f), Vector3.zero, new Vector3(0.22f, 0.32f, 0.25f), skin);
            Visual(PrimitiveType.Cube, head, new Vector3(0f, 0.05f, 0.115f), Vector3.zero, new Vector3(0.09f, 0.09f, 0.03f), wound); // gaping mouth
            foreach (float x in new[] { -0.05f, 0.05f })
                Visual(PrimitiveType.Sphere, head, new Vector3(x, 0.19f, 0.12f), Vector3.zero, Vector3.one * 0.035f, eyes);

            Transform armL = StalkerArm("Arm_L", torso, torsoRb, new Vector3(-0.23f, 0.64f, 0f), -8f, skin);
            Transform armR = StalkerArm("Arm_R", torso, torsoRb, new Vector3(0.23f, 0.64f, 0f), 8f, skin);
            Transform legL = StalkerLeg("Leg_L", pelvis, pelvisRb, new Vector3(-0.1f, -0.06f, 0f), skin);
            Transform legR = StalkerLeg("Leg_R", pelvis, pelvisRb, new Vector3(0.1f, -0.06f, 0f), skin);

            var enemyBody = root.AddComponent<EnemyBody>();
            Set(enemyBody, ("visualRoot", body), ("torso", torso), ("head", head),
                ("strideLength", 1.5f), ("legSwing", 26f), ("armSwing", 14f), ("bobHeight", 0.05f),
                ("leanPerSpeed", 3f), ("alertLean", 10f), ("breatheAngle", 2.5f),
                ("twitchInterval", new Vector2(1.5f, 5f)), ("twitchAngle", 30f),
                ("attackRearAngle", 15f), ("attackStrikeAngle", 35f), ("attackArmRaise", 120f), ("staggerAngle", 22f),
                ("standingHeight", 2.2f), ("ceilingMask", worldMask), ("minSquash", 0.5f));
            SetLimbs(enemyBody, "legs", (legL, 0f), (legR, 0.5f));
            SetLimbs(enemyBody, "arms", (armL, 0.5f), (armR, 0f));

            return FinishEnemy(root, body, head, eye, data, enemyBody, layer, worldMask, PrefabsDir + "/Stalker.prefab");
        }

        private static Transform StalkerArm(string name, Transform torso, Rigidbody torsoRb, Vector3 position, float splay, Material skin)
        {
            Transform arm = Node(name, torso, position, new Vector3(0f, 0f, splay));
            Bone(arm, 3f);
            Capsule(arm, new Vector3(0f, -0.5f, 0f), 1f, 0.05f);
            AddHitbox(arm, 0.8f);
            Joint(arm, torsoRb, 30f, 60f);
            Visual(PrimitiveType.Capsule, arm, new Vector3(0f, -0.5f, 0f), Vector3.zero, new Vector3(0.08f, 0.5f, 0.08f), skin);
            for (int i = -1; i <= 1; i++) // long fingers
                Visual(PrimitiveType.Cube, arm, new Vector3(i * 0.025f, -1.06f, 0.02f), new Vector3(10f, 0f, i * 8f), new Vector3(0.015f, 0.15f, 0.015f), skin);
            return arm;
        }

        private static Transform StalkerLeg(string name, Transform pelvis, Rigidbody pelvisRb, Vector3 position, Material skin)
        {
            Transform leg = Node(name, pelvis, position);
            Bone(leg, 6f);
            Capsule(leg, new Vector3(0f, -0.47f, 0f), 0.94f, 0.065f);
            AddHitbox(leg, 0.8f);
            Joint(leg, pelvisRb, 20f, 40f);
            Visual(PrimitiveType.Capsule, leg, new Vector3(0f, -0.47f, 0f), Vector3.zero, new Vector3(0.11f, 0.47f, 0.11f), skin);
            return leg;
        }

        private static GameObject EnemyRoot(string name, out Transform body)
        {
            var root = new GameObject(name);
            var agent = root.AddComponent<NavMeshAgent>();
            agent.enabled = false; // the brain turns it on once the NavMesh exists
            root.AddComponent<Health>();
            root.AddComponent<EnemyPerception>();
            root.AddComponent<EnemyBrain>();
            body = Node("Body", root.transform, Vector3.zero);
            return root;
        }

        /// <summary>Adds audio, ragdoll and fear, wires the brain and saves the prefab.</summary>
        private static GameObject FinishEnemy(GameObject root, Transform body, Transform head, Transform eye, EnemyData data,
            EnemyBody enemyBody, int layer, int worldMask, string path)
        {
            AudioSource voice = head.gameObject.AddComponent<AudioSource>();
            AudioSource feet = root.AddComponent<AudioSource>();
            var enemyAudio = root.AddComponent<EnemyAudio>();
            Set(enemyAudio, ("voice", voice), ("feet", feet));

            var ragdoll = root.AddComponent<EnemyRagdoll>();
            Set(ragdoll, ("bodyRoot", body));

            var fear = root.AddComponent<FearSource>();
            Set(fear, ("radius", data.fearRadius), ("fearPerSecond", data.fearPerSecond), ("requireLineOfSight", true));

            Set(root.GetComponent<EnemyPerception>(), ("eye", eye), ("occlusionMask", worldMask));
            Set(root.GetComponent<EnemyBrain>(), ("data", data), ("enemyAudio", enemyAudio), ("body", enemyBody),
                ("ragdoll", ragdoll), ("fearSource", fear));

            SetLayerRecursively(root, layer);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        // ============================================================================
        // Player
        // ============================================================================

        private static bool UpdatePlayer()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                Camera cam = root.GetComponentInChildren<Camera>(true);
                var health = root.GetComponentInChildren<Health>(true);
                var footsteps = root.GetComponentInChildren<PlayerFootsteps>(true);
                if (cam == null || health == null || footsteps == null)
                {
                    EditorUtility.DisplayDialog("Phase 4 builder", "The Player is missing Phase 1-3 parts. Run those builders first.", "OK");
                    return false;
                }

                var target = GetOrAdd<PlayerTarget>(root);
                Set(target, ("eye", cam.transform), ("body", root.GetComponent<CharacterController>()),
                    ("motor", root.GetComponentInChildren<PlayerMotor>(true)), ("health", health),
                    ("death", root.GetComponentInChildren<PlayerDeath>(true)),
                    ("flashlight", root.GetComponentInChildren<Flashlight>(true)),
                    ("fear", root.GetComponentInChildren<PlayerFear>(true)));

                var noise = GetOrAdd<PlayerNoiseEmitter>(root);
                Set(noise, ("footsteps", footsteps), ("weapons", root.GetComponentInChildren<WeaponController>(true)));

                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
                return true;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // ============================================================================
        // Level: a doorway off the water section into a dark side room
        // ============================================================================

        private static bool BuildSideRoom()
        {
            GameObject levelGo = GameObject.Find("Level");
            if (levelGo == null)
            {
                EditorUtility.DisplayDialog("Phase 4 builder", "No 'Level' object in the scene. Run the Phase 1 builder first.", "OK");
                return false;
            }
            Transform level = levelGo.transform;
            Material concrete = MaterialOf(level, "Floor_Concrete_A");
            Material metal = MaterialOf(level, "Floor_Metal");

            // Split the left wall around a 1.6 m doorway at z 15.2-16.8.
            Transform wall = level.Find("Wall_Left");
            if (wall != null)
            {
                Material wallMat = wall.GetComponent<MeshRenderer>().sharedMaterial;
                Object.DestroyImmediate(wall.gameObject);
                Block("Wall_Left_A", level, new Vector3(-1.55f, 1.5f, 7.1f), new Vector3(0.1f, 3f, 16.2f), wallMat);
                Block("Wall_Left_B", level, new Vector3(-1.55f, 1.5f, 25.4f), new Vector3(0.1f, 3f, 17.2f), wallMat);
                Block("Doorway_Top", level, new Vector3(-1.55f, 2.6f, 16f), new Vector3(0.1f, 0.8f, 1.6f), wallMat);
            }

            if (level.Find("SideRoom") != null) return true;

            Transform room = new GameObject("SideRoom").transform;
            room.SetParent(level, false);
            Material crate = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/Crate.mat") ?? metal;

            Block("Floor", room, new Vector3(-4.6f, -0.05f, 16.5f), new Vector3(6.1f, 0.1f, 8.2f), concrete, "Concrete");
            Block("Ceiling", room, new Vector3(-4.6f, 3.05f, 16.5f), new Vector3(6.1f, 0.1f, 8.2f), concrete);
            Block("Wall_Back", room, new Vector3(-7.65f, 1.5f, 16.5f), new Vector3(0.1f, 3f, 8.2f), concrete);
            Block("Wall_South", room, new Vector3(-4.6f, 1.5f, 12.45f), new Vector3(6.1f, 3f, 0.1f), concrete);
            Block("Wall_North", room, new Vector3(-4.6f, 1.5f, 20.55f), new Vector3(6.1f, 3f, 0.1f), concrete);

            // Things to hide behind and search around.
            Block("Crate_A", room, new Vector3(-6.8f, 0.45f, 13.4f), new Vector3(0.9f, 0.9f, 0.9f), crate);
            Block("Crate_B", room, new Vector3(-6.6f, 0.35f, 14.55f), new Vector3(0.7f, 0.7f, 0.7f), crate, null, Quaternion.Euler(0f, 20f, 0f));
            Block("Table", room, new Vector3(-4.8f, 0.4f, 17.6f), new Vector3(1.6f, 0.8f, 0.8f), metal, "Metal");
            Block("Shelf", room, new Vector3(-3.2f, 0.9f, 20.1f), new Vector3(2.4f, 1.8f, 0.5f), metal, "Metal");

            // One dim red emergency lamp: most of the room stays dark.
            var lamp = new GameObject("Light_Emergency");
            lamp.transform.SetParent(room, false);
            lamp.transform.localPosition = new Vector3(-5.2f, 2.6f, 14f);
            var light = lamp.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.12f, 0.08f);
            light.intensity = 2f;
            light.range = 6.5f;
            light.shadows = LightShadows.None;
            return true;
        }

        private static void BuildSceneContent(GameObject crawler, GameObject stalker)
        {
            GameObject existing = GameObject.Find("Phase4_Content");
            if (existing != null) Object.DestroyImmediate(existing);
            Transform root = new GameObject("Phase4_Content").transform;

            // Walkable area: corridor + side room.
            var navGo = new GameObject("NavMesh (runtime)");
            navGo.transform.SetParent(root, false);
            navGo.transform.position = new Vector3(-3f, 1.2f, 16.5f);
            var nav = navGo.AddComponent<RuntimeNavMesh>();
            Set(nav, ("size", new Vector3(11.5f, 3.4f, 37.5f)), ("includeLayers", 1));

            // Crawler: asleep in the side room, facing the doorway.
            var c = (GameObject)PrefabUtility.InstantiatePrefab(crawler, root);
            c.transform.SetPositionAndRotation(new Vector3(-5.8f, 0f, 19.2f), Quaternion.Euler(0f, 135f, 0f));
            Set(c.GetComponent<EnemyBrain>(), ("wanders", false));

            // Stalker: patrols far end → vent → water → side room → back.
            Transform patrol = new GameObject("Stalker_Patrol").transform;
            patrol.SetParent(root, false);
            Vector3[] points =
            {
                new Vector3(0.7f, 0f, 32.6f), new Vector3(0f, 0f, 25.5f), new Vector3(0.3f, 0f, 19f), new Vector3(-4.2f, 0f, 15.2f),
            };
            var pointTransforms = new Object[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                Transform p = new GameObject("Patrol_" + (i + 1)).transform;
                p.SetParent(patrol, false);
                p.position = points[i];
                pointTransforms[i] = p;
            }
            var s = (GameObject)PrefabUtility.InstantiatePrefab(stalker, root);
            s.transform.SetPositionAndRotation(new Vector3(0.7f, 0f, 33f), Quaternion.Euler(0f, 180f, 0f));
            var brain = s.GetComponent<EnemyBrain>();
            Set(brain, ("wanders", true));
            SetArray(brain, "patrolPoints", pointTransforms);
        }

        // ============================================================================
        // Helpers
        // ============================================================================

        private static Transform Node(string name, Transform parent, Vector3 localPosition, Vector3 localEuler = default)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = localPosition;
            t.localRotation = Quaternion.Euler(localEuler);
            return t;
        }

        private static Rigidbody Bone(Transform part, float mass)
        {
            var rb = part.gameObject.AddComponent<Rigidbody>();
            rb.mass = mass;
            rb.isKinematic = true;
            rb.linearDamping = 0.05f;
            rb.angularDamping = 0.6f;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            return rb;
        }

        private static void Capsule(Transform part, Vector3 center, float height, float radius)
        {
            var c = part.gameObject.AddComponent<CapsuleCollider>();
            c.direction = 1;
            c.center = center;
            c.height = height;
            c.radius = radius;
        }

        private static void AddHitbox(Transform part, float multiplier)
        {
            var hitbox = part.gameObject.AddComponent<Hitbox>();
            Set(hitbox, ("damageMultiplier", multiplier));
        }

        private static void Joint(Transform part, Rigidbody parent, float twist, float swing)
        {
            var joint = part.gameObject.AddComponent<CharacterJoint>();
            joint.connectedBody = parent;
            joint.axis = Vector3.right;
            joint.swingAxis = Vector3.forward;
            SoftJointLimit low = joint.lowTwistLimit; low.limit = -twist; joint.lowTwistLimit = low;
            SoftJointLimit high = joint.highTwistLimit; high.limit = twist; joint.highTwistLimit = high;
            SoftJointLimit s1 = joint.swing1Limit; s1.limit = swing; joint.swing1Limit = s1;
            SoftJointLimit s2 = joint.swing2Limit; s2.limit = swing; joint.swing2Limit = s2;
            joint.enableProjection = true;
        }

        /// <summary>A collider-less primitive for looks.</summary>
        private static void Visual(PrimitiveType type, Transform parent, Vector3 position, Vector3 euler, Vector3 scale, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = type.ToString();
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static GameObject Block(string name, Transform parent, Vector3 position, Vector3 size, Material material,
            string tag = null, Quaternion? rotation = null)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = rotation ?? Quaternion.identity;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            if (tag != null) go.tag = tag;
            go.isStatic = true;
            return go;
        }

        private static Material MaterialOf(Transform level, string child)
        {
            Transform t = level.Find(child);
            var r = t != null ? t.GetComponent<MeshRenderer>() : null;
            return r != null ? r.sharedMaterial : LitMaterial("Concrete_Fallback", new Color(0.4f, 0.4f, 0.38f), 0f, 0.2f);
        }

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

        /// <summary>Unlit with an HDR colour, so bloom makes it glow in the dark.</summary>
        private static Material GlowMaterial(string name, Color hdrColor)
        {
            string path = MaterialsDir + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            material.SetColor("_BaseColor", hdrColor);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static int EnsureLayer(string layerName)
        {
            int existing = LayerMask.NameToLayer(layerName);
            if (existing >= 0) return existing;

            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty layers = tagManager.FindProperty("layers");
            for (int i = 6; i < layers.arraySize; i++)
            {
                SerializedProperty layer = layers.GetArrayElementAtIndex(i);
                if (!string.IsNullOrEmpty(layer.stringValue)) continue;
                layer.stringValue = layerName;
                tagManager.ApplyModifiedPropertiesWithoutUndo();
                return i;
            }
            return -1;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        private static T LoadOrCreate<T>(string path, out bool created) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            created = asset == null;
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static T GetOrAdd<T>(GameObject go) where T : Component
        {
            T component = go.GetComponent<T>();
            return component != null ? component : go.AddComponent<T>();
        }

        private static void SetLayerRecursively(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform) SetLayerRecursively(child.gameObject, layer);
        }

        /// <summary>Sets serialized fields by name (float, int/LayerMask, bool, Vector2, Vector3, object references).</summary>
        private static void Set(Object target, params (string field, object value)[] values)
        {
            var so = new SerializedObject(target);
            foreach ((string field, object value) in values)
            {
                SerializedProperty p = so.FindProperty(field);
                if (p == null) { Debug.LogWarning($"[Phase 4] {target.GetType().Name}.{field} not found."); continue; }
                switch (value)
                {
                    case float f: p.floatValue = f; break;
                    case int i: p.intValue = i; break;
                    case bool b: p.boolValue = b; break;
                    case Vector2 v2: p.vector2Value = v2; break;
                    case Vector3 v3: p.vector3Value = v3; break;
                    case Object o: p.objectReferenceValue = o; break;
                    case null: p.objectReferenceValue = null; break;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetArray(Object target, string field, Object[] items)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(field);
            p.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetLimbs(Object target, string field, params (Transform pivot, float phase)[] limbs)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(field);
            p.arraySize = limbs.Length;
            for (int i = 0; i < limbs.Length; i++)
            {
                SerializedProperty limb = p.GetArrayElementAtIndex(i);
                limb.FindPropertyRelative("pivot").objectReferenceValue = limbs[i].pivot;
                limb.FindPropertyRelative("phase").floatValue = limbs[i].phase;
                limb.FindPropertyRelative("swingScale").floatValue = 1f;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
