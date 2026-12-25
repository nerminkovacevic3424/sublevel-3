using System.Collections;
using UnityEngine;

namespace HorrorGame.Events
{
    /// <summary>Something that should be dead throws itself forward, and slowly sinks back.</summary>
    public class Jerk : MonoBehaviour, IScarePart
    {
        [SerializeField] private Transform target;
        [Tooltip("World direction and distance of the lunge.")]
        [SerializeField] private Vector3 offset;
        [SerializeField] private Vector3 twist = new Vector3(14f, 0f, 9f);
        [SerializeField] private float outTime = 0.09f, holdTime = 0.35f, backTime = 2.4f;

        private bool busy;

        public void PlayScare() { if (!busy && target != null && isActiveAndEnabled) StartCoroutine(Run()); }

        public void SkipScare() { }

        private IEnumerator Run()
        {
            busy = true;
            Vector3 from = target.position;
            Quaternion turn = target.rotation;
            for (float t = 0f; t < 1f; t += Time.deltaTime / outTime) { Set(from, turn, t); yield return null; }
            for (float end = Time.time + holdTime; Time.time < end;) { Set(from, turn, 1f + 0.06f * Mathf.Sin(Time.time * 70f)); yield return null; }
            for (float t = 0f; t < 1f; t += Time.deltaTime / backTime) { Set(from, turn, 1f - Mathf.SmoothStep(0f, 1f, t)); yield return null; }
            target.SetPositionAndRotation(from, turn);
            busy = false;
        }

        private void Set(Vector3 from, Quaternion turn, float k) =>
            target.SetPositionAndRotation(from + offset * k, turn * Quaternion.Euler(twist * k));
    }
}
