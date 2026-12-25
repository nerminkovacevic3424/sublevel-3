using HorrorGame.Saving;
using UnityEngine;
using UnityEngine.Events;

namespace HorrorGame.Interaction
{
    /// <summary>
    /// Counts events (e.g. three override switches) and opens when it reaches Target. Each
    /// count lights the next lamp; at the target, objects in Enable When Complete switch on,
    /// Disable When Complete switch off and On Complete fires once. Saved: the count.
    /// </summary>
    public class CounterGate : MonoBehaviour, ISaveable
    {
        [SerializeField] private int target = 3;
        [SerializeField] private Renderer[] lamps;
        [SerializeField] private Material lampOff;
        [SerializeField] private Material lampOn;
        [SerializeField] private GameObject[] enableWhenComplete;
        [SerializeField] private GameObject[] disableWhenComplete;
        [SerializeField] private UnityEvent onComplete;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip stepClip;
        [SerializeField] private AudioClip completeClip;

        public int Count { get; private set; }
        public bool IsComplete => Count >= target;

        private void Awake() => Apply();

        /// <summary>One more (hook this to a switch's event).</summary>
        public void Increment()
        {
            if (IsComplete) return;
            Count++;
            Apply();
            if (IsComplete)
            {
                if (audioSource != null && completeClip != null) audioSource.PlayOneShot(completeClip);
                onComplete?.Invoke();
            }
            else if (audioSource != null && stepClip != null) audioSource.PlayOneShot(stepClip);
        }

        private void Apply()
        {
            if (lamps != null)
                for (int i = 0; i < lamps.Length; i++)
                    if (lamps[i] != null) lamps[i].sharedMaterial = i < Count ? lampOn : lampOff;
            if (enableWhenComplete != null) foreach (GameObject go in enableWhenComplete) if (go != null) go.SetActive(IsComplete);
            if (disableWhenComplete != null) foreach (GameObject go in disableWhenComplete) if (go != null) go.SetActive(!IsComplete);
        }

        public string CaptureState() => Count.ToString();

        public void RestoreState(string state)
        {
            if (int.TryParse(state, out int n)) Count = Mathf.Clamp(n, 0, target);
            Apply();
        }
    }
}
