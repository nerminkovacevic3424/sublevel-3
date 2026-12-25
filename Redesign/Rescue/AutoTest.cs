using System.Collections;
using System.IO;
using System.Linq;
using HorrorGame.AI;
using HorrorGame.Combat;
using HorrorGame.Interaction;
using HorrorGame.Lighting;
using HorrorGame.Player;
using HorrorGame.Weapons;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HorrorGame.Core
{
    /// <summary>
    /// Automated visual/performance tour for development builds. Start the game with
    /// "-autotest &lt;folder&gt;": it loads the level, makes the player invulnerable, and then
    /// (1) cycles every weapon (equip, fire, reload), (2) stands in front of every monster,
    /// (3) opens doors, (4) visits level 2, (5) measures frame times standing still - taking
    /// screenshots into the folder and writing [AutoTest]/[Probe] lines to the player log.
    /// Then it quits. Does nothing in normal play or release builds.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class AutoTest : MonoBehaviour
    {
        private static bool started;
        private string outDir;
        internal static string OutDir { get; private set; }
        private int shot;
        private string part = "all";

        /// <summary>"-autotest-part name" runs one independent part, so several can run side by side.</summary>
        private bool Part(string name) => part == "all" || part == name || (part=="models" && (name=="aim" || name=="weapons")) ||
            (part == "edition" && (name == "weapons" || name == "map" || name == "tour"));

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { started = false; OutDir = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
#if !AUTOTEST // the shared game has no test mode; a copy built with this symbol checks the finished build
            if (!Debug.isDebugBuild) return;
#endif
            if (started || Application.isEditor) return;
            string[] args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-autotest");
            if (i < 0) return;
            started = true;
            int p = System.Array.IndexOf(args, "-autotest-part");
            string part = p >= 0 && p + 1 < args.Length ? args[p + 1] : "all";
            Saving.SaveSystem.TestFileName = $"autotest_{part}.json"; // never the player's own save
            Saving.SaveSystem.Delete();
            var go = new GameObject("[AutoTest]");
            DontDestroyOnLoad(go);
            var test = go.AddComponent<AutoTest>();
            test.part = part;
            test.outDir = i + 1 < args.Length && !args[i + 1].StartsWith("-") ? args[i + 1] : Path.Combine(Application.persistentDataPath, "autotest");
        }

        private IEnumerator Start()
        {
            Application.runInBackground = true;
            Directory.CreateDirectory(outDir);
            OutDir = outDir;
            Log("Starting. Output: " + outDir);
            Application.logMessageReceived += (text, trace, type) => { if (type == LogType.Exception && trace.Contains("AutoTest")) { Log("FAIL stopped by " + text); Application.Quit(); } }; // a broken check must not wait for the time limit
            string[] options = System.Environment.GetCommandLineArgs();
            int qualityArg = System.Array.IndexOf(options, "-autotest-quality"); // 0 Low, 1 Medium, 2 High; not saved
            if (qualityArg >= 0) GameSettings.SetQuality(int.Parse(options[qualityArg + 1]));
            if (SceneManager.GetActiveScene().name != "Phase1_Test")
            {
                yield return new WaitForSeconds(1.5f);
                yield return Shot("main_menu");
                if (Part("intro") || part == "edition")
                {
                    var menu = FindAnyObjectByType<UI.MainMenuUI>();
                    menu.GetType().GetMethod("ShowDifficulty", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(menu, new object[] { true });
                    yield return new WaitForSeconds(0.5f);
                    yield return Shot("difficulty");
                }
                SceneLoader.Load("Phase1_Test");
                yield return new WaitForSeconds(0.6f);
                yield return Shot("loading_screen");
                while (SceneManager.GetActiveScene().name != "Phase1_Test" || SceneLoader.IsLoading) yield return null;
            }
            yield return new WaitForSeconds(3f); // navmesh, audio

            // --- Continue from a save (-autotest-save <file>), then a new game for everything else
            string[] args = System.Environment.GetCommandLineArgs();
            int saveArg = System.Array.IndexOf(args, "-autotest-save");
            if (Part("continue") && saveArg >= 0 && saveArg + 1 < args.Length)
            {
                File.Copy(args[saveArg + 1], Saving.SaveSystem.FilePath, true);
                if (Saving.SaveSystem.TryRead(out Saving.SaveData save))
                {
                    Saving.CheckpointManager.LoadFromSave(save);
                    yield return new WaitForSeconds(1f);
                    while (SceneLoader.IsLoading) yield return null;
                    yield return new WaitForSeconds(4f);
                    var continued = FindAnyObjectByType<PlayerMotor>();
                    continued.GetComponent<Health>().Invulnerable = true;
                    yield return Shot("continue_lift");
                    ObjectiveData next = GameManager.Instance.CurrentObjective;
                    Log("INFO Continue: objective is " + (next != null ? next.name : "none"));
                    yield return AutoTestChecks.LiftExit(continued);
                    yield return Shot("continue_outside");
                }
                Saving.CheckpointManager.Clear();
                Saving.SaveSystem.Delete();
                SceneLoader.Load("Phase1_Test");
                yield return new WaitForSeconds(1f);
                while (SceneLoader.IsLoading) yield return null;
                yield return new WaitForSeconds(3f);
            }
            if (Part("intro")) yield return AutoTestStory.Intro(Shot);
            var motor = FindAnyObjectByType<PlayerMotor>();
            if (motor == null) { Log("No player - aborting."); Application.Quit(); yield break; }
            var health = motor.GetComponent<Health>();
            if (health != null) health.Invulnerable = true;
            var flashlight = motor.GetComponentInChildren<Flashlight>();
            if (flashlight != null) { flashlight.SetCharge(100f, true); }
            yield return Shot("start");
            if(part=="salvage"){
                foreach(var enemy in FindObjectsByType<EnemyBrain>()) enemy.gameObject.SetActive(false);
                motor.GetComponentInChildren<PlayerLook>().SensitivityMultiplier=0f;
                yield return new WaitForSeconds(1f);
            }
            if (part=="models" || part=="salvage"){
                foreach (var visit in new[]{
                    ("roadblock",new Vector3(-184f,.05f,46f),new Vector3(-178.3f,1.24f,43.5f)),("medic",new Vector3(-216.7f,.05f,48f),new Vector3(-221.6f,1.14f,44.4f)),("escort",new Vector3(-205.7f,.05f,66.8f),new Vector3(-202.25f,1.3f,71.9f)),("yard",new Vector3(-200f,.05f,69f),new Vector3(-195.2f,1f,67.6f)),
                    ("salvage",new Vector3(-199f,.05f,75f),new Vector3(-194.6f,1f,77f)),
                    ("cold_lab",new Vector3(54f,.05f,24f),new Vector3(51.4f,1.28f,24f)),
                    ("lab",new Vector3(169f,.05f,-1.9f),new Vector3(169.4f,1.25f,-4.9f))}){
                    Teleport(motor,visit.Item2,visit.Item3);
                    yield return new WaitForSeconds(1.4f);yield return Shot(visit.Item1);
                }
                var subjects=FindObjectsByType<Animator>(FindObjectsInactive.Include).Where(a=>a.name=="Suspended").ToArray();
                AutoTestChecks.Result(subjects.Length==7 && subjects.All(a=>a.runtimeAnimatorController!=null),"Seven uniformed workers");
                var specimen=subjects.OrderBy(a=>Vector3.Distance(a.transform.position,motor.transform.position)).First();
                var skull=specimen.GetComponentsInChildren<Transform>().First(t=>t.name.EndsWith("Head"));
                Quaternion before=skull.localRotation;
                yield return new WaitForSeconds(1.75f);
                AutoTestChecks.Result(Quaternion.Angle(before,skull.localRotation)>.05f,"Worker neck animates in the lab");
                yield return Shot("lab_motion");
            }
            if(part=="salvage"){
                Log("Done.");yield return new WaitForSeconds(.5f);Application.Quit();yield break;
            }
            if (Part("forest"))
            {
                yield return AutoTestForest.Walk(motor, Shot);
                if (part == "forest") { Log("Done."); yield return new WaitForSeconds(0.5f); Application.Quit(); yield break; }
            }
            if (Part("lifts")) { yield return AutoTestLifts.All(motor, Shot); if (part == "lifts") { Log("Done."); yield return new WaitForSeconds(0.5f); Application.Quit(); yield break; } }
            if (Part("gait")) yield return AutoTestForest.Gaits(motor, Shot, Teleport);
            // Everything else was written for a player at the bottom of the shaft with the first three weapons.
            Teleport(motor, new Vector3(0f, 0.05f, 0.5f), new Vector3(0f, 1.6f, 20f));
            var arms = motor.GetComponentInChildren<WeaponController>();
            for (int i = 0; i < 3; i++) arms.Unlock(arms.Weapons[i].Data, false);
            arms.Ammo.Add(AmmoType.Pistol, 16);
            arms.Ammo.Add(AmmoType.Shells, 4);
            arms.TryEquip(0);
            yield return new WaitForSeconds(1f);

            // --- Weapons
            var wc = motor.GetComponentInChildren<WeaponController>();
            if (wc != null && Part("weapons"))
            {
                for (int i = 0; i < wc.Weapons.Count; i++)
                {
                    Weapon w = wc.Weapons[i];
                    if (!w.IsUnlocked) wc.Unlock(w.Data, false);
                    if (w.Data.UsesAmmo) wc.Ammo.Add(w.Data.ammoType, 50);
                    wc.TryEquip(i);
                    yield return new WaitForSeconds(0.12f);
                    yield return Shot($"weapon{i}_{w.Data.displayName}_raising");
                    yield return new WaitForSeconds(1.2f);
                    yield return Shot($"weapon{i}_{w.Data.displayName}_ready");
                    w.TryFire(true);
                    yield return null;
                    if (!w.Data.UsesAmmo)
                        for (int k = 0; k < 7; k++) { yield return Shot($"weapon{i}_{w.Data.displayName}_swing{k}"); yield return new WaitForSeconds(0.07f); }
                    yield return Shot($"weapon{i}_{w.Data.displayName}_fire");
                    yield return new WaitForSeconds(0.5f);
                    w.TryReload();
                    float wait = w.Data.reloadOneAtATime ? 0.35f : w.Data.reloadTime * 0.25f;
                    yield return new WaitForSeconds(wait);
                    yield return Shot($"weapon{i}_{w.Data.displayName}_reload1");
                    yield return new WaitForSeconds(wait * 1.4f);
                    yield return Shot($"weapon{i}_{w.Data.displayName}_reload2");
                    yield return new WaitForSeconds(1.5f);
                }
                wc.TryEquip(0);
            }

            // --- Checks: reloading, pickups, closed doors, puzzles
            if (Part("weapons")) AutoTestChecks.Pickups();
            if (wc != null && Part("weapons")) { yield return AutoTestChecks.AutoReload(wc); wc.TryEquip(0); }
            if (Part("aim") && wc != null)
            {
                foreach (Weapon w in wc.Weapons) if (!w.IsUnlocked) wc.Unlock(w.Data, false);
                Teleport(motor, new Vector3(0f, 0.05f, 2f), new Vector3(0f, 1.6f, 20f));
                yield return AutoTestChecks.Aiming(motor, wc, Shot);
                yield return AutoTestChecks.NearMusic(motor);
            }
            if (Part("bars")) yield return AutoTestChecks.Bars(motor, Shot);
            if (Part("flare") && wc != null) yield return AutoTestChecks.Flare(motor, wc, Teleport, Shot);
            AutoTestPhase25.Use(Shot, Teleport);
            if (Part("goggles")) yield return AutoTestPhase25.Goggles(motor);
            if (Part("warden")) yield return AutoTestPhase25.Warden(motor);
            if (Part("bodies")) yield return AutoTestPhase25.Bodies(motor);
            if (Part("scenes")) yield return AutoTestPhase25.Scenes(motor);
            if (Part("visits")) yield return AutoTestPhase25.Visits(motor);
            if (Part("scares25")) yield return AutoTestStory.Scares(motor, Shot, Teleport, "Phase25_Scares");
            // These load the level again, so they can't be followed by the others.
            if (part == "ward") yield return AutoTestPhase25.WardPuzzles(motor);
            if (part == "wardrun") yield return AutoTestPhase25.WardRun(motor);
            if (part == "drift") yield return AutoTestPhase25.DriftRun(motor);
            if (part == "balance") yield return AutoTestPhase25.Balance(motor);
            if (part == "oldsaves" && saveArg >= 0) yield return AutoTestPhase25.OldSaves(args[saveArg + 1]);
            if (part == "ward" || part == "wardrun" || part == "drift" || part == "balance" || part == "oldsaves") { Log("Done."); yield return new WaitForSeconds(0.5f); Application.Quit(); yield break; }
            if (Part("hide")) yield return AutoTestPlaces.Hiding(motor, Shot, Teleport);
            if (Part("scares")) yield return AutoTestStory.Scares(motor, Shot, Teleport);
            if (Part("story")) yield return AutoTestStory.Beats(motor, Shot, Teleport);
            if (Part("ending")) { yield return AutoTestStory.Ending(Shot); Log("Done."); yield return new WaitForSeconds(0.5f); Application.Quit(); yield break; }
            if (Part("map")) yield return AutoTestPlaces.Map(motor, Shot, Teleport);
            if (Part("floorA")) yield return AutoTestChecks.OnTheFloor(0, Shot, motor, Teleport);
            if (Part("floorB")) yield return AutoTestChecks.OnTheFloor(1, Shot, motor, Teleport);
            if (Part("crowd")) yield return AutoTestChecks.Crowd(motor, false, Teleport);
            if (Part("crowdOld")) yield return AutoTestChecks.Crowd(motor, true, Teleport);
            if (Part("combat") && wc != null)
            {
                Teleport(motor, new Vector3(0f, 0.05f, 2f), new Vector3(0f, 1.2f, 20f));
                yield return AutoTestChecks.Combat(motor, wc, Shot);
            }
            if (Part("body") && wc != null)
            {
                Teleport(motor, new Vector3(0f, 0.05f, 2f), new Vector3(0f, 1.6f, 20f));
                yield return AutoTestChecks.Body(motor, Shot);
            }
            if (Part("doors")) foreach ((string type, string doorName) in new[] { ("Crawler_Workshop", "Door_Workshop"), ("Crawler_Workshop", "Door_Crew"), ("Stalker_MedBay", "Door_MedBay"), ("Brute", "Door_Dock") })
            {
                EnemyBrain brain = FindObjectsByType<EnemyBrain>(FindObjectsInactive.Include).FirstOrDefault(b => !b.IsDead && b.name.StartsWith(type));
                if (brain != null && !brain.gameObject.activeInHierarchy) { brain.gameObject.SetActive(true); yield return null; if (!brain.isActiveAndEnabled) brain = null; }
                Door door = FindObjectsByType<Door>().FirstOrDefault(d => d.name == doorName);
                if (brain == null || door == null) { Log($"INFO Skipped door check {type} / {doorName}: brain={brain != null} door={door != null}"); continue; }
                if (door.IsOpen) { door.SetOpen(false, door.transform.position); yield return new WaitForSeconds(1.5f); }
                yield return AutoTestChecks.ClosedDoor(motor, health, door, brain, Teleport);
                yield return Shot("doorcheck_" + doorName);
                brain.gameObject.SetActive(false);
                brain.gameObject.SetActive(true);
            }
            Teleport(motor, new Vector3(0f, 0.05f, 2f), new Vector3(0f, 1.5f, 20f));
            if (Part("puzzles")) yield return AutoTestChecks.Level("Level 1", new Vector3(0f, 0f, 2f), 0f);
            if (Part("puzzles")) yield return AutoTestChecks.Level("Level 2", new Vector3(60.8f, 0f, 32.5f), 60f);
            if (Part("puzzles")) yield return AutoTestChecks.Level("Level 3", new Vector3(120f, 0f, 27f), 120f);
            if (Part("puzzles")) yield return AutoTestChecks.Level("Level 4", new Vector3(180f, 0f, 27f), 180f);

            if (!Part("tour")) { Log("Done."); yield return new WaitForSeconds(0.5f); Application.Quit(); yield break; }

            // --- Monsters
            var brains = FindObjectsByType<EnemyBrain>().Where(b => b.isActiveAndEnabled).OrderBy(b => b.transform.position.x).Take(4).ToArray();
            foreach (EnemyBrain brain in brains)
            {
                if (brain == null || !brain.isActiveAndEnabled) continue;
                Teleport(motor, brain.transform.position + brain.transform.forward * 4f, brain.transform.position + Vector3.up * 1.2f);
                yield return new WaitForSeconds(1f);
                yield return Shot("monster_" + brain.name + "_a");
                yield return new WaitForSeconds(0.6f);
                yield return Shot("monster_" + brain.name + "_b");
                PlaytestProbe.ReportNow();
                yield return new WaitForSeconds(1.2f);
                yield return Shot("monster_" + brain.name + "_c");
            }

            // --- Doors
            foreach (Door door in FindObjectsByType<Door>().Where(d => !d.IsLocked).Take(2))
            {
                Vector3 front = door.transform.position - door.transform.forward * 2f;
                Teleport(motor, front, door.transform.position + Vector3.up * 1.1f);
                yield return new WaitForSeconds(0.5f);
                door.SetOpen(true, motor.transform.position);
                yield return new WaitForSeconds(0.3f);
                yield return Shot("door_" + door.name + "_moving");
                yield return new WaitForSeconds(1.5f);
                yield return Shot("door_" + door.name + "_open");
            }

            // --- Level 2 and a still frame-time sample in each level
            Teleport(motor, new Vector3(0f, 0.05f, 2f), new Vector3(0f, 1.5f, 20f));
            yield return new WaitForSeconds(3f);
            PlaytestProbe.ReportNow();
            yield return Shot("level1_corridor");
            Teleport(motor, new Vector3(60.8f, 0.05f, 32.5f), new Vector3(60f, 1.5f, 20f));
            yield return new WaitForSeconds(3f);
            PlaytestProbe.ReportNow();
            yield return Shot("level2_hub");

            // --- Pickup labels, then levels 3 and 4
            var ammo = FindObjectsByType<AmmoPickup>().OrderBy(a => a.transform.position.x).FirstOrDefault();
            if (ammo != null)
            {
                Vector3 p = ammo.transform.position;
                Teleport(motor, p + new Vector3(1.8f, 0f, 1.2f), p + Vector3.up * 0.2f);
                yield return new WaitForSeconds(1.5f);
                yield return Shot("pickup_label");
            }
            var tours = new (string name, Vector3 at, Vector3 look)[]
            {
                ("level3_corridor", new Vector3(120f, 0.05f, 27f), new Vector3(120f, 1.2f, 15f)),
                ("level3_hall", new Vector3(118f, 0.05f, 21.5f), new Vector3(122f, 0.5f, 10f)),
                ("level3_valves", new Vector3(-12.2f + 120f, 0.05f, 13f), new Vector3(-15f + 120f, 1.6f, 13f)),
                ("level4_core", new Vector3(180f, 0.05f, 21f), new Vector3(180f, 2.5f, 13f)),
                ("level4_console", new Vector3(182.6f, 0.05f, -3.5f), new Vector3(182.6f, 1.2f, -6f)),
            };
            var wings = new (string name, Vector3 at, Vector3 look)[]
            {
                ("L1_crew", new Vector3(-2.5f, 0.05f, 9f), new Vector3(-8f, 1.2f, 2f)),
                ("L1_wash", new Vector3(-13f, 0.05f, 3f), new Vector3(-18f, 1f, 9f)),
                ("L1_generator", new Vector3(3f, 0.05f, 13f), new Vector3(7f, 1.3f, 18f)),
                ("L1_fuel_panel", new Vector3(5.2f, 0.05f, 16.6f), new Vector3(5.2f, 1.45f, 18f)),
                ("L1_start_panel", new Vector3(8.4f, 0.05f, 16.6f), new Vector3(8.4f, 1.4f, 18f)),
                ("L1_dials", new Vector3(13.2f, 0.05f, 9.6f), new Vector3(13.4f, 1.4f, 8f)),
                ("L1_workshop", new Vector3(17f, 0.05f, 6.8f), new Vector3(10f, 1f, 2f)),
                ("L1_flaregun", new Vector3(0.1f, 0.05f, 6.9f), new Vector3(1.15f, 0.65f, 7.9f)),
                ("L1_smg", new Vector3(-4.6f, 0.05f, 14f), new Vector3(-5.7f, 0.65f, 13f)),
                ("L2_autopsy", new Vector3(49.5f, 0.05f, 31f), new Vector3(42f, 1f, 25f)),
                ("L2_memory", new Vector3(41.6f, 0.05f, 27f), new Vector3(40f, 1.42f, 27f)),
                ("L2_morgue", new Vector3(43f, 0.05f, 21f), new Vector3(46f, 1f, 10f)),
                ("L2_dock", new Vector3(71.5f, 0.05f, 24f), new Vector3(79f, 1f, 21f)),
                ("L2_cage", new Vector3(74f, 0.05f, 15f), new Vector3(68f, 0.8f, 6f)),
                ("L3_filter", new Vector3(130f, 0.05f, 17f), new Vector3(138f, 1.2f, 11f)),
                ("L3_turbine", new Vector3(136f, 0.05f, 20f), new Vector3(134f, 1.2f, 29f)),
                ("L3_gallery", new Vector3(107f, 0.05f, 17f), new Vector3(103f, 1f, 26f)),
                ("L4_observation", new Vector3(177.5f, 0.05f, 28f), new Vector3(168f, 1.2f, 25f)),
                ("L4_servers", new Vector3(182.6f, 0.05f, 26f), new Vector3(193f, 1.3f, 26f)),
                ("L4_specimen", new Vector3(174f, 0.05f, 2f), new Vector3(166f, 1.2f, -4f)),
                ("L4_medbay", new Vector3(186f, 0.05f, 2f), new Vector3(195f, 1f, -4f)),
            };
            foreach (var t in wings)
            {
                Teleport(motor, t.at, t.look);
                yield return new WaitForSeconds(0.8f);
                yield return Shot(t.name);
            }
            foreach (var t in tours)
            {
                Teleport(motor, t.at, t.look);
                yield return new WaitForSeconds(1.5f);
                PlaytestProbe.ReportNow();
                yield return Shot(t.name);
            }

            Log("Done.");
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        private IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            string path = Path.Combine(outDir, $"{shot++:00}_{Sanitize(name)}.png");
            ScreenCapture.CaptureScreenshot(path);
            Log("Shot " + path);
        }

        private static string Sanitize(string s) => new string(s.Select(c => char.IsLetterOrDigit(c) || c == '_' ? c : '-').ToArray());

        private static void Teleport(PlayerMotor motor, Vector3 position, Vector3 lookAt)
        {
            var body = motor.GetComponent<CharacterController>();
            if (body != null) body.enabled = false;
            motor.transform.position = position;
            if (body != null) body.enabled = true;
            Vector3 dir = lookAt - (position + Vector3.up * 1.6f);
            float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            float pitch = -Mathf.Atan2(dir.y, new Vector2(dir.x, dir.z).magnitude) * Mathf.Rad2Deg;
            motor.GetComponentInChildren<PlayerLook>()?.SetView(yaw, pitch);
            Physics.SyncTransforms();
        }

        private static void Log(string text) => Debug.Log("[AutoTest] " + text);
    }
}

