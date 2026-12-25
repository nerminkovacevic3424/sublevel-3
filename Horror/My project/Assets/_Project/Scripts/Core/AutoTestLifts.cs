using System.Collections;
using System.Linq;
using HorrorGame.Interaction;
using HorrorGame.Player;
using HorrorGame.UI;
using UnityEngine;

namespace HorrorGame.Core
{
    /// <summary>Tests only: rides the lifts and checks that the ride is seen, never blacked out, and can be walked away from.</summary>
    internal static class AutoTestLifts
    {
        /// <summary>The player already stands in the cab. Watches the whole ride.</summary>
        internal static IEnumerator Ride(LiftRide ride, PlayerMotor motor, System.Func<string, IEnumerator> shot, string name)
        {
            var fade = motor.GetComponentInChildren<CanvasGroup>(true) != null ? motor.GetComponentInChildren<ScreenFade>(true) : null;
            float limit = Time.time + 5f;
            var scenes = Object.FindObjectsByType<Story.Cutscene>(FindObjectsInactive.Include);
            bool playing() => scenes.Any(s => s.IsPlaying);
            while (!ride.IsRiding && (Time.time < limit || playing()))
            {
                if (playing()) limit = Time.time + 5f; // a scene comes first
                yield return null;
            }
            AutoTestChecks.Result(ride.IsRiding, $"{name}: the ride starts");
            if (!ride.IsRiding) yield break;
            float began = Time.time, next = Time.time + 1.2f, moving = 0f;
            bool black = false, lookable = false;
            var shaft = Object.FindObjectsByType<LiftShaft>(FindObjectsInactive.Include).FirstOrDefault(s => s.name.StartsWith(ride.name + "_Shaft") && s.gameObject.activeSelf);
            int n = 0;
            while (ride.IsRiding && Time.time < began + 45f)
            {
                if (shaft == null) shaft = Object.FindObjectsByType<LiftShaft>().FirstOrDefault();
                if (shaft != null && shaft.gameObject.activeSelf) moving += Time.deltaTime;
                black |= fade != null && fade.IsFading;
                lookable |= motor.GetComponent<PlayerInputHandler>().GameplayInputEnabled;
                if (Time.time > next) { next = Time.time + 1.6f; yield return shot($"{name}_{n++:00}"); }
                yield return null;
            }
            float took = Time.time - began;
            yield return shot($"{name}_{n:00}_there");
            var crash = AutoTestChecks.Get<Story.Cutscene>(ride, "crash");
            if (crash != null)
            {
                // This one never arrives: the scene, and then the cell.
                for (float t = 0f; t < 60f && (crash.IsPlaying || !crash.Played); t += Time.deltaTime) yield return null;
                yield return new WaitForSeconds(1f);
                yield return shot($"{name}_cell");
                AutoTestChecks.Result(crash.Played && !crash.IsPlaying && moving > 6f && Mathf.Abs(motor.transform.position.x - 230f) < 3f && GameManager.Instance.CurrentObjective.name == "Obj_7b_Cell",
                    $"{name}: falls after {took:0.0} s, wakes up at {motor.transform.position}, next {GameManager.Instance.CurrentObjective.name}");
                yield break;
            }
            Door door = Object.FindObjectsByType<Door>().OrderBy(d => (d.transform.position - motor.transform.position).sqrMagnitude).First();
            AutoTestChecks.Result(!ride.IsRiding && moving > 6f && !black && lookable && door.IsOpen,
                $"{name}: {took:0.0} s, shaft seen moving for {moving:0.0} s, faded to black={black}, free to look={lookable}, {door.name} open={door.IsOpen}, player at {motor.transform.position}");
            yield return new WaitForSeconds(1.5f);
        }

        /// <summary>Every lift inside the mine, one after the other.</summary>
        internal static IEnumerator All(PlayerMotor motor, System.Func<string, IEnumerator> shot)
        {
            foreach (AI.EnemyBrain b in Object.FindObjectsByType<AI.EnemyBrain>()) b.gameObject.SetActive(false);
            var body = motor.GetComponent<CharacterController>();
            var game = GameManager.Instance;
            foreach (LiftRide ride in Object.FindObjectsByType<LiftRide>().Where(r => r.transform.position.x > -100f).OrderBy(r => { float x = r.transform.position.x; return x > 270f ? 150f : x > 210f ? 90f : x; }).ToArray()) // the order of the story
            {
                // As if everything before it had been done.
                for (int guard = 0; guard < 40 && ride.Needs != null && !game.IsCompleted(ride.Needs); guard++) game.CompleteObjective(game.CurrentObjective);
                Transform from = ride.DepartAnchor;
                body.enabled = false;
                motor.transform.position = from.position + from.forward * 0.3f + Vector3.up * 0.05f;
                body.enabled = true;
                motor.GetComponentInChildren<PlayerLook>().SetView(from.eulerAngles.y, 0f);
                yield return null;
                for (float t = 0f; t < 1f && !ride.IsRiding; t += Time.deltaTime) { body.Move(from.forward * (2f * Time.deltaTime) + Vector3.down * 0.02f); yield return null; }
                yield return Ride(ride, motor, shot, ride.name);
                if (AutoTestChecks.Get<Story.Cutscene>(ride, "crash") == null) yield return AutoTestChecks.LiftExit(motor);
                yield return shot(ride.name + "_out");
            }
        }
    }
}
