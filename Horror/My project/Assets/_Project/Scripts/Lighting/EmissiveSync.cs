using UnityEngine;

namespace HorrorGame.Lighting
{
    /// <summary>
    /// Makes a lamp's bulb glow with its light: same colour, brightness following the light's
    /// intensity, dark when the light is off. So flicker, stutters and power cuts read on the
    /// fixture too. Uses a property block (no material copies) and only writes when the light
    /// actually changed.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public class EmissiveSync : MonoBehaviour
    {
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [SerializeField] private Light source;
        [Tooltip("Emission (HDR) per unit of light intensity.")]
        [SerializeField] private float glowPerIntensity = 2.2f;
        [SerializeField] private float maxGlow = 9f;

        private Renderer target;
        private MaterialPropertyBlock block;
        private float lastValue = -1f;

        public void SetSource(Light light) => source = light;

        private void Awake()
        {
            target = GetComponent<Renderer>();
            block = new MaterialPropertyBlock();
        }

        private void LateUpdate()
        {
            if (source == null) return;
            float value = source.isActiveAndEnabled ? source.intensity : 0f;
            if (Mathf.Abs(value - lastValue) < 0.01f) return;
            lastValue = value;

            // Created here too, in case LateUpdate runs before Awake (scripts reloaded during Play).
            if (target == null) target = GetComponent<Renderer>();
            if (block == null) block = new MaterialPropertyBlock();

            float glow = Mathf.Min(value * glowPerIntensity, maxGlow);
            Color c = source.color;
            target.GetPropertyBlock(block);
            block.SetColor(EmissionColor, c * glow);
            block.SetColor(BaseColor, Color.Lerp(new Color(0.08f, 0.08f, 0.08f), c, Mathf.Clamp01(glow)));
            target.SetPropertyBlock(block);
        }
    }
}
