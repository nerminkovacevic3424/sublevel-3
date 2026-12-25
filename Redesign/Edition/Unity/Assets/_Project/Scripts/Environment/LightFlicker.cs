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
            var c=lamp.color;
            if(Mathf.Min(c.r,c.g,c.b)>.45f) lamp.color=Color.Lerp(c,new Color(.59f,.93f,.87f),.57f);
            else if(c.r>c.g*1.15f && c.g>.18f) lamp.color=Color.Lerp(c,new Color(1f,.49f,.15f),.4f);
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
            if (t < stutterEnd) {
                float remaining=(stutterEnd-t)/Mathf.Max(stutterLength,.001f);
                level*=.09f+.91f*Mathf.Pow(1f-remaining,3f);
                level+=.42f*Mathf.Exp(-Mathf.Pow((remaining-.68f)*14f,2));
            }
            lamp.intensity = baseIntensity * level;
            if (buzz != null) buzz.volume = baseBuzz * Mathf.Clamp01(level);
        }
    }
}
