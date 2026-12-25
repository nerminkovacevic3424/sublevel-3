using UnityEngine;

namespace HorrorGame.Environment
{
    /// <summary>A police car's light bar (two flashes, a pause) or a searchlight that sweeps from side to side.</summary>
    public class BeaconLight : MonoBehaviour
    {
        [SerializeField] private Light[] lights;
        [Tooltip("Seconds for one round of flashes. 0 = always on.")]
        [SerializeField] private float period = 1.1f;
        [SerializeField] private float offset;
        [Tooltip("Degrees to each side. 0 = stands still.")]
        [SerializeField] private float sweep;
        [SerializeField] private float sweepSeconds = 11f;

        private Quaternion straight;

        private void Awake() => straight = transform.localRotation;

        private void Update()
        {
            if (period > 0f)
                for (int i = 0; i < lights.Length; i++)
                {
                    float t = Mathf.Repeat(Time.time / period + offset + (float)i / lights.Length, 1f);
                    lights[i].enabled = t < 0.1f || (t > 0.17f && t < 0.27f);
                }
            if (sweep > 0f)
                transform.localRotation = Quaternion.Euler(0f, sweep * Mathf.Sin(Time.time * 2f * Mathf.PI / sweepSeconds), 0f) * straight;
        }
    }
}
