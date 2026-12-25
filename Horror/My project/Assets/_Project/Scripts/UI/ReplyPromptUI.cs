using UnityEngine;
using UnityEngine.UI;

namespace HorrorGame.UI
{
    /// <summary>"[T] Answer" with a line that runs out, while the radio waits. Not answering is allowed.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class ReplyPromptUI : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private RectTransform time;

        private static ReplyPromptUI instance;
        private float left;

        public static bool IsShown => instance != null && instance.left > 0f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instance = null;

        private void Awake() { instance = this; group.alpha = 0f; }
        private void OnDestroy() { if (instance == this) instance = null; }

        /// <summary>left: 1 = all the time in the world, 0 = the line goes dead.</summary>
        public static void Show(float left)
        {
            if (instance == null) return;
            instance.left = Mathf.Clamp01(left);
            instance.time.localScale = new Vector3(instance.left, 1f, 1f);
        }

        public static void Hide() { if (instance != null) instance.left = 0f; }

        private void Update() => group.alpha = Mathf.MoveTowards(group.alpha, left > 0f ? 1f : 0f, 4f * Time.deltaTime);
    }
}
