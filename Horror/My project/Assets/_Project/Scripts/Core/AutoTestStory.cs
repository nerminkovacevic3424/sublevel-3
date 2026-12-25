using System.Collections;
using System.Linq;
using HorrorGame.AI;
using HorrorGame.Events;
using HorrorGame.Items;
using HorrorGame.Player;
using HorrorGame.Story;
using HorrorGame.UI;
using UnityEngine;

namespace HorrorGame.Core
{
    /// <summary>Automated checks for the scares, the story and the intro (see AutoTest).</summary>
    internal static class AutoTestStory
    {
        private static int LampsOn() => Object.FindObjectsByType<Light>().Count(l => l.enabled && l.GetComponentInParent<PlayerMotor>() == null && l.GetComponentInParent<Environment.BeaconLight>() == null);

        internal static IEnumerator Scares(PlayerMotor motor, System.Func<string, IEnumerator> shot, System.Action<PlayerMotor, Vector3, Vector3> teleport, string root = "Phase21_Scares")
        {
            foreach (EnemyBrain b in Object.FindObjectsByType<EnemyBrain>()) b.gameObject.SetActive(false);
            var blink = Object.FindObjectsByType<BlinkApproach>().First(b => b.transform.root.name == root);
            var behind = Object.FindObjectsByType<BehindYou>().First(b => b.transform.root.name == root);
            foreach (ScareEvent s in Object.FindObjectsByType<ScareEvent>().Where(s => s.transform.root.name == root).OrderBy(s => s.name))
            {
                Vector3 at = s.transform.position; at.y = 0.05f;
                // Looking at whatever it is about: its own parts, or down the longest side of the room.
                Transform part = s.transform.childCount > 0 ? s.transform.GetChild(0) : null;
                Vector3 look = part != null && (part.position - at).magnitude > 0.6f && part.position.sqrMagnitude > 1f ? part.position + Vector3.up : at + Vector3.up * 1.4f + Longest(at);
                if (s.name == "Scare_LockerRattle") look = new Vector3(-11.6f, 1.2f, 10f);
                if (s.name == "Scare_ControlLocker") look = new Vector3(110.6f, 1.2f, 14f);
                if (s.name == "Scare_BodyGone") { at += new Vector3(1.9f, 0f, -1.6f); look = s.transform.position; }
                if (s.name == "Scare_Tank") look = Object.FindObjectsByType<Transform>().Where(t => t.name == "F_Corpse").OrderBy(t => (t.position - at).sqrMagnitude).First().position + Vector3.up;
                int lamps = LampsOn();
                bool before = s.HasFired;
                teleport(motor, at, look);
                yield return null;
                yield return shot(s.name + "_a");
                float end = Time.time + 1.5f;
                while (!s.HasFired && Time.time < end) yield return null;
                bool byItself = s.HasFired && !before;
                if (!s.HasFired) s.Play();
                bool seen = false;
                bool blinks = s.name.EndsWith("Blink"), turns = s.name.EndsWith("Behind");
                for (float t = 0f; t < (blinks ? 6.5f : 5f);)
                {
                    if (turns && t > 0.9f) motor.GetComponent<PlayerLook>().SetView(motor.transform.eulerAngles.y + 170f, 0f);
                    if (turns && t > 0.9f) turns = false;
                    float started = Time.time;
                    GameObject figure = blinks ? blink.Figure : behind.Figure;
                    if ((blinks || s.name.EndsWith("Behind")) && figure.activeSelf) { seen = true; yield return shot(s.name + $"_{t:0.0}"); }
                    else if (!blinks && !s.name.EndsWith("Behind") && (t < 1.4f || t > 4f)) yield return shot(s.name + $"_{t:0.0}");
                    yield return new WaitForSeconds(0.22f);
                    t += Time.time - started;
                }
                yield return new WaitForSeconds(2f);
                bool figures = blinks || s.name.EndsWith("Behind");
                AutoTestChecks.Result(s.HasFired && (!figures || seen) && !blink.Figure.activeSelf && !behind.Figure.activeSelf && Mathf.Abs(LampsOn() - lamps) <= 1,
                    $"{s.name}: fired by itself={byItself}, figure seen={(figures ? seen.ToString() : "-")}, lamps {lamps} -> {LampsOn()}");
            }
            if (root != "Phase21_Scares") yield break;
            // The small ones, each once.
            var director = Object.FindAnyObjectByType<ScareDirector>();
            teleport(motor, new Vector3(-10f, 0.05f, 9.6f), new Vector3(-11.6f, 1.2f, 9.6f));
            yield return new WaitForSeconds(0.4f);
            int before2 = LampsOn();
            bool rattle = director.Try(2, PlayerTarget.Current);
            yield return new WaitForSeconds(2f);
            bool lamp = director.Try(3, PlayerTarget.Current);
            yield return new WaitForSeconds(4f);
            teleport(motor, new Vector3(-9f, 0.05f, 6f), new Vector3(-4f, 1.2f, 6f));
            yield return new WaitForSeconds(0.4f);
            bool knock = director.Try(1, PlayerTarget.Current);
            AutoTestChecks.Result(rattle && lamp && knock && Mathf.Abs(LampsOn() - before2) <= 1, $"Small scares: locker={rattle}, lamp={lamp} (lamps {before2} -> {LampsOn()}), knock={knock}");
        }

        private static Vector3 Longest(Vector3 at)
        {
            Vector3 best = Vector3.forward;
            float far = 0f;
            foreach (Vector3 d in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
            {
                float free = Physics.Raycast(at + Vector3.up, d, out RaycastHit hit, 40f, 1, QueryTriggerInteraction.Ignore) ? hit.distance : 40f;
                if (free > far) { far = free; best = d; }
            }
            return best * 5f;
        }

        internal static IEnumerator Beats(PlayerMotor motor, System.Func<string, IEnumerator> shot, System.Action<PlayerMotor, Vector3, Vector3> teleport)
        {
            foreach (EnemyBrain b in Object.FindObjectsByType<EnemyBrain>()) b.gameObject.SetActive(false);
            var story = Object.FindAnyObjectByType<StoryDirector>();
            teleport(motor, new Vector3(0f, 0.05f, 3f), new Vector3(0f, 1.2f, -2.4f));
            yield return new WaitForSeconds(0.4f);
            yield return shot("story_cage");
            story.Begin();
            yield return new WaitForSeconds(3f);
            yield return shot("story_begin");
            bool waits = story.IsWaiting;
            story.Reply();
            yield return new WaitForSeconds(0.5f);
            AutoTestChecks.Result(waits && SubtitleUI.IsBusy, "Story: the first radio call waits for an answer, and Dan speaks");

            // Every key must exist: an objective, a note, or a room on that level.
            GameManager game = GameManager.Instance;
            var map = Map.MapTracker.Instance;
            string wrong = "";
            foreach (StoryBeat b in story.Script.beats)
            {
                bool ok = b.cue switch
                {
                    StoryCue.Objective => game.HasObjective(b.key),
                    StoryCue.Note => game.Database.FindNote(b.key) != null,
                    StoryCue.Room => map.Data.levels[b.level].rooms.Any(r => r.name == b.key),
                    _ => true,
                };
                if (!ok || b.lines.Any(l => string.IsNullOrEmpty(l.text))) wrong += " " + b.id;
            }
            AutoTestChecks.Result(wrong == "", $"Story: {story.Script.beats.Length} beats, wrong ones:{(wrong == "" ? " none" : wrong)}");
            SubtitleUI.Clear();
            // A room sets off its line; saving remembers it.
            teleport(motor, new Vector3(-7f, 0.05f, 6f), new Vector3(-9f, 1f, 3f));
            yield return new WaitForSeconds(5f);
            AutoTestChecks.Result(story.Heard("r0_Crew_quarters") && story.CaptureState().Contains("r0_Crew_quarters"), "Story: entering the crew quarters plays its line and is saved");
            yield return shot("story_room");
            // The new documents and bodies.
            foreach (Interaction.NotePickup n in Object.FindObjectsByType<Interaction.NotePickup>().Where(n => n.transform.root.name == "Phase21_Story").OrderBy(n => n.name))
            {
                Vector3 p = n.transform.position, from = Vector3.zero;
                bool free = false;
                for (int i = 0; i < 16 && !free; i++)
                {
                    from = p + Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward * (i % 2 == 0 ? 1.1f : 1.4f);
                    from.y = 0.05f;
                    free = !Physics.CheckCapsule(from + Vector3.up * 0.45f, from + Vector3.up * 1.5f, 0.33f, 1, QueryTriggerInteraction.Ignore) && !Physics.Linecast(from + Vector3.up * 1.6f, p + Vector3.up * 0.05f, 1, QueryTriggerInteraction.Ignore);
                }
                teleport(motor, from, p);
                yield return new WaitForSeconds(0.4f);
                AutoTestChecks.Result(free, $"Story: {n.name} can be reached and seen at {p}");
                yield return shot("note_" + n.name);
            }
            // Every document in its writer's hand, all of it on the sheet; and three of them to look at.
            var reader = Object.FindAnyObjectByType<NoteReaderUI>(FindObjectsInactive.Include);
            string plain = "";
            NoteData[] notes = Object.FindObjectsByType<Interaction.NotePickup>(FindObjectsInactive.Include).Select(n => n.Note).Where(n => n != null).Distinct().ToArray();
            foreach (NoteData n in notes)
                if (n.hand == null || (n.title + n.body).Any(c => c > ' ' && !n.hand.HasCharacter(c))) plain += " " + n.name;
            AutoTestChecks.Result(plain == "" && notes.Length > 20, $"Notes: {notes.Length} written by hand, without a hand or with missing letters:{(plain == "" ? " none" : plain)}");
            foreach (string look in new[] { "Note_L4_Tom", "Note_L1_Notice", "Note_L0_Miner" })
            {
                NoteData n = notes.FirstOrDefault(x => x.name == look);
                if (n == null) { AutoTestChecks.Result(false, "Notes: " + look + " is missing"); continue; }
                reader.Open(n);
                yield return new WaitForSecondsRealtime(0.4f);
                yield return shot("read_" + look);
                yield return new WaitForSecondsRealtime(0.2f);
                reader.Close();
                yield return new WaitForSecondsRealtime(0.3f);
            }
            // Text without a font can't be seen.
            string blank = string.Join(", ", motor.GetComponentsInChildren<UnityEngine.UI.Text>(true).Where(t => t.font == null).Select(t => t.name));
            AutoTestChecks.Result(blank == "", "HUD: words without a font: " + (blank == "" ? "none" : blank));
            foreach (Transform body in Object.FindObjectsByType<Transform>().Where(t => t.name.StartsWith("Body_")))
            {
                teleport(motor, body.position + body.forward * 2.6f + Vector3.up * 0.05f, body.position + Vector3.up * 0.6f);
                yield return new WaitForSeconds(0.4f);
                yield return shot(body.name);
            }
        }

        /// <summary>One way for the story to end: its scene, the credits, the last tape if there is one, and back to the menu.</summary>
        internal static IEnumerator Ending(System.Func<string, IEnumerator> shot, string scene = "Scene_Ending", System.Action begin = null)
        {
            Cutscene film = Object.FindObjectsByType<Cutscene>(FindObjectsInactive.Include).First(c => c.name == scene);
            Cutscene tape = Object.FindObjectsByType<Cutscene>(FindObjectsInactive.Include).First(c => c.name == "Scene_SecondTape");
            float from = Time.time, next = Time.time + 1f;
            if (begin != null) begin(); else GameManager.Instance.BeginEnding(null, null);
            var ending = Object.FindAnyObjectByType<EndingUI>(FindObjectsInactive.Include);
            var credits = ending.transform.Find("Content/CreditsViewport/Credits").GetComponent<UnityEngine.UI.Text>();
            bool played = false;
            for (float end = Time.time + 110f; Time.time < end && !credits.gameObject.activeInHierarchy;)
            {
                played |= film.IsPlaying;
                if (Time.time > next) { next = Time.time + 2.2f; yield return shot(scene); }
                yield return null;
            }
            AutoTestChecks.Result(played && credits.gameObject.activeInHierarchy, $"{scene}: {Time.time - from:0} s, then the credits ({credits.preferredHeight:0} high)");
            for (int i = 0; i < 3; i++) { yield return new WaitForSeconds(i == 0 ? 4f : 9f); yield return shot(scene + "_credits"); }
            string called = ending.GetComponentsInChildren<UnityEngine.UI.Text>().Select(t => t.text).FirstOrDefault(t => t.StartsWith("Ending"));
            ending.OnSubmit();
            float left = Time.time;
            bool heard = false;
            float tapeSeconds = 0f;
            next = Time.time + 3f;
            while (Time.time < left + 90f && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "MainMenu")
            {
                if (tape != null && tape.IsPlaying) tapeSeconds += Time.deltaTime;
                heard = tapeSeconds > 8f;
                if (Time.time > next) { next = Time.time + 5f; yield return shot(scene + "_last"); }
                yield return null;
            }
            while (SceneLoader.IsLoading) yield return null;
            string now = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            AutoTestChecks.Result(now == "MainMenu" && heard == (scene == "Scene_Ending"), $"{scene}: {called?.Split('\n')[0]}, second tape={heard}, back in {now} after {Time.time - left:0} s");
        }

        internal static IEnumerator Intro(System.Func<string, IEnumerator> shot)
        {
            foreach (bool skipping in new[] { false, true })
            {
                IntroSequence.Requested = true;
                SceneLoader.Load("Phase1_Test");
                yield return new WaitForSeconds(1f);
                while (SceneLoader.IsLoading) yield return null;
                yield return null;
                var intro = Object.FindAnyObjectByType<IntroSequence>();
                bool started = intro != null && intro.IsPlaying;
                float from = Time.time, next = 0f;
                if (skipping) { yield return new WaitForSeconds(2f); intro.Skip(); }
                while (intro.IsPlaying && Time.time < from + 170f)
                {
                    if (!skipping && Time.time > next) { next = Time.time + 2.6f; yield return shot($"intro_{intro.ShotIndex}"); }
                    yield return null;
                }
                float seconds = Time.time - from;
                yield return new WaitForSeconds(2f);
                yield return shot(skipping ? "intro_skipped_title" : "intro_title");
                var motor = Object.FindAnyObjectByType<PlayerMotor>();
                bool back = Camera.main != null && Camera.main.isActiveAndEnabled && motor.GetComponent<PlayerInputHandler>().GameplayInputEnabled && motor.transform.Find("HUD").GetComponent<Canvas>().enabled;
                AutoTestChecks.Result(started && !intro.IsPlaying && back, $"Intro{(skipping ? " skipped" : "")}: took {seconds:0} s, control is back={back}");
                for (float end = Time.time + 12f; !SubtitleUI.IsBusy && Time.time < end;) yield return null;
                AutoTestChecks.Result(SubtitleUI.IsBusy, "Intro: the radio calls afterwards");
            }
        }
    }
}
