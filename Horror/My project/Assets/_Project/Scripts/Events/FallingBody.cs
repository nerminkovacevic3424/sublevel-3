using System.Collections;
using HorrorGame.Interaction;
using UnityEngine;

namespace HorrorGame.Events
{
    /// <summary>A locker bursts open and the body inside topples out, and stays there.</summary>
    public class FallingBody : MonoBehaviour, IScarePart
    {
        [SerializeField] private HidingSpot locker;
        [Tooltip("Pivot at the feet: stands upright, falls forward around its X axis.")]
        [SerializeField] private Transform body;
        [SerializeField] private float fallTime = 0.75f;
        [SerializeField] private AudioSource source;
        [SerializeField] private AudioClip thud;

        private void Awake() => body.gameObject.SetActive(false);

        public void PlayScare() { if (isActiveAndEnabled) StartCoroutine(Run()); }

        public void SkipScare() => Lie();

        private IEnumerator Run()
        {
            Pose(0f);
            body.gameObject.SetActive(true);
            if (locker != null) locker.Swing(true, 0.18f);
            yield return new WaitForSeconds(0.3f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / fallTime)
            {
                Pose(t * t * t); // hesitates, then drops
                yield return null;
            }
            Lie();
            if (source != null && thud != null) source.PlayOneShot(thud);
        }

        private void Pose(float fallen) => body.localRotation = Quaternion.Euler(Mathf.Lerp(-90f, 0f, fallen), 0f, 0f);

        private void Lie()
        {
            Pose(1f);
            body.gameObject.SetActive(true);
        }
    }
}
