using UnityEngine;
using UnityEngine.UI;

namespace HorrorGame.UI
{
    /// <summary>
    /// Makes a title behave like a dying neon sign: it glows steadily, then now and then
    /// stutters off and on. An optional second graphic (a blurred glow copy) pulses with it.
    /// </summary>
    public class TitleFlicker : MonoBehaviour
    {
        [SerializeField] private Graphic main;
        [SerializeField] private Graphic glow;
        [SerializeField] private Vector2 calmTime = new Vector2(2.5f, 7f);
        [SerializeField] private float glowPulse = 0.25f;

        private float nextBurst;
        private float burstEnd;
        private float baseMainAlpha = 1f;
        private float baseGlowAlpha = 1f;

        private void Awake()
        {
            if (main == null) main = GetComponent<Graphic>();
            if (main != null) baseMainAlpha = main.color.a;
            if (glow != null) baseGlowAlpha = glow.color.a;
            nextBurst = Time.unscaledTime + Random.Range(calmTime.x, calmTime.y);
        }

        private void Update()
        {
            float t = Time.unscaledTime;
            float k = 1f;
            if (t >= nextBurst)
            {
                burstEnd = t + Random.Range(0.15f, 0.5f);
                nextBurst = t + Random.Range(calmTime.x, calmTime.y);
            }
            if (t < burstEnd) k = Random.value > 0.5f ? 1f : Random.Range(0.05f, 0.35f);
            float pulse = 1f - glowPulse + glowPulse * (0.5f + 0.5f * Mathf.Sin(t * 2.1f));
            if (main != null) SetAlpha(main, baseMainAlpha * Mathf.Lerp(0.4f, 1f, k));
            if (glow != null) SetAlpha(glow, baseGlowAlpha * k * pulse);
        }

        private static void SetAlpha(Graphic g, float a)
        {
            Color c = g.color;
            if (Mathf.Approximately(c.a, a)) return;
            c.a = a;
            g.color = c;
        }
    }
}
