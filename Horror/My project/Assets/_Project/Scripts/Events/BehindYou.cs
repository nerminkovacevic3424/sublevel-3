using System.Collections;
using HorrorGame.AI;
using HorrorGame.Fear;
using HorrorGame.Player;
using UnityEngine;

namespace HorrorGame.Events
{
    /// <summary>
    /// Somebody breathes right behind the player. If they turn round quickly enough it is standing
    /// there, for a blink. If they don't, it stays a breath.
    /// </summary>
    public class BehindYou : MonoBehaviour, IScarePart
    {
        [SerializeField] private GameObject figure;
        [SerializeField] private float distance = 1.05f;
        [SerializeField] private float waitForTurn = 6f;
        [SerializeField] private float turnAngle = 95f;
        [SerializeField] private float seenTime = 0.4f;
        [SerializeField] private float fearAmount = 45f;
        [Tooltip("3D: moved behind the player's head for the breath.")]
        [SerializeField] private AudioSource breathSource;
        [Tooltip("2D: the scream.")]
        [SerializeField] private AudioSource screamSource;
        [SerializeField] private AudioClip[] breaths;
        [SerializeField] private AudioClip[] screams;

        public bool IsPlaying { get; private set; }
        public GameObject Figure => figure;

        private void Awake() => figure.SetActive(false);

        private void OnDisable()
        {
            figure.SetActive(false);
            IsPlaying = false;
        }

        public void PlayScare()
        {
            if (!IsPlaying && isActiveAndEnabled) StartCoroutine(Run());
        }

        public void SkipScare() { }

        private IEnumerator Run()
        {
            PlayerTarget player = PlayerTarget.Current;
            if (player == null) yield break;
            IsPlaying = true;
            Vector3 ahead = Flat(player.EyeForward);
            breathSource.transform.position = player.EyePosition - ahead * 0.6f;
            if (breaths.Length > 0) breathSource.PlayOneShot(breaths[Random.Range(0, breaths.Length)]);
            for (float end = Time.time + waitForTurn; Time.time < end;)
            {
                Vector3 now = Flat(player.EyeForward);
                if (Vector3.Angle(now, ahead) > turnAngle)
                {
                    // Only where there is room for it; they may still turn further.
                    if (Physics.CheckCapsule(player.Position + now * distance + Vector3.up * 0.5f, player.Position + now * distance + Vector3.up * 1.5f, 0.2f, 1, QueryTriggerInteraction.Ignore)) { yield return null; continue; }
                    figure.transform.SetPositionAndRotation(player.Position + now * distance, Quaternion.LookRotation(-now));
                    figure.SetActive(true);
                    if (screams.Length > 0) screamSource.PlayOneShot(screams[Random.Range(0, screams.Length)]);
                    if (player.TryGetComponent(out PlayerFear fear)) fear.AddFear(fearAmount);
                    if (player.TryGetComponent(out PlayerLook look)) look.AddShake(0.8f);
                    yield return new WaitForSeconds(seenTime);
                    var torch = player.GetComponentInChildren<Lighting.Flashlight>();
                    if (torch != null) torch.Blackout(0.5f);
                    yield return new WaitForSeconds(0.05f);
                    figure.SetActive(false);
                    break;
                }
                yield return null;
            }
            IsPlaying = false;
        }

        private static Vector3 Flat(Vector3 v) { v.y = 0f; return v.normalized; }
    }
}
