using System.Collections.Generic;
using System.Linq;
using HorrorGame.Combat;
using HorrorGame.Interaction;
using HorrorGame.Lighting;
using HorrorGame.Player;
using HorrorGame.Weapons;
using UnityEditor;
using UnityEngine;

namespace HorrorGame.EditorTools
{
    /// <summary>Phase 21: every green locker with real doors, and the ward beds, become places to hide.</summary>
    internal static class Phase21Hiding
    {
        /// <summary>After the furniture is placed. Returns how many places were made.</summary>
        internal static int Place(Transform root, System.Func<string, Vector3, float, Transform> put, System.Func<string, Bounds> size)
        {
            // Extra lockers, so that every part of every level has one: a point in the room and the way to its wall.
            foreach ((float x, float z, Vector3 to) in new[]
            {
                (-6.5f, 15.5f, Vector3.left), (3f, 16.5f, Vector3.forward), (-14f, 4f, Vector3.right),
                (53f, 14f, Vector3.left), (63.5f, 25f, Vector3.left), (73f, 20f, Vector3.back), (48f, 11f, Vector3.back), (69.5f, 9f, Vector3.right),
                (110.5f, 14f, Vector3.right), (131f, 28f, Vector3.forward), (105f, 27f, Vector3.forward), (126f, 24f, Vector3.back), (120f, 27f, Vector3.right),
                (184f, 28f, Vector3.left), (172f, -2f, Vector3.back), (163f, 10f, Vector3.right), (197f, 10f, Vector3.left), (180f, 27f, Vector3.right),
            }) WallLocker(x, z, to, put, size);
            Physics.SyncTransforms();

            var open = Clips("LockerOpen", "DoorCreak"); var close = Clips("LockerClose", "DoorClose");
            int count = 0;
            foreach (Transform t in root.Cast<Transform>().ToArray())
            {
                if (t.name == "F_Locker" && t.Find("Door1") != null) count += Locker(t, size("Locker"), open, close) ? 1 : 0;
                else if (t.name == "F_HospitalBed") count += Bed(t, size("HospitalBed")) ? 1 : 0;
            }
            return count;
        }

        internal static void WallLocker(float x, float z, Vector3 to, System.Func<string, Vector3, float, Transform> put, System.Func<string, Bounds> size)
        {
            Bounds b = size("Locker");
            Vector3 side = Vector3.Cross(Vector3.up, to);
            for (int i = 0; i < 17; i++)
            {
                float shift = (i + 1) / 2 * 0.35f * (i % 2 == 0 ? 1f : -1f);
                Vector3 from = new Vector3(x, 1.2f, z) + side * shift;
                if (!Physics.Raycast(from, to, out RaycastHit wall, 9f, ~0, QueryTriggerInteraction.Ignore) || Vector3.Dot(wall.normal, -to) < 0.99f) continue;
                if (!wall.collider.name.StartsWith("Wall") && !wall.collider.name.StartsWith("Cut_Wall")) continue;
                if (!Physics.Raycast(from, Vector3.down, out RaycastHit floor, 1.6f, ~0, QueryTriggerInteraction.Ignore)) continue;
                Vector3 at = new Vector3(wall.point.x, floor.point.y, wall.point.z) - to * (b.extents.z + 0.02f);
                Quaternion turn = Quaternion.LookRotation(-to);
                // The locker itself, and room to step out in front of it (also keeps doorways free).
                if (Physics.CheckBox(at + Vector3.up * (b.extents.y + 0.05f), new Vector3(b.extents.x, b.extents.y, b.extents.z * 0.9f), turn, ~0, QueryTriggerInteraction.Ignore)) continue;
                if (Physics.CheckBox(at - to * 0.9f + Vector3.up, new Vector3(0.5f, 0.85f, 0.55f), turn, ~0, QueryTriggerInteraction.Ignore)) continue;
                // Solid wall behind all of it.
                if (new[] { -0.6f, 0.6f }.Any(s => !Physics.Raycast(at + side * s - to * 0.3f + Vector3.up * 1.2f, to, 0.9f, ~0, QueryTriggerInteraction.Ignore))) continue;
                put("Locker", at, turn.eulerAngles.y);
                Physics.SyncTransforms();
                return;
            }
            Debug.LogWarning($"[Hiding] No wall free for a locker near {x:0},{z:0}");
        }

        internal static bool Locker(Transform t, Bounds size, Object[] open, Object[] close)
        {
            Vector3 exit = t.position + t.forward * (size.extents.z * t.localScale.z + 0.62f);
            if (!Free(exit)) { Debug.LogWarning($"[Hiding] Blocked locker at {t.position}"); return false; }
            var box = t.gameObject.AddComponent<BoxCollider>();
            box.center = size.center + Vector3.forward * 0.012f;
            box.size = size.size + new Vector3(0.01f, 0.01f, 0.02f);
            t.gameObject.tag = "Metal";
            foreach (string door in new[] { "Door1", "Door2" })
                foreach (Transform d in t.Find(door).GetComponentsInChildren<Transform>()) d.gameObject.isStatic = false;

            var source = t.gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.minDistance = 1.5f;
            source.maxDistance = 18f;
            Transform a = t.Find("Door1"), b = t.Find("Door2");
            Spot(t, new Vector3(0f, 0f, 0.02f), Quaternion.identity, exit, 1.52f, "Hide", true, a, b, source, open, close);
            return true;
        }

        internal static bool Bed(Transform t, Bounds size)
        {
            foreach (Vector3 side in new[] { t.right, -t.right })
            {
                Vector3 exit = t.position + side * (size.extents.x * t.localScale.x + 0.55f);
                if (!Free(exit)) continue;
                var box = t.gameObject.AddComponent<BoxCollider>();
                box.center = size.center;
                box.size = new Vector3(size.size.x + 0.06f, size.size.y, size.size.z);
                Spot(t, t.InverseTransformVector(side * 0.22f), Quaternion.LookRotation(side), exit, 0.3f, "Hide under the bed", false, null, null, null, new Object[0], new Object[0]);
                return true;
            }
            Debug.LogWarning($"[Hiding] Blocked bed at {t.position}");
            return false;
        }

        private static bool Free(Vector3 at) =>
            !Physics.CheckCapsule(at + Vector3.up * 0.42f, at + Vector3.up * 1.45f, 0.32f, ~0, QueryTriggerInteraction.Ignore);

        private static void Spot(Transform t, Vector3 inside, Quaternion look, Vector3 exit, float eye, string prompt, bool slats,
            Transform left, Transform right, AudioSource source, Object[] open, Object[] close)
        {
            Transform Point(string name, Vector3 at, Quaternion turn)
            {
                var p = new GameObject(name).transform;
                p.SetParent(t, false);
                p.SetPositionAndRotation(at, turn);
                return p;
            }
            Quaternion facing = slats ? t.rotation : look;
            var spot = t.gameObject.AddComponent<HidingSpot>();
            Phase6GameLoopBuilder.Set(spot, ("inside", Point("Inside", t.TransformPoint(inside), facing)), ("exit", Point("Exit", exit, facing)),
                ("eyeHeight", eye), ("prompt", prompt), ("slats", slats), ("leftDoor", left), ("rightDoor", right), ("source", source));
            Phase6GameLoopBuilder.SetArray(spot, "openClips", open);
            Phase6GameLoopBuilder.SetArray(spot, "closeClips", close);
        }

        /// <summary>All clips whose name starts with the first word, or failing that the second.</summary>
        internal static Object[] Clips(string name, string fallback)
        {
            foreach (string n in new[] { name, fallback })
            {
                var found = AssetDatabase.FindAssets(n + " t:AudioClip", new[] { "Assets/_Project" })
                    .Select(g => AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(g))).Where(c => c.name.StartsWith(n)).OrderBy(c => c.name).ToArray();
                if (found.Length > 0) return found;
            }
            Debug.LogWarning("[Hiding] No sound " + name);
            return new Object[0];
        }

        /// <summary>The part on the player.</summary>
        internal static PlayerHiding AddToPlayer(GameObject player)
        {
            var hiding = Phase6GameLoopBuilder.GetOrAdd<PlayerHiding>(player);
            Transform voice = player.transform.Find("HidingVoice");
            if (voice == null) { voice = new GameObject("HidingVoice").transform; voice.SetParent(player.transform, false); }
            var source = Phase6GameLoopBuilder.GetOrAdd<AudioSource>(voice.gameObject);
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            Phase6GameLoopBuilder.Set(hiding, ("motor", player.GetComponent<PlayerMotor>()), ("look", player.GetComponent<PlayerLook>()),
                ("headBob", player.GetComponentInChildren<HeadBob>(true)), ("controller", player.GetComponent<CharacterController>()),
                ("weapons", player.GetComponentInChildren<WeaponController>(true)), ("flashlight", player.GetComponentInChildren<Flashlight>(true)),
                ("interactor", player.GetComponentInChildren<PlayerInteractor>(true)), ("health", player.GetComponent<Health>()),
                ("cameraRoot", player.transform.Find("CameraRoot")), ("voice", source), ("dragClip", Clips("Grab", "Scare").FirstOrDefault()));
            return hiding;
        }
    }
}
