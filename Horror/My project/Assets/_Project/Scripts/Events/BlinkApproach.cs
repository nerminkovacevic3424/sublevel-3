using System.Collections;
using HorrorGame.AI;
using HorrorGame.Fear;
using HorrorGame.Player;
using UnityEngine;

namespace HorrorGame.Events
{
    /// <summary>
    /// The lights fail. When they come back somebody stands at the end of the corridor. They fail
    /// again, and each time it is closer; the last time it is in your face. Then it was never there.
    /// The places are worked out from where the player looks, so it works in any long enough room.
    /// </summary>
    public class BlinkApproach : MonoBehaviour, IScarePart
    {
        [Tooltip("The figure: a monster's body without its brain. Off until needed.")]
        [SerializeField] private GameObject figure;
        [Tooltip("Distances from the player, one after another (metres).")]
        [SerializeField] private float[] distances = { 11f, 7f, 3.6f, 1.15f };
        [SerializeField] private Vector2 darkTime = new Vector2(0.28f, 0.5f);
        [SerializeField] private float seenTime = 0.75f;
        [SerializeField] private float lastTime = 0.45f;
        [SerializeField] private float radius = 18f;
        [SerializeField] private float finalFear = 45f;
        [SerializeField] private AudioSource source;
        [SerializeField] private AudioClip[] lightClips;
        [SerializeField] private AudioClip[] screams;

        private readonly Blackout blackout = new Blackout();

        public bool IsPlaying { get; private set; }
        public GameObject Figure => figure;

        private void Awake() => figure.SetActive(false);

        private void OnDisable()
        {
            blackout.Off();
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
            for (int i = 0; i < distances.Length; i++)
            {
                float dark = Random.Range(darkTime.x, darkTime.y) + (i == 0 ? 0.5f : 0f);
                blackout.On(player.Position, radius, dark);
                Play(lightClips);
                yield return new WaitForSeconds(dark);

                // Straight ahead of wherever they look by now, as far as there is room.
                Vector3 ahead = player.EyeForward;
                ahead.y = 0f;
                ahead.Normalize();
                float room = 30f;
                if (Physics.SphereCast(player.Position + Vector3.up, 0.3f, ahead, out RaycastHit wall, 30f, 1, QueryTriggerInteraction.Ignore)) room = wall.distance;
                float distance = Mathf.Min(distances[i], Mathf.Max(room - 0.35f, 0.9f));
                Vector3 at = player.Position + ahead * distance;
                if (Physics.Raycast(at + Vector3.up, Vector3.down, out RaycastHit floor, 3f, 1, QueryTriggerInteraction.Ignore)) at = floor.point;
                figure.transform.SetPositionAndRotation(at, Quaternion.LookRotation(-ahead));
                figure.SetActive(true);
                bool last = i == distances.Length - 1;
                if (last)
                {
                    Play(screams);
                    if (player.TryGetComponent(out PlayerFear fear)) fear.AddFear(finalFear);
                    if (player.TryGetComponent(out PlayerLook look)) look.AddShake(0.8f);
                }
                blackout.Off();
                yield return new WaitForSeconds(last ? lastTime : seenTime);
                figure.SetActive(false);
            }
            blackout.On(player.Position, radius, 0.9f);
            yield return new WaitForSeconds(0.9f);
            blackout.Off();
            IsPlaying = false;
        }

        private void Play(AudioClip[] clips)
        {
            if (source != null && clips != null && clips.Length > 0) source.PlayOneShot(clips[Random.Range(0, clips.Length)]);
        }
    }
}
