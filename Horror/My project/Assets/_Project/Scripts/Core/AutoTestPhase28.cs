using System.Collections;
using System.Linq;
using HorrorGame.AI;
using HorrorGame.Combat;
using HorrorGame.Interaction;
using HorrorGame.Items;
using HorrorGame.Player;
using HorrorGame.Saving;
using HorrorGame.Story;
using HorrorGame.UI;
using UnityEngine;

namespace HorrorGame.Core
{
    /// <summary>Checks of the new script: answering, humming, being put to bed, Dr. Hale, the three overrides and Tom's room.</summary>
    internal static class AutoTestPhase28
    {
        private static System.Func<string, IEnumerator> shot;
        private static System.Action<PlayerMotor, Vector3, Vector3> teleport;
        private static PlayerMotor motor;

        private static void Result(bool ok, string text) => AutoTestChecks.Result(ok, text);
        private static T Find<T>(string name) where T : Component => Object.FindObjectsByType<T>(FindObjectsInactive.Include).FirstOrDefault(c => c.name == name);
        private static PlayerInteractor Hands => motor.GetComponentInChildren<PlayerInteractor>();
        private static string Next => GameManager.Instance.CurrentObjective != null ? GameManager.Instance.CurrentObjective.name : "none";
        private static bool Clear(Vector3 feet) => !Physics.CheckCapsule(feet + Vector3.up * 0.45f, feet + Vector3.up * 1.5f, 0.33f, 1, QueryTriggerInteraction.Ignore);

        /// <summary>Can a player who stands there see and use it?</summary>
        /// <summary>The one of the first lab level (the pumping station has one of the same name).</summary>
        private static Door LowerLift() => Object.FindObjectsByType<Door>().First(d => d.name == "Door_LowerLift" && Mathf.Abs(d.transform.position.x - 60f) < 10f);

        private static bool Usable(Component what, Vector3 from)
        {
            Vector3 eye = from + Vector3.up * 1.65f, to = what.GetComponentInChildren<Collider>().bounds.center;
            bool seen = Physics.Raycast(eye, to - eye, out RaycastHit hit, 2.6f, ~((1 << 2) | (1 << motor.gameObject.layer)), QueryTriggerInteraction.Collide) && hit.collider.GetComponentInParent<Interactable>() == what;
            if (!seen) AutoTestChecks.Info($"{what.name} from {from}: hit {(hit.collider != null ? hit.collider.name : "nothing")} at {hit.distance:0.0} m");
            return seen && Clear(from);
        }

        /// <summary>Until every scene is over; says a name when asked.</summary>
        private static IEnumerator Watch(float limit = 90f)
        {
            var screen = Object.FindAnyObjectByType<IntroSequence>(FindObjectsInactive.Include);
            Cutscene[] all = Object.FindObjectsByType<Cutscene>(FindObjectsInactive.Include);
            yield return null;
            Time.timeScale = 3f;
            for (float t = 0f; t < limit && all.Any(c => c.IsPlaying); t += Time.deltaTime) { if (screen.IsAsking) screen.Answered = true; yield return null; }
            Time.timeScale = 1f;
            yield return new WaitForSeconds(0.4f);
        }

        internal static IEnumerator Talking(PlayerMotor m, System.Func<string, IEnumerator> s, System.Action<PlayerMotor, Vector3, Vector3> t)
        {
            (motor, shot, teleport) = (m, s, t);
            // ---- a crawler stops when it hears the tune
            var hum = motor.GetComponent<PlayerHum>();
            var input = motor.GetComponent<PlayerInputHandler>();
            foreach (string kind in new[] { "Crawler", "Howler", "Brute" })
            {
                EnemyBrain e = Object.FindObjectsByType<EnemyBrain>(FindObjectsInactive.Include).First(b => b.name.StartsWith(kind));
                AutoTestPhase25.Quiet();
                e.gameObject.SetActive(true);
                yield return new WaitForSeconds(0.5f);
                Vector3 at = e.transform.position;
                for (int i = 0; i < 12; i++) { Vector3 p = e.transform.position + Quaternion.Euler(0f, i * 30f, 0f) * Vector3.forward * 3f; if (Clear(p) && !Physics.Linecast(p + Vector3.up, e.transform.position + Vector3.up, 1)) { at = p; break; } }
                teleport(motor, at + Vector3.up * 0.05f, e.transform.position + Vector3.up);
                yield return new WaitForSeconds(1.2f);
                input.TestHum = true;
                bool calm = false;
                for (float k = 0f; k < 2f; k += Time.deltaTime) { calm |= e.CurrentState.GetType().Name == "CalmedState"; yield return null; }
                yield return shot("hum_" + kind);
                bool loud = hum.GetComponentsInChildren<AudioSource>().Any(a => a.name == "Hum" && a.isPlaying && a.volume > 0.5f);
                input.TestHum = false;
                float stood = 0f;
                if (calm) for (; stood < 9f && e.CurrentState.GetType().Name == "CalmedState"; stood += Time.deltaTime) yield return null;
                Result(calm == (kind != "Brute") && loud && stood < 8f, $"Hum: {kind} stands still={calm}, sound={loud}, and goes on after {stood:0.0} s");
                e.gameObject.SetActive(false);
            }

            // ---- the radio waits for an answer
            teleport(motor, new Vector3(0f, 0.05f, 6f), new Vector3(0f, 1.6f, 20f));
            var story = Object.FindAnyObjectByType<StoryDirector>();
            int before = story.Replies;
            StoryBeat ask = story.Script.beats.First(b => b.answer != null && b.answer.Length > 0 && b.cue == StoryCue.Objective);
            AutoTestChecks.Info($"Reply: {story.Script.beats.Count(b => b.answer != null && b.answer.Length > 0)} calls can be answered; trying {ask.id}");
            story.GetType().GetMethod("Cue", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(story, new object[] { StoryCue.Objective, ask.key, -1 });
            for (float k = 0f; k < 60f && !story.IsWaiting; k += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(0.6f);
            yield return shot("reply_prompt");
            bool waits = story.IsWaiting && ReplyPromptUI.IsShown;
            story.Reply();
            yield return new WaitForSeconds(0.8f);
            string state = story.CaptureState();
            Result(waits && story.Replies == before + 1 && SubtitleUI.IsBusy && !ReplyPromptUI.IsShown && state.Contains("#a" + ask.id), $"Reply: the radio waits={waits}, answered {before} -> {story.Replies}, saved={state.Contains("#a" + ask.id)}");
            story.RestoreState(state);
            Result(story.Replies == before + 1 && story.CaptureState() == state, "Reply: the same after loading");
            SubtitleUI.Clear();

            // ---- Krall puts his patient to bed, once
            var tucked = Object.FindAnyObjectByType<TuckedIn>();
            var health = motor.GetComponent<Health>();
            AutoTestPhase25.StoryUpTo("Obj_7c_WardPower");
            EnemyBrain warden = Find<EnemyBrain>("Warden_Ward");
            foreach (Cutscene c in Object.FindObjectsByType<Cutscene>(FindObjectsInactive.Include)) if (c.name == "Scene_Warden") c.Play(null, 0f);
            yield return Watch();
            Result(warden.gameObject.activeSelf, "Ward: after the scene he walks his round");
            teleport(motor, new Vector3(240f, 0.05f, 14f), warden.transform.position + Vector3.up);
            health.Invulnerable = false;
            health.SetHealth(20f);
            health.TakeDamage(new DamageInfo(500f, motor.transform.position, Vector3.up, Vector3.forward, 0f, warden.gameObject));
            Result(health.IsAlive && tucked.Used, "Tucked in: his blow doesn't kill the first time");
            yield return Watch();
            health.Invulnerable = true;
            var cell = Find<DialLock>("Puzzle_CellLock");
            yield return shot("tucked_after");
            Result((motor.transform.position - new Vector3(230f, 0f, 32f)).magnitude < 3f && health.Current > 40f && !cell.IsSolved && (warden.transform.position - motor.transform.position).magnitude > 12f,
                $"Tucked in: awake in the cell at {motor.transform.position}, health {health.Current:0}, locked again={!cell.IsSolved}, he is at {warden.transform.position}");
            AutoTestPhase25.Quiet();

            // ---- Dr. Hale
            var hale = Object.FindAnyObjectByType<HaleTalk>();
            foreach (Cutscene c in Object.FindObjectsByType<Cutscene>(FindObjectsInactive.Include)) if (c.name == "Scene_Hale") c.Play(null, 0f);
            yield return Watch();
            Vector3 front = new Vector3(248f, 0.05f, 6.7f);
            teleport(motor, front, hale.transform.position + Vector3.up * 1.05f);
            yield return new WaitForSeconds(0.5f);
            yield return shot("hale");
            hale.Interact(Hands);
            yield return new WaitForSeconds(0.5f);
            yield return shot("hale_writes");
            Result(SubtitleUI.IsBusy && Usable(hale, front), "Hale: can be reached across the desk, and writes");
        }

        /// <summary>The first two overrides, and the way to them.</summary>
        internal static IEnumerator Plates(PlayerMotor m, System.Func<string, IEnumerator> s, System.Action<PlayerMotor, Vector3, Vector3> t)
        {
            (motor, shot, teleport) = (m, s, t);
            AutoTestPhase25.Quiet();
            var one = Find<OverridePlate>("Override_One");
            var two = Find<OverridePlate>("Override_Two");
            Vector3 at = one.transform.position + one.transform.forward * 1.1f; at.y = 0.05f;
            teleport(motor, at, one.transform.position);
            yield return new WaitForSeconds(0.5f);
            yield return shot("plate1");
            bool use = Usable(one, at);
            one.Interact(Hands);
            bool early = one.IsOpen;
            Door lift = LowerLift();
            bool shut = lift.IsLocked;
            AutoTestPhase25.StoryUpTo("Obj_6b_FirstPlate");
            one.Interact(Hands);
            yield return Watch();
            yield return shot("plate1_open");
            Result(use && !early && shut && one.IsOpen && !lift.IsLocked && AutoTestPhase25.Done("Obj_6b_FirstPlate"), $"First override: usable={use}, dead before the breakers={!early}, the lift door was shut={shut} and is free={!lift.IsLocked}; next is {Next}");

            AutoTestPhase25.StoryUpTo("Obj_10c_SecondPlate");
            at = two.transform.position + two.transform.forward * 1.1f; at.y = -2.95f;
            teleport(motor, at, two.transform.position);
            yield return new WaitForSeconds(0.5f);
            yield return shot("plate2");
            use = Usable(two, at);
            two.Interact(Hands);
            early = two.IsOpen;
            motor.GetComponentInChildren<PlayerInventory>().Add(AutoTestChecks.Get<ItemData>(two, "key"));
            Door core = Object.FindObjectsByType<Door>().Where(d => Mathf.Abs(d.transform.position.x - 120f) < 1f && d.transform.position.z < 3f).OrderBy(d => d.transform.position.z).First();
            shut = core.IsLocked;
            two.Interact(Hands);
            yield return Watch();
            yield return shot("plate2_open");
            Result(use && !early && shut && two.IsOpen && !core.IsLocked && AutoTestPhase25.Done("Obj_10c_SecondPlate"), $"Second override: usable={use}, needs the key={!early}, the lift was shut={shut} and is free={!core.IsLocked}; next is {Next}");
            motor.GetComponentInChildren<PlayerCheckpointState>().SaveCheckpoint("autotest_plates", at, 0f, false);
            yield return AutoTestPhase25.Reload();
            motor = Object.FindAnyObjectByType<PlayerMotor>();
            motor.GetComponent<Health>().Invulnerable = true;
            Result(Find<OverridePlate>("Override_One").IsOpen && Find<OverridePlate>("Override_Two").IsOpen && !LowerLift().IsLocked, "Overrides: still open after loading");
            yield return Bolts();
        }

        /// <summary>Bolts, Krall's key, Tom, the last plate, the elevator.</summary>
        private static IEnumerator Bolts()
        {
            AutoTestPhase25.Quiet();
            AutoTestPhase25.StoryUpTo("Obj_12_Overrides");
            Door door = Find<Door>("Door_LastOverride");
            CounterGate gate = Find<CounterGate>("ElevatorConsole");
            GameObject call = gate.GetComponentsInChildren<Transform>(true).First(x => x.name == "CallButton").gameObject;
            var bag = motor.GetComponentInChildren<PlayerInventory>();
            Vector3 outside = new Vector3(195f, 0.05f, 15.9f), inside = new Vector3(195f, 0.05f, 18.2f);
            teleport(motor, outside, door.transform.position + Vector3.up);
            yield return new WaitForSeconds(0.5f);
            yield return shot("lastdoor");
            door.Interact(Hands);
            bool bolted = !door.IsOpen;
            while (!gate.IsComplete) gate.Increment();
            yield return null;
            ItemData key = AutoTestChecks.Get<ItemData>(door, "requiredItem");
            bool had = bag.Has(key);
            if (had) bag.Remove(key);
            door.Interact(Hands);
            bool locked = !door.IsOpen;
            Find<GiveItem>("GiveKrallsKey").Give();
            door.Interact(Hands);
            yield return new WaitForSeconds(1.5f);
            Result(bolted && locked && door.IsOpen && !call.activeInHierarchy, $"Last door: bolted={bolted}, needs Krall's key={locked} (the player had it already={had}), open={door.IsOpen}, the elevator is still dead={!call.activeInHierarchy}");
            teleport(motor, inside, new Vector3(193.2f, 0.8f, 21.3f));
            yield return new WaitForSeconds(0.3f);
            Cutscene tom = Find<Cutscene>("Scene_Tom");
            bool plays = tom.IsPlaying;
            yield return Watch(200f);
            yield return shot("toms_room");
            Result(plays && tom.Played && AutoTestPhase25.Near(outside, inside, 0.8f), $"Tom: the scene starts by itself={plays}, there is a way in");
            NotePickup letter = Find<NotePickup>("Letter");
            LastOverride plate = Object.FindAnyObjectByType<LastOverride>();
            LeaveChoice ladder = Object.FindAnyObjectByType<LeaveChoice>();
            Vector3 near = new Vector3(193.1f, 0.05f, 19.7f), rungs = new Vector3(195.9f, 0.05f, 19.6f);
            teleport(motor, near, letter.transform.position);
            yield return new WaitForSeconds(0.4f);
            yield return shot("toms_letter");
            bool a = Usable(letter, near), b = Usable(plate, new Vector3(193.9f, 0.05f, 20.4f)), c = Usable(ladder, rungs);
            teleport(motor, rungs, ladder.transform.position + Vector3.up * 1.4f);
            yield return new WaitForSeconds(0.4f);
            yield return shot("ladder");
            Result(a && b && c, $"Tom's room: letter usable={a}, plate={b}, ladder={c}");
            teleport(motor, new Vector3(192.2f, 0.05f, 19.2f), new Vector3(182f, 2f, 14.5f));
            yield return new WaitForSeconds(0.4f);
            yield return shot("window_to_core");
            teleport(motor, new Vector3(193.9f, 0.05f, 20.4f), plate.transform.position);
            plate.Interact(Hands);
            yield return new WaitForSeconds(0.4f);
            yield return shot("tom_let_go");
            bool lifted = plate.IsLifted && !plate.IsOpen;
            plate.Interact(Hands);
            yield return Watch();
            Result(lifted && plate.IsOpen && call.activeInHierarchy && AutoTestPhase25.Done("Obj_12b_Tom"), $"Last override: lifted first={lifted}, open={plate.IsOpen}, the elevator has power={call.activeInHierarchy}; next is {Next}");
            motor.GetComponentInChildren<PlayerCheckpointState>().SaveCheckpoint("autotest_tom", inside, 0f, false);
            yield return AutoTestPhase25.Reload();
            gate = Find<CounterGate>("ElevatorConsole");
            Result(Object.FindAnyObjectByType<LastOverride>().IsOpen && gate.GetComponentsInChildren<Transform>(true).First(x => x.name == "CallButton").gameObject.activeInHierarchy && !Find<Door>("Door_LastOverride").IsLocked, "Last override: the elevator still has power after loading");
            motor = Object.FindAnyObjectByType<PlayerMotor>();
            motor.GetComponent<Health>().Invulnerable = true;
            foreach ((string name, Vector3 from, Vector3 to) in new[] { ("north", new Vector3(180f, 0.05f, 21f), new Vector3(180f, 2.4f, 13f)), ("east", new Vector3(188.6f, 0.05f, 15f), new Vector3(180f, 2.4f, 13f)), ("south", new Vector3(178f, 0.05f, 5f), new Vector3(180f, 2.4f, 13f)), ("near", new Vector3(182.9f, 0.05f, 17.4f), new Vector3(180.2f, 1.9f, 13f)) })
            {
                teleport(motor, from, to);
                yield return new WaitForSeconds(0.6f);
                yield return shot("reactor_" + name);
            }
        }

        /// <summary>Up the ladder with the plate closed.</summary>
        internal static IEnumerator Leave(PlayerMotor m, System.Func<string, IEnumerator> s, System.Action<PlayerMotor, Vector3, Vector3> t, bool answered)
        {
            (motor, shot, teleport) = (m, s, t);
            AutoTestPhase25.Quiet();
            var ladder = Object.FindAnyObjectByType<LeaveChoice>();
            Object.FindAnyObjectByType<StoryDirector>().RestoreState(answered ? "#r3" : "#r0");
            teleport(motor, new Vector3(195.9f, 0.05f, 19.6f), new Vector3(196.8f, 1.5f, 19.6f));
            yield return new WaitForSeconds(0.5f);
            ladder.Interact(Hands);
            ladder.Interact(Hands);
            bool letter = !GameManager.Instance.IsEnding;
            motor.GetComponentInChildren<PlayerInventory>().AddNote(AutoTestChecks.Get<NoteData>(ladder, "letter"));
            yield return null;
            ladder.Interact(Hands);
            bool asks = !GameManager.Instance.IsEnding;
            Result(letter && asks, $"Ladder: the letter first={letter}, asks once more={asks}");
            yield return AutoTestStory.Ending(shot, answered ? "Scene_Ending_Bed" : "Scene_Ending_Never", () => ladder.Interact(Hands));
        }
    }
}
