using System.Collections;
using System.Linq;
using HorrorGame.AI;
using HorrorGame.Combat;
using HorrorGame.Environment;
using HorrorGame.Events;
using HorrorGame.Interaction;
using HorrorGame.Lighting;
using HorrorGame.Player;
using HorrorGame.Saving;
using HorrorGame.Story;
using HorrorGame.Weapons;
using UnityEngine;
using UnityEngine.AI;

namespace HorrorGame.Core
{
    /// <summary>Checks of the Ward, the 1987 drift, the Warden, the goggles, the chases, the scenes and the scarcer supplies.</summary>
    internal static class AutoTestPhase25
    {
        private const float Ward = 240f, Drift = 300f;
        private static System.Func<string, IEnumerator> shot;
        private static System.Action<PlayerMotor, Vector3, Vector3> teleport;

        internal static void Use(System.Func<string, IEnumerator> s, System.Action<PlayerMotor, Vector3, Vector3> t) { shot = s; teleport = t; }

        private static void Result(bool ok, string text) => AutoTestChecks.Result(ok, text);
        private static void Info(string text) => AutoTestChecks.Info(text);
        private static PlayerMotor Me => Object.FindAnyObjectByType<PlayerMotor>();
        private static T Find<T>(string name) where T : Component => Object.FindObjectsByType<T>(FindObjectsInactive.Include).FirstOrDefault(c => c.name == name);
        internal static void Quiet() { foreach (EnemyBrain b in Object.FindObjectsByType<EnemyBrain>()) b.gameObject.SetActive(false); }

        /// <summary>As if everything before this step had been done.</summary>
        internal static void StoryUpTo(string objective)
        {
            GameManager g = GameManager.Instance;
            for (int i = 0; i < 60 && g.CurrentObjective != null && g.CurrentObjective.name != objective; i++) g.CompleteObjective(g.CurrentObjective);
        }

        internal static bool Done(string objective)
        {
            var all = AutoTestChecks.Get<ObjectiveData[]>(GameManager.Instance, "objectives");
            return GameManager.Instance.IsCompleted(all.First(o => o.name == objective));
        }

        internal static IEnumerator Reload()
        {
            CheckpointManager.LoadLastCheckpoint();
            yield return new WaitForSeconds(1f);
            while (SceneLoader.IsLoading) yield return null;
            yield return new WaitForSeconds(3f);
        }

        /// <summary>Walks or runs like a player: along the NavMesh, by the movement keys, opening doors on the way.</summary>
        private static IEnumerator Go(PlayerMotor motor, Vector3 to, bool run, float limit, System.Func<bool> until = null)
        {
            var input = motor.GetComponent<PlayerInputHandler>();
            var look = motor.GetComponent<PlayerLook>();
            var health = motor.GetComponent<Health>();
            Door[] doors = Object.FindObjectsByType<Door>();
            var path = new NavMeshPath();
            float next = 0f;
            Vector3 aim = to;
            for (float t = 0f; t < limit && health.IsAlive && (until == null || !until()); t += Time.deltaTime)
            {
                Vector3 left = to - motor.transform.position; left.y = 0f;
                if (left.magnitude < 0.35f) break;
                if (Time.time > next)
                {
                    next = Time.time + 0.15f;
                    if (NavMesh.SamplePosition(motor.transform.position, out NavMeshHit a, 1.5f, NavMesh.AllAreas) && NavMesh.SamplePosition(to, out NavMeshHit b, 1.5f, NavMesh.AllAreas) && NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path) && path.corners.Length > 1)
                        aim = path.corners.Skip(1).FirstOrDefault(c => new Vector2(c.x - motor.transform.position.x, c.z - motor.transform.position.z).magnitude > 0.3f);
                    if (aim == Vector3.zero) aim = to;
                    foreach (Door d in doors) if (!d.IsOpen && !d.IsLocked && (d.transform.position - motor.transform.position).sqrMagnitude < 4.5f) d.SetOpen(true, motor.transform.position);
                }
                Vector3 dir = aim - motor.transform.position;
                look.SetView(Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, 0f);
                input.TestMove = Vector2.up;
                input.TestSprint = run;
                yield return null;
            }
            input.TestMove = Vector2.zero;
            input.TestSprint = false;
        }

        // ============================================================================ supplies and stamina

        internal static IEnumerator Balance(PlayerMotor motor)
        {
            foreach (DifficultyLevel level in new[] { DifficultyLevel.Easy, DifficultyLevel.Normal, DifficultyLevel.Nightmare })
            {
                Difficulty.Set(level);
                SceneLoader.Load("Phase1_Test");
                yield return new WaitForSeconds(1f);
                while (SceneLoader.IsLoading) yield return null;
                yield return new WaitForSeconds(2f);
                int kits = Object.FindObjectsByType<HorrorGame.Healing.MedkitPickup>().Length, ammo = Object.FindObjectsByType<AmmoPickup>().Length;
                Result(Difficulty.Level == level, $"Balance {level}: {kits} medkits lying about, {ammo} ammo boxes, a box of 20 holds {Difficulty.Ammo(20)}, damage x{Difficulty.Damage}");
            }
            Difficulty.Set(DifficultyLevel.Normal);
            motor = Me;
            Quiet();
            teleport(motor, new Vector3(0f, 0.05f, 2f), new Vector3(0f, 1.6f, 20f));
            var stamina = motor.GetComponent<PlayerStamina>();
            var input = motor.GetComponent<PlayerInputHandler>();
            var look = motor.GetComponent<PlayerLook>();
            yield return new WaitForSeconds(6f);
            float full = stamina.Normalized, ran = 0f, fastest = 0f;
            for (float t = 0f; t < 20f; t += Time.deltaTime)
            {
                // Up and down the long corridor.
                if (motor.transform.position.z > 19f) look.SetView(180f, 0f);
                if (motor.transform.position.z < 2f) look.SetView(0f, 0f);
                input.TestMove = Vector2.up; input.TestSprint = true;
                yield return null;
                if (motor.IsSprinting) { ran += Time.deltaTime; fastest = Mathf.Max(fastest, motor.HorizontalSpeed); }
                else if (ran > 1f && stamina.IsExhausted) break;
            }
            input.TestMove = Vector2.zero; input.TestSprint = false;
            Result(full > 0.99f && ran > 8.5f && ran < 12f, $"Stamina: from full ({full:0.00}) a sprint lasts {ran:0.0} s at {fastest:0.0} m/s");
            float back = 0f;
            for (; back < 15f && stamina.Normalized < 0.99f; back += Time.deltaTime) yield return null;
            Result(back < 9f, $"Stamina: full again after {back:0.0} s");
        }

        // ============================================================================ goggles

        internal static IEnumerator Goggles(PlayerMotor motor)
        {
            Quiet();
            var who = motor.GetComponentInChildren<PlayerInteractor>();
            var nv = motor.GetComponentInChildren<NightVision>(true);
            var torch = motor.GetComponentInChildren<Flashlight>(true);
            nv.Toggle();
            Result(!nv.IsOn, "Goggles: nothing happens without them");
            StoryUpTo("Obj_11b_Goggles");
            teleport(motor, new Vector3(Drift, 0.05f, 28.5f), new Vector3(Drift - 2f, 0.4f, 26f));
            torch.SwitchOff();
            yield return new WaitForSeconds(1.5f);
            Result(Object.FindAnyObjectByType<DarkArea>().Inside, "Drift: the dark settles");
            yield return shot("goggles_dark");
            torch.SetCharge(100f, true);
            yield return new WaitForSeconds(0.5f);
            yield return shot("goggles_torch");
            Find<ItemPickup>("Pickup_Goggles").Interact(who);
            yield return null;
            Result(nv.Owned && Done("Obj_11b_Goggles"), "Goggles: taken from the soldier, and the step is done");
            nv.Toggle();
            yield return new WaitForSeconds(1.5f);
            Result(nv.IsOn && !torch.IsOn, "Goggles: on, and the torch goes off");
            yield return shot("goggles_soldier");
            foreach ((string n, Vector3 at, Vector3 to) in new[] { ("main", new Vector3(0f, 0.05f, 21f), new Vector3(0f, 1.2f, 5f)), ("camp", new Vector3(-14.8f, 0.05f, 9.6f), new Vector3(-21f, 0.8f, 17f)), ("drill", new Vector3(13f, 0.05f, 19f), new Vector3(20.4f, 1.3f, 16.5f)), ("fan", new Vector3(3f, 0.05f, 2.6f), new Vector3(-5f, 1.2f, -4f)) })
            {
                teleport(motor, at + Vector3.right * Drift, to + Vector3.right * Drift);
                yield return new WaitForSeconds(0.7f);
                yield return shot("goggles_" + n);
            }
            // A monster has to find the torch from farther away than the goggles.
            var brain = Find<EnemyBrain>("Infected_Drift1");
            var health = motor.GetComponent<Health>();
            float[] seen = new float[2];
            for (int k = 0; k < 2; k++)
            {
                bool light = k == 0;
                nv.SwitchOff(); torch.SetCharge(100f, light);
                if (!light) { torch.SwitchOff(); nv.Toggle(); }
                brain.gameObject.SetActive(true);
                yield return null;
                teleport(motor, new Vector3(Drift - 3f, 0.05f, 13.5f), new Vector3(Drift - 14f, 1.4f, 13.5f));
                brain.Warp(new Vector3(Drift - 13f, 0f, 13.5f), 90f);
                brain.Stop();
                yield return null;
                for (; seen[k] < 5f && !brain.Perception.CanSeePlayer; seen[k] += Time.deltaTime) yield return null;
                brain.gameObject.SetActive(false);
                yield return new WaitForSeconds(0.5f);
            }
            Result(seen[0] < seen[1], $"Goggles: ten metres away the torch is seen after {seen[0]:0.0} s, the goggles after {seen[1]:0.0} s (5.0 = never)");
            float charge = torch.Charge;
            yield return new WaitForSeconds(5f);
            Info($"Goggles: use {(charge - torch.Charge) / 5f * 60f:0} % of the battery a minute");
            torch.SetCharge(0f, false);
            yield return new WaitForSeconds(1f);
            Result(nv.IsOn, "Goggles: still show something with a flat battery");
            yield return shot("goggles_flat");
            nv.SwitchOff();
        }

        // ============================================================================ the Warden

        internal static IEnumerator Warden(PlayerMotor motor)
        {
            Quiet();
            var health = motor.GetComponent<Health>();
            var hiding = motor.GetComponent<PlayerHiding>();
            foreach (Door d in Object.FindObjectsByType<Door>().Where(d => !d.IsLocked && Mathf.Abs(d.transform.position.x - Ward) < 24f)) d.SetOpen(true, d.transform.position);
            var brain = Find<EnemyBrain>("Warden_Ward");
            brain.gameObject.SetActive(true);
            yield return null;
            teleport(motor, new Vector3(Ward, 0.05f, 24f), new Vector3(Ward, 1.6f, 10f));
            brain.Warp(new Vector3(Ward, 0f, 14f), 0f);
            health.Invulnerable = false;
            float hit = 0f, first = -1f, began = Time.time;
            void Hurt(DamageInfo d) { hit += d.Amount; if (first < 0f) first = Time.time - began; health.SetHealth(health.Max); }
            health.Damaged += Hurt;
            for (int i = 0; i < 7; i++) { yield return new WaitForSeconds(0.6f); yield return shot($"warden_comes{i}"); }
            yield return new WaitForSeconds(3f);
            Result(hit > 0f, $"Warden: walks up and hits after {first:0.0} s, {hit:0} damage in {Time.time - began:0} s");
            health.Damaged -= Hurt;
            health.Invulnerable = true;
            var his = brain.GetComponent<Health>();
            for (int i = 0; i < 30; i++) his.TakeDamage(new DamageInfo(200f, brain.transform.position + Vector3.up, Vector3.forward, Vector3.back, 5f, motor.gameObject));
            yield return new WaitForSeconds(0.5f);
            Result(his.IsAlive && !brain.IsDead, "Warden: 6000 damage don't stop him");
            yield return Doorways(brain);
            // Out of his sight, into a locker: he looks round and goes.
            int found = 0, tries = 3;
            for (int k = 0; k < tries; k++)
            {
                HidingSpot spot = HidingSpot.All.Where(s => s.Slats && Mathf.Abs(s.transform.position.x - Ward) < 12f && s.transform.position.z > 13f && s.transform.position.z < 34f).OrderBy(s => s.name + s.transform.position.z).ElementAt(k);
                brain.gameObject.SetActive(false);
                teleport(motor, spot.Exit.position + Vector3.up * 0.05f, spot.transform.position);
                yield return null;
                hiding.Enter(spot);
                yield return new WaitForSeconds(1.5f);
                brain.gameObject.SetActive(true);
                yield return null;
                brain.Warp(new Vector3(Ward, 0f, spot.transform.position.z > 23f ? 10f : 32f), 0f);
                brain.LastKnownPlayerPosition = motor.transform.position;
                NoiseSystem.Emit(motor.transform.position, 60f, NoiseKind.Object, motor.gameObject);
                float near = 99f;
                for (float t = 0f; t < 18f && hiding.IsHidden; t += Time.deltaTime) { near = Mathf.Min(near, Vector3.Distance(brain.transform.position, motor.transform.position)); yield return null; }
                if (!hiding.IsHidden) found++;
                Info($"Warden: hidden at {spot.transform.position}, he came as near as {near:0.0} m, {(hiding.IsHidden ? "did not find the player" : "dragged the player out")}");
                yield return shot("warden_locker" + k);
                if (hiding.IsHidden) hiding.Leave();
                yield return new WaitForSeconds(1.5f);
            }
            Result(found < tries, $"Warden: found a hidden player {found} of {tries} times");
            brain.gameObject.SetActive(false);
        }

        /// <summary>He is taller than the door frames: under each of them his head has to be below it, and up again behind.</summary>
        private static IEnumerator Doorways(EnemyBrain brain)
        {
            var duck = brain.GetComponent<DoorDuck>();
            var agent = brain.GetComponent<UnityEngine.AI.NavMeshAgent>();
            brain.enabled = false;
            int frames = 0, bumped = 0;
            float tallest = 0f, worst = 0f;
            for (float z = 6f; z < 42f && frames < 6; z += 0.25f)
                for (float x = -11f; x <= 11f && frames < 6; x += 0.5f)
                {
                    var at = new Vector3(Ward + x, 0.02f, z);
                    if (!Physics.SphereCast(at + Vector3.up * 1.2f, 0.12f, Vector3.up, out RaycastHit top, 1.3f, 1, QueryTriggerInteraction.Ignore) || top.point.y > 2.4f || top.point.y < 2f) continue;
                    if (!UnityEngine.AI.NavMesh.SamplePosition(at, out UnityEngine.AI.NavMeshHit floor, 0.12f, agent.areaMask)) continue;
                    frames++;
                    foreach (float yaw in new[] { 0f, 90f })
                    {
                        brain.Warp(floor.position, yaw);
                        yield return new WaitForSeconds(0.8f);
                        float over = duck.Top - top.point.y;
                        worst = Mathf.Max(worst, over);
                        if (over > 0.05f) bumped++;
                        if (frames == 1) yield return shot("warden_door" + yaw);
                    }
                    x += 3f;
                }
            brain.Warp(new Vector3(Ward, 0f, 24f), 0f);
            for (float t = 0f; t < 1.5f; t += Time.deltaTime) { tallest = Mathf.Max(tallest, duck.Top); yield return null; }
            Result(frames > 0 && bumped == 0 && duck.Bend < 5f, $"Warden: ducks under {frames} door frames ({bumped} times his head was in one, {worst:0.00} m at the worst), stands {tallest:0.0} m tall in the open");
            brain.enabled = true;
        }

        // ============================================================================ through the Ward

        private static IEnumerator WardStart(PlayerMotor motor)
        {
            Quiet();
            StoryUpTo("Obj_7b_Cell");
            Find<WardIntake>("Intake").LockUp();
            yield return new WaitForSeconds(1f);
        }

        /// <summary>Guns gone, the four puzzles, saving and loading half way.</summary>
        internal static IEnumerator WardPuzzles(PlayerMotor motor)
        {
            var arms = motor.GetComponentInChildren<WeaponController>(true);
            int pistol = arms.Ammo.Get(AmmoType.Pistol), had = arms.Weapons.Count(w => w.IsUnlocked);
            yield return WardStart(motor);
            var locker = Object.FindAnyObjectByType<WeaponLocker>();
            Result(had >= 3 && arms.Weapons.All(w => !w.IsUnlocked) && arms.Ammo.Get(AmmoType.Pistol) == 0 && locker.IsFull, $"Ward: {had} weapons and the ammo are taken away");
            yield return shot("ward_cell");
            // the count scratched into the wall, his file, and the other papers
            foreach ((string name, Vector3 at, Vector3 look) in new[] { ("ward_scratches", new Vector3(-9.6f, 0.05f, 31.9f), new Vector3(-11.94f, 1.5f, 31.75f)), ("ward_file", new Vector3(-10.4f, 0.05f, 32.5f), new Vector3(-11.28f, 0.9f, 32.14f)), ("ward_papers", new Vector3(-9.9f, 0.05f, 32.6f), new Vector3(-10.1f, 0.68f, 33.5f)) })
            {
                teleport(motor, at + Vector3.right * Ward, look + Vector3.right * Ward);
                yield return new WaitForSeconds(0.8f);
                yield return shot(name);
                if (name == "ward_scratches") continue;
                var aimed = motor.GetComponentInChildren<HorrorGame.Interaction.PlayerInteractor>().Focus as HorrorGame.Interaction.NotePickup;
                Result(aimed != null && aimed.Note != null, $"Ward: looking at {name} offers {(aimed != null && aimed.Note != null ? aimed.Note.name : "nothing")}");
            }
            yield return Reload();
            motor = Me; arms = motor.GetComponentInChildren<WeaponController>(true); locker = Object.FindAnyObjectByType<WeaponLocker>();
            motor.GetComponent<Health>().Invulnerable = true;
            Result(locker.IsFull && arms.Weapons.All(w => !w.IsUnlocked) && Mathf.Abs(motor.transform.position.x - Ward) < 12f && GameManager.Instance.CurrentObjective.name == "Obj_7b_Cell",
                $"Ward: after dying the player is in the cell again, the guns still wait at the desk ({motor.transform.position}, {GameManager.Instance.CurrentObjective.name})");
            Quiet();
            yield return AutoTestChecks.Level("Ward", new Vector3(Ward - 10f, 0f, 32.6f), Ward);
            Result(Done("Obj_7b_Cell") && Done("Obj_7c_WardPower") && Done("Obj_7d_Charts"), "Ward: cell, generator and charts finish their steps; next is " + GameManager.Instance.CurrentObjective.name);
            Result(!Find<Door>("Door_Office").IsLocked, "Ward: the charts unlock the office");
            Vector3 hall = new Vector3(Ward, 0f, 20f);
            foreach (ItemPickup p in Object.FindObjectsByType<ItemPickup>().Where(p => Mathf.Abs(p.transform.position.x - Ward) < 24f))
                Result(Near(hall, p.transform.position, 2.2f), $"Ward: {p.name} can be reached at {p.transform.position}");
            foreach (NotePickup p in Object.FindObjectsByType<NotePickup>().Where(p => Mathf.Abs(p.transform.position.x - Ward) < 24f && p.transform.position.z < 34f && p.transform.position.z > 0f))
                Result(Near(hall, p.transform.position, 2.2f), $"Ward: {p.name} can be reached at {p.transform.position}");
            foreach ((string n, Vector3 at, Vector3 to) in new[] { ("hall", new Vector3(0f, 0.05f, 2f), new Vector3(0f, 1.4f, 30f)), ("beds", new Vector3(-4f, 0.05f, 17f), new Vector3(-11f, 0.9f, 17f)), ("treatment", new Vector3(4f, 0.05f, 26f), new Vector3(7f, 1.4f, 34f)), ("laundry", new Vector3(-3.4f, 0.05f, 11.6f), new Vector3(-9f, 1.2f, 5f)) })
            {
                teleport(motor, at + Vector3.right * Ward, to + Vector3.right * Ward);
                yield return new WaitForSeconds(0.8f);
                yield return shot("ward_lit_" + n);
            }
        }

        internal static bool Near(Vector3 from, Vector3 to, float reach)
        {
            var path = new NavMeshPath();
            if (!NavMesh.SamplePosition(from, out NavMeshHit a, 1.5f, NavMesh.AllAreas)) return false;
            to.y = 0f;
            if (!NavMesh.SamplePosition(to, out NavMeshHit b, reach, NavMesh.AllAreas)) return false;
            NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path);
            return path.corners.Length > 0 && Vector3.Distance(path.corners.Last(), to) < reach;
        }

        /// <summary>Both chases, run by the keys with normal health; then the guns, and the way down.</summary>
        internal static IEnumerator WardRun(PlayerMotor motor)
        {
            var arms = motor.GetComponentInChildren<WeaponController>(true);
            int pistol = arms.Ammo.Get(AmmoType.Pistol), had = arms.Weapons.Count(w => w.IsUnlocked);
            yield return WardStart(motor);
            var health = motor.GetComponent<Health>();
            var who = motor.GetComponentInChildren<PlayerInteractor>();
            yield return AutoTestChecks.Play(Find<PuzzlePanel>("Puzzle_WardGenerator"));
            yield return AutoTestChecks.Play(Find<PuzzlePanel>("Puzzle_Charts"));
            foreach (DialLock d in Object.FindObjectsByType<DialLock>().Where(d => d.name == "Puzzle_CellLock"))
            {
                string code = AutoTestChecks.Get<string>(d, "code");
                for (int i = 0; i < code.Length; i++) for (int k = 0; k < 10 && d.DigitAt(i) != code[i] - '0'; k++) d.Turn(i, null);
            }
            yield return new WaitForSeconds(1.5f);
            var gap = Find<Squeeze>("Squeeze_Surgery");
            teleport(motor, new Vector3(Ward + 3.6f, 0.05f, 10f), new Vector3(Ward + 8f, 1f, 6f));
            yield return new WaitForSeconds(1f);
            gap.Interact(who);
            Result(!gap.Busy, "Ward: the gap is refused before the key");
            var a = Find<ChaseRun>("Chase_WardA");
            Result(!a.IsRunning, "Ward: no chase before the key");
            Find<ItemPickup>("Pickup_SurgeryKey").Interact(who);
            teleport(motor, new Vector3(Ward + 7.4f, 0.05f, 6.6f), new Vector3(Ward + 3f, 1f, 10f));
            health.Invulnerable = false;
            float began = Time.time;
            yield return Go(motor, new Vector3(Ward + 1f, 0f, 10f), true, 8f);
            Result(a.IsRunning, "Ward: leaving the office starts the chase");
            EnemyBrain warden = a.Hunters[0];
            float closest = 99f;
            bool Track() { if (warden.gameObject.activeSelf && Time.time > began + 3f) closest = Mathf.Min(closest, Vector3.Distance(warden.transform.position, motor.transform.position)); return false; }
            yield return Go(motor, new Vector3(Ward + 7f, 0f, 33.1f), true, 25f, Track);
            yield return shot("wardrun_gap");
            float left = health.Current;
            gap.Interact(who);
            for (float t = 0f; t < 6f && gap.Busy; t += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(1f);
            Result(health.IsAlive && a.IsDone && !warden.gameObject.activeSelf && motor.transform.position.z > 34.3f, $"Ward chase 1: ran {Time.time - began:0} s, he was {closest:0.0} m behind at the nearest, {left:0} health left, now at {motor.transform.position}");
            yield return Go(motor, new Vector3(Ward - 5.5f, 0f, 38.6f), false, 12f);
            yield return shot("wardrun_surgery");
            var b = Find<ChaseRun>("Chase_WardB");
            health.SetHealth(health.Max);
            yield return AutoTestChecks.Play(Find<PuzzlePanel>("Puzzle_SurgeryLamp"));
            began = Time.time; closest = 99f;
            yield return new WaitForSeconds(0.7f); // the player looks up
            Result(b.IsRunning, "Ward: the lamp starts the second chase");
            yield return Go(motor, new Vector3(Ward, 0f, 20f), true, 20f, Track);
            yield return shot("wardrun_corridor");
            yield return Go(motor, new Vector3(Ward, 0f, -4f), true, 20f, Track);
            yield return new WaitForSeconds(1.2f);
            var gate = Find<Door>("Door_ReceptionGate");
            Result(health.IsAlive && b.IsDone && gate.IsLocked && !gate.IsOpen && !warden.gameObject.activeSelf, $"Ward chase 2: ran {Time.time - began:0} s, {closest:0.0} m behind at the nearest, {health.Current:0} health left, gate shut={!gate.IsOpen}");
            teleport(motor, new Vector3(Ward, 0.05f, -2.4f), new Vector3(Ward, 1.2f, 3f));
            yield return new WaitForSeconds(0.6f);
            yield return shot("wardrun_gate");
            teleport(motor, new Vector3(Ward + 4.9f, 0.05f, -5f), new Vector3(Ward + 4.9f, 0.95f, -3.2f));
            yield return new WaitForSeconds(0.6f);
            yield return shot("wardrun_guns");
            Object.FindAnyObjectByType<WeaponLocker>().Interact(who);
            yield return new WaitForSeconds(1.5f);
            Result(arms.Weapons.Count(w => w.IsUnlocked) == had && arms.Ammo.Get(AmmoType.Pistol) == pistol, $"Ward: {had} weapons and {pistol} pistol rounds are back");
            Result(GameManager.Instance.CurrentObjective.name == "Obj_7h_WardLift", "Ward: now " + GameManager.Instance.CurrentObjective.name);
            health.Invulnerable = true;
        }

        // ============================================================================ through the drift

        internal static IEnumerator DriftRun(PlayerMotor motor)
        {
            Quiet();
            StoryUpTo("Obj_11b_Goggles");
            var health = motor.GetComponent<Health>();
            var who = motor.GetComponentInChildren<PlayerInteractor>();
            teleport(motor, new Vector3(Drift, 0.05f, 28.5f), new Vector3(Drift, 1f, 10f));
            yield return new WaitForSeconds(1f);
            Vector3 start = new Vector3(Drift, 0f, 28f);
            foreach (Interactable p in Object.FindObjectsByType<Interactable>().Where(p => (p is ItemPickup || p is NotePickup) && Mathf.Abs(p.transform.position.x - Drift) < 24f))
                Result(Near(start, p.transform.position, 2.2f), $"Drift: {p.name} can be reached at {p.transform.position}");
            Find<ItemPickup>("Pickup_Goggles").Interact(who);
            yield return AutoTestChecks.Level("Drift", start, Drift);
            Result(Done("Obj_11c_Air"), "Drift: the air is on");
            var charge = Object.FindAnyObjectByType<BlastCharge>();
            charge.Interact(who);
            yield return null;
            Result(!charge.Blown && charge.CanInteract(who), "Drift: no blast without dynamite");
            Find<ItemPickup>("Pickup_Dynamite").Interact(who);
            teleport(motor, new Vector3(Drift + 5f, 0.05f, -6.6f), new Vector3(Drift + 7f, 1.2f, -6.75f));
            yield return new WaitForSeconds(0.5f);
            yield return shot("drift_rocks");
            health.Invulnerable = false;
            charge.Interact(who);
            yield return new WaitForSeconds(0.4f);
            yield return shot("drift_fuse");
            yield return Go(motor, new Vector3(Drift - 2.5f, 0f, 0f), true, 5f);
            motor.GetComponent<PlayerLook>().SetView(130f, 0f);
            for (float t = 0f; t < 6f && !charge.Blown; t += Time.deltaTime) yield return null;
            yield return shot("drift_blast");
            yield return new WaitForSeconds(0.9f);
            yield return shot("drift_dust");
            Result(charge.Blown && health.IsAlive && Done("Obj_11e_Blast"), $"Drift: blown, {health.Current:0} health left at a distance");
            var chase = Find<ChaseRun>("Chase_Drift");
            Result(chase.IsRunning, "Drift: the blast wakes them");
            float began = Time.time, nearest = 99f;
            bool Track() { foreach (EnemyBrain h in chase.Hunters) if (h.gameObject.activeSelf) nearest = Mathf.Min(nearest, Vector3.Distance(h.transform.position, motor.transform.position)); return chase.IsDone; }
            yield return Go(motor, new Vector3(Drift + 13f, 0f, -7.5f), true, 20f, Track);
            yield return new WaitForSeconds(1f);
            var station = Find<Door>("Door_Station");
            Result(health.IsAlive && chase.IsDone && station.IsLocked && !station.IsOpen, $"Drift chase: {Time.time - began:0} s, nearest {nearest:0.0} m, {health.Current:0} health left, station door shut={!station.IsOpen}");
            yield return shot("drift_station");
            health.Invulnerable = true;
            teleport(motor, new Vector3(Drift + 14f, 0.05f, -9f), new Vector3(Drift + 12f, 1.4f, -14f));
            yield return AutoTestChecks.Play(Find<PuzzlePanel>("Puzzle_DriftBell"));
            var hold = Find<HoldOutEvent>("CageCall");
            yield return new WaitForSeconds(8f);
            EnemyBrain warden = Find<EnemyBrain>("Warden_Drift");
            Result(hold.IsRunning && warden.gameObject.activeSelf && !station.IsLocked, "Drift: the cage is called, the Warden comes to the door");
            // The worst moment to save: half way through the wait.
            motor.GetComponentInChildren<PlayerCheckpointState>().SaveCheckpoint("autotest_wait", motor.transform.position, 0f, false);
            yield return Reload();
            motor = Me; health = motor.GetComponent<Health>(); health.Invulnerable = true;
            hold = Find<HoldOutEvent>("CageCall"); warden = Find<EnemyBrain>("Warden_Drift");
            Result(hold.IsRunning, "Drift: loaded in the middle of the wait, it starts over");
            var door = Find<Door>("Door_Station");
            float opened = -1f;
            for (float t = 0f; t < 22f && opened < 0f; t += Time.deltaTime) { if (door.IsOpen) opened = t; yield return null; }
            Result(opened >= 0f, $"Drift: the Warden breaks into the station after {opened:0} s (door locked={door.IsLocked}, he is at {warden.transform.position}, {warden.CurrentState?.GetType().Name})");
            for (int i = 0; i < 2; i++) { yield return new WaitForSeconds(1f); motor.GetComponent<PlayerLook>().SetView(Quaternion.LookRotation(warden.transform.position - motor.transform.position).eulerAngles.y, 0f); yield return null; yield return shot("drift_wait" + i); }
            // Round the ring: through the gap in the fall he can't follow.
            var gap = Find<Squeeze>("Squeeze_Drift");
            health.SetHealth(health.Max);
            health.Invulnerable = false;
            float hurt = 0f;
            health.Damaged += d => hurt += d.Amount;
            yield return Go(motor, new Vector3(Drift + 16.5f, 0f, 2.1f), true, 12f);
            gap.Interact(motor.GetComponentInChildren<PlayerInteractor>());
            for (float t = 0f; t < 5f && gap.Busy; t += Time.deltaTime) yield return null;
            Result(health.IsAlive && motor.transform.position.z > 3.5f, $"Drift: through the gap, away from him, {hurt:0} damage on the way");
            health.Invulnerable = true;
            for (float t = 0f; t < 45f && !hold.IsFinished; t += Time.deltaTime) yield return null;
            var cage = Object.FindObjectsByType<Door>().Where(d => Mathf.Abs(d.transform.position.x - Drift - 15f) < 1.5f && Mathf.Abs(d.transform.position.z + 14f) < 1.5f).First();
            yield return new WaitForSeconds(1.5f);
            Result(hold.IsFinished && !cage.IsLocked, $"Drift: the cage is here ({cage.name}, open={cage.IsOpen})");
            if (!cage.IsOpen) cage.SetOpen(true, motor.transform.position);
            yield return new WaitForSeconds(1.5f);
            LiftRide ride = Object.FindObjectsByType<LiftRide>().OrderBy(r => (r.transform.position - cage.transform.position).sqrMagnitude).First();
            Transform from = ride.DepartAnchor;
            teleport(motor, from.position + from.forward * 0.3f + Vector3.up * 0.05f, from.position + from.forward * 4f + Vector3.up * 1.6f);
            var body = motor.GetComponent<CharacterController>();
            for (float t = 0f; t < 1f && !ride.IsRiding; t += Time.deltaTime) { body.Move(from.forward * (2f * Time.deltaTime) + Vector3.down * 0.02f); yield return null; }
            yield return AutoTestLifts.Ride(ride, motor, shot, "drift_lift");
            Result(Find<ChaseRun>("Chase_Cage").IsDone && !warden.gameObject.activeSelf, "Drift: the Warden stays behind");
        }

        // ============================================================================ the dead

        internal static IEnumerator Bodies(PlayerMotor motor)
        {
            Quiet();
            Transform[] all = GameObject.Find("Phase25_Dead").transform.Cast<Transform>().Where(t => t.name.StartsWith("Body_") || t.name.StartsWith("F_") || t.name.StartsWith("Dead_")).ToArray();
            Info($"Bodies: {all.Length} new ones, by level x: " + string.Join(", ", all.GroupBy(t => Mathf.RoundToInt(t.position.x / 60f) * 60).OrderBy(g => g.Key).Select(g => $"{g.Key}: {g.Count()}")));
            int blocking = 0, floating = 0;
            foreach (Transform b in all)
            {
                foreach (Collider c in b.GetComponentsInChildren<Collider>()) if (!c.isTrigger && c.gameObject.layer == 0) blocking++;
                Bounds box = b.GetComponentsInChildren<Renderer>().Where(r => r is MeshRenderer).Select(r => r.bounds).Aggregate((x, y) => { x.Encapsulate(y); return x; });
                bool floor = Physics.Raycast(box.center + Vector3.up * 0.6f, Vector3.down, out RaycastHit hit, 4f, 1, QueryTriggerInteraction.Ignore);
                if (!floor || box.min.y > hit.point.y + 0.12f || box.min.y < hit.point.y - 0.25f) { floating++; Info($"Bodies: {b.name} at {b.position} lies at {box.min.y:0.00}, the floor is {(floor ? hit.point.y.ToString("0.00") : "missing")}"); }
            }
            Result(all.Length >= 40 && blocking == 0 && floating == 0, $"Bodies: {blocking} solid, {floating} not on the floor");
            var torch = motor.GetComponentInChildren<Flashlight>();
            torch.SetCharge(100f, true);
            foreach (Transform b in all.Where((_, i) => i % 3 == 0))
            {
                Vector3 best = b.position + Vector3.back * 2.2f;
                float free = 0f;
                for (int i = 0; i < 12; i++)
                {
                    Vector3 d = Quaternion.Euler(0f, i * 30f, 0f) * Vector3.forward;
                    float r = Physics.SphereCast(b.position + Vector3.up * 0.9f, 0.3f, d, out RaycastHit h, 2.4f, 1, QueryTriggerInteraction.Ignore) ? h.distance : 2.4f;
                    if (r > free) { free = r; best = b.position + d * r; }
                }
                best.y = 0.05f;
                teleport(motor, best, b.position + Vector3.up * 0.3f);
                yield return new WaitForSeconds(0.35f);
                yield return shot("body_" + b.name);
            }
        }

        // ============================================================================ scenes

        internal static IEnumerator Scenes(PlayerMotor motor, int half = -1)
        {
            Quiet();
            var input = motor.GetComponent<PlayerInputHandler>();
            var hud = motor.transform.Find("HUD").GetComponent<Canvas>();
            var screen = Object.FindAnyObjectByType<IntroSequence>(FindObjectsInactive.Include);
            Cutscene[] all = Object.FindObjectsByType<Cutscene>(FindObjectsInactive.Include).OrderBy(c => c.name).ToArray();
            Result(all.Length == 15, "Scenes: " + string.Join(", ", all.Select(c => $"{c.name} ({c.ShotCount} pictures)")));
            foreach (Cutscene c in all.Where(c => !c.name.StartsWith("Scene_Ending") && c.name != "Scene_SecondTape").Where((_, i) => half < 0 || i / 6 == half))
            {
                foreach (Cutscene o in all) o.Forget(); // one scene may stand in another one's box
                (float x, float z) = c.name switch { "Scene_Tom" or "Scene_Plate3" => (180f, 24f), "Scene_LiftCrash" or "Scene_Plate1" => (60f, 32f), "Scene_Plate2" => (120f, 27f), "Scene_Listener" => (0f, 8f), "Scene_Roadblock" => (-206f, 90f), "Scene_Krall" => (Drift, 22f), _ => (Ward, 20f) };
                teleport(motor, new Vector3(x, 0.05f, z), new Vector3(x, 1.5f, z - 10f));
                yield return new WaitForSeconds(0.5f);
                float began = Time.time, next = Time.time + 0.6f;
                c.PlayNow();
                yield return null;
                int n = 0;
                while (c.IsPlaying && Time.time < began + 130f)
                {
                    if (Time.time > next) { next = Time.time + 2f; yield return shot($"{c.name}_{n++:00}"); }
                    if (screen.IsAsking && !screen.Answered) { yield return shot(c.name + "_asks"); screen.Answered = true; }
                    yield return null;
                }
                float took = Time.time - began;
                yield return new WaitForSeconds(1.5f);
                yield return shot(c.name + "_after");
                Result(!c.IsPlaying && c.Played && input.GameplayInputEnabled && hud.enabled && Camera.main.transform.IsChildOf(motor.transform.root), $"{c.name}: {took:0} s, the player is back in control");
                c.Forget();
                Quiet();
            }
        }

        // ============================================================================ visits

        internal static IEnumerator Visits(PlayerMotor motor)
        {
            Quiet();
            foreach ((string name, string step) in new[] { ("Visit_Pumps", "Obj_10c_SecondPlate") })
            {
                var visit = Object.FindObjectsByType<HunterVisit>(FindObjectsInactive.Include).First(v => v.name.StartsWith(name));
                Vector3 at = visit.transform.position; at.y = 0.05f;
                teleport(motor, at, at + Vector3.forward);
                yield return new WaitForSeconds(0.6f);
                bool early = visit.Fired;
                teleport(motor, new Vector3(0f, 0.05f, 2f), new Vector3(0f, 1.6f, 20f));
                StoryUpTo(step);
                teleport(motor, at, at + Vector3.forward);
                yield return new WaitForSeconds(4f);
                var hunter = AutoTestChecks.Get<EnemyBrain>(visit, "hunter");
                bool here = visit.IsHere && hunter.gameObject.activeSelf;
                bool path = false;
                if (here)
                {
                    motor.GetComponent<PlayerLook>().SetView(Quaternion.LookRotation(hunter.transform.position - motor.transform.position).eulerAngles.y, 0f);
                    path = Near(hunter.transform.position, motor.transform.position, 1.5f);
                    yield return new WaitForSeconds(3f);
                    yield return shot(name);
                }
                teleport(motor, new Vector3(0f, 0.05f, 2f), new Vector3(0f, 1.6f, 20f));
                Time.timeScale = 4f;
                for (float t = 0f; t < 110f && visit.IsHere; t += Time.deltaTime) yield return null;
                Time.timeScale = 1f;
                Result(!early && here && path && !visit.IsHere && !hunter.gameObject.activeSelf, $"{name}: waits for its step={!early}, he comes={here}, can reach the player={path}, and leaves={!visit.IsHere}");
            }
        }

        // ============================================================================ saves from before

        /// <summary>The user's old save, moved to each later level: nobody is sent back to the new places.</summary>
        internal static IEnumerator OldSaves(string file)
        {
            foreach ((string name, float x, float z, string[] done, string expected) in new[]
                     {
                         ("SL4", 60.8f, 34.8f, new string[0], "Obj_5"),
                         ("SL5", 120f, 27f, new[] { "Obj_8_CutPower" }, "Obj_9_Drain"),
                         ("SL5 just arrived", 120f, 27f, new string[0], "Obj_8_CutPower"),
                         ("SL6", 180f, 27f, new[] { "Obj_8_CutPower", "Obj_9_Drain" }, "Obj_12_Overrides"),
                     })
            {
                var save = JsonUtility.FromJson<SaveData>(System.IO.File.ReadAllText(file));
                save.player.position = new Vector3(x, 0.05f, z);
                save.completedObjectives = save.completedObjectives.Concat(done).ToArray();
                CheckpointManager.LoadFromSave(save);
                yield return new WaitForSeconds(1f);
                while (SceneLoader.IsLoading) yield return null;
                yield return new WaitForSeconds(3f);
                PlayerMotor motor = Me;
                motor.GetComponent<Health>().Invulnerable = true;
                string now = GameManager.Instance.CurrentObjective.name;
                Result(now.StartsWith(expected) && Mathf.Abs(motor.transform.position.x - x) < 3f && motor.transform.position.y > -0.5f, $"Old save {name}: objective {now} (expected {expected}), player at {motor.transform.position}, difficulty {Difficulty.Level}");
                yield return shot("oldsave_" + name);
            }
        }
    }
}
