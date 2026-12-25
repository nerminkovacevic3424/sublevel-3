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
        [Tooltip("Optional: shows the value as a number (value x Display Scale).")]
        [SerializeField] private Text valueText;
        [SerializeField] private float displayScale = 100f;
        [Tooltip("Below this value the fill pulses to warn you (0 = never).")]
        [SerializeField, Range(0f, 1f)] private float pulseBelow = 0f;

        private CanvasGroup group;
        private float value = 1f;
        private float holdTimer;

        private void Awake()
        {
            group = GetComponent<CanvasGroup>();
            if (fill != null)
            {
                for (int i=1;i<10;i++)
                {
                    var tick = new GameObject("Division",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
                    tick.transform.SetParent(fill.transform,false);
                    tick.raycastTarget=false;
                    tick.color=new Color(.012f,.038f,.04f,.8f);
                    tick.rectTransform.anchorMin=new Vector2(i*.1f,0);
                    tick.rectTransform.anchorMax=new Vector2(i*.1f,1);
                    tick.rectTransform.sizeDelta=new Vector2(2,0);
                    tick.rectTransform.anchoredPosition=Vector2.zero;
                }
            }
            if (hideWhenFull) group.alpha = 0f;
        }

        public void SetValue(float normalized)
        {
            value = Mathf.Clamp01(normalized);
            if (fill != null)
            {
                fill.fillAmount = value;
                if (useGradient && colorByValue != null)
                    fill.color = Color.Lerp(colorByValue.Evaluate(value),new Color(.54f,.91f,.83f),.52f*value);
            }
            if (valueText != null) valueText.text = Mathf.CeilToInt(value * displayScale).ToString();
            if (value < 0.999f) holdTimer = holdVisibleSeconds;
        }

        private void Update()
        {
            if (holdTimer > 0f) holdTimer -= Time.deltaTime;
            bool visible = !hideWhenFull || value < 0.999f || holdTimer > 0f;
            if (fill != null && pulseBelow > 0f)
            {
                Color c = fill.color;
                float a = value < pulseBelow ? 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.time * 5f)) : 1f;
                if (!Mathf.Approximately(c.a, a)) { c.a = a; fill.color = c; }
            }
            float target = visible ? 1f : 0f;
            if (!Mathf.Approximately(group.alpha, target))
                group.alpha = Mathf.MoveTowards(group.alpha, target, fadeSpeed * Time.deltaTime);
        }
    }
}
