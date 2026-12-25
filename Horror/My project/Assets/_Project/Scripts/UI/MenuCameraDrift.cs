using UnityEngine;

namespace HorrorGame.UI
{
    /// <summary>
    /// The main-menu camera breathes: a slow handheld sway and a very slow creep forward
    /// down the corridor that resets unseen (the fader covers the jump when the scene starts).
    /// </summary>
    public class MenuCameraDrift : MonoBehaviour
    {
        [SerializeField] private float swayPosition = 0.04f;
        [SerializeField] private float swayAngle = 0.8f;
        [SerializeField] private float creepSpeed = 0.05f;
        [SerializeField] private float creepDistance = 2.5f;

        private Vector3 startPosition;
        private Quaternion startRotation;

        private void Awake()
        {
            startPosition = transform.localPosition;
            startRotation = transform.localRotation;
        }

        private void Update()
        {
            float t = Time.unscaledTime;
            float creep = Mathf.PingPong(t * creepSpeed, creepDistance);
            Vector3 sway = new Vector3(Mathf.Sin(t * 0.31f) + Mathf.Sin(t * 0.73f) * 0.4f, Mathf.Sin(t * 0.47f) * 0.6f, 0f) * swayPosition;
            transform.localPosition = startPosition + (startRotation * Vector3.forward) * creep + sway;
            transform.localRotation = startRotation * Quaternion.Euler(Mathf.Sin(t * 0.37f) * swayAngle * 0.6f, Mathf.Sin(t * 0.23f) * swayAngle, Mathf.Sin(t * 0.29f) * swayAngle * 0.3f);
        }
    }
}
