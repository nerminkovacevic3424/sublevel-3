using System.Collections;
using HorrorGame.Saving;
using UnityEngine;
using UnityEngine.Events;

namespace HorrorGame.Environment
{
    /// <summary>
    /// Floodwater that can be drained: Drain() lowers the water surface to Drained Y over
    /// Duration seconds (with a gurgling loop), then switches off the blockers that kept the
    /// player out of the deep water, switches on Enable When Drained and fires On Drained.
    /// Saved: loading a drained state puts the water straight at the bottom.
    /// </summary>
    public class WaterLevel : MonoBehaviour, ISaveable
    {
        [SerializeField] private Transform water;
        [SerializeField] private float drainedY = -3.3f;
        [SerializeField] private float duration = 9f;
        [SerializeField] private GameObject[] disableWhenDrained;
        [SerializeField] private GameObject[] enableWhenDrained;
        [SerializeField] private UnityEvent onDrained;
        [SerializeField] private AudioSource drainSource;

        public bool IsDrained { get; private set; }
        private bool draining;

        public void Drain()
        {
            if (IsDrained || draining) return;
            StartCoroutine(DrainRoutine());
        }

        private IEnumerator DrainRoutine()
        {
            draining = true;
            if (drainSource != null) drainSource.Play();
            float startY = water != null ? water.position.y : drainedY;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / duration);
                if (water != null) SetY(Mathf.Lerp(startY, drainedY, k));
                if (drainSource != null) drainSource.volume = Mathf.Lerp(1f, 0.2f, k);
                yield return null;
            }
            if (drainSource != null) drainSource.Stop();
            draining = false;
            IsDrained = true;
            Apply();
            onDrained?.Invoke();
        }

        private void SetY(float y)
        {
            Vector3 p = water.position;
            water.position = new Vector3(p.x, y, p.z);
        }

        private void Apply()
        {
            if (IsDrained && water != null) SetY(drainedY);
            if (disableWhenDrained != null) foreach (GameObject go in disableWhenDrained) if (go != null) go.SetActive(!IsDrained);
            if (enableWhenDrained != null) foreach (GameObject go in enableWhenDrained) if (go != null) go.SetActive(IsDrained);
        }

        public string CaptureState() => IsDrained ? "1" : "0";

        public void RestoreState(string state)
        {
            IsDrained = state == "1";
            Apply();
        }
    }
}
