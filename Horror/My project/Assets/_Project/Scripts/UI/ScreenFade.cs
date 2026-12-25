using UnityEngine;

namespace HorrorGame.UI
{
    /// <summary>
    /// A full-screen black overlay on the HUD (lift rides, level transitions). FadeTo eases
    /// its alpha; it never blocks clicks. Idle (no per-frame work) once it reaches its target.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class ScreenFade : MonoBehaviour
    {
        private CanvasGroup group;
        private float target;
        private float speed = 1f;

        public bool IsFading => group != null && !Mathf.Approximately(group.alpha, target);

        private void Awake()
        {
            group = GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;
            enabled = false;
        }

        /// <summary>Fades to alpha (0 clear, 1 black) over the given seconds.</summary>
        public void FadeTo(float alpha, float seconds)
        {
            if (group == null) group = GetComponent<CanvasGroup>();
            target = Mathf.Clamp01(alpha);
            if (seconds <= 0f)
            {
                group.alpha = target;
                enabled = false;
                return;
            }
            speed = 1f / seconds;
            enabled = true;
        }

        private void Update()
        {
            group.alpha = Mathf.MoveTowards(group.alpha, target, speed * Time.unscaledDeltaTime);
            if (Mathf.Approximately(group.alpha, target)) enabled = false;
        }
    }
}
