using System.Collections.Generic;
using System.Linq;
using HorrorGame.Events;
using HorrorGame.Interaction;
using UnityEditor;
using UnityEngine;
using K = HorrorGame.EditorTools.Phase11LevelBuilder;
using P6 = HorrorGame.EditorTools.Phase6GameLoopBuilder;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// Phase 21: the scares. New ones in every level, different sounds for the old ones, and the
    /// director that plays small ones at moments nobody planned.
    /// </summary>
    internal static class Phase21Scares
    {
        internal static Transform root;

        internal static int Place()
        {
            GameObject old = GameObject.Find("Phase21_Scares");
            if (old != null) Object.DestroyImmediate(old);
            root = new GameObject("Phase21_Scares").transform;
            Upgrade();

            // Two figures, shared by all scares that need one.
            GameObject stalker = Figure("Figure_Stalker", "Stalker");
            Object[] lamps = { SoundBuilder.Load("Scares/Bang"), HorrorSounds.Clip("Knocks_2") };
            Object[] shrieks = HorrorSounds.Clips("Shriek");
            AudioSource ears = Source("Ears", 0f), world = Source("World", 1f);

            var blink = root.gameObject.AddComponent<BlinkApproach>();
            P6.Set(blink, ("figure", stalker), ("source", ears));
            P6.SetArray(blink, "lightClips", lamps);
            P6.SetArray(blink, "screams", shrieks);

            GameObject second = Figure("Figure_Behind", "Stalker");
            var behind = root.gameObject.AddComponent<BehindYou>();
            P6.Set(behind, ("figure", second), ("breathSource", Source("Breath", 1f)), ("screamSource", ears));
            P6.SetArray(behind, "breaths", HorrorSounds.Clips("BreathBehind"));
            P6.SetArray(behind, "screams", shrieks);

            // ---- Level 1
            Scare("Scare_LockerRattle", new Vector3(-10.2f, 1.2f, 9.4f), new Vector3(1.8f, 2.4f, 3.4f), 22f, 0.35f, Rattle(new Vector3(-11.6f, 0f, 10.2f)));
            Scare("Scare_LockerBody", new Vector3(15.6f, 1.2f, 11.8f), new Vector3(2.4f, 2.4f, 2.4f), 45f, 0.7f, Body(new Vector3(17.7f, 0f, 11.8f), world));
            // ---- Level 2
            Scare("Scare_HallBlink", new Vector3(60f, 1.2f, 21f), new Vector3(2.8f, 2.4f, 1.4f), 20f, 0.2f, blink);
            Transform tank = Corpse(new Vector3(54f, 0f, 29f), out Vector3 way);
            if (tank != null) Scare("Scare_Tank", tank.position + way * 1.3f + Vector3.up * 0.7f, new Vector3(1.8f, 2.4f, 1.8f), 40f, 0.5f, Lunge(tank, way), HorrorSounds.Clip("Knocks_1"), K.Node("Scare_TankLook", root, tank.position + Vector3.up * 1f));
            // ---- Level 3
            Scare("Scare_TurbineBehind", new Vector3(132.2f, 1.2f, 27.2f), new Vector3(2.4f, 2.4f, 2.4f), 8f, 0f, behind);
            Scare("Scare_ControlLocker", new Vector3(109.3f, 1.2f, 13.9f), new Vector3(1.4f, 2.4f, 2.4f), 22f, 0.35f, Rattle(new Vector3(110.6f, 0f, 14f)));
            // ---- Level 4
            Scare("Scare_ServerBehind", new Vector3(188f, 1.2f, 25.6f), new Vector3(2.4f, 2.4f, 3f), 8f, 0f, behind);
            Scare("Scare_SouthBlink", new Vector3(180f, 1.2f, 0.4f), new Vector3(4f, 2.4f, 1.2f), 20f, 0.2f, blink);
            GameObject covered = Object.FindObjectsByType<Transform>().FirstOrDefault(t => t.name == "F_CoveredBody" && Mathf.Abs(t.position.x - 45.8f) < 1.5f)?.gameObject;
            if (covered != null)
            {
                // The sheet was over somebody. The lamp fails for one second.
                var empty = (GameObject)PrefabUtility.InstantiatePrefab(ArtImporter.Prefab("F_Gurney"), root);
                empty.transform.SetPositionAndRotation(covered.transform.position, covered.transform.rotation);
                empty.SetActive(false);
                ScareEvent gone = Scare("Scare_BodyGone", covered.transform.position + new Vector3(0f, 1.2f, 0f), new Vector3(4.4f, 2.4f, 4.4f), 30f, 0.3f, null, HorrorSounds.Clip("BodyFall_1"));
                Light lab = GameObject.Find("Phase17_Content/Sublevel4/Autopsy/Light_Autopsy")?.GetComponent<Light>();
                P6.Set(gone, ("delay", 2.2f), ("flickerTime", 1.6f));
                P6.SetArray(gone, "hideObjects", new Object[] { covered });
                P6.SetArray(gone, "showObjects", new Object[] { empty });
                if (lab != null) P6.SetArray(gone, "flickerLights", new Object[] { lab });
                foreach (Transform t in covered.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = false;
            }

            var director = root.gameObject.AddComponent<ScareDirector>();
            P6.Set(director, ("source", world), ("behind", behind));
            P6.SetArray(director, "steps", Enumerable.Range(1, 4).Select(i => (Object)SoundBuilder.Load("Footsteps/Concrete_" + i)).ToArray());
            P6.SetArray(director, "knocks", HorrorSounds.Clips("Knocks"));
            P6.SetArray(director, "rattles", HorrorSounds.Clips("Rattle"));
            P6.SetArray(director, "lampClips", new Object[] { HorrorSounds.Clip("LockerOpen_2") });
            return root.GetComponentsInChildren<ScareEvent>().Length;
        }

        /// <summary>The older scares all used the same two sounds; and the thing in the office was made of capsules.</summary>
        private static void Upgrade()
        {
            Object[] stings = HorrorSounds.Clips("Sting"), knocks = HorrorSounds.Clips("Knocks");
            int i = 0;
            foreach (ScareEvent s in Object.FindObjectsByType<ScareEvent>(FindObjectsInactive.Include).OrderBy(s => s.name))
            {
                var so = new SerializedObject(s);
                if (so.FindProperty("sting").objectReferenceValue != null) P6.Set(s, ("sting", stings[i % stings.Length]));
                if (so.FindProperty("worldClip").objectReferenceValue != null && !s.name.Contains("Power")) P6.Set(s, ("worldClip", i % 3 == 0 ? HorrorSounds.Clip("Far_5") : knocks[i % knocks.Length]));
                i++;
            }
            Transform ghost = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).FirstOrDefault(t => t.name == "Apparition");
            if (ghost == null) return;
            foreach (MeshRenderer r in ghost.GetComponentsInChildren<MeshRenderer>(true)) r.enabled = false;
            Transform before = ghost.Find("Body");
            if (before != null) Object.DestroyImmediate(before.gameObject);
            GameObject figure = Figure("Body", "Stalker");
            figure.transform.SetParent(ghost, false);
            figure.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            figure.SetActive(true);
        }

        /// <summary>A monster's looks, without anything that thinks, hits or can be hit.</summary>
        internal static GameObject Figure(string name, string monster)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/Enemies/Monsters/{monster}.prefab");
            GameObject copy = Object.Instantiate(prefab);
            var holder = new GameObject(name);
            holder.transform.SetParent(root, false);
            Transform model = copy.transform.Find("Model");
            model.SetParent(holder.transform, false);
            Object.DestroyImmediate(copy);
            foreach (Joint j in model.GetComponentsInChildren<Joint>(true)) Object.DestroyImmediate(j);
            // Twice: some scripts need others to go first.
            for (int pass = 0; pass < 3; pass++)
                foreach (MonoBehaviour b in model.GetComponentsInChildren<MonoBehaviour>(true)) if (b != null) Object.DestroyImmediate(b);
            foreach (Collider c in model.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (Rigidbody b in model.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(b);
            foreach (AudioLowPassFilter a in model.GetComponentsInChildren<AudioLowPassFilter>(true)) Object.DestroyImmediate(a);
            foreach (AudioSource a in model.GetComponentsInChildren<AudioSource>(true)) Object.DestroyImmediate(a);
            foreach (Transform t in holder.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 0;
            var animator = model.GetComponent<Animator>();
            if (animator != null) animator.cullingMode = AnimatorCullingMode.AlwaysAnimate; // posed the moment it appears
            holder.SetActive(false);
            return holder;
        }

        internal static AudioSource Source(string name, float spatial)
        {
            var go = new GameObject("Audio_" + name);
            go.transform.SetParent(root, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = spatial;
            s.minDistance = 1.5f;
            s.maxDistance = 25f;
            s.dopplerLevel = 0f;
            s.priority = 32;
            return s;
        }

        internal static ScareEvent Scare(string name, Vector3 centre, Vector3 size, float fear, float shake, MonoBehaviour part, AudioClip world = null, Transform look = null)
        {
            var go = new GameObject(name);
            go.layer = 2;
            go.transform.SetParent(root, false);
            go.transform.position = centre;
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = size;
            if (part != null && part.transform != root) part.transform.SetParent(go.transform, true);
            var scare = go.AddComponent<ScareEvent>();
            P6.Set(scare, ("trigger", look != null ? ScareTrigger.OnLookAt : ScareTrigger.OnEnter), ("fear", fear), ("cameraShake", shake), ("showTime", 0f),
                ("worldClip", world), ("lookTarget", look), ("lookAngle", 32f), ("lookNeedsLineOfSight", false));
            P6.SetArray(scare, "parts", part != null ? new Object[] { part } : new Object[0]);
            P6.SetArray(scare, "showObjects", new Object[0]);
            P6.SetArray(scare, "hideObjects", new Object[0]);
            P6.SetArray(scare, "flickerLights", new Object[0]);
            return scare;
        }

        private static HidingSpot Locker(Vector3 near)
        {
            HidingSpot spot = Object.FindObjectsByType<HidingSpot>().OrderBy(h => (h.transform.position - near).sqrMagnitude).FirstOrDefault();
            if (spot == null || (spot.transform.position - near).magnitude > 0.8f) Debug.LogWarning($"[Scares] No locker at {near}");
            return spot;
        }

        internal static LockerRattle Rattle(Vector3 near)
        {
            var part = new GameObject("Rattle").AddComponent<LockerRattle>();
            P6.Set(part, ("locker", Locker(near)));
            P6.SetArray(part, "clips", HorrorSounds.Clips("Rattle"));
            return part;
        }

        internal static FallingBody Body(Vector3 near, AudioSource source)
        {
            HidingSpot spot = Locker(near);
            var part = new GameObject("FallingBody").AddComponent<FallingBody>();
            part.transform.SetPositionAndRotation(spot.transform.position + spot.transform.forward * 0.02f + Vector3.up * 0.02f, spot.transform.rotation);
            var pivot = new GameObject("Pivot").transform;
            pivot.SetParent(part.transform, false);
            var body = (GameObject)PrefabUtility.InstantiatePrefab(ArtImporter.Prefab("F_DeadFallen"), pivot);
            body.transform.localPosition = new Vector3(0f, 0f, 1f); // feet at the pivot
            var own = part.gameObject.AddComponent<AudioSource>();
            own.playOnAwake = false; own.spatialBlend = 1f; own.minDistance = 2f; own.maxDistance = 25f;
            P6.Set(part, ("locker", spot), ("body", pivot), ("source", own), ("thud", HorrorSounds.Clip("BodyFall_1")));
            return part;
        }

        /// <summary>The body in the nearest specimen tank, and the way out of its glass towards the middle of the room.</summary>
        private static Transform Corpse(Vector3 middle, out Vector3 way)
        {
            Transform t = Object.FindObjectsByType<Transform>().Where(x => x.name == "F_Corpse").OrderBy(x => (x.position - middle).sqrMagnitude).FirstOrDefault();
            way = Vector3.zero;
            if (t == null || (t.position - middle).magnitude > 6f) { Debug.LogWarning("[Scares] No tank near " + middle); return null; }
            foreach (Transform c in t.GetComponentsInChildren<Transform>()) c.gameObject.isStatic = false;
            // Whichever side is open floor.
            float best = 0f;
            foreach (Vector3 d in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
            {
                Vector3 from = t.position + d * 0.9f; from.y = 1.2f;
                float free = Physics.Raycast(from, d, out RaycastHit hit, 8f, 1, QueryTriggerInteraction.Ignore) ? hit.distance : 8f;
                if (free > best) { best = free; way = d; }
            }
            return t;
        }

        private static Jerk Lunge(Transform corpse, Vector3 way)
        {
            var part = new GameObject("Lunge").AddComponent<Jerk>();
            P6.Set(part, ("target", corpse), ("offset", way * 0.14f));
            return part;
        }
    }
}
