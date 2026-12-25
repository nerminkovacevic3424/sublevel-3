using System.Collections.Generic;
using System.Linq;
using HorrorGame.Interaction;
using UnityEditor;
using UnityEngine;
using K = HorrorGame.EditorTools.Phase11LevelBuilder;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// The far end of Sublevel 3's corridor. It used to be a test track (a gap to crouch through, a ramp,
    /// a ledge). Now it is the lift lobby: a lamp counter and lockers on one side, cargo waiting for the
    /// lift on the other, a clear way between them.
    /// </summary>
    public static class Phase22Lobby
    {
        private const string RootName = "Phase22_Lobby";
        private const float X0 = -5f, X1 = 4.2f, Z0 = 24.05f, Z1 = 34.05f;
        private static Transform root;

        internal static void Build()
        {
            Transform level = GameObject.Find("Level").transform;
            GameObject old = GameObject.Find(RootName);
            if (old != null) Object.DestroyImmediate(old);
            root = new GameObject(RootName).transform;

            // --- away with the test track
            foreach (string name in new[] { "Vent_LowCeiling", "Ramp", "Ledge" }) Off(level.Find(name));
            foreach (Transform d in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
                if (d.name.StartsWith("Decal_Streak") && Mathf.Abs(d.position.x) < 1.7f && d.position.z > Z0 && d.position.z < Z1) Off(d);
            // The corridor's long walls end at the lobby now.
            Shorten(level.Find("Wall_Left_B"));
            // (Hidden already when only this phase is built again: look at inactive ones too.)
            foreach (Transform w in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).Where(t => t.name.StartsWith("Cut_Wall_Right_B") && t.position.z > 20f).ToArray()) Shorten(w);

            // --- the room
            Solid("Floor", (X0 - 1.6f) * 0.5f, -0.05f, 29.05f, -1.6f - X0, 0.1f, 10f, K.floorMat, "Concrete");
            Solid("Floor", (X1 + 1.6f) * 0.5f, -0.05f, 29.05f, X1 - 1.6f, 0.1f, 10f, K.floorMat, "Concrete");
            Solid("Ceiling", (X0 - 1.6f) * 0.5f, 3.05f, 29.05f, -1.6f - X0, 0.1f, 10f, K.ceilingMat);
            Solid("Ceiling", (X1 + 1.6f) * 0.5f, 3.05f, 29.05f, X1 - 1.6f, 0.1f, 10f, K.ceilingMat);
            Solid("Wall_W", X0, 1.5f, 29.05f, 0.1f, 3f, 10.1f, K.wallMat);
            Solid("Wall_E", X1, 1.5f, 29.05f, 0.1f, 3f, 10.1f, K.wallMat);
            Solid("Wall_NW", (X0 - 1.6f) * 0.5f, 1.5f, Z1, -1.6f - X0, 3f, 0.1f, K.wallMat);
            Solid("Wall_NE", (X1 + 1.6f) * 0.5f, 1.5f, Z1, X1 - 1.6f, 3f, 0.1f, K.wallMat);
            // A 2 m doorway from the corridor.
            Solid("Wall_SW", (X0 - 1f) * 0.5f, 1.5f, Z0, -1f - X0, 3f, 0.12f, K.wallMat);
            Solid("Wall_SE", (X1 + 1f) * 0.5f, 1.5f, Z0, X1 - 1f, 3f, 0.12f, K.wallMat);
            Solid("Lintel", 0f, 2.7f, Z0, 2f, 0.6f, 0.12f, K.wallMat);
            foreach (float s in new[] { -1.04f, 1.04f }) Solid("Frame", s, 1.2f, Z0, 0.1f, 2.4f, 0.2f, K.rustMat, "Metal");
            Solid("Frame_Top", 0f, 2.4f, Z0, 2.18f, 0.1f, 0.2f, K.rustMat, "Metal");
            // Two pillars and the girder they carry.
            foreach (float x in new[] { -2.2f, 2.6f }) Solid("Pillar", x, 1.5f, 29f, 0.35f, 3f, 0.35f, K.wallMat);
            Solid("Girder", (X0 + X1) * 0.5f, 2.9f, 29f, X1 - X0, 0.2f, 0.25f, K.rustMat, "Metal");
            K.Sign(root, "LIFT LOBBY  -  LAMP ROOM", new Vector3(0f, 2.66f, Z0 - 0.07f), 0f, 26, new Color(0.9f, 0.86f, 0.72f));
            K.Sign(root, "SERVICE LIFT", new Vector3(0.8f, 2.55f, Z1 - 0.06f), 0f, 34, new Color(0.95f, 0.8f, 0.3f));
            K.Sign(root, "NO LAMP - NO LIFT", new Vector3(X0 + 0.06f, 2.2f, 27.3f), -90f, 30, new Color(0.85f, 0.3f, 0.2f));
            // Painted on the floor: keep clear of the lift doors.
            for (int i = 0; i < 6; i++)
                K.NoShadow(K.Visual(PrimitiveType.Cube, root, new Vector3(-0.05f + i * 0.34f, 0.004f, 33.1f), new Vector3(0f, 35f, 0f), new Vector3(0.12f, 0.006f, 0.42f), K.Lit("Lobby_Stripe", new Color(0.75f, 0.55f, 0.06f), 0f, 0.25f)));

            // --- west: where the shift handed in its lamps
            Put("Desk", -3.6f, 26.4f, 0f, 1f);
            Put("LockerBlue", -4.7f, 28.6f, 90f, 1f); Put("LockerBlue", -4.7f, 29.5f, 90f, 1f); Put("Locker", -4.72f, 30.5f, 90f, 1f);
            Put("ShelfSmall", -4.7f, 25.2f, 90f, 1f);
            Put("Bench", -3.5f, 33.5f, 180f, 1f);
            Put("ChairSchool", -3.4f, 25.3f, 20f, 1f);
            Put("TrashCan", -1.75f, 33.6f, 0f, 1f);
            Put("Wheelchair", -2.7f, 31.4f, 215f, 1f);
            // --- east: cargo for the levels below
            Put("CrateLong", 3.5f, 26.2f, 90f, 1f); Put("Pallet", 3.3f, 28.1f, 8f, 1f); Put("BarrelA", 3.7f, 30.4f, 0f, 1f); Put("BarrelB", 3.2f, 31f, 40f, 1f);
            Put("HandTruck", 3.7f, 32.2f, -100f, 1f); Put("PropaneTank", 3.8f, 33.3f, 0f, 1f);
            Put("CagedLight", -1.6f, 33.98f, 180f, 1f, 2.3f);

            // --- light
            Transform ledge = level.Find("Light_Ledge");
            if (ledge != null)
            {
                ledge.position = new Vector3(0.4f, 2.7f, 31.4f);
                var l = ledge.GetComponent<Light>();
                l.color = new Color(1f, 0.78f, 0.52f);
                l.range = 9f;
            }
            K.Lamp("Light_LampRoom", root, new Vector3(-3.3f, 2.75f, 26.8f), new Color(0.75f, 0.95f, 0.8f), 2.4f, 7f, true, true, true);

            // --- what lay on the ledge
            Physics.SyncTransforms();
            Settle("Phase3_Content/Medkit", -3.95f, 26.45f);
            Settle("Phase2_Content/Ammo_Pistol", -3.2f, 26.4f);
            // Several batteries have the same name: the one that lay in the old crawl space.
            Transform battery = Object.FindObjectsByType<Transform>().Where(t => t.name == "BatteryPickup" && Mathf.Abs(t.position.x) < 6f && t.position.z > 24f && t.position.z < 36f)
                .OrderBy(t => Mathf.Abs(t.position.z - 33f)).FirstOrDefault();
            if (battery != null) Settle(battery, -3.5f, 33.5f); else Debug.LogWarning("[Lobby] No battery");
            foreach (Transform a in Object.FindObjectsByType<Transform>().Where(t => t.name == "Ammo_Smg" && (t.position.y > 1.2f && t.position.y < 1.7f && Mathf.Abs(t.position.x) < 2f && t.position.z > 30f && t.position.z < 36f || Vector2.Distance(new Vector2(t.position.x, t.position.z), new Vector2(3.5f, 26.4f)) < 0.3f)).ToArray())
                Settle(a, 3.5f, 26.4f);

            // --- sound and reflections of a bigger room
            Resize("Phase5_Content/AudioZones/Zone_Vent");
            Transform probe = GameObject.Find("Phase16_Graphics")?.transform.Find("Probe_Zone_Vent");
            if (probe != null)
            {
                probe.position = new Vector3(-0.4f, 1.5f, 29f);
                probe.GetComponent<ReflectionProbe>().size = new Vector3(X1 - X0, 3f, Z1 - Z0);
            }
            BoxUvMesher.Apply("Phase1_Test_Lobby", root.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.GetComponent<BoxCollider>() != null && r.transform.parent == root));
        }

        private static void Off(Transform t) { if (t != null) t.gameObject.SetActive(false); }

        /// <summary>Hides a corridor wall that ran on to the lift and puts a shorter one in its place.</summary>
        private static void Shorten(Transform wall)
        {
            if (wall == null) return;
            float from = wall.position.z - wall.localScale.z * 0.5f;
            wall.gameObject.SetActive(false);
            Solid("Corridor_" + wall.name, wall.position.x, wall.position.y, (from + Z0) * 0.5f, wall.localScale.x, wall.localScale.y, Z0 - from, wall.GetComponent<MeshRenderer>().sharedMaterial);
        }

        private static void Resize(string path)
        {
            Transform zone = GameObject.Find(path.Split('/')[0])?.transform.Find(path.Substring(path.IndexOf('/') + 1));
            if (zone == null) return;
            zone.position = new Vector3((X0 + X1) * 0.5f, 1.5f, (Z0 + Z1) * 0.5f);
            zone.GetComponent<BoxCollider>().size = new Vector3(X1 - X0, 3f, Z1 - Z0);
        }

        private static void Settle(string path, float x, float z)
        {
            GameObject first = GameObject.Find(path.Split('/')[0]);
            Transform t = first == null ? null : path.Contains('/') ? first.transform.Find(path.Substring(path.IndexOf('/') + 1)) : first.transform;
            if (t == null) Debug.LogWarning("[Lobby] No " + path); else Settle(t, x, z);
        }

        /// <summary>Puts a pickup on whatever is under the point: the desk, a crate or the floor.</summary>
        private static void Settle(Transform t, float x, float z)
        {
            float y = 0f;
            foreach (RaycastHit hit in Physics.RaycastAll(new Vector3(x, 1.6f, z), Vector3.down, 1.8f, ~0, QueryTriggerInteraction.Ignore))
                if (!hit.transform.IsChildOf(t)) y = Mathf.Max(y, hit.point.y);
            t.position = new Vector3(x, y + 0.01f, z);
        }

        private static void Solid(string name, float x, float y, float z, float sx, float sy, float sz, Material m, string tag = null) =>
            K.Block(name, root, new Vector3(x, y, z), new Vector3(sx, sy, sz), m, tag);

        private static void Put(string model, float x, float z, float yaw, float scale, float y = 0f)
        {
            GameObject asset = ArtImporter.Prefab("F_" + model);
            if (asset == null) { Debug.LogError("[Lobby] No model F_" + model); return; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, root);
            go.transform.localScale *= scale;
            go.transform.SetPositionAndRotation(new Vector3(x, 0f, z), Quaternion.Euler(0f, yaw, 0f));
            Bounds b = PrefabSizes.Of(go);
            go.transform.position += new Vector3(x - b.center.x, y - b.min.y, z - b.center.z);
            foreach (Transform t in go.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
            if (y > 0f) return; // on the wall
            // The models have no colliders of their own: one box, and monsters don't walk on it.
            b = PrefabSizes.Of(go);
            var solid = new GameObject("Solid_" + model);
            solid.transform.SetParent(root, false);
            solid.transform.position = b.center;
            solid.AddComponent<BoxCollider>().size = b.size;
            solid.AddComponent<AI.NotWalkable>();
        }
    }
}
