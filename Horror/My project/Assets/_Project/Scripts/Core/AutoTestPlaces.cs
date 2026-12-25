using System.Collections;
using System.Linq;
using HorrorGame.AI;
using HorrorGame.Combat;
using HorrorGame.Interaction;
using HorrorGame.Map;
using HorrorGame.Player;
using HorrorGame.UI;
using UnityEngine;

namespace HorrorGame.Core
{
    /// <summary>Automated checks for hiding places and the map (see AutoTest).</summary>
    internal static class AutoTestPlaces
    {
        internal static IEnumerator Hiding(PlayerMotor motor, System.Func<string, IEnumerator> shot, System.Action<PlayerMotor, Vector3, Vector3> teleport)
        {
            var hiding = motor.GetComponent<PlayerHiding>();
            var health = motor.GetComponent<Health>();
            var interactor = motor.GetComponentInChildren<PlayerInteractor>();
            Camera cam = Camera.main;
            HidingSpot[] spots = Object.FindObjectsByType<HidingSpot>().OrderBy(s => s.transform.position.x).ThenBy(s => s.transform.position.z).ToArray();
            foreach (EnemyBrain b in Object.FindObjectsByType<EnemyBrain>()) b.gameObject.SetActive(false);

            // Every place: look at it, get in, get out, end up standing free.
            int good = 0;
            foreach (HidingSpot spot in spots)
            {
                bool bed = !spot.Slats;
                teleport(motor, spot.Exit.position + Vector3.up * 0.05f, spot.Inside.position + Vector3.up * (bed ? 0.7f : 1.3f));
                yield return new WaitForSeconds(0.25f);
                bool offered = interactor.Focus == spot;
                string seenThing = Physics.Raycast(cam.transform.position, cam.transform.forward, out RaycastHit seenHit, 3f, ~0, QueryTriggerInteraction.Collide) ? $"{seenHit.collider.name} of {seenHit.collider.transform.root.name} at {seenHit.distance:0.0} m" : "nothing";
                hiding.Enter(spot);
                yield return new WaitForSeconds(0.75f);
                float off = Vector3.Distance(cam.transform.position, spot.Inside.position + Vector3.up * spot.EyeHeight);
                bool inside = hiding.IsHidden && off < 0.15f;
                if (spot == spots.First(s => s.Slats) || spot == spots.FirstOrDefault(s => !s.Slats)) yield return shot(bed ? "hide_bed" : "hide_locker");
                hiding.Leave();
                yield return new WaitForSeconds(0.8f);
                Vector3 p = motor.transform.position;
                bool free = !Physics.CheckCapsule(p + Vector3.up * 0.4f, p + Vector3.up * 1.4f, 0.25f, 1, QueryTriggerInteraction.Ignore);
                bool ok = offered && inside && !hiding.IsHidden && motor.enabled && free && Mathf.Abs(p.y - spot.Exit.position.y) < 0.2f;
                if (ok) good++;
                else AutoTestChecks.Result(false, $"Hiding place {spot.name} at {spot.transform.position}: offered={offered} ({interactor.Focus?.name}) inside={inside} off={off:0.00} free={free} at {p}, looking at {seenThing}");
            }
            AutoTestChecks.Result(good == spots.Length && good > 20, $"Hiding: {good} of {spots.Length} places can be used");

            // Hunted, but not seen going in: it must lose the player. Seen going in: dragged out.
            HidingSpot test = spots.First(s => s.name == "F_Locker" && s.transform.position.x > 16f && s.transform.position.x < 19f);
            EnemyBrain brain = Object.FindObjectsByType<EnemyBrain>(FindObjectsInactive.Include).First(b => b.name.StartsWith("Crawler") && b.transform.position.x < 30f);
            health.Invulnerable = false;
            for (int round = 0; round < 2; round++)
            {
                bool seen = round == 1;
                teleport(motor, test.Exit.position + Vector3.up * 0.05f, test.Inside.position + Vector3.up * 1.3f);
                hiding.Enter(test);
                yield return new WaitForSeconds(0.9f);
                float before = health.Current;
                brain.gameObject.SetActive(true);
                yield return null;
                brain.Agent.Warp(test.Exit.position + test.Exit.forward * 3.5f);
                brain.Perception.Alert(motor.transform.position);
                brain.Perception.SawHiding = seen;
                brain.LastKnownPlayerPosition = motor.transform.position;
                brain.ChangeState(brain.Chase);
                float end = Time.time + (seen ? 8f : 14f), found = -1f;
                bool pictured = false;
                while (Time.time < end)
                {
                    if (!pictured && !seen && Vector3.Distance(brain.transform.position, test.Exit.position) < 1.2f) { pictured = true; yield return shot("hide_monster_outside"); }
                    if (hiding.Spot == null || health.Current < before) { found = Time.time; break; }
                    yield return null;
                }
                if (seen) { yield return new WaitForSeconds(0.3f); yield return shot("hide_dragged_out"); }
                AutoTestChecks.Result(seen == found > 0f, seen
                    ? $"Hiding while watched: dragged out={found > 0f}, health {before:0} -> {health.Current:0}"
                    : $"Hiding unseen: found={found > 0f}, monster is in {brain.CurrentState?.Name}, came within reach={pictured}");
                health.Invulnerable = true;
                brain.gameObject.SetActive(false);
                if (hiding.Spot != null) hiding.Leave();
                yield return new WaitForSeconds(1f);
                health.Invulnerable = false;
            }
            health.SetHealth(health.Max);
            health.Invulnerable = true;
        }

        internal static IEnumerator Map(PlayerMotor motor, System.Func<string, IEnumerator> shot, System.Action<PlayerMotor, Vector3, Vector3> teleport)
        {
            MapTracker map = MapTracker.Instance;
            var ui = motor.GetComponentInChildren<MapUI>(true);
            AutoTestChecks.Result(map != null && ui != null, "Map: tracker and screen are there");
            if (map == null || ui == null) yield break;
            foreach (EnemyBrain b in Object.FindObjectsByType<EnemyBrain>()) b.gameObject.SetActive(false);
            for (int level = 0; level < map.Data.levels.Length; level++)
            {
                MapData.Level l = map.Data.levels[level];
                int unnamed = l.rooms.Count(r => string.IsNullOrEmpty(r.name)), reached = 0;
                for (int i = 0; i < l.rooms.Length; i++)
                {
                    var at = new Vector3(l.rooms[i].centre.x, 0.1f, l.rooms[i].centre.y);
                    teleport(motor, at, at + new Vector3(3f, 1.4f, 4f));
                    yield return new WaitForSeconds(0.35f);
                    if (map.Level == level && map.Visited(level, i + 1)) reached++;
                    if (i == Mathf.Min(3, l.rooms.Length - 1)) // some rooms known, some not
                    {
                        yield return shot("map_compass_" + level);
                        ui.Open();
                        yield return new WaitForSecondsRealtime(0.3f);
                        yield return shot("map_part_" + level);
                        ui.OnBack();
                        yield return new WaitForSecondsRealtime(0.3f);
                    }
                }
                ui.Open();
                yield return new WaitForSecondsRealtime(0.3f);
                bool open = ui.IsOpen && Time.timeScale == 0f;
                yield return shot("map_full_" + level);
                ui.OnBack();
                yield return new WaitForSecondsRealtime(0.3f);
                AutoTestChecks.Result(unnamed == 0 && reached == l.rooms.Length && open && Time.timeScale == 1f,
                    $"Map {l.name}: {reached} of {l.rooms.Length} rooms marked, {unnamed} without a name, screen opens and closes={open && Time.timeScale == 1f}");
            }
            // What was explored must survive saving.
            string state = map.CaptureState();
            map.RestoreState("");
            bool cleared = !map.Visited(0, 1);
            map.RestoreState(state);
            AutoTestChecks.Result(cleared && map.Visited(0, 1) && map.GetComponent<Saving.SaveableEntity>() != null, "Map: explored rooms are saved");
        }
    }
}
