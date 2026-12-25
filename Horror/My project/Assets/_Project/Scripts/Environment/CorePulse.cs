using UnityEngine;

namespace HorrorGame.Environment
{
    /// <summary>The thing in the reactor is alive: its veins light up from below with every beat, it breathes, and its lamps go with it.</summary>
    public class CorePulse : MonoBehaviour
    {
        [SerializeField] private Renderer[] glowing = new Renderer[0];
        [Tooltip("Swells a little with every beat.")]
        [SerializeField] private Transform body;
        [SerializeField] private Light[] lights = new Light[0];
        [SerializeField] private AudioSource beat;
        [SerializeField] private float beatsPerMinute = 26f;
        [ColorUsage(false, true)] [SerializeField] private Color colour = new Color(0.35f, 1.9f, 0.75f);
        [SerializeField] private float low = 0.35f, high = 1.6f;
        [SerializeField] private float swell = 0.018f;

        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        private MaterialPropertyBlock block;
        private float[] usual;
        private float phase;

        private void Awake()
        {
            block = new MaterialPropertyBlock();
            usual = new float[lights.Length];
            for (int i = 0; i < lights.Length; i++) usual[i] = lights[i].intensity;
        }

        private void Update()
        {
            float before = phase;
            phase = Mathf.Repeat(phase + Time.deltaTime * beatsPerMinute / 60f, 1f);
            if (phase < before && beat != null && beat.clip != null) beat.PlayOneShot(beat.clip);
            // Two knocks, like a heart: a strong one and a weaker one after it.
            float k = Mathf.Exp(-phase * 7f) + 0.6f * Mathf.Exp(-Mathf.Abs(phase - 0.27f) * 11f);
            block.SetColor(Emission, colour * Mathf.Lerp(low, high, Mathf.Clamp01(k)));
            foreach (Renderer r in glowing) if (r != null) r.SetPropertyBlock(block);
            for (int i = 0; i < lights.Length; i++) lights[i].intensity = usual[i] * (0.6f + 0.6f * k);
            if (body != null) body.localScale = Vector3.one * (1f + swell * k);
        }
    }
}
