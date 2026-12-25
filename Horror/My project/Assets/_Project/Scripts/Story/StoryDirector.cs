using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HorrorGame.Core;
using HorrorGame.Events;
using HorrorGame.Items;
using HorrorGame.Map;
using HorrorGame.Saving;
using HorrorGame.UI;
using UnityEngine;

namespace HorrorGame.Story
{
    /// <summary>
    /// Plays the story as the player gets to it: radio calls and thoughts when an objective starts, a
    /// room is entered or a note is read. Every beat is heard once per game (saved), one at a time, and
    /// never in the middle of a fight. A radio call waits for the player's button before Dan answers; how
    /// often they answered decides the ending, and what they answered comes back later.
    /// </summary>
    public class StoryDirector : MonoBehaviour, ISaveable
    {
        [SerializeField] private StoryScript script;
        [Tooltip("How long a radio call waits for an answer.")]
        [SerializeField] private float patience = 9f;
        [Tooltip("What comes back when the player never answered.")]
        [SerializeField] private StoryLine overheard;

        private readonly HashSet<string> heard = new HashSet<string>();
        private readonly List<(StoryBeat beat, float at)> waiting = new List<(StoryBeat, float)>();
        private PlayerInventory inventory;
        private Player.PlayerInputHandler input;
        private float quietSince;

        public StoryScript Script => script;
        public bool Heard(string id) => heard.Contains(id);

        /// <summary>How often the player has answered the voice on the radio.</summary>
        public int Replies { get; private set; }
        /// <summary>How often the player has hummed: it learns from that, too.</summary>
        public int Hums { get; set; }
        /// <summary>A call is waiting for the button.</summary>
        public bool IsWaiting { get; private set; }

        private readonly List<string> answered = new List<string>();
        private bool replyPressed, talking;

        private void Start()
        {
            if (GameManager.Instance != null) GameManager.Instance.ObjectiveChanged += OnObjective;
            if (MapTracker.Instance != null) MapTracker.Instance.RoomEntered += OnRoom;
            inventory = FindAnyObjectByType<PlayerInventory>();
            if (inventory != null) inventory.NoteAdded += OnNote;
            input = FindAnyObjectByType<Player.PlayerInputHandler>();
            if (input != null) input.ReplyPressed += Reply;
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null) GameManager.Instance.ObjectiveChanged -= OnObjective;
            if (MapTracker.Instance != null) MapTracker.Instance.RoomEntered -= OnRoom;
            if (inventory != null) inventory.NoteAdded -= OnNote;
            if (input != null) input.ReplyPressed -= Reply;
        }

        /// <summary>The player presses the button of the radio.</summary>
        public void Reply() { if (IsWaiting) replyPressed = true; }

        /// <summary>A new game has begun (the intro is over).</summary>
        public void Begin() => Cue(StoryCue.Begin, "", -1);

        private void OnObjective(ObjectiveData objective, bool announce)
        {
            if (announce && objective != null) Cue(StoryCue.Objective, objective.name, -1);
        }

        /// <summary>A scene is over (its On Finished).</summary>
        public void SceneOver(string scene) => Cue(StoryCue.Scene, scene, -1);

        private void OnRoom(string room) => Cue(StoryCue.Room, room, MapTracker.Instance.Level);
        private void OnNote(NoteData note) => Cue(StoryCue.Note, note.name, -1);

        private void Cue(StoryCue cue, string key, int level)
        {
            if (script == null) return;
            foreach (StoryBeat b in script.beats)
                if (b.cue == cue && (key == "" || b.key == key) && (cue != StoryCue.Room || b.level == level) && heard.Add(b.id))
                    waiting.Add((b, Time.time + b.delay));
        }

        private void Update()
        {
            if (waiting.Count == 0 || talking) return;
            // Nobody listens to a radio while running for their life, or falling down a shaft.
            if (MusicDirector.Level == MusicDirector.Danger.Chase || SubtitleUI.IsBusy
                || (input != null && !input.GameplayInputEnabled)) quietSince = Time.time;
            if (Time.time < quietSince + 0.6f) return;
            int first = waiting.FindIndex(w => Time.time >= w.at);
            if (first < 0) return;
            StoryBeat beat = waiting[first].beat;
            waiting.RemoveAt(first);
            // Words about a room on a level that was left in the meantime make no sense any more.
            if (beat.cue == StoryCue.Room && MapTracker.Instance != null && MapTracker.Instance.Level != beat.level) return;
            StartCoroutine(Tell(beat));
        }

        private IEnumerator Tell(StoryBeat beat)
        {
            talking = true;
            Say(beat.lines);
            if (beat.echo) Say(new[] { Echo() });
            if (beat.answer != null && beat.answer.Length > 0)
            {
                while (SubtitleUI.IsBusy) yield return null;
                yield return new WaitForSeconds(0.15f);
                IsWaiting = true;
                replyPressed = false;
                for (float t = 0f; t < patience && !replyPressed && MusicDirector.Level != MusicDirector.Danger.Chase; t += Time.deltaTime)
                {
                    ReplyPromptUI.Show(1f - t / patience);
                    yield return null;
                }
                ReplyPromptUI.Hide();
                IsWaiting = false;
                if (replyPressed)
                {
                    Replies++;
                    answered.Add(beat.id);
                    Say(beat.answer);
                }
            }
            if (beat.after != null) Say(beat.after);
            talking = false;
        }

        private static void Say(StoryLine[] lines)
        {
            if (lines == null) return;
            float seconds = 0f;
            foreach (StoryLine line in lines)
            {
                SubtitleUI.Say(line.speaker, line.text, line.seconds, line.clip);
                seconds += line.seconds > 0f ? line.seconds : SubtitleUI.ReadingTime(line.text);
            }
            SoundGate.Hush(seconds + 6f);
        }

        /// <summary>One of Dan's answers from earlier in this game, spoken by something that isn't Dan.</summary>
        private StoryLine Echo()
        {
            foreach (string id in answered)
                foreach (StoryBeat b in script.beats)
                    if (b.id == id && b.answer != null)
                        foreach (StoryLine l in b.answer)
                            if (l.echo != null) return new StoryLine { speaker = "Dan?", text = l.text, clip = l.echo, seconds = l.echo.length + 0.8f };
            return overheard;
        }

        // --- Save system
        // Every beat that was heard; "#r" how often they answered, "#h" how often they hummed, "#a" which calls they answered.
        public string CaptureState() =>
            string.Join(",", heard.Where(id => !waiting.Any(w => w.beat.id == id)).Append("#r" + Replies).Append("#h" + Hums).Concat(answered.Select(a => "#a" + a)));

        public void RestoreState(string state)
        {
            heard.Clear();
            waiting.Clear();
            answered.Clear();
            Replies = 1; // saves from before the button existed: Dan always answered
            Hums = 0;
            foreach (string id in (state ?? "").Split(','))
            {
                if (id.Length == 0) continue;
                if (id.StartsWith("#a")) answered.Add(id.Substring(2));
                else if (id.StartsWith("#r")) Replies = int.Parse(id.Substring(2));
                else if (id.StartsWith("#h")) Hums = int.Parse(id.Substring(2));
                else heard.Add(id);
            }
        }
    }
}
