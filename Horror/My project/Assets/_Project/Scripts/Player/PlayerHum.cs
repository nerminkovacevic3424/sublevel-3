using HorrorGame.AI;
using HorrorGame.Story;
using UnityEngine;

namespace HorrorGame.Player
{
    /// <summary>
    /// Dan hums while the button is held. Those who listened stand still for a few seconds; everything else hears a man
    /// humming. And the Core learns his voice a little better every time (see OwnVoice).
    /// </summary>
    public class PlayerHum : MonoBehaviour
    {
        [SerializeField] private PlayerInputHandler input;
        [SerializeField] private Combat.Health health;
        [SerializeField] private AudioSource source;
        [Tooltip("Humming for less than this does nothing.")]
        [SerializeField] private float breath = 0.6f;
        [SerializeField] private float reach = 10f;
        [SerializeField] private float calmFor = 4.5f;
        [Tooltip("Before the same creature can be calmed again, in seconds.")]
        [SerializeField] private float restFor = 20f;
        [SerializeField] private float volume = 0.75f;

        private StoryDirector story;
        private float held, nextTouch;
        private bool counted;

        public bool IsHumming { get; private set; }

        private void Start() => story = FindAnyObjectByType<StoryDirector>();

        private void Update()
        {
            bool on = input.HumHeld && input.GameplayInputEnabled && health.IsAlive;
            if (on != IsHumming)
            {
                IsHumming = on;
                held = 0f;
                counted = false;
                if (on && !source.isPlaying) source.Play();
            }
            source.volume = Mathf.MoveTowards(source.volume, on ? volume : 0f, (on ? 2.5f : 4f) * Time.deltaTime);
            if (!on)
            {
                if (source.isPlaying && source.volume <= 0f) source.Pause(); // the tune goes on where it stopped
                return;
            }
            held += Time.deltaTime;
            if (held < breath || Time.time < nextTouch) return;
            nextTouch = Time.time + 0.5f;
            if (!counted) { counted = true; if (story != null) story.Hums++; }
            Vector3 here = transform.position;
            foreach (EnemyBrain e in EnemyRegistry.All)
                if (e != null && (e.transform.position - here).sqrMagnitude < reach * reach) e.Calm(calmFor, restFor);
            NoiseSystem.Emit(here, 6f, NoiseKind.Object, gameObject);
        }
    }
}
