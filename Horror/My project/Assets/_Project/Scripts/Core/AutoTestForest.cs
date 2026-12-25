using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HorrorGame.AI;
using HorrorGame.Environment;
using HorrorGame.Interaction;
using HorrorGame.Player;
using HorrorGame.Story;
using HorrorGame.UI;
using HorrorGame.Weapons;
using UnityEngine;
using UnityEngine.AI;

namespace HorrorGame.Core
{
    /// <summary>Automated checks for phase 22: the walk through the forest, and how every monster moves (see AutoTest).</summary>
    internal static class AutoTestForest
    {
        private static Vector3 W(float x, float z) => new Vector3(-200f + x, 0f, z);

        /// <summary>From waking up to the bottom of the shaft, on foot, taking everything on the way.</summary>
        internal static IEnumerator Walk(PlayerMotor motor, System.Func<string, IEnumerator> shot)
        {
            AutoTestAudio ears = AutoTestAudio.Begin();
            GameManager game = GameManager.Instance;
            var weapons = motor.GetComponentInChildren<WeaponController>();
            var interactor = motor.GetComponentInChildren<PlayerInteractor>();
            var look = motor.GetComponentInChildren<PlayerLook>();
            var input = motor.GetComponent<PlayerInputHandler>();
            var outdoors = Object.FindAnyObjectByType<OutdoorArea>();
            string Goal() => game.CurrentObjective != null ? game.CurrentObjective.name : "none";
            AutoTestChecks.Result(weapons.Current == null && weapons.Weapons.All(w => !w.IsUnlocked) && Goal() == "Obj_0a_Lamps" && outdoors.IsOutside && motor.transform.position.x < -200f,
                $"Forest: starts unarmed={weapons.Current == null}, outside={outdoors.IsOutside}, objective {Goal()}, at {motor.transform.position}");
            foreach (EnemyBrain b in Object.FindObjectsByType<EnemyBrain>()) b.gameObject.SetActive(false);
            int stuck = 0, frames = 0;
            float walked = 0f, worstFrame = 0f;
            string where = "";

            IEnumerator To(Vector3 target, float near = 1f)
            {
                var path = new NavMeshPath();
                NavMesh.SamplePosition(motor.transform.position, out NavMeshHit from, 3f, NavMesh.AllAreas);
                NavMesh.SamplePosition(target, out NavMeshHit to, 2.5f, NavMesh.AllAreas);
                NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, path);
                if (path.status != NavMeshPathStatus.PathComplete) { stuck++; where += $" no path to {target} ({path.status});"; yield break; }
                foreach (Vector3 corner in path.corners.Skip(1))
                {
                    float limit = Time.time + 2f + Vector3.Distance(motor.transform.position, corner);
                    while (Time.time < limit)
                    {
                        Vector3 d = corner - motor.transform.position;
                        d.y = 0f;
                        Vector3 last = to.position - motor.transform.position;
                        last.y = 0f;
                        if (d.magnitude < 0.35f || last.magnitude < near) break;
                        look.SetView(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 4f);
                        input.TestMove = new Vector2(0f, 1f);
                        yield return null;
                        frames++;
                        walked += Time.unscaledDeltaTime;
                        worstFrame = Mathf.Max(worstFrame, Time.unscaledDeltaTime);
                    }
                    if (Time.time >= limit) { stuck++; where += $" stuck at {motor.transform.position} on the way to {target};"; break; }
                }
                input.TestMove = Vector2.zero;
            }
            IEnumerator Take(string name)
            {
                Interactable thing = Object.FindObjectsByType<Interactable>().FirstOrDefault(i => i.name == name);
                if (thing == null) { AutoTestChecks.Result(false, "Forest: no " + name); yield break; }
                yield return To(thing.transform.position, 1.2f);
                var scenes = Object.FindObjectsByType<Story.Cutscene>(FindObjectsInactive.Include);
                yield return new WaitForSeconds(0.3f);
                while (scenes.Any(s => s.IsPlaying)) yield return null; // the roadblock
                yield return To(thing.transform.position, 1.2f);
                Vector3 d = thing.transform.position - look.GetComponentInChildren<Camera>().transform.position;
                look.SetView(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
                yield return new WaitForSeconds(0.3f);
                yield return shot("forest_" + name);
                bool offered = interactor.Focus == thing;
                thing.Interact(interactor);
                yield return new WaitForSeconds(0.5f);
                AutoTestChecks.Result(offered && !thing.gameObject.activeSelf, $"Forest: {name} can be aimed at ({offered}) and taken; objective {Goal()}");
            }

            yield return To(W(-9f, 13f)); yield return shot("forest_path1");
            yield return To(W(5f, 21f)); yield return shot("forest_path2");
            yield return Take("Pickup_Pipe");
            yield return shot("forest_pipe_in_hand");
            yield return To(W(3f, 40f)); yield return shot("forest_police");
            yield return To(W(0.4f, 45f));
            AutoTestChecks.Result(Goal() == "Obj_0b_Gun", "Forest: reaching the road sets " + Goal());
            yield return Take("Pickup_Pistol");
            EnemyBrain[] woken = Object.FindObjectsByType<EnemyBrain>().Where(b => b.name.StartsWith("Infected_Police")).ToArray();
            AutoTestChecks.Result(woken.Length == 2 && Goal() == "Obj_0c_Key" && weapons.Current != null && weapons.Current.Data.name == "Pistol", $"Forest: the pistol is in hand, {woken.Length} infected get up, objective {Goal()}");
            yield return new WaitForSeconds(1.2f);
            foreach (EnemyBrain b in woken)
            {
                NavMeshAgent a = b.Agent;
                AutoTestChecks.Result(a.isOnNavMesh, $"Forest: {b.name} stands on walkable ground");
                b.gameObject.SetActive(false);
            }
            yield return To(W(18f, 46f)); yield return shot("forest_roadblock");
            look.SetView(90f, 0f); yield return null; yield return shot("forest_roadblock_look");
            yield return Take("Pickup_GateKey");
            AutoTestChecks.Result(Goal() == "Obj_0d_Mine", "Forest: the key sets " + Goal());
            Door gate = Object.FindObjectsByType<Door>().First(d => d.name == "Door_MineGate");
            yield return To(W(-6f, 61.4f), 0.4f);
            look.SetView(0f, 0f); yield return null; yield return shot("forest_gate");
            gate.Interact(interactor);
            yield return new WaitForSeconds(3.6f);
            AutoTestChecks.Result(gate.IsOpen, "Forest: the key opens the gate");
            yield return To(W(-6f, 72f)); yield return shot("forest_yard");
            yield return To(W(-6f, 84f)); yield return shot("forest_mine");
            yield return To(W(-6f, 92.4f), 0.4f);
            Door cageGate = Object.FindObjectsByType<Door>().First(d => d.name == "Door_CageGate");
            yield return shot("forest_cage_gate");
            cageGate.Interact(interactor);
            yield return new WaitForSeconds(1.8f);
            AutoTestChecks.Result(cageGate.IsOpen, "Forest: the cage gate goes up");
            yield return To(W(-6f, 95.2f), 0.3f);
            AutoTestChecks.Result(stuck == 0, "Forest: walked the whole way" + (where == "" ? "" : ", but" + where));

            AutoTestChecks.Info($"Forest: {frames / Mathf.Max(walked, 0.01f):0} fps on average, longest frame {worstFrame * 1000f:0} ms");

            LiftRide ride = Object.FindObjectsByType<LiftRide>().OrderBy(r => r.transform.position.x).First();
            yield return AutoTestLifts.Ride(ride, motor, shot, "forest_ride");
            AutoTestChecks.Result(!outdoors.IsOutside && Goal() == "Obj_1_Keycard" && input.GameplayInputEnabled, $"Forest: below, outside={outdoors.IsOutside}, objective {Goal()}");
            yield return To(new Vector3(0f, 0f, 1.6f), 0.3f);
            AutoTestChecks.Result(stuck == 0, "Forest: walked out of the cage into the corridor");
            yield return shot("forest_below");
            float end;
            for (end = Time.time + 12f; !SubtitleUI.IsBusy && Time.time < end;) yield return null;
            AutoTestChecks.Result(SubtitleUI.IsBusy, "Forest: Dan and Tom talk on the way down");
            yield return new WaitForSeconds(1f);
            yield return shot("forest_talk");
            yield return new WaitForSeconds(12f);
            ears.Save(System.IO.Path.Combine(AutoTest.OutDir, "sound.wav"));
        }

        /// <summary>One monster of each kind runs up the mine yard: the body stays with it, and the steps fit the speed.</summary>
        internal static IEnumerator Gaits(PlayerMotor motor, System.Func<string, IEnumerator> shot, System.Action<PlayerMotor, Vector3, Vector3> teleport)
        {
            EnemyBrain[] all = Object.FindObjectsByType<EnemyBrain>(FindObjectsInactive.Include);
            foreach (EnemyBrain b in all) b.gameObject.SetActive(false);
            EnemyBrain[] kinds = all.GroupBy(b => b.Data.name).OrderBy(g => g.Key).Select(g => g.First()).ToArray();
            motor.transform.Find("HUD").GetComponent<Canvas>().enabled = false;
            var side = new GameObject("Side").AddComponent<Camera>();
            side.CopyFrom(Camera.main);
            side.depth = 5f;
            side.fieldOfView = 50f;
            foreach (EnemyBrain b in kinds)
            {
                teleport(motor, W(-6f, 80.5f) + Vector3.up * 0.05f, W(-6f, 60f));
                b.transform.position = W(-6f, 65.5f);
                b.gameObject.SetActive(true);
                yield return null;
                bool on = b.Agent.Warp(W(-6f, 65.5f));
                b.Perception.Alert(motor.transform.position);
                b.LastKnownPlayerPosition = motor.transform.position;
                b.ChangeState(b.Chase);
                var body = (EnemyAnimatorBody)b.Body;
                float worst = 0f, ratio = 0f, seconds = 0f, travelled = 0f, pause = 0f, began = Time.time;
                int pictures = 0;
                Vector3 previous = b.transform.position;
                while (Time.time < began + 9f && Vector3.Distance(b.transform.position, motor.transform.position) > 3f)
                {
                    b.LastKnownPlayerPosition = motor.transform.position;
                    side.transform.position = b.transform.position + new Vector3(3f, 1.2f, 1.6f);
                    side.transform.LookAt(b.transform.position + Vector3.up * 0.9f);
                    yield return null;
                    travelled += (b.transform.position - previous).magnitude;
                    previous = b.transform.position;
                    Vector3 off = body.Hips.position - b.transform.position;
                    off.y = 0f;
                    float speed = b.Agent.velocity.magnitude;
                    if (speed > 0.75f * b.Agent.speed && speed > 1f) // the scream and the start are not running
                    {
                        worst = Mathf.Max(worst, off.magnitude);
                        ratio += body.StepSpeed / speed * Time.deltaTime;
                        seconds += Time.deltaTime;
                        if (pictures < 4 && Time.time > pause) { pause = Time.time + 0.3f; pictures++; yield return shot($"gait_{b.Data.name}_{pictures}"); }
                    }
                }
                float fit = seconds > 0f ? ratio / seconds : 0f;
                AutoTestChecks.Result(on && travelled > 5f && worst < 0.6f && fit > 0.8f && fit < 1.25f,
                    $"Gait {b.Data.name}: ran {travelled:0.0} m, body at most {worst:0.00} m from where it stands, steps fit the speed {fit:0.00} (gait {body.GaitIndex})");
                b.gameObject.SetActive(false);
            }
            Object.Destroy(side.gameObject);
            motor.transform.Find("HUD").GetComponent<Canvas>().enabled = true;
        }
    }
}
