using UnityEngine;

namespace HorrorGame.Lighting
{
    /// <summary>
    /// Keeps a lamp's light-shaft cone in step with the lamp: when the light flickers, dims or
    /// switches off (power cuts, scares), the beam follows. Only added to lamps that change;
    /// steady lamps' cones need no script.
    /// </summary>
    public class LightShaft : MonoBehaviour
    {
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [SerializeField] private Light source;
        [SerializeField] private Renderer cone;
        [SerializeField] private Color color = new Color(1f, 0.9f, 0.75f, 0.05f);

        private float baseIntensity;
        private float lastFactor = -1f;
        private MaterialPropertyBlock block;

        private void Awake()
        {
            block = new MaterialPropertyBlock();
            baseIntensity = source != null ? Mathf.Max(source.intensity, 0.01f) : 1f;
        }

        private void LateUpdate()
        {
            if (source == null || cone == null) return;
            float factor = source.isActiveAndEnabled ? Mathf.Clamp(source.intensity / baseIntensity, 0f, 1.5f) : 0f;
            if (Mathf.Abs(factor - lastFactor) < 0.01f) return;
            lastFactor = factor;
            cone.enabled = factor > 0.01f;
            Color c = color;
            c.a *= factor;
            block.SetColor(ColorId, c);
            cone.SetPropertyBlock(block);
        }
    }
}
