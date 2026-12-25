using System.IO;
using System.Linq;
using HorrorGame.AI;
using HorrorGame.Core;
using HorrorGame.Player;
using UnityEditor;
using UnityEngine;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// Play-mode helpers under Horror > Debug: write a probe report now, jump to the next monster
    /// (standing 4 m in front of it, looking at it), and save a Game view screenshot to
    /// Logs/Playtest/. Used for checking animation and performance without playing through.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class PlaytestTools
    {
        private static int monsterIndex;

        /// <summary>A development build for the -autotest tour (Builds/Autotest). Not for shipping.</summary>
        [MenuItem("Horror/Debug/Build Autotest Player", priority = 120)]
        private static void BuildAutotest()
        {
            if (EditorApplication.isPlaying) return;
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            string exe = Path.GetFullPath("../../Builds/Autotest/SUBLEVEL3.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(exe));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = exe,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development,
            });
            Debug.Log($"[Playtest] Autotest build: {report.summary.result}, {report.summary.totalTime.TotalSeconds:0}s, {exe}");
        }

        /// <summary>Names the open scenes and whether they have unsaved changes (asked before a rebuild, which reopens scenes).</summary>
        internal static string SceneState() => string.Join("; ", Enumerable.Range(0, UnityEngine.SceneManagement.SceneManager.sceneCount)
            .Select(UnityEngine.SceneManagement.SceneManager.GetSceneAt).Select(s => $"{s.name} dirty={s.isDirty}"));

        [MenuItem("Horror/Debug/Play Level 1 Directly", priority = 90)]
        private static void PlayLevel()
        {
            if (EditorApplication.isPlaying) return;
            if (!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Phase6GameLoopBuilder.GameScenePath);
            EditorApplication.isPlaying = true;
        }

        [MenuItem("Horror/Debug/Stop Playing", priority = 91)]
        private static void Stop() => EditorApplication.isPlaying = false;

        [MenuItem("Horror/Debug/Probe Report", priority = 100)]
        private static void Report() => PlaytestProbe.ReportNow();

        [MenuItem("Horror/Debug/Teleport To Next Monster", priority = 101)]
        private static void NextMonster()
        {
            var brains = Object.FindObjectsByType<EnemyBrain>().Where(b => b.isActiveAndEnabled)
                .OrderBy(b => b.transform.position.x).ThenBy(b => b.transform.position.z).ToArray();
            if (brains.Length == 0) { Debug.Log("[Playtest] No active monsters."); return; }
            EnemyBrain target = brains[monsterIndex++ % brains.Length];
            Vector3 spot = target.transform.position + target.transform.forward * 4f;
            Teleport(spot, target.transform.position + Vector3.up * 1.2f);
            Debug.Log($"[Playtest] Now facing {target.name} at {target.transform.position}.");
        }

        [MenuItem("Horror/Debug/Teleport To Level 2", priority = 102)]
        private static void Level2() => Teleport(new Vector3(60.8f, 0.05f, 32.5f), new Vector3(60f, 1.5f, 20f));

        [MenuItem("Horror/Debug/Dump Player", priority = 104)]
        /// <summary>Writes the Player prefab's HUD hierarchy (rect, components, text) to Logs/Playtest/hud.txt.</summary>
        internal static void DumpPrefabHud()
        {
            GameObject root = PrefabUtility.LoadPrefabContents("Assets/_Project/Prefabs/Player.prefab");
            try
            {
                var sb = new System.Text.StringBuilder();
                void Walk(Transform t, int depth)
                {
                    var rt = t as RectTransform;
                    string rect = rt != null ? $" pos={rt.anchoredPosition} size={rt.sizeDelta} amin={rt.anchorMin} amax={rt.anchorMax}" : "";
                    string comps = string.Join(",", t.GetComponents<Component>().Where(c => c != null && !(c is Transform)).Select(c => c.GetType().Name));
                    var text = t.GetComponent<UnityEngine.UI.Text>();
                    string txt = text != null ? $" text='{text.text}' size={text.fontSize}" : "";
                    sb.AppendLine(new string(' ', depth * 2) + t.name + (t.gameObject.activeSelf ? "" : " (off)") + rect + " [" + comps + "]" + txt);
                    foreach (Transform c in t) Walk(c, depth + 1);
                }
                Walk(root.transform.Find("HUD"), 0);
                Directory.CreateDirectory("Logs/Playtest");
                File.WriteAllText("Logs/Playtest/hud.txt", sb.ToString());
                Debug.Log("[Playtest] HUD dumped to Logs/Playtest/hud.txt");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void DumpPlayer()
        {
            var motor = Object.FindAnyObjectByType<PlayerMotor>();
            if (motor == null) { Debug.Log("[Playtest] No player."); return; }
            var sb = new System.Text.StringBuilder("[Playtest] Player dump\n");
            foreach (Camera c in motor.GetComponentsInChildren<Camera>(true))
                sb.Append($"  CAMERA {c.name} enabled={c.enabled} mask={c.cullingMask} near={c.nearClipPlane} depth={c.depth} fov={c.fieldOfView}\n");
            Dump(motor.transform, 0, sb);
            Debug.Log(sb.ToString());
        }

        private static void Dump(Transform t, int depth, System.Text.StringBuilder sb)
        {
            if (depth > 7) return;
            var r = t.GetComponent<Renderer>();
            sb.Append(new string(' ', depth * 2)).Append(t.name)
              .Append(t.gameObject.activeSelf ? "" : " [OFF]")
              .Append($" L{t.gameObject.layer} p{t.localPosition} r{t.localEulerAngles} s{t.localScale}");
            if (r != null) sb.Append($" R:{(r.enabled ? "on" : "off")} {r.sharedMaterial?.name} vis={r.isVisible}");
            sb.Append('\n');
            if (t.name == "HUD") return;
            foreach (Transform c in t) Dump(c, depth + 1, sb);
        }

        [MenuItem("Horror/Debug/Screenshot", priority = 103)]
        private static void Shot()
        {
            string dir = Path.GetFullPath("Logs/Playtest");
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, $"shot_{System.DateTime.Now:HHmmss}.png");
            ScreenCapture.CaptureScreenshot(path);
            Debug.Log("[Playtest] Screenshot: " + path);
        }

        [MenuItem("Horror/Debug/Probe Report", true)]
        [MenuItem("Horror/Debug/Teleport To Next Monster", true)]
        [MenuItem("Horror/Debug/Teleport To Level 2", true)]
        [MenuItem("Horror/Debug/Screenshot", true)]
        private static bool PlayingOnly() => EditorApplication.isPlaying;

        private static void Teleport(Vector3 position, Vector3 lookAt)
        {
            var motor = Object.FindAnyObjectByType<PlayerMotor>();
            if (motor == null) return;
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
    }
}
