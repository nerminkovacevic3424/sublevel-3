using System.Collections.Generic;
using System.Linq;
using HorrorGame.AI;
using HorrorGame.Core;
using HorrorGame.Events;
using HorrorGame.Interaction;
using UnityEditor;
using UnityEngine;
using K = HorrorGame.EditorTools.Phase11LevelBuilder;
using P6 = HorrorGame.EditorTools.Phase6GameLoopBuilder;
using Kit = HorrorGame.EditorTools.Phase25Kit;
using Old = HorrorGame.EditorTools.Phase21Scares;

namespace HorrorGame.EditorTools
{
    /// <summary>Phase 25: frights in the new levels and a few more in the old ones, the Warden's two visits, and the dead of the mine.</summary>
    internal static class Phase25Scares
    {
        private static Transform root;

        internal static (int scares, int bodies) Place()
        {
            foreach (string n in new[] { "Phase25_Scares", "Phase25_Dead" }) { GameObject old = GameObject.Find(n); if (old != null) Object.DestroyImmediate(old); }
            root = new GameObject("Phase25_Scares").transform;
            Old.root = root;
            int scares = Scares();
            Visits();
            int bodies = Dead();
            return (scares, bodies);
        }

        private static readonly Vector3 Door2 = new Vector3(2f, 2.4f, 2f);

        /// <summary>Something that moves by itself: a chair, a cart, a figure, a body.</summary>
        private static ScareMover Move(string name, GameObject what, Vector3 from, Vector3 to, float yaw, float seconds, string start, string end = null, bool falls = false, bool slows = false, bool before = false, bool stays = false,
            float walk = 0f, Vector3? fromEuler = null, Vector3? toEuler = null)
        {
            what.name = name + "_Thing";
            foreach (Transform t in what.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = false;
            var part = new GameObject(name + "_Part").AddComponent<ScareMover>();
            part.transform.position = from;
            var source = Kit.Speaker(new GameObject("Sound"), 26f);
            source.transform.SetParent(part.transform, false);
            P6.Set(part, ("mover", what.transform), ("from", from), ("to", to), ("fromEuler", fromEuler ?? new Vector3(0f, yaw, 0f)), ("toEuler", toEuler ?? new Vector3(0f, yaw, 0f)), ("seconds", seconds), ("falls", falls),
                ("slowsDown", slows), ("visibleBefore", before), ("staysAfter", stays), ("animatorSpeed", walk), ("source", source), ("startClip", HorrorSounds.Clip(start)), ("endClip", end != null ? HorrorSounds.Clip(end) : null));
            what.transform.SetPositionAndRotation(from, Quaternion.Euler(fromEuler ?? new Vector3(0f, yaw, 0f)));
            what.transform.SetParent(root, true);
            if (!before) what.SetActive(false);
            return part;
        }

        private static GameObject Thing(string model, float scale = 1f)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(ArtImporter.Prefab("F_" + model), root);
            go.transform.localScale = Vector3.one * scale;
            foreach (Collider c in go.GetComponentsInChildren<Collider>()) c.enabled = false;
            return go;
        }

        private static GameObject Shape(string name, string monster) { GameObject f = Old.Figure(name, monster); return f; }

        private static int Scares()
        {
            var ears = Old.Source("Ears", 0f);
            var blink = root.gameObject.AddComponent<BlinkApproach>();
            P6.Set(blink, ("figure", Shape("Figure_Blink", "Stalker")), ("source", ears));
            P6.SetArray(blink, "lightClips", new Object[] { SoundBuilder.Load("Scares/Bang"), HorrorSounds.Clip("Knocks_2") });
            P6.SetArray(blink, "screams", HorrorSounds.Clips("Shriek"));
            var behind = root.gameObject.AddComponent<BehindYou>();
            P6.Set(behind, ("figure", Shape("Figure_Behind", "Warden")), ("breathSource", Old.Source("Breath", 1f)), ("screamSource", ears));
            P6.SetArray(behind, "breaths", HorrorSounds.Clips("BreathBehind"));
            P6.SetArray(behind, "screams", HorrorSounds.Clips("Shriek"));

            // ---- the Ward
            Vector3 W(float x, float y, float z) => new Vector3(Phase25Ward.OX + x, y, z);
            Old.Scare("Scare_Wheelchair", W(-4f, 1.2f, 16f), Door2, 25f, 0.1f, Move("Wheelchair", Thing("Wheelchair"), W(-8.6f, 0f, 19.6f), W(-4.6f, 0f, 19f), 100f, 3.4f, "Wheels_1", null, false, true, true, true));
            Old.Scare("Scare_HallRunner", W(0f, 1.2f, 18.6f), new Vector3(3.8f, 2.4f, 1.4f), 30f, 0.2f, Move("HallRunner", Shape("Runner", "Infected"), W(-2.4f, 0f, 29f), W(2.6f, 0f, 29f), 90f, 1.05f, "RunBy_1", null, false, false, false, false, 4.4f));
            Old.Scare("Scare_LaundryDrop", W(-7f, 1.2f, 6.6f), new Vector3(4f, 2.4f, 2.4f), 45f, 0.6f, Move("LaundryDrop", Thing("DeadFallen"), W(-7.4f, 3.1f, 9.4f), W(-7.4f, 0f, 9.4f), 20f, 0.42f, "Rattle_1", "BodyFall_1", true, false, false, true, 0f, new Vector3(-70f, 20f, 0f), new Vector3(0f, 20f, 0f)));
            Old.Scare("Scare_ShowerLocker", W(-14.6f, 1.2f, 17f), new Vector3(3.4f, 2.4f, 3.4f), 24f, 0.35f, Old.Rattle(Nearest(W(-12.4f, 0f, 17f))));
            Old.Scare("Scare_TreatmentBody", W(9.2f, 1.2f, 30.4f), new Vector3(3f, 2.4f, 3f), 45f, 0.7f, Old.Body(Nearest(W(11.5f, 0f, 31f)), ears));
            Old.Scare("Scare_TheatreBehind", W(17f, 1.2f, 26.2f), new Vector3(5f, 2.4f, 1.6f), 10f, 0f, behind);
            Old.Scare("Scare_Chair", W(17f, 1.2f, 20.6f), new Vector3(8f, 2.4f, 2f), 22f, 0.1f, Move("Chair", Thing("ChairSchool"), W(16.4f, 0f, 25.4f), W(18.2f, 0f, 24.2f), 170f, 0.7f, "Scrape_1", null, false, true, true, true));
            Old.Scare("Scare_SurgerySheet", W(4.6f, 1.2f, 40.4f), new Vector3(4f, 2.4f, 3f), 40f, 0.5f, Jump("F_CoveredBody", W(5.6f, 0f, 42.9f), new Vector3(0f, 0.22f, 0f)), HorrorSounds.Clip("Knocks_1"));
            GameObject screen = new GameObject("TvScreen");
            screen.transform.SetParent(root, false);
            screen.transform.position = W(10.6f, 1.1f, 16.2f);
            K.Lamp("TvLight", screen.transform, screen.transform.position, new Color(0.65f, 0.8f, 1f), 5f, 8f, false, true, false);
            screen.SetActive(false);
            ScareEvent tv = Old.Scare("Scare_Television", W(5.4f, 1.2f, 18.6f), new Vector3(4f, 2.4f, 2.4f), 26f, 0.1f, null, HorrorSounds.Clip("Radio_Wrong"));
            P6.Set(tv, ("showTime", 5f), ("worldClipPoint", screen.transform));
            P6.SetArray(tv, "showObjects", new Object[] { screen });

            // ---- the drift
            Vector3 D(float x, float y, float z) => new Vector3(Phase25Drift.OX + x, y, z);
            Old.Scare("Scare_DeadSoldier", D(-1.2f, 1.2f, 23.6f), new Vector3(2.4f, 2.4f, 1.6f), 40f, 0.6f, Jump("F_SoldierSitting", D(-2.55f, 0f, 26.4f), new Vector3(0.25f, 0.06f, 0f)), HorrorSounds.Clip("Shriek_2"));
            Old.Scare("Scare_DriftRunner", D(0f, 1.2f, 20.4f), new Vector3(2.6f, 2.4f, 1.4f), 34f, 0.25f, Move("DriftRunner", Shape("Runner2", "Crawler"), D(-2.6f, 0f, 13.5f), D(2.4f, 0f, 13.7f), 90f, 1.1f, "RunBy_1", null, false, false, false, false, 4.4f));
            Old.Scare("Scare_Cart", D(3.2f, 1.2f, 17.5f), new Vector3(1.6f, 2.4f, 2.4f), 28f, 0.2f, Move("Cart", Thing("MineCart", 0.8f), D(11.2f, 0f, 17.5f), D(6.6f, 0f, 17.5f), 90f, 3.2f, "Wheels_1", "Knocks_2", false, true, true, true));
            Old.Scare("Scare_DrillDrop", D(16.4f, 1.2f, 16.4f), new Vector3(3f, 2.4f, 3f), 45f, 0.7f, Move("DrillDrop", Thing("SoldierFallen"), D(17.6f, 3.2f, 18.4f), D(17.6f, 0f, 18.4f), 110f, 0.45f, "Rattle_2", "BodyFall_1", true, false, false, true, 0f, new Vector3(-75f, 110f, 0f), new Vector3(0f, 110f, 0f)));
            Old.Scare("Scare_CampBlink", D(-15f, 1.2f, 12f), new Vector3(1.8f, 2.4f, 6f), 22f, 0.2f, blink);
            Old.Scare("Scare_TunnelBehind", D(16.5f, 1.2f, 8f), new Vector3(2.4f, 2.4f, 1.6f), 10f, 0f, behind);

            // ---- and the mine as it was
            Old.Scare("Scare_ForestCrossing", new Vector3(Phase22Forest.OX - 3f, 1.2f, 24f), new Vector3(9f, 3f, 2f), 24f, 0.1f, Move("Crossing", Shape("Crossing", "Stalker"), new Vector3(Phase22Forest.OX - 3f, 0f, 36f), new Vector3(Phase22Forest.OX + 5f, 0f, 37.5f), 80f, 2f, "Sting_1", null, false, false, false, false, 4f));
            Old.Scare("Scare_L1Runner", new Vector3(0f, 1.2f, 13.6f), new Vector3(2.8f, 2.4f, 1.2f), 28f, 0.2f, Move("L1Runner", Shape("Runner3", "Infected"), new Vector3(-1.1f, 0f, 21f), new Vector3(1.3f, 0f, 21f), 90f, 0.6f, "RunBy_1", null, false, false, false, false, 4.4f));
            Old.Scare("Scare_PumpDrop", new Vector3(120f, 1.2f, 17.6f), new Vector3(6f, 2.4f, 2f), 42f, 0.6f, Move("PumpDrop", Thing("DeadFallen"), new Vector3(121.6f, 4.6f, 20.4f), new Vector3(121.6f, 0f, 20.4f), 60f, 0.55f, "Rattle_3", "BodyFall_1", true, false, false, true, 0f, new Vector3(-80f, 60f, 0f), new Vector3(0f, 60f, 0f)));
            Old.Scare("Scare_CoreDrop", new Vector3(186f, 1.2f, 13f), new Vector3(2.4f, 2.4f, 4f), 42f, 0.6f, Move("CoreDrop", Thing("SoldierFallen"), new Vector3(188.2f, 4.6f, 15.2f), new Vector3(188.2f, 0f, 15.2f), 200f, 0.55f, "Rattle_1", "BodyFall_1", true, false, false, true, 0f, new Vector3(-80f, 200f, 0f), new Vector3(0f, 200f, 0f)));
            return root.GetComponentsInChildren<ScareEvent>().Length;
        }

        private static Vector3 Nearest(Vector3 near)
        {
            HidingSpot spot = Object.FindObjectsByType<HidingSpot>().Where(h => h.name.Contains("Locker")).OrderBy(h => (h.transform.position - near).sqrMagnitude).First();
            if ((spot.transform.position - near).magnitude > 6f) Debug.LogWarning("[Phase 25] The nearest locker is far from " + near);
            return spot.transform.position;
        }

        private static Jerk Jump(string model, Vector3 near, Vector3 offset)
        {
            Transform t = Object.FindObjectsByType<Transform>().Where(x => x.name == model).OrderBy(x => (x.position - near).sqrMagnitude).FirstOrDefault();
            if (t == null || (t.position - near).magnitude > 2f) { Debug.LogError($"[Phase 25] No {model} near {near}"); return null; }
            foreach (Transform c in t.GetComponentsInChildren<Transform>()) c.gameObject.isStatic = false;
            var part = new GameObject("Jump").AddComponent<Jerk>();
            P6.Set(part, ("target", t), ("offset", offset));
            return part;
        }

        // ============================================================================ the Warden, further down

        private static void Visits()
        {
            ObjectiveData O(string name) => AssetDatabase.LoadAssetAtPath<ObjectiveData>($"Assets/_Project/Settings/Objectives/{name}.asset");
            Visit("Visit_Pumps", new Vector3(120f, 1.2f, 6f), new Vector3(16f, 2.6f, 3f), new Vector3(120f, 0f, 27f), 180f, O("Obj_9_Drain"), O("Obj_11_Lift3"),
                new[] { new Vector3(120f, 0f, 24f), new Vector3(120f, 0f, 17f), new Vector3(114f, 0f, 13f), new Vector3(126f, 0f, 16f), new Vector3(120f, 0f, 28f) });
            // Not below the drift: there he lets the player go (phase 28).
        }

        private static void Visit(string name, Vector3 centre, Vector3 size, Vector3 appear, float yaw, ObjectiveData after, ObjectiveData before, Vector3[] round)
        {
            GameObject go = Kit.Trigger(name, root, centre, size);
            if (after == null || before == null) Debug.LogError("[Phase 25] An objective is missing for " + name);
            var him = K.Monster("Warden", root, appear, yaw, true).GetComponent<EnemyBrain>();
            him.name = "Warden_" + name;
            P6.SetArray(him, "patrolPoints", round.Select((p, i) => (Object)K.Node($"{name}_{i}", root, p)).ToArray());
            him.gameObject.SetActive(false);
            Transform at = K.Node(name + "_At", root, appear);
            at.rotation = Quaternion.Euler(0f, yaw, 0f);
            P6.Set(go.AddComponent<HunterVisit>(), ("hunter", him), ("appearAt", at), ("after", after), ("before", before), ("source", Kit.Speaker(new GameObject("Bell") { transform = { parent = root } }, 90f, 0.2f)), ("arrives", HorrorSounds.Clip("Warden_Alert_1")));
        }

        // ============================================================================ the dead

        /// <summary>Where the night shift, the police and the soldiers were caught. Always against a wall, never in a way through.</summary>
        private static readonly (float x, float z, string who)[] Spots =
        {
            // Sublevel 3
            (-6f, 4f, "Dead"), (-3f, 10f, "Dead"), (-15.8f, 6f, "Dead"), (6f, 10f, "Officer"), (14f, 14f, "Dead"), (0f, 24f, "Officer"), (-5.5f, 20f, "Dead"), (9f, 16f, "Dead"), (0f, 6f, "Dead"),
            // Sublevel 4
            (60f, 12f, "Dead"), (60f, 28f, "Dead"), (55f, 26f, "Dead"), (66f, 28f, "Officer"), (55f, 10f, "Dead"), (45f, 28f, "Dead"), (45f, 12f, "Dead"), (74f, 20f, "Dead"), (60f, -2f, "Officer"), (76f, 28f, "Dead"),
            // Sublevel 5
            (114f, 18f, "Dead"), (126f, 8f, "Soldier"), (120f, 26f, "Dead"), (108f, 6f, "Dead"), (105f, 24f, "Dead"), (134f, 28f, "Soldier"), (138f, 14f, "Dead"), (112f, 8f, "Dead"), (127f, 20f, "Dead"), (104f, 14f, "Dead"),
            // Sublevel 6
            (174f, 20f, "Soldier"), (186f, 8f, "Soldier"), (164f, 10f, "Dead"), (197f, 16f, "Dead"), (180f, 2f, "Soldier"), (166f, 0f, "Dead"), (192f, 2f, "Soldier"), (180f, 26f, "Dead"), (172f, 28f, "Dead"), (190f, 26f, "Soldier"),
            // the Ward, the drift
            (240f, 6f, "Dead"), (233f, 27f, "Dead"), (245f, 27f, "Dead"), (254f, 16f, "Dead"), (243f, -7f, "Officer"), (285f, 18f, "Dead"), (297f, 2f, "Dead"), (318f, 11f, "Dead"),
        };

        private static int Dead()
        {
            Transform dead = new GameObject("Phase25_Dead").transform;
            Physics.SyncTransforms();
            string[] poses = { "Sitting", "Lying", "Sitting", "Fallen" };
            var taken = Object.FindObjectsByType<Transform>().Where(t => t.name.StartsWith("F_Dead") || t.name.StartsWith("F_Officer") || t.name.StartsWith("F_Soldier") || t.name.StartsWith("Body_") || t.name.StartsWith("Pickup_")).Select(t => t.position).ToList();
            // Never where a way for a monster or a lift ride begins.
            foreach (EnemyBrain b in Object.FindObjectsByType<EnemyBrain>(FindObjectsInactive.Include)) taken.Add(b.transform.position);
            int n = 0;
            for (int i = 0; i < Spots.Length; i++)
            {
                (float x, float z, string who) = Spots[i];
                bool ok = false;
                foreach (Vector2 shift in new[] { Vector2.zero, new Vector2(2.5f, 0f), new Vector2(-2.5f, 0f), new Vector2(0f, 2.5f), new Vector2(0f, -2.5f), new Vector2(4f, 4f), new Vector2(-4f, -4f) })
                {
                    if (!Phase22Builder.ByTheWall(new Vector3(x + shift.x, 0f, z + shift.y), 4f, out Vector3 at, out float yaw)) continue;
                    if (taken.Any(t => (t - at).sqrMagnitude < 2.2f * 2.2f) || Mathf.Abs(at.y) > 0.1f || NearDoor(at)) continue;
                    string pose = poses[i % poses.Length];
                    Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
                    // Those who lie, lie along the wall.
                    Vector3 place = pose == "Sitting" ? at + turn * Vector3.forward * 0.02f : at + turn * new Vector3(0f, 0f, 0.2f);
                    Transform body = Kit.PutWorld(dead, who + pose, place, pose == "Sitting" ? yaw : yaw + 90f);
                    if (pose != "Sitting")
                    {
                        // In the middle of the free place, whichever way the model was made.
                        Bounds b = body.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((p, q) => { p.Encapsulate(q); return p; });
                        Vector3 want = at + turn * new Vector3(0f, 0f, 0.55f), d = want - b.center;
                        body.position += new Vector3(d.x, 0f, d.z);
                    }
                    body.name = $"Dead_{i:00}";
                    Kit.Blood(dead, at + turn * Vector3.forward * 0.75f, 1.7f + 0.25f * (i % 4));
                    taken.Add(at);
                    ok = true;
                    n++;
                    break;
                }
                if (!ok) Debug.Log($"[Phase 25] No room for a body near {x}, {z}");
            }
            return n;
        }

        private static bool NearDoor(Vector3 at) => Physics.OverlapSphere(at + Vector3.up, 1.5f, ~0, QueryTriggerInteraction.Ignore).Any(c => c.GetComponentInParent<Door>() != null);
    }
}
