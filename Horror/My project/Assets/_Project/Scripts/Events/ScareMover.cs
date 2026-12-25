using System.Collections;
using UnityEngine;

namespace HorrorGame.Events
{
    /// <summary>Something that crosses the view and is gone: a figure running past a door, a wheelchair that rolls by itself, a body that drops.</summary>
    public class ScareMover : MonoBehaviour, IScarePart
    {
        [SerializeField] private Transform mover;
        [SerializeField] private Vector3 from, to;
        [SerializeField] private Vector3 fromEuler, toEuler;
        [SerializeField] private float seconds = 1f;
        [Tooltip("Falls: fast at the end. Otherwise it slows down as it arrives, or keeps its speed.")]
        [SerializeField] private bool falls;
        [SerializeField] private bool slowsDown;
        [SerializeField] private bool visibleBefore;
        [SerializeField] private bool staysAfter;
        [Tooltip("For a walking or running figure (m/s for its Animator).")]
        [SerializeField] private float animatorSpeed;
        [SerializeField] private AudioSource source;
        [SerializeField] private AudioClip startClip, endClip;

        private void Awake()
        {
            Pose(0f);
            mover.gameObject.SetActive(visibleBefore);
        }

        public void PlayScare() => StartCoroutine(Run());

        private IEnumerator Run()
        {
            mover.gameObject.SetActive(true);
            if (animatorSpeed > 0f && mover.GetComponentInChildren<Animator>() is Animator a) a.SetFloat("Speed", animatorSpeed);
            if (source != null) source.transform.position = mover.position;
            if (source != null && startClip != null) source.PlayOneShot(startClip);
            for (float t = 0f; t < 1f; t += Time.deltaTime / Mathf.Max(seconds, 0.05f))
            {
                Pose(falls ? t * t : slowsDown ? 1f - (1f - t) * (1f - t) : t);
                if (source != null) source.transform.position = mover.position;
                yield return null;
            }
            Pose(1f);
            if (source != null && endClip != null) source.PlayOneShot(endClip);
            if (!staysAfter) mover.gameObject.SetActive(false);
        }

        public void SkipScare()
        {
            Pose(1f);
            mover.gameObject.SetActive(staysAfter);
        }

        private void Pose(float k) => mover.SetPositionAndRotation(Vector3.Lerp(from, to, k), Quaternion.Slerp(Quaternion.Euler(fromEuler), Quaternion.Euler(toEuler), k));
    }
}
