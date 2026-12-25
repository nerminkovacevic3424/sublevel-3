using HorrorGame.AI;
using HorrorGame.Events;
using HorrorGame.Map;
using HorrorGame.UI;
using UnityEngine;
using UnityEngine.AI;

namespace HorrorGame.Story
{
    /// <summary>
    /// The more Dan hums, the better the Core knows his voice: from Sublevel 4 on it calls from dark rooms with it. Nobody is
    /// ever there. Without a single hum it stays quiet.
    /// </summary>
    public class OwnVoice : MonoBehaviour
    {
        [SerializeField] private StoryDirector story;
        [SerializeField] private AudioSource source;
        [SerializeField] private AudioClip[] clips = new AudioClip[0];
        [Tooltip("Seconds between two calls: after the first hum, and once it knows him well.")]
        [SerializeField] private float rarely = 210f, often = 50f;
        [SerializeField] private int knownAfter = 20;
        [SerializeField] private float near = 8f, far = 16f;

        private float next = -1f;
        private int last = -1;

        /// <summary>How often it has called (for the automatic test).</summary>
        public int Calls { get; private set; }

        public float Pause => Mathf.Lerp(rarely, often, (story.Hums - 1f) / Mathf.Max(1, knownAfter - 1));

        private void Update()
        {
            if (story.Hums == 0 || clips.Length == 0) return;
            if (next < 0f) next = Time.time + Pause * Random.Range(0.6f, 1f);
            if (Time.time < next) return;
            next = Time.time + 6f; // not now: try again soon
            int level = MapTracker.Instance != null ? MapTracker.Instance.Level : -1;
            if (level <= 0 || level == 4 || SubtitleUI.IsBusy || story.IsWaiting || MusicDirector.Level != MusicDirector.Danger.Calm) return;
            if (Call()) next = Time.time + Pause * Random.Range(0.8f, 1.25f);
        }

        /// <summary>From somewhere the player can't see.</summary>
        public bool Call()
        {
            PlayerTarget player = PlayerTarget.Current;
            if (player == null) return false;
            for (int i = 0; i < 12; i++)
            {
                Vector2 way = Random.insideUnitCircle.normalized * Random.Range(near, far);
                if (!NavMesh.SamplePosition(player.Position + new Vector3(way.x, 0f, way.y), out NavMeshHit hit, 2f, NavMesh.AllAreas)) continue;
                Vector3 at = hit.position + Vector3.up * 1.5f;
                if (!Physics.Linecast(player.EyePosition, at, 1, QueryTriggerInteraction.Ignore)) continue;
                source.transform.position = at;
                last = (last + Random.Range(1, Mathf.Max(2, clips.Length))) % clips.Length;
                source.PlayOneShot(clips[last]);
                Calls++;
                return true;
            }
            return false;
        }
    }
}
