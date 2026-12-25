using System.Text;
using HorrorGame.AI;
using UnityEngine;
using UnityEngine.AI;

namespace HorrorGame.Core
{
    /// <summary>
    /// Editor / development-build diagnostics: every few seconds writes one "[Probe]" line to the
    /// log with frame timing (average fps, worst frame, hitches), time scale, how many lights
    /// cast shadows, and what each nearby monster's Animator is doing. Created automatically,
    /// costs almost nothing (one pass every 5 s). Not created in release builds.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class PlaytestProbe : MonoBehaviour
    {
        private const float Interval = 5f;
        private static PlaytestProbe instance;

        private float timer, sum, worst;
        private int frames, hitches;
        private readonly StringBuilder sb = new StringBuilder(512);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (instance != null || !Debug.isDebugBuild) return; // editor and development builds only
            var go = new GameObject("[PlaytestProbe]") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            instance = go.AddComponent<PlaytestProbe>();
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            sum += dt;
            frames++;
            if (dt > worst) worst = dt;
            if (dt > 0.05f) hitches++;
            timer += dt;
            if (timer >= Interval) Report();
        }

        /// <summary>Writes a report now (also called by the Horror/Debug menu).</summary>
        public static void ReportNow()
        {
            if (instance != null) instance.Report();
        }

        private void Report()
        {
            sb.Clear();
            float avg = frames > 0 ? frames / Mathf.Max(sum, 0.0001f) : 0f;
            int shadowLights = 0, lights = 0;
            foreach (Light l in FindObjectsByType<Light>())
            {
                if (!l.isActiveAndEnabled) continue;
                lights++;
                if (l.shadows != LightShadows.None) shadowLights++;
            }
            sb.Append($"[Probe] fps {avg:0.0}, worst {worst * 1000f:0}ms, hitches>50ms {hitches}, timeScale {Time.timeScale}, " +
                      $"lights {lights} ({shadowLights} shadowed), res {Screen.width}x{Screen.height}, q {QualitySettings.names[QualitySettings.GetQualityLevel()]}");

            Camera cam = Camera.main;
            Vector3 eye = cam != null ? cam.transform.position : Vector3.zero;
            foreach (EnemyBrain brain in FindObjectsByType<EnemyBrain>())
            {
                if (!brain.isActiveAndEnabled) continue;
                float d = Vector3.Distance(eye, brain.transform.position);
                if (d > 40f) continue;
                var anim = brain.GetComponentInChildren<Animator>();
                var agent = brain.GetComponent<NavMeshAgent>();
                sb.Append($"\n   {brain.name} d={d:0.0}m");
                if (agent != null) sb.Append($" vel={agent.velocity.magnitude:0.00} onMesh={agent.isOnNavMesh}");
                if (anim == null) { sb.Append(" (no Animator)"); continue; }
                sb.Append($" anim={(anim.enabled ? "on" : "OFF")} avatar={(anim.avatar != null && anim.avatar.isValid ? "ok" : "BAD")} " +
                          $"human={anim.isHuman} cull={anim.cullingMode} visible={(anim.GetComponentInChildren<SkinnedMeshRenderer>()?.isVisible ?? false)}");
                for (int layer = 0; layer < anim.layerCount; layer++)
                {
                    var clips = anim.GetCurrentAnimatorClipInfo(layer);
                    var state = anim.GetCurrentAnimatorStateInfo(layer);
                    sb.Append($" | L{layer} w={anim.GetLayerWeight(layer):0.00} t={state.normalizedTime:0.00} sp={state.speed * state.speedMultiplier:0.00}");
                    foreach (var c in clips) sb.Append($" {c.clip?.name}:{c.weight:0.00}");
                }
                foreach (var p in anim.parameters)
                    if (p.type == AnimatorControllerParameterType.Float) sb.Append($" {p.name}={anim.GetFloat(p.nameHash):0.00}");
            }
            Debug.Log(sb.ToString());

            timer = sum = worst = 0f;
            frames = hitches = 0;
        }
    }
}
