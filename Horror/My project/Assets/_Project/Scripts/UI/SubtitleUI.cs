using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HorrorGame.UI
{
    /// <summary>Spoken lines (radio, tapes, thoughts) at the bottom of the screen, one after another.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class SubtitleUI : MonoBehaviour
    {
        private struct Line { public string speaker, text; public float seconds; public AudioClip clip; }

        [SerializeField] private CanvasGroup group;
        [SerializeField] private Text label;
        [SerializeField] private AudioSource source;
        [SerializeField] private Color speakerColor = new Color(0.95f, 0.72f, 0.38f);
        [SerializeField] private float fadeSpeed = 5f;

        private static SubtitleUI instance;
        private readonly Queue<Line> queue = new Queue<Line>();
        private float left;
        private bool showing;
        private float speakingUntil;

        /// <summary>1 when nobody speaks, down to a third while somebody does: music and ambience multiply by it.</summary>
        public static float Hush { get; private set; } = 1f;

        public static bool IsBusy => instance != null && (instance.showing || instance.queue.Count > 0);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { instance = null; Hush = 1f; }

        private void Awake() { instance = this; group.alpha = 0f; HorrorGame.Core.ClearSpeech.Set(source); }
        private void OnDestroy() { if (instance == this) { instance = null; Hush = 1f; } }

        /// <summary>Adds a line. Without a time it stays as long as it takes to read.</summary>
        public static void Say(string speaker, string text, float seconds = 0f, AudioClip clip = null)
        {
            if (instance == null || string.IsNullOrEmpty(text)) return;
            instance.queue.Enqueue(new Line { speaker = speaker, text = text, seconds = seconds > 0f ? seconds : ReadingTime(text), clip = clip });
        }

        public static float ReadingTime(string text) => 1.6f + text.Length * 0.052f;

        public static void Clear()
        {
            if (instance == null) return;
            instance.queue.Clear();
            instance.left = 0f;
        }

        private void Update()
        {
            left -= Time.deltaTime;
            if (left <= 0f && queue.Count > 0)
            {
                Line line = queue.Dequeue();
                left = line.clip != null ? Mathf.Max(line.seconds, line.clip.length + 0.15f) : line.seconds;
                showing = true;
                label.text = string.IsNullOrEmpty(line.speaker) ? "<i>" + line.text + "</i>"
                    : $"<color=#{ColorUtility.ToHtmlStringRGB(speakerColor)}>{line.speaker.ToUpperInvariant()}</color>   {line.text}";
                if (source != null && line.clip != null)
                {
                    source.PlayOneShot(line.clip);
                    speakingUntil = Time.time + line.clip.length;
                }
            }
            else if (left <= 0f) showing = false;
            bool speaking = Time.time < speakingUntil;
            Hush = Mathf.MoveTowards(Hush, speaking ? 0.35f : 1f, (speaking ? 3f : 0.7f) * Time.deltaTime);
            group.alpha = Mathf.MoveTowards(group.alpha, showing ? 1f : 0f, fadeSpeed * Time.deltaTime);
        }
    }
}
