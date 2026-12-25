using UnityEngine;
using UnityEngine.UI;

namespace HorrorGame.UI
{
    /// <summary>
    /// A simple fill bar (stamina, battery). Call SetValue(0-1) from a UnityEvent.
    /// Optionally fades out when full so the screen stays clean.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class MeterBarUI : MonoBehaviour
    {
        [Tooltip("An Image with Image Type = Filled, Fill Method = Horizontal.")]
        [SerializeField] private Image fill;
        [Tooltip("Tint the fill using the gradient below.")]
        [SerializeField] private bool useGradient = false;
        [Tooltip("Colour from empty (left) to full (right).")]
        [SerializeField] private Gradient colorByValue;
        [SerializeField] private bool hideWhenFull = true;
        [Tooltip("Seconds the bar stays visible after it was last not full.")]
        [SerializeField] private float holdVisibleSeconds = 1.5f;
        [SerializeField] private float fadeSpeed = 2f;

        private CanvasGroup group;
        private float value = 1f;
        private float holdTimer;

        private void Awake()
        {
            group = GetComponent<CanvasGroup>();
            if (hideWhenFull) group.alpha = 0f;
        }

        public void SetValue(float normalized)
        {
            value = Mathf.Clamp01(normalized);
            if (fill != null)
            {
                fill.fillAmount = value;
                if (useGradient && colorByValue != null)
                    fill.color = colorByValue.Evaluate(value);
            }
            if (value < 0.999f) holdTimer = holdVisibleSeconds;
        }

        private void Update()
        {
            if (holdTimer > 0f) holdTimer -= Time.deltaTime;
            bool visible = !hideWhenFull || value < 0.999f || holdTimer > 0f;
            float target = visible ? 1f : 0f;
            if (!Mathf.Approximately(group.alpha, target))
                group.alpha = Mathf.MoveTowards(group.alpha, target, fadeSpeed * Time.deltaTime);
        }
    }
}
