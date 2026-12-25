using UnityEngine;

namespace HorrorGame.Environment
{
    /// <summary>
    /// An unreliable lamp: a gentle wobble in brightness plus the occasional stutter where it
    /// cuts out for a moment. Optional buzz source dips with it.
    /// </summary>
    [RequireComponent(typeof(Light))]
    public class LightFlicker : MonoBehaviour
    {
        [SerializeField] private float wobble = 0.15f;
        [SerializeField] private float wobbleSpeed = 3f;
        [Tooltip("Seconds between stutters (random in this range).")]
        [SerializeField] private Vector2 stutterInterval = new Vector2(2f, 7f);
        [SerializeField] private float stutterLength = 0.35f;
        [SerializeField] private AudioSource buzz;

        private Light lamp;
        private float baseIntensity;
        private float baseBuzz;
        private float nextStutter;
        private float stutterEnd;
        private float seed;

        private void Awake()
        {
            lamp = GetComponent<Light>();
            baseIntensity = lamp.intensity;
            if (buzz != null) baseBuzz = buzz.volume;
            seed = Random.value * 100f;
            nextStutter = Time.time + Random.Range(stutterInterval.x, stutterInterval.y);
        }

        private void Update()
        {
            float t = Time.time;
            if (t >= nextStutter)
            {
                stutterEnd = t + stutterLength;
                nextStutter = t + Random.Range(stutterInterval.x, stutterInterval.y);
            }

            float level = 1f - wobble + wobble * Mathf.PerlinNoise(seed, t * wobbleSpeed) * 2f;
            if (t < stutterEnd) level *= Random.value > 0.5f ? 0.05f : 0.7f;
            lamp.intensity = baseIntensity * level;
            if (buzz != null) buzz.volume = baseBuzz * Mathf.Clamp01(level);
        }
    }
}
