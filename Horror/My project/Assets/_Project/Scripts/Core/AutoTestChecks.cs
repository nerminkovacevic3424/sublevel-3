using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HorrorGame.AI;
using HorrorGame.Combat;
using HorrorGame.Interaction;
using HorrorGame.Lighting;
using HorrorGame.Player;
using HorrorGame.Weapons;
using UnityEngine;
using UnityEngine.AI;

namespace HorrorGame.Core
{
    /// <summary>
    /// The pass/fail half of the -autotest tour: monsters behind closed doors, pickups you can
    /// really reach, reloading by itself, puzzles solved by pressing their buttons, and whether
    /// each level can be finished in order. Every line starts with PASS, FAIL or INFO.
    /// </summary>
    internal static class AutoTestChecks
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

        internal static void Result(bool ok, string text) => Debug.Log($"[AutoTest] {(ok ? "PASS" : "FAIL")} {text}");
        internal static void Info(string text) => Debug.Log("[AutoTest] INFO " + text);

        internal static T Get<T>(object o, string field)
        {
            for (System.Type t = o.GetType(); t != null; t = t.BaseType)
            {
                FieldInfo f = t.GetField(field, Hidden | BindingFlags.DeclaredOnly);
                if (f != null) return (T)f.GetValue(o);
            }
            throw new System.MissingFieldException(o.GetType().Name, field);
        }

        // ============================================================================ Continue in a lift

        /// <summary>After Continue inside an arrival cab: is the door open, and can the player walk out?</summary>
        internal static IEnumerator LiftExit(PlayerMotor motor)
        {
            Door door = Object.FindObjectsByType<Door>().OrderBy(d => (d.transform.position - motor.transform.position).sqrMagnitude).First();
            Vector3 start = motor.transform.position;
            Result(door.IsOpen && !door.IsLocked, $"Continue in lift: {door.name} open={door.IsOpen} locked={door.IsLocked}, player at {start}");
            var body = motor.GetComponent<CharacterController>();
            Vector3 dir = door.transform.position - start;
            dir.y = 0f;
            dir.Normalize();
            float sign = Mathf.Sign(Vector3.Dot(door.transform.forward, dir));
            Vector3 beyond = door.transform.position + door.transform.forward * (sign * 2f);
            for (float t = 0f; t < 3f; t += Time.deltaTime)
            {
                Vector3 to = beyond - motor.transform.position;
                to.y = 0f;
                if (to.magnitude < 0.3f) break;
                body.Move(to.normalized * (3f * Time.deltaTime));
                yield return null;
            }
            Vector3 left = beyond - motor.transform.position;
            left.y = 0f;
            Result(left.magnitude < 0.6f, $"Continue in lift: walked out of the cab to {motor.transform.position}");
        }

        // ============================================================================ doors

        internal static IEnumerator ClosedDoor(PlayerMotor motor, Health health, Door door, EnemyBrain brain, System.Action<PlayerMotor, Vector3, Vector3> teleport)
        {
            int hits = 0, hitsClosed = 0;
            bool locked = door.IsLocked;
            Collider[] panel = door.GetComponentsInChildren<Collider>().Where(c => !c.isTrigger).ToArray();
            Vector3 mid = panel.Length > 0 ? panel[0].bounds.center : door.transform.position;
            mid.y = door.transform.position.y;
            Vector3 n = door.transform.forward;
            void Hit(DamageInfo d)
            {
                health.SetHealth(health.Max);
                if (d.Source != brain.gameObject) { Info($"Door {door.name}: a hit by {(d.Source != null ? d.Source.name + " at " + d.Source.transform.position : "?")}, player at {motor.transform.position}, door open={door.IsOpen}"); return; }
                hits++;
                if (!door.IsOpen) hitsClosed++;
            }

            if (!NavMesh.SamplePosition(mid + n * 1.1f, out NavMeshHit there, 0.8f, NavMesh.AllAreas))
            {
                Result(false, $"Door {door.name}: no NavMesh on the enemy's side");
                yield break;
            }
            teleport(motor, new Vector3(mid.x, door.transform.position.y + 0.05f, mid.z) - n * 0.75f, mid + Vector3.up * 1.4f);
            brain.Agent.Warp(there.position);
            health.Invulnerable = false;
            health.Damaged += Hit;
            float opened = -1f, side = 1f, closest = 99f;
            brain.LastKnownPlayerPosition = motor.transform.position;
            brain.ChangeState(brain.Chase);
            for (float t = 0f; t < 6f; t += Time.deltaTime)
            {
                if (door.IsOpen && opened < 0f) opened = t;
                if (!door.IsOpen)
                {
                    side = Mathf.Min(side, Vector3.Dot(brain.transform.position - mid, n));
                    closest = Mathf.Min(closest, Vector3.Distance(brain.transform.position, motor.transform.position));
                    if (!(brain.CurrentState is ChaseState) && !(brain.CurrentState is AttackState)) { brain.LastKnownPlayerPosition = motor.transform.position; brain.ChangeState(brain.Chase); }
                }
                yield return null;
            }
            health.Damaged -= Hit;
            health.SetHealth(health.Max);
            health.Invulnerable = true;
            Result(hitsClosed == 0, $"Door {door.name} ({(locked ? "locked" : "shut")}) vs {brain.name}: {hitsClosed} hits while closed, {hits - hitsClosed} after it opened; closest {closest:0.00} m");
            Result(side > 0f, $"Door {door.name}: enemy stayed on its side (min {side:0.00} m from the panel)");
            if (locked) Result(opened < 0f, $"Door {door.name}: stayed locked");
            else if (!brain.Data.canOpenDoors) Result(opened < 0f, $"Door {door.name}: {brain.name} could not open it");
            else if (brain.Data.canOpenDoors && opened < 0f) Result(false, $"Door {door.name}: {brain.name} never got it open");
            else Info($"Door {door.name}: burst open after {opened:0.0} s");
        }

        // ============================================================================ weapons

        /// <summary>Every bar full and half full: the colour must reach the edge (looked at in the pictures).</summary>
        internal static IEnumerator Bars(PlayerMotor motor, System.Func<string, IEnumerator> shot)
        {
            var bars = motor.transform.root.GetComponentsInChildren<UI.MeterBarUI>(true);
            Time.timeScale = 0f; // nothing else moves them meanwhile
            foreach (float v in new[] { 1f, 0.5f })
            {
                foreach (UI.MeterBarUI bar in bars) { bar.SetValue(v); bar.GetComponent<CanvasGroup>().alpha = 1f; }
                yield return shot($"bars_{v * 100f:0}");
            }
            Time.timeScale = 1f;
            foreach (UI.MeterBarUI bar in bars)
            {
                var fill = Get<UnityEngine.UI.Image>(bar, "fill");
                Result(fill.sprite != null && fill.sprite.name.StartsWith("UI_BarFill"), $"Bar {bar.name}: filled with {(fill.sprite != null ? fill.sprite.name : "nothing")}");
            }
        }

        /// <summary>A flare sticks to the creature it hits, walks with it, and lies on the floor with its body.</summary>
        internal static IEnumerator Flare(PlayerMotor motor, WeaponController wc, System.Action<PlayerMotor, Vector3, Vector3> teleport, System.Func<string, IEnumerator> shot)
        {
            int slot = Enumerable.Range(0, wc.Weapons.Count).First(i => wc.Weapons[i].Data.ammoType == AmmoType.Flare);
            wc.Unlock(wc.Weapons[slot].Data, false);
            wc.Ammo.Add(AmmoType.Flare, 20);
            wc.TryEquip(slot);
            yield return new WaitForSeconds(1.5f);
            foreach (string kind in new[] { "Crawler", "Infected", "Stalker", "Soldier", "Brute" })
            {
                EnemyBrain brain = Object.FindObjectsByType<EnemyBrain>().Where(b => !b.IsDead && b.isActiveAndEnabled && b.Data.name == kind).OrderBy(b => b.name).FirstOrDefault();
                if (brain == null) { Info("Flare: no " + kind); continue; }
                Vector3 chest = brain.GetComponentInChildren<EnemyRagdoll>().GetComponentsInChildren<Rigidbody>()[0].worldCenterOfMass;
                teleport(motor, brain.transform.position + brain.transform.forward * 3f + Vector3.up * 0.05f, chest);
                yield return new WaitForSeconds(0.3f);
                FlareProjectile flare = null;
                int onTarget = 0, slipped = 0;
                for (int tries = 0; tries < 5 && (flare == null || flare.StuckTo == null || !flare.StuckTo.IsChildOf(brain.transform)); tries++)
                {
                    if (brain == null || brain.IsDead) break;
                    for (float t = 0f; t < 5f && (wc.Weapons[slot].IsReloading || wc.Weapons[slot].LoadedAmmo < 1); t += Time.deltaTime) yield return null; // a miss is followed by a reload
                    var before = new HashSet<FlareProjectile>(Object.FindObjectsByType<FlareProjectile>());
                    Rigidbody part = brain.GetComponentInChildren<EnemyRagdoll>().GetComponentsInChildren<Rigidbody>()[0];
                    motor.GetComponentInChildren<PlayerLook>().SetView(Yaw(part.worldCenterOfMass - motor.transform.position), Pitch(motor, part.worldCenterOfMass));
                    yield return null;
                    if (wc.Weapons[slot].LoadedAmmo < 1) wc.Weapons[slot].SetLoadedAmmo(1);
                    Transform eye = motor.GetComponentInChildren<Camera>().transform;
                    bool on = Physics.Raycast(eye.position, eye.forward, out RaycastHit seen, 20f, wc.HitMask, QueryTriggerInteraction.Ignore) && seen.collider.transform.IsChildOf(brain.transform);
                    float range = seen.distance;
                    wc.Weapons[slot].TryFire(true);
                    yield return new WaitForSeconds(0.35f);
                    flare = Object.FindObjectsByType<FlareProjectile>().FirstOrDefault(f => !before.Contains(f));
                    bool hit = flare != null && flare.StuckTo != null && flare.StuckTo.IsChildOf(brain.transform);
                    if (on) onTarget++;
                    if (on && !hit) slipped++;
                    Info($"Flare {kind} shot {tries + 1}: crosshair {(on ? "on it" : "off it")} at {range:0.0} m, {(hit ? "hit" : "missed")}");
                }
                bool stuck = flare != null && flare.StuckTo != null && flare.StuckTo.IsChildOf(brain.transform);
                if (!stuck && onTarget == 0) { Info($"Flare {kind}: it moved out of the crosshair every time"); continue; }
                Result(stuck && slipped == 0, $"Flare {kind}: {slipped} of {onTarget} aimed shots slipped past; stuck to {(flare != null && flare.StuckTo != null ? flare.StuckTo.name : "nothing")}");
                if (!stuck) continue;
                yield return shot("flare_" + kind + "_hit");
                Health health = brain.GetComponentInChildren<Health>();
                if (health == null) health = brain.GetComponentInParent<Health>();
                if (health.IsAlive) health.TakeDamage(new DamageInfo(99999f, flare.transform.position, Vector3.up, brain.transform.forward * -1f, 2f, motor.gameObject));
                yield return new WaitForSeconds(3f);
                if (flare == null) { Result(false, $"Flare {kind}: went out too early"); continue; }
                float up = flare.transform.position.y - brain.transform.position.y;
                float off = Vector3.Distance(flare.transform.position, flare.StuckTo.GetComponent<Collider>().ClosestPoint(flare.transform.position));
                Result(up < 0.75f && off < 0.12f, $"Flare {kind}: after it died the flare is {up:0.00} m above the floor, {off:0.00} m from its {flare.StuckTo.name}");
                yield return shot("flare_" + kind + "_dead");
            }
        }

        private static float Yaw(Vector3 to) => Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;

        private static float Pitch(PlayerMotor motor, Vector3 at)
        {
            Vector3 to = at - motor.GetComponentInChildren<Camera>().transform.position;
            return -Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg;
        }

        internal static IEnumerator AutoReload(WeaponController wc)
        {
            for (int i = 0; i < wc.Weapons.Count; i++)
            {
                Weapon w = wc.Weapons[i];
                if (!w.Data.UsesAmmo) continue;
                wc.Ammo.Add(w.Data.ammoType, 20);
                wc.TryEquip(i);
                yield return new WaitForSeconds(1.2f);
                w.SetLoadedAmmo(1);
                w.TryFire(true);
                yield return null;
                int after = w.LoadedAmmo;
                float t = 0f;
                while (t < 6f && (w.LoadedAmmo <= after || w.IsReloading)) { t += Time.deltaTime; yield return null; }
                Result(after == 0 && w.LoadedAmmo > 0, $"Auto-reload {w.Data.displayName}: fired to {after}, now {w.LoadedAmmo}/{w.Data.magazineSize} after {t:0.0} s");
            }
        }

        internal static IEnumerator Aiming(PlayerMotor motor, WeaponController wc, System.Func<string, IEnumerator> shot)
        {
            var input = motor.GetComponentInChildren<PlayerInputHandler>();
            for (int i = 0; i < wc.Weapons.Count; i++)
            {
                Weapon w = wc.Weapons[i];
                if (!w.Data.UsesAmmo) continue;
                wc.TryEquip(i);
                yield return new WaitForSeconds(1.2f);
                float hip = wc.CurrentSpread(w.Data), fov = wc.CameraFov;
                input.TestAim = true;
                yield return new WaitForSeconds(0.6f);
                float aim = wc.CurrentSpread(w.Data);
                Result(wc.IsAiming && aim < hip && wc.CameraFov < fov, $"Aim {w.Data.displayName}: spread {hip:0.00} -> {aim:0.00} deg, fov {fov:0} -> {wc.CameraFov:0}");
                yield return shot("aim_" + w.Data.displayName);
                input.TestAim = false;
                yield return new WaitForSeconds(0.4f);
            }
        }

        /// <summary>The player's own body: visible below, feet stay put while they stand, no part in front of the eyes.</summary>
        internal static IEnumerator Body(PlayerMotor motor, System.Func<string, IEnumerator> shot)
        {
            var input = motor.GetComponentInChildren<PlayerInputHandler>();
            var look = motor.GetComponentInChildren<PlayerLook>();
            Transform body = motor.transform.Find("Body");
            if (body == null) { Result(false, "Body: missing on the player"); yield break; }
            Transform[] feet = { Find(body, "LeftFoot"), Find(body, "RightFoot") };

            look.SetView(0f, 72f);
            yield return new WaitForSeconds(0.8f);
            yield return shot("body_down_standing");
            input.TestCrouch = true;
            yield return new WaitForSeconds(0.8f);
            yield return shot("body_down_crouched");
            input.TestCrouch = false;
            yield return new WaitForSeconds(0.8f);

            // A second camera shows the figure from the side while it walks.
            var side = new GameObject("SideCamera").AddComponent<Camera>();
            side.depth = 50f;
            side.fieldOfView = 55f;
            side.nearClipPlane = 0.05f;
            side.enabled = false;
            input.TestMove = Vector2.up;
            yield return new WaitForSeconds(0.6f);
            float travelled = 0f, slid = 0f;
            Vector3 lastBody = motor.transform.position;
            Vector3[] last = { feet[0].position, feet[1].position };
            for (float t = 0f; t < 1.6f; t += Time.deltaTime)
            {
                yield return new WaitForEndOfFrame();
                travelled += Vector3.Distance(lastBody, motor.transform.position);
                lastBody = motor.transform.position;
                float slowest = float.MaxValue;
                for (int i = 0; i < 2; i++)
                {
                    slowest = Mathf.Min(slowest, Vector3.ProjectOnPlane(feet[i].position - last[i], Vector3.up).magnitude);
                    last[i] = feet[i].position;
                }
                slid += slowest;
            }
            Result(travelled > 1f && slid < travelled * 0.25f, $"Body: walked {travelled:0.0} m, the standing foot slid {slid:0.00} m");
            yield return shot("body_down_walking");
            look.SetView(0f, 0f);
            side.enabled = true;
            for (int i = 0; i < 3; i++)
            {
                side.transform.position = motor.transform.position + new Vector3(-1.15f, 1.25f, 1.1f);
                side.transform.LookAt(motor.transform.position + new Vector3(0f, 0.8f, 0f));
                yield return shot("body_side_walking" + i);
                yield return new WaitForSeconds(0.17f);
                if (i == 1) input.TestMove = Vector2.zero;
            }
            Object.Destroy(side.gameObject);
            input.TestMove = Vector2.zero;
        }

        private static Transform Find(Transform root, string name) => root.GetComponentsInChildren<Transform>(true).First(t => t.name == name);

        /// <summary>The "near" layer: silent far from monsters, louder the closer an unaware one is.</summary>
        internal static IEnumerator NearMusic(PlayerMotor motor)
        {
            var music = Object.FindAnyObjectByType<Events.MusicDirector>();
            var near = Get<AudioSource>(music, "near");
            EnemyBrain[] all = Object.FindObjectsByType<EnemyBrain>();
            foreach (EnemyBrain b in all) b.gameObject.SetActive(false);
            yield return new WaitForSeconds(5f);
            float none = near.volume;
            EnemyBrain one = all.Where(b => b.name.StartsWith("Crawler")).OrderBy(b => b.name).First();
            one.gameObject.SetActive(true);
            yield return null;
            one.Agent.enabled = false;
            var heard = new List<float>();
            foreach (float d in new[] { 10f, 3.5f, 2f })
            {
                // Under the floor: near, but unable to see, reach or chase the player.
                one.transform.position = motor.transform.position + Vector3.forward * d + Vector3.down * (d > 5f ? 3f : 1f); // far: its eyes must not poke through the floor
                for (float t = 0f; t < 5f; t += Time.deltaTime)
                {
                    if (one.CurrentState != one.Idle) one.ChangeState(one.Idle);
                    yield return null;
                }
                heard.Add(near.volume / Mathf.Max(UI.SubtitleUI.Hush, 0.1f)); // Dan may be speaking: the music gives way to him
            }
            Result(near.clip != null && near.isPlaying && none < 0.02f && heard[0] < 0.02f && heard[1] > 0.05f && heard[2] > 0.05f, // it wears off with time, so closer is not always louder
               
                $"Near music: volume {none:0.00} with no monster, {heard[0]:0.00} at 10 m behind the floor, {heard[1]:0.00} at 3.5 m, {heard[2]:0.00} at 2 m");
            foreach (EnemyBrain b in all) b.gameObject.SetActive(true);
        }

        // ============================================================================ pickups

        /// <summary>Everything you can take: resting on something, and visible from where a player could stand.</summary>
        internal static void Pickups()
        {
            int ok = 0;
            var all = Object.FindObjectsByType<Interactable>().Where(i => i is WeaponPickup || i is ItemPickup || i is NotePickup).Select(i => (Component)i)
                .Concat(Object.FindObjectsByType<AmmoPickup>()).Concat(Object.FindObjectsByType<Healing.MedkitPickup>()).Concat(Object.FindObjectsByType<BatteryPickup>());
            foreach (Component c in all)
            {
                Collider[] own = c.GetComponentsInChildren<Collider>();
                Renderer[] rs = c.GetComponentsInChildren<MeshRenderer>().Where(r => r.enabled).ToArray();
                if (rs.Length == 0) continue;
                Bounds b = rs[0].bounds;
                foreach (Renderer r in rs) b.Encapsulate(r.bounds);

                float gap = 99f;
                foreach (RaycastHit h in Physics.RaycastAll(new Vector3(b.center.x, b.min.y + 0.15f, b.center.z), Vector3.down, 4f, ~0, QueryTriggerInteraction.Ignore))
                    if (!own.Contains(h.collider)) gap = Mathf.Min(gap, h.distance - 0.15f);
                bool inside = Physics.OverlapSphere(new Vector3(b.center.x, b.max.y + 0.003f, b.center.z), 0.001f, ~0, QueryTriggerInteraction.Ignore).Any(h => !own.Contains(h));

                bool seen = false;
                if (!(c is Interactable)) // walk-over: some standing spot touches the trigger with a clear line to it
                {
                    Bounds touch = c.GetComponent<Collider>().bounds;
                    for (int a = 0; a < 24 && !seen; a++)
                        foreach (float dist in new[] { 0f, 0.4f, 0.7f, 0.9f })
                        {
                            Vector3 p = b.center + Quaternion.Euler(0f, a * 15f, 0f) * Vector3.forward * dist;
                            // Real floors only (0, or -3 in the pump pit): the NavMesh also covers table tops.
                            float floor = b.min.y < -1.5f ? -3f : b.min.y > 1.4f && b.center.x > -1.6f && b.center.x < 0f && b.center.z > 31f ? 1.5f : 0f; // 1.5: the level 1 ledge (it has a ramp)
                            if (!NavMesh.SamplePosition(new Vector3(p.x, floor, p.z), out NavMeshHit nav, 0.3f, NavMesh.AllAreas) || Mathf.Abs(nav.position.y - floor) > 0.3f) continue;
                            Vector3 near = touch.ClosestPoint(nav.position + Vector3.up * 0.9f);
                            float flat = new Vector2(near.x - nav.position.x, near.z - nav.position.z).magnitude;
                            if (flat < 0.3f && near.y < nav.position.y + 1.7f && Items.PickupReach.ClearFrom(nav.position + Vector3.up * (floor > 1f ? 0.9f : 1.6f), c.transform.position)) { seen = true; break; }
                        }
                }
                else
                for (int a = 0; a < 16 && !seen; a++)
                    foreach (float dist in new[] { 0.6f, 1.1f, 1.6f })
                    {
                        Vector3 stand = b.center + Quaternion.Euler(0f, a * 22.5f, 0f) * Vector3.forward * dist;
                        if (!NavMesh.SamplePosition(new Vector3(stand.x, b.min.y - Mathf.Max(0f, Floor(b)), stand.z), out NavMeshHit nav, 0.5f, NavMesh.AllAreas)) continue;
                        Vector3 eye = nav.position + Vector3.up * 1.6f;
                        if (Vector3.Distance(eye, b.center) > 2.4f) continue;
                        if (!Physics.Linecast(eye, b.center, out RaycastHit h, ~0, QueryTriggerInteraction.Ignore) || own.Contains(h.collider)) { seen = true; break; }
                    }
                // On a wall, on a bed frame (the card) or on a body (Tom's letter): nothing solid right under it.
                bool wall = c.name.Contains("Axe") || c.name == "Card17" || c.name == "Letter" || (c is NotePickup && b.size.y > 0.15f);
                if (!inside && seen && (wall || Mathf.Abs(gap) < 0.06f)) ok++;
                else Result(false, $"Pickup {c.name} at {b.center}: gap {gap:0.00} m, inside something={inside}, reachable={seen}");
            }
            Result(ok > 0, $"Pickups: {ok} rest on a surface and can be reached");
        }

        /// <summary>Height of a pickup above the walkable floor (0 when it lies on it).</summary>
        private static float Floor(Bounds b) =>
            NavMesh.SamplePosition(b.center, out NavMeshHit hit, 2.2f, NavMesh.AllAreas) ? b.min.y - hit.position.y : 0f;

        // ============================================================================ puzzles, in the order a player can reach them

        internal static IEnumerator Level(string name, Vector3 start, float x)
        {
            bool Here(Component c) => Mathf.Abs(c.transform.position.x - x) < 30f;
            var panels = Object.FindObjectsByType<PuzzlePanel>().Where(Here).ToList();
            var dials = Object.FindObjectsByType<DialLock>().Where(Here).ToList();
            int others = Object.FindObjectsByType<FuseBox>().Count(Here) + (Object.FindObjectsByType<BreakerSwitch>().Any(Here) ? 1 : 0)
                         + (Object.FindObjectsByType<ValveWheel>().Any(Here) ? 1 : 0) + Object.FindObjectsByType<BlastCharge>().Count(Here);
            Result(panels.Count + dials.Count + others >= 3, $"{name}: {panels.Count} panels, {dials.Count} dial locks, {others} other puzzles");
            foreach (PuzzlePanel p in panels) Result(!p.IsSolved, $"{name}: {p.name} starts unsolved");

            for (int round = 1; round <= 8 && panels.Count + dials.Count > 0; round++)
            {
                bool any = false;
                foreach (PuzzlePanel p in panels.ToArray())
                {
                    if (!p.IsAvailable || !Reach(start, p.transform)) continue;
                    yield return Play(p);
                    Result(p.IsSolved, $"{name}: {p.name} solved by its own buttons (round {round})");
                    panels.Remove(p);
                    any = true;
                }
                foreach (DialLock d in dials.ToArray())
                {
                    if (!Reach(start, d.transform)) continue;
                    string code = Get<string>(d, "code");
                    for (int i = 0; i < code.Length; i++)
                        for (int k = 0; k < 10 && d.DigitAt(i) != code[i] - '0'; k++) d.Turn(i, null);
                    Result(d.IsSolved, $"{name}: {d.name} opened with {code} (round {round})");
                    dials.Remove(d);
                    any = true;
                }
                if (!any) break;
                yield return new WaitForSeconds(1.5f); // doors swing, the NavMesh updates
            }
            foreach (PuzzlePanel p in panels) Info($"{name}: {p.name} not reachable from the start with the other story locks still shut");
            foreach (DialLock d in dials) Info($"{name}: {d.name} not reachable from the start with the other story locks still shut");
        }

        internal static bool Reach(Vector3 start, Transform panel)
        {
            if (!NavMesh.SamplePosition(start, out NavMeshHit from, 2f, NavMesh.AllAreas)) return false;
            if (!NavMesh.SamplePosition(panel.position - panel.forward * 0.8f, out NavMeshHit to, 0.8f, NavMesh.AllAreas)) return false;
            var path = new NavMeshPath();
            return NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
        }

        internal static IEnumerator Play(PuzzlePanel panel)
        {
            if (panel is SequencePanel seq)
            {
                foreach (int i in Get<int[]>(seq, "order")) { seq.Press(i, null); yield return null; }
            }
            else if (panel is MemoryPanel mem)
            {
                mem.Press(-1, null);
                for (int round = 0; round < 6 && !mem.IsSolved; round++)
                {
                    float limit = Time.time + 12f;
                    while (Get<bool>(mem, "showing") && Time.time < limit) yield return null;
                    foreach (int pad in Get<int[]>(mem, "pattern").ToArray()) { mem.Press(pad, null); yield return null; }
                }
            }
            else if (panel is RouterPanel router)
            {
                foreach ((int tile, int open) in Route(router))
                    for (int k = 0; k < 4 && !router.IsSolved && Opening(router, tile) != open; k++) { router.Press(tile, null); yield return null; }
            }
            else if (panel is TunerPanel tuner)
            {
                int target = Get<int>(tuner, "target");
                for (int guard = 0; guard < 60 && Get<int>(tuner, "now") != target; guard++)
                {
                    int off = target - Get<int>(tuner, "now");
                    tuner.Press(off >= 10 ? 3 : off > 0 ? 2 : off <= -10 ? 0 : 1, null);
                    yield return null;
                }
                tuner.Press(4, null);
            }
            else if (panel is GaugePanel gauge)
            {
                foreach (int lever in Levers(gauge)) { gauge.Press(lever, null); yield return null; }
            }
            else if (panel is LampsPanel lamps)
            {
                int width = Get<int>(lamps, "width");
                bool[] now = Get<bool[]>(lamps, "lit");
                for (int set = 0; set < 1 << now.Length; set++)
                {
                    var cells = (bool[])now.Clone();
                    for (int i = 0; i < cells.Length; i++) if ((set >> i & 1) == 1) LampsPanel.Turn(cells, width, i);
                    if (!cells.All(c => c)) continue;
                    for (int i = 0; i < cells.Length; i++) if ((set >> i & 1) == 1) { lamps.Press(i, null); yield return null; }
                    break;
                }
            }
            else if (panel is ChartPanel board)
            {
                var who = Object.FindAnyObjectByType<PlayerInteractor>();
                foreach (var chart in Get<Items.ItemData[]>(board, "charts")) who.Inventory.Add(chart);
                int[] answer = Get<int[]>(board, "answer");
                for (int bed = 0; bed < answer.Length; bed++)
                    for (int k = 0; k < 5 && !board.IsSolved && Get<int[]>(board, "hung")[bed] != answer[bed]; k++) { board.Press(bed, who); yield return null; }
            }
        }

        /// <summary>The shortest run of levers that brings every needle into its band without going off the scale.</summary>
        private static List<int> Levers(GaugePanel p)
        {
            int[] effects = Get<int[]>(p, "effects"), low = Get<int[]>(p, "low"), high = Get<int[]>(p, "high");
            int gauges = low.Length, scale = Get<int>(p, "scale");
            var open = new Queue<(int[] at, List<int> way)>();
            var seen = new HashSet<string>();
            open.Enqueue(((int[])Get<int[]>(p, "now").Clone(), new List<int>()));
            while (open.Count > 0)
            {
                (int[] at, List<int> way) = open.Dequeue();
                if (Enumerable.Range(0, gauges).All(g => at[g] >= low[g] && at[g] <= high[g])) return way;
                for (int l = 0; l < effects.Length / gauges; l++)
                {
                    int[] next = at.Select((v, g) => v + effects[l * gauges + g]).ToArray();
                    if (next.Any(v => v < 0 || v > scale) || !seen.Add(string.Join(",", next))) continue;
                    open.Enqueue((next, new List<int>(way) { l }));
                }
            }
            return new List<int>();
        }

        private static int Opening(RouterPanel r, int tile)
        {
            int s = Get<int[]>(r, "shapes")[tile], t = Get<int[]>(r, "turns")[tile];
            return ((s << t) | (s >> (4 - t))) & 15;
        }

        /// <summary>Finds a route by search: for each tile on it, which sides must be open (up 1, right 2, down 4, left 8).</summary>
        private static List<(int, int)> Route(RouterPanel r)
        {
            string[] rows = Get<string>(r, "layout").Split('/');
            int w = rows[0].Length, h = rows.Length, outlet = Get<int>(r, "outletRow");
            var route = new List<(int, int)>();
            bool Walk(int x, int y, int from)
            {
                if (x < 0 || y < 0 || x >= w || y >= h || rows[y][x] == '.' || route.Any(s => s.Item1 == y * w + x)) return false;
                foreach (int exit in new[] { 1, 2, 4, 8 })
                {
                    if (exit == from) continue;
                    bool straight = (exit | from) == 5 || (exit | from) == 10;
                    if (straight != (rows[y][x] == 'I')) continue;
                    route.Add((y * w + x, exit | from));
                    if (x == w - 1 && y == outlet && exit == 2) return true;
                    if (exit == 1 ? Walk(x, y - 1, 4) : exit == 2 ? Walk(x + 1, y, 8) : exit == 4 ? Walk(x, y + 1, 1) : Walk(x - 1, y, 2)) return true;
                    route.RemoveAt(route.Count - 1);
                }
                return false;
            }
            Walk(0, Get<int>(r, "inletRow"), 8);
            return route;
        }

        /// <summary>Every monster, idle and hunting: its lowest bone has to stay close to the floor.</summary>
        internal static IEnumerator OnTheFloor(int half, System.Func<string, IEnumerator> shot, PlayerMotor motor, System.Action<PlayerMotor, Vector3, Vector3> teleport)
        {
            // Sorted, and split in two halves that can run side by side.
            int index = 0;
            foreach (EnemyBrain brain in Object.FindObjectsByType<EnemyBrain>(FindObjectsInactive.Include)
                         .OrderBy(b => b.name).ThenBy(b => b.transform.position.x).ThenBy(b => b.transform.position.z))
            {
                if (index++ % 2 != half) continue;
                if (!brain.gameObject.activeInHierarchy) brain.gameObject.SetActive(true);
                if (!brain.isActiveAndEnabled || brain.IsDead)
                {
                    Transform off = brain.transform;
                    while (off != null && off.gameObject.activeSelf) off = off.parent;
                    Info($"Floor: {brain.name} skipped (dead {brain.IsDead}, enabled {brain.enabled}, switched off: {(off == null ? "nothing" : off.name)}), player {motor.transform.position:0}, health {motor.GetComponent<Health>().Current:0}");
                    continue;
                }
                Vector3 at = brain.transform.position;
                teleport(motor, at + brain.transform.forward * 5f, at + Vector3.up);
                var anim = brain.GetComponentInChildren<Animator>();
                var skin = brain.GetComponentInChildren<SkinnedMeshRenderer>();
                if (anim == null || skin == null) continue;
                float worst = -1f, lowestGap = 9f, sum = 0f; int n = 0; string worstAt = "", lowAt = "";
                for (float t = 0f; t < 3f; t += Time.deltaTime)
                {
                    yield return new WaitForEndOfFrame();
                    if (brain == null || brain.IsDead) break; // a ragdoll lies as it fell
                    float low = float.MaxValue; Transform lowBone = null;
                    foreach (Transform b in skin.bones) if (b != null && !b.name.EndsWith("_End") && !b.name.EndsWith("4") && b.position.y < low) // tips carry no skin
                        { low = b.position.y; lowBone = b; }
                    float floor = Physics.Raycast(brain.transform.position + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 3f, 1, QueryTriggerInteraction.Ignore) ? hit.point.y : at.y;
                    float gap = low - floor; if (t < 0.5f) continue; // let it settle
                    sum += gap; n++; if (gap < lowestGap) { lowestGap = gap; AnimatorStateInfo s0 = anim.GetCurrentAnimatorStateInfo(0); lowAt = $"{lowBone.name}, t {t:0.0}, time {s0.normalizedTime:0.00}, attack {s0.IsName("Attack")}, blending {anim.IsInTransition(0)}, seen {skin.isVisible}"; }
                    if (gap <= worst) continue;
                    worst = gap;
                    AnimatorStateInfo st = anim.GetCurrentAnimatorStateInfo(0);
                    worstAt = $"root {brain.transform.position.y - floor:0.00}, model {anim.transform.localPosition.y:0.00}, time {st.normalizedTime:0.00} (anim {anim.isActiveAndEnabled} x{anim.speed:0.0}, body {brain.GetComponentInChildren<EnemyBodyBase>().isActiveAndEnabled}, up {anim.transform.up.y:0.00}), speed {anim.GetFloat("Speed"):0.0}, attack {st.IsName("Attack")}, scale {brain.transform.lossyScale.y:0.00}";
                }
                if (n == 0) { Info($"Floor: a monster died before it could be measured, at {at:0.0}"); continue; }
                Debug.Log($"[AutoTest] {(n > 0 && worst < 0.3f && lowestGap > -0.2f ? "PASS" : "FAIL")} Floor {brain.name} at {at:0.0}: average gap {sum / Mathf.Max(n, 1):0.00} m, lowest {lowestGap:0.00} [{lowAt}], highest {worst:0.00} m ({worstAt})");
                if (n == 0 || worst >= 0.3f || lowestGap <= -0.2f) yield return shot("floor_" + brain.name);
            }
        }

        /// <summary>Empty shells leave every gun and come to rest; crates, lockers and walls sound different.</summary>
        internal static IEnumerator Combat(PlayerMotor motor, WeaponController wc, System.Func<string, IEnumerator> shot)
        {
            var look = motor.GetComponentInChildren<PlayerLook>();
            for (int i = 0; i < wc.Weapons.Count; i++)
            {
                Weapon w = wc.Weapons[i];
                if (!w.IsUnlocked) wc.Unlock(w.Data, false);
                if (!w.Data.UsesAmmo) continue;
                wc.Ammo.Add(w.Data.ammoType, 50);
                foreach (Casing old in Object.FindObjectsByType<Casing>()) old.GetComponent<Pooling.PooledEffect>().ReturnToPool();
                wc.TryEquip(i);
                yield return new WaitForSeconds(1.2f);
                int fired = Mathf.Min(3, w.LoadedAmmo);
                for (int n = 0; n < fired; n++)
                {
                    w.TryFire(true);
                    if (n == 0) { yield return new WaitForSeconds(0.07f); yield return shot("shell_" + w.Data.displayName + "_shot"); }
                    yield return new WaitForSeconds(Mathf.Max(w.Data.TimeBetweenShots, 0.4f));
                }
                if (!w.IsReloading) w.TryReload();
                yield return new WaitForSeconds(w.Data.reloadTime * 0.24f + 0.1f);
                yield return shot("shell_" + w.Data.displayName + "_reload");
                yield return new WaitForSeconds(2.5f);
                Casing[] shells = Object.FindObjectsByType<Casing>();
                int still = shells.Count(c => c.Resting);
                float lowest = shells.Length > 0 ? shells.Min(c => c.transform.position.y) : -9f;
                Result(shells.Length == fired && still == fired && lowest > -0.05f, $"Shells {w.Data.displayName}: fired {fired}, on the floor {still}/{shells.Length}, lowest {lowest:0.000} m");
                look.SetView(60f, 55f);
                yield return null;
                yield return shot("shell_" + w.Data.displayName + "_floor");
                look.SetView(0f, 0f);
            }

            foreach (Weapon w in wc.Weapons)
            {
                if (w.Data.UsesAmmo) continue;
                var clips = new HashSet<AudioClip>();
                foreach (Surfaces.SurfaceType s in System.Enum.GetValues(typeof(Surfaces.SurfaceType))) clips.Add(w.Data.MeleeClip(s));
                clips.Add(w.Data.meleeHitFleshClip);
                Result(clips.Count == 5 && !clips.Contains(null), $"Hits {w.Data.displayName}: {clips.Count} different sounds");
            }
            var found = new Dictionary<Surfaces.SurfaceType, int>();
            foreach (Collider c in Object.FindObjectsByType<Collider>(FindObjectsInactive.Include))
            {
                if (c.isTrigger) continue;
                Surfaces.SurfaceType s = wc.SurfaceOf(c);
                found[s] = found.TryGetValue(s, out int n) ? n + 1 : 1;
            }
            Result(found.ContainsKey(Surfaces.SurfaceType.Wood) && found.ContainsKey(Surfaces.SurfaceType.Metal), "Surfaces: " + string.Join(", ", found.Select(f => f.Key + " " + f.Value)));
        }

        /// <summary>
        /// Three monsters at the player's throat for a while, in the open and in a corner. Nobody may be pushed
        /// through a floor or wall. With solid limbs it repeats the old behaviour, for comparison.
        /// </summary>
        internal static IEnumerator Crowd(PlayerMotor motor, bool solidLimbs, System.Action<PlayerMotor, Vector3, Vector3> teleport)
        {
            if (solidLimbs) Physics.IgnoreLayerCollision(LayerMask.NameToLayer("Player"), LayerMask.NameToLayer("Enemy"), false);
            EnemyBrain[] crowd = new[] { "Crawler", "Stalker", "Crawler" }
                .SelectMany((type, i) => Object.FindObjectsByType<EnemyBrain>(FindObjectsInactive.Include)
                    .Where(b => !b.IsDead && b.name.StartsWith(type) && b.transform.position.x < 30f)
                    .OrderBy(b => b.transform.position.sqrMagnitude).Skip(i / 2).Take(1)).ToArray();
            float lowest = 9f, farthest = 0f; int lost = 0;
            var spots = new[] { new Vector3(0f, 0.05f, 4f), new Vector3(0.9f, 0.05f, 2f), new Vector3(-0.9f, 0.05f, 6f) };
            foreach (Vector3 spot in spots)
            {
                teleport(motor, spot, spot + new Vector3(0f, 1.5f, 5f));
                foreach (EnemyBrain b in crowd)
                {
                    if (!b.gameObject.activeInHierarchy) { b.gameObject.SetActive(true); yield return null; }
                    if (!b.isActiveAndEnabled || b.IsDead) continue;
                    b.Agent.Warp(spot + new Vector3(Random.Range(-0.5f, 0.5f), 0f, Random.Range(0.6f, 1.2f)));
                }
                bool under = false;
                for (float t = 0f; t < 12f; t += Time.deltaTime)
                {
                    foreach (EnemyBrain b in crowd)
                    {
                        if (!b.isActiveAndEnabled || b.IsDead || b.CurrentState is ChaseState || b.CurrentState is AttackState) continue;
                        b.LastKnownPlayerPosition = motor.transform.position;
                        b.ChangeState(b.Chase);
                    }
                    Vector3 p = motor.transform.position;
                    lowest = Mathf.Min(lowest, p.y);
                    if (p.y < -0.5f) under = true;
                    farthest = Mathf.Max(farthest, new Vector2(p.x - spot.x, p.z - spot.z).magnitude);
                    if (under) break;
                    yield return null;
                }
                if (under) lost++;
            }
            string text = $"Crowd ({crowd.Length} monsters, {(solidLimbs ? "solid limbs" : "soft push")}): pushed through the floor {lost} of {spots.Length} times, lowest {lowest:0.00} m, moved {farthest:0.0} m";
            if (solidLimbs) Info(text); else Result(lost == 0 && lowest > -0.1f && crowd.Length == 3, text);
        }
    }
}
